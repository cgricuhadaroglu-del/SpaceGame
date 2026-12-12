using System.Linq;
using System.Numerics;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

public class ScanTests
{
    private static readonly GameCatalog Cat = TestData.LoadCatalog();
    private static readonly EconomyDef Eco = TestData.LoadEconomy();

    private static (Simulation sim, Ship p) World()
    {
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim.SetupGalaxy(GalaxyGenerator.Generate(TestData.LoadGalaxy(), Eco, 42), Eco);
        sim.PiratesEnabled = false; sim.TrafficEnabled = false; sim.EventsEnabled = false;
        var p = sim.Spawn(ShipBuilder.Build(TestData.LoadBlueprint(Eco.BasicShip), Cat).Design!, sim.Stations[0].Position);
        sim.PlayerShipId = p.Id;
        return (sim, p);
    }

    [Fact]
    public void Scan_TakesTime_ScannerIsFaster_OncePerSystem()
    {
        var (sim, p) = World();
        Assert.False(Scanning.HasScanner(p));
        Assert.Equal(Scanning.ScanTime * Scanning.NoScannerFactor, Scanning.TimeFor(p));
        var bp = TestData.LoadBlueprint(Eco.BasicShip);
        var b = ShipBuilder.Build(bp with { Id = "s", Parts = bp.Parts.Where(x => x.Part != "mining_laser").Append(new PartPlacement("scanner", 5, 3.5f)).ToList() }, Cat);
        Assert.True(b.Design != null, string.Join(",", b.Issues));
        Assert.Equal(Scanning.ScanTime, Scanning.TimeFor(new Ship(999, b.Design!, TestData.LoadFlight(), 0)));
        p.Control.Scan = true;
        float t = Scanning.TimeFor(p);
        for (int i = 0; i < (int)(t * 60) - 30; i++) sim.Update(1.0 / 60);
        Assert.False(sim.CurrentSystem.Scanned);
        for (int i = 0; i < 60; i++) sim.Update(1.0 / 60);
        Assert.True(sim.CurrentSystem.Scanned);
        Assert.Equal(1, sim.SurveyData);
        Assert.NotNull(sim.LastScanResult);
        for (int i = 0; i < 600; i++) sim.Update(1.0 / 60);
        Assert.Equal(1, sim.SurveyData); // aynı sistem bir kez
    }

    [Fact]
    public void MovingFast_ResetsScan_AndDataSells_AndSaves()
    {
        var (sim, p) = World();
        p.Control.Scan = true;
        for (int i = 0; i < 120; i++) sim.Update(1.0 / 60);
        Assert.True(sim.ScanProgress > 0);
        p.Velocity = new Vector2(10, 0);
        sim.Update(1.0 / 60);
        Assert.Equal(0, sim.ScanProgress);
        p.Velocity = Vector2.Zero;
        var res = Scanning.Complete(sim);
        Assert.True(res.Revealed > 0);
        var save = SaveSystem.Capture(sim, "t");
        var (sim2, _) = World();
        SaveSystem.Restore(sim2, save, Cat);
        Assert.True(sim2.CurrentSystem.Scanned);
        Assert.Equal(1, sim2.SurveyData);
        p.Teleport(sim.Stations[0].Position, 0); p.Velocity = Vector2.Zero; p.Control = default;
        float c = sim.Credits;
        Assert.Equal(TradeResult.Ok, Scanning.SellData(sim, p));
        Assert.Equal(c + Scanning.DataPrice, sim.Credits);
    }

    [Fact]
    public void Cache_IsDeterministicPerSystem()
    {
        int found = 0;
        for (int sys = 0; sys < 10; sys++)
        {
            var (a, _) = World();
            var (b, _) = World();
            a.DebugEnterSystem(sys, Vector2.Zero); b.DebugEnterSystem(sys, Vector2.Zero);
            var ra = Scanning.Complete(a); var rb = Scanning.Complete(b);
            Assert.Equal(ra.CacheFound, rb.CacheFound);
            if (ra.CacheFound) found++;
        }
        Assert.InRange(found, 2, 9);
    }
}
