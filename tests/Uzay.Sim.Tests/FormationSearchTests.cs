using System.Diagnostics;
using System.Numerics;
using SpaceNext;
using Uzay.Sim.AI;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit.Abstractions;

namespace Uzay.Sim.Tests;

public class FormationSearchTests(ITestOutputHelper output)
{
    static readonly ShipDesign Raider = Make("pirate_raider");
    static ShipDesign Make(string id) =>
        ShipBuilder.Build(TestData.LoadBlueprint(id), TestData.LoadCatalog()).Design!;

    [Fact]
    public void SparseSearchRetainsSignedCellOrderAndSpawnOrder()
    {
        var sim = new Simulation();
        var viewer = sim.Spawn(Raider, Vector2.Zero);
        var a = sim.Spawn(Raider, new(-20, 1), faction: 1);
        var b = sim.Spawn(Raider, new(-20, -1), faction: 2);
        var c = sim.Spawn(Raider, new(-20, 1), faction: 3);
        sim.Spawn(Raider, new(-1000, -1000));
        sim.Spawn(Raider, new(1000, 1000));
        var list = new List<Ship>();
        sim.Grid.Query(Vector2.Zero, 500, list);
        Assert.Equal(new[] { b, a, c, viewer }, list);
        // The focus rule keeps the first tie. Nearest-hostile chooses the last.
        Assert.Same(b, PirateAi.FocusTarget(viewer, sim));
        Assert.Same(c, CombatModel.FindNearestHostile(viewer, sim, 500));
        a.Disabled = true;
        c.Destroyed = true;
        Assert.Same(b, CombatModel.FindNearestHostile(viewer, sim, 500));
    }

    [Theory]
    [InlineData(48)]
    [InlineData(1650)]
    public void CommonAndMixedBucketsMatchTheFullScanAfterRebuild(int span)
    {
        var sim = new Simulation();
        var rng = new Random(236);
        Vector2 Next() => new(rng.Next(-span, span), rng.Next(-span, span));
        for (int i = 0; i < 110; i++)
        {
            var ship = sim.Spawn(Raider, Next(), faction: i % 4);
            ship.Disabled = i % 9 == 6;
            ship.HullHp = ship.HullMax * (.35f + .05f * (i % 12));
        }
        for (int step = 0; step < 4; step++)
        {
            foreach (var ship in sim.Ships) ship.Teleport(Next(), 0);
            sim.InvalidateGrid();
            var order = sim.Ships.Where(s => !s.Destroyed && !s.Disabled)
                .OrderBy(s => MathF.Floor(s.Position.X / SpatialGrid.Cell))
                .ThenBy(s => MathF.Floor(s.Position.Y / SpatialGrid.Cell)).ToArray();
            foreach (var viewer in sim.Ships)
            {
                float range = (step % 2 == 0 ? 120 : FleetAi.AttackRange);
                float max = range * Round21.StarSensor(sim);
                float limit = max * max, fraction = 2;
                Ship? focus = null, nearest = null;
                foreach (var other in order)
                {
                    if (other.Faction == viewer.Faction) continue;
                    float d = Vector2.DistanceSquared(other.Position, viewer.Position);
                    if (d <= limit) { limit = d; nearest = other; }
                    float hp = other.HullHp / MathF.Max(1, other.HullMax);
                    if (d <= PirateAi.FocusRange * PirateAi.FocusRange && hp < fraction - .05f)
                    { fraction = hp; focus = other; }
                }
                Assert.Same(focus, PirateAi.FocusTarget(viewer, sim));
                Assert.Same(nearest, CombatModel.FindNearestHostile(viewer, sim, range));
            }
        }
    }

    [Theory]
    [InlineData("light_scout")]
    [InlineData("pirate_raider")]
    [InlineData("heavy_hauler")]
    public void CachedGunOrderAndScreenRadiusMatchLiveMounts(string id)
    {
        var d = Make(id);
        var g = FlightGeometry.For(d);
        var all = Enumerable.Range(0, d.Parts.Count);
        Assert.Equal(all.Where(i => d.Parts[i].Def.IsGun && !d.Parts[i].Def.HasTag("pd")), d.PrimaryGuns);
        Assert.Equal(all.Where(i => d.Parts[i].Def.Category is
            PartCategory.Weapon or PartCategory.Turret or PartCategory.MiningLaser), g.Weapons);
        Assert.InRange(g.LiveRadius, d.Radius, d.Radius + 2 * g.LongMount + 2);
        foreach (int i in all)
        {
            var def = d.Parts[i].Def;
            Assert.True(g.LiveRadius >= d.PartCenterLocal(i).Length() + 2 * Math.Max(def.Height,def.Width) + 2);
        }
    }

    [Fact]
    public void ImpactOnNonWeaponRestoresTheFullLayerUntilExpiry()
    {
        Assert.False(FlightGeometry.HasHit([], 1));
        Assert.True(FlightGeometry.HasHit([0, 0, 2, 1], 1));
        Assert.False(FlightGeometry.HasHit([0, 0, 2, 1], 2));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void QueryTiming(bool sparse)
    {
        var sim = new Simulation();
        for (int i = 0; i < 100; i++)
        {
            var p = new Vector2((i / 10 - 5) * 10, (i % 10 - 5) * 10);
            if (sparse && i > 95) p *= 25;
            sim.Spawn(Raider, p, faction: i / 50);
        }
        int iterations = Environment.GetEnvironmentVariable("UZAY_BENCH") == "1" ? 64 : 1;
        int Sweep()
        {
            int sum = 0;
            for (int n = 0; n < iterations; n++)
                for (int j = 0; j < sim.Ships.Count; j++)
                {
                    var s = sim.Ships[j];
                    sum += PirateAi.FocusTarget(s, sim)?.Id ?? 0;
                    sum += CombatModel.FindNearestHostile(s, sim, FleetAi.AttackRange)?.Id ?? 0;
                }
            return sum;
        }
        int result = Sweep();
        Assert.True(result > 0);
        var samples = new double[iterations == 1 ? 1 : 7];
        long bytes = 0;
        for (int n = 0; n < samples.Length; n++)
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            long start = Stopwatch.GetTimestamp();
            int value = Sweep();
            samples[n] = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            bytes += GC.GetAllocatedBytesForCurrentThread() - before;
            Assert.Equal(result, value);
        }
        Array.Sort(samples);
        output.WriteLine($"targeting sparse={sparse} searches={iterations * 200} median={samples[samples.Length/2]:F3} ms bytes={bytes/samples.Length} sum={result}");
    }
}
