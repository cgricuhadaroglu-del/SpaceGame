using System.Numerics;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Xunit;

namespace Uzay.Sim.Tests;

public class CellShapeTests
{
    private static GameCatalog Cat => Round5Tests.Cat;

    [Fact]
    public void Shapes_AreaEdgesAndFlips()
    {
        Assert.Equal(0.5f, CellShapes.Area('a'), 3);
        Assert.Equal(0.5f, CellShapes.Area('e'), 3);
        Assert.Equal(0.875f, CellShapes.Area('i'), 3);
        Assert.InRange(CellShapes.Area('m'), 0.74f, 0.79f);
        Assert.Equal(12, CellShapes.Edges('a')); // dik köşe sol alt: sol + alt dolu
        Assert.Equal(9, CellShapes.Edges('b'));  // sol üst
        Assert.Equal(4, CellShapes.Edges('e'));  // tepe yukarı: yalnız taban
        Assert.True(CellShapes.Contains('a', 0.2f, 0.8f));
        Assert.False(CellShapes.Contains('a', 0.8f, 0.2f));
        Assert.Equal('b', CellShapes.FlipY('a'));
        Assert.Equal('d', CellShapes.FlipX('a'));
        Assert.Equal('g', CellShapes.FlipY('e'));
        Assert.Equal('e', CellShapes.FlipX('e'));
        Assert.Equal('a', CellShapes.Rotate('d', 1));
        // ayna = geometrinin aynası: her biçim için çokgen köşeleri eşleşmeli
        for (char c = 'a'; c <= 'p'; c++)
        {
            var fy = CellShapes.Polygon(CellShapes.FlipY(c)); var fx = CellShapes.Polygon(CellShapes.FlipX(c));
            foreach (var p in CellShapes.Polygon(c))
            {
                Assert.Contains(fy, q => Vector2.Distance(q, new Vector2(p.X, 1 - p.Y)) < 1e-4f);
                Assert.Contains(fx, q => Vector2.Distance(q, new Vector2(1 - p.X, p.Y)) < 1e-4f);
            }
        }
    }

    private static Blueprint Wedged() => new()
    {
        Id = "wedged", Hull = "hull_corvette",
        // burun sağda: sağ üst ve sağ alt köşe dik üçgen (eğik yüz buruna bakar)
        Shape = new[] { "####b", "#####", "#####", "####a" },
        Parts = new()
        {
            new("bridge", 3, 1.5f), new("reactor_small", 1, 1), new("engine_small", 0.5f, 2.5f), new("engine_small", 0.5f, 3.5f),
            new("armor_wedge", 4.5f, 0.5f, 90), new("armor_wedge", 4.5f, 3.5f, 0),
        },
    };

    [Fact]
    public void WedgeHull_ScalesByArea_AndTakesOnlyMatchingArmor()
    {
        var res = ShipBuilder.Build(Wedged(), Cat);
        Assert.True(res.IsValid, string.Join(",", res.Issues.Select(i => i.Code + ":" + i.PartIndex)));
        var d = res.Design!;
        Assert.Equal(20, d.Hull.Cells);
        Assert.Equal(19f, d.Hull.Area, 3);
        var t = Cat.Hulls["hull_corvette"];
        Assert.Equal(t.Hp * 19f / t.Cells, d.Hull.Hp, 2);
        // yanlış yön ve tam kare: biçimli zırh oturmaz; sıradan parça biçimli kareye oturmaz
        Assert.Equal(BuildIssueCode.OutsideHull, ShipBuilder.CheckPlacement(d.Hull, Array.Empty<PlacedPart>(), Cat.Parts["armor_wedge"], new Vector2(4.5f, 0.5f), 0));
        Assert.Equal(BuildIssueCode.OutsideHull, ShipBuilder.CheckPlacement(d.Hull, Array.Empty<PlacedPart>(), Cat.Parts["armor_wedge"], new Vector2(2.5f, 2.5f), 0));
        Assert.Equal(BuildIssueCode.OutsideHull, ShipBuilder.CheckPlacement(d.Hull, Array.Empty<PlacedPart>(), Cat.Parts["armor_plate"], new Vector2(4.5f, 0.5f), 0));
    }

