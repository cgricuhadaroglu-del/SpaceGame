using System.Numerics;
using System.Runtime.InteropServices;
using Uzay.Sim;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;

namespace SpaceNext;

// Transient render data. World-space blasts coast with the broken section,
// whereas a laser scar remains in local hull coordinates until that cell goes.
internal sealed class BattleTimeline
{
    internal const int Limit = 80;
    internal enum Style { Hull, Core, Magazine, Melt, Strike, Fracture }
    internal readonly record struct Cue(Style Style, int Owner, int Part, Vector2 Position,
        Vector2 Velocity, float Radius, double Start, float Duration, int Seed, bool Death = false,
        DamageType Damage = DamageType.Kinetic, string WeaponId = "", float Outward = 0)
    {
        public float Age(double now) => (float)((now - Start) / Duration);

        // Delayed secondary cues have a live fuse. No separate
        // events are added, and the timer stops on the exact detonation tick.
        public float Fuse(double now)
        {
            double remaining = Start - now;
            if ((!Death && Style is not (Style.Magazine or Style.Core)) || remaining <= 0 || remaining >= .105) return 0;
            float t = 1f - (float)(remaining / .105);
            return t*t*(3-2*t);
        }
        public bool Attached => Style == Style.Melt;
        public Vector2 Point(double now) => Position + Velocity * (float)(now - Start);
    }

    readonly List<Cue> live = new(Limit);
    internal IReadOnlyList<Cue> Live => live;
    // Consume only during a single draw pass. Recording and pruning run in Sync.
    internal ReadOnlySpan<Cue> Frame => CollectionsMarshal.AsSpan(live);

    // Half of the diagonal, rounded up. A rotating square can still be visible
    // when an axis-aligned square of the same size has already gone off-screen.
    internal static float StampReach(float size) => size * .70711f;

    long tick = -1;
    int system = -1;
    double time;

    public bool Advance(int current, long step, double now, Simulation? sim = null)
    {
        if (system != current || now < time || step < tick)
        {
            live.Clear();
            tick = -1;
            system = current;
        }
        time = now;
        if (tick == step) return false;
        tick = step;
        Prune(now,sim);
        return true;
    }

    void Prune(double now, Simulation? sim)
    {
        // Compact mixed short sparks and long-lived blasts once, preserving
        // their paint order. Repeated RemoveAt shifted the same cues many times.
        var entries = CollectionsMarshal.AsSpan(live);
        int kept = 0;
        for (int i = 0; i < entries.Length; ++i)
        {
            ref readonly var cue = ref entries[i];
            if (cue.Age(now) >= 1) continue;
            if (cue.Attached && sim != null && !HasSurface(sim.FindShip(cue.Owner),cue)) continue;
            if (kept != i) entries[kept] = cue;
            ++kept;
        }
        if (kept < live.Count) live.RemoveRange(kept, live.Count - kept);
    }

    public static Style Material(PartDef? part, CombatEvent e) =>
        part?.Category == PartCategory.Reactor || (e.PartIndex < 0 && e.WeaponId == "reactor_blast")
            ? Style.Core : part?.HasTag("missile_store") == true ||
                (part?.Category == PartCategory.Cargo && part.HasTag("ammo")) ? Style.Magazine : Style.Hull;

    static int Priority(in Cue q) => q.Death ? 4 : q.Style switch
    {
        Style.Core or Style.Magazine => 3, Style.Hull or Style.Fracture => 2, Style.Melt => 1, _ => 0
    };

    void Insert(Cue cue)
    {
        // One local mark per hot spot. Never evict a reactor burst for a pellet.
        int replace = -1, lowest = Priority(cue);
        var entries = CollectionsMarshal.AsSpan(live);
        bool full = entries.Length == Limit;
        for (int i = 0; i < entries.Length; i++)
        {
            ref readonly var old = ref entries[i];
            if (old.Owner == cue.Owner && old.Style == cue.Style && old.Death == cue.Death &&
                Math.Abs(cue.Start - old.Start) < (cue.Attached ? 1.75 : .075) &&
                Vector2.DistanceSquared(old.Position, cue.Position) < (cue.Attached ? .18f : .35f))
            {
                if (cue.Radius >= old.Radius || cue.Attached) live[i] = cue;
                return;
            }
            if (!full) continue;
            int rank = Priority(old);
            if (rank < lowest || rank == lowest && (replace < 0 || old.Start < live[replace].Start))
            { lowest = rank; replace = i; }
        }
        if (!full) live.Add(cue);
        else if (replace >= 0) live[replace] = cue;
    }

