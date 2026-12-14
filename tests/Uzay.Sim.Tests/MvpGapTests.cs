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

    [Fact]
    public void Fuel_SkimmedNearGasGiant_OnlyWhenSlow()
    {
        var sim = World();
        var sys = sim.Galaxy.Systems.First(x => x.Planets.Any(p => p.Type == "gas"));
        sim.PlayerShipId = sim.Spawn(sim.BasicDesign!, Vector2.Zero).Id;
        sim.WarpTo(sys.Id);
        var gas = sys.Planets.First(p => p.Type == "gas");
        var p = sim.PlayerShip!;
        p.Position = Surveys.PlanetPos(sys, gas) + new Vector2(gas.Size + 5, 0);
        p.Velocity = Vector2.Zero;
        for (int i = 0; i < 60 * 8; i++) Fuel.Skim(sim, 1f / 60);
        Assert.True(Fuel.Have(sim) >= 1.9f);
        float had = Fuel.Have(sim);
        p.Velocity = new Vector2(50, 0);
        Assert.Equal(-1, Fuel.Skim(sim, 1f));
        Assert.Equal(had, Fuel.Have(sim));
    }

    [Fact]
    public void Fuel_BeaconJumpNeedsFuel_GodModeFree()
    {
        var sim = World();
        sim.PlayerShipId = sim.Spawn(sim.BasicDesign!, Vector2.Zero).Id;
        int here = sim.CurrentSystem.Id, there = sim.Galaxy.Neighbors(here).First();
        sim.Mech.Beacons.Add(here); sim.Mech.Beacons.Add(there);
        sim.Credits = 5000;
        Assert.Equal(TradeResult.NoFuel, Round21.CanBeaconJump(sim, there));
        sim.PlayerShip!.AddCargo(Fuel.Good, 3);
        Assert.Equal(TradeResult.Ok, Round21.BeaconJump(sim, there));
        Assert.Equal(1f, Fuel.Have(sim), 3);
        Assert.False(Fuel.TryPay(sim, 2));
        sim.Mech.God = true;
        Assert.True(Fuel.TryPay(sim, 2));
    }
}
