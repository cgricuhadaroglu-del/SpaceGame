using System.Numerics;
using System.Runtime.CompilerServices;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;

namespace Uzay.Sim.World;

/// <summary>
/// Gemi içi düzen (Cosmoteer mantığı, 14.12): tayfa yaşam odasında (yoksa köprüde) yaşar, işe yürüyerek gider.
/// Koridor yürüyüşü hızlandırır, parça içi yavaşlatır, kapısız zırh yolu keser (kapı parçası zırhtan geçirir).
/// Bu sınıf tasarım başına bir kez hesaplanan iç düzen raporunu verir:
/// - <see cref="Report.Response"/>: parça başına müdahale çarpanı (yaşam odasına yürüme mesafesinden; yangın, yırtılma, onarım hızı),
/// - <see cref="Report.Routes"/>: tayfanın kaynak→silah yolları (editör katmanı),
/// - <see cref="Report.Doors"/>: yolların parça sınırını geçtiği yerler (çizimde kapı).
/// </summary>
public static class Interior
{
    /// <summary>Müdahale çarpanı: yanı başında 1,3, her yürüme birimi 0,05 düşer, en az 0,5.</summary>
    public const float ResponseNear = 1.3f, ResponsePerStep = 0.05f, ResponseMin = 0.5f;
    public const int MaxRoutes = 48;

    public sealed record Route(int Gun, int Source, bool Energy, float Cost, List<Vector2> Cells);
    public sealed record Report(float[] Response, float[] HomeDistance, List<Route> Routes, List<(Vector2 A, Vector2 B)> Doors, float AvgResponse, int Homes);

    private static readonly ConditionalWeakTable<ShipDesign, Report> Cache = new();

    public static Report For(ShipDesign d) => Cache.GetValue(d, Compute);

    public static bool IsHome(PartDef d) => Logistics.IsQuarters(d) || d.Category == PartCategory.Bridge;

    /// <summary>
    /// Tayfanın evi sayılan parçalar: yaşam odası varsa odalar, yoksa köprü. Tek ranza bölmesi (v0.72, toplam yatak bir odadan az)
    /// herkesi almaz: köprü de ev sayılmaya devam eder.
    /// </summary>
    public static Func<PlacedPart, bool> HomeRule(ShipDesign d)
    {
        float berths = d.Parts.Sum(p => Logistics.QuartersCrewOf(p.Def));
        if (berths <= 0) return p => p.Def.Category == PartCategory.Bridge;
        if (berths < Logistics.QuartersCrew) return p => IsHome(p.Def);
        return p => Logistics.IsQuarters(p.Def);
    }

    public static float ResponseOf(float distance) => Math.Clamp(ResponseNear - ResponsePerStep * distance, ResponseMin, ResponseNear);

