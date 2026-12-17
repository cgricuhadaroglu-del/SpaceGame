using Godot;
using System.Runtime.CompilerServices;
using Uzay.Sim;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;

namespace SpaceNext;

public static partial class Hooks
{
    // Simulation.Update clears Events each frame. Build one per-ship index, shared
    // by visible hulls. The index never owns events or prolongs the world's life.
    static readonly ConditionalWeakTable<Simulation, BattleIndex> battleIndices = new();
    sealed class BattleIndex
    {
        long tick = -1;
        readonly Dictionary<int,int> first = new();
        int[] next = [];
        public int First(Simulation sim, int id)
        {
            if (sim.Clock.Tick != tick)
            {
                tick = sim.Clock.Tick;
                first.Clear();
                var events = sim.Events;
                if (next.Length < events.Count) next = new int[events.Count * 2];
                for (int i = events.Count - 1; i >= 0; --i)
                {
                    int owner = events[i].ShipId;
                    next[i] = first.GetValueOrDefault(owner, -1);
                    first[owner] = i;
                }
            }
            return first.GetValueOrDefault(id, -1);
        }
        public int Next(int i) => next[i];
    }

    const int BattleLimit = 6;
    readonly record struct Pulse(Vector2 Center, Vector3 Hue, float Radius, float Power,
                                 double Start, float Life, int Gun = -1)
    {
        public float Left(double now) => Math.Clamp(1f - (float)(now - Start) / Life, 0f, 1f);
    }
    sealed class BattleLighting
    {
        public readonly Pulse[] Flashes = new Pulse[BattleLimit];
        public readonly Vector4[] Packed = new Vector4[BattleLimit * 2];
        public int Count, Sent;
        public long Tick = -1;
        public double Time = -1;
        public bool Gentle;

        public void Add(Pulse point)
        {
            // A pellet burst or the Hit + PartDestroyed pair share the same
            // glint. Keep opposite batteries and distant strikes independent.
            int slot = 0;
            float weakest = float.MaxValue;
            for (int i = 0; i < Count; ++i)
            {
                var other = Flashes[i];
                float value = other.Power * other.Left(point.Start);
                if (other.Center.DistanceSquaredTo(point.Center) < .18f &&
                    (other.Gun >= 0) == (point.Gun >= 0) &&
                    (other.Hue.Z > other.Hue.X) == (point.Hue.Z > point.Hue.X))
                {
                    if (point.Power >= value) Flashes[i] = point;
                    return;
                }
                if (value < weakest) { weakest = value; slot = i; }
            }
            if (Count < BattleLimit) Flashes[Count++] = point;
            else if (point.Power > weakest) Flashes[slot] = point;
        }

        public void Write(int i, Vector2 p, float radius, float strength, Vector3 hue)
        {
            Packed[2*i] = new Vector4(p.X,p.Y,1f/radius,Soften(strength));
            Packed[2*i+1] = new Vector4(hue.X,hue.Y,hue.Z,0);
        }
    }

    static void ClearBattleLights(SurfaceState state)
    {
        if (state.Battle is { Sent: > 0 }) state.Material.SetShaderParameter("pulse_count",0);
        state.Battle = null;
    }

