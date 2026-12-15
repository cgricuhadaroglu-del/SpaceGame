using System.Numerics;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;

namespace Uzay.Sim.World;

/// <summary>
/// İç düzeni tamamlama (14.12, docs/ic-duzen.md "bilinen eksikler": hazır gemilerin çoğunda koridor ve yaşam odası yoktu).
/// Var olan parçalara dokunmaz, yalnız BOŞ gövde hücrelerine ekler:
/// 1. Yaşam odası: boş 2×2 yer varsa köprüye en yakın yere (büyük gövdede ikinci/üçüncü oda silahlara en uzak kalan bölgeye).
/// 2. Koridor: yaşam odasından (yoksa köprüden) her silaha, reaktöre, kalkana, motora ve ikmal kaynağına giden en kısa yürüyüş
///    yolunun boş hücreleri koridor olur (yollar paylaşılır; koridor ucuz olduğu için sonraki yollar öncekini izler).
/// 3. Kapı: zırhın kestiği silaha geçit (Interior.OpenDoors).
/// Küçük gövde kuralı (v0.72): 30 kareden küçük gövdede 2×2 oda yerine ranza bölmesi (<see cref="Bunk"/>, 1×2, 3 tayfa) aranır,
/// koridor tavanı karenin altıda biridir. Tayfasız gövdede (dron, kule, yuva, Örgü) oda yok, koridor "bakım yolu" olarak çekilir.
/// Güç yetmiyorsa oda eklenmez. Denetim raporu <see cref="Audit"/>: testler ve Uzay.Balance --fit-interiors bunu kullanır.
/// </summary>
public static class InteriorFit
{
    public const string Corridor = "corridor", Quarters = "quarters", Bunk = "bunk";
    /// <summary>Gövde hücresine göre istenen yaşam odası: küçük gövdede 1 ranza bölmesi (yer varsa), 30+ hücrede 1 oda, 110+ hücrede 2, 260+ hücrede 3.</summary>
    public static int WantedQuarters(HullDef hull) => hull.Cells >= 260 ? 3 : hull.Cells >= 110 ? 2 : hull.Cells >= MinBunkCells ? 1 : 0;
    /// <summary>Bundan küçük gövdede (avcı, keşifçi) 2×2 oda yerine 1×2 ranza bölmesi aranır.</summary>
    public const int MinQuartersCells = 30;
    /// <summary>Bundan küçük gövdede (dron boyu) tayfa köprüde yaşar; ranza da aranmaz.</summary>
    public const int MinBunkCells = 10;
    public static bool Small(HullDef hull) => hull.Cells < MinQuartersCells;
    /// <summary>Koridor tavanı: gövde hücresinin dörtte biri (gemi koridordan ibaret olmasın); küçük gövdede altıda biri.</summary>
    public static int CorridorCap(HullDef hull) => Small(hull) ? Math.Max(1, hull.Cells / 6) : Math.Max(2, hull.Cells / 4);

    /// <summary>Tayfasız tasarım (robot Sayıcılar, dron, kule, yuva): yaşam odası aranmaz.</summary>
    public static bool Crewless(Blueprint bp) =>
        bp.Id.StartsWith("orgu_") || bp.Id is "drone_fighter" or "defense_tower" or "pirate_nest";

    public sealed record Report(string Id, int Cells, int Free, int Quarters, int Corridors, int Guns, int Blocked, int Unreached, float Supply, float Response, float FarthestGun, bool HasRoom);

