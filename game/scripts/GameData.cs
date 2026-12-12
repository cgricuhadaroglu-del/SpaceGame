using System.Collections.Generic;
using Godot;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;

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
    public List<Blueprint> Blueprints { get; } = new();

    public static GameData Load()
    {
        var d = new GameData();
        foreach (var path in JsonFiles($"{Root}/parts"))
            d.Catalog.AddPartJson(Read(path), path);
        foreach (var path in JsonFiles($"{Root}/hulls"))
            d.Catalog.AddHullJson(Read(path), path);
        foreach (var path in JsonFiles($"{Root}/ships"))
            d.Blueprints.Add(GameCatalog.Parse<Blueprint>(Read(path), path));
        d.Flight = GameCatalog.Parse<FlightSettings>(Read($"{Root}/flight.json"), "flight.json");
        d.Combat = GameCatalog.Parse<CombatSettings>(Read($"{Root}/combat.json"), "combat.json");
        GD.Print($"[Uzay] Veri yüklendi: {d.Catalog.Parts.Count} parça, {d.Catalog.Hulls.Count} gövde, {d.Blueprints.Count} şablon");
        return d;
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