    static void UpdateBattleLights(SurfaceState state, Simulation sim, Ship ship, bool log)
    {
        var clock = sim.Clock;
        double now = clock.SimSeconds + clock.Alpha * SimClock.StepSeconds;
        if (state.Battle is {} prior)
        {
            if (prior.Time > now) ClearBattleLights(state);
            else if (prior.Time == now && prior.Gentle == gentle) return;
        }
        var bank = state.Battle;
        if (sim.Events.Count > 0 && bank?.Tick != clock.Tick)
        {
            var index = battleIndices.GetOrCreateValue(sim);
            bool collapse = false;
            for (int i = index.First(sim,ship.Id); i >= 0; i = index.Next(i))
            {
                var e = sim.Events[i];
                // ShieldBreak.Position is the hull centre. Its companion
                // ShieldHit carries the actual point of contact.
                if (e.Kind == CombatEventKind.ShieldBreak) { collapse = true; continue; }
                if (e.Kind is not (CombatEventKind.ShieldHit or CombatEventKind.Hit or
                    CombatEventKind.Fired or CombatEventKind.PartDestroyed)) continue;
                var pos = ship.Design.LocalToCell(FlightModel.Rotate(e.Position - ship.Position,-ship.Angle));
                var p = new Vector2(pos.X,pos.Y);
                bool beam = e.Type == DamageType.Energy;
                Pulse flash;
                if (e.Kind == CombatEventKind.Fired)
                {
                    if ((uint)e.PartIndex >= ship.Design.Parts.Count || !ship.IsPartAlive(e.PartIndex)) continue;
                    var part = ship.Design.Parts[e.PartIndex];
                    var basePoint = new Vector2(part.CX,part.CY);
                    // Pull back from the muzzle onto the barrel and its mounting.
                    p = basePoint + (p-basePoint).LimitLength(.5f*Math.Max(part.Def.Width,part.Def.Height))*.78f;
                    flash = new(p, beam ? new(.11f,.80f,1f) : new(1f,.61f,.17f), 2.35f,.99f,now,.18f,e.PartIndex);
                }
                else if (e.Kind == CombatEventKind.ShieldHit)
                {
                    flash = new(p,new(.13f,.64f,1f),collapse?3.85f:2.95f,collapse?1.38f:.97f,now,collapse?.42f:.27f);
                    collapse = false;
                }
                else if (e.Kind == CombatEventKind.PartDestroyed || e.Type == DamageType.Explosive)
                    flash = new(p,new(1f,.36f,.065f),3.25f,1.46f,now,.46f);
                else
                    flash = new(p,beam ? new(.31f,.91f,1f) : new(1f,.52f,.14f),2.45f,1.07f,now,.30f);
                (bank ??= new()).Add(flash);
                if (log) GD.Print($"[CombatLight] ship={ship.Id} tick={clock.Tick} kind={e.Kind} cell={p}");
            }
        }

        int count = 0;
        if (bank != null)
        {
            for (int i = 0; i < bank.Count; ++i)
            {
                var f = bank.Flashes[i];
                float t = f.Left(now);
                if (t <= 0 || f.Gun >= 0 && !ship.IsPartAlive(f.Gun)) continue;
                bank.Flashes[count] = f;
                bank.Write(count++,f.Center,f.Radius,f.Power*t*(.42f+.58f*t),f.Hue);
            }
            bank.Count = count;
        }
        // Fire follows the room until suppressed. The simulation clock also
        // drives the modulation so pausing freezes both colour and position.
        if (ship.CrewLog?.Fire is {} fire)
        {
            int end = Math.Min(fire.Length,ship.Design.Parts.Count);
            for (int i = 0; i < end && count < BattleLimit; ++i)
            {
                if (fire[i] <= 0 || !ship.IsPartAlive(i)) continue;
                var part = ship.Design.Parts[i];
                float strength = (.63f+.08f*(float)Math.Sin(now*14+i))*Math.Min(1,fire[i]*3f);
                (bank ??= new()).Write(count++,new(part.CX,part.CY),2.48f,strength,new(1f,.235f,.03f));
            }
        }
        if (bank == null) return;
        state.Battle = bank;
        bank.Time = now;
        bank.Gentle = gentle;
        bank.Tick = clock.Tick;
        if (count > 0) state.Material.SetShaderParameter("pulses",bank.Packed);
        if (count == bank.Sent) return;
        state.Material.SetShaderParameter("pulse_count",count);
        bank.Sent = count;
        if (log) GD.Print($"[CombatLight] ship={ship.Id} tick={clock.Tick} lights={count}");
    }
}