    public static bool HasSurface(Ship? ship, Cue cue)
    {
        if (ship == null || ship.Destroyed || ship.Id != cue.Owner) return false;
        var cell = ship.Design.LocalToCell(cue.Position);
        int x = (int)MathF.Floor(cell.X), y = (int)MathF.Floor(cell.Y);
        if (ship.Cells is {} hull && !hull.IsAlive(x,y)) return false;
        if ((uint)cue.Part < ship.Design.Parts.Count)
            return ship.IsPartAlive(cue.Part) && ship.PartHp[cue.Part] < ship.Design.Parts[cue.Part].Def.Hp;
        return ship.Cells is {} c && c.Hp[y*c.D.W+x] < c.MaxOf(y*c.D.W+x);
    }

    // A new hit after a repair must never expose a previous laser mark.
    internal void ClearDetached(Simulation sim) => Prune(time, sim);

    // Criticals emits the indexed loss and an unindexed blast at the same
    // point. Merge the pair before scheduling, even when ignition is delayed.
    // Other hulls only join a chain on a real secondary reactor_blast event.
    float CoreDelay(int owner, int part, Vector2 at, bool secondary)
    {
        float lag = 0;
        foreach (ref readonly var prior in Frame)
        {
            if (prior.Style != Style.Core || prior.Start < time - .16) continue;
            bool same = prior.Owner == owner;
            if (!same && !secondary) continue;
            float d2 = Vector2.DistanceSquared(prior.Point(time),at);
            if (same && (part >= 0 && prior.Part == part ||
                d2 < .003f && (part < 0 || prior.Part < 0))) return -1;
            if (!same && d2 > 18*18) continue;
            float transit = .104f + Math.Min(.065f,MathF.Sqrt(d2)*.009f);
            lag = Math.Max(lag,(float)(prior.Start-time)+transit);
        }
        return Math.Min(.56f,lag);
    }

    // Tiny breaks are pressure leaks. Larger losses peel off in the order
    // reported by the connectivity pass and carry the parent hull's motion.
    float TearDelay(int owner)
    {
        float lag = 0;
        foreach (ref readonly var prior in Frame)
            if (prior.Owner == owner && prior.Style == Style.Fracture)
                lag = Math.Max(lag,(float)(prior.Start-time)+.042f);
        return Math.Min(.21f,lag);
    }