    /// <summary>
    /// v0.64 (kullanıcı 15.12): "iki ters/ayna üçgen aynı kareye yerleşmemeli". Biçimli kare tek parçalıdır:
    /// dolu biçimli kareye hiçbir yön ve ailede ikinci biçimli zırh konmaz, boş kalan yarı doldurulamaz.
    /// </summary>
    [Fact]
    public void ShapedCell_HoldsOnlyOnePiece_NoMirroredTwinInSameCell()
    {
        var d = ShipBuilder.Build(Wedged(), Cat).Design!;
        var at = new Vector2(4.5f, 0.5f); // 'b' karesi, üstünde armor_wedge@90
        foreach (var id in new[] { "armor_wedge", "armor_tri", "armor_bevel", "armor_round", "armor_wedge_t4" })
            foreach (int rot in new[] { 0, 90, 180, 270 })
                Assert.NotNull(ShipBuilder.CheckPlacement(d.Hull, d.Parts, Cat.Parts[id], at, rot));
        // tamamlayıcı (ters) üçgen: gövde karesi o yönde olsa bile kare doluyken konmaz; çakışma payı ne olursa olsun
        var loose = new BuildSettings { OverlapTolerance = 0.9f, MinSupport = 0f };
        var flipped = CustomHull.Make(Cat.Hulls["hull_corvette"], new[] { "####d", "#####", "#####", "####a" }); // (4,0) artık ters üçgen
        Assert.Equal(BuildIssueCode.Overlap, ShipBuilder.CheckPlacement(flipped, d.Parts, Cat.Parts["armor_wedge"], at, 270, loose));
        Assert.Null(ShipBuilder.CheckPlacement(flipped, d.Parts.Where(p => p.Def.Shape is null).ToList(), Cat.Parts["armor_wedge"], at, 270, loose));
        // biçimli zırhın karesine taşan sıradan parça da konmaz (pay büyük olsa bile)
        Assert.Equal(BuildIssueCode.Overlap, ShipBuilder.CheckPlacement(d.Hull, d.Parts, Cat.Parts["armor_plate"], new Vector2(4.4f, 0.5f), 0, loose));
        // tasarımda aynı kareye iki ters üçgen yazılmışsa (elle düzenlenmiş dosya) ikincisi sorun olarak işaretlenir, ilki kalır
        var twin = Wedged() with { Parts = Wedged().Parts.Append(new PartPlacement("armor_wedge", 4.5f, 0.5f, 270)).ToList() };
        var res = ShipBuilder.Build(twin, Cat);
        Assert.False(res.IsValid);
        Assert.Equal(1, res.Design!.Parts.Count(p => p.Rect.Contains(new Vector2(4.5f, 0.5f))));
    }

    /// <summary>Hazır gemilerin hiçbirinde bir karede birden çok biçimli parça yok (kural eski tasarımları bozmuyor).</summary>
    [Fact]
    public void ShippedDesigns_HaveAtMostOneShapedPiecePerCell()
    {
        foreach (var file in Directory.GetFiles(Path.Combine(TestData.DataDir, "ships"), "*.json"))
        {
            var bp = TestData.LoadBlueprint(Path.GetFileNameWithoutExtension(file));
            var seen = new HashSet<(int, int)>();
            foreach (var p in bp.Parts)
                if (Cat.Parts.TryGetValue(p.Part, out var def) && def.Shape is not null)
                    Assert.True(seen.Add(((int)MathF.Floor(p.X), (int)MathF.Floor(p.Y))), $"{bp.Id}: ({p.X},{p.Y}) karesinde iki biçimli parça");
        }
    }

    [Fact]
    public void WedgeCell_HitOnlyInsideTriangle()
    {
        var d = ShipBuilder.Build(Wedged() with { Parts = Wedged().Parts.Take(4).ToList() }, Cat).Design!;
        // (4,0) karesi 'b': dik köşe sol üst → sol üst yarı dolu, sağ alt yarı boş
        Assert.True(d.TryHit(d.CellToLocal(new Vector2(4.2f, 0.2f)), out _));
        Assert.False(d.TryHit(d.CellToLocal(new Vector2(4.8f, 0.8f)), out _));
        var armored = ShipBuilder.Build(Wedged(), Cat).Design!;
        Assert.True(armored.TryHit(armored.CellToLocal(new Vector2(4.2f, 0.2f)), out int part));
        Assert.Equal("armor_wedge", armored.Parts[part].Def.Id);
        Assert.False(armored.TryHit(armored.CellToLocal(new Vector2(4.8f, 0.8f)), out _));
    }

