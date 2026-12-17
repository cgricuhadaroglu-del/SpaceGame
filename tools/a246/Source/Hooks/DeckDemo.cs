using Uzay.Sim;
using Uzay.Sim.Flight;
using Uzay.Sim.World;
using Cell = System.Numerics.Vector2;

namespace SpaceNext;

// Opt-in recording scenarios. Only orders, supply demand and local wear are
// staged. Routing, door movement, loads and work completion live in Uzay.Sim.
internal sealed class DeckDemo
{
    const int Second = SimClock.TicksPerSecond / 2;
    readonly Simulation sim;
    readonly Ship ship;
    readonly string mode;
    readonly Action<string>? report;
    readonly CrewAgent worker;
    readonly CrewAgent? partner;
    readonly int first, next, depot;
    readonly long start;
    int target, previousTask = -1, previousDeliveries;
    bool wasWorking;
    Cell previous, current, aim;

    internal static bool IsDrill(string flag) => flag is "--pilot-repair" or "--pilot-service"
        or "--pilot-cells" or "--pilot-shells" or "--pilot-watch" or "--pilot-shift";

    internal DeckDemo(Simulation simulation, Ship player, string flag, Action<string>? trace)
    {
        sim = simulation;
        ship = player;
        mode = flag;
        report = trace;
        sim.Clock.Speed = .5;
        start = sim.Clock.Tick;
        ship.Control = default;
        if (!Roster.Active(sim,ship) || ship.Agents is not { Count: > 0 } agents)
            throw new InvalidDataException("Poyraz needs active crew");
        foreach (var a in agents) Roster.SetOrders(sim, a.Member, new CrewOrders(0,0,0));
        var parts = ship.Design.Parts;
        int Room(int x, int y, string id)
        {
            int index = Doors.For(ship.Design).Owner[x,y];
            if (index < 0 || parts[index].Def.Id != id || !ship.IsPartAlive(index))
                throw new InvalidDataException($"Missing Poyraz {id} at {x},{y}");
            return index;
        }
        (first, next, depot) = mode switch
        {
            "--pilot-repair" => (Room(7,7,"reactor_small"),Room(3,4,"shield_generator"),-1),
            "--pilot-service" => (Room(3,7,"cargo_bay"),-1,-1),
            "--pilot-shells" => (Room(10,2,"cannon"),-1,Room(6,4,"missile_magazine")),
            "--pilot-cells" => (Room(17,7,"laser"),-1,Room(6,7,"reactor_small")),
            "--pilot-watch" => (Room(17,5,"laser"),Room(10,10,"cannon"),-1),
            "--pilot-shift" => (Room(17,5,"laser"),-1,-1),
            _ => throw new ArgumentOutOfRangeException(nameof(flag))
        };
        var role = depot >= 0 ? CrewRole.Hauler : mode is "--pilot-watch" or "--pilot-shift"
            ? CrewRole.Gunner : CrewRole.Engineer;
        var team = agents.Where(a => a.Role == role && a.Member >= 0)
            .OrderBy(a => Cell.DistanceSquared(a.Pos,new Cell(9.5f,depot < 0 || mode=="--pilot-cells" ? 7.5f : 5.5f)))
            .ToArray();
        worker = team.First();
        if (next >= 0) partner = team[1];
        if (depot >= 0 && CrewDispatch.FindSource(ship.Design,first,ship,depot) != depot)
            throw new InvalidDataException($"Invalid Poyraz supply link {depot} -> {first}");
        Logistics.State(ship);
        target = first;
        previous = current = aim = LookAt(0f);
        report?.Invoke($"[Deck] mode={mode} worker={worker.Member} partner={partner?.Member} target={first} depot={depot}");
        sim.Stepped += Step;
    }

