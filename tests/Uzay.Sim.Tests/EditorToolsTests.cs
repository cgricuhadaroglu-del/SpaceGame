using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Xunit;

namespace Uzay.Sim.Tests;

/// <summary>8. tur editör kolaylıkları (görev 155-161).</summary>
public class EditorToolsTests
{
    private static GameCatalog Cat => Round5Tests.Cat;

    [Fact]
    public void History_UndoRedo_RoundTrips()
    {
        var h = new EditHistory<int>();
        Assert.False(h.CanUndo);
        h.Push(1); h.Push(2);
        Assert.Equal(2, h.Undo(3));
        Assert.Equal(1, h.Undo(2));
        Assert.False(h.CanUndo);
        Assert.Equal(2, h.Redo(1));
        h.Push(5); // yeni değişiklik yinelemeyi siler
        Assert.False(h.CanRedo);
    }

    [Fact]
    public void Mirror_FlipsYAndRotation()
    {
        var hull = Cat.Hulls["hull_destroyer"];
        var m = DesignTools.Mirror(new PartPlacement("laser", 4, 1, 90), hull);
        Assert.Equal(hull.Height - 1, m.Y);
        Assert.Equal(270, m.Rot);
        Assert.Equal(4, m.X);
        Assert.True(DesignTools.OnAxis(new PartPlacement("laser", 4, hull.Height / 2f), hull));
    }

    [Fact]
    public void Complete_EmptyHull_BecomesValid()
    {
        foreach (var hull in Cat.Hulls.Values.Where(h => !h.NpcOnly))
        {
            var bp = new Blueprint { Id = "t", Hull = hull.Id };
            var (parts, added) = DesignTools.Complete(bp, Cat);
            Assert.NotEmpty(added);
            var r = ShipBuilder.Build(bp with { Parts = parts }, Cat);
            Assert.True(r.IsValid, hull.Id + ": " + string.Join(",", r.Issues.Select(i => i.Code)));
        }
    }

    [Fact]
    public void Complete_RespectsAvailability()
    {
        var bp = new Blueprint { Id = "t", Hull = "hull_destroyer" };
        var (_, added) = DesignTools.Complete(bp, Cat, available: id => id != "bridge");
        Assert.DoesNotContain("bridge", added);
    }

    [Fact]
    public void ShippedDesigns_HaveRoles_AndFixKeysExist()
    {
        var roles = Directory.GetFiles(Path.Combine(TestData.DataDir, "ships"), "*.json")
            .Select(f => Path.GetFileNameWithoutExtension(f))
            .Select(id => ShipBuilder.Build(TestData.LoadBlueprint(id), Cat).Design)
            .Where(d => d is not null).Select(d => DesignTools.Role(d!)).Distinct().ToList();
        Assert.Contains("COMBAT", roles);
        Assert.Contains("CARGO", roles);
        var keys = File.ReadAllLines(Path.Combine(TestData.DataDir, "..", "locale", "strings.csv")).Select(l => l.Split(',')[0].Trim('"')).ToHashSet();
        foreach (var c in Enum.GetValues<BuildIssueCode>())
            Assert.Contains(DesignTools.FixKey(new BuildIssue(c)), keys);
        foreach (var r in new[] { "SUPPORT", "MINING", "CARGO", "COMBAT", "SCOUT", "GENERAL" })
            Assert.Contains("DESIGN_ROLE_" + r, keys);
    }
}
