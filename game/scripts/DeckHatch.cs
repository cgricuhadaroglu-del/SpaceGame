using Godot;

namespace Uzay.Game;

/// <summary>Two leaves retract into the bulkhead. The rail and indicators stay fixed.</summary>
internal static class DeckHatch
{
    internal const float Width = .80f;
    internal static void Draw(CanvasItem layer, Vector2 center, float angle, float width,
                              float open, bool alert, Color idle)
    {
        if (width <= 0) return;
        open = Mathf.Clamp(open, 0, 1);
        var frame = new Rect2(-64, -12, 128, 24);
        var lamps = alert ? new Color("ff5147") : open > .05f ? new Color("6affae") : idle;
        layer.DrawSetTransform(center, angle, Vector2.One * (width / 128f));
        layer.DrawTextureRect(GridArt.Get("airlock_frame"), frame, false);
        // A 96 px aperture matches the 0.60-cell crossing in the simulation.
        // Crop the same moving leaf at its pocket instead of scaling the art.
        float visible = 48f * (1f - open * open * (3f - 2f * open));
        if (visible > .01f)
        {
            var panels = GridArt.Get("airlock_panels");
            var tint = alert ? new Color("ff9d8d") : Colors.White;
            layer.DrawTextureRectRegion(panels, new Rect2(-48, -7, visible, 14),
                new Rect2(48 - visible, 0, visible, 14), tint);
            layer.DrawTextureRectRegion(panels, new Rect2(48 - visible, -7, visible, 14),
                new Rect2(48, 0, visible, 14), tint);
        }
        layer.DrawTextureRect(GridArt.Get("airlock_lamps"), frame, false, lamps);
        layer.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }
}
