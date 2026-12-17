using Godot;

namespace Uzay.Game;

/// <summary>All views share the same authored star fields and independent gas banks.</summary>
internal static class DeepSky
{
    internal static void Draw(CanvasItem target, Vector2 size, Vector2 camera, float zoom, int seed,
                              Color tint, float time, bool reduced, bool compact = false)
    {
        if (size.X < 1 || size.Y < 1) return;
        var half = size * .5f;
        var side = Vector2.One * Mathf.Max(size.X, size.Y);
        target.DrawTextureRect(GridArt.Get("pr_night"), new Rect2(half - side * .5f, side), false);
        var eye = new System.Numerics.Vector2(camera.X, camera.Y);
        float density = Mathf.Clamp(size.Y / 880f, .78f, 1.65f);
        float contrast = compact ? .52f : 1;
        float angle = SkyMotion.Phase(seed, 21) * Mathf.Pi;
        Color light = Colors.White.Lerp(tint, .4f);

        void Sheet(string sprite, SkyMotion.Plane plane, uint lane, float alpha, float scale = 1, float turn = 0)
        {
            var (point, pitch) = SkyMotion.Project(plane, eye, zoom, seed, lane, density);
            var origin = half + new Vector2(point.X, point.Y);
            float span = pitch * scale;
            float margin = span * .5f * (Mathf.Abs(Mathf.Cos(turn)) + Mathf.Abs(Mathf.Sin(turn)));
            var extent = new Vector2(span, span);
            var image = GridArt.Get(sprite);
            var color = new Color(light, alpha * contrast);
            var cell = new Rect2(-extent * .5f, extent);
            float x0 = origin.X - pitch * Mathf.Floor((origin.X + margin) / pitch);
            float y0 = origin.Y - pitch * Mathf.Floor((origin.Y + margin) / pitch);
            for (float y = y0; y < size.Y + margin; y += pitch)
            for (float x = x0; x < size.X + margin; x += pitch)
            {
                target.DrawSetTransform(new Vector2(x, y), turn, Vector2.One);
                target.DrawTextureRect(image, cell, false, color);
            }
        }

        Sheet("pr_star_far", SkyMotion.Far, 1, .92f);
        Sheet("pr_veil_bank", SkyMotion.Bank, 2, .76f, 1.16f, angle);
        Sheet("pr_veil_rift", SkyMotion.Rift, 3, .67f, 1.07f, angle - .32f);
        Sheet("pr_star_mid", SkyMotion.Middle, 4, .95f);
        if (!compact)
            Sheet("pr_veil_plume", SkyMotion.Plume, 5, .64f, .95f, angle + .54f);
        float pulse = reduced || compact ? 0 : .063f * Mathf.Sin(time * .87f + angle);
        Sheet("pr_star_near", SkyMotion.Near, 6, .93f + pulse);
        if (!compact) Sheet("pr_drift", SkyMotion.Dust, 7, reduced ? .29f : .64f);
        target.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }
}
