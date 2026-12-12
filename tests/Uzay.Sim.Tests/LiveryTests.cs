using System.Numerics;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

public class LiveryTests
{
    [Fact]
    public void Livery_SetAtStation_Clamped_AndSaved()
    {
        var cat = TestData.LoadCatalog();
        var eco = TestData.LoadEconomy();
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim.SetupGalaxy(GalaxyGenerator.Generate(TestData.LoadGalaxy(), eco, 42), eco);
        var p = sim.Spawn(ShipBuilder.Build(TestData.LoadBlueprint(eco.BasicShip), cat).Design!, sim.Stations[0].Position);
        sim.PlayerShipId = p.Id;
        Assert.Equal(Livery.Default, sim.Livery);

        Assert.Equal(TradeResult.Ok, Livery.Set(sim, p, "  Kızıl Kartal\n  ", 99, 12));
        Assert.Equal("Kızıl Kartal", sim.Livery.Name);
        Assert.Equal(Livery.Palette.Length - 1, sim.Livery.Paint);
        Assert.Equal(Livery.EmblemCount - 1, sim.Livery.Emblem);
        Assert.Equal(Livery.MaxName, Livery.CleanName(new string('a', 60)).Length);

        var save = SaveSystem.Capture(sim, "t");
        var sim2 = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim2.SetupGalaxy(GalaxyGenerator.Generate(TestData.LoadGalaxy(), eco, 42), eco);
        SaveSystem.Restore(sim2, save, cat);
        Assert.Equal(sim.Livery, sim2.Livery);

        p.Teleport(p.Position + new Vector2(300, 0), 0);
        Assert.Equal(TradeResult.NotDocked, Livery.Set(sim, p, "x", 0, 0));
    }
}