    public void Record(CombatEvent e, Ship? ship)
    {
        var motion = ship?.Velocity ?? Vector2.Zero;
        var part = ship != null && (uint)e.PartIndex < ship.Design.Parts.Count
                 ? ship.Design.Parts[e.PartIndex].Def : null;
        int seed = unchecked((int)tick * 13 + e.ShipId * 157 + 37 * e.PartIndex) & 0x7fffff;
        void Add(Style style, Vector2 at, float radius, float duration, float delay=0, int offset=0, bool death=false, int? mount=null)
        {
            float outward = e.Kind == CombatEventKind.Hit || style == Style.Fracture
                ? MathF.Atan2(at.Y - (ship?.Position.Y ?? 0f), at.X - (ship?.Position.X ?? 0f)) : 0f;
            Insert(new Cue(style,e.ShipId,mount ?? e.PartIndex,at + motion * delay,motion,
                radius,time+delay,duration,seed+offset,death,e.Type,
                e.Kind == CombatEventKind.Hit ? e.WeaponId : "",outward));
        }
        switch (e.Kind)
        {
            case CombatEventKind.Hit:
                if (e.Type == DamageType.Explosive)
                {
                    if (e.WeaponId != "reactor_blast")
                        Add(Style.Hull,e.Position,e.WeaponId=="torpedo_launcher"?3.6f:2.2f,.92f);
                    break;
                }
                if (e.Type == DamageType.Energy && ship != null)
                {
                    var local = FlightModel.Rotate(e.Position - ship.Position,-ship.Angle);
                    if (part != null)
                    {
                        // Ray intersections sit on the boundary. Keep the molten
                        // lip on the struck part even when the ship turns away.
                        var p = ship.Design.Parts[e.PartIndex];
                        var delta = ship.Design.LocalToCell(local)-p.CellCenter;
                        var range = new Vector2(p.Rect.W,p.Rect.H)*.5f-new Vector2(.28f);
                        local = ship.Design.PartCenterLocal(e.PartIndex) + Vector2.Clamp(delta,-range,range);
                    }
                    var hot = new Cue(Style.Melt,e.ShipId,e.PartIndex,local,default,
                        e.WeaponId=="thermal_lance"?.75f:.53f,time,2.35f,seed,Damage:e.Type);
                    if (HasSurface(ship,hot)) Insert(hot);
                }
                Add(Style.Strike,e.Position,e.Type==DamageType.Energy?.95f:1.28f,.32f);
                break;
            case CombatEventKind.PartDestroyed:
                var kind = Material(part,e);
                if (kind == Style.Core)
                {
                    float delay = CoreDelay(e.ShipId,e.PartIndex,e.Position,e.WeaponId == "reactor_blast");
                    if (delay >= 0) Add(kind,e.Position,4.15f,1.62f,delay);
                }
                else if (kind == Style.Magazine)
                {
                    var axis = FlightModel.Rotate(Vector2.UnitX,ship?.Angle ?? 0);
                    Add(kind,e.Position - axis*.55f,1.85f,1.05f);
                    Add(kind,e.Position + axis*.55f,2.05f,1.12f,.13f,1);
                    Add(kind,e.Position,3.1f,1.33f,.28f,2);
                }
                else Add(kind,e.Position,1.95f,.96f);
                break;
            case CombatEventKind.HullBreak:
                Add(Style.Fracture,e.Position,.91f,.61f,TearDelay(e.ShipId));
                break;
            case CombatEventKind.ChunkLost:
                Add(Style.Fracture,e.Position,Math.Clamp(e.Radius*.64f,1.35f,3.65f),1.05f,TearDelay(e.ShipId));
                break;
            case CombatEventKind.ShipDestroyed:
                // Select separated real hardpoints along the hull, avoiding a
                // simultaneous full-screen burst or a row of invented positions.
                int n = 0;
                float elapsed = 0;
                float radius = Math.Clamp(e.Radius,2.4f,15);
                Vector2 prev = e.Position;
                if (ship != null)
                {
                    var d = ship.Design;
                    int max = Math.Clamp((int)(radius*.58f),1,5);
                    // Run down the live reactor bank first. Dead and detached
                    // modules already have their own occurrence, never replay it.
                    for (int pass=0;pass<2 && n<max;pass++)
                    for (int i=0;i<d.Parts.Count && n<max;i++)
                    {
                        var def = d.Parts[i].Def;
                        bool core = def.Category == PartCategory.Reactor;
                        if (core != (pass==0) || !ship.IsPartAlive(i)) continue;
                        if (def.Category is not (PartCategory.Weapon or PartCategory.Turret or
                            PartCategory.Engine or PartCategory.Reactor) || ArmorState.Broken(ship.Cells,i)) continue;
                        var at = e.Position + FlightModel.Rotate(d.PartCenterLocal(i),ship.Angle);
                        if (core)
                        {
                            float delay = CoreDelay(e.ShipId,i,at,false);
                            if (delay < 0) continue;
                            elapsed = Math.Max(elapsed,delay);
                        }
                        else if (Vector2.DistanceSquared(prev,at)<radius*radius*.07f) continue;
                        Add(Material(def,e),at,radius*(core?.43f:.31f),core?1.42f:1.08f,elapsed,1+n,true,i);
                        elapsed += core ? .15f : .105f;
                        prev = at;
                        n++;
                    }
                }
                Add(Style.Hull,e.Position,radius*.79f,1.8f,elapsed,8,true);
                break;
        }
    }
}
