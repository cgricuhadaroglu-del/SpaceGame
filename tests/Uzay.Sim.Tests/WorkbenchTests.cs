using System.Numerics;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

/// <summary>Atölye v2 (docs/atolye-v2.md): tersane fiyatı, ayna kipleri, grup döndürme.</summary>
public class WorkbenchTests
{
    private static readonly GameCatalog Cat = TestData.LoadCatalog();

    private static (Simulation sim, Station st) World()
    {
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        var eco = TestData.LoadEconomy();
        sim.SetupWorld(eco);
        sim.Mech.ResearchAll = true;
        return (sim, sim.FindStation(eco.StartStation)!);
    }

    [Fact]
    public void Quote_UsesOwnedFirst_ThenBuys_LocalCheaperThanOrder()
    {
        var (sim, st) = World();
        var local = Cat.Parts.Values.First(p => st.Def.SellsParts.Contains(p.Id) && !p.Unique);
        var order = Cat.Parts.Values.First(p => !st.Def.SellsParts.Contains(p.Id) && !p.Unique && p.Price > 0 && !p.Tags.Contains("orun"));
        var owned = new Dictionary<string, int> { [local.Id] = 1 };
        var q = Workbench.For(sim, st, Cat, owned, new[] { local.Id, local.Id, order.Id });
        Assert.Equal(1, q.Buy[local.Id]);
        Assert.Equal(1, q.Buy[order.Id]);
        Assert.Empty(q.Missing);
        Assert.Equal(local.Price + MathF.Round(order.Price * Workbench.OrderMarkup), q.Cost, 2);
    }

    [Fact]
    public void Quote_LockedOrUniqueOrUndocked_IsMissing()
    {
        var (sim, st) = World();
        var any = Cat.Parts.Values.First(p => !p.Unique);
        Assert.Single(Workbench.For(sim, null, Cat, new Dictionary<string, int>(), new[] { any.Id }).Missing); // yanaşık değil
        if (Cat.Parts.Values.FirstOrDefault(p => p.Unique) is { } uniq)
            Assert.Single(Workbench.For(sim, st, Cat, new Dictionary<string, int>(), new[] { uniq.Id }).Missing);
        sim.Mech.ResearchAll = false;
        var locked = Cat.Parts.Values.First(p => Research.PartLocked(sim, p.Id) && !p.Tags.Contains("orun"));
        Assert.False(Workbench.CanBuy(sim, st, locked));
        Assert.Empty(Workbench.For(sim, st, Cat, new Dictionary<string, int> { [locked.Id] = 1 }, new[] { locked.Id }).Missing); // elindeyse sorun yok
    }

    [Fact]
    public void Apply_ChargesAndReturnsRemovedPartsToStorage()
    {
        var (sim, st) = World();
        var a = Cat.Parts.Values.First(p => !p.Unique && p.Price > 0 && !p.Tags.Contains("orun"));
        var b = Cat.Parts.Values.First(p => !p.Unique && p.Price > 0 && p.Id != a.Id && !p.Tags.Contains("orun"));
        var owned = new Dictionary<string, int> { [a.Id] = 2 }; // gemide iki a vardı
        var parts = new[] { a.Id, b.Id };                       // yeni tasarım: bir a, bir b
        var q = Workbench.For(sim, st, Cat, owned, parts);
        sim.Credits = q.Cost - 1;
        Assert.Equal(TradeResult.NotEnoughCredits, Workbench.Apply(sim, q, owned, parts));
        sim.Credits = q.Cost + 50;
        Assert.Equal(TradeResult.Ok, Workbench.Apply(sim, q, owned, parts, extraCost: 20));
        Assert.Equal(30, sim.Credits, 2);
        Assert.Equal(1, sim.Inventory[a.Id]);       // sökülen a depoda
        Assert.False(sim.Inventory.ContainsKey(b.Id));
    }

    [Fact]
    public void HullCost_GrowCosts_ShrinkIsFree()
    {
        var t = Cat.Hulls.Values.First(h => !h.NpcOnly);
        var bigger = CustomHull.Make(t, Enumerable.Repeat(new string('#', t.Width + 1), t.Height + 1).ToArray());
        Assert.True(Workbench.HullCost(t, bigger, 0.5f) > 0);
        Assert.Equal(0, Workbench.HullCost(bigger, t, 0.5f));
        Assert.Equal(0, Workbench.HullCost(t, t, 0.5f));
    }

