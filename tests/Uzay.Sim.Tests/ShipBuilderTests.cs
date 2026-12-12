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
        var r = ShipBuilder.Build(Scout(new PartPlacement("armor_plate", 0, 0)), Cat); // (0,0) '.' hücre
        Assert.False(r.IsValid);
        Assert.Contains(r.Issues, i => i.Code == BuildIssueCode.OutsideHull && i.PartIndex == 6);
    }

    [Fact]
    public void Overlap_IsReported()
    {
        var r = ShipBuilder.Build(Scout(new PartPlacement("armor_plate", 4, 2)), Cat); // köprünün üstü
        Assert.Contains(r.Issues, i => i.Code == BuildIssueCode.Overlap);
    }

    [Fact]
    public void Rotation_SwapsFootprint()
    {
        // 2x1 zırh 90 derece dönünce 1x2 olur: (2,3)-(2,4) boş ve takılabilir.
        var r = ShipBuilder.Build(Scout(new PartPlacement("armor_plate_wide", 2, 3, 90)), Cat);
        Assert.True(r.IsValid, string.Join(", ", r.Issues));
        var placed = r.Design!.Parts[^1];
        Assert.Equal((1, 2), (placed.W, placed.H));
    }

    [Fact]
    public void EngineMustFaceBack()
    {
        var r = ShipBuilder.Build(Scout(new PartPlacement("engine_small", 2, 3, 180)), Cat);
        Assert.Contains(r.Issues, i => i.Code == BuildIssueCode.EngineNotFacingBack);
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
        var r = ShipBuilder.Build(Scout(new PartPlacement("lead", 2, 3)), cat);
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
        // gövde 8 + 2×1.5 motor + 3 reaktör + 2 köprü + 1.5 lazer + 2 maden lazeri
        Assert.Equal(19.5f, d.Stats.Mass, 3);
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
}