    private static Report Compute(ShipDesign d)
    {
        int w = d.Hull.Width, h = d.Hull.Height, n = d.Parts.Count;
        var parts = d.Parts;
        // yaşam odası varsa tayfa orada yaşar; yoksa köprüde
        var home = Logistics.Field(d, HomeRule(d));
        var resp = new float[n];
        var dist = new float[n];
        float sum = 0; int counted = 0;
        for (int i = 0; i < n; i++)
        {
            float best = float.PositiveInfinity;
            foreach (var (x, y) in Logistics.CellsOf(parts[i], w, h))
            {
                best = MathF.Min(best, home[x, y]);
                if (x > 0) best = MathF.Min(best, home[x - 1, y] + 0.5f);
                if (y > 0) best = MathF.Min(best, home[x, y - 1] + 0.5f);
                if (x < w - 1) best = MathF.Min(best, home[x + 1, y] + 0.5f);
                if (y < h - 1) best = MathF.Min(best, home[x, y + 1] + 0.5f);
            }
            if (float.IsInfinity(best)) best = (w + h) * Logistics.BlockedPenalty;
            dist[i] = best;
            resp[i] = ResponseOf(best);
            if (parts[i].Def.Category != PartCategory.Armor) { sum += resp[i]; counted++; }
        }

        // tayfa yolları: her beslenen silah için en yakın uygun kaynaktan yürüme yolu
        var routes = new List<Route>();
        var owner = Owners(d, w, h);
        var doors = new List<(Vector2, Vector2)>();
        var doorSeen = new HashSet<long>();
        for (int i = 0; i < n && routes.Count < MaxRoutes; i++)
        {
            var def = parts[i].Def;
            if (!Logistics.IsSupplied(def)) continue;
            bool energy = def.DamageType == DamageType.Energy;
            int src = -1; float bd = float.MaxValue;
            for (int j = 0; j < n; j++)
            {
                var q = parts[j].Def;
                bool ok = energy ? q.Category == PartCategory.Reactor : Logistics.IsAmmoSource(q);
                if (!ok) continue;
                float m = Vector2.Distance(parts[j].CellCenter, parts[i].CellCenter);
                if (m < bd) { bd = m; src = j; }
            }
            if (src < 0) continue;
            var path = Logistics.Path(d, parts[src].CellCenter, parts[i].CellCenter);
            path.Insert(0, parts[src].CellCenter);
            routes.Add(new Route(i, src, energy, Logistics.For(d).Distance[i], path));
            AddDoors(path, owner, w, h, doors, doorSeen, parts);
        }
        // yaşam odasından her silaha ve reaktöre giden yol da kapı açar (müdahale yolu)
        var homes = Enumerable.Range(0, n).Where(i => IsHome(parts[i].Def)).ToList();
        if (homes.Count > 0)
            for (int i = 0; i < n; i++)
            {
                var c = parts[i].Def.Category;
                if (!(parts[i].Def.IsGun || c == PartCategory.Reactor || c == PartCategory.Shield || c == PartCategory.Engine)) continue;
                int hm = homes.OrderBy(j => Vector2.DistanceSquared(parts[j].CellCenter, parts[i].CellCenter)).First();
                var path = Logistics.Path(d, parts[hm].CellCenter, parts[i].CellCenter);
                path.Insert(0, parts[hm].CellCenter);
                AddDoors(path, owner, w, h, doors, doorSeen, parts);
            }
        return new Report(resp, dist, routes, doors, counted == 0 ? 1f : sum / counted, homes.Count);
    }

    /// <summary>Oda sayılmayan dış donanım (kapı parçası hariç).</summary>
    public static bool Mount(PartDef d) => d.IsGun || d.Category is PartCategory.Engine or PartCategory.MiningLaser || Logistics.BlocksCrew(d);

