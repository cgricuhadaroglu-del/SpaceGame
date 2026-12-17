using System.Numerics;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;

namespace SpaceNext;

// Transient render data. World-space blasts coast with the broken section,
// whereas a laser scar remains in local hull coordinates until that cell goes.
internal sealed class BattleTimeline
{
    internal const int Limit = 80;
    internal enum Style { Hull, Core, Magazine, Melt, Strike }
    internal readonly record struct Cue(Style Style, int Owner, int Part, Vector2 Position,
        Vector2 Velocity, float Radius, double Start, float Duration, int Seed, bool Death = false,
        DamageType Damage = DamageType.Kinetic)
    {
        public float Age(double now) => (float)((now - Start) / Duration);

        // Only delayed magazine and death cues have a live fuse. No separate
        // events are added, and the timer stops on the exact detonation tick.
        public float Fuse(double now)
        {
            double remaining = Start - now;
            if ((!Death && Style != Style.Magazine) || remaining <= 0 || remaining >= .105) return 0;
            float t = 1f - (float)(remaining / .105);
            return t*t*(3-2*t);
        }
        public bool Attached => Style == Style.Melt;
        public Vector2 Point(double now) => Position + Velocity * (float)(now - Start);
    }

    readonly List<Cue> live = new(Limit);
    internal IReadOnlyList<Cue> Live => live;
    long tick = -1;
    int system = -1;
    double time;

    public bool Advance(int current, long step, double now)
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
        for (int i = live.Count - 1; i >= 0; --i)
            if (live[i].Age(now) >= 1) live.RemoveAt(i);
        return true;
    }

    public static Style Material(PartDef? part, CombatEvent e) =>
        part?.Category == PartCategory.Reactor || (e.PartIndex < 0 && e.WeaponId == "reactor_blast")
            ? Style.Core : part?.HasTag("missile_store") == true ||
                (part?.Category == PartCategory.Cargo && part.HasTag("ammo")) ? Style.Magazine : Style.Hull;

    static int Priority(Cue q) => q.Death ? 4 : q.Style switch
    {
        Style.Core or Style.Magazine => 3, Style.Hull => 2, Style.Melt => 1, _ => 0
    };

    void Insert(Cue cue)
    {
        // One local mark per hot spot. Never evict a reactor burst for a pellet.
        int replace = -1, lowest = Priority(cue);
        for (int i = 0; i < live.Count; i++)
        {
            var old = live[i];
            if (old.Owner == cue.Owner && old.Style == cue.Style && old.Death == cue.Death &&
                Math.Abs(cue.Start - old.Start) < (cue.Attached ? 1.75 : .075) &&
                Vector2.DistanceSquared(old.Position, cue.Position) < (cue.Attached ? .18f : .35f))
            {
                if (cue.Radius >= old.Radius || cue.Attached) live[i] = cue;
                return;
            }
            if (live.Count < Limit) continue;
            int rank = Priority(old);
            if (rank < lowest || rank == lowest && (replace < 0 || old.Start < live[replace].Start))
            { lowest = rank; replace = i; }
        }
        if (live.Count < Limit) live.Add(cue);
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
    internal void ClearDetached(Uzay.Sim.Simulation sim)
    {
        for (int i = live.Count - 1; i >= 0; --i)
        {
            var cue = live[i];
            if (cue.Attached && !HasSurface(sim.FindShip(cue.Owner),cue)) live.RemoveAt(i);
        }
    }

    public void Record(CombatEvent e, Ship? ship)
    {
        var motion = ship?.Velocity ?? Vector2.Zero;
        var part = ship != null && (uint)e.PartIndex < ship.Design.Parts.Count
                 ? ship.Design.Parts[e.PartIndex].Def : null;
        int seed = unchecked((int)tick * 13 + e.ShipId * 157 + 37 * e.PartIndex) & 0x7fffff;
        void Add(Style style, Vector2 at, float radius, float duration, float delay=0, int offset=0, bool death=false)
        {
            Insert(new Cue(style,e.ShipId,e.PartIndex,at + motion * delay,motion,
                radius,time+delay,duration,seed+offset,death,e.Type));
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
                    Add(kind,e.Position,4.15f,1.62f);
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
                Add(Style.Hull,e.Position,.91f,.61f);
                break;
            case CombatEventKind.ChunkLost:
                Add(Style.Hull,e.Position,Math.Clamp(e.Radius*.64f,1.35f,3.65f),1.05f);
                break;
            case CombatEventKind.ShipDestroyed:
                // Select separated real hardpoints along the hull, avoiding a
                // simultaneous full-screen burst or a row of invented positions.
                int n = 0;
                float radius = Math.Clamp(e.Radius,2.4f,15);
                Vector2 prev = e.Position;
                if (ship != null)
                {
                    var d = ship.Design;
                    int max = Math.Clamp((int)(radius*.58f),1,5);
                    for (int i=0;i<d.Parts.Count && n<max;i++)
                    {
                        var def = d.Parts[i].Def;
                        if (def.Category is not (PartCategory.Weapon or PartCategory.Turret or
                            PartCategory.Engine or PartCategory.Reactor) || ArmorState.Broken(ship.Cells,i)) continue;
                        var at = e.Position + FlightModel.Rotate(d.PartCenterLocal(i),ship.Angle);
                        if (Vector2.DistanceSquared(prev,at)<radius*radius*.07f) continue;
                        Add(Material(def,e),at,radius*.36f,1.08f,n*.115f,1+n,true);
                        prev = at;
                        n++;
                    }
                }
                Add(Style.Hull,e.Position,radius*.83f,1.8f,n*.115f,8,true);
                break;
        }
    }
}
