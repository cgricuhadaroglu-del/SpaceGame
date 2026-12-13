using Uzay.Sim.Data;
using Uzay.Sim.Ships;

namespace Uzay.Sim.World;

/// <summary>
/// Irk donanımı (v0.44, kullanıcı 13.12 19:45Z: "ırklar farklı teknoloji ve silah kullanabilir, farklı özelliklerde uzmanlaşabilir").
/// Aynı tersane tasarımı sahibinin ırkına göre donatılır: Mavi Birlik ışın + süzülme motoru (enerji, menzil, çeviklik),
/// Kehribar top (kinetik, zırh), Orun çan mızrağı + rezonans motoru (kendini onarır), Kül toz saçan + faz motoru (hız).
/// Değişim aynı boydaki parçalar arasında yapılır; sonuç geçersizse (güç/kütle) özgün tasarım kalır.
/// </summary>
public static class RaceKit
{
    private static readonly Dictionary<string, Dictionary<string, string>> Swaps = new()
    {
        ["mavi"] = new() { ["cannon"] = "mavi_beam", ["cannon_t2"] = "laser_t2", ["cannon_t3"] = "laser_t3", ["flak_cannon"] = "mavi_beam", ["engine_medium"] = "engine_mavi", ["engine_medium_t3"] = "engine_mavi" },
        ["kehribar"] = new() { ["laser"] = "cannon", ["laser_t2"] = "cannon_t2", ["laser_t3"] = "cannon_t3" },
        ["orun"] = new() { ["cannon"] = "orun_chime", ["cannon_t2"] = "orun_chime", ["laser"] = "orun_chime", ["laser_t2"] = "orun_chime", ["missile_rack"] = "orun_chime", ["flak_cannon"] = "orun_chime", ["engine_medium"] = "engine_orun", ["engine_medium_t3"] = "engine_orun" },
        ["kul"] = new() { ["cannon"] = "kul_dust", ["cannon_t2"] = "kul_dust", ["laser"] = "kul_dust", ["laser_t2"] = "kul_dust", ["missile_rack"] = "kul_dust", ["flak_cannon"] = "kul_dust", ["engine_medium"] = "engine_kul", ["engine_medium_t3"] = "engine_kul" },
    };

    public static bool Has(string style) => Swaps.ContainsKey(style);

    /// <summary>Tasarımın ırk donanımlı hâli (sim başına önbellekli). Katalog yoksa ya da değişecek parça yoksa aynısı döner.</summary>
    public static ShipDesign For(Simulation sim, ShipDesign design, string? style)
    {
        if (string.IsNullOrEmpty(style) || sim.Catalog is not { } cat || !Swaps.TryGetValue(style, out var map)) return design;
        string key = design.Blueprint.Id + "@" + style;
        if (sim.RaceDesigns.TryGetValue(key, out var cached)) return cached;
        var bp = design.Blueprint;
        bool any = false;
        var parts = new List<PartPlacement>(bp.Parts.Count);
        foreach (var p in bp.Parts)
        {
            if (map.TryGetValue(p.Part, out var to) && cat.Parts.ContainsKey(to)) { parts.Add(p with { Part = to }); any = true; }
            else parts.Add(p);
        }
        var result = design;
        if (any)
        {
            // savaş davranışı: Mavi uzaktan vurur, Kül yakından ve yörüngede döner, Orun orta mesafede kalır
            var stance = style switch { "mavi" => new StanceDef(2, 0, false), "kul" => new StanceDef(0, 0, true), "orun" => new StanceDef(1, 1, true), _ => bp.Stance };
            var built = ShipBuilder.Build(bp with { Parts = parts, Stance = stance }, cat); // kimlik aynı kalır: kayıt, fiyat ve tersane eşleşmesi bozulmaz
            if (built.IsValid && built.Design is { } d) result = d;
        }
        sim.RaceDesigns[key] = result;
        return result;
    }
}
