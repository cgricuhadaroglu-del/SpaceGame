using System.Diagnostics;
using System.Numerics;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit.Abstractions;

namespace Uzay.Sim.Tests;

public class DeckCombatPerfTests(ITestOutputHelper output)
{
    static readonly ShipDesign Design = Load();
    static ShipDesign Load()
    {
        var file = Path.Combine(TestData.DataDir, "..", "..", "tests", "Uzay.Sim.Tests", "Fixtures", "fleet-contract.json");
        var bp = GameCatalog.Parse<Blueprint[]>(File.ReadAllText(file), file).Single(x => x.Id == "deck_poyraz");
        return ShipBuilder.Build(bp, Round5Tests.Cat).Design!;
    }

    static (Vector2 from, Vector2 to)[] Deliveries() =>
        (from i in Enumerable.Range(0, Design.Parts.Count)
         where CrewDispatch.Consumer(Design.Parts[i].Def)
         let source = CrewDispatch.FindSource(Design, i)
         where source >= 0
         select (Design.Parts[source].CellCenter, Design.Parts[i].CellCenter)).ToArray();

    // Repeatable work and checksum. Compare medians, never gate correctness on host speed.
    void Measure(string name, int count, Func<int, int> run)
    {
        int rounds = Environment.GetEnvironmentVariable("UZAY_BENCH") == "1" ? 7 : 1;
        if (rounds == 1) count = Math.Min(32, count);
        int Batch()
        {
            int sum = 0;
            for (int i = 0; i < count; i++) sum += run(i);
            return sum;
        }
        int expected = Batch();
        Assert.True(expected > 0);
        var times = new double[rounds];
        var bytes = new long[rounds];
        for (int i = 0; i < rounds; i++)
        {
            long before = GC.GetAllocatedBytesForCurrentThread(), start = Stopwatch.GetTimestamp();
            int actual = Batch();
            times[i] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            bytes[i] = GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.Equal(expected, actual);
        }
        Array.Sort(times);
        Array.Sort(bytes);
        output.WriteLine($"measure {name} x{count} {times[rounds/2]:F3} ms {bytes[rounds/2]} B checksum={expected}");
    }

    [Fact]
    public void MeasureDeckAndSalvo()
    {
        var routes = Deliveries();
        Assert.NotEmpty(routes);
        Measure("route", 8192, i =>
        {
            var (from, to) = routes[i % routes.Length];
            return Logistics.Path(Design, from, to, true).Count;
        });

        var sim = new Simulation();
        var ship = sim.Spawn(Design, Vector2.Zero);
        var state = Logistics.State(ship);
        ship.Agents = [];
        for (int i = 0; i < 16; i++)
            ship.Agents.Add(new() { Pos = Roster.HomeOf(ship, i, 16), Role = CrewRole.Hauler });
        Measure("16 idle haulers", 2048, _ =>
        {
            foreach (var a in ship.Agents) a.Wait = 0;
            Roster.Step(sim, ship, state, 1f / 60);
            int resting = 0;
            foreach (var a in ship.Agents) if (a.Task == 0 && a.Wait > 0) resting++;
            return resting;
        });

        var arena = new Simulation();
        for (int i = 0; i < 96; i++)
            arena.CurrentSystem.Asteroids.Add(new() { Position = new(i * 75 - 3000, i % 2 == 0 ? -90 : 90), Radius = 10, Good = "iron" });
        var shots = (List<Projectile>)arena.Projectiles;
        var salvo = Enumerable.Range(0, 1024).Select(i => new Projectile
            { Position = new(i * 10 - 5000, 0), Velocity = new(120, 0) }).ToArray();
        Measure("1024 shots 96 rocks", 256, _ =>
        {
            shots.Clear();
            for (int i = 0; i < salvo.Length; i++)
            {
                salvo[i].Life = (i & 1) == 0 ? 0.01f : 1;
                salvo[i].Position = new(i * 10 - 5000, 0);
                shots.Add(salvo[i]);
            }
            CombatModel.StepProjectiles(arena, 1f / 60);
            return shots.Count;
        });
    }

