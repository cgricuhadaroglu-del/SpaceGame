using System.Numerics;
using System.Runtime.CompilerServices;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;

namespace Uzay.Sim.World;

/// <summary>
/// Kapı yerleri (v0.70; önceden yalnız çizimde, ShipView.Doors.cs içinde hesaplanıyordu ve tayfa kapısız duvardan geçebiliyordu).
/// Oda = iç hacimli parça (reaktör, ambar, köprü, yaşam odası...): koridor, kapı parçası ve dış donanım (<see cref="Interior.Mount"/>) oda değildir.
/// Odanın başka bir parçaya ya da boş zemine bakan her kenarı duvardır; geçiş yalnız kapıdan olur:
/// 1. yol kapıları: tayfa yollarının (<see cref="Interior.Report.Doors"/>) oda sınırını geçtiği kenarlar; aynı odanın aynı yüzünde
///    (aynı komşu odaya, ya da koridora bakan aynı yüzde) tek kapı kalır: oda merkezine en yakın olan;
/// 2. hiç kapısı olmayan odaya tek kapı: önce koridora/boş zemine, yoksa başka bir odaya, oda merkezine en yakın kenar.
/// Tayfa ajanları <see cref="Logistics.Path"/> ile <c>doors: true</c> yürür: duvardan geçmek son çaredir (kapalı kalmasınlar diye yasak değil, çok pahalı).
/// Görüntü (ShipView.Doors.cs) aynı listeyi çizer.
/// </summary>
public static class Doors
{
    /// <summary>Kapı: (Ax,Ay) ile (Bx,By) komşu hücrelerinin ortak kenarı. Pa oda tarafındaki parça, Pb karşı taraf (boş zemin -1).</summary>
    public readonly record struct Site(int Ax, int Ay, int Bx, int By, int Pa, int Pb)
    {
        /// <summary>Kenarın ortası (hücre koordinatı).</summary>
        public Vector2 Mid => new((Ax + Bx) / 2f + 0.5f, (Ay + By) / 2f + 0.5f);
    }

    public sealed class Map
    {
        public required Site[] Sites { get; init; }
        /// <summary>Hücre sahibi: parça indeksi, boş zemin -1, gövde dışı -2.</summary>
        public required int[,] Owner { get; init; }
        public required bool[] Room { get; init; }
        public required HashSet<long> Edges { get; init; }

        /// <summary>Komşu iki hücre arasında duvar var mı (kapısız oda kenarı)?</summary>
        public bool Wall(int ax, int ay, int bx, int by)
        {
            int oa = Owner[ax, ay], ob = Owner[bx, by];
            if (oa == ob || oa == -2 || ob == -2) return false;
            if (!(oa >= 0 && Room[oa]) && !(ob >= 0 && Room[ob])) return false;
            return !Edges.Contains(Key(ax, ay, bx, by));
        }
    }

    private static readonly ConditionalWeakTable<ShipDesign, Map> Cache = new();
    public static Map For(ShipDesign d) => Cache.GetValue(d, Compute);

    internal static long Key(int ax, int ay, int bx, int by)
    {
        long a = ax + ay * 1000L, b = bx + by * 1000L;
        return Math.Min(a, b) * 1_000_000L + Math.Max(a, b);
    }

    public static bool IsRoom(PartDef d) => !Interior.Mount(d) && !Logistics.IsCorridor(d) && !Logistics.IsDoor(d);

    private static Map Compute(ShipDesign d)
    {
        int w = d.Hull.Width, h = d.Hull.Height;
        var cost = Logistics.Costs(d);
        var owner = new int[w, h];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) owner[x, y] = cost[x, y] == -1f ? -2 : -1;
        for (int i = 0; i < d.Parts.Count; i++)
            foreach (var (x, y) in Logistics.CellsOf(d.Parts[i], w, h)) owner[x, y] = i;
        var room = d.Parts.Select(p => IsRoom(p.Def)).ToArray();
        int At(int x, int y) => x >= 0 && y >= 0 && x < w && y < h ? owner[x, y] : -2;
        bool Open(int part) => part == -1 || (part >= 0 && Logistics.IsCorridor(d.Parts[part].Def)); // koridor ya da boş zemin

        var list = new List<Site>();
        var has = new HashSet<int>();
        var edges = new HashSet<long>();
        void Add(int ax, int ay, int bx, int by)
        {
            if (!edges.Add(Key(ax, ay, bx, by))) return;
            int pa = At(ax, ay), pb = At(bx, by);
            list.Add(new Site(ax, ay, bx, by, pa, pb));
            if (pa >= 0) has.Add(pa);
            if (pb >= 0) has.Add(pb);
        }

