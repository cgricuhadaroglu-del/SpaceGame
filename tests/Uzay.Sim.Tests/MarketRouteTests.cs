using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;

namespace Uzay.Sim.Tests;

public class MarketRouteTests
{
    private static readonly GameCatalog Catalog = TestData.LoadCatalog();
    private static readonly EconomyDef Eco = TestData.LoadEconomy();

    private static (Simulation Sim, Station Local, StarSystem Other, Station Port, MarketEntry Entry) Markets()
    {
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim.SetupGalaxy(GalaxyGenerator.Generate(TestData.LoadGalaxy(), Eco, 42), Eco);
        var local = sim.Stations[0];
        sim.PlayerShipId = sim.Spawn(ShipBuilder.Build(TestData.LoadBlueprint(Eco.BasicShip), Catalog).Design!, local.Position).Id;
        var other = sim.Galaxy.Neighbors(sim.CurrentSystem.Id).Select(i => sim.Galaxy[i]).First(s => s.Stations.Count > 0);
        other.Known = true;
        var port = other.Stations[0];
        var entry = port.Market.First(m => m.Target > 10);
        entry.Stock = entry.Target;
        PriceBook.Record(sim, port, other.Id);
        return (sim, local, other, port, entry);
    }

    [Fact]
    public void BatchEstimateUsesRecordedDepthWithoutReadingLiveStockOrStanding()
    {
        var (sim, local, other, port, m) = Markets();
        var q = Assert.Single(PriceBook.Destinations(sim, local, m.Good));
        float total = Economy.QuoteSell(sim, port, m.Good, 25);
        Assert.True(total < 25 * q.Sell);
        m.Stock *= 3;
        Reputation.Add(sim, other.Owner, 70);
        Assert.NotEqual(total, Economy.QuoteSell(sim, port, m.Good, 25));
        Assert.Equal(total, PriceBook.EstimatedSale(sim, q, 25));
        Assert.Equal(total, PriceBook.EstimatedSale(sim, Assert.Single(PriceBook.Destinations(sim, local, m.Good)), 25));
    }

    [Fact]
    public void StaleQuotesRemainVisibleWithoutAdvertisingMargins()
    {
        var (sim, local, other, _, m) = Markets();
        Career.Add(sim, "play_time", PriceBook.StaleMinutes * 60);
        var q = Assert.Single(PriceBook.Destinations(sim, local, m.Good));
        Assert.True(float.IsNaN(PriceBook.EstimatedSale(sim, q, 25)));
        Assert.True(Route.Set(sim, other.Id));
        Assert.Equal(other.Id, sim.RouteTarget);
    }

    [Fact]
    public void LegacyUnitPricesCannotPredictBatchRevenue()
    {
        var (sim, _, other, port, m) = Markets();
        var old = new PriceQuote(port.Id, other.Id, m.Good, 32, 26, 0);
        Assert.Equal(26, PriceBook.EstimatedSale(sim, old, 1));
        Assert.True(float.IsNaN(PriceBook.EstimatedSale(sim, old, 5)));
    }

    [Fact]
    public void OmitUnchartedMissingAndFutureMarkets()
    {
        var (sim, local, other, _, m) = Markets();
        var q = Assert.Single(PriceBook.Destinations(sim, local, m.Good));
        other.Known = false;
        Assert.Empty(PriceBook.Destinations(sim, local, m.Good));
        other.Known = true;
        sim.Prices.Clear();
        sim.Prices["missing"] = q with { StationId = "unknown" };
        sim.Prices["future"] = q with { Seen = 10 };
        sim.Prices["bad"] = q with { System = int.MaxValue };
        Assert.Empty(PriceBook.Destinations(sim, local, m.Good));
    }

    [Fact]
    public void GatePermissionAppliesToRoutePreviewAndSelection()
    {
        var (sim, _, other, _, _) = Markets();
        var gate = sim.CurrentSystem.Gates.First(g => g.ToSystem == other.Id);
        sim.ClosedGates[gate.Id] = 40;
        Assert.Null(Route.Plan(sim, other.Id));
        Assert.False(Route.Set(sim, other.Id));
        Reputation.Add(sim, sim.CurrentSystem.Owner, GateClosure.PassRep);
        Assert.Single(Route.Plan(sim, other.Id)!);
        Assert.True(Route.Set(sim, other.Id));
    }

    [Fact]
    public void LocalPurchaseRefreshesTheBookWithoutAClockTick()
    {
        var (sim, local, _, _, _) = Markets();
        var m = local.Market.First(x => x.Stock >= 1);
        m.Stock = 1;
        sim.Prices.Clear();
        sim.Credits = 10000;
        Assert.Equal(TradeResult.Ok, Economy.Buy(sim, sim.PlayerShip!, local, m.Good, 1));
        Assert.Null(PriceBook.BestBuy(sim, m.Good));
        Assert.Equal(0f, PriceBook.BestSell(sim, m.Good)!.Depth!.Stock);
        Assert.Equal(TradeResult.Ok, Economy.Sell(sim, sim.PlayerShip!, local, m.Good, 1));
        Assert.Equal(1f, PriceBook.BestBuy(sim, m.Good)!.Depth!.Stock);
    }

    [Fact]
    public void PriceDepthSurvivesCareerSerialization()
    {
        var (sim, _, _, port, m) = Markets();
        var key = PriceTrend.Key(port.Id, m.Good);
        var copy = SaveSystem.FromJson(SaveSystem.ToJson(SaveSystem.Capture(sim)));
        var q = Assert.Single(copy.Prices!, price => price.StationId == port.Id && price.Good == m.Good);
        Assert.Equal(sim.Prices[key].Depth, q.Depth);
        Assert.NotNull(q.Depth);
    }
}
