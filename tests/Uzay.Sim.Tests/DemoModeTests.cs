using System.Linq;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

public class DemoModeTests
{
    private static readonly GameCatalog Cat = TestData.LoadCatalog();
    private static readonly EconomyDef Eco = TestData.LoadEconomy();

    private static Simulation World(bool demo)
    {
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        var def = TestData.LoadGalaxy() with { SystemCount = demo ? DemoMode.SystemCount : 24 };
        sim.SetupGalaxy(GalaxyGenerator.Generate(def, Eco, 42), Eco);
        foreach (var id in Eco.FleetShips) sim.ShipyardDesigns.Add(ShipBuilder.Build(TestData.LoadBlueprint(id), Cat).Design!);
        if (demo) DemoMode.Apply(sim);
        var st = sim.FindStation(Eco.StartStation) ?? sim.Stations[0];
        sim.PlayerShipId = sim.Spawn(ShipBuilder.Build(TestData.LoadBlueprint(Eco.BasicShip), Cat).Design!, st.Position).Id;
        return sim;
    }

    [Fact]
    public void Demo_LimitsShipyard_AndGalaxyHasTwelveSystems()
    {
        var sim = World(true);
        Assert.True(sim.DemoMode);
        Assert.Equal(DemoMode.SystemCount, sim.Galaxy.Systems.Count);
        Assert.All(sim.ShipyardDesigns, d => Assert.Contains(d.Blueprint.Id, DemoMode.Ships));
        Assert.DoesNotContain(sim.ShipyardDesigns, d => d.Blueprint.Id == "heavy_frigate");
        Assert.False(DemoMode.AllowsHull(sim, "hull_frigate"));
        Assert.True(DemoMode.AllowsHull(sim, "hull_scout"));
        Assert.Contains(Eco.BasicShip, DemoMode.Ships);
        Assert.All(DemoMode.Scenarios, id => Assert.Contains(Eco.Scenarios, s => s.Id == id));
        Assert.NotNull(sim.Galaxy.Systems.FirstOrDefault(s => s.RareZone)); // ilk tür (Orun) demoda da var
    }

    [Fact]
    public void DemoSave_LoadsInFullGame_WithSameGalaxy()
    {
        var demo = World(true);
        demo.Credits = 1234;
        var save = SaveSystem.FromJson(SaveSystem.ToJson(SaveSystem.Capture(demo)));
        Assert.True(save.Demo);
        Assert.Equal(DemoMode.SystemCount, save.SystemCount);
        // tam sürüm aynı seed ve sistem sayısıyla kurar, sınır uygulamaz
        var full = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        full.SetupGalaxy(GalaxyGenerator.Generate(TestData.LoadGalaxy() with { SystemCount = save.SystemCount }, Eco, save.Seed), Eco);
        SaveSystem.Restore(full, save, Cat);
        Assert.False(full.DemoMode);
        Assert.Equal(1234, full.Credits);
        Assert.Equal(demo.Galaxy.Systems.Select(s => s.Name), full.Galaxy.Systems.Select(s => s.Name));
    }
}