        // 1. yol kapıları
        var best = new Dictionary<(int, int, int), (float Score, int Ax, int Ay, int Bx, int By)>();
        foreach (var (a, b) in Interior.For(d).Doors)
        {
            var m = (a + b) / 2f;
            int ax, ay, bx, by;
            if (MathF.Abs(a.X - b.X) < 0.001f) { ax = (int)a.X - 1; ay = (int)MathF.Floor(m.Y); bx = (int)a.X; by = ay; }
            else { ax = (int)MathF.Floor(m.X); ay = (int)a.Y - 1; bx = ax; by = (int)a.Y; }
            int pa = At(ax, ay), pb = At(bx, by);
            if (pa == -2 || pb == -2 || (Open(pa) && Open(pb))) continue;
            bool swap = Open(pa) || (pa >= 0 && !room[pa] && pb >= 0 && room[pb]);
            if (swap) (pa, pb) = (pb, pa);
            if (pa < 0 || !room[pa]) continue; // iki yanı da oda değil: duvar yok, kapı gerekmez
            int side = ax != bx ? (At(ax, ay) == pa ? 0 : 1) : (At(ax, ay) == pa ? 2 : 3);
            var key = (pa, Open(pb) ? -9 : pb, Open(pb) ? side : 0);
            float score = (new Vector2(m.X, m.Y) - d.Parts[pa].CellCenter).LengthSquared();
            if (!best.TryGetValue(key, out var cur) || score < cur.Score) best[key] = (score, ax, ay, bx, by);
        }
        foreach (var v in best.OrderBy(kv => kv.Key).Select(kv => kv.Value)) Add(v.Ax, v.Ay, v.Bx, v.By);

        // 2. kapısız odaya tek kapı
        for (int i = 0; i < d.Parts.Count; i++)
        {
            if (!room[i] || has.Contains(i)) continue;
            var p = d.Parts[i];
            float bestS = float.MaxValue; (int, int, int, int) pick = default; bool found = false;
            foreach (var (x, y) in Logistics.CellsOf(p, w, h))
                foreach (var (ox, oy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                {
                    int o = At(x + ox, y + oy);
                    if (o == -2 || o == i) continue;
                    if (o >= 0 && (Interior.Mount(d.Parts[o].Def) || Logistics.IsDoor(d.Parts[o].Def))) continue;
                    float score = new Vector2(x + 0.5f + ox * 0.5f - p.CX, y + 0.5f + oy * 0.5f - p.CY).LengthSquared() + (Open(o) ? 0f : 100f);
                    if (score < bestS) { bestS = score; pick = (x, y, x + ox, y + oy); found = true; }
                }
            if (found) Add(pick.Item1, pick.Item2, pick.Item3, pick.Item4);
        }
        // 3. bağlantı: kapılarla birbirine açılan ama koridora çıkmayan oda kümesi kalmasın (yoksa tayfa duvardan geçmek zorunda kalır)
        var map = new Map { Sites = Array.Empty<Site>(), Owner = owner, Room = room, Edges = edges };
        var comp = new int[w, h];
        var dirs = new[] { (1, 0), (-1, 0), (0, 1), (0, -1) };
        for (int guard = 0; guard < 64; guard++)
        {
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) comp[x, y] = -1;
            var sizes = new List<int>();
            var q = new Queue<(int, int)>();
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    if (comp[x, y] >= 0 || cost[x, y] <= 0) continue;
                    int id = sizes.Count, n = 0;
                    comp[x, y] = id; q.Enqueue((x, y));
                    while (q.Count > 0)
                    {
                        var (cx, cy) = q.Dequeue(); n++;
                        foreach (var (dx, dy) in dirs)
                        {
                            int nx = cx + dx, ny = cy + dy;
                            if (nx < 0 || ny < 0 || nx >= w || ny >= h || comp[nx, ny] >= 0 || cost[nx, ny] <= 0 || map.Wall(cx, cy, nx, ny)) continue;
                            comp[nx, ny] = id; q.Enqueue((nx, ny));
                        }
                    }
                    sizes.Add(n);
                }
            if (sizes.Count <= 1) break;
            int main = sizes.IndexOf(sizes.Max());
            float bestS = float.MaxValue; (int, int, int, int) pick = default; bool found = false;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int o = owner[x, y];
                    if (comp[x, y] < 0 || comp[x, y] == main || o < 0 || !room[o]) continue;
                    foreach (var (dx, dy) in dirs)
                    {
                        int nx = x + dx, ny = y + dy;
                        if (nx < 0 || ny < 0 || nx >= w || ny >= h || comp[nx, ny] < 0 || comp[nx, ny] == comp[x, y]) continue;
                        int on = owner[nx, ny];
                        if (on >= 0 && Logistics.IsDoor(d.Parts[on].Def)) continue;
                        float score = (comp[nx, ny] == main ? 0f : 1000f) + (Open(on) ? 0f : 100f)
                            + new Vector2(x + 0.5f + dx * 0.5f - d.Parts[o].CX, y + 0.5f + dy * 0.5f - d.Parts[o].CY).LengthSquared() + 0.001f * (y * w + x);
                        if (score < bestS) { bestS = score; pick = (x, y, nx, ny); found = true; }
                    }
                }
            if (!found) break; // kalan kümeler oda değil (zırhla çevrili boş zemin gibi)
            Add(pick.Item1, pick.Item2, pick.Item3, pick.Item4);
        }
        return new Map { Sites = list.ToArray(), Owner = owner, Room = room, Edges = edges };
    }
}
