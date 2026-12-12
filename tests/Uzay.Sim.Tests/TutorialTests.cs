using System.Numerics;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

public class TutorialTests
{
    private static readonly GameCatalog Cat = TestData.LoadCatalog();
    private static readonly EconomyDef Eco = TestData.LoadEconomy();

    private static (Simulation sim, Ship p) World()
    {
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim.SetupGalaxy(GalaxyGenerator.Generate(TestData.LoadGalaxy(), Eco, 42), Eco);
        sim.PiratesEnabled = false; sim.TrafficEnabled = false; sim.EventsEnabled = false;
        sim.BasicDesign = ShipBuilder.Build(TestData.LoadBlueprint(Eco.BasicShip), Cat).Design!;
        var p = sim.Spawn(sim.BasicDesign, sim.Stations[0].Position);
        sim.PlayerShipId = p.Id;
        return (sim, p);
    }

    [Fact]
    public void Steps_AdvanceInOrder_WithRewards_AndTargets()
    {
        var (sim, p) = World();
        Tutorial.Start(sim);
        float c0 = sim.Credits;
        Tutorial.Step(sim);
        Assert.Equal(0, sim.TutorialStep); // henüz istasyonda
        p.Teleport(p.Position + new Vector2(80, 0), 0);
        Tutorial.Step(sim);
        Assert.Equal(1, sim.TutorialStep);
        Assert.Equal(0, sim.TutorialJustDone);
        Assert.Equal(c0 + Tutorial.StepReward, sim.Credits);
        Assert.NotNull(Tutorial.Target(sim)); // asteroit işareti

        string ore = sim.Asteroids.First().Good;
        p.AddCargo(ore, 6);
        Tutorial.Step(sim);
        Assert.Equal(2, sim.TutorialStep);
        var st = sim.Stations.First(s => s.Entry(ore) is not null);
        Assert.Equal(st.Position, Tutorial.Target(sim));
        p.Teleport(st.Position, 0); p.Velocity = Vector2.Zero;
        Assert.Equal(TradeResult.Ok, Economy.Sell(sim, p, st, ore, 5));
        Tutorial.Step(sim);
        Assert.Equal(3, sim.TutorialStep);

        var offer = Contracts.Offers(sim, st).First();
        Contracts.Accept(sim, p, st, offer);
        Tutorial.Step(sim);
        Assert.Equal(4, sim.TutorialStep);
        Assert.NotNull(Tutorial.Target(sim)); // kapı
    }

    [Fact]
    public void Skip_Disables_AndStepSaves()
    {
        var (sim, p) = World();
        Tutorial.Start(sim);
        p.Teleport(p.Position + new Vector2(80, 0), 0);
        Tutorial.Step(sim);
        var save = SaveSystem.Capture(sim, "t");
        var (sim2, _) = World();
        SaveSystem.Restore(sim2, save, Cat);
        Assert.Equal(1, sim2.TutorialStep);
        Tutorial.Skip(sim2);
        Assert.False(Tutorial.Active(sim2));
        Assert.Null(Tutorial.Target(sim2));
    }
}
