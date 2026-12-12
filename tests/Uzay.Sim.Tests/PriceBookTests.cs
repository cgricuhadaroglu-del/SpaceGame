using System.Linq;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

public class PriceBookTests
{
    private static readonly GameCatalog Cat = TestData.LoadCatalog();
    private static readonly EconomyDef Eco = TestData.LoadEconomy();

    private static (Simulation, Station) Docked()
    {
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim.SetupGalaxy(GalaxyGenerator.Generate(TestData.LoadGalaxy(), Eco, 42), Eco);
        sim.PiratesEnabled = false; sim.TrafficEnabled = false; sim.EventsEnabled = false;
        var st = sim.FindStation(Eco.StartStation) ?? sim.Stations[0];
        sim.PlayerShipId = sim.Spawn(ShipBuilder.Build(TestData.LoadBlueprint(Eco.BasicShip), Cat).Design!, st.Position).Id;
        sim.Update(1.0 / 60);
        return (sim, st);
    }

    [Fact]
    public void Docking_RecordsEveryGoodOfTheStation()
    {
        var (sim, st) = Docked();
        for (int i = 0; i < 10; i++) sim.Update(1.0 / 60);
        Assert.Equal(st.Market.Count, sim.Prices.Values.Count(q => q.StationId == st.Id));
        var g = st.Market[0].Good;
        Assert.Equal(Economy.SellPrice(sim, st, g), PriceBook.BestSell(sim, g)!.Sell, 2);
        Assert.Null(PriceBook.BestSell(sim, g, st.Id)); // başka yer bilinmiyor
    }

    [Fact]
    public void BestQuotes_PickLowestBuyAndHighestSell_AndSurviveSave()
    {
        var (sim, st) = Docked();
        sim.Prices["a|food"] = new PriceQuote("a", 1, "food", 10, 8, 0);
        sim.Prices["b|food"] = new PriceQuote("b", 2, "food", 30, 25, 0);
        sim.Prices["c|food"] = new PriceQuote("c", 3, "food", 18, 40, 0);
        Assert.Equal("a", PriceBook.BestBuy(sim, "food")!.StationId);
        Assert.Equal("c", PriceBook.BestSell(sim, "food")!.StationId);
        var json = SaveSystem.ToJson(SaveSystem.Capture(sim));
        var (sim2, _) = Docked();
        SaveSystem.Restore(sim2, SaveSystem.FromJson(json), Cat);
        Assert.Equal("c", PriceBook.BestSell(sim2, "food")!.StationId);
    }

    [Fact]
    public void Undocked_RecordsNothing()
    {
        var (sim, st) = Docked();
        sim.Prices.Clear();
        sim.PlayerShip!.Teleport(st.Position + new System.Numerics.Vector2(300, 0), 0);
        for (int i = 0; i < 400; i++) sim.Update(1.0 / 60);
        Assert.Empty(sim.Prices);
    }
}
