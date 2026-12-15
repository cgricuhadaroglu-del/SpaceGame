using System.Collections.Generic;
using Godot;
using Uzay.Sim.Combat;
using Uzay.Sim.Ships;

namespace Uzay.Game;

/// <summary>
/// Kare kare savaş hasarının görüntüsü (15.12): kopan kare gövdeden oyulur, kırık kenar yırtık levha ve kor çizgisiyle çizilir,
/// ağır hasarlı kare islenir ve çatlar. Gövde resmi yeniden çizilmez; var olan resim kare kare kesilerek kullanılır.
/// </summary>
public partial class ShipView
{
    private readonly List<(Vector2 Mid, Vector2 Out, uint Seed)> _torn = new();

    /// <summary>Parça yok ve altındaki karelerin çoğu kopmuş: artık çizilmez (enkazla gitti).</summary>
    private bool Gone(ShipDesign design, int i)
    {
        if (Ship?.Cells is not { } hc || Ship.IsPartAlive(i)) return false;
        var pc = hc.D.PartCells[i];
        if (pc.Length == 0) return false;
        int dead = 0;
        foreach (int c in pc) if (hc.Hp[c] <= 0) dead++;
        return dead * 2 >= pc.Length;
    }

    private bool HasLostCells => Ship?.Cells is { } hc && hc.Alive < hc.D.Count;

    private static uint Mix(uint x) { x ^= x >> 15; x *= 0x2c1b3c6du; x ^= x >> 12; x *= 0x297a2d39u; x ^= x >> 15; return x; }
    private static float R01(uint seed, int k) => (Mix(seed ^ (uint)(k * 0x9E3779B9u)) & 0xffff) / 65535f;

    /// <summary>
    /// Gövde resmini kare kare çizer: kopmuş karelerin yeri boş kalır. Gövde dışı ızgara gözleri (yuvarlak burun, kenar payı)
    /// komşusunda sağlam kare varsa çizilir.
    /// </summary>
    internal static void DrawHullCarved(CanvasItem t, ShipDesign design, Texture2D tex, Color mod, System.Func<int, int, bool> alive)
    {
        var hull = design.Hull;
        var full = HullRect(design).Grow(ShipArt.PadPx);
        var scale = tex.GetSize() / full.Size;
        for (int y = 0; y < hull.Height; y++)
            for (int x = 0; x < hull.Width; x++)
            {
                bool isHull = y < hull.Layout.Length && x < hull.Layout[y].Length && hull.Layout[y][x] != '.';
                if (isHull) { if (!alive(x, y)) continue; }
                else
                {
                    bool any = false, live = false;
                    for (int oy = -1; oy <= 1 && !live; oy++)
                        for (int ox = -1; ox <= 1; ox++)
                        {
                            int nx = x + ox, ny = y + oy;
                            if (ny < 0 || ny >= hull.Layout.Length || nx < 0 || nx >= hull.Layout[ny].Length || hull.Layout[ny][nx] == '.') continue;
                            any = true;
                            if (alive(nx, ny)) { live = true; break; }
                        }
                    if (any && !live) continue;
                }
                var r = CellRect(design, x, y, 1, 1);
                // kenar gözleri resmin payını da alır
                float l = x == 0 ? full.Position.X : r.Position.X, tp = y == 0 ? full.Position.Y : r.Position.Y;
                float rr = x == hull.Width - 1 ? full.End.X : r.End.X, bt = y == hull.Height - 1 ? full.End.Y : r.End.Y;
                var dst = new Rect2(l, tp, rr - l, bt - tp);
                var src = new Rect2((dst.Position - full.Position) * scale, dst.Size * scale);
                t.DrawTextureRectRegion(tex, dst, src, mod);
            }
    }