    Cell LookAt(float seconds)
    {
        if (mode == "--pilot-watch")
        {
            float u = Math.Clamp((seconds-3f)/12f,0f,1f);
            return new Cell(10.75f,6.29f+.42f*u*u*(3-2*u));
        }
        if (mode is "--pilot-repair" or "--pilot-service")
            return Cell.Lerp(worker.Pos,ship.Design.Parts[target].CellCenter,.61f);
        return worker.Pos;
    }

    internal Cell Center => Cell.Lerp(previous,current,(float)sim.Clock.Alpha);
    internal float Height => mode switch
    {
        "--pilot-service" => 4.4f, "--pilot-shells" => 5.3f, "--pilot-watch" => 6.1f,
        "--pilot-repair" => 5.6f, _ => 5.9f
    };

    void StartRepair(int index, float fraction)
    {
        target = index;
        var room = ship.Design.Parts[index];
        // Equipment wear without a projectile, ignition roll or hull breach.
        ship.PartHp[index] = room.Def.Hp * fraction;
        Logistics.State(ship).SinceHit = 0;
        var orders = new CrewOrders(0,3,0).Assign(room);
        Roster.SetOrders(sim,worker.Member,orders);
        if (partner != null) Roster.SetOrders(sim,partner.Member,orders);
    }

    void Step(long tick)
    {
        int t = (int)(tick - start);
        if (ship.Destroyed || sim.PlayerShip != ship || t > 42*Second)
        {
            sim.Stepped -= Step;
            return;
        }
        var parts = ship.Design.Parts;
        if (depot >= 0)
        {
            var log = Logistics.State(ship);
            if (t == Second)
            {
                log.Buffer[first] = 1;
                Roster.SetOrders(sim,worker.Member,new CrewOrders(3,0,0).From(parts[depot]).Assign(parts[first]));
            }
            else if (t > Second && ship.Deliveries != previousDeliveries)
            {
                report?.Invoke($"[Deck] tick={t} deliveries={ship.Deliveries} station={first} buffer={log.Buffer[first]:F1}");
                previousDeliveries = ship.Deliveries;
                if (t < 30*Second) log.Buffer[first] = 1;
            }
        }
        else if (mode == "--pilot-repair")
        {
            if (t == Second) StartRepair(first,.83f);
            if (t == 13*Second) StartRepair(next,.84f);
        }
        else if (mode == "--pilot-service")
        {
            if (t == Second) StartRepair(first,.86f);
        }
        else
        {
            if (t == (partner == null ? 2 : 5)*Second)
                Roster.SetOrders(sim,worker.Member,new CrewOrders(0,0,3).Assign(parts[first]));
            if (partner != null && t == 8*Second)
                Roster.SetOrders(sim,partner.Member,new CrewOrders(0,0,3).Assign(parts[next]));
            if (t == (partner == null ? 10 : 12)*Second)
                Roster.SetOrders(sim,worker.Member,new CrewOrders(0,0,0));
            if (partner != null && t == 14*Second)
                Roster.SetOrders(sim,partner.Member,new CrewOrders(0,0,0));
        }

        // Two low-pass stages in fixed steps. Interpolate only the camera in
        // rendered frames, so a pause or change of recording FPS cannot drift.
        previous = current;
        aim = Cell.Lerp(aim,LookAt(t/(float)Second),.32f);
        current = Cell.Lerp(current,aim,.28f);
        if (report == null) return;
        bool working = worker.Path == null && worker.Task is 3 or 4;
        if (t%Second == 0 || worker.Task != previousTask || working != wasWorking)
        {
            previousTask = worker.Task;
            wasWorking = working;
            var member = Roster.Member(sim,worker.Member);
            report($"[Deck] tick={t} task={worker.Task} working={working} load={worker.Carry} " +
                   $"pos={worker.Pos.X:F1},{worker.Pos.Y:F1} room={parts[target].Def.Id} " +
                   $"hp={ship.PartHp[target]:F2}/{parts[target].Def.Hp} repairs={member?.Repairs}");
        }
    }
}
