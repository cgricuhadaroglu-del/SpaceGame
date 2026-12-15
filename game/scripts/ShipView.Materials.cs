using Godot;
using Uzay.Sim.Data;

namespace Uzay.Game;

/// <summary>
/// Zırh malzemeleri (v0.61): kompozit, seramik, yoğun alaşım, kristal kafes, canlı plaka. Kodla çizilir (dosya yok),
/// döşenebilir levha dokuları (ShipArt.Tile) üstüne malzemeye özel desen:
///   kompozit çapraz dokuma, seramik altıgen karo, yoğun alaşım kalın çerçeve + iri cıvata, kristal ışıyan yüzeyler, canlı plaka damar ve gözenek.
/// Çelik, reaktif ve nanit zırh kendi çiziminde (sprite) kalır.
/// </summary>
public partial class ShipView
{
    /// <summary>Kodla çizilen malzeme (yoksa null).</summary>
    internal static string? CodeMaterial(PartDef d)
    {
        if (d.Category != PartCategory.Armor || d.Shape is not null) return null;
        string m = Uzay.Sim.Combat.Arsenal.ArmorMaterial(d);
        return m is "composite" or "ceramic" or "dense" or "crystal" or "bio" ? m : null;
    }

    /// <summary>
    /// v0.70: Sayıcı (orgu) gövdesinde çelik/reaktif/nanit zırhın ırk çizimi yoktu, Kehribar'ın yeşil-kırmızı reaktif karosu çıkıyordu
    /// (geminin çevresinde "küçük kırmızı kareler"). O gövdede düz zırh kodla, gövdeyle aynı koyu kafes levhası olarak çizilir.
    /// </summary>
    internal static string? CodeMaterial(PartDef d, string look)
    {
        if (CodeMaterial(d) is { } m) return m;
        return look == "orgu" && d.Category == PartCategory.Armor && d.Shape is null && !d.HasTag("door") ? "lattice" : null;
    }

    private static (Color Base, Color Hi, Color Line, string Tile) MaterialLook(string m) => m switch
    {
        "lattice" => (new Color(0.2f, 0.21f, 0.24f), new Color(0.78f, 0.5f, 0.42f), new Color(0.05f, 0.05f, 0.06f), "plate"),
        "composite" => (new Color(0.2f, 0.22f, 0.25f), new Color(0.42f, 0.46f, 0.52f), new Color(0.08f, 0.09f, 0.1f), "plate"),
        "ceramic" => (new Color(0.82f, 0.8f, 0.74f), new Color(1f, 0.98f, 0.92f), new Color(0.42f, 0.4f, 0.37f), "ceramic"),
        "dense" => (new Color(0.3f, 0.29f, 0.33f), new Color(0.56f, 0.55f, 0.62f), new Color(0.05f, 0.05f, 0.06f), "plate"),
        "crystal" => (new Color(0.2f, 0.62f, 0.6f), new Color(0.7f, 1f, 0.95f), new Color(0.05f, 0.22f, 0.24f), "ceramic"),
        _ => (new Color(0.45f, 0.3f, 0.36f), new Color(0.8f, 0.55f, 0.6f), new Color(0.2f, 0.09f, 0.13f), "organic"),
    };

