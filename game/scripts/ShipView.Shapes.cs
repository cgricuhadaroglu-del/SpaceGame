using Godot;
using Uzay.Sim.Ships;

namespace Uzay.Game;

/// <summary>
/// Kare içi geometriler (CellShapes): biçimli gövde karesi ve biçimli zırhın çizimi. Zırh kodla çizilir (dosya yok):
/// ırk paletinden çelik, sol üst ışık, koyu kontur, köşe perçinleri. Dördü de aynı çokgenden döner.
/// </summary>
public partial class ShipView
{
    /// <summary>Biçimin çokgeni, verilen kare dikdörtgeninde (piksel).</summary>
    internal static Vector2[] ShapePoly(char ch, Rect2 r, float inset = 0f)
    {
        var src = CellShapes.Polygon(ch);
        var pts = new Vector2[src.Count];
        var cen = Vector2.Zero;
        for (int i = 0; i < pts.Length; i++) { pts[i] = r.Position + new Vector2(src[i].X, src[i].Y) * r.Size; cen += pts[i]; }
        if (inset > 0f)
        {
            cen /= pts.Length;
            for (int i = 0; i < pts.Length; i++) { var d = cen - pts[i]; float l = d.Length(); if (l > 0.01f) pts[i] += d / l * Mathf.Min(inset * 1.6f, l * 0.5f); }
        }
        return pts;
    }

    /// <summary>Zırh çeliği: ırk paletinden; üst kademe (nanit) daha koyu ve stil şeritli.</summary>
    internal static (Color Steel, Color Trim) ArmorColors(string look, int tier)
    {
        var pal = TilePalette(look);
        var steel = pal.Plate.Lerp(new Color(0.5f, 0.5f, 0.52f), 0.3f);
        if (tier >= 4) steel = steel.Darkened(0.22f).Lerp(pal.Trim, 0.12f);
        return (steel, pal.Trim);
    }

    /// <summary>Biçimli zırh parçası. <paramref name="mod"/>: yıkık (koyu) ya da editör hayaleti (yeşil/kırmızı) rengi.</summary>
    internal static void DrawShapedArmor(CanvasItem t, Rect2 r, char ch, string look, int tier, Color? mod = null)
    {
        var (steel, trim) = ArmorColors(look, tier);
        Color M(Color c) => mod is { } m ? new Color(c.R * m.R, c.G * m.G, c.B * m.B, c.A * m.A) : c;
        var outer = ShapePoly(ch, r, 1.2f);
        var inner = ShapePoly(ch, r, 4.2f);
        var tex = ShipArt.Tile("plate");
        if (tex is not null)
        {
            var uvs = new Vector2[outer.Length];
            for (int k = 0; k < outer.Length; k++) uvs[k] = (outer[k] - r.Position) / (U * ShipArt.TileCells) + new Vector2(0.31f, 0.17f);
            t.DrawPolygon(outer, new[] { M(ShipArt.TileTint(steel.Darkened(0.18f))) }, uvs, tex);
        }
        else t.DrawColoredPolygon(outer, M(steel.Darkened(0.18f)));
        if (Geometry2D.TriangulatePolygon(inner).Length >= 3) t.DrawColoredPolygon(inner, M(new Color(steel.Lightened(0.06f), tex is null ? 1f : 0.55f)));
        // kenarlar: sol/üst bakan kenar ışıklı, sağ/alt bakan gölgeli (pah etkisi)
        var cen = Vector2.Zero; foreach (var p in outer) cen += p; cen /= outer.Length;
        for (int k = 0; k < outer.Length; k++)
        {
            var a = outer[k]; var b = outer[(k + 1) % outer.Length];
            var n = ((a + b) / 2f - cen).Normalized();
            float lit = -(n.X + n.Y) * 0.7f; // sol üstten ışık
            var ia = inner[k]; var ib = inner[(k + 1) % inner.Length];
            t.DrawLine(ia, ib, M(lit > 0 ? new Color(1f, 1f, 1f, 0.3f * lit) : new Color(0f, 0f, 0f, -0.4f * lit)), 1.6f, true);
            t.DrawLine(a, b, M(new Color(0.07f, 0.06f, 0.06f)), 2f, true);
        }
        if (tier >= 4) for (int k = 0; k < inner.Length; k++) t.DrawLine(inner[k].Lerp(cen, 0.25f), inner[(k + 1) % inner.Length].Lerp(cen, 0.25f), M(new Color(trim, 0.7f)), 1f, true);
        // perçin: ana köşelerde (yay noktalarında değil)
        if (inner.Length <= 5) foreach (var p in inner) t.DrawCircle(p.Lerp(cen, 0.22f), 1.2f, M(new Color(0f, 0f, 0f, 0.5f)));
    }

    private static readonly System.Collections.Generic.Dictionary<string, ImageTexture> ShapeIcons = new();

    /// <summary>Palet/araç düğmesi simgesi: biçimin dolu çizimi (64 px).</summary>
    internal static ImageTexture ShapeIcon(char ch, Color fill)
    {
        string key = ch + fill.ToHtml();
        if (ShapeIcons.TryGetValue(key, out var tex)) return tex;
        const int n = 64, pad = 6;
        var img = Image.CreateEmpty(n, n, false, Image.Format.Rgba8);
        bool In(int x, int y) => x >= pad && y >= pad && x < n - pad && y < n - pad && CellShapes.Contains(ch, (x - pad + 0.5f) / (n - 2 * pad), (y - pad + 0.5f) / (n - 2 * pad));
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                if (!In(x, y)) continue;
                bool edge = !In(x - 2, y) || !In(x + 2, y) || !In(x, y - 2) || !In(x, y + 2);
                bool hi = !edge && (!In(x - 5, y) || !In(x, y - 5));
                img.SetPixel(x, y, edge ? new Color(0.07f, 0.07f, 0.08f) : hi ? fill.Lightened(0.25f) : fill);
            }
        tex = ImageTexture.CreateFromImage(img);
        ShapeIcons[key] = tex;
        return tex;
    }
}
