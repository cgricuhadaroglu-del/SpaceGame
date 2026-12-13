using System.Collections.Generic;
using System.Linq;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

/// <summary>Kullanıcı kararı 13.12 20:40Z: galaksi en çok 200 sistem. Üretim 200'de bağlı, adlar tekil, kamplar ve oyun adımı çalışır.</summary>
public class GalaxySizeTests
{
    [Theory]
    [InlineData(60)]
    [InlineData(120)]
    [InlineData(200)]
    public void BigGalaxy_GeneratesConnected_AndRuns(int n)
    {
        var eco = TestData.LoadEconomy();
        var def = TestData.LoadGalaxy() with { SystemCount = n };
        var sw = System.Diagnostics.Stopwatch.StartNew();
        var g = GalaxyGenerator.Generate(def, eco, 42);
        Assert.True(sw.ElapsedMilliseconds < 8000, $"üretim {sw.ElapsedMilliseconds} ms");
        Assert.Equal(n, g.Systems.Count);
        Assert.Equal(n, g.Systems.Select(s => s.Name).Distinct().Count());
        var seen = new HashSet<int> { g.StartSystem }; var q = new Queue<int>(); q.Enqueue(g.StartSystem);
        while (q.Count > 0) foreach (int nb in g.Neighbors(q.Dequeue())) if (seen.Add(nb)) q.Enqueue(nb);
        Assert.Equal(n, seen.Count);
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim.SetupGalaxy(g, eco);
        sim.BasicDesign = Round5Tests.D(eco.BasicShip); sim.PirateDesign = Round5Tests.D(eco.PirateShip);
        sim.PlayerShipId = sim.Spawn(sim.BasicDesign, sim.Stations.First().Position + new System.Numerics.Vector2(30, 0)).Id;
        sw.Restart();
        for (int i = 0; i < 600; i++) sim.Update(1.0 / 60);
        Assert.True(sw.ElapsedMilliseconds < 8000, $"10 sn oyun {sw.ElapsedMilliseconds} ms");
        Assert.All(g.Systems, s => Assert.NotEmpty(Camps.Sites(sim, s)));
    }
}
