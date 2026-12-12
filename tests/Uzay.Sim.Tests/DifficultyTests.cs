using System.Linq;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

public class DifficultyTests
{
    private static Simulation World()
    {
        var eco = TestData.LoadEconomy();
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim.SetupGalaxy(GalaxyGenerator.Generate(TestData.LoadGalaxy(), eco, 42), eco);
        return sim;
    }

    [Fact]
    public void Presets_Order_AndKeys()
    {
        var easy = Difficulty.Presets[0].Data; var hard = Difficulty.Presets[2].Data;
        Assert.True(easy.EnemyDamage < 1 && hard.EnemyDamage > 1);
        Assert.True(easy.Income > hard.Income);
        Assert.Equal("DIFF_NORMAL", Difficulty.KeyOf(Difficulty.Normal));
        Assert.Equal("DIFF_CUSTOM", Difficulty.KeyOf(new DifficultyData(Income: 2f)));
        Assert.Equal(3f, Difficulty.Clamp(new DifficultyData(EnemyDamage: 99)).EnemyDamage);
    }

    [Fact]
    public void Apply_SetsCredits_AndIncomeScalesSales_AndSaves()
    {
        var cat = TestData.LoadCatalog();
        var a = World(); var b = World();
        Difficulty.Apply(a, Difficulty.Presets[0].Data);
        Difficulty.Apply(b, Difficulty.Presets[2].Data);
        Assert.Equal(a.Economy.StartCredits * 2, a.Credits);
        Assert.Equal(b.Economy.StartCredits * 0.5f, b.Credits);
        float Sell(Simulation sim)
        {
            var p = sim.Spawn(ShipBuilder.Build(TestData.LoadBlueprint(sim.Economy.BasicShip), cat).Design!, sim.Stations[0].Position);
            sim.PlayerShipId = p.Id;
            var good = sim.Stations[0].Def.Market.First().Good;
            p.AddCargo(good, 2);
            float c0 = sim.Credits;
            Assert.Equal(TradeResult.Ok, Economy.Sell(sim, p, sim.Stations[0], good, 2));
            return sim.Credits - c0;
        }
        Assert.True(Sell(a) > Sell(b));
        var save = SaveSystem.Capture(b, "t");
        var c = World();
        SaveSystem.Restore(c, save, cat);
        Assert.Equal(b.Difficulty, c.Difficulty);
    }
}
