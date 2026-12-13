using Uzay.Sim.Data;
using Uzay.Sim.Ships;

namespace Uzay.Sim.Tests;

public class ShipBuilderTests
{
    private static readonly GameCatalog Cat = TestData.LoadCatalog();

    private static Blueprint Scout(params PartPlacement[] extra)
    {
        var bp = TestData.LoadBlueprint("light_scout");
        return bp with { Parts = bp.Parts.Concat(extra).ToList() };
    }

    [Theory]
    [MemberData(nameof(ShippedBlueprints))]
    public void ShippedBlueprints_AreValid(string id)
    {
        var r = ShipBuilder.Build(TestData.LoadBlueprint(id), Cat);
        Assert.True(r.IsValid, string.Join(", ", r.Issues));
    }

    public static IEnumerable<object[]> ShippedBlueprints() => TestData.BlueprintIds.Select(i => new object[] { i });

    [Fact]
    public void UnknownHull_GivesNoDesign()
    {
        var r = ShipBuilder.Build(new Blueprint { Id = "x", Hull = "nope" }, Cat);
        Assert.Null(r.Design);
        Assert.Contains(r.Issues, i => i.Code == BuildIssueCode.UnknownHull);
    }

    [Fact]
    public void PartOutsideHull_IsReported()
    {
        var r = ShipBuilder.Build(Scout(new PartPlacement("armor_plate", 0.5f, 0.5f)), Cat); // (0,0) '.' hücre
        Assert.False(r.IsValid);
        Assert.Contains(r.Issues, i => i.Code == BuildIssueCode.OutsideHull && i.PartIndex == 7);
    }

    [Fact]
    public void Overlap_IsReported()
    {
        var r = ShipBuilder.Build(Scout(new PartPlacement("armor_plate", 4.5f, 2.5f)), Cat); // köprünün üstü
        Assert.Contains(r.Issues, i => i.Code == BuildIssueCode.Overlap);
    }

    [Fact]
    public void Rotation_SwapsFootprint()
    {
        // 2x1 zırh 90 derece dönünce 1x2 olur: (2,3)-(2,4) boş ve takılabilir.
        var r = ShipBuilder.Build(Scout(new PartPlacement("armor_plate_wide", 2.5f, 4f, 90)), Cat);
        Assert.True(r.IsValid, string.Join(", ", r.Issues));
        var placed = r.Design!.Parts[^1];
        Assert.Equal((1f, 2f), (placed.W, placed.H));
    }

    [Fact]
    public void Engine_MayFaceAnyWay_SinceDirectionalThrust()
    {
        // tur 34 (yönlü itki): ters motor artık hata değil, fren itkisi verir
        var r = ShipBuilder.Build(Scout(new PartPlacement("engine_small", 2.5f, 3.5f, 180)), Cat);
        Assert.DoesNotContain(r.Issues, i => i.Code == BuildIssueCode.EngineNotFacingBack);
    }

    [Fact]
    public void PowerDeficit_IsReported()
    {
        // Reaktörü çıkar: çekim var, üretim yok.
        var bp = TestData.LoadBlueprint("light_scout");
        bp = bp with { Parts = bp.Parts.Where(p => p.Part != "reactor_small").ToList() };
        var r = ShipBuilder.Build(bp, Cat);
        Assert.Contains(r.Issues, i => i.Code == BuildIssueCode.PowerDeficit);
        Assert.NotNull(r.Design); // editör yine de çizebilsin
    }

    [Fact]
    public void OverMassLimit_IsReported()
    {
        var cat = TestData.LoadCatalog();
        cat.AddPart(new PartDef { Id = "lead", Category = PartCategory.Armor, Mass = 100 });
        var r = ShipBuilder.Build(Scout(new PartPlacement("lead", 2.5f, 3.5f)), cat);
        Assert.Contains(r.Issues, i => i.Code == BuildIssueCode.OverMassLimit);
    }

