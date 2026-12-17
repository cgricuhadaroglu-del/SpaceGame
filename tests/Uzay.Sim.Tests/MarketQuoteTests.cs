using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;

namespace Uzay.Sim.Tests;

public class MarketQuoteTests
{
    private static readonly GameCatalog Catalog = TestData.LoadCatalog();
    private static readonly EconomyDef Config = TestData.LoadEconomy();

    private static (Simulation Sim, Ship Ship, Station Port, MarketEntry Entry) Dock()
    {
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim.SetupGalaxy(GalaxyGenerator.Generate(TestData.LoadGalaxy(), Config, 42), Config);
        var port = sim.Stations[0];
        var ship = sim.Spawn(ShipBuilder.Build(TestData.LoadBlueprint(Config.BasicShip), Catalog).Design!, port.Position);
        sim.PlayerShipId = ship.Id;
        sim.Credits = 5000;
        var entry = port.Market.First(m => m.Target > 10);
        entry.Stock = entry.Target + .25f;
        return (sim, ship, port, entry);
    }

    [Fact]
    public void BatchPreviewIncludesStockDepthAndMatchesSettledCredits()
    {
        var (sim, ship, st, m) = Dock();
        float stock = m.Stock;
        float before = sim.Credits;
        float cost = Economy.QuoteBuy(sim, st, m.Good, 5);
        Assert.True(cost > Economy.BuyPrice(sim, st, m.Good) * 5);
        Assert.Equal(stock, m.Stock);
        Assert.Equal(0, ship.CargoOf(m.Good));
        Assert.Equal(before, sim.Credits);
        Assert.Equal(0, StationGrowth.Trade(sim, st.Id));
        Assert.Equal(TradeResult.Ok, Economy.Buy(sim, ship, st, m.Good, 5));
        Assert.Equal(before - cost, sim.Credits);
        Assert.Equal(Economy.SellPrice(sim, st, m.Good), Economy.QuoteSell(sim, st, m.Good, 1));
        float sale = Economy.QuoteSell(sim, st, m.Good, 5);
        Assert.True(sale < Economy.SellPrice(sim, st, m.Good) * 5);
        float paid = sim.Credits;
        Assert.Equal(TradeResult.Ok, Economy.Sell(sim, ship, st, m.Good, 5));
        Assert.Equal(paid + sale, sim.Credits);
        Assert.Equal(stock, m.Stock);
        Assert.Equal(sale, Career.Get(sim, "trade_income"));
        Assert.Equal(10, StationGrowth.Trade(sim, st.Id));
    }

