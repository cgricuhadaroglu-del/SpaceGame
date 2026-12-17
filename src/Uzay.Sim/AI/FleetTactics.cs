using System.Numerics;
using System.Runtime.CompilerServices;
using Uzay.Sim.Flight;
using Uzay.Sim.World;

namespace Uzay.Sim.AI;

public enum FleetManeuver : byte { None, Left, Right, Line, Regroup }

public readonly record struct FleetStatus(int Left, int Right, int Line, int Regroup, Vector2 Center)
{
    public int Active => Left + Right + Line + Regroup;
    public bool Engaged => Active > 0;
}

/// <summary>One local fleet action per system. Only steering changes; targeting,
/// detection, fire arcs, scripted orders and weapon cooldowns stay with the pilots.</summary>
public static class FleetTactics
{
    const int Minimum = 6, MaxShips = 256;
    const float Radius = 128;
    static readonly ConditionalWeakTable<Simulation, Board> Boards = new();

    // Only ordinary opposing NPC wings, or the current armada and its defenders.
    // Standalone quest spawns cannot join an ongoing armada.
    static bool CanJoin(Simulation sim, Ship ship)
    {
        if ((uint)ship.Faction > 1 || ship.Id == sim.PlayerShipId || ship.MaxWeaponRange <= 0 ||
            ship.AiRole.HasValue || ship.Destroyed || ship.Disabled || ship.Surrendered || ship.Routed ||
            ship.Camp != 0 || ship.Leader || ship.Nemesis || ship.Elite || ship.GuardStation != null ||
            ship.Intent is not (Intent.None or Intent.Attack)) return false;
        if (sim.Mech.Big is { } wave)
            return wave.System == sim.CurrentSystem.Id && (ship.Faction == 0
                ? ship.Ai == AiKind.Patrol && ship.PatrolLife > 0
                : ship.Ai == AiKind.Pirate && BigBattle.IsArmada(sim,ship.Band));
        return ship.Ai == AiKind.Pirate && ship.Band == 0;
    }

    sealed class Wing
    {
        public int Count;
        public Vector2 Center, Forward, Across;
        public float Spread;
        public FleetStatus Status;
        public void Reset()
        {
            Count = 0;
            Center = default;
            Spread = 0;
            Status = default;
        }
    }

    sealed class Board
    {
        public readonly Wing[] Wings = [new(),new()];
        public readonly Dictionary<int,FleetManeuver> Orders = new(MaxShips);
        public bool Started, InContact;
        public int Searches;
        public Vector2 Origin;
        public int SystemId;

        public Board(Simulation sim) => sim.Stepped += Finish;

        // Clock.Tick already refers to the final substep of a batched update.
        // The step callback is what makes processing independent of frame rate.
        void Finish(long tick)
        {
            if (!Started && Orders.Count > 0)
            {
                Orders.Clear();
                Wings[0].Reset();
                Wings[1].Reset();
            }
            Started = false;
            Searches = 0;
        }

        public void Prepare(Simulation sim, Vector2 origin)
        {
            Started = true;
            Searches++;
            SystemId = sim.CurrentSystem.Id;
            Origin = origin;
            InContact = false;
            Orders.Clear();
            Wings[0].Reset();
            Wings[1].Reset();
            var local = sim.QueryBuffer;
            local.Clear();
            sim.Grid.Query(origin,Radius,local);
            int n = 0;
            for (int i=0; i<local.Count; ++i)
            {
                var s = local[i];
                if (!CanJoin(sim,s) || Vector2.DistanceSquared(origin,s.Position)>Radius*Radius) continue;
                var wing = Wings[s.Faction];
                wing.Center += s.Position;
                wing.Count++;
                local[n++] = s;
            }
            if (Wings[0].Count < Minimum || Wings[1].Count < Minimum) return;
            foreach (var wing in Wings) wing.Center /= wing.Count;
            var delta = Wings[1].Center - Wings[0].Center;
            if (delta.LengthSquared() < 9 || delta.LengthSquared() > 120*120) return;
            Wings[0].Forward = Vector2.Normalize(delta);
            Wings[1].Forward = -Wings[0].Forward;
            foreach (var wing in Wings)
            {
                wing.Across = new(-wing.Forward.Y,wing.Forward.X);
                wing.Status = new(0,0,0,0,wing.Center);
            }
            for (int i=0;i<n;++i)
            {
                var s = local[i];
                var wing = Wings[s.Faction];
                wing.Spread += MathF.Abs(Vector2.Dot(wing.Across,s.Position-wing.Center));
            }
            foreach (var wing in Wings) wing.Spread = MathF.Max(3,wing.Spread/wing.Count);
            InContact = true;
        }
    }

