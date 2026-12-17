using Godot;

namespace Uzay.Game;

/// <summary>Two leaves and their locking pawls retract into the bulkhead.</summary>
internal static class DeckHatch
{
    internal const float Width = .80f;
    private static readonly Color Danger = new("ff7859");
    private static readonly Color Approach = new("ffe3a0");
    private static readonly Color Clear = new("78f5cc");

    internal static void Draw(CanvasItem layer, Vector2 center, float angle, float width,
                              float open, bool alert, Color idle, bool armourGate = false)
    {
        if (width <= 0) return;
        open = Mathf.Clamp(open, 0, 1);
        // The engine's crew proximity value owns the entire stroke, including
        // reversals. There is no independent timer to drift during a pause.
        float approach = Mathf.SmoothStep(0, .26f, open);
        float travel = Mathf.SmoothStep(.02f, .84f, open);
        float clear = Mathf.SmoothStep(.52f, .86f, open);
        var lamps = alert ? Danger : idle.Lerp(Approach, approach).Lerp(Clear, clear);
        var frame = new Rect2(-64, -12, 128, 24);
        layer.DrawSetTransform(center, angle, Vector2.One * (width / 128f));
        if (armourGate)
        {
            if (approach > 0)
                layer.DrawTextureRect(GridArt.Get("pr_hatch_sensor"), new Rect2(-64, -32, 128, 64),
                                      false, new Color(alert ? Approach : lamps, .68f * approach));
            layer.DrawTextureRect(GridArt.Get("airlock_frame"), frame, false);
        }
        else
        {
            // Floor lights move away from the opening as the seal retracts.
            // Reserve the warning colour for the two jamb indicators.
            if (approach > 0)
            {
                var guides = GridArt.Get("pr_hatch_guides");
                var signal = new Color(alert ? Approach : lamps, .68f * approach);
                float offset = 7f * travel;
                layer.DrawTextureRectRegion(guides, new Rect2(-64, -44 - offset, 128, 40),
                    new Rect2(0, 20, 128, 40), signal);
                layer.DrawTextureRectRegion(guides, new Rect2(-64, 4 + offset, 128, 40),
                    new Rect2(0, 68, 128, 40), signal);
            }
            var rail = GridArt.Get("pr_hatch_rail");
            layer.DrawTextureRectRegion(rail, new Rect2(-64, -9, 128, 18), new Rect2(0, 55, 128, 18));
        }
        if (travel > 0)
            layer.DrawTextureRect(GridArt.Get("pr_hatch_sill"), new Rect2(-48, -7, 96, 14),
                                  false, new Color(alert ? Approach : lamps, (armourGate ? .65f : .40f) * travel));
        // The opening spans a fixed 96 units (0.60 cells, 0.72 for armour).
        // Crop each moving leaf at its pocket, preserving all tile proportions.
        float visible = 48f * (1f - travel);
        if (visible > .01f)
        {
            var panels = GridArt.Get(armourGate ? "airlock_panels" : "pr_hatch_panes");
            float seam = panels.GetWidth() * .5f;
            float depth = armourGate ? 14f : 16f;
            float top = (panels.GetHeight() - depth) * .5f;
            layer.DrawTextureRectRegion(panels, new Rect2(-48, -.5f * depth, visible, depth),
                new Rect2(seam - visible, top, visible, depth));
            layer.DrawTextureRectRegion(panels, new Rect2(48 - visible, -.5f * depth, visible, depth),
                new Rect2(seam, top, visible, depth));
        }
        if (open > 0 && travel < 1)
        {
            var pawl = GridArt.Get("pr_hatch_bolt");
            float x = 21 + 6 * approach + 27 * travel;
            float side = armourGate ? 12f : 8f;
            var tint = new Color(Colors.White, approach * (1 - clear));
            layer.DrawTextureRect(pawl, new Rect2(-x - side * .5f, -side * .5f, side, side), false, tint);
            layer.DrawTextureRect(pawl, new Rect2( x - side * .5f, -side * .5f, side, side), false, tint);
        }
        layer.DrawTextureRect(GridArt.Get("airlock_lamps"), frame, false, lamps);
        layer.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }
}