    [Theory]
    [InlineData(int.MinValue)]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(int.MaxValue)]
    public void InvalidAmountsCannotMoveMoneyInventoryOrStanding(int amount)
    {
        var (sim, ship, st, m) = Dock();
        float stock = m.Stock;
        float standing = Reputation.Get(sim, sim.CurrentSystem.Owner);
        Assert.True(float.IsNaN(Economy.QuoteBuy(sim, st, m.Good, amount)));
        Assert.True(float.IsNaN(Economy.QuoteSell(sim, st, m.Good, amount)));
        Assert.NotEqual(TradeResult.Ok, Economy.Buy(sim, ship, st, m.Good, amount));
        Assert.NotEqual(TradeResult.Ok, Economy.Sell(sim, ship, st, m.Good, amount));
        Assert.Equal(5000, sim.Credits);
        Assert.Equal(stock, m.Stock);
        Assert.Equal(0, ship.CargoOf(m.Good));
        Assert.Equal(0, StationGrowth.Trade(sim, st.Id));
        Assert.Equal(standing, Reputation.Get(sim, sim.CurrentSystem.Owner));
        Assert.Equal(0, sim.GoodsSold);
    }

    [Fact]
    public void NothingIsReservedOnFailedOrNonFiniteTrade()
    {
        var (sim, ship, st, m) = Dock();
        m.Stock = 7.12345f;
        sim.Credits = 0;
        Assert.True(float.IsNaN(Economy.QuoteBuy(sim, st, m.Good, 8)));
        Assert.Equal(TradeResult.NotEnoughCredits, Economy.Buy(sim, ship, st, m.Good, 7));
        Assert.Equal(7.12345f, m.Stock);
        ship.AddCargo(m.Good, 2);
        sim.Difficulty = new DifficultyData(Income: float.PositiveInfinity);
        Assert.True(float.IsNaN(Economy.QuoteSell(sim, st, m.Good, 1)));
        Assert.NotEqual(TradeResult.Ok, Economy.Sell(sim, ship, st, m.Good, 1));
        Assert.Equal(2, ship.CargoOf(m.Good));
        Assert.Equal(7.12345f, m.Stock);
        Assert.Equal(0, sim.Credits);
    }

    [Fact]
    public void CaptainTechnologyAndDifficultyAffectBothQuoteAndSale()
    {
        var (sim, ship, st, m) = Dock();
        TestData.LoadStory();
        sim.Difficulty = new DifficultyData(Income: .85f);
        var basic = Economy.SellPrice(sim, st, m.Good);
        Career.Add(sim, "trade_income", 15000);
        sim.TechWeb.Add("ind2");
        float total = Economy.QuoteSell(sim, st, m.Good, 1);
        Assert.Equal(basic * 1.02f * 1.04f, total, 3);
        ship.AddCargo(m.Good, 1);
        Assert.Equal(TradeResult.Ok, Economy.Sell(sim, ship, st, m.Good, 1));
        Assert.Equal(5000 + total, sim.Credits);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(99)]
    [InlineData(100)]
    public void MaxIncomeDoesNotPermitSamePortArbitrage(int rep)
    {
        var (sim, ship, st, m) = Dock();
        sim.Difficulty = new DifficultyData(Income: 3);
        Reputation.Add(sim, sim.CurrentSystem.Owner, rep);
        float initial = sim.Credits;
        Assert.Equal(TradeResult.Ok, Economy.Buy(sim, ship, st, m.Good, 5));
        Assert.Equal(TradeResult.Ok, Economy.Sell(sim, ship, st, m.Good, 5));
        Assert.True(sim.Credits <= initial);
    }

    [Fact]
    public void SpyQuoteAndDailyTrendUseDestinationRepublic()
    {
        var (sim, _, _, _) = Dock();
        var current = sim.CurrentSystem;
        var other = sim.Galaxy.Neighbors(current.Id).Select(i => sim.Galaxy[i]).First(s => s.Stations.Count > 0);
        other.Owner = Reputation.Republics(sim).First(f => f != current.Owner);
        var st = other.Stations[0];
        var good = st.Market[0].Good;
        float ask = Economy.BuyPrice(sim, st, good);
        float bid = Economy.SellPrice(sim, st, good);
        Reputation.Add(sim, current.Owner, 90);
        Reputation.Add(sim, other.Owner, 20);
        PriceBook.Record(sim, st, other.Id);
        var q = sim.Prices[PriceTrend.Key(st.Id, good)];
        Assert.Equal(ask * .98f, q.Buy, 3);
        Assert.Equal(bid * 1.02f, q.Sell, 3);
        PriceTrend.OnNewDay(sim);
        Assert.Equal(MathF.Round(q.Sell, 1), PriceTrend.Of(sim, st.Id, good).Last());
    }

    [Fact]
    public void DiplomacyPreviewTracksRivalSpillAndFactionCaps()
    {
        var (sim, _, _, _) = Dock();
        var owner = sim.CurrentSystem.Owner;
        var rival = Reputation.Republics(sim).First(f => f != owner);
        var key = string.CompareOrdinal(owner, rival) < 0 ? owner+"|"+rival : rival+"|"+owner;
        sim.Relations[key] = -80;
        sim.Reputation[owner] = 99;
        sim.Reputation[rival] = -99.5f;
        float positive = Reputation.TradeDelta(sim, owner, 2000);
        float negative = Reputation.TradeDelta(sim, rival, 2000);
        Assert.Equal(1, positive);
        Assert.Equal(-.5f, negative);
        Assert.Equal(99, Reputation.Get(sim, owner));
        Reputation.OnTrade(sim, 2000);
        Assert.Equal(99 + positive, Reputation.Get(sim, owner));
        Assert.Equal(-99.5f + negative, Reputation.Get(sim, rival));
    }

    [Fact]
    public void OrunCommerceDoesNotSpillIntoRepublics()
    {
        var (sim, _, _, _) = Dock();
        sim.CurrentSystem.RareZone = true;
        Assert.Equal(0, Reputation.TradeDelta(sim, sim.CurrentSystem.Owner, 600));
        float delta = Reputation.TradeDelta(sim, "orun", 600);
        Assert.Equal(1.5f, delta);
        float initial = Reputation.Get(sim, "orun");
        Reputation.OnTrade(sim, 600);
        Assert.Equal(initial + delta, Reputation.Get(sim, "orun"));
    }
}
