using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;

namespace Uzay.Sim.Tests;

public class LocalProductionTests
{
    static Station Forge() => new(TestData.LoadEconomy().Stations.Single(s=>s.Id=="station_forge"));

    [Fact]
    public void ForgeFeedsASecondLineAndStopsWhenOreRunsOut()
    {
        var forge = Forge();
        var ore = forge.Entry("iron_ore")!;
        var alloy = forge.Entry("alloy")!;
        var kit = forge.Entry("repair_kit")!;
        ore.Stock = 16;
        alloy.Stock = kit.Stock = 0;
        Economy.StepStations([forge], 60);
        Assert.Equal(0, ore.Stock);
        Assert.Equal(6, alloy.Stock);
        Assert.Equal(1, kit.Stock);
        var idle = Economy.Production(forge, forge.Def.Recipes[0], 7.5f);
        Assert.Equal(Economy.Limit.Input, idle.Reason);
        Assert.Equal("iron_ore", idle.Good);
        Economy.StepStations([forge], 60);
        Assert.Equal(4, alloy.Stock);
        Assert.Equal(2, kit.Stock);
    }

    [Fact]
    public void MiningRefinesIceBeforeFeedingTheFarm()
    {
        var mining = TestData.LoadGalaxy().Archetypes.Single(a=>a.Id=="mining");
        var st = new Station(new StationDef {Id="ice", Market=mining.Market, Recipes=mining.Recipes});
        st.Entry("ice")!.Stock = 1;
        st.Entry("water")!.Stock = 0;
        st.Entry("food")!.Stock = 0;
        Economy.StepStations([st], 20);
        Assert.Equal(2, st.Entry("food")!.Stock);
        Economy.StepStations([st], 20);
        Assert.Equal(2, st.Entry("food")!.Stock);
    }

    [Fact]
    public void JammedAndInvalidDestinationsNeverConsumeRawMaterials()
    {
        var st = Forge();
        var r = st.Def.Recipes[0];
        var ore = st.Entry("iron_ore")!;
        var alloy = st.Entry("alloy")!;
        alloy.Stock = 4*alloy.Target;
        Assert.Equal(Economy.Limit.Storage, Economy.Production(st,r,60).Reason);
        float before = ore.Stock;
        Assert.Equal(0, Economy.RunRecipe(st,r,60));
        alloy.Stock = 0;
        var invalid = r with { Out = new() { ["alloy"] = 1, ["missing"] = 1 } };
        Assert.Equal(0, Economy.RunRecipe(st, invalid, 60));
        Assert.Equal(0, Economy.RunRecipe(st, r with {Seconds=float.NaN}, 60));
        Assert.Equal(0, Economy.RunRecipe(st,r,-1));
        Assert.Equal(before, ore.Stock);
        Assert.Equal(0, alloy.Stock);
    }

    [Fact]
    public void ForecastMatchesRealTicksAndCannotReadAnotherPort()
    {
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        var eco = TestData.LoadEconomy();
        sim.SetupWorld(eco);
        var local = sim.FindStation(eco.StartStation)!;
        var design = ShipBuilder.Build(TestData.LoadBlueprint(eco.BasicShip), Round5Tests.Cat).Design!;
        sim.PlayerShipId = sim.Spawn(design, local.Position).Id;
        local.Level = 2;
        var stock = local.Market.Select(m=>m.Stock).ToArray();
        var prices = sim.Prices.Count;
        Assert.Null(LocalProduction.Preview(sim, sim.FindStation("station_forge")!, "food"));
        Assert.Null(LocalProduction.Preview(sim, local, "missing"));
        var estimate = LocalProduction.Preview(sim, local, "alloy");
        Assert.NotNull(estimate);
        Assert.Equal(stock, local.Market.Select(m=>m.Stock));
        Assert.Equal(prices, sim.Prices.Count);
        for (int i=0; i<60*SimClock.TicksPerSecond; i++)
            Economy.StepStations(sim, (float)SimClock.StepSeconds);
        Assert.Equal(local.Entry("alloy")!.Stock, estimate.Value.Stock);
        Assert.Equal(Economy.BuyPrice(sim,local,"alloy"), estimate.Value.Buy);
        Assert.Equal(Economy.SellPrice(sim,local,"alloy"), estimate.Value.Sell);
    }

    [Fact]
    public void ActualDeliveryRestartsKitProductionAndChangesPrices()
    {
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        var eco = TestData.LoadEconomy();
        sim.SetupWorld(eco);
        var forge = sim.FindStation("station_forge")!;
        var design = ShipBuilder.Build(TestData.LoadBlueprint(eco.BasicShip), Round5Tests.Cat).Design!;
        var player = sim.Spawn(design, forge.Position);
        sim.PlayerShipId = player.Id;
        forge.Entry("iron_ore")!.Stock = forge.Entry("alloy")!.Stock = 0;
        float kits = forge.Entry("repair_kit")!.Stock;
        Assert.Equal(kits, LocalProduction.Preview(sim,forge,"repair_kit")!.Value.Stock);
        player.AddCargo("iron_ore", 6);
        float price = Economy.BuyPrice(sim,forge,"repair_kit");
        Assert.Equal(TradeResult.Ok,Economy.Sell(sim,player,forge,"iron_ore",6));
        var future = LocalProduction.Preview(sim,forge,"repair_kit")!.Value;
        Assert.True(future.Stock > kits);
        Assert.True(future.Buy < price);
        Assert.Equal(kits, forge.Entry("repair_kit")!.Stock);
    }
}