    [Fact]
    public void ShapedCells_ConnectOnlyThroughSolidEdges()
    {
        // 'e' (tepe yukarı) yalnız tabanından bağlanır: yanındaki kareye bağlı sayılmaz
        Assert.False(CustomHull.Connected(new[] { "##e" }));
        Assert.True(CustomHull.Connected(new[] { "..e", "###" }));
        // 'a' (dik köşe sol alt) sağındaki kareye bağlanmaz, solundakine bağlanır
        Assert.False(CustomHull.Connected(new[] { "a#" }));
        Assert.True(CustomHull.Connected(new[] { "#a" }));
        Assert.Null(CustomHull.Check(Cat.Hulls["hull_corvette"], Wedged().Shape!));
    }

    [Fact]
    public void WedgeCell_HasHalfHp_AndTotalStaysHullMax()
    {
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        var ship = sim.Spawn(ShipBuilder.Build(Wedged(), Cat).Design!, Vector2.Zero);
        var hc = HullDamage.Ensure(ship);
        int wedge = 0 * hc.D.W + 4, full = 1 * hc.D.W + 4;
        Assert.Equal(hc.MaxOf(full) * 0.5f, hc.MaxOf(wedge), 3);
        Assert.Equal(ship.HullMax, ship.HullHp, 1);
        HullDamage.DestroyCell(sim, ship, 4, 0);
        Assert.False(ship.IsPartAlive(4)); // üstündeki üçgen zırh kareyle gider
        Assert.True(ship.HullHp < ship.HullMax);
    }

    [Fact]
    public void CapitalParts_NeedBigHull_AndMirrorKeepsGeometry()
    {
        var small = Cat.Hulls["hull_corvette"];
        var big = Cat.Hulls["hull_dreadnought"];
        var colossus = Cat.Parts["engine_colossus"];
        Assert.Equal(BuildIssueCode.HullTooSmall, ShipBuilder.CheckPlacement(small, Array.Empty<PlacedPart>(), colossus, new Vector2(2.5f, 2.5f), 0));
        foreach (var p in Cat.Parts.Values.Where(p => p.MinClass > 0 && !Variants.IsVariant(p.Id)))
        {
            Assert.True(p.Width * p.Height >= 4, p.Id);
            Assert.True(p.MinClass <= big.SizeClass, p.Id);
        }
        Assert.True(colossus.Thrust > Cat.Parts["engine_titan"].Thrust * 1.5f);
        Assert.True(Cat.Parts["reactor_core"].PowerOutput > Cat.Parts["reactor_fusion"].PowerOutput * 2);
        // borda aynası: sağ üst köşe zırhı (90°) sağ alt köşe zırhına (0°) döner
        var m = DesignTools.Mirror(new PartPlacement("armor_wedge", 4.5f, 0.5f, 90), ShipBuilder.Build(Wedged(), Cat).Design!.Hull);
        Assert.Equal(0, m.Rot);
        Assert.Equal(3.5f, m.Y);
    }
}

public class ShapedShipTests
{
    [Theory]
    [InlineData("arrow_corvette", 1)]
    [InlineData("bevel_frigate", 2)]
    [InlineData("bastion_cruiser", 3)]
    [InlineData("siege_battleship", 4)]
    [InlineData("colossus", 4)]
    public void ShapedReadyShips_AreValid(string id, int sizeClass)
    {
        var bp = TestData.LoadBlueprint(id);
        var res = ShipBuilder.Build(bp, Round5Tests.Cat);
        Assert.True(res.IsValid, id + ": " + string.Join(",", res.Issues.Select(i => i.Code + ":" + i.PartIndex)));
        var d = res.Design!;
        Assert.True(d.Hull.HasShapes);
        Assert.Equal(sizeClass, d.Hull.SizeClass);
        Assert.Contains(d.Parts, p => p.Def.Shape is not null);
        Assert.True(d.Stats.MainThrust / d.Stats.Mass > 3f, $"{id}: itki/kütle {d.Stats.MainThrust / d.Stats.Mass:0.0}");
    }
}
