using System.Linq;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Xunit;

namespace Uzay.Sim.Tests;

public class BlueprintShareTests
{
    private static readonly GameCatalog Cat = TestData.LoadCatalog();

    [Fact]
    public void ExportImport_RoundTrips_AndRenamesOnClash()
    {
        var bp = TestData.LoadBlueprint("light_scout") with { Id = "user_kartal", NameKey = "Kartal" };
        string text = BlueprintShare.Export(bp);
        Assert.Contains("\"format\": \"uzay-ship\"", text.Replace("\":\"", "\": \""));
        var r = BlueprintShare.Import(text, Cat, new[] { "user_kartal" });
        Assert.Null(r.ErrorKey);
        Assert.Equal("user_kartal_2", r.Blueprint!.Id);
        Assert.Equal("Kartal", r.Blueprint.NameKey);
        Assert.Equal(bp.Parts.Count, r.Blueprint.Parts.Count);
        Assert.Equal(bp.Hull, r.Blueprint.Hull);
    }

    [Fact]
    public void BareBlueprintJson_IsAccepted()
    {
        var bp = TestData.LoadBlueprint("light_scout");
        var r = BlueprintShare.Import(GameCatalog.ToJson(bp), Cat, Enumerable.Empty<string>());
        Assert.Null(r.ErrorKey);
        Assert.StartsWith("user_", r.Blueprint!.Id);
    }

    [Theory]
    [InlineData("{ not json", "SHARE_ERR_PARSE")]
    [InlineData("{\"format\":\"other\",\"version\":1,\"blueprint\":{}}", "SHARE_ERR_FORMAT")]
    [InlineData("{\"format\":\"uzay-ship\",\"version\":99,\"blueprint\":{}}", "SHARE_ERR_VERSION")]
    [InlineData("{\"id\":\"x\",\"hull\":\"hull_nope\",\"parts\":[]}", "SHARE_ERR_HULL")]
    [InlineData("{\"id\":\"x\",\"hull\":\"hull_scout\",\"parts\":[{\"part\":\"death_ray\",\"x\":1,\"y\":1}]}", "SHARE_ERR_PART")]
    [InlineData("{\"id\":\"x\",\"hull\":\"hull_nest\",\"parts\":[]}", "SHARE_ERR_HULL")]
    public void BadFiles_AreRejected(string text, string key)
    {
        Assert.Equal(key, BlueprintShare.Import(text, Cat, Enumerable.Empty<string>()).ErrorKey);
    }

    [Fact]
    public void Sanitize_MakesSafeIds()
    {
        Assert.Equal("user_a__b", BlueprintShare.Sanitize("A/.B"));
        Assert.Equal("user_ship", BlueprintShare.Sanitize("../"));
        Assert.Equal("user_x", BlueprintShare.Sanitize("user_x"));
    }
}
