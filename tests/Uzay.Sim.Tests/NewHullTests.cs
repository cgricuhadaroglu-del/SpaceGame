using Uzay.Sim.Ships;

namespace Uzay.Sim.Tests;

/// <summary>3. tur gövdeleri: ağır fırkateyn (savaş) ve derin madenci.</summary>
public class NewHullTests
{
    private static readonly Data.GameCatalog Cat = TestData.LoadCatalog();
    private static ShipDesign D(string id) => ShipBuilder.Build(TestData.LoadBlueprint(id), Cat).Design!;

    [Fact]
    public void Frigate_IsTougherAndBetterArmedThanCorvette()
    {
        var f = D("heavy_frigate"); var c = D("patrol_corvette");
        Assert.True(f.Stats.Hp > c.Stats.Hp);
        Assert.True(f.Stats.Dps >= c.Stats.Dps);
        Assert.True(f.Stats.Mass > c.Stats.Mass);
    }

    [Fact]
    public void Miner_HasMoreCargoAndTwoLasers()
    {
        var m = D("deep_miner"); var b = D("mining_barge");
        Assert.True(m.Stats.Cargo > b.Stats.Cargo);
        Assert.Equal(2, TestData.LoadBlueprint("deep_miner").Parts.Count(p => p.Part == "mining_laser"));
    }

    [Fact]
    public void NewShips_AreBuyableAtShipyards()
    {
        var eco = TestData.LoadEconomy();
        Assert.Contains("heavy_frigate", eco.FleetShips);
        Assert.Contains("deep_miner", eco.FleetShips);
    }
}