    /// <summary>Hücre sahibi: parça indeksi, boş zemin -1, gövde dışı -2.</summary>
    private static int[,] Owners(ShipDesign d, int w, int h)
    {
        var cost = Logistics.Costs(d);
        var o = new int[w, h];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) o[x, y] = cost[x, y] == -1f ? -2 : -1;
        for (int i = 0; i < d.Parts.Count; i++)
            foreach (var (x, y) in Logistics.CellsOf(d.Parts[i], w, h)) o[x, y] = i;
        return o;
    }

    private static void AddDoors(List<Vector2> path, int[,] owner, int w, int h, List<(Vector2, Vector2)> doors, HashSet<long> seen, IReadOnlyList<PlacedPart> parts)
    {
        for (int k = 1; k < path.Count; k++)
        {
            int ax = (int)path[k - 1].X, ay = (int)path[k - 1].Y, bx = (int)path[k].X, by = (int)path[k].Y;
            if (ax < 0 || ay < 0 || bx < 0 || by < 0 || ax >= w || bx >= w || ay >= h || by >= h) continue;
            if (Math.Abs(ax - bx) + Math.Abs(ay - by) != 1) continue;
            int oa = owner[ax, ay], ob = owner[bx, by];
            if (oa == ob || oa == -2 || ob == -2 || (oa < 0 && ob < 0)) continue;
            // dış donanım (silah, motor, zırh) odası değildir: tayfa onu yanındaki odadan çalıştırır, kapı çizilmez
            if (oa >= 0 && Mount(parts[oa].Def) || ob >= 0 && Mount(parts[ob].Def)) continue;
            long key = Math.Min(ax + ay * 1000L, bx + by * 1000L) * 1_000_000L + Math.Max(ax + ay * 1000L, bx + by * 1000L);
            if (!seen.Add(key)) continue;
            // paylaşılan kenarın ortasında 0,6 hücrelik kapı
            if (ax != bx)
            {
                float ex = MathF.Max(ax, bx);
                doors.Add((new Vector2(ex, ay + 0.2f), new Vector2(ex, ay + 0.8f)));
            }
            else
            {
                float ey = MathF.Max(ay, by);
                doors.Add((new Vector2(ax + 0.2f, ey), new Vector2(ax + 0.8f, ey)));
            }
        }
    }

    /// <summary>
    /// Kapı aç (editör yardımcısı): zırh silahın enerji/mermi yolunu kesiyorsa zırhtan geçit açar.
    /// Kesilen her silah için kaynaktan silaha, zırh hücresi pahalı (3) gövde dışı geçilmez yol aranır; yoldaki zırh hücreleri kapı olur.
    /// Önceki geçitler sonrakiler için ucuzdur (kapılar paylaşılır). Geniş zırh bölünür: yoldaki hücre kapı, kalanı düz zırh.
    /// Döner: yeni parça listesi ve açılan kapı sayısı.
    /// </summary>
    public static (List<PartPlacement> Parts, int Doors) OpenDoors(Blueprint bp, GameCatalog cat, BuildSettings? settings = null, int maxDoors = 24)
    {
        var parts = bp.Parts.ToList();
        if (!cat.Parts.ContainsKey("door")) return (parts, 0);
        var d = ShipBuilder.Build(bp, cat, settings).Design;
        if (d is null || Logistics.For(d).Blocked == 0) return (parts, 0);
        int w = d.Hull.Width, h = d.Hull.Height;
        var cost = (float[,])Logistics.Costs(d).Clone();
        var doorCells = new HashSet<(int, int)>();
        var lg = Logistics.For(d);
        for (int g = 0; g < d.Parts.Count && doorCells.Count < maxDoors; g++)
        {
            var gp = d.Parts[g];
            if (!Logistics.IsSupplied(gp.Def)) continue;
            if (lg.Distance[g] < (w + h) * Logistics.BlockedPenalty - 0.01f) continue; // kesik değil
            bool en = gp.Def.DamageType == DamageType.Energy;
            // çok kaynaklı Dijkstra (zırh 3, dış geçilmez)
            var dist = new float[w, h]; var prev = new int[w, h];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { dist[x, y] = float.PositiveInfinity; prev[x, y] = -1; }
            var pq = new PriorityQueue<(int, int), float>();
            foreach (var sp in d.Parts.Where(p => en ? p.Def.Category == PartCategory.Reactor : Logistics.IsAmmoSource(p.Def)))
                foreach (var (x, y) in Logistics.CellsOf(sp, w, h)) { dist[x, y] = 0; pq.Enqueue((x, y), 0); }
            var targets = Logistics.CellsOf(gp, w, h).ToHashSet();
            (int, int)? hit = null;
            while (pq.TryDequeue(out var c, out var dc))
            {
                if (dc > dist[c.Item1, c.Item2]) continue;
                if (targets.Contains(c)) { hit = c; break; }
                foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    int nx = c.Item1 + dx, ny = c.Item2 + dy;
                    if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                    float cc = cost[nx, ny];
                    if (cc == -1f) continue;
                    float step = cc == Logistics.Blocked ? 3f : cc;
                    if (dc + step < dist[nx, ny]) { dist[nx, ny] = dc + step; prev[nx, ny] = c.Item1 + c.Item2 * w; pq.Enqueue((nx, ny), dc + step); }
                }
            }
            if (hit is not { } t) continue;
            int cx = t.Item1, cy = t.Item2;
            while (prev[cx, cy] >= 0)
            {
                if (cost[cx, cy] == Logistics.Blocked) { doorCells.Add((cx, cy)); cost[cx, cy] = Logistics.DoorCost; }
                int pv = prev[cx, cy]; cx = pv % w; cy = pv / w;
            }
        }
        if (doorCells.Count == 0) return (parts, 0);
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
            foreach (var (x, y) in cells) result.Add(new PartPlacement(doorCells.Contains((x, y)) ? "door" : "armor_plate", x + 0.5f, y + 0.5f));
        }
        return (result, doorCells.Count);
    }
}