    public static FleetStatus Status(Simulation sim, int faction) =>
        (uint)faction <= 1 && Boards.TryGetValue(sim,out var b) && b.SystemId==sim.CurrentSystem.Id
            ? b.Wings[faction].Status : default;

    public static FleetManeuver Maneuver(Simulation sim, Ship ship) =>
        Boards.TryGetValue(sim,out var b) && b.SystemId==sim.CurrentSystem.Id &&
        b.Orders.TryGetValue(ship.Id,out var mode) ? mode : FleetManeuver.None;

    internal static void Steer(Ship ship, Ship target, Simulation sim)
    {
        if (sim.Ships.Count < Minimum*2 || !CanJoin(sim,ship) || (uint)target.Faction>1 ||
            ship.Faction == target.Faction || Vector2.DistanceSquared(ship.Position,target.Position)>120*120) return;
        var board = Boards.GetValue(sim,static s=>new Board(s));
        // An isolated duel may be processed first. Bound the search for another
        // engagement and never replace an established formation mid-step.
        var origin = (ship.Position+target.Position)*.5f;
        if (!board.Started || (!board.InContact && board.Searches < 3 &&
            Vector2.DistanceSquared(origin,board.Origin) > Radius*Radius))
            board.Prepare(sim,origin);
        if (!board.InContact || board.Orders.Count>=MaxShips ||
            Vector2.DistanceSquared(ship.Position,board.Origin)>Radius*Radius ||
            board.Orders.ContainsKey(ship.Id)) return;
        var own = board.Wings[ship.Faction];
        var enemy = board.Wings[1-ship.Faction];
        var at = ship.Position-own.Center;
        float depth = Vector2.Dot(own.Forward,at);
        float side = Vector2.Dot(own.Across,at);
        float drift = Vector2.Dot(own.Across,ship.Velocity);
        float closing = Vector2.Dot(own.Forward,ship.Velocity);
        ref var c = ref ship.Control;
        float forward, lateral;
        FleetManeuver mode;
        var status = own.Status;
        if (ship.HullHp < ship.HullMax*.35f && ship.Style is not ("kul" or "orgu"))
        {
            // Reverse into separate slots behind the centre, keeping guns trained.
            mode = FleetManeuver.Regroup;
            forward = (-depth-16-ship.Design.Radius-.67f*closing)/10;
            lateral = (Math.Clamp(side,-own.Spread,own.Spread)-side-.65f*drift)/9;
            own.Status = status with { Regroup=status.Regroup+1 };
        }
        else if (MathF.Abs(side) > own.Spread*.82f && PirateAi.RoleOf(ship)!=PirateRole.Sniper)
        {
            // Outside files take the shoulder, then turn in past the enemy flank.
            float sign = MathF.Sign(side);
            float gap = Vector2.Dot(own.Forward,enemy.Center-ship.Position);
            float width = Math.Clamp(enemy.Spread*1.72f + 10,12,62);
            width *= .56f+.44f*Math.Clamp(gap/18,0,1);
            lateral = (sign*width-side-.65f*drift)/8;
            forward = (gap-8-.57f*closing)/15;
            mode = side<0 ? FleetManeuver.Left : FleetManeuver.Right;
            own.Status = side<0 ? status with { Left=status.Left+1 } : status with { Right=status.Right+1 };
        }
        else
        {
            // Preserve the role's firing distance in the line. Damp the common
            // slide caused by alternating actor IDs in two interleaved fleets.
            c.Strafe = Math.Clamp(-drift*.23f + c.Strafe*.18f,-1f,1f);
            board.Orders.Add(ship.Id,FleetManeuver.Line);
            own.Status = status with { Line=status.Line+1 };
            return;
        }
        var desired = own.Forward*Math.Clamp(forward,-1f,1f) + own.Across*Math.Clamp(lateral,-1f,1f);
        var facing = new Vector2(MathF.Cos(ship.Angle),MathF.Sin(ship.Angle));
        c.Thrust = Math.Clamp(Vector2.Dot(facing,desired),-1f,1f);
        c.Strafe = Math.Clamp(facing.X*desired.Y-facing.Y*desired.X,-1f,1f);
        board.Orders.Add(ship.Id,mode);
    }
}
