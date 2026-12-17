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
    private readonly Dictionary<long, List<Ship>> _cells = new();
    private readonly Stack<List<Ship>> _pool = new();
    private int _minX, _maxX, _minY, _maxY;
    public float MaxRadius { get; private set; }

    private static long Key(int x, int y) => ((long)x << 32) ^ (uint)y;
    private static int C(float v) => (int)MathF.Floor(v / Cell);

    public void Rebuild(IReadOnlyList<Ship> ships)
    {
        foreach (var l in _cells.Values) { l.Clear(); _pool.Push(l); }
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
            if (!_cells.TryGetValue(k, out var l)) _cells[k] = l = _pool.Count > 0 ? _pool.Pop() : new List<Ship>(8);
            l.Add(s);
            if (s.Design.Radius > MaxRadius) MaxRadius = s.Design.Radius;
        }
    }

    /// <summary>center çevresindeki r yarıçaplı kareye değen hücrelerdeki gemileri buffer'a ekler.</summary>
    public void Query(Vector2 center, float r, List<Ship> buffer)
    {
        // Attack orders span 101 × 101 cells. Skip only rows/columns known to be empty,
        // retaining x, then y, then spawn order for tied targets and projectile hits.
        int x0 = Math.Max(_minX, C(center.X - r)), x1 = Math.Min(_maxX, C(center.X + r));
        int y0 = Math.Max(_minY, C(center.Y - r)), y1 = Math.Min(_maxY, C(center.Y + r));
        if (y0 > y1) return;
        for (int x = x0; x <= x1; x++)
            for (int y = y0; y <= y1; y++)
                if (_cells.TryGetValue(Key(x, y), out var l)) buffer.AddRange(l);
    }
}
