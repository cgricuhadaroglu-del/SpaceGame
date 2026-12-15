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
/// Irk gemileri denge tablosu (15.12): `-- --race-table [--duels] [--write]`.
/// Aynı sınıfın altı ırk gemisini ve eski hazır gemiyi yan yana koyar: fiyat, can, kalkan, hasar/sn, ivme, can/fiyat,
/// boyun (tek karesi kopunca köprüden ayrılan en büyük gövde payı) ve sınıf içi karşılıklı düello.
/// </summary>
public static class RaceTable
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    public static readonly string[] Races = { "kehribar", "mavi", "korsan", "orun", "kul", "orgu" };
    public static readonly string[] Roles = { "hauler", "corvette", "frigate", "cruiser", "battleship", "dreadnought" };
    public static readonly string[] Old = { "heavy_hauler", "patrol_corvette", "heavy_frigate", "heavy_cruiser", "battleship", "dreadnought" };

    /// <summary>
    /// Boyun ölçüsü: yan yana 1, 2 ya da 3 kare (yatay ya da dikey sıra) kopunca köprüden ayrılan en büyük gövde payı.
    /// Çekirdek (köprü altı) kareler kesilmez. Dönen: tek kare, iki kare, üç kare için en kötü pay.
    /// </summary>
    public static (float One, float Two, float Three) Neck(ShipDesign d)
    {
        var c = DesignCells.For(d);
        if (c.Anchor < 0 || c.Count < 8) return (0, 0, 0);
        var worst = new float[4];
        var seen = new bool[c.Hull.Length]; var q = new Queue<int>(); var cut = new bool[c.Hull.Length];
        for (int at = 0; at < c.Hull.Length; at++)
            for (int dir = 0; dir < 2; dir++)
                for (int len = 1; len <= 3; len++)
                {
                    if (len == 1 && dir == 1) continue;
                    int x0 = at % c.W, y0 = at / c.W; bool ok = true; Array.Clear(cut);
                    for (int k = 0; k < len && ok; k++)
                    {
                        int x = x0 + (dir == 0 ? k : 0), y = y0 + (dir == 1 ? k : 0);
                        if (x >= c.W || y >= c.H || !c.Hull[y * c.W + x] || c.Core[y * c.W + x]) ok = false; else cut[y * c.W + x] = true;
                    }
                    if (!ok) continue;
                    Array.Clear(seen); q.Clear(); q.Enqueue(c.Anchor); seen[c.Anchor] = true; int n = 1;
                    while (q.Count > 0)
                    {
                        int i = q.Dequeue(); int x = i % c.W, y = i / c.W;
                        void Go(int nx, int ny, int bit, int back)
                        {
                            if (nx < 0 || ny < 0 || nx >= c.W || ny >= c.H) return;
                            int j = ny * c.W + nx;
                            if (cut[j] || seen[j] || !c.Hull[j] || (c.Edges[i] & bit) == 0 || (c.Edges[j] & back) == 0) return;
                            seen[j] = true; n++; q.Enqueue(j);
                        }
                        Go(x, y - 1, 1, 4); Go(x + 1, y, 2, 8); Go(x, y + 1, 4, 1); Go(x - 1, y, 8, 2);
                    }
                    float lost = (c.Count - len - n) / (float)c.Count;
                    if (lost > worst[len]) worst[len] = lost;
                }
        return (worst[1], MathF.Max(worst[1], worst[2]), MathF.Max(MathF.Max(worst[1], worst[2]), worst[3]));
    }

    /// <summary>İki tasarım karşılıklı; dönen: a'nın kalan gövde payı - b'nin kalan gövde payı (+ a kazandı) ve süre.</summary>
    public static (float Margin, float Time) Duel(FlightSettings flight, CombatSettings combat, GalaxyDef gdef, EconomyDef eco, int seed, ShipDesign a, ShipDesign b, float limit = 150)
    {
        var sim = new Simulation(flight, combat);
        sim.SetupGalaxy(GalaxyGenerator.Generate(gdef with { SystemCount = 1 }, eco, seed), eco);
        sim.PiratesEnabled = false; sim.TrafficEnabled = false; sim.EventsEnabled = false;
        var o = new Vector2(500, 500);
        var sa = sim.Spawn(a, o + new Vector2(-45, 0), 0, 0, AiKind.Pirate);
        var sb = sim.Spawn(b, o + new Vector2(45, 0), MathF.PI, 1, AiKind.Pirate);
        sa.AiRole = PirateRole.Flanker; sb.AiRole = PirateRole.Flanker;
        float t = 0;
        bool Out(Ship s) => s.Destroyed || s.HullHp <= 0 || s.Disabled;
        while (t < limit && !Out(sa) && !Out(sb)) { sim.Update(1.0 / 60); t += 1f / 60; }
        if (Environment.GetEnvironmentVariable("DUEL") is not null)
            foreach (var s in new[] { sa, sb })
                Console.Error.WriteLine($"  {s.Design.Hull.Cells} kare t={t:0} can {s.HullHp:0}/{s.HullMax:0} kalkan {s.Shield:0} kareler {(s.Cells is null ? -1 : s.Cells.Alive)} çekirdek {(s.Cells?.CoreLost)} yok {s.Destroyed} etkisiz {s.Disabled}");
        float Share(Ship s) => Out(s) ? 0 : Math.Clamp(s.HullHp / MathF.Max(1, s.HullMax), 0, 1);
        return (Share(sa) - Share(sb), t);
    }

    /// <summary>Parça tezgâhı: Kehribar korvetinin toplarını/zırhını sırayla değiştirip stok korvete karşı düello. `-- --parts-bench`.</summary>
    public static int Bench(string data, GameCatalog cat, FlightSettings flight, CombatSettings combat, GalaxyDef gdef, EconomyDef eco, Func<string, ShipDesign> design)
    {
        var bp = GameCatalog.Parse<Blueprint>(File.ReadAllText(Path.Combine(data, "ships", "kehribar_corvette.json")), "x");
        var stock = design("kehribar_corvette"); var mavi = design("mavi_corvette");
        ShipDesign? Swap(string from, string to) => ShipBuilder.Build(bp with { Id = "bench_" + to, Parts = bp.Parts.Select(p => p.Part == from ? p with { Part = to } : p).ToList() }, cat).Design;
        Console.WriteLine("| Silah (2 adet) | T | Hasar/sn | Fark | Süre sn |"); Console.WriteLine("|---|---:|---:|---:|---:|");
        foreach (var w in cat.Parts.Values.Where(x => x.Category == PartCategory.Weapon && x.Width == 2 && x.Height == 1 && x.Damage > 0 && !x.Id.Contains('@')).OrderBy(x => x.Tier).ThenBy(x => x.Id))
        {
            if (Swap("cannon", w.Id) is not { } d) { Console.WriteLine($"| {w.Id} | {w.Tier} | kurulamadı | | |"); continue; }
            float m = 0, t = 0;
            for (int rep = 0; rep < 4; rep++) { var (mm, tt) = rep % 2 == 0 ? Duel(flight, combat, gdef, eco, 42 + rep, d, stock) : Duel(flight, combat, gdef, eco, 42 + rep, stock, d); m += rep % 2 == 0 ? mm : -mm; t += tt; }
            Console.WriteLine(string.Format(Inv, "| {0} | {1} | {2:0} | {3:+0.00;-0.00} | {4:0} |", w.Id, w.Tier, d.Stats.Dps, m / 4, t / 4));
        }
        Console.WriteLine(); Console.WriteLine("| Zırh (8 kare) | T | Can | İvme | Kinetiğe fark | Enerjiye fark |"); Console.WriteLine("|---|---:|---:|---:|---:|---:|");
        foreach (var w in cat.Parts.Values.Where(x => x.Category == PartCategory.Armor && x.Width == 1 && x.Height == 1 && x.Shape is null && !x.HasTag("door") && !x.Id.Contains('@')).OrderBy(x => x.Tier).ThenBy(x => x.Id))
        {
            if (Swap("armor_plate", w.Id) is not { } d) continue;
            float mk = 0, me = 0;
            for (int rep = 0; rep < 4; rep++)
            {
                var (a, _) = rep % 2 == 0 ? Duel(flight, combat, gdef, eco, 42 + rep, d, stock) : Duel(flight, combat, gdef, eco, 42 + rep, stock, d); mk += rep % 2 == 0 ? a : -a;
                var (b, _) = rep % 2 == 0 ? Duel(flight, combat, gdef, eco, 42 + rep, d, mavi) : Duel(flight, combat, gdef, eco, 42 + rep, mavi, d); me += rep % 2 == 0 ? b : -b;
            }
            Console.WriteLine(string.Format(Inv, "| {0} | {1} | {2:0} | {3:0.0} | {4:+0.00;-0.00} | {5:+0.00;-0.00} |", w.Id, w.Tier, d.Stats.Hp, FlightPerformance.From(d.Stats, flight).ForwardAccel, mk / 4, me / 4));
        }
        return 0;
    }

    /// <summary>Takım dövüşü: `-- --team a:n b:m`. Dönen satır: kalan gemi sayıları.</summary>
    public static int Team(string[] args, FlightSettings flight, CombatSettings combat, GalaxyDef gdef, EconomyDef eco, Func<string, ShipDesign> design)
    {
        var a = args[1].Split(':'); var b = args[2].Split(':');
        for (int seed = 42; seed < 46; seed++)
        {
            var sim = new Simulation(flight, combat);
            sim.SetupGalaxy(GalaxyGenerator.Generate(gdef with { SystemCount = 1 }, eco, seed), eco);
            sim.PiratesEnabled = false; sim.TrafficEnabled = false; sim.EventsEnabled = false;
            var o = new Vector2(500, 500); var A = new List<Ship>(); var B = new List<Ship>();
            for (int i = 0; i < int.Parse(a[1]); i++) { var s = sim.Spawn(design(a[0]), o + new Vector2(-50, (i - int.Parse(a[1]) / 2f) * 50), 0, 0, AiKind.Pirate); s.AiRole = PirateRole.Flanker; A.Add(s); }
            for (int i = 0; i < int.Parse(b[1]); i++) { var s = sim.Spawn(design(b[0]), o + new Vector2(50, (i - int.Parse(b[1]) / 2f) * 50), MathF.PI, 1, AiKind.Pirate); s.AiRole = PirateRole.Flanker; B.Add(s); }
            bool Out(Ship s) => s.Destroyed || s.HullHp <= 0 || s.Disabled;
            float t = 0;
            while (t < 240 && A.Any(s => !Out(s)) && B.Any(s => !Out(s))) { sim.Update(1.0 / 60); t += 1f / 60; }
            if (t >= 240) foreach (var s in A.Concat(B).Where(s => !Out(s))) Console.WriteLine($"   takılı: {s.Design.Blueprint.Id} can {s.HullHp:0}/{s.HullMax:0} silah {Enumerable.Range(0, s.Design.Parts.Count).Count(i => s.Design.Parts[i].Def.IsGun && s.IsPartAlive(i))}/{s.Design.Parts.Count(p => p.Def.IsGun)} motor {Enumerable.Range(0, s.Design.Parts.Count).Count(i => s.Design.Parts[i].Def.Category == Uzay.Sim.Data.PartCategory.Engine && s.IsPartAlive(i))} güç {s.PowerRatio:0.00} hız {s.Velocity.Length():0.0} poz {s.Position.X:0},{s.Position.Y:0} rol {s.AiRole}");
            Console.WriteLine($"seed {seed}: {a[0]} kalan {A.Count(s => !Out(s))}/{A.Count}, {b[0]} kalan {B.Count(s => !Out(s))}/{B.Count}, {t:0} sn");
        }
        return 0;
    }

    public static int Main(string[] args, string root, string data, FlightSettings flight, CombatSettings combat, GalaxyDef gdef, EconomyDef eco, Func<string, ShipDesign> design)
    {
        bool duels = args.Contains("--duels");
        var sb = new StringBuilder();
        string? onlyRole = args.Contains("--role") ? args[Array.IndexOf(args, "--role") + 1] : null; // tek sınıf (kısa ölçüm)
        for (int r = 0; r < Roles.Length; r++)
        {
            if (onlyRole is not null && Roles[r] != onlyRole) continue;
            var ids = Races.Select(x => x + "_" + Roles[r]).Append(Old[r]).ToList();
            var ds = ids.Select(design).ToList();
            var wins = new float[ids.Count]; var margin = new float[ids.Count];
            if (duels)
                for (int i = 0; i < ds.Count; i++)
                    for (int j = i + 1; j < ds.Count; j++)
                        for (int rep = 0; rep < 2; rep++)
                        {
                            var (m, _) = rep == 0 ? Duel(flight, combat, gdef, eco, 42, ds[i], ds[j]) : Duel(flight, combat, gdef, eco, 43, ds[j], ds[i]);
                            if (rep == 1) m = -m;
                            margin[i] += m; margin[j] -= m;
                            if (m > 0.02f) wins[i]++; else if (m < -0.02f) wins[j]++; else { wins[i] += 0.5f; wins[j] += 0.5f; }
                        }
            sb.AppendLine($"### {Roles[r]}");
            sb.AppendLine();
            sb.AppendLine("| Gemi | Fiyat ¢ | Can | Kalkan | Hasar/sn | Son hız | İvme | Kare | Can/1000¢ | Hasar/1000¢ | Enerji ± | Boyun 1/2/3 kare % |" + (duels ? " Düello (12) |" : ""));
            sb.AppendLine("|---|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|" + (duels ? "---:|" : ""));
            for (int i = 0; i < ds.Count; i++)
            {
                var d = ds[i]; var perf = FlightPerformance.From(d.Stats, flight);
                float price = Fleet.Price(d); var nk = Neck(d);
                sb.AppendLine(string.Format(Inv, "| {0} | {1:0} | {2:0} | {3:0} | {4:0} | {5:0.0} | {6:0.0} | {7} | {8:0} | {9:0.0} | {10:+0.#;-0.#;0} | {11} |{12}",
                    ids[i], price, d.Stats.Hp, d.Stats.ShieldCapacity, d.Stats.Dps, perf.TopSpeed, perf.ForwardAccel, d.Hull.Cells,
                    (d.Stats.Hp + d.Stats.ShieldCapacity) / price * 1000, d.Stats.Dps / price * 1000, d.Stats.PowerBalance, string.Format(Inv, "{0:0}/{1:0}/{2:0}", nk.One * 100, nk.Two * 100, nk.Three * 100),
                    duels ? string.Format(Inv, " {0:0.#} ({1:+0.0;-0.0}) |", wins[i], margin[i]) : ""));
            }
            sb.AppendLine();
            Console.Error.WriteLine(Roles[r] + " bitti");
        }
        Console.WriteLine(sb);
        if (args.Contains("--write")) File.WriteAllText(args[Array.IndexOf(args, "--write") + 1], sb.ToString());
        return 0;
    }
}
