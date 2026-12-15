using Godot;

namespace Uzay.Game;

/// <summary>
/// v0.55: dönen taret kafası ve namlusu ırka göre ayrı biçim (eskiden yalnız yuvarlak/köşeli farkı vardı).
/// kehribar: sekizgen kafa, frenli ikiz namlu. mavi: kubbe + ışıklı ray. korsan: eğri hurda kafa, boyu farklı çifte namlu.
/// orun: kabuk + kristal uçlu boynuz. kül: kama kafa + öne açılan kor ağzı. sayıcılar: kare kafa + kılçıklı iğne.
/// Çatı işaretleri (reaktör, köprü) de ırka göre: RoofReactor, RoofBridge.
/// </summary>
public partial class ShipView
{
    /// <summary>0 kehribar/varsayılan, 1 mavi, 2 korsan, 3 orun, 4 kül, 5 sayıcılar.</summary>
    internal static int RaceKind(string look) => look switch
    {
        "mavi" or "yolcu" => 1, "korsan" => 2, "orun" or "filiz" => 3, "kul" or "kor" or "gri" => 4, "orgu" => 5, _ => 0,
    };

    /// <summary>Taret tabanı (önbellekli katman): ırka göre levha + yatak halkası. Namlu ve kafa canlı katmanda (DrawTurretHead).</summary>
    private void DrawTurretBase(Rect2 rc, int width, string look, bool hurt)
    {
        int kind = RaceKind(look);
        var tp = TilePalette(look);
        var ink = new Color(0.07f, 0.06f, 0.06f);
        var plate = kind == 5 ? tp.Plate.Lightened(0.1f) : tp.Plate.Lerp(tp.Fill, 0.5f);
        if (hurt) plate = plate.Darkened(0.25f);
        var r = rc.Grow(-(1.5f + width));
        var c = r.GetCenter(); float hw = r.Size.X / 2, hh = r.Size.Y / 2;
        Vector2[] pts;
        if (kind is 1 or 3)
        {
            pts = new Vector2[20]; // yuvarlak köşe (üst elips)
            for (int i = 0; i < 20; i++)
            {
                float a = i * Mathf.Tau / 20f; float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
                float e = kind == 3 ? 0.62f : 0.42f;
                pts[i] = c + new Vector2(Mathf.Sign(ca) * Mathf.Pow(Mathf.Abs(ca), e) * hw, Mathf.Sign(sa) * Mathf.Pow(Mathf.Abs(sa), e) * hh);
            }
        }
        else if (kind == 5) pts = new[] { r.Position, r.Position + new Vector2(r.Size.X, 0), r.End, r.Position + new Vector2(0, r.Size.Y) };
        else
        {
            float k = Mathf.Min(hw, hh) * (kind == 4 ? 0.5f : 0.4f), k2 = kind == 4 ? k * 0.4f : k;
            pts = new[]
            {
                r.Position + new Vector2(k, 0), r.Position + new Vector2(r.Size.X - k2, 0), r.Position + new Vector2(r.Size.X, k2), r.End - new Vector2(0, k),
                r.End - new Vector2(k, 0), r.Position + new Vector2(k2, r.Size.Y), r.Position + new Vector2(0, r.Size.Y - k2), r.Position + new Vector2(0, k),
            };
        }
        var lp = new Vector2[pts.Length + 1]; pts.CopyTo(lp, 0); lp[^1] = pts[0];
        DrawColoredPolygon(pts, plate);
        var top = new Vector2[pts.Length];
        for (int i = 0; i < pts.Length; i++) top[i] = c + (pts[i] - c) * 0.86f - new Vector2(0, hh * 0.04f);
        DrawColoredPolygon(top, plate.Lightened(0.1f));
        DrawPolyline(lp, ink, 2.4f, true);
        if (kind == 5)
        {
            float q = Mathf.Max(3f, hw * 0.16f);
            foreach (var cp in new[] { r.Position, r.Position + new Vector2(r.Size.X - q, 0), r.End - new Vector2(q, q), r.Position + new Vector2(0, r.Size.Y - q) })
                DrawRect(new Rect2(cp, new Vector2(q, q)), tp.Fill);
        }
        float W = width * U, rr = W * 0.345f;
        DrawCircle(c, rr + 1.6f, ink);
        DrawCircle(c, rr, tp.Plate.Darkened(0.35f));
        int ticks = width >= 3 ? 18 : 12;
        for (int i = 0; i < ticks; i++)
        {
            var d = Vector2.FromAngle(i * Mathf.Tau / ticks);
            DrawLine(c + d * rr * 0.86f, c + d * rr, new Color(ink, 0.8f), 1f + 0.15f * width);
        }
        DrawArc(c, rr * 0.8f, 0, Mathf.Tau, 24, new Color(tp.Trim, hurt ? 0.25f : 0.5f), 1.2f, true);
    }

