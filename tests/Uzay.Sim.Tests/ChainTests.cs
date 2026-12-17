using Uzay.Sim.Data;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

/// <summary>GDD MVP: 12-15 kaynak, 2-3 kısa üretim zinciri.</summary>
public class ChainTests
{
    [Fact]
    public void Data_HasStationGoodsAndOnboardAmmunition_ThreeChains_AndGasCloud()
    {
        var eco = TestData.LoadEconomy();
        var gal = TestData.LoadGalaxy();
        Assert.InRange(eco.Goods.Count(g=>g.Id!=Ordnance.Case), 12, 15);
        Assert.Single(eco.Goods,g=>g.Id==Ordnance.Case);
        var ids = eco.Goods.Select(g => g.Id).ToHashSet();
        foreach (var a in gal.Archetypes)
        {
            foreach (var m in a.Market) Assert.Contains(m.Good, ids);
            foreach (var r in a.Recipes)
                foreach (var g in r.In.Keys.Concat(r.Out.Keys))
                    Assert.True(a.Market.Concat(a.ExtraMarket).Any(m => m.Good == g), $"{a.Id}: tarif malı {g} pazarda yok");
        }
        Assert.True(gal.Archetypes.Sum(a => a.Recipes.Count) >= 3);
        Assert.Contains(gal.FieldTypes, f => f.Goods.Any(g => g.Good == "gas"));
        // her ham madde bir alanda çıkar, her işlenmiş mal bir tarifte üretilir
        var mined = gal.FieldTypes.SelectMany(f => f.Goods.Select(g => g.Good)).ToHashSet();
        var made = gal.Archetypes.SelectMany(a => a.Recipes.SelectMany(r => r.Out.Keys)).ToHashSet();
        Assert.Contains(Manufacturing.Recipes, r=>r.Output==Ordnance.Case && r.Room=="fabricator");
        made.Add(Ordnance.Case);
        var native = gal.Archetypes.SelectMany(a => a.Market.Where(m => m.Rate > 0).Select(m => m.Good)).ToHashSet(); // istasyonun kendi ürettiği (yiyecek, kaçak mal)
        foreach (var g in ids.Where(g => !native.Contains(g)))
            Assert.True(mined.Contains(g) || made.Contains(g), g + " ne kazılıyor ne üretiliyor");
    }

    [Fact]
    public void Recipe_ConsumesInputs_StopsWithoutThem_AndRespectsCap()
    {
        var gal = TestData.LoadGalaxy();
        var forge = gal.Archetypes.First(a => a.Id == "forge");
        var st = new Station(new StationDef { Id = "f", Kind = "forge", Market = forge.Market.Select(m => m with { Rate = 0 }).ToList(), Recipes = forge.Recipes });
        var ore = st.Entry("iron_ore")!; var alloy = st.Entry("alloy")!;
        ore.Stock = 10; alloy.Stock = 0;
        Economy.StepStations(new[] { st }, 8f); // 2 tur: 4 cevher -> 2 alaşım
        Assert.Equal(6, ore.Stock, 2);
        Assert.Equal(2, alloy.Stock, 2);
        Economy.StepStations(new[] { st }, 600f);
        Assert.Equal(0, ore.Stock, 2);
        Assert.Equal(5, alloy.Stock, 2); // girdi bitti, durdu
        ore.Stock = 1000; alloy.Stock = alloy.Target * 4 - 1;
        Economy.StepStations(new[] { st }, 600f);
        Assert.Equal(alloy.Target * 4, alloy.Stock, 2); // depo sınırı
    }
}
