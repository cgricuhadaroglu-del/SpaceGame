using Godot;

namespace SpaceNext;

public static partial class Hooks
{
    // Frame and lamps use the same 128 x 60 coordinate space. Only the
    // exposed portion of each 36 x 38 panel moves, without stretching it.
    static void DrawHatch(CanvasItem layer, Vector2 center, float angle, float width,
        float open, bool alert, Color accent)
    {
        open = Mathf.Clamp(open, 0, 1);
        float scale = width / 128f;
        var frame = new Rect2(-64, -30, 128, 60);
        var lamps = alert ? new Color("ff4b3f") : open > .05f ? new Color("57ff9d") : accent;
        layer.DrawSetTransform(center, angle, Vector2.One * scale);
        layer.DrawTextureRect(GridTexture("airlock_frame"), frame, false);
        float visible = 36 * (1 - open);
        if (visible > .01f)
        {
            var panels = GridTexture("airlock_panels");
            var tint = alert ? new Color("ff8d81") : Colors.White;
            layer.DrawTextureRectRegion(panels, new Rect2(-36, -19, visible, 38),
                new Rect2(36 - visible, 0, visible, 38), tint);
            layer.DrawTextureRectRegion(panels, new Rect2(36 - visible, -19, visible, 38),
                new Rect2(36, 0, visible, 38), tint);
        }
        layer.DrawTextureRect(GridTexture("airlock_lamps"), frame, false, lamps);
        layer.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    // The engine provides the actual per-door progress and danger state. A warning
    // must remain visible even while a repair team is crossing the threshold.
    public static void Hatch196(CanvasItem target, Vector2 a, Vector2 b, float open, bool gate, bool locked)
    {
        var span = b - a;
        if (span.LengthSquared() < .0001f) return;
        DrawHatch(target, (a + b) * .5f, span.Angle(), DeckUnit * (gate ? .98f : .86f),
            open, locked, new Color("70d7ff"));
    }
}
