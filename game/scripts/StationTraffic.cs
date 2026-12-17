using Godot;

namespace Uzay.Game;

/// <summary>Decorative port vessels. The station owns the path, timing and clearance.</summary>
internal static class StationTraffic
{
    // WorldDecor uses nearest filtering to preserve pixel art. Select a cached
    // downsample for these small moving hulls without changing the whole canvas.
    private static readonly ImageTexture?[,] Hulls = new ImageTexture?[3, 5];

    private static ImageTexture Hull(int index, string name, float width)
    {
        int level = width switch { >= 226 => 0, >= 113 => 1, >= 57 => 2, >= 28 => 3, _ => 4 };
        if (Hulls[index, level] is { } cached) return cached;
        var source = GridArt.Get(name);
        if (level == 0) return Hulls[index, level] = source;
        using var image = source.GetImage();
        image.Resize(image.GetWidth() >> level, image.GetHeight() >> level, Image.Interpolation.Trilinear);
        return Hulls[index, level] = ImageTexture.CreateFromImage(image);
    }

    // All three 160 × 96 illustrations face +X. Outlet coordinates refer to
    // the authored SVG viewBox, so the plumes stay seated while turning.
    internal static void Draw(CanvasItem layer, Vector2 center, float heading, float radius,
                              int lane, float seconds, float docked, float opacity = 1f)
    {
        int index = lane % 3;
        var (name, span, outlet, offset) = index switch
        {
            1 => ("traffic_freighter", .485f, 8f, 26f),
            2 => ("traffic_tug",       .390f, 8f, 18f),
            _ => ("traffic_courier",   .425f, 12f, 24f)
        };
        float pixels = radius * span * layer.GetGlobalTransformWithCanvas().X.Length();
        var hull = Hull(index, name, pixels);
        var exhaust = GridArt.Get("traffic_jet");
        var throttle = Mathf.Clamp(1f - docked, 0f, 1f);
        var scale = Vector2.One * (radius * span / 160f);
        layer.DrawSetTransform(center, heading, scale);
        if (throttle > .01f)
        {
            float length = 8f + throttle * (36f + 4f * Mathf.Sin(seconds * 9f + lane));
            var jet = new Rect2(outlet - 79f - length, -offset - 11f, length, 22f);
            var tint = new Color(Colors.White, opacity * throttle);
            layer.DrawTextureRect(exhaust, jet, false, tint);
            jet.Position += new Vector2(0f, 2f * offset);
            layer.DrawTextureRect(exhaust, jet, false, tint);
        }
        layer.DrawTextureRect(hull, new Rect2(-80, -48, 160, 96), false, new Color(Colors.White, opacity));
        layer.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }
}