    [Fact]
    public void Mirrors_ModesGiveRightCounts()
    {
        var hull = Cat.Hulls["hull_destroyer"];
        var p = new PartPlacement("laser", 1.5f, 0.5f, 90);
        Assert.Empty(DesignTools.Mirrors(p, hull, 0));
        Assert.Single(DesignTools.Mirrors(p, hull, 1));
        var mx = Assert.Single(DesignTools.Mirrors(new PartPlacement("laser", 1.5f, 0.5f, 0), hull, 2));
        Assert.Equal(180, mx.Rot);
        Assert.Equal(hull.Width - 1.5f, mx.X);
        Assert.Equal(3, DesignTools.Mirrors(p, hull, 3).Count);
        // eksen üstündeki parça kendisiyle eşleşmez
        Assert.Empty(DesignTools.Mirrors(new PartPlacement("laser", 1.5f, hull.Height / 2f, 0), hull, 1));
    }

    [Fact]
    public void RotateGroup_FourTimes_IsIdentity_AndKeepsGridAlignment()
    {
        var parts = new List<PartPlacement> { new("a", 2.5f, 1.5f, 0), new("b", 4f, 2f, 90), new("c", 3.5f, 3f, 180) };
        var pivot = new Vector2(2.5f, 1.5f);
        var once = DesignTools.RotateGroup(parts, pivot, 1);
        Assert.Equal(90, once[0].Rot);
        Assert.Equal(new Vector2(2.5f, 1.5f), new Vector2(once[0].X, once[0].Y));
        Assert.Equal(new Vector2(2f, 3f), new Vector2(once[1].X, once[1].Y)); // (1.5, 0.5) → (-0.5, 1.5)
        var full = DesignTools.RotateGroup(once, pivot, 3);
        for (int i = 0; i < parts.Count; i++)
        {
            Assert.Equal(parts[i].X, full[i].X, 3);
            Assert.Equal(parts[i].Y, full[i].Y, 3);
            Assert.Equal(parts[i].Rot, full[i].Rot);
        }
        var flip = DesignTools.FlipGroup(parts, pivot);
        Assert.Equal(1f, flip[1].Y, 3);
        Assert.Equal(270, flip[1].Rot);
    }

    /// <summary>Kare kare gemi (14.12): gövde sınırı şablona bağlı değil; her kare vuruş testinde ve değerlerde tek tek sayılır.</summary>
    [Fact]
    public void TileHull_AnyShapeFromAnyTemplate_HitsAndStatsFollowTiles()
    {
        var t = Cat.Hulls["hull_scout"];
        // şablonun 3 katından büyük, L biçimli gövde: 20×8 + 4×4 kuyruk
        var rows = Enumerable.Repeat(new string('#', 20), 8).Concat(Enumerable.Repeat(new string('#', 4), 4)).ToArray();
        Assert.True(CustomHull.Cells(rows) > t.Cells * 3);
        Assert.Null(CustomHull.Check(t, rows));
        Assert.Null(CustomHull.Check(t, new[] { "##", "##" }));               // en küçük gemi: 4 kare
        Assert.Equal("SHAPE_ERR_SMALL", CustomHull.Check(t, new[] { "###" }));
        Assert.Equal("SHAPE_ERR_SPLIT", CustomHull.Check(t, new[] { "##.##", "##.##" }));

        var bp = new Blueprint { Id = "x", Hull = t.Id, Shape = rows };
        var d = ShipBuilder.Build(bp, Cat).Design!;
        Assert.True(d.Hull.Custom);
        Assert.Equal(176, d.Hull.Cells);
        Assert.Equal(t.Hp * 176 / t.Cells, d.Hull.Hp, 1);
        Assert.Equal(CustomHull.CellPrice(t) * 176, d.Hull.Price, 1);
        Assert.True(d.TryHit(d.CellToLocal(new Vector2(19.5f, 0.5f)), out _));  // eklenen kare vurulur
        Assert.True(d.TryHit(d.CellToLocal(new Vector2(2.5f, 10.5f)), out _));  // kuyruk karesi
        Assert.False(d.TryHit(d.CellToLocal(new Vector2(10.5f, 10.5f)), out _)); // boş kare vurulmaz

        // tek kare sökülünce o kare artık vurulmaz, kalan gövde geçerli
        var cut = CustomHull.Set(rows, 19, 0, false);
        var d2 = ShipBuilder.Build(bp with { Shape = cut }, Cat).Design!;
        Assert.Equal(175, d2.Hull.Cells);
        Assert.False(d2.TryHit(d2.CellToLocal(new Vector2(19.5f, 0.5f)), out _));

        // kayıt: çizilmiş gövde kareleriyle birlikte döner
        var back = BlueprintShare.Import(BlueprintShare.Export(bp with { Shape = cut }), Cat, Array.Empty<string>()).Blueprint!;
        Assert.Equal(cut.Select(r => r.TrimEnd('.')), back.Shape!.Select(r => r.TrimEnd('.')));
    }
}
