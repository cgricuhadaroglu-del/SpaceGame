using System.Linq;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

public class ScenarioTests
{
    private static readonly GameCatalog Cat = TestData.LoadCatalog();

    private static Simulation Start(string id)
    {
        var eco = TestData.LoadEconomy();
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim.SetupGalaxy(GalaxyGenerator.Generate(TestData.LoadGalaxy(), eco, 42), eco);
        sim.EventsEnabled = false;
        var st = sim.FindStation(eco.StartStation) ?? sim.Stations[0];
        sim.PlayerShipId = sim.Spawn(ShipBuilder.Build(TestData.LoadBlueprint(eco.BasicShip), Cat).Design!, st.Position).Id;
        sim.Update(1.0 / 60);
        var sc = Scenarios.Find(sim, id)!;
        Scenarios.Apply(sim, sc, ShipBuilder.Build(TestData.LoadBlueprint(sc.Ship), Cat).Design);
        return sim;
    }

    [Fact]
    public void AllScenarios_HaveValidShips_AndStrings()
    {
        var eco = TestData.LoadEconomy();
        Assert.InRange(eco.Scenarios.Count, 3, 4);
        var keys = System.IO.File.ReadAllLines(System.IO.Path.Combine(TestData.DataDir, "..", "locale", "strings.csv")).Select(l => l.Split(',')[0]).ToHashSet();
        foreach (var sc in eco.Scenarios)
        {
            var b = ShipBuilder.Build(TestData.LoadBlueprint(sc.Ship), Cat);
            Assert.True(b.IsValid, sc.Id);
            Assert.Contains($"SCENARIO_{sc.Id.ToUpperInvariant()}", keys);
            Assert.Contains($"SCENARIO_{sc.Id.ToUpperInvariant()}_TEXT", keys);
        }
    }

    [Fact]
    public void Trader_GetsHaulerCargoAndDelivery_Mercenary_GetsHunt()
    {
        var t = Start("trader");
        Assert.Equal("heavy_hauler", t.PlayerShip!.Design.Blueprint.Id);
        Assert.True(t.PlayerShip.CargoOf("food") > 0);
        Assert.Contains(t.Contracts, c => !c.IsBounty);
        Assert.Equal("trader", t.ScenarioId);
        var m = Start("mercenary");
        Assert.Equal("patrol_corvette", m.PlayerShip!.Design.Blueprint.Id);
        Assert.Contains(m.Contracts, c => c.IsBounty);
        Assert.Equal(8, m.CrewTotal);
        var save = SaveSystem.Capture(m, "t");
        Assert.Equal("mercenary", save.ScenarioId);
    }
}