    private void DrawTurretHead(Vector2 c, Vector2 dir, int width, float kick, string look)
    {
        int kind = RaceKind(look);
        var tp = TilePalette(look);
        var steel = look is "" or "sur" ? new Color(0.52f, 0.49f, 0.44f) : tp.Fill.Lerp(new Color(0.6f, 0.6f, 0.6f), 0.35f).Darkened(0.12f);
        if (kind == 4) steel = new Color(0.3f, 0.27f, 0.29f);
        var ink = new Color(0.07f, 0.06f, 0.06f);
        var hot = kind switch
        {
            1 => new Color(0.5f, 0.8f, 1f), 2 => new Color(1f, 0.6f, 0.25f), 3 => new Color(0.75f, 0.6f, 1f),
            4 => look == "kul" ? new Color(1f, 0.45f, 0.65f) : new Color(1f, 0.5f, 0.15f), 5 => new Color(1f, 0.25f, 0.2f), _ => new Color(1f, 0.85f, 0.5f),
        };
        var band = kind switch { 1 => new Color(0.25f, 0.5f, 0.82f), 3 => new Color(0.5f, 0.36f, 0.75f), 4 => hot.Darkened(0.35f), 5 => new Color(0.1f, 0.1f, 0.12f), _ => new Color(0.72f, 0.24f, 0.19f) };
        float W = width * U;
        float bl = W * (0.62f - 0.2f * kick);
        float bw = Mathf.Max(3f, W * (width >= 2 ? 0.095f : 0.14f));
        var side = dir.Orthogonal();
        float dr = W * 0.25f;
        var hc = c - dir * 2f * kick;
        int nb = width >= 2 ? 2 : 1;
        var sh = new Vector2(1.5f, 2f);

        void Poly(Vector2[] pts, Color col, bool outline = true)
        {
            if (outline)
            {
                var lp = new Vector2[pts.Length + 1]; pts.CopyTo(lp, 0); lp[^1] = pts[0];
                _t.DrawPolyline(lp, ink, 3.2f, true);
            }
            _t.DrawColoredPolygon(pts, col);
        }

        // ---- namlu
        switch (kind)
        {
            case 1: // mavi: iki ince ray, arada ışıyan hat
                for (int b = 0; b < nb; b++)
                {
                    var off = nb == 1 ? Vector2.Zero : side * (b == 0 ? -1f : 1f) * dr * 0.45f;
                    var b0 = hc + off + dir * dr * 0.5f; var b1 = c + off + dir * bl;
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var o = side * s * bw * 0.5f;
                        _t.DrawLine(b0 + o + sh, b1 + o + sh, new Color(0, 0, 0, 0.3f), bw * 0.5f + 1f);
                        _t.DrawLine(b0 + o, b1 + o, ink, bw * 0.45f + 2f);
                        _t.DrawLine(b0 + o, b1 + o, steel.Lightened(0.15f), bw * 0.45f);
                    }
                    _t.DrawLine(b0, b1 - dir * 1.5f, Gfx.Hot(new Color(hot, 0.75f + 0.25f * kick), 1.4f + kick), Mathf.Max(1.2f, bw * 0.28f));
                    for (int k = 1; k <= 2; k++) { var q = b0.Lerp(b1, k / 3f); _t.DrawLine(q - side * bw * 0.85f, q + side * bw * 0.85f, ink, 2.2f); }
                    if (kick > 0.4f) Glow.Disc(_t, b1, bw * 2.6f * kick, new Color(hot, 0.7f * kick));
                }
                break;
            case 2: // korsan: boyu ve kalınlığı farklı çifte namlu
                for (int b = 0; b < nb; b++)
                {
                    var off = nb == 1 ? Vector2.Zero : side * (b == 0 ? -1f : 1f) * dr * 0.42f;
                    float ln = bl * (nb == 1 ? 1f : b == 0 ? 1.1f : 0.76f), wd = bw * (nb == 1 ? 1.1f : b == 0 ? 0.75f : 1.3f);
                    var b0 = hc + off + dir * dr * 0.4f; var b1 = c + off + dir * ln;
                    _t.DrawLine(b0 + sh, b1 + sh, new Color(0, 0, 0, 0.3f), wd + 1f);
                    _t.DrawLine(b0, b1, ink, wd + 2f);
                    _t.DrawLine(b0, b1, new Color(0.34f, 0.25f, 0.2f), wd);
                    _t.DrawLine(b0 - side * wd * 0.2f, b1 - side * wd * 0.2f, new Color(0.5f, 0.36f, 0.28f), wd * 0.35f);
                    _t.DrawLine(b1 - dir * (wd + 1.5f), b1, ink, wd + 4f);
                    _t.DrawLine(b1 - dir * wd, b1 - dir, new Color(0.25f, 0.18f, 0.15f), wd + 2f);
                    var w0 = b0.Lerp(b1, 0.45f); _t.DrawLine(w0, w0 + dir * 2.4f, new Color(0.72f, 0.24f, 0.19f), wd + 2.4f); // kırmızı sargı
                    if (kick > 0.4f) Glow.Disc(_t, b1, wd * 2.6f * kick, new Color(hot, 0.7f * kick));
                }
                break;
            case 3: // orun: tek kıvrık boynuz, kristal uç
            {
                var b0 = hc + dir * dr * 0.3f; var tip = c + dir * bl * 1.08f;
                var mid = b0.Lerp(tip, 0.55f) + side * dr * 0.16f;
                float w0 = dr * 0.5f, w1 = dr * 0.3f;
                var horn = new[] { b0 - side * w0, mid - side * w1, tip, mid + side * w1, b0 + side * w0 };
                var hs = new Vector2[5]; for (int k = 0; k < 5; k++) hs[k] = horn[k] + sh;
                _t.DrawColoredPolygon(hs, new Color(0, 0, 0, 0.3f));
                Poly(horn, steel.Lightened(0.1f));
                _t.DrawLine(b0 - side * w0 * 0.4f, mid - side * w1 * 0.3f, steel.Lightened(0.35f), 1.4f);
                for (int k = 1; k <= 3; k++) { var q = b0.Lerp(mid, k / 3.6f); float ww = Mathf.Lerp(w0, w1, k / 3.6f); _t.DrawLine(q - side * ww, q + side * ww * 0.3f, new Color(ink, 0.6f), 1.2f); }
                var cr = new[] { mid.Lerp(tip, 0.45f) - side * w1 * 0.55f, tip, mid.Lerp(tip, 0.45f) + side * w1 * 0.55f };
                _t.DrawColoredPolygon(cr, Gfx.Hot(hot, 1.5f + kick));
                Glow.Disc(_t, tip, bw * (1.6f + 2.2f * kick), new Color(hot, 0.45f + 0.4f * kick));
                if (nb == 2)
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var t0 = hc + side * s * dr * 0.7f + dir * dr * 0.1f;
                        Poly(new[] { t0 - dir * dr * 0.25f, t0 + dir * dr * 0.9f + side * s * dr * 0.2f, t0 + dir * dr * 0.2f - side * s * dr * 0.2f }, steel);
                    }
                break;
            }
            case 4: // kül: öne açılan kor ağzı
            {
                var b0 = hc + dir * dr * 0.3f; var b1 = c + dir * bl * 0.92f;
                float w0 = dr * 0.34f, w1 = dr * (nb == 2 ? 0.82f : 0.7f);
                var mouth = new[] { b0 - side * w0, b1 - side * w1, b1 + dir * 1.5f - side * w1 * 0.8f, b1 + dir * 1.5f + side * w1 * 0.8f, b1 + side * w1, b0 + side * w0 };
                var ms = new Vector2[6]; for (int k = 0; k < 6; k++) ms[k] = mouth[k] + sh;
                _t.DrawColoredPolygon(ms, new Color(0, 0, 0, 0.3f));
                Poly(mouth, steel.Darkened(0.25f));
                _t.DrawLine(b0 - side * w0 * 0.5f, b1 - side * w1 * 0.75f, steel.Lightened(0.12f), 1.4f);
                var m0 = b0.Lerp(b1, 0.62f);
                _t.DrawColoredPolygon(new[] { m0 - side * w1 * 0.4f, b1 - side * w1 * 0.72f, b1 + side * w1 * 0.72f, m0 + side * w1 * 0.4f }, new Color(0.07f, 0.05f, 0.06f));
                _t.DrawLine(b1 - dir * 1.2f - side * w1 * 0.62f, b1 - dir * 1.2f + side * w1 * 0.62f, Gfx.Hot(new Color(hot, 0.8f), 1.5f + 1.5f * kick), Mathf.Max(1.6f, bw * 0.4f));
                Glow.Disc(_t, b1, w1 * (1.3f + 1.6f * kick), new Color(hot, 0.3f + 0.5f * kick));
                break;
            }
            case 5: // sayıcılar: ince iğne + küçülen üç çapraz kanat
            {
                var b0 = hc + dir * dr * 0.4f; var b1 = c + dir * bl * 1.08f;
                float wd = Mathf.Max(2f, bw * 0.6f);
                _t.DrawLine(b0 + sh, b1 + sh, new Color(0, 0, 0, 0.3f), wd + 1f);
                _t.DrawLine(b0, b1, ink, wd + 2f);
                _t.DrawLine(b0, b1, new Color(0.9f, 0.9f, 0.87f), wd);
                for (int k = 0; k < 3; k++)
                {
                    var q = b0.Lerp(b1, 0.3f + k * 0.22f); float h = dr * (0.75f - 0.2f * k);
                    _t.DrawLine(q - side * h, q + side * h, ink, wd + 2f);
                    _t.DrawLine(q - side * (h - 1f), q + side * (h - 1f), k % 2 == 0 ? new Color(0.9f, 0.9f, 0.87f) : new Color(0.12f, 0.12f, 0.14f), wd);
                }
                _t.DrawLine(b1 - dir * wd, b1, Gfx.Hot(hot, 1.6f + 2f * kick), wd);
                if (kick > 0.3f) Glow.Disc(_t, b1, bw * 2.4f * kick, new Color(hot, 0.7f * kick));
                break;
            }
            default: // kehribar: frenli çelik namlu (geniş tarette ikiz)
                for (int b = 0; b < nb; b++)
                {
                    var off = nb == 1 ? Vector2.Zero : side * (b == 0 ? -1f : 1f) * dr * 0.42f;
                    var b0 = hc + off + dir * dr * 0.5f; var b1 = c + off + dir * bl;
                    _t.DrawLine(b0 + sh, b1 + sh, new Color(0f, 0f, 0f, 0.3f), bw + 1f);
                    _t.DrawLine(b0, b1, ink, bw + 2f);
                    _t.DrawLine(b0, b1, steel.Darkened(0.42f), bw);
                    _t.DrawLine(b0 - side * bw * 0.18f, b1 - side * bw * 0.18f, steel.Darkened(0.08f), bw * 0.4f);
                    _t.DrawLine(b1 - dir * (bw * 0.9f + 2f), b1, ink, bw + 3.5f);
                    _t.DrawLine(b1 - dir * (bw * 0.9f + 1f), b1 - dir * 1f, steel.Darkened(0.3f), bw + 1.5f);
                    _t.DrawLine(b0 + dir * (bl * 0.28f), b0 + dir * (bl * 0.28f + 2.2f), ink, bw + 2.6f);
                    if (kick > 0.4f) Glow.Disc(_t, b1, bw * 2.4f * kick, new Color(1f, 0.8f, 0.45f, 0.7f * kick));
                }
                break;
        }

        // ---- kafa
        Vector2[] Head(float r, float back)
        {
            Vector2[] local = kind switch
            {
                4 => new[] { new Vector2(1.15f, 0), new Vector2(0.35f, 0.85f), new Vector2(-0.9f, 0.7f), new Vector2(-1.1f, 0), new Vector2(-0.9f, -0.7f), new Vector2(0.35f, -0.85f) },
                5 => new[] { new Vector2(0.9f, 0.9f), new Vector2(-0.9f, 0.9f), new Vector2(-0.9f, -0.9f), new Vector2(0.9f, -0.9f) },
                _ => System.Array.Empty<Vector2>(),
            };
            if (local.Length > 0)
            {
                var o = new Vector2[local.Length];
                for (int k = 0; k < local.Length; k++) o[k] = hc + dir * local[k].X * r + side * local[k].Y * r;
                return o;
            }
            bool round = kind is 1 or 3;
            int n = round ? 16 : 8; var pts = new Vector2[n];
            for (int k = 0; k < n; k++)
            {
                float an = (k + (round ? 0f : 0.5f)) * Mathf.Tau / n;
                float rr = kind == 2 ? r * (0.86f + 0.26f * Mathf.PosMod(k * 0.618f, 1f)) : r; // korsan: eğri büğrü levha
                var v = new Vector2(Mathf.Cos(an), Mathf.Sin(an)) * rr;
                if (v.X < 0) v.X *= back;
                pts[k] = hc + dir * v.X + side * v.Y;
            }
            return pts;
        }
        _t.DrawColoredPolygon(Head(dr + 1.6f, 1.15f), ink);
        _t.DrawColoredPolygon(Head(dr, 1.15f), kind == 5 ? new Color(0.9f, 0.9f, 0.87f) : steel.Darkened(0.22f));
        var top = Head(dr * 0.74f, 1.1f);
        _t.DrawColoredPolygon(top, kind == 5 ? new Color(0.1f, 0.1f, 0.12f) : steel);
        _t.DrawPolyline(top[..(top.Length / 2 + 1)], new Color(1f, 1f, 1f, 0.22f), 1f, true);
        var band0 = hc - dir * dr * 0.62f;
        switch (kind)
        {
            case 1: // kubbe: iç halka + mavi göz
                _t.DrawArc(hc, dr * 0.5f, 0, Mathf.Tau, 20, new Color(ink, 0.7f), 1.2f, true);
                _t.DrawArc(hc, dr * 0.86f, Mathf.Pi * 0.6f + dir.Angle(), Mathf.Pi * 1.4f + dir.Angle(), 12, band, Mathf.Max(1.6f, dr * 0.2f), true);
                _t.DrawCircle(hc, Mathf.Max(1.2f, dr * 0.2f), Gfx.Hot(hot, 1.5f));
                break;
            case 2: // kırmızı çarpı + cıvata
                _t.DrawLine(hc - (dir + side) * dr * 0.4f, hc + (dir + side) * dr * 0.4f, band, Mathf.Max(1.6f, dr * 0.2f));
                _t.DrawLine(hc - (dir - side) * dr * 0.4f, hc + (dir - side) * dr * 0.4f, band, Mathf.Max(1.6f, dr * 0.2f));
                _t.DrawLine(band0 - side * dr * 0.5f, band0 + side * dr * 0.5f, ink, Mathf.Max(1.6f, dr * 0.16f));
                break;
            case 3: // kabuk sarmalı + mor taş
                _t.DrawArc(hc, dr * 0.5f, dir.Angle() + 0.8f, dir.Angle() + 4.6f, 14, steel.Lightened(0.3f), 1.3f, true);
                _t.DrawArc(hc, dr * 0.26f, dir.Angle() + 2.2f, dir.Angle() + 6.4f, 10, steel.Lightened(0.3f), 1.2f, true);
                _t.DrawCircle(hc - dir * dr * 0.3f, Mathf.Max(1.4f, dr * 0.2f), ink);
                _t.DrawCircle(hc - dir * dr * 0.3f, Mathf.Max(1f, dr * 0.14f), Gfx.Hot(hot, 1.5f));
                break;
            case 4: // kor çatlağı
                _t.DrawPolyline(new[] { hc - dir * dr * 0.7f - side * dr * 0.15f, hc - dir * dr * 0.2f + side * dr * 0.15f, hc + dir * dr * 0.1f - side * dr * 0.1f, hc + dir * dr * 0.6f }, Gfx.Hot(hot, 1.6f), Mathf.Max(1.4f, dr * 0.12f), true);
                break;
            case 5: // kare içinde kırmızı göz
                _t.DrawRect(new Rect2(hc - Vector2.One * Mathf.Max(1.2f, dr * 0.2f), Vector2.One * Mathf.Max(2.4f, dr * 0.4f)), Gfx.Hot(hot, 1.8f));
                break;
            default:
                _t.DrawLine(band0 - side * dr * 0.5f, band0 + side * dr * 0.5f, ink, dr * 0.3f + 1.6f);
                _t.DrawLine(band0 - side * dr * 0.46f, band0 + side * dr * 0.46f, band, dr * 0.3f);
                _t.DrawLine(hc + dir * dr * 0.2f - side * dr * 0.3f, hc + dir * dr * 0.2f + side * dr * 0.3f, ink, Mathf.Max(1.6f, dr * 0.16f));
                _t.DrawCircle(hc - dir * dr * 0.12f, Mathf.Max(1f, dr * 0.1f), hot);
                break;
        }
    }

    /// <summary>Çatıdaki reaktör işareti, ırka göre (parça çiziminin biçimini uzaktan da taşır).</summary>
    private void RoofReactor(Vector2 c, float m, Color trim, float a, string look)
    {
        var dark = new Color(0.08f, 0.08f, 0.1f, a);
        switch (RaceKind(look))
        {
            case 1: // halkadaki küre
                DrawCircle(c, m * 0.3f, dark);
                Glow.Disc(this, c, m * 0.34f, new Color(0.5f, 0.9f, 1f, 0.3f * a));
                DrawCircle(c, m * 0.15f, new Color(0.55f, 0.85f, 0.95f, a));
                DrawCircle(c - new Vector2(m * 0.04f, m * 0.05f), m * 0.06f, new Color(1, 1, 1, 0.7f * a));
                DrawArc(c, m * 0.3f, 0, Mathf.Tau, 24, trim, 1.6f, true);
                DrawArc(c, m * 0.23f, 0.4f, 2.4f, 10, new Color(1, 1, 1, 0.35f * a), 1.2f, true);
                break;
            case 2: // kuşaklı varil + baca
                DrawRect(new Rect2(c - new Vector2(m * 0.3f, m * 0.22f), new Vector2(m * 0.6f, m * 0.44f)), dark);
                DrawRect(new Rect2(c - new Vector2(m * 0.26f, m * 0.18f), new Vector2(m * 0.52f, m * 0.36f)), new Color(0.45f, 0.3f, 0.14f, a));
                for (int k = -1; k <= 1; k += 2) DrawLine(c + new Vector2(k * m * 0.13f, -m * 0.2f), c + new Vector2(k * m * 0.13f, m * 0.2f), dark, 2f);
                DrawCircle(c, m * 0.09f, dark);
                Glow.Disc(this, c, m * 0.2f, new Color(1f, 0.7f, 0.3f, 0.35f * a));
                break;
            case 3: // altı yapraklı kristal çiçek
                for (int k = 0; k < 6; k++)
                {
                    var d = Vector2.FromAngle(k * Mathf.Tau / 6f); var o = d.Orthogonal();
                    DrawColoredPolygon(new[] { c + d * m * 0.08f - o * m * 0.07f, c + d * m * 0.32f, c + d * m * 0.08f + o * m * 0.07f }, new Color(0.5f, 0.36f, 0.75f, a));
                }
                Glow.Disc(this, c, m * 0.3f, new Color(0.8f, 0.65f, 1f, 0.3f * a));
                DrawCircle(c, m * 0.09f, new Color(0.85f, 0.75f, 1f, a));
                break;
            case 4: // kor küresini saran üç pençe
                Glow.Disc(this, c, m * 0.34f, new Color(1f, 0.45f, 0.2f, 0.35f * a));
                DrawCircle(c, m * 0.14f, new Color(1f, 0.55f, 0.25f, a));
                for (int k = 0; k < 3; k++)
                {
                    float an = k * Mathf.Tau / 3f + 0.5f;
                    DrawArc(c, m * 0.24f, an, an + 1.3f, 8, dark, Mathf.Max(2.4f, m * 0.09f), true);
                }
                break;
            case 5: // kare içinde baklava
                DrawRect(new Rect2(c - Vector2.One * m * 0.28f, Vector2.One * m * 0.56f), dark);
                DrawColoredPolygon(new[] { c + new Vector2(0, -m * 0.22f), c + new Vector2(m * 0.22f, 0), c + new Vector2(0, m * 0.22f), c + new Vector2(-m * 0.22f, 0) }, new Color(0.9f, 0.9f, 0.87f, a));
                DrawRect(new Rect2(c - Vector2.One * m * 0.06f, Vector2.One * m * 0.12f), new Color(1f, 0.25f, 0.2f, a));
                break;
            default: // kehribar: sekizgen kazan, baca ızgarası
                DrawCircle(c, m * 0.3f, dark);
                // 14.12: reaktör eskiden en parlak öğeydi (limon yeşili disk). Değer hiyerarşisi: ateş/motor > pencere > reaktör.
                Glow.Disc(this, c, m * 0.3f, new Color(0.75f, 0.95f, 0.55f, 0.22f * a));
                for (int k = -1; k <= 1; k++) DrawLine(c + new Vector2(-m * 0.24f, k * m * 0.12f), c + new Vector2(m * 0.24f, k * m * 0.12f), dark, 2f);
                DrawArc(c, m * 0.3f, 0, Mathf.Tau, 8, trim, 1.6f, true);
                break;
        }
    }

    /// <summary>Çatıdaki köprü camı, ırka göre.</summary>
    private void RoofBridge(Rect2 r, Vector2 c, float m, Color trim, float a, string look)
    {
        var dark = new Color(0.07f, 0.07f, 0.09f, a);
        switch (RaceKind(look))
        {
            case 1: // damla kanopi
            {
                var pts = new Vector2[14];
                for (int k = 0; k < 14; k++) { float an = k * Mathf.Tau / 14f; pts[k] = c + new Vector2(m * 0.1f + Mathf.Cos(an) * m * 0.24f, Mathf.Sin(an) * m * 0.32f); }
                var lp = new Vector2[15]; pts.CopyTo(lp, 0); lp[14] = pts[0];
                DrawColoredPolygon(pts, new Color(0.35f, 0.75f, 0.95f, a));
                DrawPolyline(lp, dark, 2f, true);
                DrawArc(c + new Vector2(m * 0.1f, 0), m * 0.2f, -2.2f, -0.6f, 8, new Color(1, 1, 1, 0.6f * a), 1.6f, true);
                break;
            }
            case 2: // üç dar mazgal
                for (int k = -1; k <= 1; k++)
                {
                    var w = new Rect2(c + new Vector2(m * 0.08f, k * m * 0.2f - m * 0.06f), new Vector2(m * 0.24f, m * 0.12f));
                    DrawRect(w.Grow(1.5f), dark); DrawRect(w, new Color(1f, 0.7f, 0.38f, a));
                }
                DrawRect(r.Grow(-3f), trim, false, 1.6f);
                break;
            case 3: // göz
                DrawCircle(c + new Vector2(m * 0.1f, 0), m * 0.27f, dark);
                DrawCircle(c + new Vector2(m * 0.1f, 0), m * 0.22f, new Color(0.72f, 1f, 0.94f, a));
                DrawColoredPolygon(new[] { c + new Vector2(m * 0.1f, -m * 0.18f), c + new Vector2(m * 0.16f, 0), c + new Vector2(m * 0.1f, m * 0.18f), c + new Vector2(m * 0.04f, 0) }, dark);
                break;
            case 4: // iki eğik kor yarığı
                for (int k = -1; k <= 1; k += 2)
                {
                    var p0 = c + new Vector2(m * 0.02f, k * m * 0.3f); var p1 = c + new Vector2(m * 0.3f, k * m * 0.08f);
                    DrawLine(p0, p1, dark, Mathf.Max(3.5f, m * 0.14f));
                    DrawLine(p0, p1, new Color(1f, 0.5f, 0.6f, a), Mathf.Max(1.6f, m * 0.06f));
                }
                break;
            case 5: // kırmızı vizör çizgisi
                DrawRect(new Rect2(c + new Vector2(m * 0.02f, -m * 0.32f), new Vector2(m * 0.3f, m * 0.64f)), dark);
                DrawRect(new Rect2(c + new Vector2(m * 0.14f, -m * 0.26f), new Vector2(m * 0.07f, m * 0.52f)), new Color(1f, 0.3f, 0.25f, a));
                break;
            default:
            {
                var win = new Rect2(c + new Vector2(m * 0.05f, -m * 0.3f), new Vector2(m * 0.26f, m * 0.6f));
                DrawRect(win.Grow(1.5f), dark);
                DrawRect(win, new Color(0.35f, 0.75f, 0.95f, a));
                DrawRect(new Rect2(win.Position, new Vector2(win.Size.X * 0.4f, win.Size.Y)), new Color(0.8f, 0.95f, 1f, 0.6f * a));
                DrawRect(r.Grow(-3f), trim, false, 1.6f);
                break;
            }
        }
    }
}
