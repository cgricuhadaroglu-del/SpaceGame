using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

public class TipTests
{
    private static readonly GameCatalog Cat = TestData.LoadCatalog();
    private static readonly EconomyDef Eco = TestData.LoadEconomy();

    [Fact]
    public void Tips_FireOnState_InPriority_AndOnlyOnce()
    {
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim.SetupGalaxy(GalaxyGenerator.Generate(TestData.LoadGalaxy(), Eco, 42), Eco);
        var p = sim.Spawn(ShipBuilder.Build(TestData.LoadBlueprint(Eco.BasicShip), Cat).Design!, sim.Stations[0].Position);
        sim.PlayerShipId = p.Id;
        var seen = new HashSet<string>();
        Assert.Null(Tips.Next(sim, seen));
        p.AddCargo("iron_ore", p.CargoCapacity);
        Assert.Equal("cargo_full", Tips.Next(sim, seen));
        p.HullHp = p.HullMax * 0.2f;
        Assert.Equal("low_hull", Tips.Next(sim, seen)); // can daha önemli
        seen.Add("low_hull");
        Assert.Equal("cargo_full", Tips.Next(sim, seen));
        seen.Add("cargo_full");
        Assert.Null(Tips.Next(sim, seen));
        Assert.All(Tips.All, id => Assert.Matches("^[a-z_]+$", id));
    }
}
