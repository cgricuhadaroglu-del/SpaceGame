using Godot;

namespace Uzay.Game;

/// <summary>Six authored stellar layers. The caller supplies simulation time and the photosphere radius.</summary>
internal static class StellarArt
{
    internal static void Draw(CanvasItem layer, Vector2 center, float radius, string type,
        Color tint, float seconds, bool reduced, bool compact = false)
    {
        if (radius <= 0 || tint.A <= 0) return;

        // The colour of the outer gas is cooler than the bright convection fronts.
        (Color gas, Color surface, Color hot, float phase) = type switch
        {
            "red"    => (new Color(0xff284bff), new Color(0xff4939ff), new Color(0xffb16aff), 2.8f),
            "orange" => (new Color(0xff4e19ff), new Color(0xff791cff), new Color(0xffdc64ff), 1.2f),
            "yellow" => (new Color(0xff8d15ff), new Color(0xffad25ff), new Color(0xfffbacff), 0f),
            "white"  => (new Color(0x91bcffff), new Color(0xb3d5ffff), new Color(0xfffceaff), 4.5f),
            "blue"   => (new Color(0x475cffff), new Color(0x4c9affff), new Color(0x99faffff), 5.5f),
            _        => (tint.Darkened(.18f), tint, tint.Lightened(.65f), 0f)
        };
        surface = surface.Lerp(tint, .17f);
        var light = hot.Lerp(Colors.White, .56f);
        float rotation = phase + seconds * .026f;
        float swell = reduced || compact ? 0 : Mathf.Sin(seconds * 1.42f + phase);
        float flare = reduced || compact ? 0 : Mathf.Sin(seconds * 2.04f + phase + .7f);

        void Plate(string key, float size, float angle, Color colour, float opacity)
        {
            float r = radius * size;
            layer.DrawSetTransform(center, angle, Vector2.One);
            layer.DrawTextureRect(GridArt.Get(key), new Rect2(-r, -r, r * 2, r * 2),
                false, new Color(colour, opacity * tint.A));
        }

        Plate("pr_sol_corona", 1.5f, -rotation, gas, reduced ? .64f : .93f);
        Plate("pr_sol_loop", 1.5f + .042f * swell, rotation * 1.6f, hot.Lerp(gas, .25f),
            reduced ? .6f : .84f + .1f * flare);
        Plate("pr_sol_skin", 1, rotation, surface, 1);
        if (!compact)
            Plate("pr_sol_granules", .97f, .82f + rotation * .58f, hot, .47f - .07f * swell);
        Plate("pr_sol_granules", 1, rotation, hot, compact ? .79f : .85f + .08f * swell);
        Plate("pr_sol_umbra", 1, rotation, gas, compact ? .9f : .78f);
        if (!compact)
            Plate("pr_sol_flash", 1, rotation, light, reduced ? .49f : .72f + .17f * flare);
        layer.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }
}
