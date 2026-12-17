using System.Numerics;
using System.Runtime.CompilerServices;
using Uzay.Sim.Flight;
using Uzay.Sim.World;

namespace Uzay.Sim.AI;

public enum FleetManeuver : byte { None, Left, Right, Line, Regroup, Cover }
public enum FleetObjective : byte { None, Line, Exposed, Breach, Wounded }

public readonly record struct FleetStatus(int Left, int Right, int Line, int Regroup, Vector2 Center)
{
    // Subsets of the flanks and line, never additional ships.
    public int Pincer { get; init; }
    public int Pressure { get; init; }
    public int? FocusId { get; init; }
    public FleetObjective Objective { get; init; }
    public int Cover { get; init; }
    public int Standoff { get; init; }
    public int Active => Left + Right + Line + Regroup + Cover;
    public bool Engaged => Active > 0;
}

/// <summary>One local fleet action per system. Pilots share an objective, but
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

    // A short reverse while the gun cools or a shield is down is distinct
    // from a strategic retreat. This does not spend a fleet recall or a rally.
    static bool NeedsRelief(Ship s) => s.Style is not ("kul" or "orgu") &&
        (s.HullHp < s.HullMax*.35f || s.Overheated || s.Suppression >= .68f ||
         s.ShieldMax > 0 && s.Shield <= 0 && s.ShieldBreakTimer > 0 && s.Suppression >= .25f);

    sealed class Wing
    {
        public int Count;
        public Vector2 Center, Forward, Across;
        public float Spread;
        public FleetStatus Status;
        public Ship? Focus, Withdrawing, Cover;
        public FleetObjective Objective;
        public float BestCost, Risk, CoverCost;
        public void Reset()
        {
            Count = 0;
            Center = default;
            Spread = 0;
            Focus = Withdrawing = Cover = null;
            Objective = FleetObjective.None;
            Risk = float.NegativeInfinity;
            BestCost = CoverCost = float.PositiveInfinity;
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
                float lateral = MathF.Abs(Vector2.Dot(wing.Across,s.Position-wing.Center));
                wing.Spread += lateral;
                // Mark an exposed ship in the opposing line. Evaluate once per tick,
                // with a stable tie-break independent of spatial query order.
                float depth = Vector2.Dot(wing.Forward,s.Position-wing.Center);
                float hp = s.HullHp/MathF.Max(1,s.HullMax);
                if (NeedsRelief(s))
                {
                    float risk = depth - 22*hp + 8*s.Suppression;
                    if (risk > wing.Risk || risk == wing.Risk && s.Id < wing.Withdrawing?.Id)
                    {
                        wing.Risk = risk;
                        wing.Withdrawing = s;
                    }
                }
                var attacker = Wings[1-s.Faction];
                bool breach = s.ShieldMax > 0 && s.Shield <= 0 && s.ShieldBreakTimer > 0;
                bool exposed = depth > MathF.Max(10,2*s.Design.Radius + 3);
                float cost = .45f*lateral + .35f*Vector2.Distance(attacker.Center,s.Position)
                    + 18*hp + 6*s.Shield/MathF.Max(1,s.ShieldMax)
                    - (breach ? 12 : 0) - (exposed ? 7 : 0);
                if (cost < attacker.BestCost || cost == attacker.BestCost && s.Id < attacker.Focus?.Id)
                {
                    attacker.BestCost = cost;
                    attacker.Focus = s;
                    attacker.Objective = breach ? FleetObjective.Breach : hp < .72f ? FleetObjective.Wounded
                        : exposed ? FleetObjective.Exposed : FleetObjective.Line;
                }
            }
            // One nearby combat-ready pilot takes the exposed shoulder. Do
            // not drain both flanks or move an entire wing behind a casualty.
            if (Wings[0].Withdrawing != null || Wings[1].Withdrawing != null)
            for (int i=0;i<n;++i)
            {
                var pilot = local[i];
                var wing = Wings[pilot.Faction];
                if (wing.Withdrawing is not {} hurt || pilot == hurt || pilot.HullHp < pilot.HullMax*.62f ||
                    pilot.Suppression > .38f || NeedsRelief(pilot) || PirateAi.RoleOf(pilot) == PirateRole.Sniper)
                    continue;
                float cost = Vector2.DistanceSquared(pilot.Position,hurt.Position);
                if (cost > 36*36 || cost > wing.CoverCost || cost == wing.CoverCost && pilot.Id > wing.Cover?.Id)
                    continue;
                wing.Cover = pilot;
                wing.CoverCost = cost;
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

    static Board? Formation(Ship ship, Ship target, Simulation sim)
    {
        if (sim.Ships.Count < Minimum*2 || !CanJoin(sim,ship) || (uint)target.Faction>1 ||
            ship.Faction == target.Faction || Vector2.DistanceSquared(ship.Position,target.Position)>120*120) return null;
        var board = Boards.GetValue(sim,static s=>new Board(s));
        // An isolated duel may be processed first. Bound the search for another
        // engagement and never replace an established formation mid-step.
        var origin = (ship.Position+target.Position)*.5f;
        if (!board.Started || (!board.InContact && board.Searches < 3 &&
            Vector2.DistanceSquared(origin,board.Origin) > Radius*Radius))
            board.Prepare(sim,origin);
        if (!board.InContact || board.Orders.Count>=MaxShips ||
            Vector2.DistanceSquared(ship.Position,board.Origin)>Radius*Radius ||
            board.Orders.ContainsKey(ship.Id)) return null;
        return board;
    }

    // Resolve the objective before the pilot computes lead, fire arcs and range.
    // An immediate threat or a target outside this pilot's sensors takes priority.
    internal static Ship Coordinate(Ship ship, Ship target, Simulation sim, out bool formed, bool obeyLeader=false)
    {
        var board = Formation(ship,target,sim);
        formed = board != null;
        if (obeyLeader || board?.Wings[ship.Faction].Focus is not {} focus || target == focus ||
            !CanJoin(sim,target) || !CanJoin(sim,focus)) return target;
        float nearby = MathF.Max(ship.MaxWeaponRange*.35f,ship.Design.Radius+target.Design.Radius+2);
        if (Vector2.DistanceSquared(ship.Position,target.Position) < nearby*nearby) return target;
        float sight = 120*Nebulae.DetectFactor(sim,focus)*Celestials.DetectFactor(sim,focus)
            * SpaceWeather.Visibility(sim.CurrentSystem,focus.Position) * MathF.Min(1,Round21.StarSensor(sim));
        return Vector2.DistanceSquared(ship.Position,focus.Position) <= sight*sight ? focus : target;
    }

    internal static void Steer(Ship ship, Ship target, Simulation sim)
    {
        if (Formation(ship,target,sim) is not {} board) return;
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
        bool coordinated = own.Focus == target;
        if (coordinated) status = status with { FocusId=target.Id, Objective=own.Objective };
        var relative = target.Position-ship.Position;
        float gap = Vector2.Dot(own.Forward,relative);
        float offset = Vector2.Dot(own.Across,relative);
        float approach = closing-Vector2.Dot(own.Forward,target.Velocity);
        float slip = drift-Vector2.Dot(own.Across,target.Velocity);
        float clearance = ship.Design.Radius+target.Design.Radius+3;
        float range = ship.MaxWeaponRange;
        var role = PirateAi.RoleOf(ship);
        if (NeedsRelief(ship))
        {
            // Reverse into separate slots behind the centre, keeping guns trained.
            mode = FleetManeuver.Regroup;
            float safeGap = MathF.Max(clearance*2,range*.92f);
            float toReserve = -depth-16-ship.Design.Radius-.67f*closing;
            forward = MathF.Min(toReserve,gap-safeGap-.6f*approach)/10;
            lateral = (Math.Clamp(side,-own.Spread,own.Spread)-side-.65f*drift)/9;
            // An enemy that slipped behind the line can block the reserve.
            // Open a gap away from that ship before trying to return to formation.
            if (relative.LengthSquared()<safeGap*safeGap && gap<clearance)
            {
                float scale = 1/MathF.Max(1,relative.Length());
                forward = -gap*scale;
                lateral = -offset*scale;
            }
            own.Status = status with { Regroup=status.Regroup+1 };
        }
        else if (own.Cover == ship && own.Withdrawing is {} hurt && CanJoin(sim,hurt) &&
                 NeedsRelief(hurt) && gap > clearance)
        {
            mode = FleetManeuver.Cover;
            var toMate = hurt.Position - ship.Position;
            float stagger = ship.Design.Radius + hurt.Design.Radius + 2;
            // Move alongside the retreat lane before crossing in front. Avoid
            // the enemy collision envelope and keep the weapon lead unchanged.
            float lane = Vector2.Dot(toMate,own.Across);
            float lead = Vector2.Dot(toMate,own.Forward);
            float sign = lane == 0 ? (ship.Id%2==0 ? 1 : -1) : -MathF.Sign(lane);
            forward = MathF.Min(lead + stagger - .52f*closing, gap-clearance-.65f*approach)/8;
            lateral = (lane + sign*stagger*(lead>0 ? 1 : .55f) - .62f*drift)/8;
            own.Status = status with { Cover=status.Cover+1 };
        }
        else if (role == PirateRole.Sniper && gap > 0)
        {
            // Predict closure along the actual firing axis. A fast pursuer
            // warrants braking before the old fixed inner-distance threshold.
            mode = FleetManeuver.Line;
            float distance = relative.Length();
            float radialSpeed = (gap*approach + offset*slip)/distance;
            float standoff = MathF.Max(clearance,range*.83f);
            float drive = Math.Clamp((distance-standoff-.8f*radialSpeed)/8,-1f,1f);
            forward = drive*gap/distance;
            lateral = drive*offset/distance - Math.Clamp(drift*.22f,-.38f,.38f);
            own.Status = status with { Line=status.Line+1, Standoff=status.Standoff+1 };
        }
        else if (MathF.Abs(side) > own.Spread*.82f && role!=PirateRole.Sniper)
        {
            // Fan out on approach, then hook inward around the actual moving
            // objective. Offset the files so the outer ships pass its shoulder.
            float sign = MathF.Sign(side);
            float file = Math.Clamp(MathF.Abs(side)/own.Spread-1,0,1);
            float fan = Math.Clamp((gap-8)/24,0,1);
            float opening = Math.Clamp(enemy.Spread*1.72f+10,12,62);
            float radius = MathF.Max(clearance,range*(.52f+.22f*file));
            float width = opening*fan+radius*(1-fan);
            lateral = (sign*width + offset*(1-fan)-side*fan-.65f*slip)/8;
            forward = (gap+radius*(file-.5f)*.65f-.57f*approach)/15;
            if (coordinated) status = status with { Pincer=status.Pincer+1 };
            mode = side<0 ? FleetManeuver.Left : FleetManeuver.Right;
            own.Status = side<0 ? status with { Left=status.Left+1 } : status with { Right=status.Right+1 };
        }
        else
        {
            mode = FleetManeuver.Line;
            // Pin a vulnerable opponent from the front, leaving the edges to
            // the two wings. Snipers and detached pilots retain role distances.
            bool push = coordinated && role != PirateRole.Sniper &&
                (target.Shield<=0 || target.HullHp<target.HullMax*.72f || own.Count>enemy.Count ||
                 own.Objective==FleetObjective.Exposed);
            if (!push)
            {
                c.Strafe = Math.Clamp(-drift*.23f+c.Strafe*.18f,-1f,1f);
                board.Orders.Add(ship.Id,mode);
                own.Status = status with { Line=status.Line+1 };
                return;
            }
            float standoff = MathF.Max(clearance,range*(role==PirateRole.Brawler ? .36f : .50f));
            forward = (gap-standoff-.65f*approach)/9;
            lateral = (offset+side-.65f*slip)/10;
            own.Status = status with { Line=status.Line+1, Pressure=status.Pressure+1 };
        }
        var desired = own.Forward*Math.Clamp(forward,-1f,1f) + own.Across*Math.Clamp(lateral,-1f,1f);
        var facing = new Vector2(MathF.Cos(ship.Angle),MathF.Sin(ship.Angle));
        c.Thrust = Math.Clamp(Vector2.Dot(facing,desired),-1f,1f);
        c.Strafe = Math.Clamp(facing.X*desired.Y-facing.Y*desired.X,-1f,1f);
        board.Orders.Add(ship.Id,mode);
    }
}
