using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Xunit;

namespace Uzay.Sim.Tests;

/// <summary>v0.70: omurga kuralı (ince boyun), ırk gemilerinin boyun ölçüsü, saçmalı silahın hasar/sn gösterimi.</summary>
public class Round70Tests
{
    private static readonly GameCatalog Cat = TestData.LoadCatalog();
    private static ShipDesign Design(string id) => ShipBuilder.Build(TestData.LoadBlueprint(id), Cat).Design!;

    [Fact]
    public void RaceShips_HaveNoFatalNeck()
    {
        foreach (var race in new[] { "kehribar", "mavi", "korsan", "orun", "kul", "orgu" })
            foreach (var role in new[] { "hauler", "corvette", "frigate", "cruiser", "battleship", "dreadnought" })
            {
                var c = DesignCells.For(Design(race + "_" + role));
                Assert.True(c.NeckLoss <= 0.45f, $"{race}_{role}: 1-3 kare kopunca gövdenin %{c.NeckLoss * 100:0} kadarı köprüden ayrılıyor");
            }
    }

    [Fact]
    public void Keel_ReinforcesCellsWhoseLossSplitsTheShip()
    {
        // iki blok, arada iki kare eninde boyun: boyun kareleri güçlenir, blok içi kareler sıradan kalır
        var c = DesignCells.For(Design("kul_corvette"));
        Assert.True(c.NeckLoss >= HullDamage.KeelLoss);
        Assert.Contains(c.Keel, k => k > 1.5f);
        Assert.All(c.Keel, k => Assert.InRange(k, 1f, HullDamage.KeelMax));
        var thick = DesignCells.For(Design("heavy_cruiser"));
        Assert.All(thick.Keel, k => Assert.Equal(1f, k));
    }

    [Fact]
    public void Dps_CountsPellets()
    {
        var d = Design("kul_corvette"); // kul_dust: 5 saçma
        float sum = 0;
        foreach (var p in d.Parts) if (p.Def.IsGun) sum += p.Def.Damage * System.Math.Max(1, p.Def.Pellets) * p.Def.SustainedRate;
        Assert.Equal(sum, d.Stats.Dps, 1);
        Assert.Contains(d.Parts, p => p.Def.Pellets > 1);
    }
}
