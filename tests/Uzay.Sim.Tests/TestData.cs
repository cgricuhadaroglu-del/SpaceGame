using Uzay.Sim.Data;
using Uzay.Sim.Flight;

namespace Uzay.Sim.Tests;

/// <summary>Oyunun gerçek veri dosyalarını (game/data) yükler; böylece testler gönderilen veriyi de doğrular.</summary>
public static class TestData
{
    private static readonly Lazy<string> Root = new(() =>
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Uzay.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("Uzay.sln bulunamadı");
    });

    public static string DataDir => Path.Combine(Root.Value, "game", "data");

    public static GameCatalog LoadCatalog()
    {
        var cat = new GameCatalog();
        foreach (var f in Directory.GetFiles(Path.Combine(DataDir, "parts"), "*.json"))
            cat.AddPartJson(File.ReadAllText(f), f);
        Variants.ExpandJson(cat, File.ReadAllText(Path.Combine(DataDir, "variants.json")));
        foreach (var f in Directory.GetFiles(Path.Combine(DataDir, "hulls"), "*.json"))
            cat.AddHullJson(File.ReadAllText(f), f);
        return cat;
    }

    /// <summary>Ana hikâye, bölge hikâyeleri ve doktrin ağı verisi (statik tanımlar; aynı dosyalardan, her çağrı aynı sonuç).</summary>
    public static void LoadStory()
    {
        World.StoryBook.Load(File.ReadAllText(Path.Combine(DataDir, "story", "main.json")), File.ReadAllText(Path.Combine(DataDir, "story", "side.json")));
        World.TechWeb.Load(File.ReadAllText(Path.Combine(DataDir, "techweb.json")));
    }

    public static Blueprint LoadBlueprint(string id) =>
        GameCatalog.Parse<Blueprint>(File.ReadAllText(Path.Combine(DataDir, "ships", id + ".json")), id);

    public static IEnumerable<string> BlueprintIds =>
        Directory.GetFiles(Path.Combine(DataDir, "ships"), "*.json").Select(Path.GetFileNameWithoutExtension)!;

    public static Combat.CombatSettings LoadCombat() =>
        GameCatalog.Parse<Combat.CombatSettings>(File.ReadAllText(Path.Combine(DataDir, "combat.json")), "combat.json");

    public static GalaxyDef LoadGalaxy() =>
        GameCatalog.Parse<GalaxyDef>(File.ReadAllText(Path.Combine(DataDir, "galaxy.json")), "galaxy.json");

    public static EconomyDef LoadEconomy() =>
        GameCatalog.Parse<EconomyDef>(File.ReadAllText(Path.Combine(DataDir, "economy.json")), "economy.json");

    public static FlightSettings LoadFlight() =>
        GameCatalog.Parse<FlightSettings>(File.ReadAllText(Path.Combine(DataDir, "flight.json")), "flight.json");
}
