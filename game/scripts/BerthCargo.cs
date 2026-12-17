using Godot;

namespace Uzay.Game;

/// <summary>İskele vinci görsel trafikle aynı saati kullanır. Pazar stoğuna dokunmaz.</summary>
internal static class BerthCargo
{
    // The station and ship mounts share the same local axes when the lock is latched.
    // Draw only the owner of the current load, even when the transfer direction reverses.
    internal static void Manifest(CanvasItem layer, PortCycle cycle, string kind, Color accent)
    {
        if (HoistCycle.Sample(cycle.Index, cycle.Transfer).Mount == CargoMount.Vessel)
            Parcel(layer, kind, accent, 0f, 0f, cycle.Visibility);
    }

    private static void Parcel(CanvasItem layer, string kind, Color accent, float x, float lift, float alpha)
    {
        var goods = kind switch
        {
            "mining" => "pr_hoist_ore",
            "forge" => "pr_hoist_alloy",
            "farm" => "pr_hoist_seed",
            "refinery" => "pr_hoist_tanks",
            "factory" or "alien" => "pr_hoist_core",
            _ => "pr_hoist_parcel"
        };
        var frame = GridArt.Get("pr_hoist_tray");
        float scale = 1 + .08f * lift;
        var seat = new Rect2(x - 18 * scale, -15 * scale, 36 * scale, 30 * scale);
        var shadow = seat;
        shadow.Position += Vector2.One * (1f + 3f * lift);
        layer.DrawTextureRect(frame, shadow, false, new Color(0f, .015f, .05f, .66f * alpha));
        layer.DrawTextureRect(frame, seat, false, new Color(Colors.White.Lerp(accent, .19f), alpha));
        layer.DrawTextureRect(GridArt.Get(goods), new Rect2(x - 13 * scale, -11 * scale,
            26 * scale, 22 * scale), false, new Color(Colors.White, alpha));
    }

    // Partial opening reveals the resting carriage beneath both shutters.
    internal static void Parked(CanvasItem layer, PortCycle cycle, Color accent, string kind) =>
        Carriage(layer, cycle, HoistCycle.Home, kind, accent);

    internal static void Draw(CanvasItem layer, PortCycle cycle, float targetX, string kind, Color accent)
    {
        if (cycle.Door >= 1) Carriage(layer, cycle, targetX, kind, accent);
    }

    private static void Carriage(CanvasItem layer, PortCycle cycle, float targetX, string kind, Color accent)
    {
        var pose = HoistCycle.Sample(cycle.Index, cycle.Transfer);
        float x = pose.Carriage(targetX);
        Rails(layer, x);
        if (pose.Mount != CargoMount.Vessel)
            Parcel(layer, kind, accent, x, pose.Lift, 1f);
        Gripper(layer, pose, x, cycle.Time);
        if (pose.Scan > 0)
        {
            // Detector shoes slide on top of both jaws. The cargo, not the
            // visitor, controls the inspection pass, including reverse travel.
            float readHead = x + Mathf.Lerp(-11,11,pose.Reach);
            layer.DrawTextureRect(GridArt.Get("pr_quay_scanner"),
                new Rect2(readHead-6,-21,12,42),false,new Color(Colors.White,pose.Scan));
        }
    }

    private static void Rails(CanvasItem layer, float x)
    {
        // Five nesting sections. The carry head travels along the first runner
        // before pulling out the four extensions. No individual tile stretches.
        var rail = GridArt.Get("pr_hoist_rail");
        float stroke = Mathf.Max(0, x + 7) * .25f;
        for (int i = stroke > 0 ? 4 : 0; i >= 0; i--)
        {
            float start = -78 + i * stroke;
            layer.DrawTextureRect(rail, new Rect2(start, -26, 54, 6), false);
            layer.DrawTextureRect(rail, new Rect2(start, 20, 54, -6), false);
        }
    }

    private static void Gripper(CanvasItem layer, HoistCycle pose, float x, float time)
    {
        float gap = 20f - 6f * pose.Grip + pose.Lift;
        var jaw = GridArt.Get("pr_hoist_jaw");
        layer.DrawTextureRect(jaw, new Rect2(x - 20, -gap - 9, 26, 9), false);
        layer.DrawTextureRect(jaw, new Rect2(x - 20, gap, 26, -9), false);
        layer.DrawTextureRect(GridArt.Get("pr_hoist_motor"), new Rect2(x - 28, -27, 14, 54), false);
        var shoe = GridArt.Get("pr_hoist_shoe");
        layer.DrawTextureRect(shoe, new Rect2(x - 32, -29, 22, 12), false);
        layer.DrawTextureRect(shoe, new Rect2(x - 32, 17, 22, -12), false);
        var lamp = pose.Grip >= .99f ? new Color("6dffbd") : new Color("ffad41");
        float pulse = .85f + .15f * Mathf.Sin(time * 7);
        layer.DrawTextureRect(GridArt.Get("pr_hoist_lamp"), new Rect2(x - 24, -2, 6, 4), false,
            new Color(lamp, pulse));
    }
}
