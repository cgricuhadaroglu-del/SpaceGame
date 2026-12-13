using Uzay.Sim.Data;

namespace Uzay.Sim.Tests;

public class DataTests
{
    [Fact]
    public void ShippedData_LoadsWithoutErrors()
    {
        var cat = TestData.LoadCatalog();
        Assert.True(cat.Parts.Count >= 12);
        Assert.Equal(10, cat.Hulls.Count); // scout, hauler, korvet, yük gemisi, fırkateyn, madenci, korsan yuvası, savunma kulesi, muhrip, dron
        Assert.True(cat.Hulls["hull_nest"].NpcOnly); // atölyede seçilemez
        Assert.False(cat.Hulls["hull_scout"].NpcOnly);
        TestData.LoadFlight();
    }

    [Fact]
    public void PartFileName_MatchesId()
    {
        // Karar 303: dosya adı = kayıt kimliği; sprite bağı buna dayanır.
        foreach (var f in Directory.GetFiles(Path.Combine(TestData.DataDir, "parts"), "*.json"))
        {
            var p = GameCatalog.Parse<PartDef>(File.ReadAllText(f), f);
            Assert.Equal(Path.GetFileNameWithoutExtension(f), p.Id);
        }
    }

    [Fact]
    public void CategoryEnum_ParsesCamelCase()
    {
        var p = GameCatalog.Parse<PartDef>("""{ "id": "x", "category": "miningLaser", "mass": 1 }""");
        Assert.Equal(PartCategory.MiningLaser, p.Category);
    }

    [Fact]
    public void MissingRequiredField_GivesDataException()
    {
        Assert.Throws<DataException>(() => GameCatalog.Parse<PartDef>("""{ "category": "armor", "mass": 1 }""", "t"));
    }

    [Fact]
    public void DuplicateId_Throws()
    {
        var cat = new GameCatalog();
        const string json = """{ "id": "a", "category": "armor", "mass": 1 }""";
        cat.AddPartJson(json);
        Assert.Throws<DataException>(() => cat.AddPartJson(json));
    }

    [Fact]
    public void Blueprint_RoundTripsThroughJson()
    {
        var bp = TestData.LoadBlueprint("light_scout");
        var again = GameCatalog.Parse<Blueprint>(GameCatalog.ToJson(bp));
        Assert.Equal(bp.Hull, again.Hull);
        Assert.Equal(bp.Parts, again.Parts);
    }
}
