using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

public class FleetTests
{
    private static readonly GameCatalog Cat = TestData.LoadCatalog();
    private static readonly GalaxyDef Def = TestData.LoadGalaxy();
    private static readonly EconomyDef Eco = TestData.LoadEconomy();

    private static ShipDesign D(string id) => ShipBuilder.Build(TestData.LoadBlueprint(id), Cat).Design!;

    private static (Simulation sim, Ship p, Station st) World()
    {
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim.Mech.ResearchAll = true; // kademe kilidi bu testlerin konusu değil
        sim.SetupGalaxy(GalaxyGenerator.Generate(Def, Eco, 42), Eco);
        sim.BasicDesign = D(Eco.BasicShip);
        sim.PirateDesign = D(Eco.PirateShip);
        foreach (var id in Eco.FleetShips) sim.ShipyardDesigns.Add(D(id));
        sim.PiratesEnabled = false;
        sim.TrafficEnabled = false;
        var st = sim.Stations[0];
        var p = sim.Spawn(sim.BasicDesign!, st.Position);
        sim.PlayerShipId = p.Id;
        sim.Credits = 100000;
        return (sim, p, st);
    }

    private static void Run(Simulation sim, float seconds)
    {
        for (int i = 0; i < (int)(seconds * 60); i++) sim.Update(1.0 / 60);
    }

    [Fact]
    public void FleetShips_AreValidDesigns_WithPrices()
    {
        Assert.Contains("mining_barge", Eco.FleetShips);
        foreach (var id in Eco.FleetShips)
        {
            var r = ShipBuilder.Build(TestData.LoadBlueprint(id), Cat);
            Assert.True(r.Design is not null, id + ": " + string.Join(", ", r.Issues));
            Assert.True(Fleet.Price(r.Design!) > 0);
        }
        Assert.True(D("mining_barge").Parts.Count(p => p.Def.Category == PartCategory.MiningLaser) >= 2);
    }

    [Fact]
    public void Buy_UpToFive_ThenNoSpace_AndSellRefunds()
    {
        var (sim, p, st) = World();
        var barge = sim.ShipyardDesigns.First(d => d.Blueprint.Id == "mining_barge");
        float c0 = sim.Credits;
        Assert.Equal(TradeResult.Ok, Fleet.Buy(sim, p, st, barge));
        Assert.Equal(c0 - Fleet.Price(barge), sim.Credits, 1);
        var m = Assert.Single(Fleet.Members(sim));
        Assert.Equal(FleetOrder.Mine, m.Order); // silahsız madenci varsayılan olarak kazar
        int fit = Fleet.Cap(sim) / Fleet.Points(barge); // komuta puanı sınırı
        for (int i = 1; i < fit; i++) Assert.Equal(TradeResult.Ok, Fleet.Buy(sim, p, st, barge));
        Assert.Equal(TradeResult.NoSpace, Fleet.Buy(sim, p, st, barge));
        Assert.Equal(fit, Fleet.Members(sim).Select(s => s.FleetSlot).Distinct().Count());
        float c1 = sim.Credits;
        Assert.Equal(TradeResult.Ok, Fleet.Sell(sim, p, m));
        Assert.True(sim.Credits > c1);
        Assert.Equal(fit - 1, Fleet.Count(sim));
    }

    [Fact]
    public void Miner_MinesAndSells_ForPlayerCredits()
    {
        var (sim, p, st) = World();
        var barge = sim.ShipyardDesigns.First(d => d.Blueprint.Id == "mining_barge");
        Assert.Equal(TradeResult.Ok, Fleet.Buy(sim, p, st, barge));
        var m = Fleet.Members(sim).First();
        bool mined = false;
        for (int t = 0; t < 600 && sim.FleetIncome <= 0; t++)
        {
            Run(sim, 1f);
            if (m.CargoUsed > 0) mined = true;
        }
        Assert.True(mined, "madenci hiç kazamadı");
        Assert.True(sim.FleetIncome > 0, "madenci satış yapamadı");
    }

    [Fact]
    public void Escort_FollowsPlayerThroughGate_AndSaves()
    {
        var (sim, p, st) = World();
        var scout = sim.ShipyardDesigns.First(d => d.Blueprint.Id == "light_scout");
        Assert.Equal(TradeResult.Ok, Fleet.Buy(sim, p, st, scout));
        var e = Fleet.Members(sim).First();
        e.Order = FleetOrder.Escort;
        // oyuncu uzaklaşır, eskort takip eder
        p.Teleport(p.Position + new Vector2(150, 0), 0);
        Run(sim, 25f);
        Assert.True(Vector2.Distance(e.Position, p.Position) < 45f, $"eskort uzak kaldı: {Vector2.Distance(e.Position, p.Position)}");

        var gate = sim.CurrentSystem.Gates[0];
        p.Teleport(gate.Position, 0); p.Velocity = Vector2.Zero;
        Assert.True(sim.Jump(gate));
        Assert.Equal(gate.ToSystem, sim.CurrentSystem.Id);
        var e2 = Assert.Single(Fleet.Members(sim));
        Assert.True(Vector2.Distance(e2.Position, p.Position) < 30f);

        e2.Order = FleetOrder.Attack; e2.Risk = FleetRisk.Bold; e2.RetreatAt = 0.5f;
        var save = SaveSystem.Capture(sim, "t");
        var json = SaveSystem.ToJson(save);
        var (sim2, _, _) = World();
        SaveSystem.Restore(sim2, SaveSystem.FromJson(json), Cat);
        var r = Assert.Single(Fleet.Members(sim2));
        Assert.Equal(FleetOrder.Attack, r.Order);
        Assert.Equal(FleetRisk.Bold, r.Risk);
        Assert.Equal(0.5f, r.RetreatAt);
    }

    [Fact]
    public void Damaged_Wingman_Retreats_AndRepairs()
    {
        var (sim, p, st) = World();
        var scout = sim.ShipyardDesigns.First(d => d.Blueprint.Id == "light_scout");
        Fleet.Buy(sim, p, st, scout);
        var e = Fleet.Members(sim).First();
        e.Order = FleetOrder.Escort;
        e.Teleport(st.Position + new Vector2(80, 0), 0);
        p.Teleport(st.Position + new Vector2(120, 0), 0);
        e.HullHp = e.HullMax * 0.1f;
        float c0 = sim.Credits;
        for (int t = 0; t < 120 && e.HullHp < e.HullMax * 0.99f; t++) Run(sim, 1f);
        Assert.True(e.HullHp >= e.HullMax * 0.99f, $"onarılmadı hp={e.HullHp}/{e.HullMax} state={e.FleetState} destroyed={e.Destroyed} cells={e.Cells?.Alive} dist={Vector2.Distance(e.Position, st.Position)} credits={sim.Credits}");
        Assert.True(sim.Credits < c0);
        Assert.NotEqual(FleetState.Retreating, e.FleetState);
    }
}