    [Fact]
    public void PathsAreIndependentAcrossHullsAndMixedSearches()
    {
        var routes = Deliveries();
        Assert.NotEmpty(routes);
        var other = Round5Tests.D("light_scout");
        foreach (var (from, to) in routes)
        {
            var first = Logistics.Path(Design, from, to, true);
            var expected = first.ToArray();
            Assert.NotEmpty(expected);
            Assert.Equal(to, expected[^1]);
            Assert.Empty(Logistics.Path(Design, new(-5, -5), to, true));
            Assert.Single(Logistics.Path(Design, from, from, true));
            Logistics.Path(other, Vector2.Zero, new(200, 200));
            Logistics.Path(Design, to, from, true);
            Assert.Equal(expected, first);
            first.Clear();
            Assert.Equal(expected, Logistics.Path(Design, from, to, true));
        }
    }

    [Fact]
    public void DispatchHonorsPartOrderDamageAndReservationsAcrossSisterShips()
    {
        var sim = new Simulation();
        var first = sim.Spawn(Design, Vector2.Zero);
        var second = sim.Spawn(Design, new(50, 0));
        var start = Deliveries()[0].from;
        var candidates = Enumerable.Range(0, Design.Parts.Count)
            .Where(i => CrewDispatch.Consumer(Design.Parts[i].Def)
                && Doors.For(Design).Connected(start, Design.Parts[i].CellCenter)
                && CrewDispatch.FindSource(Design, i, first) >= 0).ToArray();
        Assert.True(candidates.Length >= 3);
        foreach (var ship in new[] { first, second })
        {
            var state = Logistics.State(ship);
            state.Incoming = new float[Design.Parts.Count];
            foreach (var i in candidates) state.Buffer[i] = 0;
            ship.Agents = [new() { Pos = start, Role = CrewRole.Hauler }];
            if (ship == second)
            {
                ship.PartHp[candidates[0]] = 0;
                state.Incoming[candidates[1]] = 1;
            }
            Roster.Step(sim, ship, state, 1f/60);
            var runner = Assert.Single(ship.Agents);
            Assert.Equal(ship == first ? candidates[0] : candidates[2], runner.Part);
            Assert.Equal(1, state.Incoming[runner.Part]);
        }
        var home = Roster.HomeOf(first, 0, 1);
        foreach (int i in Enumerable.Range(0, Design.Parts.Count))
            if (Roster.Berths(second, i) > 0) second.PartHp[i] = 0;
        Assert.Equal(new Vector2(Design.Hull.Width / 2f - .3f, Design.Hull.Height / 2f - .3f), Roster.HomeOf(second, 0, 1));
        Assert.Equal(home, Roster.HomeOf(first, 0, 1));
    }

    [Theory]
    [InlineData(0, 128)]
    [InlineData(32, 7)]
    [InlineData(32, 512)]
    public void SalvoMatchesBruteForceAfterReplacingRocks(int rockCount, int shotCount)
    {
        var arena = new Simulation();
        var rocks = arena.CurrentSystem.Asteroids;
        for (int i = 0; i < rockCount; i++)
            rocks.Add(new() { Position = new((i - 16) * 64, -32), Radius = 5, Good = "iron" });
        var shots = (List<Projectile>)arena.Projectiles;
        for (int pass = 0; pass < 3; pass++)
        {
            if (pass > 0 && rockCount > 0)
                rocks[0] = new() { Position = new(30, -32), Radius = pass == 1 ? 5 : 80, Good = "iron" };
            var live = new List<Projectile>();
            var hits = new List<CombatEvent>();
            int previousEvents = arena.Events.Count;
            shots.Clear();
            for (int i = 0; i < shotCount; i++)
            {
                // Negative coordinates, cell edges and ships' last tick of fire.
                var to = new Vector2((i % 32 - 16) * 64 + i / 32 - 2, -32);
                if (i == 2) to = new(29, -33);
                var shot = new Projectile { WeaponId = i.ToString(), Position = to - Vector2.UnitX,
                    Velocity = new(60, 0), Life = i % 3 == 0 ? 1f / 60 : 2 };
                shots.Add(shot);
                if (rocks.Any(a => Vector2.DistanceSquared(a.Position, to) < a.Radius * a.Radius * .8f))
                    hits.Add(new(CombatEventKind.Hit, to, 0, -1, shot.Type, shot.WeaponId));
                else if (shot.Life > 1f / 60) live.Add(shot);
            }
            CombatModel.StepProjectiles(arena, 1f / 60);
            hits.Reverse();
            Assert.Equal(hits, arena.Events.Skip(previousEvents));
            Assert.Equal(live, shots);
        }
    }
}
