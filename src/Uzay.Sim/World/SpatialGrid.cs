using System.Numerics;
using Uzay.Sim.Flight;

namespace Uzay.Sim.World;

/// <summary>
/// Gemiler için düzgün ızgara (görev 72; motor belgesi: "kendi uzamsal ızgaramız, fizik motoru yok").
/// Her adımda iki kez yeniden kurulur (YZ öncesi, mermilerden önce), O(n). Hücre 40 birim:
/// silah menzillerinin (~120) üçte biri, en büyük gövde yarıçapından büyük. Sorgu, dairenin
/// değdiği hücrelerdeki gemileri verir (aday listesi: mesafe denetimi çağıranda).
/// </summary>
public sealed class SpatialGrid
{
    public const float Cell = 40f;
    // Faction is immutable on a ship. A homogeneous cell can be skipped by
    // that faction, but mixed cells retain every entry in spawn order.
    private sealed class Bucket : IComparable<Bucket>
    {
        public int X, Y;
        public int? SoleFaction;
        public readonly List<Ship> Ships = new(8);

        public int CompareTo(Bucket? other) =>
            other is null ? 1 : X == other.X ? Y.CompareTo(other.Y) : X.CompareTo(other.X);

        public void AddTo(List<Ship> buffer, int? ignore)
        {
            if (!ignore.HasValue || SoleFaction != ignore) buffer.AddRange(Ships);
        }
    }

    private readonly Dictionary<long, Bucket> _cells = new();
    private readonly Stack<Bucket> _pool = new();
    private readonly List<Bucket> _ordered = new();
    private int _minX, _maxX, _minY, _maxY;
    public float MaxRadius { get; private set; }

    private static long Key(int x, int y) => ((long)x << 32) ^ (uint)y;
    private static int C(float v) => (int)MathF.Floor(v / Cell);

    public void Rebuild(IReadOnlyList<Ship> ships)
    {
        _ordered.Clear();
        foreach (var l in _cells.Values) { l.Ships.Clear(); _pool.Push(l); }
        _cells.Clear();
        MaxRadius = 0;
        _minX = _minY = int.MaxValue;
        _maxX = _maxY = int.MinValue;
        for (int i = 0; i < ships.Count; i++)
        {
            var s = ships[i];
            if (s.Destroyed) continue;
            int x = C(s.Position.X), y = C(s.Position.Y);
            _minX = Math.Min(_minX, x);
            _maxX = Math.Max(_maxX, x);
            _minY = Math.Min(_minY, y);
            _maxY = Math.Max(_maxY, y);
            long k = Key(x, y);
            if (!_cells.TryGetValue(k, out var l))
            {
                _cells[k] = l = _pool.Count > 0 ? _pool.Pop() : new Bucket();
                l.X = x;
                l.Y = y;
                l.SoleFaction = s.Faction;
            }
            else if (l.SoleFaction != s.Faction) l.SoleFaction = null;
            l.Ships.Add(s);
            if (s.Design.Radius > MaxRadius) MaxRadius = s.Design.Radius;
        }
    }

    /// <summary>center çevresindeki r yarıçaplı kareye değen hücrelerdeki gemileri buffer'a ekler.</summary>
    public void Query(Vector2 center, float r, List<Ship> buffer) => Query(center, r, buffer, null);

    // Broad phase only. Callers still check each candidate in mixed cells.
    internal void Query(Vector2 center, float r, List<Ship> buffer, int? ignoreFaction)
    {
        // Attack orders span 101 × 101 cells. Skip only rows/columns known to be empty,
        // retaining x, then y, then spawn order for tied targets and projectile hits.
        int x0 = Math.Max(_minX, C(center.X - r)), x1 = Math.Min(_maxX, C(center.X + r));
        int y0 = Math.Max(_minY, C(center.Y - r)), y1 = Math.Min(_maxY, C(center.Y + r));
        if (x0 > x1 || y0 > y1) return;

        // Dense or very short queries cost fewer dictionary lookups. Large
        // sparse rectangles instead visit only occupied cells. Sort lazily
        // once per rebuild, not on every pilot's search. Signed coordinates
        // must be sorted separately, not by the packed dictionary key.
        if (((long)x1 - x0 + 1) * ((long)y1 - y0 + 1) > Math.Max(16, 2 * _cells.Count))
        {
            if (_ordered.Count == 0)
            {
                foreach (var item in _cells.Values) _ordered.Add(item);
                _ordered.Sort();
            }
            foreach (var item in _ordered)
            {
                if (item.X > x1) break;
                if (item.X >= x0 && item.Y >= y0 && item.Y <= y1) item.AddTo(buffer, ignoreFaction);
            }
            return;
        }
        for (int x = x0; x <= x1; x++)
            for (int y = y0; y <= y1; y++)
                if (_cells.TryGetValue(Key(x, y), out var l)) l.AddTo(buffer, ignoreFaction);
    }
}
