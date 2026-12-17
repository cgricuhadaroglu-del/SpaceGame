using Godot;

namespace Uzay.Game;

/// <summary>İkiz kilit hücrelerine bağlı hangar. Yerel +X, iskelenin dış yönüdür.</summary>
internal static class BerthHangar
{
    private static readonly Rect2 Footprint = new(-96, -64, 128, 128);

    internal static void Deck(CanvasItem layer, PortCycle cycle, Color accent, string? kind)
    {
        layer.DrawTextureRect(GridArt.Get("pr_bay_pit"), Footprint, false);
        if (kind is not null && cycle.Door > 0f && cycle.Door < 1f)
            BerthCargo.Parked(layer, cycle, accent, kind);
        // The shutter slides under the armour. A negative texture height
        // mirrors the opposite leaf inside its own destination rectangle.
        var door = GridArt.Get("pr_bay_shutter");
        float stroke = cycle.Door * 30f;
        layer.DrawTextureRect(door, new Rect2(-84, -32 - stroke, 104, 32), false);
        layer.DrawTextureRect(door, new Rect2(-84, stroke, 104, -32), false);
        layer.DrawTextureRect(GridArt.Get("pr_bay_casing"), Footprint, false, Colors.White.Lerp(accent, .35f));

        var signal = cycle.Docked ? new Color("4cff98") :
            cycle.Door > 0f && cycle.Door < 1f ? new Color("ffb52a") : new Color("4fdcff");
        float pulse = .5f + .5f * Mathf.Sin(cycle.Time * 8f + cycle.Index);
        layer.DrawTextureRect(GridArt.Get("pr_bay_lights"), Footprint, false,
            new Color(signal, cycle.Docked ? 1f : .68f + .32f * pulse));
    }

    internal static void Drives(CanvasItem layer, Vector2 berth, float heading, float unit,
                                PortCycle cycle, bool reduced)
    {
        var piston = GridArt.Get("pr_quay_lock");
        var rotor = GridArt.Get("pr_quay_roller");
        var bulbs = GridArt.Get("pr_quay_gauge");
        float stroke = 10f*cycle.Door + 7f*cycle.Clamp;
        var local = Vector2.One*unit;
        for(int side=-1;side<=1;side+=2)
        {
            layer.DrawSetTransform(berth,heading,local);
            layer.DrawTextureRect(piston,new Rect2(-46+stroke,side*46-10,48,20),false);
            var hub = berth + new Vector2(-28,side*46).Rotated(heading)*unit;
            layer.DrawSetTransform(hub,heading+side*stroke*.176f,local);
            layer.DrawTextureRect(rotor,new Rect2(-12,-12,24,24),false);
            layer.DrawSetTransform(berth,heading,local);
            var state = cycle.Clamp==1 ? new Color("76ffac") :
                        cycle.Door==1 ? new Color("ffb336") : new Color("70ecff");
            float power = reduced ? .72f : .74f+.21f*Mathf.Sin(cycle.Time*4)*cycle.Door;
            layer.DrawTextureRect(bulbs,new Rect2(-13,side*57-4,20,8),false,new Color(state,power));
        }
    }

    internal static void Foreground(CanvasItem layer, PortCycle cycle, Color accent)
    {
        // First extend the rods clear of the pylons, then press the jaws in.
        var grip = GridArt.Get("pr_bay_clamp");
        float x = -5f + 15f * Mathf.SmoothStep(0f, .58f, cycle.Clamp);
        float gap = 36f - 25f * Mathf.SmoothStep(.28f, 1f, cycle.Clamp);
        var tint = Colors.White.Lerp(accent, .16f);
        layer.DrawTextureRect(grip, new Rect2(x, -gap - 28, 56, 28), false, tint);
        layer.DrawTextureRect(grip, new Rect2(x, gap, 56, -28), false, tint);
    }
}
