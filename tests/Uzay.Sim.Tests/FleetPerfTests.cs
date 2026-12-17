using System.Diagnostics;
using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit.Abstractions;

namespace Uzay.Sim.Tests;

public class FleetPerfTests(ITestOutputHelper output)
{
    private static readonly ShipDesign Raider = ShipBuilder.Build(
        TestData.LoadBlueprint("pirate_raider"), TestData.LoadCatalog()).Design!;

    [Theory]
    [InlineData(10)]
    [InlineData(25)]
    [InlineData(50)]
    [InlineData(100)]
    public void FleetTiming(int count)
    {
        foreach (bool attack in new[] { false, true })
        {
            var first = Battle(count, attack, true);
            Assert.True(first.projectileTicks > 0);
            Assert.Equal(first, Battle(count, attack, false));
        }
    }

    // Same order, formation and fixed ticks each time. No elapsed-time thresholds on shared workers.
    private (int survivors, int projectileTicks, double hp, double x) Battle(int count, bool attack, bool log)
    {
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat())
        {
            PiratesEnabled = false, TrafficEnabled = false, EventsEnabled = false
        };
        for (int i = 0; i < count; i++)
        {
            int side = i % 2;
            var pos = new Vector2((side == 0 ? 1 : -1) * (10 + i / 20 * 8), (i / 2 % 10 - 5) * 8);
            bool wing = attack && side == 0 && i > 0;
            var s = sim.Spawn(Raider, pos, side == 0 ? MathF.PI : 0, side, wing ? AiKind.Wingman : AiKind.Pirate);
            if (wing) s.Order = FleetOrder.Attack;
            if (i == 0) sim.PlayerShipId = s.Id;
        }
        for (int i = 0; i < 15; i++) sim.Update(SimClock.StepSeconds);
        const int steps = 120;
        long alloc = GC.GetAllocatedBytesForCurrentThread();
        long start = Stopwatch.GetTimestamp();
        int shots = 0;
        for (int i = 0; i < steps; i++)
        {
            sim.Update(SimClock.StepSeconds);
            shots += sim.Projectiles.Count;
        }
        var ms = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        long bytes = GC.GetAllocatedBytesForCurrentThread() - alloc;
        var result = (sim.Ships.Count, shots, sim.Ships.Sum(s => (double)s.HullHp), sim.Ships.Sum(s => (double)s.Position.X));
        if (log)
            output.WriteLine($"measure {count} ships attack={attack} {ms / steps:F3} ms {bytes / steps} B/tick {result}");
        return result;
    }

    [Fact]
    public void GridPreservesCellAndSpawnOrderAcrossMovesAndEmptyRebuilds()
    {
        var sim = new Simulation();
        var east = sim.Spawn(Raider, new(40, 0));
        var north = sim.Spawn(Raider, new(-1, -40));
        var south = sim.Spawn(Raider, new(-2, 40));
        var next = sim.Spawn(Raider, new(-20, -5));
        var buffer = new List<Ship>();
        sim.Grid.Query(Vector2.Zero, FleetAi.AttackRange, buffer);
        Assert.Equal(new[] { north, next, south, east }, buffer);
        sim.Grid.Query(new(300, 300), 5, buffer);
        Assert.Equal(4, buffer.Count);
        east.Teleport(new(-400, -400), 0);
        sim.InvalidateGrid();
        buffer.Clear();
        sim.Grid.Query(new(-401, -401), 1, buffer);
        Assert.Same(east, Assert.Single(buffer));
        sim.Grid.Rebuild(Array.Empty<Ship>());
        buffer.Clear();
        sim.Grid.Query(Vector2.Zero, FleetAi.AttackRange, buffer);
        Assert.Empty(buffer);
    }

    [Fact]
    public void FindShipChecksIdAfterRemovals()
    {
        var sim = new Simulation();
        var ships = Enumerable.Range(0, 7).Select(i => sim.Spawn(Raider, new(i, 0))).ToArray();
        sim.Remove(ships[0]);
        sim.Remove(ships[3]);
        Assert.Null(sim.FindShip(ships[0].Id));
        Assert.Null(sim.FindShip(ships[3].Id));
        foreach (var ship in sim.Ships) Assert.Same(ship, sim.FindShip(ship.Id));
    }

    [Fact]
    public void RegroupOrdersKeepFirstEquidistantMate()
    {
        var sim = new Simulation();
        var weak = sim.Spawn(Raider, Vector2.Zero, 0, 1, AiKind.Pirate);
        weak.HullHp = weak.HullMax * .05f;
        sim.Spawn(Raider, new(0, 60), 0, 1, AiKind.Pirate);
        sim.Spawn(Raider, new(0, -60), 0, 1, AiKind.Pirate);
        sim.Spawn(Raider, new(15, 0));
        PirateAi.Think(weak, sim);
        Assert.Equal(MathF.PI / 2, weak.Control.TargetAngle);
        Assert.False(weak.Control.Fire);
    }

    [Fact]
    public void NewDesignRecalculatesHeatAndCrewEvenWithSameBlueprint()
    {
        var hull = Raider.Hull with { Layout = new[] { ".#aa", "#", "..." } };
        var revised = new ShipDesign(Raider.Blueprint, hull, Array.Empty<PlacedPart>(), Raider.Stats);
        Assert.Equal(4, hull.Width);
        Assert.Equal(4, hull.Cells);
        Assert.Equal(Heat.BaseCap + 4 * Heat.CapPerCell, Heat.Cap(revised));
        Assert.Equal(Heat.BaseCool + 4 * Heat.CoolPerCell, Heat.Cool(revised));
        Assert.NotEqual(Heat.Cap(Raider), Heat.Cap(revised));
        var sim = new Simulation();
        Assert.Equal(0, Crew.Needed(sim.Spawn(revised, Vector2.Zero)));
        Assert.Equal(Raider.Parts.Sum(p => Crew.Needed(p.Def)), Crew.Needed(sim.Spawn(Raider, Vector2.Zero)));
        var p = new Vector2(1, 2);
        Assert.Equal(p - new Vector2(2, 1.5f) - revised.Stats.CenterOfMass, revised.CellToLocal(p));
    }
}
