using Godot;

namespace Uzay.Game;

/// <summary>Two leaves and their locking pawls retract into the bulkhead.</summary>
internal static class DeckHatch
{
    internal const float Width = .80f;
    private static readonly Color Danger = new("ff5147");
    private static readonly Color Approach = new("ffbd54");
    private static readonly Color Clear = new("6affae");

    internal static void Draw(CanvasItem layer, Vector2 center, float angle, float width,
                              float open, bool alert, Color idle)
    {
        if (width <= 0) return;
        open = Mathf.Clamp(open, 0, 1);
        // The first part of the stroke releases the pawls. The last part
        // keeps the aperture clear while a worker and their load cross it.
        // All travel derives from one clocked value, including on a reversal.
        float approach = Mathf.SmoothStep(0, .18f, open);
        float travel = Mathf.SmoothStep(.06f, .79f, open);
        float clear = Mathf.SmoothStep(.55f, .8f, open);
        var lamps = alert ? Danger : idle.Lerp(Approach, approach).Lerp(Clear, clear);
        var frame = new Rect2(-64, -12, 128, 24);
        layer.DrawSetTransform(center, angle, Vector2.One * (width / 128f));
        if (approach > 0)
            layer.DrawTextureRect(GridArt.Get("pr_hatch_sensor"), new Rect2(-64, -32, 128, 64),
                                  false, new Color(lamps, .83f * approach));
        layer.DrawTextureRect(GridArt.Get("airlock_frame"), frame, false);
        if (travel > 0)
            layer.DrawTextureRect(GridArt.Get("pr_hatch_sill"), new Rect2(-48, -7, 96, 14),
                                  false, new Color(lamps, .8f * travel));
        // A 96 px aperture matches the 0.60-cell crossing in the simulation.
        // Crop the same moving leaf at its pocket instead of scaling the art.
        float visible = 48f * (1f - travel);
        if (visible > .01f)
        {
            var panels = GridArt.Get("airlock_panels");
            var tint = alert ? new Color("ff9d8d") : Colors.White;
            layer.DrawTextureRectRegion(panels, new Rect2(-48, -7, visible, 14),
                new Rect2(48 - visible, 0, visible, 14), tint);
            layer.DrawTextureRectRegion(panels, new Rect2(48 - visible, -7, visible, 14),
                new Rect2(48, 0, visible, 14), tint);
        }
        // Once the pawls are fully retracted the fixed lamps cover them.
        if (open > 0 && travel < 1)
        {
            var pawl = GridArt.Get("pr_hatch_bolt");
            float x = 21 + 6 * approach + 27 * travel;
            var tint = new Color(Colors.White, approach * (1 - clear));
            layer.DrawTextureRect(pawl, new Rect2(-x - 6, -6, 12, 12), false, tint);
            layer.DrawTextureRect(pawl, new Rect2( x - 6, -6, 12, 12), false, tint);
        }
        layer.DrawTextureRect(GridArt.Get("airlock_lamps"), frame, false, lamps);
        layer.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }
}
