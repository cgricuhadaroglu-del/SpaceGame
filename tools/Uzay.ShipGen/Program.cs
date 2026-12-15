using System.Numerics;
using System.Text.Json;
using System.Text.Json.Serialization;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;

namespace Uzay.ShipGen;

/// <summary>
/// Irka özel hazır gemi üretici (v0.57, docs/irk-gemileri.md).
/// Her ırkın kendi siluet kuralı (Silhouette.cs) + köşe biçimi (kare içi geometri) + donanım tablosu (Kits.cs) vardır.
/// Akış: siluet → köşeleri biçimlendir → motor/silah/köprü/reaktör/kalkan yerleştir → güç dengesi → iç düzen (InteriorFit.Furnish)
/// → zırh → kütle dengesi → denetim (InteriorTests ile aynı ölçütler) → game/data/ships/&lt;ırk&gt;_&lt;sınıf&gt;.json.
/// Çalıştırma (depo kökünde): dotnet run --project tools/Uzay.ShipGen [-- --dry] [-- ırk]
/// Belirleyici: aynı kod aynı dosyaları verir (rastgelelik gemi kimliğinden tohumlanır).
/// </summary>
public static class Program
{
    public static readonly string[] Roles = { "hauler", "corvette", "frigate", "cruiser", "battleship", "dreadnought" };
    static readonly string[] HullOf = { "hull_hauler", "hull_corvette", "hull_destroyer", "hull_cruiser", "hull_battleship", "hull_dreadnought" };
    // hedef kare sayısı: M, M, L, XL, XXL, XXL (HullDef.SizeClass sınırları 30/60/100/200)
    static readonly int[] Target = { 56, 54, 84, 156, 300, 460 };
    static readonly int[] MaxCells = { 59, 59, 99, 199, 380, 518 };
    static readonly int[] MinCells = { 44, 44, 62, 104, 210, 390 };

    public static GameCatalog Cat = new();