    /// <summary>Kırık kenarlar ve hasarlı kareler (önbellekli katmanda; kare durumu değişince yeniden çizilir).</summary>
    private void DrawCellDamage(ShipDesign design)
    {
        _torn.Clear();
        if (Ship?.Cells is not { } hc) return;
        var d = hc.D;
        var soot = new Color(0.03f, 0.025f, 0.025f);
        var metal = new Color(0.46f, 0.44f, 0.42f);
        var ember = new Color(1f, 0.5f, 0.14f);
        for (int y = 0; y < d.H; y++)
            for (int x = 0; x < d.W; x++)
            {
                int i = y * d.W + x;
                if (!d.Hull[i]) continue;
                uint seed = Mix((uint)(i * 2654435761u) ^ (uint)Ship.Id * 40503u);
                var r = CellRect(design, x, y, 1, 1);
                var c = r.GetCenter();
                int st = hc.State(i);
                if (st == 1)
                {
                    // ağır hasarlı kare: is lekesi ve iki çatlak
                    Glow.Disc(this, c + new Vector2(R01(seed, 1) - 0.5f, R01(seed, 2) - 0.5f) * U * 0.4f, U * 0.75f, new Color(soot, 0.55f));
                    for (int k = 0; k < 2; k++)
                    {
                        var a = c + new Vector2(R01(seed, 10 + k) - 0.5f, R01(seed, 20 + k) - 0.5f) * U * 0.9f;
                        var m = c + new Vector2(R01(seed, 30 + k) - 0.5f, R01(seed, 40 + k) - 0.5f) * U * 0.4f;
                        var b = c + new Vector2(R01(seed, 50 + k) - 0.5f, R01(seed, 60 + k) - 0.5f) * U * 0.9f;
                        DrawPolyline(new[] { a, m, b }, new Color(soot, 0.85f), 1.2f, true);
                    }
                    continue;
                }
                if (st != 0) continue;
                // kopmuş kare: sağlam komşuya bakan her kenarda yırtık levha
                for (int s = 0; s < 4; s++)
                {
                    int nx = x + (s == 1 ? 1 : s == 3 ? -1 : 0), ny = y + (s == 2 ? 1 : s == 0 ? -1 : 0);
                    if (!hc.IsAlive(nx, ny)) continue;
                    // kenar: a → b, "into" kopmuş karenin içine bakar
                    Vector2 a, b, into;
                    switch (s)
                    {
                        case 0: a = r.Position; b = r.Position + new Vector2(U, 0); into = Vector2.Down; break;
                        case 1: a = r.Position + new Vector2(U, 0); b = r.End; into = Vector2.Left; break;
                        case 2: a = r.End; b = r.Position + new Vector2(0, U); into = Vector2.Up; break;
                        default: a = r.Position + new Vector2(0, U); b = r.Position; into = Vector2.Right; break;
                    }
                    uint es = Mix(seed ^ (uint)(s * 7919));
                    // is bandı sağlam komşunun kenarında
                    DrawLine(a - into * 2f, b - into * 2f, new Color(soot, 0.6f), 4.5f);
                    // yırtık dişler: düzensiz üçgen levha dilleri
                    int teeth = 3 + (int)(R01(es, 1) * 2);
                    var pts = new List<Vector2> { a - into * 0.8f };
                    for (int k = 0; k < teeth; k++)
                    {
                        float f0 = (k + 0.15f + 0.3f * R01(es, 10 + k)) / teeth, f1 = (k + 0.75f + 0.2f * R01(es, 20 + k)) / teeth;
                        float len = U * (0.1f + 0.3f * R01(es, 30 + k));
                        pts.Add(a.Lerp(b, f0) + into * len);
                        pts.Add(a.Lerp(b, Mathf.Min(f1, 1f)) + into * U * 0.03f);
                    }
                    pts.Add(b - into * 0.8f);
                    var poly = pts.ToArray();
                    if (Geometry2D.TriangulatePolygon(poly).Length >= 3) DrawColoredPolygon(poly, metal.Darkened(0.25f + 0.3f * R01(es, 2)));
                    var line = new Vector2[poly.Length];
                    poly.CopyTo(line, 0);
                    DrawPolyline(line, new Color(0.06f, 0.05f, 0.05f, 0.95f), 1.3f, true);
                    DrawLine(a + into * 0.5f, b + into * 0.5f, new Color(ember, 0.55f), 1f, true);
                    _torn.Add(((a + b) / 2f, into, es));
                }
            }
    }

    /// <summary>Canlı katman: kırık kenarlarda titreyen kor ve arada bir sıçrayan kıvılcım.</summary>
    private void DrawCellEmbers()
    {
        if (_torn.Count == 0) return;
        float t = Time.GetTicksMsec() / 1000f;
        int step = Mathf.Max(1, _torn.Count / 28); // büyük yarada her kenar değil, seyrek
        for (int k = 0; k < _torn.Count; k += step)
        {
            var (mid, into, seed) = _torn[k];
            float ph = R01(seed, 5) * 20f;
            float g = 0.35f + 0.3f * Mathf.Sin(t * (2.2f + R01(seed, 6) * 2f) + ph) + 0.15f * Mathf.Sin(t * 9.1f + ph * 3f);
            if (g > 0.05f) Glow.Disc(_t, mid + into * 1.5f, U * 0.42f, new Color(1f, 0.45f, 0.12f, 0.5f * g));
            // kıvılcım: her kenar birkaç saniyede bir kısa süre saçar
            float cyc = (t * (0.35f + 0.25f * R01(seed, 7)) + R01(seed, 8)) % 1f;
            if (cyc < 0.12f)
            {
                float p = cyc / 0.12f;
                for (int j = 0; j < 3; j++)
                {
                    var dir = (into + new Vector2(R01(seed, 40 + j) - 0.5f, R01(seed, 50 + j) - 0.5f) * 1.6f).Normalized();
                    var a = mid + dir * U * (0.1f + 0.9f * p);
                    _t.DrawLine(a, a + dir * U * 0.22f * (1f - p), new Color(1f, 0.85f, 0.5f, 1f - p), 1.2f, true);
                }
            }
        }
    }
}
