using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

public class FleetOrderTests
{
    private static readonly GameCatalog Cat = TestData.LoadCatalog();
    private static readonly EconomyDef Eco = TestData.LoadEconomy();
    private static ShipDesign D(string id) => ShipBuilder.Build(TestData.LoadBlueprint(id), Cat).Design!;

    private static (Simulation sim, Ship p, Station st) World()
    {
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim.Mech.ResearchAll = true; // kademe kilidi bu testlerin konusu değil
        sim.SetupGalaxy(GalaxyGenerator.Generate(TestData.LoadGalaxy(), Eco, 42), Eco);
        sim.BasicDesign = D(Eco.BasicShip);
        foreach (var id in Eco.FleetShips) sim.ShipyardDesigns.Add(D(id));
        sim.PiratesEnabled = false; sim.TrafficEnabled = false; sim.EventsEnabled = false;
        var st = sim.Stations[0];
        var p = sim.Spawn(sim.BasicDesign, st.Position);
        sim.PlayerShipId = p.Id;
        sim.Credits = 100000;
        sim.CrewTotal = 40;
        return (sim, p, st);
    }

    private static void Run(Simulation sim, float seconds)
    {
        for (int i = 0; i < (int)(seconds * 60); i++) sim.Update(1.0 / 60);
    }

    [Fact]
    public void RetreatAll_DocksAndHolds_UntilRecall()
    {
        var (sim, p, st) = World();
        var scout = sim.ShipyardDesigns.First(d => d.Blueprint.Id == "light_scout");
        Fleet.Buy(sim, p, st, scout);
        Fleet.Buy(sim, p, st, scout);
        p.Teleport(st.Position + new Vector2(150, 0), 0);
        Fleet.Regroup(sim, p.Position, 0);
        Run(sim, 2);
        Fleet.RetreatAll(sim);
        Run(sim, 60);
        foreach (var w in Fleet.Members(sim))
        {
            Assert.NotNull(sim.DockedStation(w));
            Assert.Equal(FleetState.Retreating, w.FleetState);
        }
        Fleet.Recall(sim);
        Run(sim, 40);
        foreach (var w in Fleet.Members(sim))
        {
            Assert.Equal(FleetOrder.Escort, w.Order);
            Assert.True(Vector2.Distance(w.Position, p.Position) < 40, $"eskort uzak: {Vector2.Distance(w.Position, p.Position):0}");
        }
    }

    [Fact]
    public void SellAt_SendsMinerEarly_AndSaves()
    {
        var (sim, p, st) = World();
        Fleet.Buy(sim, p, st, sim.ShipyardDesigns.First(d => d.Blueprint.Id == "mining_barge"));
        var m = Fleet.Members(sim).First();
        m.SellAt = 0.25f;
        m.AddCargo("iron_ore", m.CargoCapacity * 0.3f);
        sim.Update(1.0 / 60);
        Assert.Equal(FleetState.ToStation, m.FleetState);
        m.HoldAtStation = true;
        var save = SaveSystem.Capture(sim, "t");
        var (sim2, _, _) = World();
        SaveSystem.Restore(sim2, save, Cat);
        var m2 = Fleet.Members(sim2).First();
        Assert.Equal(0.25f, m2.SellAt);
        Assert.True(m2.HoldAtStation);
    }
}