    public static int Main(string[] args)
    {
        string root = FindRoot();
        string data = Path.Combine(root, "game", "data");
        foreach (var f in Directory.GetFiles(Path.Combine(data, "parts"), "*.json")) Cat.AddPartJson(File.ReadAllText(f), f);
        Variants.ExpandJson(Cat, File.ReadAllText(Path.Combine(data, "variants.json")));
        foreach (var f in Directory.GetFiles(Path.Combine(data, "hulls"), "*.json")) Cat.AddHullJson(File.ReadAllText(f), f);
        bool dry = args.Contains("--dry");
        bool show = args.Contains("--show");
        var only = args.Where(a => !a.StartsWith("--")).ToList();
        var opts = new JsonSerializerOptions(GameCatalog.JsonOptions) { DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
        if (args.Contains("--ref"))
        {
            // karşılaştırma: var olan hazır gemilerin aynı sayıları
            foreach (var f in Directory.GetFiles(Path.Combine(data, "ships"), "*.json").OrderBy(x => x))
            {
                var rb = GameCatalog.Parse<Blueprint>(File.ReadAllText(f), f);
                if (ShipBuilder.Build(rb, Cat).Design is not { } rd) continue;
                var rs = rd.Stats;
                Console.WriteLine($"{rb.Id,-22} sınıf {rd.Hull.SizeClass} kare {rd.Hull.Cells,3} kütle {rs.Mass,5:0}/{rs.MassLimit,-5:0} ivme {rs.MainThrust / MathF.Max(1, rs.Mass),5:0.0} dps {rs.Dps,6:0} can {rs.Hp,6:0} kalkan {rs.ShieldCapacity,5:0} fiyat {Fleet.Price(rd),7:0}");
            }
            return 0;
        }
        int bad = 0;
        foreach (var race in Kits.Races)
        {
            if (only.Count > 0 && !only.Contains(race)) continue;
            for (int k = 0; k < Roles.Length; k++)
            {
                var bp = Build(race, k, out string report, out bool ok);
                Console.WriteLine((ok ? "ok   " : "HATA ") + report);
                if (show || !ok) foreach (var r in bp.Shape!) Console.WriteLine("      " + r);
                if (args.Contains("--layout")) foreach (var r in Layout(bp)) Console.WriteLine("      " + r);
                if (!ok) { bad++; continue; }
                if (!dry) File.WriteAllText(Path.Combine(data, "ships", bp.Id + ".json"), JsonSerializer.Serialize(bp, opts) + "\n");
            }
        }
        return bad == 0 ? 0 : 1;
    }

    /// <summary>Yerleşimin metin dökümü: E motor, G sabit silah, T taret, S kalkan, R reaktör, B köprü, Q yaşam, : koridor, a zırh, C ambar, + öteki.</summary>
    static IEnumerable<string> Layout(Blueprint bp)
    {
        var g = bp.Shape!.Select(r => r.Select(c => c == '.' ? ' ' : c == '#' ? '·' : '/').ToArray()).ToArray();
        foreach (var p in bp.Parts)
        {
            var d = Cat.Parts[p.Part];
            bool sw = p.Rot is 90 or 270;
            int w = sw ? d.Height : d.Width, h = sw ? d.Width : d.Height;
            int x0 = (int)MathF.Round(p.X - w / 2f), y0 = (int)MathF.Round(p.Y - h / 2f);
            char ch = d.Category switch
            {
                PartCategory.Engine => 'E', PartCategory.Weapon => 'G', PartCategory.Turret => 'T', PartCategory.Shield => 'S',
                PartCategory.Reactor => 'R', PartCategory.Bridge => 'B', PartCategory.Cargo => 'C',
                PartCategory.Armor => d.HasTag("door") ? '|' : d.Shape is null ? 'a' : '/',
                _ => d.HasTag("quarters") ? 'Q' : d.HasTag("corridor") ? ':' : d.Id.StartsWith("radiator") ? 'r' : '+',
            };
            for (int y = y0; y < y0 + h; y++) for (int x = x0; x < x0 + w; x++) if (y >= 0 && y < g.Length && x >= 0 && x < g[y].Length) g[y][x] = ch;
        }
        return g.Select(r => new string(r));
    }

    static string FindRoot()
    {
        var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Uzay.sln"))) dir = dir.Parent;
        return dir?.FullName ?? throw new InvalidOperationException("Uzay.sln bulunamadı (depo kökünde çalıştır)");
    }

    public static string IdOf(string race, int k) => race + "_" + Kits.RoleSlug[k];

    static Blueprint Build(string race, int k, out string report, out bool ok)
    {
        // müdahale süresi tutmazsa bir yaşam odası (Sayıcılarda köprü düğümü) daha ekleyip yeniden dene
        Blueprint bp = null!; report = ""; ok = false;
        for (int extra = 0; extra <= 4 && !ok; extra++)
        {
            bp = Build(race, k, extra, out report, out ok);
            if (!report.Contains("müdahale")) break;
        }
        return bp;
    }

    /// <summary>
    /// v0.70 boyun denetimi: köprü ince bir uzantının ucundaysa 2-3 kare kopunca gövdenin çoğu köprüden ayrılır (gemi ölür).
    /// Köprü boyca birkaç yerde denenir; boyun ölçüsü (DesignCells.NeckLoss) en düşük geçerli yerleşim seçilir.
    /// </summary>
    static Blueprint Build(string race, int k, int extraHomes, out string report, out bool ok)
    {
        Blueprint? best = null; string bestReport = ""; float bestNeck = 9f;
        Blueprint last = null!; report = ""; ok = false;
        foreach (double at in new[] { 0.64, 0.52, 0.42, 0.32, 0.22, 0.76 })
        {
            last = BuildOnce(race, k, extraHomes, at, out report, out ok, out float neck);
            if (ok && neck < bestNeck) { best = last; bestReport = report; bestNeck = neck; }
            if (ok && neck <= 0.35f) break;
            if (Silhouette.Layouts.ContainsKey(race + "/" + k)) break; // elle yerleşimde köprü yeri sabit
        }
        if (best is null) return last;
        report = bestReport; ok = true;
        return best;
    }

    /// <summary>Birden çok köprü varsa (Sayıcı düğümleri) gövdeyi en iyi tutanı başa alır: çapa ilk köprüdür.</summary>
    static Blueprint BestAnchor(Blueprint bp)
    {
        var bridges = Enumerable.Range(0, bp.Parts.Count).Where(i => Cat.Parts[bp.Parts[i].Part].Category == PartCategory.Bridge).ToList();
        if (bridges.Count < 2) return bp;
        Blueprint best = bp; float bestNeck = 9f;
        foreach (int b in bridges)
        {
            var parts = bp.Parts.ToList(); var x = parts[b]; parts.RemoveAt(b); parts.Insert(0, x);
            var cand = bp with { Parts = parts };
            if (ShipBuilder.Build(cand, Cat).Design is not { } d) continue;
            float neck = Uzay.Sim.Combat.DesignCells.For(d).NeckLoss;
            if (neck < bestNeck - 0.001f) { bestNeck = neck; best = cand; }
        }
        return best;
    }

    static Blueprint BuildOnce(string race, int k, int extraHomes, double bridgeAt, out string report, out bool ok, out float neck)
    {
        neck = 1f;
        string id = IdOf(race, k);
        var rng = new Random(Seed(id));
        var template = Cat.Hulls[HullOf[k]];
        var shape = Silhouette.Make(race, k, Target[k], MinCells[k], MaxCells[k], rng);
        var bp = new Blueprint
        {
            Id = id, NameKey = "SHIP_" + id.ToUpperInvariant(), Hull = HullOf[k], Shape = shape, Look = race, Race = race, Role = Roles[k],
            Stance = Kits.Stance(race),
        };
        string? err = CustomHull.Check(template, shape);
        if (err is not null) { report = $"{id}: şekil {err}"; ok = false; return bp; }
        var fit = new Fitter(bp, CustomHull.Make(template, shape), race, k, rng) { ExtraHomes = extraHomes, BridgeAt = bridgeAt, FreeBridge = bridgeAt != 0.64 };
        bp = BestAnchor(fit.Run());
        var built = ShipBuilder.Build(bp, Cat);
        var d = built.Design!;
        neck = Uzay.Sim.Combat.DesignCells.For(d).NeckLoss;
        var a = InteriorFit.Audit(bp, Cat);
        var problems = new List<string>();
        if (!built.IsValid) problems.Add(string.Join(",", built.Issues.Select(x => x.Code + (x.PartIndex >= 0 ? ":" + bp.Parts[x.PartIndex].Part : ""))));
        if (a.Blocked > 0) problems.Add($"kesik {a.Blocked}");
        if (a.Unreached > 0) problems.Add($"ulaşılmaz {a.Unreached}");
        if (a.Supply < 0.99f) problems.Add($"ikmal {a.Supply:0.00}");
        if (a.Response < 1.0f) problems.Add($"müdahale {a.Response:0.00}");
        if (!InteriorFit.Crewless(bp))
        {
            if (a.Quarters < InteriorFit.WantedQuarters(d.Hull) && a.HasRoom) problems.Add($"oda {a.Quarters}/{InteriorFit.WantedQuarters(d.Hull)}");
            if (d.Hull.Cells >= 110 && a.Quarters < 2) problems.Add("büyük gemide <2 oda");
        }
        if (a.Quarters > 0 && a.Corridors == 0) problems.Add("koridor yok");
        if (a.Corridors > InteriorFit.CorridorCap(d.Hull) + 8) problems.Add($"koridor {a.Corridors}");
        if (Heat.TimeToOverheat(d) < 30f) problems.Add($"ısı {Heat.TimeToOverheat(d):0} sn");
        int wantClass = k <= 1 ? 1 : k == 2 ? 2 : k == 3 ? 3 : 4;
        if (d.Hull.SizeClass != wantClass) problems.Add($"sınıf {d.Hull.SizeClass}≠{wantClass}");
        if (k > 0 && !d.Parts.Any(p => p.Def.IsGun)) problems.Add("silahsız");
        var st = d.Stats;
        // donanım tablosundan sığmayanlar (elle yerleşimli küçük gemilerde donanım açıklamadan gelir, sayılmaz)
        string missing = "";
        if (!Silhouette.Layouts.ContainsKey(race + "/" + k))
        {
            var kit = Kits.Of(race, k);
            var lack = kit.Engines.Concat(kit.Guns).Concat(kit.Turrets).Concat(kit.Shields).Concat(kit.Extras)
                .Select(t => (t.Id, Lack: t.N - bp.Parts.Count(p => p.Part == t.Id))).Where(t => t.Lack > 0).Select(t => $"{t.Id}×{t.Lack}").ToList();
            if (lack.Count > 0) missing = "  eksik: " + string.Join(" ", lack);
        }
        report = $"{id,-20} {d.Hull.Width,2}x{d.Hull.Height,-2} kare {d.Hull.Cells,3} kütle {st.Mass,5:0}/{st.MassLimit,-5:0} güç {st.PowerBalance,5:0.0} ivme {st.MainThrust / MathF.Max(1, st.Mass),5:0.0} dps {st.Dps,6:0} can {st.Hp,6:0} kalkan {st.ShieldCapacity,5:0} parça {d.Parts.Count,3} fiyat {Fleet.Price(d),7:0} boyun %{neck * 100:0}"
                 + missing + (problems.Count > 0 ? "  !! " + string.Join("; ", problems) : "");
        ok = problems.Count == 0;
        return bp;
    }

    /// <summary>Platformdan bağımsız kararlı tohum (string.GetHashCode süreçten sürece değişir).</summary>
    static int Seed(string s) { unchecked { int h = 17; foreach (char c in s) h = h * 31 + c; return h & 0x7fffffff; } }
}
