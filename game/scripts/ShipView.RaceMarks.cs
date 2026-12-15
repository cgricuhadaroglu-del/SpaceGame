using Godot;
using System.Collections.Generic;
using Uzay.Sim.Ships;

namespace Uzay.Game;

/// <summary>
/// Irk gemilerinin gövde üstü işaretleri (v0.57). Kül: kor çatlakları. Gövde kabuğunu boydan boya yaran, içinden kor ışığı sızan
/// kırık çizgiler; kıymık gövdenin "soğumuş kül, içi hâlâ yanıyor" okumasını verir. Çatlak yolu tasarımdan türetilir (kimlikten
/// tohumlanır, her çizimde aynı), yalnız dolu karelerden geçer, kopan karede çizilmez.
/// </summary>
public partial class ShipView
{
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<ShipDesign, List<Vector2[]>> CrackCache = new();

    private static List<Vector2[]> CracksOf(ShipDesign d)
    {
        var hull = d.Hull;
        int seed = 23; foreach (char c in d.Blueprint.Id) seed = unchecked(seed * 31 + c);
        var rng = new RandomNumberGenerator { Seed = (ulong)(seed & 0x7fffffff) + 5 };
        var list = new List<Vector2[]>();
        var filled = new List<(int x, int y)>();
        for (int y = 0; y < hull.Height; y++) for (int x = 0; x < hull.Width; x++) if (hull.IsCell(x, y)) filled.Add((x, y));
        if (filled.Count == 0) return list;
        int n = Mathf.Clamp(filled.Count / 16, 2, 26);
        float cy = hull.Height / 2f;
        for (int i = 0; i < n; i++)
        {
            var (x, y) = filled[(int)(rng.Randi() % (uint)filled.Count)];
            // çatlak kanat süpürmesini izler: kıça ve dışa doğru çapraz yürür, ara sıra yön kırar
            int sy = y + 0.5f < cy ? -1 : 1;
            int len = 3 + (int)(rng.Randi() % 5);
            var pts = new List<Vector2> { new(x + rng.RandfRange(0.25f, 0.75f), y + rng.RandfRange(0.25f, 0.75f)) };
            for (int k = 0; k < len; k++)
            {
                uint r = rng.Randi() % 6;
                int dx = r < 4 ? -1 : 0, dy = r is 0 or 1 or 4 ? sy : r == 5 ? -sy : 0;
                if (dx == 0 && dy == 0) dx = -1;
                if (!hull.IsCell(x + dx, y + dy)) { if (hull.IsCell(x + dx, y)) dy = 0; else if (hull.IsCell(x, y + dy)) dx = 0; else break; }
                x += dx; y += dy;
                pts.Add(new Vector2(x + rng.RandfRange(0.2f, 0.8f), y + rng.RandfRange(0.2f, 0.8f)));
            }
            if (pts.Count >= 3) list.Add(pts.ToArray());
        }
        return list;
    }

    private void DrawEmberCracks(ShipDesign design)
    {
        var cracks = CrackCache.GetValue(design, CracksOf);
        var origin = CellRect(design, 0, 0, 1, 1).Position;
        var glow = new Color(1f, 0.32f, 0.1f, 0.2f);
        var mid = new Color(1f, 0.45f, 0.14f, 0.75f);
        var core = new Color(1f, 0.86f, 0.5f, 0.95f);
        var cells = Ship?.Cells;
        foreach (var c in cracks)
        {
            var px = new Vector2[c.Length];
            bool alive = true;
            for (int i = 0; i < c.Length; i++)
            {
                px[i] = origin + c[i] * U;
                if (cells is not null && !cells.IsAlive((int)c[i].X, (int)c[i].Y)) alive = false;
            }
            if (!alive) continue;
            DrawPolyline(px, glow, U * 0.34f, true);
            DrawPolyline(px, mid, U * 0.12f, true);
            DrawPolyline(px, core, U * 0.045f, true);
            DrawCircle(px[0], U * 0.1f, mid);
        }
    }
}
