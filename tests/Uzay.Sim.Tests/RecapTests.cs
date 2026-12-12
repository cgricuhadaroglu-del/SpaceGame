using System.Linq;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

public class RecapTests
{
    [Fact]
    public void Recap_ReflectsSavedState()
    {
        var cat = TestData.LoadCatalog();
        var eco = TestData.LoadEconomy();
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim.SetupGalaxy(GalaxyGenerator.Generate(TestData.LoadGalaxy(), eco, 42), eco);
        sim.EventsEnabled = false;
        var p = sim.Spawn(ShipBuilder.Build(TestData.LoadBlueprint(eco.BasicShip), cat).Design!, sim.Stations[0].Position);
        sim.PlayerShipId = p.Id;
        p.AddCargo("iron_ore", 3);
        sim.Update(1.0 / 60);
        Events.Fire(sim, sim.Economy.Events.First().Id);
        var other = sim.Galaxy.Neighbors(sim.CurrentSystem.Id).First();
        sim.Galaxy[other].Visited = true;
        Route.Set(sim, other);

        var save = SaveSystem.Capture(sim, "t");
        var sim2 = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim2.SetupGalaxy(GalaxyGenerator.Generate(TestData.LoadGalaxy(), eco, 42), eco);
        SaveSystem.Restore(sim2, save, cat);
        var r = Recap.Build(sim2);
        Assert.Equal(sim.CurrentSystem.Name, r.System);
        Assert.Equal(sim.Stations[0].Id, r.DockedStationId);
        Assert.Equal(3, r.Cargo, 2);
        Assert.Equal(sim.Galaxy[other].Name, r.RouteTo);
        Assert.Single(r.RecentEvents);
        Assert.Equal(sim.Credits, r.Credits);
    }
}
