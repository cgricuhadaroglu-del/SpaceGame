using Godot;

namespace Uzay.Game;

/// <summary>Gas drifts behind the flight layer. The simulation owns the fixed hazard boundary.</summary>
internal static class NebulaArt
{
    // Weather is a separate, thinner layer. Its edge can overlap an ion
    // field, so its brighter threads never cover the whole volume.
    internal static void Fog(CanvasItem layer, Vector2 center, float radius, int seed, float seconds)
    {
        float angle = (seed & 15) * Mathf.Pi / 8;
        var frame = new Rect2(-radius, -radius, radius * 2, radius * 2);
        layer.DrawSetTransform(center, angle + .009f * seconds, Vector2.One);
        layer.DrawTextureRect(GridArt.Get("pr_gas_veil"), frame, false, new Color(.56f, .72f, 1, .39f));
        layer.DrawSetTransform(center, angle - .014f * seconds, Vector2.One);
        layer.DrawTextureRect(GridArt.Get("pr_veil_plume"), frame, false, new Color(.89f, .98f, 1, .84f));
        layer.DrawSetTransform(center, angle + 2.4f, Vector2.One);
        layer.DrawTextureRect(GridArt.Get("pr_veil_bank"), frame, false, new Color(.76f, .86f, 1, .86f));
        layer.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    internal static void Draw(CanvasItem layer, Vector2 center, float radius, bool ion, float seconds,
        int seed, bool reduced, bool compact = false)
    {
        if (radius <= 0f) return;

        // Keep chart and flight orientation in sync, independent of the camera or frame rate.
        float bearing = (seed & 15) * (Mathf.Tau / 16f) + (ion ? 0f : Mathf.Pi / 2f);
        float phase = (seed & 255) * .127f;
        float drift = compact ? 0f : Mathf.Sin(seconds * .16f + phase);
        float rise = compact ? 0f : Mathf.Sin(seconds * .23f - phase);
        float pulse = compact || reduced ? 0f : Mathf.Sin(seconds * .83f + phase);
        float light = reduced ? .68f : 1f;
        var offset = new Vector2(drift, rise) * (radius * .012f);
        var frame = new Rect2(-radius, -radius, 2f * radius, 2f * radius);

        layer.DrawSetTransform(center - offset, bearing, Vector2.One);
        layer.DrawTextureRect(GridArt.Get("pr_gas_veil"), frame, false,
            ion ? new Color(.32f, .32f, .91f, .55f) : new Color(.88f, .26f, .15f, .52f));
        layer.DrawSetTransform(center, bearing, Vector2.One);
        layer.DrawTextureRect(GridArt.Get("pr_gas_well"), frame, false,
            ion ? new Color(.025f, .045f, .17f, .78f) : new Color(.12f, .03f, .08f, .74f));

        // Keep the bright rim and its recessed face together as the nearer bank moves.
        layer.DrawSetTransform(center + offset, bearing, Vector2.One);
        layer.DrawTextureRect(GridArt.Get("pr_gas_shoal"), frame, false,
            ion ? new Color(.19f, .78f, 1f, .64f) : new Color(1f, .63f, .27f, .67f));
        layer.DrawTextureRect(GridArt.Get(ion ? "pr_gas_ion" : "pr_gas_dust"), frame, false,
            new Color(1f, 1f, 1f, (.59f + .08f * pulse) * light));

        if (!compact)
        {
            // A current of ion knots follows the gas with slight differential drift.
            layer.DrawSetTransform(center + offset * 2.25f, bearing + .012f * rise, Vector2.One);
            var knots = ion ? new Color(.49f, .94f, 1f) : new Color(1f, .73f, .42f);
            layer.DrawTextureRect(GridArt.Get("pr_drift_shoal"), frame, false,
                new Color(knots, (.51f + .13f * pulse) * light));
            layer.DrawSetTransform(center + offset * 1.65f, bearing, Vector2.One);
            var tint = ion ? new Color(.64f, .99f, 1f) : new Color(1f, .85f, .52f);
            layer.DrawTextureRect(GridArt.Get("pr_gas_motes"), frame, false,
                new Color(tint, (.81f + .12f * pulse) * light));
        }
        layer.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
    }
}