    /// <summary>Malzeme zırhı. <paramref name="mod"/>: yıkık (koyu) ya da editör hayaleti rengi.</summary>
    internal static void DrawMaterialArmor(CanvasItem t, Rect2 r, string material, Color? mod = null, float time = 0f)
    {
        var (bas, hi, ln, tile) = MaterialLook(material);
        Color M(Color c) => mod is { } m ? new Color(c.R * m.R, c.G * m.G, c.B * m.B, c.A * m.A) : c;
        var o = r.Grow(-0.4f);
        var tex = ShipArt.Tile(tile);
        if (tex is not null)
        {
            var uv0 = (o.Position - r.Position) / (U * ShipArt.TileCells) + new Vector2(0.13f, 0.41f);
            var uvs = uv0 + o.Size / (U * ShipArt.TileCells);
            t.DrawPolygon(new[] { o.Position, new Vector2(o.End.X, o.Position.Y), o.End, new Vector2(o.Position.X, o.End.Y) }, new[] { M(ShipArt.TileTint(bas)) },
                new[] { uv0, new Vector2(uvs.X, uv0.Y), uvs, new Vector2(uv0.X, uvs.Y) }, tex);
        }
        else t.DrawRect(o, M(bas));
        float s = r.Size.X;
        var c0 = r.Position;
        switch (material)
        {
            case "composite":
                // çapraz dokuma: iki yönde ince şeritler
                for (int k = -3; k <= 3; k++)
                {
                    float f = (k + 3.5f) / 7f;
                    Clip(t, o, c0 + new Vector2(s * (f - 0.5f), 0), c0 + new Vector2(s * (f + 0.5f), s), M(new Color(hi, 0.22f)), 1.6f);
                    Clip(t, o, c0 + new Vector2(s * (f + 0.5f), 0), c0 + new Vector2(s * (f - 0.5f), s), M(new Color(ln, 0.5f)), 1.2f);
                }
                t.DrawRect(o.Grow(-3f), M(new Color(hi, 0.35f)), false, 1f);
                break;
            case "ceramic":
            {
                // altıgen karo: ortada tam altıgen, kenarlarda derz
                var cen = r.GetCenter(); float rr = s * 0.3f;
                var hex = new Vector2[7];
                for (int k = 0; k < 7; k++) hex[k] = cen + Vector2.FromAngle(k * Mathf.Tau / 6f) * rr;
                t.DrawColoredPolygon(hex[..6], M(new Color(hi, 0.35f)));
                t.DrawPolyline(hex, M(new Color(ln, 0.9f)), 1.3f, true);
                for (int k = 0; k < 6; k++) Clip(t, o, hex[k], cen + Vector2.FromAngle(k * Mathf.Tau / 6f) * s, M(new Color(ln, 0.8f)), 1.2f);
                t.DrawLine(hex[3] + new Vector2(2, 1.5f), hex[4] + new Vector2(1, 2), M(new Color(1f, 1f, 1f, 0.5f)), 1.2f, true);
                break;
            }
            case "lattice":
                // Sayıcı kafes levhası: iç içe iki kare (ırkın küp dili), köşelerde sayı çentikleri
                t.DrawRect(o.Grow(-s * 0.2f), M(new Color(0f, 0f, 0f, 0.3f)));
                t.DrawRect(o.Grow(-s * 0.2f), M(new Color(hi, 0.45f)), false, 1.2f);
                t.DrawRect(o.Grow(-s * 0.36f), M(new Color(hi, 0.28f)));
                foreach (var (fx, fy) in new[] { (0.1f, 0.1f), (0.9f, 0.1f), (0.9f, 0.9f), (0.1f, 0.9f) })
                    t.DrawRect(new Rect2(c0 + new Vector2(fx, fy) * s - new Vector2(s * 0.035f, s * 0.035f), new Vector2(s * 0.07f, s * 0.07f)), M(new Color(ln, 0.9f)));
                break;
            case "dense":
                // kalın çerçeve, çukur orta, dört iri cıvata
                t.DrawRect(o.Grow(-s * 0.16f), M(new Color(0f, 0f, 0f, 0.35f)));
                t.DrawRect(o.Grow(-s * 0.16f), M(new Color(hi, 0.5f)), false, 1.4f);
                t.DrawRect(o.Grow(-s * 0.05f), M(new Color(ln, 0.9f)), false, 2.2f);
                foreach (var (fx, fy) in new[] { (0.16f, 0.16f), (0.84f, 0.16f), (0.84f, 0.84f), (0.16f, 0.84f) })
                {
                    var b = c0 + new Vector2(fx, fy) * s;
                    t.DrawCircle(b, s * 0.07f, M(ln));
                    t.DrawCircle(b - new Vector2(0.6f, 0.6f), s * 0.045f, M(hi));
                }
                t.DrawLine(c0 + new Vector2(s * 0.3f, s * 0.5f), c0 + new Vector2(s * 0.7f, s * 0.5f), M(new Color(ln, 0.8f)), 2f);
                break;
            case "crystal":
            {
                // kırık yüzeyler: merkezden kaçık bir tepe noktasına bağlanan üçgenler, her biri ayrı parlaklıkta; hafif nabız
                var apex = c0 + new Vector2(0.42f, 0.38f) * s;
                var rim = new[] { o.Position, new Vector2(o.GetCenter().X + s * 0.1f, o.Position.Y), new Vector2(o.End.X, o.Position.Y), new Vector2(o.End.X, o.GetCenter().Y - s * 0.08f),
                    o.End, new Vector2(o.GetCenter().X - s * 0.12f, o.End.Y), new Vector2(o.Position.X, o.End.Y), new Vector2(o.Position.X, o.GetCenter().Y + s * 0.1f) };
                float[] lum = { 0.55f, 0.3f, 0.1f, -0.1f, -0.3f, -0.15f, 0.15f, 0.4f };
                float pulse = 0.5f + 0.5f * Mathf.Sin(time * 1.7f + c0.X * 0.05f + c0.Y * 0.03f);
                for (int k = 0; k < rim.Length; k++)
                {
                    var a = rim[k]; var b = rim[(k + 1) % rim.Length];
                    var col = lum[k] >= 0 ? bas.Lerp(hi, lum[k]) : bas.Darkened(-lum[k]);
                    t.DrawColoredPolygon(new[] { apex, a, b }, M(new Color(col, 0.9f)));
                    t.DrawLine(apex, a, M(new Color(hi, 0.45f + 0.25f * pulse)), 1f, true);
                }
                t.DrawCircle(apex, s * 0.05f, M(new Color(1f, 1f, 1f, 0.6f + 0.3f * pulse)));
                break;
            }
            default:
            {
                // canlı plaka: dallanan damarlar ve gözenekler
                var root = c0 + new Vector2(0.2f, 0.78f) * s;
                var mid = c0 + new Vector2(0.48f, 0.5f) * s;
                var veins = new[] { (root, mid), (mid, c0 + new Vector2(0.82f, 0.22f) * s), (mid, c0 + new Vector2(0.8f, 0.7f) * s), (mid, c0 + new Vector2(0.3f, 0.2f) * s) };
                foreach (var (a, b) in veins) { t.DrawLine(a, b, M(new Color(ln, 0.85f)), 2.4f, true); t.DrawLine(a, b, M(new Color(hi, 0.55f)), 0.9f, true); }
                foreach (var (fx, fy, rr) in new[] { (0.7f, 0.42f, 0.06f), (0.28f, 0.48f, 0.05f), (0.56f, 0.8f, 0.045f), (0.6f, 0.2f, 0.04f) })
                {
                    t.DrawCircle(c0 + new Vector2(fx, fy) * s, s * rr, M(ln));
                    t.DrawCircle(c0 + new Vector2(fx, fy) * s - new Vector2(0.5f, 0.5f), s * rr * 0.45f, M(new Color(hi, 0.7f)));
                }
                break;
            }
        }
        // ortak pah: sol/üst ışık, sağ/alt gölge, koyu kontur
        t.DrawLine(o.Position + new Vector2(1, 1), new Vector2(o.End.X - 1, o.Position.Y + 1), M(new Color(1f, 1f, 1f, 0.28f)), 1.4f);
        t.DrawLine(o.Position + new Vector2(1, 1), new Vector2(o.Position.X + 1, o.End.Y - 1), M(new Color(1f, 1f, 1f, 0.2f)), 1.4f);
        t.DrawLine(new Vector2(o.End.X - 1, o.Position.Y + 1), o.End - new Vector2(1, 1), M(new Color(0f, 0f, 0f, 0.35f)), 1.4f);
        t.DrawLine(new Vector2(o.Position.X + 1, o.End.Y - 1), o.End - new Vector2(1, 1), M(new Color(0f, 0f, 0f, 0.4f)), 1.4f);
        t.DrawRect(o, M(new Color(0.07f, 0.06f, 0.06f)), false, 1.4f);
    }

