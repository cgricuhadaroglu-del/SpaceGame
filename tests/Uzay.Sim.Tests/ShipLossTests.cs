using System.Linq;
using System.Numerics;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

public class ShipLossTests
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

    private static ShipDesign Hauler() => ShipBuilder.Build(TestData.LoadBlueprint("heavy_hauler"), Cat).Design!;

    private static void Kill(Simulation sim)
    {
        var p = sim.PlayerShip!;
        Combat.CombatModel.ApplyHit(sim, p, p.Position, -1, 1e6f, DamageType.Kinetic);
        for (int i = 0; i < (int)((sim.Economy.RespawnDelay + 0.5f) * 60); i++) sim.Update(1.0 / 60);
    }

    [Fact]
    public void ExpensiveShip_IsRebuilt_WhenAffordable_AndCrewPartlyLost()
    {
        var sim = World();
        var d = Hauler();
        var p = sim.Spawn(d, sim.Stations[0].Position + new Vector2(80, 0));
        sim.PlayerShipId = p.Id;
        sim.Credits = 100_000; sim.CrewTotal = 8;
        float cost = ShipLoss.RebuildCost(d);
        Assert.True(cost > 0);
        Kill(sim);
        Assert.NotNull(sim.PlayerShip);
        Assert.Equal(d.Blueprint.Id, sim.PlayerShip!.Design.Blueprint.Id);
        Assert.Equal(100_000 - cost, sim.Credits, 1);
        Assert.Equal(6, sim.CrewTotal);
        Assert.NotNull(sim.LastLoss);
        Assert.True(sim.LastLoss!.Rebuilt);
        Assert.Equal(2, sim.LastLoss.CrewLost);
        Assert.Equal(1, sim.ShipsLost);
    }

    [Fact]
    public void SecondLossInSameSystem_Soon_SendsPodToAnotherSystem()
    {
        // v0.72 ölüm döngüsü: yeni gemiyle aynı sistemde 3 dk dolmadan yine düşen oyuncu başka sisteme iner
        var sim = World();
        int home = sim.CurrentSystem.Id;
        var p = sim.Spawn(sim.BasicDesign!, sim.Stations[0].Position + new Vector2(80, 0));
        sim.PlayerShipId = p.Id;
        Kill(sim);
        Assert.Equal(home, sim.CurrentSystem.Id);      // ilk kayıp: aynı sistemin istasyonu
        Kill(sim);
        Assert.NotEqual(home, sim.CurrentSystem.Id);   // hemen ardından ikinci kayıp: başka sistem
        Assert.NotNull(sim.PlayerShip);
        int second = sim.CurrentSystem.Id;
        for (int i = 0; i < (int)((ShipLoss.StreakWindow + 5f) * 60); i++) sim.Update(1.0 / 60);
        Kill(sim);
        Assert.Equal(second, sim.CurrentSystem.Id);    // süre dolduktan sonraki kayıp yine yerinde
    }

    [Fact]
    public void Broke_GetsFreeBasicShip()
    {
        var sim = World();
        var p = sim.Spawn(Hauler(), sim.Stations[0].Position + new Vector2(80, 0));
        sim.PlayerShipId = p.Id;
        sim.Credits = 10;
        Kill(sim);
        Assert.Equal(sim.BasicDesign!.Blueprint.Id, sim.PlayerShip!.Design.Blueprint.Id);
        Assert.Equal(10, sim.Credits);
        Assert.False(sim.LastLoss!.Rebuilt);
    }

    [Fact]
    public void PirateSystem_IsNotFriendly_PodGoesToFriendlyStation()
    {
        var sim = World();
        var pirate = sim.Galaxy.Systems.First(s => sim.Galaxy.Faction(s.Owner).Kind == FactionKind.Pirate);
        Assert.False(ShipLoss.Friendly(sim, pirate));
        sim.DebugEnterSystem(pirate.Id, Vector2.Zero);
        var p = sim.Spawn(sim.BasicDesign!, Vector2.Zero);
        sim.PlayerShipId = p.Id;
        Kill(sim);
        Assert.NotNull(sim.PlayerShip);
        Assert.True(ShipLoss.Friendly(sim, sim.CurrentSystem));
        Assert.Contains(sim.Stations, s => s.Position == sim.PlayerShip!.Position);
    }

    [Fact]
    public void WantedRepublic_IsNotFriendly()
    {
        var sim = World();
        var sys = sim.Galaxy.Systems.First(s => Reputation.RepublicOf(sim, s) is not null);
        Assert.True(ShipLoss.Friendly(sim, sys));
        sim.Wanted[Reputation.RepublicOf(sim, sys)!] = Law.RefuseAt;
        Assert.False(ShipLoss.Friendly(sim, sys));
    }
}