    [Fact]
    public void MissingEngineAndBridge_AreReported()
    {
        var r = ShipBuilder.Build(new Blueprint { Id = "x", Hull = "hull_scout" }, Cat);
        Assert.Contains(r.Issues, i => i.Code == BuildIssueCode.NoEngine);
        Assert.Contains(r.Issues, i => i.Code == BuildIssueCode.NoBridge);
    }

    [Fact]
    public void Stats_SumHullAndParts()
    {
        var d = ShipBuilder.Build(TestData.LoadBlueprint("light_scout"), Cat).Design!;
        // gövde 8 + 2×1.5 motor + 3 reaktör + 2 köprü + 1.5 lazer + 2 maden lazeri + 1.5 zırh (4. tur dengesi)
        Assert.Equal(21f, d.Stats.Mass, 3);
        Assert.Equal(300f, d.Stats.MainThrust, 3);
        Assert.True(d.Stats.Inertia > 0);
    }

    [Fact]
    public void SymmetricShip_HasCenterOfMassOnAxis()
    {
        var d = ShipBuilder.Build(new Blueprint { Id = "x", Hull = "hull_scout" }, Cat).Design!;
        Assert.Equal(0f, d.Stats.CenterOfMass.X, 4);
        Assert.Equal(0f, d.Stats.CenterOfMass.Y, 4);
    }

    [Fact]
    public void IssueTextKeys_ExistInStringsCsv()
    {
        var csv = File.ReadAllText(Path.Combine(TestData.DataDir, "..", "locale", "strings.csv"));
        foreach (BuildIssueCode code in Enum.GetValues<BuildIssueCode>())
        {
            var key = new BuildIssue(code).TextKey;
            Assert.Contains("\n" + key + ",", csv);
        }
    }

    [Fact]
    public void FreePlacement_OffGrid_IsValid()
    {
        var r = ShipBuilder.Build(Scout(new PartPlacement("armor_plate", 3.25f, 0.5f)), Cat);
        Assert.True(r.IsValid, string.Join(", ", r.Issues));
        Assert.Equal(3.25f, r.Design!.Parts[^1].CX);
    }

    [Fact]
    public void SupportFraction_CountsHullCoverage()
    {
        var hull = Cat.Hulls["hull_scout"];
        // satır 2 tamamen dolu (x 0..7); 2x1 dikdörtgenin yarısı burnun dışında
        Assert.Equal(0.5f, ShipBuilder.SupportFraction(hull, new RectF(6, 2, 2, 1)), 2);
        Assert.Equal(1f, ShipBuilder.SupportFraction(hull, new RectF(1, 2, 2, 1)), 2);
    }

    [Fact]
    public void PartialOverhang_AllowedAboveMinSupport()
    {
        var hull = Cat.Hulls["hull_hauler"];
        // hauler sağ kenarı x=9; 2x1 parça %62,5 gövdede
        var code = ShipBuilder.CheckPlacement(hull, Array.Empty<PlacedPart>(), Cat.Parts["armor_plate_wide"], new System.Numerics.Vector2(8.75f, 3.5f), 0);
        Assert.Null(code);
        var tooFar = ShipBuilder.CheckPlacement(hull, Array.Empty<PlacedPart>(), Cat.Parts["armor_plate_wide"], new System.Numerics.Vector2(9.6f, 3.5f), 0);
        Assert.Equal(BuildIssueCode.OutsideHull, tooFar);
    }

    [Fact]
    public void EdgeTouching_IsNotOverlap()
    {
        var hull = Cat.Hulls["hull_hauler"];
        var a = new PlacedPart(Cat.Parts["armor_plate"], 4.5f, 3.5f, 0, 1, 1);
        Assert.Null(ShipBuilder.CheckPlacement(hull, new[] { a }, Cat.Parts["armor_plate"], new System.Numerics.Vector2(5.5f, 3.5f), 0));
        Assert.Equal(BuildIssueCode.Overlap, ShipBuilder.CheckPlacement(hull, new[] { a }, Cat.Parts["armor_plate"], new System.Numerics.Vector2(5.3f, 3.5f), 0));
    }
}
