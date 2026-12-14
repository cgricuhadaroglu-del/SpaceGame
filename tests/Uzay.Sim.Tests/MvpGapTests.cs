using System.Linq;
using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

/// <summary>MVP eksik raporu (14.12) düzeltmeleri: ölçüm turunda bulunan hatalar ve tamamlanan mekanikler.</summary>
public class MvpGapTests
{
    private static readonly GameCatalog Cat = TestData.LoadCatalog();
    private static readonly EconomyDef Eco = TestData.LoadEconomy();

    private static Simulation World()
    {
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim.SetupGalaxy(GalaxyGenerator.Generate(TestData.LoadGalaxy(), Eco, 42), Eco);
        sim.PiratesEnabled = false; sim.TrafficEnabled = false; sim.EventsEnabled = false;
        sim.BasicDesign = ShipBuilder.Build(TestData.LoadBlueprint(Eco.BasicShip), Cat).Design!;
        return sim;
    }

    [Fact]
    public void EscapePod_AvoidsBesiegedStation()
    {
        var sim = World();
        var besieged = sim.Stations[0];
        for (int i = 0; i < 4; i++) sim.Spawn(sim.BasicDesign!, besieged.Position + new Vector2(20 + i * 5, 10), 0, 1, AiKind.Pirate);
        Assert.False(ShipLoss.Safe(sim, besieged));
        var (sys, st) = ShipLoss.Destination(sim, besieged.Position);
        Assert.NotNull(st);
        Assert.False(sys == sim.CurrentSystem.Id && st!.Id == besieged.Id);
    }

    [Fact]
    public void EscapePod_UsesNearestStation_WhenSafe()
    {
        var sim = World();
        var (sys, st) = ShipLoss.Destination(sim, sim.Stations[0].Position);
        Assert.Equal(sim.CurrentSystem.Id, sys);
        Assert.Equal(sim.Stations[0].Id, st!.Id);
    }
    [Fact]
    public void BigBattle_LateErasReach200PlusShips()
    {
        Assert.True(BigBattle.ArmadaSize(5) >= 200);
        Assert.True(BigBattle.ArmadaSize(4) > BigBattle.ArmadaSize(3));
        Assert.True(BigBattle.FrontScale(5) > BigBattle.FrontScale(1));
    }
}