    /// <summary>Doğruyu dikdörtgene kırparak çizer (desen kare dışına taşmasın).</summary>
    private static void Clip(CanvasItem t, Rect2 r, Vector2 a, Vector2 b, Color c, float w)
    {
        // Liang-Barsky
        float t0 = 0, t1 = 1; var d = b - a;
        bool Edge(float p, float q)
        {
            if (Mathf.Abs(p) < 1e-6f) return q >= 0;
            float u = q / p;
            if (p < 0) { if (u > t1) return false; if (u > t0) t0 = u; }
            else { if (u < t0) return false; if (u < t1) t1 = u; }
            return true;
        }
        if (Edge(-d.X, a.X - r.Position.X) && Edge(d.X, r.End.X - a.X) && Edge(-d.Y, a.Y - r.Position.Y) && Edge(d.Y, r.End.Y - a.Y))
            t.DrawLine(a + d * t0, a + d * t1, c, w, true);
    }

    private static readonly System.Collections.Generic.Dictionary<string, ImageTexture> MaterialIcons = new();

    /// <summary>Palet simgesi (64 px): malzemenin renk ve deseni, piksel piksel.</summary>
    internal static ImageTexture MaterialIcon(string material)
    {
        if (MaterialIcons.TryGetValue(material, out var tex)) return tex;
        var (bas, hi, ln, _) = MaterialLook(material);
        const int n = 64, pad = 5;
        var img = Image.CreateEmpty(n, n, false, Image.Format.Rgba8);
        for (int y = pad; y < n - pad; y++)
            for (int x = pad; x < n - pad; x++)
            {
                float u = (x - pad) / (float)(n - 2 * pad), v = (y - pad) / (float)(n - 2 * pad);
                bool edge = x < pad + 2 || y < pad + 2 || x >= n - pad - 2 || y >= n - pad - 2;
                Color c = bas.Lerp(hi, Mathf.Clamp(0.35f - (u + v) * 0.3f, 0f, 1f));
                switch (material)
                {
                    case "composite":
                        if (((x + y) / 4) % 2 == 0) c = c.Lerp(hi, 0.35f);
                        if (((x - y + 256) / 4) % 3 == 0) c = c.Lerp(ln, 0.45f);
                        break;
                    case "ceramic":
                    {
                        float dx = Mathf.Abs(u - 0.5f), dy = Mathf.Abs(v - 0.5f);
                        float hx = Mathf.Max(dx * 0.866f + dy * 0.5f, dy);
                        if (Mathf.Abs(hx - 0.27f) < 0.022f) c = ln; else if (hx < 0.27f) c = c.Lerp(hi, 0.5f);
                        if (hx > 0.29f && (Mathf.Abs(dy) < 0.018f || Mathf.Abs(dx * 0.866f - dy * 0.5f) < 0.02f)) c = ln;
                        break;
                    }
                    case "dense":
                    {
                        float m = Mathf.Max(Mathf.Abs(u - 0.5f), Mathf.Abs(v - 0.5f));
                        if (m < 0.3f) c = c.Darkened(0.3f);
                        if (Mathf.Abs(m - 0.3f) < 0.02f) c = hi;
                        float bx = Mathf.Abs(Mathf.Abs(u - 0.5f) - 0.4f), by = Mathf.Abs(Mathf.Abs(v - 0.5f) - 0.4f);
                        if (bx * bx + by * by < 0.004f) c = ln;
                        break;
                    }
                    case "crystal":
                    {
                        float a = Mathf.Atan2(v - 0.38f, u - 0.42f);
                        int f = Mathf.PosMod(Mathf.FloorToInt(a / Mathf.Tau * 8f + 8f), 8);
                        float[] lum = { -0.3f, -0.15f, 0.15f, 0.4f, 0.55f, 0.3f, 0.1f, -0.1f };
                        c = lum[f] >= 0 ? bas.Lerp(hi, lum[f]) : bas.Darkened(-lum[f]);
                        if (Mathf.Abs(Mathf.PosMod(a / Mathf.Tau * 8f, 1f) - 0.5f) > 0.46f) c = hi;
                        break;
                    }
                    default:
                    {
                        float w = Mathf.Abs(Mathf.Sin(u * 7f + v * 3f) * 0.12f + v - 0.5f + (u - 0.5f) * 0.6f);
                        if (w < 0.035f) c = ln; else if (w < 0.06f) c = hi;
                        float px = u - 0.7f, py = v - 0.3f;
                        if (px * px + py * py < 0.006f) c = ln;
                        break;
                    }
                }
                img.SetPixel(x, y, edge ? new Color(0.07f, 0.07f, 0.08f) : c);
            }
        tex = ImageTexture.CreateFromImage(img);
        MaterialIcons[material] = tex;
        return tex;
    }
}
