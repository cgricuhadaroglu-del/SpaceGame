using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;

namespace Uzay.Sim.Tests;

/// <summary>NPC trafiği (karar 313).</summary>
public class TrafficTests
{
    private static readonly GameCatalog Cat = TestData.LoadCatalog();
    private static readonly GalaxyDef Def = TestData.LoadGalaxy();
    private static readonly EconomyDef Eco = TestData.LoadEconomy();

    private static Simulation World(int seed = 42)
    {
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim.SetupGalaxy(GalaxyGenerator.Generate(Def, Eco, seed), Eco);
        sim.BasicDesign = ShipBuilder.Build(TestData.LoadBlueprint(Eco.BasicShip), Cat).Design;
        sim.PirateDesign = ShipBuilder.Build(TestData.LoadBlueprint(Eco.PirateShip), Cat).Design;
        foreach (var id in Eco.TraderShips)
        {
            var trader = ShipBuilder.Build(TestData.LoadBlueprint(id), Cat).Design;
            Assert.NotNull(trader);
            sim.TraderDesigns.Add(trader);
        }
        sim.PiratesEnabled = false;
        return sim;
    }

    private static void Enter(Simulation sim, StarSystem sys)
    {
        sim.RestoreSystem(sys.Id);
        var p = sim.Spawn(sim.BasicDesign!, sys.Stations.FirstOrDefault()?.Position ?? Vector2.Zero);
        sim.PlayerShipId = p.Id;
    }

    private static int Traders(Simulation sim) => sim.Ships.Count(s => s.Ai == AiKind.Trader);

    [Fact]
    public void RepublicSystem_GetsTraffic_PirateSystem_None()
    {
        var sim = World();
        var rep = sim.Galaxy.Systems.First(s => sim.Galaxy.Faction(s.Owner).Kind == FactionKind.Republic && s.Stations.Count > 0);
        Enter(sim, rep);
        sim.Update(120);
        Assert.InRange(Traders(sim), 1, Eco.MaxTraders);
        Assert.All(sim.Ships.Where(s => s.Ai == AiKind.Trader), s => Assert.Equal(sim.Galaxy.Faction(rep.Owner).ArtStyle, s.Style));

        var pir = sim.Galaxy.Systems.FirstOrDefault(s => sim.Galaxy.Faction(s.Owner).Kind == FactionKind.Pirate);
        if (pir is null) return;
        Enter(sim, pir);
        sim.Update(120);
        Assert.Equal(0, Traders(sim));
    }

    [Fact]
    public void TradersArrive_AndDeliverGoods()
    {
        var sim = World();
        var sys = sim.Galaxy.Systems.First(s => sim.Galaxy.Faction(s.Owner).Kind == FactionKind.Republic && s.Stations.Count > 0);
        Enter(sim, sys);
        sim.TrafficEnabled = false; // yalnız elle çıkarılan tüccar
        var t = sim.SpawnTrader(midRoute: false);
        Assert.NotNull(t);
        var run = t!.Trade!;
        float before = run.Station is not null && run.Good is not null ? sim.FindStation(run.Station)!.Entry(run.Good)!.Stock : 0;
        for (int i = 0; i < 60 * 240 && sim.Ships.Contains(t); i++) sim.Update(1.0 / 60);
        Assert.DoesNotContain(t, sim.Ships);
        Assert.True(sim.TradeRunsCompleted >= 1);
        // tarifte girdi olan mal teslimden sonra işlenebilir (üretim zinciri), o zaman stok karşılaştırılmaz
        if (run.Station is not null && run.Good is not null && !sim.FindStation(run.Station)!.Def.Recipes.Any(r => r.In.ContainsKey(run.Good)))
            Assert.True(sim.FindStation(run.Station)!.Entry(run.Good)!.Stock > before - 0.01f + run.Amount * 0.5f);
    }

    [Fact]
    public void Pirates_TargetTraders()
    {
        var sim = World();
        var sys = sim.Galaxy.Systems.First(s => sim.Galaxy.Faction(s.Owner).Kind == FactionKind.Republic && s.Stations.Count > 0);
        Enter(sim, sys);
        sim.TrafficEnabled = false;
        sim.PlayerShip!.Teleport(new Vector2(5000, 5000), 0);
        var t = sim.SpawnTrader(midRoute: true)!;
        var pirate = sim.Spawn(sim.PirateDesign!, t.Position + new Vector2(30, 0), 0, 1, AiKind.Pirate);
        sim.Update(1.0 / 60);
        Assert.Equal(t.Id, pirate.Control.TargetId);
    }
}
