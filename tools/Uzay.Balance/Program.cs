using System.Globalization;
using System.Numerics;
using System.Text;
using Uzay.Sim;
using Uzay.Sim.AI;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;

namespace Uzay.Balance;

/// <summary>
/// Denge raporu (görev 51). Kullanım (depo kökünden):
///   dotnet run --project tools/Uzay.Balance -- [çıktı.md] [seed]
/// Varsayılan çıktı docs/denge-raporu.md, seed 42. Bölümler: gemi tablosu, korsana karşı düello (1-3 akıncı, 10 tekrar),
/// ticaret makası (galaksi boyunca en ucuz/en pahalı istasyon), kazı geliri, zorluk ön ayarları.
/// Sayılar oyunun gerçek verisinden ve kurallarından gelir; denge değişince yeniden çalıştırılır.
/// </summary>
public static class Program
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public static int Main(string[] args)
    {
        string root = FindRoot();
        if (args.Length > 0 && args[0] == "--steam-table") // görev 71: Steamworks'e girilecek başarım + istatistik listesi
        {
            string dir = Path.Combine(root, "docs", "steam");
            Directory.CreateDirectory(dir);
            File.WriteAllText(Path.Combine(dir, "basarimlar.csv"), Uzay.Sim.Platform.PlatformSync.AchievementTable());
            File.WriteAllText(Path.Combine(dir, "istatistikler.csv"), "api_name,type,source\n" + string.Concat(
                Uzay.Sim.Platform.PlatformSync.Stats.Select(x => $"{x.Api},INT,{x.Stat}\n")));
            Console.WriteLine("docs/steam yazıldı");
            return 0;
        }
        string data = Path.Combine(root, "game", "data");
        string output = args.Length > 0 ? args[0] : Path.Combine(root, "docs", "denge-raporu.md");
        int seed = args.Length > 1 && int.TryParse(args[1], NumberStyles.Integer, Inv, out var sd) ? sd : 42;

        var cat = new GameCatalog();
        foreach (var f in Directory.GetFiles(Path.Combine(data, "parts"), "*.json")) cat.AddPartJson(File.ReadAllText(f), f);
        Variants.ExpandJson(cat, File.ReadAllText(Path.Combine(data, "variants.json")));
        foreach (var f in Directory.GetFiles(Path.Combine(data, "hulls"), "*.json")) cat.AddHullJson(File.ReadAllText(f), f);
        T Load<T>(string n) => GameCatalog.Parse<T>(File.ReadAllText(Path.Combine(data, n)), n);
        var eco = Load<EconomyDef>("economy.json");
        var flight = Load<FlightSettings>("flight.json");
        var combat = Load<CombatSettings>("combat.json");
        var gdef = Load<GalaxyDef>("galaxy.json");
        ShipDesign Design(string id) => ShipBuilder.Build(GameCatalog.Parse<Blueprint>(File.ReadAllText(Path.Combine(data, "ships", id + ".json")), id), cat).Design!;

        if (args.Length > 0 && args[0] == "--open-doors") // 14.12 iç düzen: zırhın kestiği silahlara kapı aç (hazır tasarımlar)
        {
            var outDir = args.Length > 1 ? args[1] : "/tmp/doors";
            Directory.CreateDirectory(outDir);
            foreach (var f in Directory.GetFiles(Path.Combine(data, "ships"), "*.json").OrderBy(x => x))
            {
                var bp = GameCatalog.Parse<Blueprint>(File.ReadAllText(f), f);
                var d = ShipBuilder.Build(bp, cat).Design;
                if (d is null) continue;
                var before = Logistics.For(d);
                if (before.Blocked == 0) continue;
                var (parts, n) = Interior.OpenDoors(bp, cat);
                var after = Logistics.For(ShipBuilder.Build(bp with { Parts = parts }, cat).Design!);
                Console.WriteLine($"{bp.Id}: kesik {before.Blocked} -> {after.Blocked}, ikmal {before.Factor:0.00} -> {after.Factor:0.00}, kapı {n}");
                if (n > 0) File.WriteAllText(Path.Combine(outDir, bp.Id + ".json"), System.Text.Json.JsonSerializer.Serialize(parts.Select(p => new { part = p.Part, x = p.X, y = p.Y, rot = p.Rot })));
            }
            return 0;
        }
        if (args.Length > 0 && args[0] == "--fit-interiors") // 14.12: hazır gemilerde tayfa yolu / yaşam odası denetimi ve tamamlama (InteriorFit)
        {
            bool write = args.Contains("--write");
            Console.WriteLine("| Tasarım | Gövde hücresi | Boş hücre | Yaşam odası | Koridor | Kesik silah | Ulaşılmayan | İkmal | Müdahale | En uzak silah | Fiyat | Kütle |");
            Console.WriteLine("|---|---:|---:|---|---|---|---|---|---|---|---|---|");
            foreach (var f in Directory.GetFiles(Path.Combine(data, "ships"), "*.json").OrderBy(x => x))
            {
                var bp = GameCatalog.Parse<Blueprint>(File.ReadAllText(f), f);
                var d0 = ShipBuilder.Build(bp, cat).Design;
                if (d0 is null) continue;
                var a = InteriorFit.Audit(bp, cat);
                var (parts, q, c, dr) = InteriorFit.Furnish(bp, cat);
                var nbp = bp with { Parts = parts };
                var d1 = ShipBuilder.Build(nbp, cat).Design!;
                var b = InteriorFit.Audit(nbp, cat);
                Console.WriteLine(string.Format(Inv, "| {0} | {1} | {2} → {3} | {4} → {5} | {6} → {7} | {8} → {9} | {10} → {11} | {12:0.00} → {13:0.00} | {14:0.00} → {15:0.00} | {16:0.0} → {17:0.0} | {18:0} → {19:0} | {20:0} → {21:0} |",
                    bp.Id, a.Cells, a.Free, b.Free, a.Quarters, b.Quarters, a.Corridors, b.Corridors, a.Blocked, b.Blocked, a.Unreached, b.Unreached, a.Supply, b.Supply, a.Response, b.Response, a.FarthestGun, b.FarthestGun,
                    Fleet.Price(d0), Fleet.Price(d1), d0.Stats.Mass, d1.Stats.Mass));
                if (write && (q + c + dr) > 0) File.WriteAllText(f, GameCatalog.ToJson(nbp));
            }
            return 0;
        }
        if (args.Length > 0 && args[0] == "--mk-designs") // görev 347-350: üst kademe hazır tasarımlar (yükseltme zincirinden, güç güvenli)
        {
            foreach (var (baseId, era) in new[] { ("heavy_frigate", 3), ("strike_destroyer", 3), ("heavy_cruiser", 4), ("battleship", 5), ("interceptor", 3), ("fleet_carrier", 4) })
            {
                var sim = new Simulation(flight, combat);
                foreach (var t in Research.Techs.Where(t => t.Era <= era)) sim.Mech.Techs.Add(t.Id);
                var d = Design(baseId);
                var plan = Upgrades.For(sim, cat, d);
                if (plan is null) { Console.WriteLine(baseId + ": yükseltme yok"); continue; }
                var bp = plan.Blueprint with { Id = baseId + "_mk2", NameKey = "SHIP_" + baseId.ToUpperInvariant() + "_MK2" };
                var built = ShipBuilder.Build(bp, cat);
                Console.WriteLine($"{bp.Id}: {plan.Swaps} değişim, güç {plan.PowerAfter:0}, geçerli {built.IsValid}, DPS {TaskGroups.Dps(d):0} -> {TaskGroups.Dps(built.Design!):0}");
                if (!built.IsValid) continue;
                var opts = new System.Text.Json.JsonSerializerOptions(GameCatalog.JsonOptions) { WriteIndented = true, DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault };
                File.WriteAllText(Path.Combine(data, "ships", bp.Id + ".json"), System.Text.Json.JsonSerializer.Serialize(bp, opts) + "\n");
            }
            return 0;
        }
        if (args.Length > 0 && args[0] == "--auto-designs") // görev 521-526: otomatik tasarımla hazır gemiler
        {
            foreach (var (id, hullId, role, era) in new[] { ("supply_tender", "hull_frigate", "supply", 2), ("escort_carrier", "hull_cruiser", "carrier", 4), ("dreadnought", "hull_dreadnought", "gunship", 5) })
            {
                var sim = new Simulation(flight, combat);
                foreach (var t in Research.Techs.Where(t => t.Era <= era)) sim.Mech.Techs.Add(t.Id);
                var bp0 = new Blueprint { Id = id, Hull = hullId, NameKey = "SHIP_" + id.ToUpperInvariant() };
                var (parts, added) = DesignTools.AutoFill(bp0, cat, role, available: pid => !Research.PartLocked(sim, pid), maxParts: 120);
                var bp = bp0 with { Parts = parts };
                var built = ShipBuilder.Build(bp, cat);
                Console.WriteLine($"{id}: {parts.Count} parça, geçerli {built.IsValid} {string.Join(",", built.Issues.Select(i => i.Code))}, DPS {(built.Design is { } bd ? TaskGroups.Dps(bd) : 0):0}");
                if (!built.IsValid) continue;
                var opts = new System.Text.Json.JsonSerializerOptions(GameCatalog.JsonOptions) { WriteIndented = true, DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault };
                File.WriteAllText(Path.Combine(data, "ships", id + ".json"), System.Text.Json.JsonSerializer.Serialize(bp, opts) + "\n");
            }
            return 0;
        }
        if (args.Length > 0 && args[0] == "--unique-designs") // v0.44: beş Hane'nin benzersiz gemileri (kare kare gövde + benzersiz parça + otomatik donatım)
        {
            static string[] Shape(int w, int h, Func<float, float, bool> f)
            {
                var rows = new string[h];
                for (int y = 0; y < h; y++) { var c = new char[w]; for (int x = 0; x < w; x++) c[x] = f((x + 0.5f) / w, (y + 0.5f) / h * 2f - 1f) ? '#' : '.'; rows[y] = new string(c); }
                return rows;
            }
            var defs = new (string Id, string Hull, string Role, string Look, string[] Shape, (string Part, int N, int Prefer)[] Seed)[]
            {
                // Kor (Ocak): ağır örs; kıçta geniş, burunda çatal namlu yuvası
                ("unique_kor", "hull_cruiser", "gunship", "kor", Shape(24, 12, (u, v) => MathF.Abs(v) < (u < 0.7f ? 0.55f + 0.4f * u : 1f - (u - 0.7f) * 1.2f) && !(u > 0.8f && MathF.Abs(v) < 0.14f)), new[] { ("kor_cannon", 2, 1), ("engine_fusion", 2, -1) }),
                // Yolcu (Göç): uzun ince ok
                ("unique_yolcu", "hull_corvette", "gunship", "yolcu", Shape(12, 5, (u, v) => MathF.Abs(v) < (u < 0.25f ? 0.95f : 1.05f - u) + 0.12f), new[] { ("skip_drive", 1, -1) }),
                // Filiz (Bahçe): yaprak
                ("unique_filiz", "hull_frigate", "supply", "filiz", Shape(13, 8, (u, v) => MathF.Abs(v) < MathF.Sin(u * MathF.PI) * 0.95f + 0.1f), new[] { ("living_hull", 6, 1), ("nanite_beam", 1, 1), ("repair_beam", 2, 1) }),
                // Sur (Sur Hanesi): mazgallı kale duvarı
                ("unique_sur", "hull_carrier", "carrier", "sur", Shape(26, 16, (u, v) => MathF.Abs(v) < 0.72f || (((int)(u * 13)) % 2 == 0 && u > 0.1f && u < 0.9f)), new[] { ("shield_projector", 2, 0) }),
                // Gri Kabuk (Gölge): hilal
                // Örgü (robot ağı): iğne (sürü), düğüm (artı biçimli ağ merkezi), çekirdek (altıgen halka)
                ("orgu_igne", "hull_interceptor", "gunship", "orgu", Shape(7, 3, (u, v) => MathF.Abs(v) < 1.15f - u * 0.9f || u < 0.3f), new[] { ("orgu_pulse", 2, 1), ("engine_orgu", 1, -1) }),
                ("orgu_dugum", "hull_frigate", "gunship", "orgu", Shape(11, 11, (u, v) => MathF.Abs(v) < 0.3f || MathF.Abs(u - 0.5f) < 0.15f || (MathF.Abs(v) < 0.62f && MathF.Abs(u - 0.5f) < 0.31f)), new[] { ("orgu_lance", 1, 0), ("orgu_pulse", 4, 1), ("engine_orgu", 3, -1) }),
                ("orgu_cekirdek", "hull_cruiser", "gunship", "orgu", Shape(18, 16, (u, v) => { float dx = (u - 0.5f) * 2f, r = MathF.Abs(dx) * 0.8660254f + MathF.Abs(v) * 0.5f; float hx = MathF.Max(r, MathF.Abs(v)); return hx < 0.98f && (!(hx < 0.36f && hx > 0.2f) || MathF.Abs(v) < 0.09f || MathF.Abs(dx) < 0.09f); }), new[] { ("orgu_lance", 4, 0), ("orgu_pulse", 6, 1), ("engine_orgu", 6, -1) }),
                ("unique_gri_kabuk", "hull_destroyer", "gunship", "gri", Shape(13, 9, (u, v) => { float dx = u - 0.45f, r2 = dx * dx * 4f + v * v; float ex = u - 0.95f; return r2 < 1f && !(ex * ex * 5f + v * v < 0.35f); }), new[] { ("dust_cloak", 1, 0), ("engine_kul", 2, -1) }),
            };
            foreach (var u in defs)
            {
                var sim = new Simulation(flight, combat) { };
                sim.Mech.ResearchAll = true;
                var bp0 = new Blueprint { Id = u.Id, Hull = u.Hull, NameKey = "SHIP_" + u.Id.ToUpperInvariant(), Shape = u.Shape, Look = u.Look };
                string? shapeErr = Uzay.Sim.Ships.CustomHull.Check(cat.Hulls[u.Hull], u.Shape);
                var seedParts = new List<PartPlacement>();
                foreach (var (part, n, prefer) in u.Seed) for (int k = 0; k < n; k++) DesignTools.PlaceOne(bp0, cat, seedParts, part, prefer);
                var (parts, added) = DesignTools.AutoFill(bp0 with { Parts = seedParts }, cat, u.Role, available: u.Look == "orgu" ? id => cat.Parts[id] is { } pd && !pd.IsGun && pd.Tier <= 3 && pd.Category != PartCategory.Armor : null, maxParts: 140);
                var bp = bp0 with { Parts = parts };
                var built = ShipBuilder.Build(bp, cat);
                Console.WriteLine($"{u.Id}: şekil {shapeErr ?? "tamam"} {Uzay.Sim.Ships.CustomHull.Cells(u.Shape)} kare, {parts.Count} parça, geçerli {built.IsValid} {string.Join(",", built.Issues.Select(i => i.Code))}, DPS {(built.Design is { } bd ? TaskGroups.Dps(bd) : 0):0}");
                foreach (var r in u.Shape) Console.WriteLine("   " + r);
                if (!built.IsValid) continue;
                var opts = new System.Text.Json.JsonSerializerOptions(GameCatalog.JsonOptions) { WriteIndented = true, DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault };
                File.WriteAllText(Path.Combine(data, "ships", u.Id + ".json"), System.Text.Json.JsonSerializer.Serialize(bp, opts) + "\n");
            }
            return 0;
        }
        if (args.Length > 0 && args[0] == "--variety") // 14.12 sistem çeşitliliği ölçümü (Variety.cs)
            return Variety.Main(args, root, data, cat, flight, combat, gdef, eco, id => File.Exists(Path.Combine(data, "ships", id + ".json")) ? Design(id) : null);
        if (args.Length > 0 && args[0] == "--postgame") // 14.12 ana görev sonrası boşluk ölçümü (Postgame.cs)
            return Postgame.Main(args, root, data, cat, flight, combat, gdef, eco, id => File.Exists(Path.Combine(data, "ships", id + ".json")) ? Design(id) : null);
        if (args.Length > 0 && args[0] == "--measure") // 14.12 ölçüm turu: ölçüm oyuncusu ilk saatleri oynar (Measure.cs)
            return Measure.Main(args, root, data, cat, flight, combat, gdef, eco, id => File.Exists(Path.Combine(data, "ships", id + ".json")) ? Design(id) : null);
        if (args.Length > 0 && args[0] == "--race-table") // 15.12: ırk gemileri sınıf içi karşılaştırma (RaceTable.cs)
            return RaceTable.Main(args, root, data, flight, combat, gdef, eco, Design);
        if (args.Length > 2 && args[0] == "--team") return RaceTable.Team(args, flight, combat, gdef, eco, Design);
        if (args.Length > 0 && args[0] == "--parts-bench") return RaceTable.Bench(data, cat, flight, combat, gdef, eco, Design);
        if (args.Length > 0 && args[0] == "--perf") // görev 72: 500 birim performans ölçümü
            return Perf(flight, combat, gdef, eco, Design(eco.PirateShip), Design("light_scout"), args.Length > 1 ? int.Parse(args[1], Inv) : 500,
                Path.Combine(root, "docs", "performans.md"));

        var ids = Directory.GetFiles(Path.Combine(data, "ships"), "*.json").Select(Path.GetFileNameWithoutExtension).Where(i => i != eco.PirateNest).OrderBy(i => i).ToList();
        var sb = new StringBuilder();
        sb.AppendLine("# Uzay: denge raporu");
        sb.AppendLine();
        sb.AppendLine($"Üreten: tools/Uzay.Balance (seed {seed}, {DateTime.Now:yyyy-MM-dd HH:mm}). Sayılar oyunun verisinden ve kurallarından hesaplanır; tahmin değil, ama düellolar basit yapay zekâyla oynanır (oyuncu daha iyi ya da kötü uçabilir).");
        sb.AppendLine();

        // 1) gemi tablosu
        sb.AppendLine("## 1. Gemiler");
        sb.AppendLine();
        sb.AppendLine("| Tasarım | Gövde | Fiyat ¢ | Gövde can | Kalkan | DPS | Son hız | İvme | Kargo | Enerji ± | Tayfa |");
        sb.AppendLine("|---|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|");
        foreach (var id in ids)
        {
            var d = Design(id!);
            var perf = FlightPerformance.From(d.Stats, flight);
            sb.AppendLine(string.Format(Inv, "| {0} | {1} | {2:0} | {3:0} | {4:0} | {5:0.0} | {6:0.0} | {7:0.0} | {8:0} | {9:+0.#;-0.#;0} | {10} |",
                id, d.Hull.Id.Replace("hull_", ""), Fleet.Price(d), d.Stats.Hp, d.Stats.ShieldCapacity, d.Stats.Dps, perf.TopSpeed, perf.ForwardAccel, d.Stats.Cargo, d.Stats.PowerBalance, d.Parts.Sum(p => Crew.Needed(p.Def))));
        }
        sb.AppendLine();

        // 2) düello
        sb.AppendLine("## 2. Korsana karşı düello");
        sb.AppendLine();
        sb.AppendLine($"Her tasarım {eco.PirateShip} akıncılarına karşı, açık uzayda, 120 sn sınırla 10 kez dövüşür (iki taraf da korsan yapay zekâsıyla uçar). K: kazandı, Y: yenildi, B: 120 sn içinde sonuç yok; parantezde kazanılan dövüşlerin ortalama süresi, † ile yenilgide ortalama dayanma süresi. Mermi hasarı katı (combat.json damageScale): {combat.DamageScale:0.##}.");
        sb.AppendLine();
        sb.AppendLine("| Tasarım | 1 akıncı | 2 akıncı | 3 akıncı |");
        sb.AppendLine("|---|---|---|---|");
        var pirate = Design(eco.PirateShip);
        foreach (var id in ids.Where(i => i != eco.PirateShip))
        {
            var d = Design(id!);
            var cells = new List<string>();
            for (int n = 1; n <= 3; n++)
            {
                int wins = 0, losses = 0; float time = 0, lostTime = 0;
                for (int rep = 0; rep < 10; rep++)
                {
                    var (won, lost, t) = Duel(flight, combat, gdef, eco, seed + rep, d, pirate, n);
                    if (won) { wins++; time += t; }
                    if (lost) { losses++; lostTime += t; }
                }
                cells.Add(string.Format(Inv, "K{0} Y{1} B{2}{3}", wins, losses, 10 - wins - losses, (wins > 0 ? $" ({time / wins:0} sn)" : "") + (losses > 0 ? $" †{lostTime / losses:0} sn" : "")));
            }
            sb.AppendLine($"| {id} | {string.Join(" | ", cells)} |");
        }
        sb.AppendLine();

        // 3) ticaret makası
        var galaxy = GalaxyGenerator.Generate(gdef, eco, seed);
        sb.AppendLine("## 3. Ticaret makası");
        sb.AppendLine();
        sb.AppendLine($"Galaksi: {galaxy.Systems.Count} sistem. Her mal için başlangıç stoklarıyla orta fiyat (itibar indirimi hariç) en düşük ve en yüksek istasyon, aradaki atlama sayısı ve 20 birimlik yükte brüt kâr.");
        sb.AppendLine();
        sb.AppendLine("| Mal | En ucuz | ¢ | En pahalı | ¢ | Atlama | 20 birim kâr ¢ |");
        sb.AppendLine("|---|---|---:|---|---:|---:|---:|");
        foreach (var g in eco.Goods)
        {
            var quotes = galaxy.Systems.SelectMany(s => s.Stations.Select(st => (s, st, m: st.Entry(g.Id)))).Where(x => x.m is not null)
                .Select(x => (x.s, x.st, price: Economy.MidPrice(g, x.m!))).ToList();
            if (quotes.Count < 2) continue;
            var lo = quotes.MinBy(q => q.price); var hi = quotes.MaxBy(q => q.price);
            int hops = galaxy.Path(lo.s.Id, hi.s.Id)?.Count ?? -1;
            sb.AppendLine(string.Format(Inv, "| {0} | {1} ({2}) | {3:0} | {4} ({5}) | {6:0} | {7} | {8:0} |", g.Id, lo.s.Name, lo.st.Def.Id, lo.price, hi.s.Name, hi.st.Def.Id, hi.price, hops, (hi.price - lo.price) * 20));
        }
        sb.AppendLine();

        // 4) kazı geliri
        sb.AppendLine("## 4. Kazı geliri");
        sb.AppendLine();
        sb.AppendLine("Kazı lazeri olan tasarımlar: dakikada kazılan birim (tam tayfa, taş yanındayken), ambarın dolma süresi ve bir dolu ambarın demir cevheri ortalama fiyatıyla değeri. Gerçek gelir istasyona gidiş-dönüşle sınırlıdır.");
        sb.AppendLine();
        sb.AppendLine("| Tasarım | Birim/dk | Ambar dolar (dk) | Dolu ambar ¢ (demir) |");
        sb.AppendLine("|---|---:|---:|---:|");
        var ore = eco.Goods.FirstOrDefault(g => g.Id == "iron_ore");
        float orePrice = ore is null ? 0 : galaxy.Systems.SelectMany(s => s.Stations).Select(st => st.Entry("iron_ore")).Where(m => m is not null).Select(m => Economy.MidPrice(ore, m!)).DefaultIfEmpty(0).Average();
        foreach (var id in ids)
        {
            var d = Design(id!);
            float rate = d.Parts.Where(p => p.Def.Category == PartCategory.MiningLaser).Sum(p => p.Def.MineRate) * 60f;
            if (rate <= 0) continue;
            sb.AppendLine(string.Format(Inv, "| {0} | {1:0} | {2:0.0} | {3:0} |", id, rate, d.Stats.Cargo / rate, d.Stats.Cargo * orePrice));
        }
        sb.AppendLine();

        // 5) zorluk
        sb.AppendLine("## 5. Zorluk ön ayarları");
        sb.AppendLine();
        sb.AppendLine("| Ön ayar | Düşman hasarı | Korsan sıklığı | Gelir | Yeniden yapım payı | Başlangıç kredisi |");
        sb.AppendLine("|---|---:|---:|---:|---:|---:|");
        foreach (var (key, dd) in Difficulty.Presets)
            sb.AppendLine(string.Format(Inv, "| {0} | ×{1:0.##} | ×{2:0.##} | ×{3:0.##} | %{4:0} | {5:0} ¢ |", key, dd.EnemyDamage, dd.PirateFrequency, dd.Income, dd.RebuildShare * 100, eco.StartCredits * dd.StartCredits));
        sb.AppendLine();

        // 6) büyük filo savaşları (görev 195): karma filo, karışık korsan akınına karşı
        sb.AppendLine("## 6. Filo savaşları (görev 195)");
        sb.AppendLine();
        sb.AppendLine("Her filo karışık korsan akınına (akıncı + kaba + nişancı, sırayla) karşı, 4 tekrar, en çok 180 sn. Filo puanı = komuta puanı (S1 M2 L3 XL5 XXL8). Kayıp = batan gemilerin fiyatı (ortalama).");
        sb.AppendLine();
        var pirates = new[] { eco.PirateShip }.Concat(eco.PirateVariants).Select(Design).ToList();
        var fleets = new (string Name, string[] Ships)[]
        {
            ("6 hafif (2 korvet, 2 fırkateyn, 2 muhrip)", new[] { "patrol_corvette", "patrol_corvette", "heavy_frigate", "heavy_frigate", "strike_destroyer", "strike_destroyer" }),
            ("8 önleyici", Enumerable.Repeat("interceptor", 8).ToArray()),
            ("2 ağır kruvazör + 4 önleyici", new[] { "heavy_cruiser", "heavy_cruiser", "interceptor", "interceptor", "interceptor", "interceptor" }),
            ("taşıyıcı + 2 muhrip + 4 önleyici", new[] { "fleet_carrier", "strike_destroyer", "strike_destroyer", "interceptor", "interceptor", "interceptor", "interceptor" }),
            ("zırhlı + 2 kruvazör + 8 önleyici", new[] { "battleship", "heavy_cruiser", "heavy_cruiser" }.Concat(Enumerable.Repeat("interceptor", 8)).ToArray()),
        };
        sb.AppendLine("| Filo | Puan | Fiyat | Akın | Kazanma | Ort. süre | Ort. kayıp |");
        sb.AppendLine("|---|---:|---:|---:|---:|---:|---:|");
        foreach (var (name, shipIds) in fleets)
        {
            var ds = shipIds.Select(Design).ToList();
            int pts = ds.Sum(d => Fleet.ClassPoints[d.Hull.SizeClass]);
            float price = ds.Sum(d => Fleet.Price(d));
            foreach (int n in new[] { 8, 14, 24 })
            {
                int wins = 0; float tt = 0, lost = 0;
                for (int rep = 0; rep < 4; rep++)
                {
                    var (won, t, l) = FleetBattle(flight, combat, gdef, eco, seed + rep * 7, ds, pirates, n);
                    if (won) wins++;
                    tt += t; lost += l;
                }
                sb.AppendLine(string.Format(Inv, "| {0} | {1} | {2:0} ¢ | {3} | {4}/4 | {5:0} sn | {6:0} ¢ |", name, pts, price, n, wins, tt / 4, lost / 4));
            }
        }
        sb.AppendLine();

        // 8) çağ ölçeği (görev 362): aynı filo, çağ ilerledikçe güçlenen korsanlara karşı; Mk II filo
        sb.AppendLine("## 8. Çağ ölçeği (görev 362)");
        sb.AppendLine();
        sb.AppendLine("Korsanlar oyuncunun çağıyla güçlenir. Aynı akın (14 korsan) farklı çağlarda; filo tasarımları hazır şablonlardan (Mk II = üst kademe silahlı). Oyuncunun teknoloji bonusları (filo hasarı vb.) bu sınamada yok; yalnız korsan ölçeği. 4 tekrar.");
        sb.AppendLine();
        sb.AppendLine("| Filo | Çağ | Kazanma | Ort. süre | Ort. kayıp |");
        sb.AppendLine("|---|---:|---:|---:|---:|");
        var eraFleets = new (string Name, string[] Ships)[]
        {
            ("2 ağır kruvazör + 4 önleyici", new[] { "heavy_cruiser", "heavy_cruiser", "interceptor", "interceptor", "interceptor", "interceptor" }),
            ("2 ağır kruvazör Mk II + 4 önleyici", new[] { "heavy_cruiser_mk2", "heavy_cruiser_mk2", "interceptor", "interceptor", "interceptor", "interceptor" }),
            ("2 fırkateyn Mk II + 2 muhrip Mk II", new[] { "heavy_frigate_mk2", "heavy_frigate_mk2", "strike_destroyer_mk2", "strike_destroyer_mk2" }),
        };
        foreach (var (name, shipIds) in eraFleets)
        {
            var ds = shipIds.Select(Design).ToList();
            foreach (int era in new[] { 1, 3, 5 })
            {
                int wins = 0; float tt = 0, lost = 0;
                for (int rep = 0; rep < 4; rep++)
                {
                    var (won, t, l) = FleetBattle(flight, combat, gdef, eco, seed + rep * 7, ds, pirates, 14, era);
                    if (won) wins++;
                    tt += t; lost += l;
                }
                sb.AppendLine(string.Format(Inv, "| {0} | {1} | {2}/4 | {3:0} sn | {4:0} ¢ |", name, era, wins, tt / 4, lost / 4));
            }
        }
        sb.AppendLine();

        // 7) kademe tablosu (görev 278-279)
        sb.AppendLine("## 7. Silah kademeleri (görev 278)");
        sb.AppendLine();
        sb.AppendLine("Ham DPS = hasar × atış hızı × saçma (damageScale ve isabet öncesi). Kalkan/zırh sütunları combat.json çarpanlarıyla. Benzersiz ödül parçaları ayrı işaretli.");
        sb.AppendLine();
        sb.AppendLine("| Parça | Kademe | Tür | Boyut | Fiyat | Ham DPS | Kalkana | Zırha | Güç | DPS / 1000 ¢ |");
        sb.AppendLine("|---|---:|---|---|---:|---:|---:|---:|---:|---:|");
        foreach (var d in cat.Parts.Values.Where(x => x.IsGun && x.Damage > 0).OrderBy(x => x.Category).ThenBy(x => x.Tier).ThenBy(x => x.Id))
        {
            float dps = d.Damage * d.FireRate * Math.Max(1, d.Pellets);
            sb.AppendLine(string.Format(Inv, "| {0}{1} | T{2} | {3} | {4}×{5} {6} | {7:0} | {8:0.0} | {9:0.0} | {10:0.0} | {11:0} | {12:0.0} |",
                d.Id, d.Unique ? " (benzersiz)" : "", d.Tier, d.DamageType, d.Width, d.Height, d.Category == PartCategory.Turret ? "taret" : "sabit", d.Price, dps,
                dps * combat.Multiplier(d.DamageType, DamageLayer.Shield), dps * combat.Multiplier(d.DamageType, DamageLayer.Armor), d.PowerDraw, dps / Math.Max(1, d.Price) * 1000));
        }
        sb.AppendLine();
        sb.AppendLine("Kademe ortalamaları (benzersizler hariç):");
        sb.AppendLine();
        foreach (var g in cat.Parts.Values.Where(x => x.IsGun && x.Damage > 0 && !x.Unique).GroupBy(x => x.Tier).OrderBy(g => g.Key))
            sb.AppendLine(string.Format(Inv, "- T{0}: {1} silah, ortalama ham DPS {2:0.0}, ortalama fiyat {3:0} ¢", g.Key, g.Count(), g.Average(x => x.Damage * x.FireRate * Math.Max(1, x.Pellets)), g.Average(x => x.Price)));
        sb.AppendLine();
        sb.AppendLine("Çağ ölçeği: korsan hasarı çağ başına +%10, dayanıklılığı +%15; seçkin korsan ayrıca ×1,25 hasar, ×1,4 dayanıklılık (Round13).");
        sb.AppendLine();

        // 9) taret mi sabit mi (görev 421): hücre başına DPS ve güç başına DPS, kademe kademe
        sb.AppendLine("## 9. Taret ve sabit silah karşılaştırması (görev 421)");
        sb.AppendLine();
        sb.AppendLine("Sabit silah gemiyle döner (±12°, t_gimbal ile ±20°); taret kendi döner (t_servos ile %50 hızlı). Hücre başına DPS yerleşim verimini, güç başına DPS reaktör yükünü gösterir. Benzersizler hariç.");
        sb.AppendLine();
        sb.AppendLine("| Kademe | Sabit: sayı | Sabit DPS/hücre | Sabit DPS/güç | Taret: sayı | Taret DPS/hücre | Taret DPS/güç | Taret/Sabit (hücre) |");
        sb.AppendLine("|---:|---:|---:|---:|---:|---:|---:|---:|");
        static float Dps(PartDef x) => x.Damage * x.FireRate * Math.Max(1, x.Pellets);
        foreach (int tier in Enumerable.Range(1, 5))
        {
            var guns = cat.Parts.Values.Where(x => x.IsGun && x.Damage > 0 && !x.Unique && x.Tier == tier).ToList();
            var fx = guns.Where(x => x.Category != PartCategory.Turret).ToList();
            var tu = guns.Where(x => x.Category == PartCategory.Turret).ToList();
            float Cell(List<PartDef> l) => l.Count == 0 ? 0 : l.Average(x => Dps(x) / Math.Max(1, x.Width * x.Height));
            float Pow(List<PartDef> l) => l.Count == 0 ? 0 : l.Average(x => Dps(x) / Math.Max(1f, x.PowerDraw));
            float fc = Cell(fx), tc = Cell(tu);
            sb.AppendLine(string.Format(Inv, "| T{0} | {1} | {2:0.0} | {3:0.0} | {4} | {5:0.0} | {6:0.0} | {7} |", tier, fx.Count, fc, Pow(fx), tu.Count, tc, Pow(tu),
                fc > 0 && tc > 0 ? (tc / fc).ToString("0.00", Inv) : "-"));
        }
        sb.AppendLine();
        sb.AppendLine("Okuma: oran 1'in altındaysa taret aynı alana daha az hasar sığdırır; bunun karşılığı her yöne ateş edebilmesidir.");
        sb.AppendLine();

        // 11) doktrin sınaması (görev 477-479): aynı filo, aynı akın, dört doktrin
        sb.AppendLine("## 11. Doktrin sınaması (görev 477)");
        sb.AppendLine();
        sb.AppendLine("2 ağır kruvazör + 4 önleyici, 3. çağ, 16 korsana karşı, 6 tekrar. Doktrin çarpanları oyundaki işlevle aynı (Round21.ApplyDoctrine).");
        sb.AppendLine();
        sb.AppendLine("| Doktrin | Kazanma | Ort. süre | Ort. kayıp |");
        sb.AppendLine("|---|---:|---:|---:|");
        {
            var dfleet = new[] { "heavy_cruiser", "heavy_cruiser", "interceptor", "interceptor", "interceptor", "interceptor" }.Select(Design).ToList();
            string[] dn = { "Dengeli", "Saldırı", "Savunma", "Çevik" };
            for (int doc = 0; doc < 4; doc++)
            {
                int wins = 0; float tt = 0, lost = 0;
                for (int rep = 0; rep < 6; rep++)
                {
                    var (won, t, l) = FleetBattle(flight, combat, gdef, eco, seed + rep * 11, dfleet, pirates, 16, 3, doc);
                    if (won) wins++;
                    tt += t; lost += l;
                }
                sb.AppendLine(string.Format(Inv, "| {0} | {1}/6 | {2:0} sn | {3:0} ¢ |", dn[doc], wins, tt / 6, lost / 6));
            }
        }
        sb.AppendLine();

        // 10) savaş çarpanları özeti (görev 465): 17-20. tur kuralları tek tabloda
        sb.AppendLine("## 10. Savaş çarpanları özeti (görev 465)");
        sb.AppendLine();
        sb.AppendLine("| Kural | Etki | Koşul |");
        sb.AppendLine("|---|---|---|");
        sb.AppendLine("| Doktrin: Saldırı | hasar ×1,10, kalkan ×0,90 | limanda seçilir |");
        sb.AppendLine("| Doktrin: Savunma | kalkan ayaktayken gelen hasar ÷1,25 | limanda seçilir |");
        sb.AppendLine("| Doktrin: Çevik | gelen hasar ×0,90 (sıyırma) | limanda seçilir |");
        sb.AppendLine(string.Format(Inv, "| Dron avcı | küçüklere ×{0:0.00} | hangar |", Round17.FighterSmall));
        sb.AppendLine(string.Format(Inv, "| Dron bombacı | orta+ ×{0:0.00}, küçük ×{1:0.00} | hangar |", Round17.BomberBig, Round17.BomberSmall));
        sb.AppendLine(string.Format(Inv, "| Savaş ivmesi | leş başına +%{0:0}, en çok {1} | 10 sn içinde yeni leş |", Round19.MomentumStep * 100, Round19.MomentumMax));
        sb.AppendLine(string.Format(Inv, "| t_gimbal | sabit silah ±{0:0}° | 2. çağ |", Round17.GimbalTech));
        sb.AppendLine(string.Format(Inv, "| t_servos | taret dönüşü ×{0:0.0} | 3. çağ |", Round17.ServoFactor));
        sb.AppendLine("| t_drone_wings | hangar başına +1 dron | 3. çağ |");
        sb.AppendLine(string.Format(Inv, "| t_rapid_repair | onarım ışını ×{0:0.0} (kalkana yarısı) | 4. çağ |", Round19.RapidRepair));
        sb.AppendLine(string.Format(Inv, "| Korsan armadası | ilk dalga 10+2×çağ, ikinci dalga 4+çağ (%{0:0} kalınca) | 3. çağdan sonra çağ başına bir |", Round19.SecondWaveAt * 100));
        sb.AppendLine();
        sb.AppendLine("Yığılma örneği: Saldırı doktrini + tam ivme + yaylım ateşi = ×1,10 × 1,10 × 1,30 ≈ ×1,57 hasar.");
        sb.AppendLine();

        // 12) ısı ve yerleşim (Cosmoteer C1/C4, görev 612-615)
        sb.AppendLine("## 12. Isı ve yerleşim (görev 612)");
        sb.AppendLine();
        sb.AppendLine("Tam ateşte ısı üretimi / soğutma. Isınma süresi dolunca silahlar yarı hızda ateşler (ısı yarıya inene kadar). Aşırı yük: atış ×1,25, ısı ×1,8.");
        sb.AppendLine();
        sb.AppendLine("| Tasarım | Üretim/sn | Soğutma/sn | Oran | Isınma | Aşırı yükte | Reaktör yanı silah | Analiz |");
        sb.AppendLine("|---|---:|---:|---:|---:|---:|---:|---|");
        foreach (var id in eco.FleetShips.Concat(new[] { "pirate_raider", "pirate_brute" }).Distinct())
        {
            var d = Design(id);
            float a = Heat.TimeToOverheat(d), b = Heat.TimeToOverheat(d, true);
            var worst = DesignAnalysis.Analyze(d).OrderByDescending(f => f.Severity).First();
            sb.AppendLine(string.Format(Inv, "| {0} | {1:0.0} | {2:0.0} | {3:0.00} | {4} | {5} | {6} | {7} |", id, Heat.Generation(d), Heat.Cool(d), Heat.Ratio(d),
                float.IsInfinity(a) ? "-" : a.ToString("0", Inv) + " sn", float.IsInfinity(b) ? "-" : b.ToString("0", Inv) + " sn", Layout.For(d).ReactorLinked, worst.Key.Replace("ANALYSIS_", "").ToLowerInvariant()));
        }
        sb.AppendLine();
        sb.AppendLine("## 13. Arena örnekleri (görev 620)");
        sb.AppendLine();
        sb.AppendLine("| A | B | Kazanan | Süre | A hasarı | B hasarı |");
        sb.AppendLine("|---|---|---|---:|---:|---:|");
        foreach (var (x, nx, y, ny) in new[] { ("heavy_cruiser", 1, "pirate_raider", 3), ("heavy_cruiser_mk2", 1, "heavy_cruiser", 1), ("battleship_mk2", 1, "battleship", 1), ("interceptor_mk2", 2, "strike_destroyer", 1) })
        {
            var asim = new Simulation(flight, combat);
            asim.SetupGalaxy(GalaxyGenerator.Generate(gdef with { SystemCount = 1 }, eco, seed), eco);
            var r = Arena.Fight(asim, Design(x), nx, Design(y), ny);
            sb.AppendLine(string.Format(Inv, "| {0} ×{1} | {2} ×{3} | {4} | {5:0} sn | {6:0} | {7:0} |", x, nx, y, ny, r.Winner == 1 ? "A" : r.Winner == 2 ? "B" : "berabere", r.Time, r.DamageA, r.DamageB));
        }
        sb.AppendLine();

        // 14. teknoloji eğrisi (kullanıcı 13.12 18:03Z): T5'e ulaşma süresi
        sb.AppendLine("## 14. Teknoloji eğrisi ve T5'e ulaşma süresi");
        sb.AppendLine();
        sb.AppendLine("Kural: çağdan çıkmak için gereken teknoloji sayısı, çağ başına maliyet çarpanı ve en erken açılış günü (1 gün = 5 dk oyun). Takvim kilidi hile ve ResearchAll dışında aşılamaz; yatırım günde en çok 3 kez.");
        sb.AppendLine();
        sb.AppendLine("| Çağ | Çıkmak için | Maliyet ×| En erken gün | En erken saat | En ucuz yol (puan) |");
        sb.AppendLine("|---:|---:|---:|---:|---:|---:|");
        {
            var csim = new Simulation(flight, combat);
            csim.SetupGalaxy(GalaxyGenerator.Generate(gdef with { SystemCount = 1 }, eco, seed), eco);
            float path = 0;
            for (int e = 1; e <= Research.MaxEra; e++)
            {
                float step = e < Research.MaxEra
                    ? Research.Techs.Where(t => t.Era == e).Select(t => ResearchQueue.Cost(csim, t)).OrderBy(c => c).Take(Research.Needs(e)).Sum()
                    : ResearchQueue.Cost(csim, Research.Techs.First(t => t.Id == "t_void"));
                path += step;
                sb.AppendLine(string.Format(Inv, "| {0} | {1} | {2:0.#} | {3} | {4:0.#} | {5:0} (toplam {6:0}) |", e, e < Research.MaxEra ? Research.Needs(e).ToString() : "—",
                    Research.EraCost[e], Research.EraMinDay[e], Research.EraMinDay[e] * 5 / 60f, step, path));
            }
            sb.AppendLine();
            sb.AppendLine("İlk T5 silahına (Boşluk Mızrağı) en ucuz yol ve tahmini süre. Puan geliri ölçülmedi; üç oyuncu temposu VARSAYIMDIR (tarama, sinyal, harabe, anomali, laboratuvar, yatırım toplamı):");
            sb.AppendLine();
            sb.AppendLine("| Tempo (puan/saat) | Puanla süre | Takvim tabanı | T5 tahmini |");
            sb.AppendLine("|---|---:|---:|---:|");
            float floor = Research.EraMinDay[5] * 5 / 60f;
            foreach (var (name, rate) in new[] { ("yavaş keşif (60)", 60f), ("orta (120)", 120f), ("yoğun araştırma (200)", 200f) })
                sb.AppendLine(string.Format(Inv, "| {0} | {1:0.#} sa | {2:0.#} sa | {3:0.#} sa |", name, path / rate, floor, MathF.Max(path / rate, floor)));
            sb.AppendLine();
        }

        // 15) silah ve motor açılış takvimi (kullanıcı 13.12 19:42Z: silah ve motor açılışı ~20 saate yayılsın)
        sb.AppendLine("## 15. Silah ve motor açılış takvimi");
        sb.AppendLine();
        sb.AppendLine("Her çağda araştırmayla açılan silah ve motorlar ile o çağın en erken açıldığı oyun saati (1 gün = 5 dk). Benzersiz ve yalnız NPC parçaları sayılmaz. Saat, takvim kilidinin tabanıdır; araştırma puanı yetmezse daha geç olur.");
        sb.AppendLine();
        sb.AppendLine("| Çağ | En erken saat | Yeni silah | Yeni motor | Silahlar | Motorlar |");
        sb.AppendLine("|---:|---:|---:|---:|---|---|");
        {
            bool Gun(string id) => cat.Parts.TryGetValue(id, out var d) && d.IsGun && d.Damage > 0 && !d.Unique;
            bool Eng(string id) => cat.Parts.TryGetValue(id, out var d) && d.Category == PartCategory.Engine && !d.Unique;
            var locked = Research.Techs.SelectMany(t => t.Parts).ToHashSet();
            var free = cat.Parts.Values.Where(d => !d.Unique && !locked.Contains(d.Id) && !Uzay.Sim.Data.Variants.IsVariant(d.Id)).Select(d => d.Id).OrderBy(x => x).ToList();
            sb.AppendLine(string.Format(Inv, "| başlangıç | 0 | {0} | {1} | {2} | {3} |", free.Count(Gun), free.Count(Eng), string.Join(", ", free.Where(Gun)), string.Join(", ", free.Where(Eng))));
            int totG = free.Count(Gun), totE = free.Count(Eng);
            for (int e = 1; e <= Research.MaxEra; e++)
            {
                var eraIds = Research.Techs.Where(t => t.Era == e).SelectMany(t => t.Parts).Distinct().OrderBy(x => x).ToList();
                totG += eraIds.Count(Gun); totE += eraIds.Count(Eng);
                sb.AppendLine(string.Format(Inv, "| {0} | {1:0.#} | {2} | {3} | {4} | {5} |", e, Research.EraMinDay[e] * 5 / 60f, eraIds.Count(Gun), eraIds.Count(Eng), string.Join(", ", eraIds.Where(Gun)), string.Join(", ", eraIds.Where(Eng))));
            }
            sb.AppendLine();
            sb.AppendLine($"Toplam: {totG} silah, {totE} motor. Son çağın takvim tabanı {Research.EraMinDay[Research.MaxEra] * 5 / 60f:0.#} saat.");
            sb.AppendLine();
        }

        // 16) galaksi boyutuna göre içerik yoğunluğu (kullanıcı 13.12 20:40Z: en çok 200 sistem; 20:47Z: oyuncu boş hissetmesin)
        sb.AppendLine("## 16. Galaksi boyutuna göre içerik yoğunluğu");
        sb.AppendLine();
        sb.AppendLine("Seed 42, oyun başı durumu. Kamp: sabit kamp + av filosu sayısı; kamp gemisi: başlangıçtaki toplam düşman gemisi; görülecek yer: enkaz alanı, çatışma, depo; uzay öğesi: kara delik, pulsar, kuyruklu yıldız vb. Sayıcı sistemi: robot ağının elindeki sistem. Üretim süresi tek çekirdekte ölçüldü.");
        sb.AppendLine();
        sb.AppendLine("| Sistem | Üretim ms | İstasyon | Kamp | Sistem başına kamp | Kamp gemisi | Görülecek yer | Uzay öğesi | Benzersiz olay | Sayıcı sistemi | Kampsız sistem |");
        sb.AppendLine("|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|");
        foreach (int n in new[] { 40, 100, 200 })
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var g = GalaxyGenerator.Generate(gdef with { SystemCount = n }, eco, seed);
            long ms = sw.ElapsedMilliseconds;
            var dsim = new Simulation(flight, combat);
            dsim.SetupGalaxy(g, eco);
            dsim.NpcDesigns["orgu_igne"] = Design("orgu_igne");
            Uniques.Ensure(dsim);
            int camps = 0, ships = 0, sights = 0, cel = 0, machine = 0, empty = 0;
            foreach (var sys in g.Systems)
            {
                var sites = Camps.Sites(dsim, sys);
                camps += sites.Count; ships += sites.Sum(c => c.Size + (c.Boss ? 1 : 0)); if (sites.Count == 0) empty++;
                sights += Sights.For(dsim, sys).Count;
                cel += Celestials.For(dsim, sys).Count;
                if (Tactics.MachineSystem(dsim, sys)) machine++;
            }
            sb.AppendLine(string.Format(Inv, "| {0} | {1} | {2} | {3} | {4:0.0} | {5} | {6} | {7} | {8} | {9} | {10} |", n, ms, g.Systems.Sum(x => x.Stations.Count), camps, camps / (float)n, ships, sights, cel, dsim.Mech.Uniques.Count, machine, empty));
        }
        sb.AppendLine();

        Directory.CreateDirectory(Path.GetDirectoryName(output)!);
        File.WriteAllText(output, sb.ToString());
        Console.WriteLine($"Yazıldı: {output}");
        return 0;
    }

    /// <summary>Filo (taraf 0) n korsana (taraf 1). Dönen: kazandı mı, süre, batan gemilerin fiyatı.</summary>
    public static (bool Won, float Time, float Lost) FleetBattle(FlightSettings flight, CombatSettings combat, GalaxyDef gdef, EconomyDef eco, int seed, List<ShipDesign> fleet, List<ShipDesign> pirates, int n, int era = 1, int doctrine = 0)
    {
        var sim = new Simulation(flight, combat);
        sim.SetupGalaxy(GalaxyGenerator.Generate(gdef with { SystemCount = 1 }, eco, seed), eco);
        foreach (var td in Research.Techs.Where(x => x.Era < era)) sim.Mech.Techs.Add(td.Id); // çağ ölçeği (görev 362)
        sim.PiratesEnabled = false; sim.TrafficEnabled = false; sim.EventsEnabled = false;
        var origin = new Vector2(500, 500);
        var ours = new List<Ship>();
        for (int i = 0; i < fleet.Count; i++)
        {
            var s = sim.Spawn(fleet[i], origin + new Vector2(-25 - (i % 4) * 12, ((i / 4) - 1) * 26 + (i % 2) * 9), 0, 0, AiKind.Pirate);
            s.AiRole = PirateRole.Flanker;
            Round21.ApplyDoctrine(s, doctrine); // doktrin ölçümü (görev 477)
            ours.Add(s);
        }
        var foes = new List<Ship>();
        for (int i = 0; i < n; i++)
            foes.Add(sim.Spawn(pirates[i % pirates.Count], origin + new Vector2(40 + (i % 5) * 10, ((i / 5) - 2) * 18), MathF.PI, 1, AiKind.Pirate));
        const double dt = 1.0 / 60;
        float t = 0;
        while (t < 180)
        {
            sim.Update(dt);
            t += (float)dt;
            if (ours.All(f => f.Destroyed || f.HullHp <= 0)) break;
            if (foes.All(f => f.Destroyed || f.HullHp <= 0 || f.Disabled)) break;
        }
        bool won = foes.All(f => f.Destroyed || f.HullHp <= 0 || f.Disabled);
        float lost = ours.Where(f => f.Destroyed || f.HullHp <= 0).Sum(f => Fleet.Price(f.Design));
        return (won, t, lost);
    }

    /// <summary>Tasarım (taraf 0) n akıncıya (taraf 1) karşı. Dönen: kazandı mı, yenildi mi, süre.</summary>
    public static (bool Won, bool Lost, float Time) Duel(FlightSettings flight, CombatSettings combat, GalaxyDef gdef, EconomyDef eco, int seed, ShipDesign hero, ShipDesign pirate, int n)
    {
        var sim = new Simulation(flight, combat);
        sim.SetupGalaxy(GalaxyGenerator.Generate(gdef with { SystemCount = 1 }, eco, seed), eco);
        sim.PiratesEnabled = false; sim.TrafficEnabled = false; sim.EventsEnabled = false;
        var origin = new Vector2(500, 500);
        var h = sim.Spawn(hero, origin, 0, 0, AiKind.Pirate);
        h.AiRole = PirateRole.Flanker; // oyuncu gibi: rol taktiği yok (görev 73'ten beri)
        var rng = new Random(seed);
        var foes = new List<Ship>();
        for (int i = 0; i < n; i++)
        {
            float a = (float)(rng.NextDouble() * MathF.Tau);
            foes.Add(sim.Spawn(pirate, origin + new Vector2(MathF.Cos(a), MathF.Sin(a)) * 60f, a + MathF.PI, 1, AiKind.Pirate));
        }
        const double dt = 1.0 / 60;
        float t = 0;
        while (t < 120)
        {
            sim.Update(dt);
            t += (float)dt;
            // Kahraman oyuncu gibi davranır: %25 altında etkisiz kalmaz (Prize yalnız korsanlar içindir), gövde 0'da kaybeder.
            if (h.Disabled && !h.Destroyed && h.HullHp > 0) { h.Disabled = false; h.DisabledTimer = 0; }
            if (h.Destroyed || h.HullHp <= 0) return (false, true, t);
            if (foes.All(f => f.Destroyed || f.HullHp <= 0 || f.Disabled)) return (true, false, t);
        }
        return (false, false, t);
    }

    /// <summary>
    /// n gemi (yarısı iki taraf, hepsi savaşan YZ) 1600 birimlik alanda; 20 sn simülasyon (60 Hz).
    /// Kare başına ortalama/95. yüzdelik/en kötü süreyi ve mermi sayısını docs/performans.md'ye yazar.
    /// </summary>
    public static int Perf(FlightSettings flight, CombatSettings combat, GalaxyDef gdef, EconomyDef eco, ShipDesign a, ShipDesign b, int n, string output)
    {
        var sb = new StringBuilder("# Uzay: performans ölçümü (görev 72)\n\n");
        sb.AppendLine($"Üreten: `dotnet run -c Release --project tools/Uzay.Balance -- --perf [n]` ({DateTime.Now:yyyy-MM-dd HH:mm}, {Environment.ProcessorCount} çekirdekli bulut makinesi, tek iş parçacığı). Yalnız simülasyon; çizim ölçülmez.");
        sb.AppendLine();
        sb.AppendLine("| Gemi | Ort. ms/kare | %95 ms | En kötü ms | En çok mermi | Hayatta kalan |");
        sb.AppendLine("|---:|---:|---:|---:|---:|---:|");
        foreach (int count in new[] { 100, 250, n }.Distinct())
        {
            var sim = new Simulation(flight, combat);
            sim.SetupGalaxy(GalaxyGenerator.Generate(gdef with { SystemCount = 1 }, eco, 7), eco);
            sim.PiratesEnabled = false; sim.TrafficEnabled = false; sim.EventsEnabled = false;
            var rng = new Random(7);
            for (int i = 0; i < count; i++)
            {
                int side = i % 2;
                var pos = new Vector2(side == 0 ? -300 : 300, 0) + new Vector2((float)rng.NextDouble() * 1000 - 500, (float)rng.NextDouble() * 1600 - 800);
                sim.Spawn(side == 0 ? b : a, pos, side == 0 ? 0 : MathF.PI, side, AiKind.Pirate);
            }
            var times = new List<double>();
            int maxProj = 0;
            var sw = new System.Diagnostics.Stopwatch();
            for (int f = 0; f < 60 * 20; f++)
            {
                sw.Restart();
                sim.Update(1.0 / 60);
                sw.Stop();
                if (f >= 30) times.Add(sw.Elapsed.TotalMilliseconds); // ısınma (JIT) sayılmaz
                maxProj = Math.Max(maxProj, sim.Projectiles.Count);
            }
            times.Sort();
            int alive = sim.Ships.Count(s => !s.Destroyed);
            sb.AppendLine(string.Format(Inv, "| {0} | {1:0.00} | {2:0.00} | {3:0.00} | {4} | {5} |", count, times.Average(), times[(int)(times.Count * 0.95)], times[^1], maxProj, alive));
            Console.WriteLine($"{count}: ort {times.Average():0.00} ms, %95 {times[(int)(times.Count * 0.95)]:0.00}, max {times[^1]:0.00}, mermi {maxProj}");
        }
        sb.AppendLine();
        sb.AppendLine("Hedef: 60 FPS'te bir kare 16,7 ms; simülasyona en çok ~4 ms ayrılır (gerisi çizim, arayüz). Karar: motor belgesindeki ~500 etkin birim hedefi.");
        File.WriteAllText(output, sb.ToString());
        return 0;
    }

    private static string FindRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null && !File.Exists(Path.Combine(dir.FullName, "Uzay.sln"))) dir = dir.Parent;
        return dir?.FullName ?? Directory.GetCurrentDirectory();
    }
}
