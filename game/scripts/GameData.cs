using System.Collections.Generic;
using Godot;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;

namespace Uzay.Game;

/// <summary>
/// res://data altındaki JSON kayıtlarını okur ve çekirdeğe verir.
/// Not: Windows dışa aktarımında (adım 7) data/*.json dosyalarının pakete girdiği kontrol edilmeli.
/// </summary>
public sealed class GameData
{
    public const string Root = "res://data";

    public GameCatalog Catalog { get; } = new();
    public FlightSettings Flight { get; private set; } = FlightSettings.Default;
    public CombatSettings Combat { get; private set; } = CombatSettings.Default;
    public BuildSettings Build { get; private set; } = BuildSettings.Default;
    public EconomyDef Economy { get; private set; } = new();
    public GalaxyDef Galaxy { get; private set; } = new();
    public List<Blueprint> Blueprints { get; } = new();
    /// <summary>Sürüm kanalı ve "Neler yeni" (C8).</summary>
    public Uzay.Sim.World.ChangelogFile Changelog { get; private set; } = new("test", new());

    public static GameData Load()
    {
        var d = new GameData();
        foreach (var path in JsonFiles($"{Root}/parts"))
            d.Catalog.AddPartJson(Read(path), path);
        Variants.ExpandJson(d.Catalog, Read($"{Root}/variants.json")); // parça varyantları (C7)
        foreach (var path in JsonFiles($"{Root}/hulls"))
            d.Catalog.AddHullJson(Read(path), path);
        foreach (var path in JsonFiles($"{Root}/ships"))
            d.Blueprints.Add(GameCatalog.Parse<Blueprint>(Read(path), path));
        d.Flight = GameCatalog.Parse<FlightSettings>(Read($"{Root}/flight.json"), "flight.json");
        d.Combat = GameCatalog.Parse<CombatSettings>(Read($"{Root}/combat.json"), "combat.json");
        d.Build = GameCatalog.Parse<BuildSettings>(Read($"{Root}/editor.json"), "editor.json");
        d.Economy = GameCatalog.Parse<EconomyDef>(Read($"{Root}/economy.json"), "economy.json");
        d.Galaxy = GameCatalog.Parse<GalaxyDef>(Read($"{Root}/galaxy.json"), "galaxy.json");
        // ana hikâye + bölge hikâyeleri + doktrin ağı (World.MainStory, World.TechWeb)
        if (FileAccess.FileExists($"{Root}/story/main.json"))
            Uzay.Sim.World.StoryBook.Load(Read($"{Root}/story/main.json"), Read($"{Root}/story/side.json"));
        if (FileAccess.FileExists($"{Root}/techweb.json")) Uzay.Sim.World.TechWeb.Load(Read($"{Root}/techweb.json"));
        if (FileAccess.FileExists($"{Root}/changelog.json")) d.Changelog = Uzay.Sim.World.ChangelogFile.Parse(Read($"{Root}/changelog.json"));
        d.LoadUserBlueprints();
        d.LoadMods();
        GD.Print($"[Uzay] Veri yüklendi: {d.Catalog.Parts.Count} parça, {d.Catalog.Hulls.Count} gövde, {d.Blueprints.Count} şablon");
        return d;
    }

    /// <summary>Oyuncunun editörde kaydettiği şablonlar (user://blueprints, Windows'ta %APPDATA%/Godot/app_userdata/Uzay).</summary>
    public const string ModDir = "user://mods";

    /// <summary>Mod yükleme raporu (Cosmoteer GAP 14): yalnız veri + sprite, kod yok.</summary>
    public Uzay.Sim.World.ModReport? ModReport { get; private set; }

    private void LoadMods()
    {
        try
        {
            string dir = ProjectSettings.GlobalizePath(ModDir);
            if (!System.IO.Directory.Exists(dir)) return;
            ModReport = Uzay.Sim.World.Mods.Load(Catalog, dir, Blueprints);
            ShipArt.ModSprites = Uzay.Sim.World.Mods.Sprites(dir);
            GD.Print($"[Uzay] Modlar: {string.Join(", ", ModReport.Mods)} — {ModReport.Parts} parça, {ModReport.Hulls} gövde, {ModReport.Ships} gemi, {ModReport.Errors.Count} hata");
            foreach (var e in ModReport.Errors) GD.PushWarning("[Uzay] Mod: " + e);
        }
        catch (System.Exception e) { GD.PushWarning("[Uzay] Mod klasörü okunamadı: " + e.Message); }
    }

    public const string UserBlueprintDir = "user://blueprints";

    private void LoadUserBlueprints()
    {
        if (!DirAccess.DirExistsAbsolute(UserBlueprintDir)) return;
        foreach (var path in JsonFiles(UserBlueprintDir))
        {
            try
            {
                var bp = GameCatalog.Parse<Blueprint>(Read(path), path);
                Blueprints.RemoveAll(b => b.Id == bp.Id); // oyuncu kaydı aynı kimlikli hazır şablonu ezer
                Blueprints.Add(bp);
            }
            catch (System.Exception e)
            {
                GD.PushWarning($"[Uzay] {path} okunamadı: {e.Message}");
            }
        }
    }

    public static void SaveUserBlueprint(Blueprint bp)
    {
        DirAccess.MakeDirRecursiveAbsolute(UserBlueprintDir);
        using var f = FileAccess.Open($"{UserBlueprintDir}/{bp.Id}.json", FileAccess.ModeFlags.Write);
        f.StoreString(GameCatalog.ToJson(bp));
    }

    private static IEnumerable<string> JsonFiles(string dir)
    {
        var files = DirAccess.GetFilesAt(dir);
        System.Array.Sort(files, System.StringComparer.Ordinal); // sabit sıra
        foreach (var f in files)
            if (f.EndsWith(".json"))
                yield return $"{dir}/{f}";
    }

    private static string Read(string path)
    {
        var text = FileAccess.GetFileAsString(path);
        if (string.IsNullOrEmpty(text))
            throw new DataException($"{path}: okunamadı ({FileAccess.GetOpenError()})");
        return text;
    }
}
