using Uzay.Sim.Data;
using Uzay.Sim.Ships;

namespace Uzay.Sim.World;

/// <summary>
/// Irk donanımı (v0.44, kullanıcı 13.12 19:45Z: "ırklar farklı teknoloji ve silah kullanabilir, farklı özelliklerde uzmanlaşabilir").
/// Aynı tersane tasarımı sahibinin ırkına göre donatılır: Mavi Birlik ışın + süzülme motoru (enerji, menzil, çeviklik),
/// Kehribar top (kinetik, zırh), Orun çan mızrağı + rezonans motoru (kendini onarır), Kül toz saçan + faz motoru (hız).
/// Değişim aynı boydaki parçalar arasında yapılır; sonuç geçersizse (güç/kütle) özgün tasarım kalır.
/// v0.57: ırkın kendi gövde biçimli gemileri (Blueprint.Race, tools/Uzay.ShipGen) varsa ortak tasarımın yerine o çıkar.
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

    // ---------------------------------------------------------------- ırka özel gemiler (v0.57)

    public static readonly string[] Roles = { "hauler", "corvette", "frigate", "cruiser", "battleship", "dreadnought" };

    /// <summary>Tasarımın ırk filosundaki yeri: ırk gemisinde kendi alanı; ortak tasarımda yükten ve boyuttan türetilir.</summary>
    public static string RoleOf(ShipDesign d) =>
        d.Blueprint.Role ?? (d.Stats.Cargo > 30f && d.Stats.Cargo > d.Stats.Dps && d.Hull.SizeClass <= 2 ? "hauler"
            : d.Hull.SizeClass switch { <= 1 => "corvette", 2 => "frigate", 3 => "cruiser", _ => d.Hull.Cells < 400 ? "battleship" : "dreadnought" });

    /// <summary>Irkın o sınıftaki kendi gemisi (yoksa null).</summary>
    public static ShipDesign? Ship(Simulation sim, string? style, string role)
    {
        if (string.IsNullOrEmpty(style)) return null;
        foreach (var d in sim.RaceShips) if (d.Blueprint.Race == style && d.Blueprint.Role == role) return d;
        return null;
    }

    public static ShipDesign? Find(Simulation sim, string id)
    {
        foreach (var d in sim.RaceShips) if (d.Blueprint.Id == id) return d;
        return null;
    }

    /// <summary>Kadim ve yabancı ırklar (Orun, Kül, Sayıcılar) yalnız kendi gemileriyle uçar; korsan çağrısı da hep kendi gemisini ister.
    /// Cumhuriyetlerde (Kehribar, Mavi) ortak tersane tasarımlarının yarısı ırk gemisine döner: karo gövdeli v0.56 gemileri hep,
    /// resimli gövdeliler kimliğe göre sabit bir yarısı (ırka boyanmış Blender gövdeleri de görünmeye devam eder).</summary>
    private static bool Converts(ShipDesign d, string style, bool always)
    {
        if (d.Blueprint.Race is not null || d.Blueprint.Look is not null) return false;
        if (always || style is "orun" or "kul" or "orgu") return true;
        if (d.Hull.Custom) return true;
        int h = 0; foreach (char c in d.Blueprint.Id) h += c;
        return h % 2 == 0;
    }

    /// <summary>Tersanede satılan ırk gemileri: yanaşılan sistemin sahibinin ırkı (nadir bölgede Orun). Benzersiz parçalı
    /// (Sayıcı ray darbesi gibi satılmayan donanımlı) gemiler yalnız kendi kadim tersanesinde listelenir ve itibarla açılır
    /// (<see cref="Elders.YardLocked"/>).</summary>
    public static IEnumerable<ShipDesign> Yard(Simulation sim)
    {
        string style = sim.CurrentSystem.RareZone ? Species.OrunStyle : sim.Galaxy.Faction(sim.CurrentSystem.Owner).ArtStyle ?? "";
        if (style.Length == 0) yield break;
        foreach (var d in sim.RaceShips)
            if (d.Blueprint.Race == style && (!d.Parts.Any(p => p.Def.Unique) || sim.Galaxy.Faction(sim.CurrentSystem.Owner).Elder)) yield return d;
    }

    /// <summary>Tasarımın ırk donanımlı hâli (sim başına önbellekli). Katalog yoksa ya da değişecek parça yoksa aynısı döner.</summary>
    public static ShipDesign For(Simulation sim, ShipDesign design, string? style, bool always = false)
    {
        if (!string.IsNullOrEmpty(style) && sim.RaceShips.Count > 0 && Converts(design, style, always) && Ship(sim, style, RoleOf(design)) is { } own) return own;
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
