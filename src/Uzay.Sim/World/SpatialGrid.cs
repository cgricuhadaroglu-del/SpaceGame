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
    public float MaxRadius { get; private set; }

    private static long Key(int x, int y) => ((long)x << 32) ^ (uint)y;
    private static int C(float v) => (int)MathF.Floor(v / Cell);

    public void Rebuild(IReadOnlyList<Ship> ships)
    {
        foreach (var l in _cells.Values) { l.Clear(); _pool.Push(l); }
        _cells.Clear();
        MaxRadius = 0;
        foreach (var s in ships)
        {
            if (s.Destroyed) continue;
            long k = Key(C(s.Position.X), C(s.Position.Y));
            if (!_cells.TryGetValue(k, out var l)) _cells[k] = l = _pool.Count > 0 ? _pool.Pop() : new List<Ship>(8);
            l.Add(s);
            if (s.Design.Radius > MaxRadius) MaxRadius = s.Design.Radius;
        }
    }

    /// <summary>center çevresindeki r yarıçaplı kareye değen hücrelerdeki gemileri buffer'a ekler.</summary>
    public void Query(Vector2 center, float r, List<Ship> buffer)
    {
        int x0 = C(center.X - r), x1 = C(center.X + r), y0 = C(center.Y - r), y1 = C(center.Y + r);
        for (int x = x0; x <= x1; x++)
            for (int y = y0; y <= y1; y++)
                if (_cells.TryGetValue(Key(x, y), out var l)) buffer.AddRange(l);
    }
}
