using System.Numerics;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

public class CrewTests
{
    private static readonly GameCatalog Cat = TestData.LoadCatalog();
    private static readonly EconomyDef Eco = TestData.LoadEconomy();
    private static ShipDesign D(string id) => ShipBuilder.Build(TestData.LoadBlueprint(id), Cat).Design!;

    private static (Simulation sim, Ship p, Station st) World()
    {
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim.Mech.ResearchAll = true; // kademe kilidi bu testlerin konusu değil
        sim.SetupGalaxy(GalaxyGenerator.Generate(TestData.LoadGalaxy(), Eco, 42), Eco);
        sim.PiratesEnabled = false; sim.TrafficEnabled = false;
        foreach (var id in Eco.FleetShips) sim.ShipyardDesigns.Add(D(id));
        var st = sim.Stations[0];
        var p = sim.Spawn(D(Eco.BasicShip), st.Position);
        sim.PlayerShipId = p.Id;
        sim.Credits = 100000;
        return (sim, p, st);
    }

    [Fact]
    public void StartCrew_FullyStaffsBasicShip_FleetNeedsHiring()
    {
        var (sim, p, st) = World();
        sim.Update(1.0 / 60);
        Assert.Equal(Crew.Needed(p), p.Crew);
        Assert.Equal(1f, p.CrewFactor);
        Fleet.Buy(sim, p, st, sim.ShipyardDesigns.First(d => d.Blueprint.Id == "mining_barge"));
        sim.Update(1.0 / 60);
        var m = Fleet.Members(sim).First();
        Assert.Equal(0, m.Crew);
        Assert.Equal(0.5f, m.CrewFactor);
        int pool = Crew.Pool(sim, st);
        Assert.True(pool >= 3);
        sim.Credits = 5000;
        Assert.Equal(TradeResult.Ok, Crew.Hire(sim, p, st, 3));
        Assert.Equal(pool - 3, Crew.Pool(sim, st));
        Assert.Equal(3, m.Crew);
        Assert.True(m.CrewFactor > 0.5f && m.CrewFactor < 1f);
    }

    [Fact]
    public void Wages_Paid_Daily_Unpaid_LowersMorale_AndCrewDeserts_AndSaves()
    {
        var (sim, p, st) = World();
        sim.Credits = 5000;
        float c0 = sim.Credits;
        Crew.Step(sim, Crew.DaySeconds + 0.1f);
        Assert.Equal(c0 - sim.CrewTotal * Crew.Wage, sim.Credits, 2);
        sim.Credits = 0;
        int crew = sim.CrewTotal;
        for (int d = 0; d < 4; d++) Crew.Step(sim, Crew.DaySeconds);
        Assert.True(sim.Morale < Crew.DesertMorale);
        Assert.True(sim.CrewTotal < crew);
        Assert.True(sim.WagesOwed > 0);
        Assert.Equal(TradeResult.WagesOwed, Crew.Hire(sim, p, st)); // borçluya kimse gelmez

        var save = SaveSystem.Capture(sim, "t");
        var (sim2, _, _) = World();
        SaveSystem.Restore(sim2, save, Cat);
        Assert.Equal(sim.CrewTotal, sim2.CrewTotal);
        Assert.Equal(sim.WagesOwed, sim2.WagesOwed, 2);

        sim.Credits = 10000;
        Assert.Equal(TradeResult.Ok, Crew.PayWages(sim));
        Assert.Equal(0, sim.WagesOwed);
    }
}