    private static bool[,] FreeCells(ShipDesign d)
    {
        int w = d.Hull.Width, h = d.Hull.Height;
        var cost = Logistics.Costs(d);
        var free = new bool[w, h];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) free[x, y] = cost[x, y] == Logistics.FreeCost && d.Hull.IsMountCell(x, y);
        foreach (var p in d.Parts) foreach (var (x, y) in Logistics.CellsOf(p, w, h)) free[x, y] = false;
        return free;
    }

    private static IEnumerable<(int x, int y)> Blocks(bool[,] free)
    {
        int w = free.GetLength(0), h = free.GetLength(1);
        for (int y = 0; y + 1 < h; y++) for (int x = 0; x + 1 < w; x++)
            if (free[x, y] && free[x + 1, y] && free[x, y + 1] && free[x + 1, y + 1]) yield return (x, y);
    }

    /// <summary>Boş 1×2 yerler (küçük gövdede ranza): (sol üst kare, dönüş). Dönüş 0 = dikey (1 en, 2 boy), 90 = yatay.</summary>
    private static IEnumerable<(int x, int y, int rot)> Pairs(bool[,] free)
    {
        int w = free.GetLength(0), h = free.GetLength(1);
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++)
        {
            if (!free[x, y]) continue;
            if (y + 1 < h && free[x, y + 1]) yield return (x, y, 0);
            if (x + 1 < w && free[x + 1, y]) yield return (x, y, 90);
        }
    }

    /// <summary>Tayfanın ulaşması gereken parça: silah, reaktör, kalkan, motor, ikmal kaynağı.</summary>
    public static bool Station(PartDef d) =>
        d.IsGun || d.Category is PartCategory.Reactor or PartCategory.Shield or PartCategory.Engine or PartCategory.Bridge || Logistics.IsAmmoSource(d);

    public static Report Audit(Blueprint bp, GameCatalog cat)
    {
        var d = ShipBuilder.Build(bp, cat).Design!;
        var lg = Logistics.For(d);
        var it = Interior.For(d);
        int w = d.Hull.Width, h = d.Hull.Height;
        float limit = (w + h) * Logistics.BlockedPenalty - 0.01f;
        int guns = 0, unreached = 0; float far = 0;
        for (int i = 0; i < d.Parts.Count; i++)
        {
            if (!Station(d.Parts[i].Def)) continue;
            if (d.Parts[i].Def.IsGun) { guns++; far = MathF.Max(far, it.HomeDistance[i]); }
            if (it.HomeDistance[i] >= limit) unreached++;
        }
        var free = FreeCells(d);
        int nfree = 0; foreach (bool f in free) if (f) nfree++;
        return new Report(bp.Id, d.Hull.Cells, nfree, lg.Quarters, lg.Corridors, guns, lg.Blocked, unreached, lg.Factor, it.AvgResponse, far, Small(d.Hull) ? Pairs(free).Any() : Blocks(free).Any());
    }

    /// <summary>İç düzeni tamamlar. Döner: yeni parça listesi, eklenen oda/koridor/kapı sayısı.</summary>
    public static (List<PartPlacement> Parts, int Quarters, int Corridors, int Doors) Furnish(Blueprint bp, GameCatalog cat, BuildSettings? settings = null)
    {
        var parts = bp.Parts.ToList();
        var first = ShipBuilder.Build(bp, cat, settings);
        if (first.Design is not { } d || !cat.Parts.ContainsKey(Corridor) || !cat.Parts.ContainsKey(Quarters)) return (parts, 0, 0, 0);
        int issues = first.Issues.Count;
        int addedQ = 0, addedC = 0;
        bool Try(PartPlacement pl)
        {
            parts.Add(pl);
            var r = ShipBuilder.Build(bp with { Parts = parts }, cat, settings);
            if (r.Design is { } nd && r.Issues.Count <= issues && nd.Parts.Count == parts.Count) { d = nd; return true; }
            parts.RemoveAt(parts.Count - 1);
            return false;
        }

        // 1. yaşam odaları
        if (!Crewless(bp))
        {
            int want = WantedQuarters(d.Hull) - d.Parts.Count(p => Logistics.IsQuarters(p.Def));
            for (int q = 0; q < want; q++)
            {
                var free = FreeCells(d);
                var homes = d.Parts.Where(p => Logistics.IsQuarters(p.Def)).ToList();
                var bridge = d.Parts.FirstOrDefault(p => p.Def.Category == PartCategory.Bridge);
                var guns = d.Parts.Where(p => Station(p.Def)).ToList();
                bool small = Small(d.Hull);
                if (small && !cat.Parts.ContainsKey(Bunk)) break;
                (int x, int y, int rot)? best = null; float bestScore = float.MaxValue;
                var spots = small ? Pairs(free) : Blocks(free).Select(b => (b.x, b.y, rot: -1));
                // sıkışık orta gövde (2×2 boş yer yok, hiç oda yok): hiç yoktan bir ranza bölmesi
                if (!small && homes.Count == 0 && cat.Parts.ContainsKey(Bunk) && !spots.Any()) spots = Pairs(free);
                foreach (var (x, y, rot) in spots)
                {
                    var c = rot < 0 ? new Vector2(x + 1f, y + 1f) : rot == 0 ? new Vector2(x + 0.5f, y + 1f) : new Vector2(x + 1f, y + 0.5f);
                    // oda, en uzak istasyona yürüyüşü en çok kısaltan yere: en kötü mesafeyi küçült (eşitlikte köprüye yakın)
                    float score = 0;
                    foreach (var g in guns)
                    {
                        float near = Vector2.Distance(c, g.CellCenter);
                        if (homes.Count > 0) near = MathF.Min(near, homes.Min(hm => Vector2.Distance(hm.CellCenter, g.CellCenter)));
                        score = MathF.Max(score, near);
                    }
                    score += bridge is null ? 0 : 0.02f * Vector2.Distance(c, bridge.CellCenter);
                    if (score < bestScore) { bestScore = score; best = (x, y, rot); }
                }
                if (best is not { } b) break;
                var pl = b.rot < 0 ? new PartPlacement(Quarters, b.x + 1f, b.y + 1f)
                    : b.rot == 0 ? new PartPlacement(Bunk, b.x + 0.5f, b.y + 1f) : new PartPlacement(Bunk, b.x + 1f, b.y + 0.5f, 90);
                var prevD = d; float resp0 = Interior.For(d).AvgResponse;
                if (!Try(pl)) break;
                // ranza evi köprüden uzağa taşıyıp müdahaleyi düşürüyorsa konmaz (tayfa köprüde yaşamaya devam eder)
                if (pl.Part == Bunk && Interior.For(d).AvgResponse < resp0 - 0.005f) { parts.RemoveAt(parts.Count - 1); d = prevD; break; }
                addedQ++;
            }
        }

        // 2. kapılar: önce kaynağı kesilen silahlar, sonra evinden (yaşam odası/köprü) zırhla ayrılmış istasyonlar
        var (withDoors, doors) = Interior.OpenDoors(bp with { Parts = parts }, cat, settings);
        if (doors > 0) parts = withDoors;
        doors += HomeDoors(bp, cat, settings, ref parts);
        if (doors > 0 && ShipBuilder.Build(bp with { Parts = parts }, cat, settings) is { Design: { } dd } rr) { d = dd; issues = Math.Max(issues, rr.Issues.Count); }

        // 3. koridorlar: evden her istasyona en kısa yol; boş hücreler koridor olur (kapılardan geçer)
        int cap = CorridorCap(d.Hull) - d.Parts.Count(p => Logistics.IsCorridor(p.Def));
        {
            int w = d.Hull.Width, h = d.Hull.Height;
            var free = FreeCells(d);
            var cost = (float[,])Logistics.Costs(d).Clone();
            var homeCells = d.Parts.Where(Interior.HomeRule(d))
                .SelectMany(p => Logistics.CellsOf(p, w, h)).ToList();
            var chosen = new HashSet<(int, int)>();
            // uzak istasyon önce: ana omurga önce çizilir, yakınlar ona bağlanır
            var targets = d.Parts.Where(p => Station(p.Def))
                .OrderByDescending(p => homeCells.Count == 0 ? 0 : homeCells.Min(c => MathF.Abs(c.Item1 + 0.5f - p.CellCenter.X) + MathF.Abs(c.Item2 + 0.5f - p.CellCenter.Y))).ToList();
            foreach (var t in targets)
            {
                if (homeCells.Count == 0) break;
                var dist = new float[w, h]; var prev = new int[w, h];
                for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { dist[x, y] = float.PositiveInfinity; prev[x, y] = -1; }
                var pq = new PriorityQueue<(int, int), float>();
                foreach (var c in homeCells) { dist[c.Item1, c.Item2] = 0; pq.Enqueue(c, 0); }
                var goal = Logistics.CellsOf(t, w, h).ToHashSet();
                (int, int)? hit = null;
                while (pq.TryDequeue(out var c, out var dc))
                {
                    if (dc > dist[c.Item1, c.Item2]) continue;
                    if (goal.Contains(c)) { hit = c; break; }
                    foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    {
                        int nx = c.Item1 + dx, ny = c.Item2 + dy;
                        if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                        float cc = cost[nx, ny];
                        if (cc < 0 && !goal.Contains((nx, ny))) continue; // gövde dışı ve zırh: geçilmez (hedefin kendisi hariç)
                        // boş hücre (koridor adayı) ve koridor ucuz; parça içinden geçmek pahalı (yol boşlukları izlesin)
                        float step = chosen.Contains((nx, ny)) || cc == Logistics.CorridorCost ? 0.4f : free[nx, ny] ? 0.6f : cc < 0 ? 1f : 2.4f;
                        if (dc + step < dist[nx, ny]) { dist[nx, ny] = dc + step; prev[nx, ny] = c.Item1 + c.Item2 * w; pq.Enqueue((nx, ny), dc + step); }
                    }
                }
                if (hit is not { } e) continue;
                int cx = e.Item1, cy = e.Item2;
                while (prev[cx, cy] >= 0)
                {
                    if (free[cx, cy]) chosen.Add((cx, cy));
                    int pv = prev[cx, cy]; cx = pv % w; cy = pv / w;
                }
            }
            // omurgaya yakın olanlar önce (tavan dolarsa uçlar kalır)
            foreach (var (x, y) in chosen.OrderBy(c => homeCells.Min(hc => Math.Abs(hc.Item1 - c.Item1) + Math.Abs(hc.Item2 - c.Item2))))
            {
                if (addedC >= cap) break;
                if (Try(new PartPlacement(Corridor, x + 0.5f, y + 0.5f))) addedC++;
            }
        }

        return (parts, addedQ, addedC, doors);
    }

    /// <summary>Ev (yaşam odası, yoksa köprü) ile istasyon arasını zırh kesiyorsa en kısa geçidi kapı yapar. Döner: açılan kapı.</summary>
    private static int HomeDoors(Blueprint bp, GameCatalog cat, BuildSettings? settings, ref List<PartPlacement> parts)
    {
        if (!cat.Parts.ContainsKey("door") || ShipBuilder.Build(bp with { Parts = parts }, cat, settings).Design is not { } d) return 0;
        int w = d.Hull.Width, h = d.Hull.Height;
        var it = Interior.For(d);
        float limit = (w + h) * Logistics.BlockedPenalty - 0.01f;
        var cost = (float[,])Logistics.Costs(d).Clone();
        var homeCells = d.Parts.Where(Interior.HomeRule(d)).SelectMany(p => Logistics.CellsOf(p, w, h)).ToList();
        var doorCells = new HashSet<(int, int)>();
        for (int i = 0; i < d.Parts.Count && homeCells.Count > 0 && doorCells.Count < 12; i++)
        {
            if (!Station(d.Parts[i].Def) || it.HomeDistance[i] < limit) continue;
            var dist = new float[w, h]; var prev = new int[w, h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { dist[x, y] = float.PositiveInfinity; prev[x, y] = -1; }
            var pq = new PriorityQueue<(int, int), float>();
            foreach (var c in homeCells) { dist[c.Item1, c.Item2] = 0; pq.Enqueue(c, 0); }
            var goal = Logistics.CellsOf(d.Parts[i], w, h).ToHashSet();
            (int, int)? hit = null;
            while (pq.TryDequeue(out var c, out var dc))
            {
                if (dc > dist[c.Item1, c.Item2]) continue;
                if (goal.Contains(c)) { hit = c; break; }
                foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    int nx = c.Item1 + dx, ny = c.Item2 + dy;
                    if (nx < 0 || ny < 0 || nx >= w || ny >= h || cost[nx, ny] == -1f) continue;
                    float step = cost[nx, ny] == Logistics.Blocked ? 3f : cost[nx, ny];
                    if (dc + step < dist[nx, ny]) { dist[nx, ny] = dc + step; prev[nx, ny] = c.Item1 + c.Item2 * w; pq.Enqueue((nx, ny), dc + step); }
                }
            }
            if (hit is not { } e) continue;
            int cx = e.Item1, cy = e.Item2;
            while (prev[cx, cy] >= 0)
            {
                if (cost[cx, cy] == Logistics.Blocked && !goal.Contains((cx, cy))) { doorCells.Add((cx, cy)); cost[cx, cy] = Logistics.DoorCost; }
                int pv = prev[cx, cy]; cx = pv % w; cy = pv / w;
            }
        }
        if (doorCells.Count == 0) return 0;
        var result = new List<PartPlacement>();
        foreach (var pl in parts)
        {
            if (!cat.Parts.TryGetValue(pl.Part, out var def) || !Logistics.BlocksCrew(def)) { result.Add(pl); continue; }
            var (pw, ph) = PlacedPart.Footprint(def, pl.Rot);
            var rect = RectF.FromCenter(new Vector2(pl.X, pl.Y), pw, ph);
            var cells = new List<(int, int)>();
            for (int y = 0; y < (int)MathF.Round(ph); y++) for (int x = 0; x < (int)MathF.Round(pw); x++)
                cells.Add(((int)MathF.Floor(rect.X + x + 0.01f), (int)MathF.Floor(rect.Y + y + 0.01f)));
            if (!cells.Any(doorCells.Contains)) { result.Add(pl); continue; }
            // 1×1 zırh kendi türünde kalır; geniş zırh bölünür (yoldaki hücre kapı, kalanı düz zırh)
            foreach (var (x, y) in cells) result.Add(new PartPlacement(doorCells.Contains((x, y)) ? "door" : cells.Count == 1 ? pl.Part : "armor_plate", x + 0.5f, y + 0.5f));
        }
        parts = result;
        return doorCells.Count;
    }
}
