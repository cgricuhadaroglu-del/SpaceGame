using Godot;

namespace Uzay.Game;

/// <summary>North-facing paired lock reserved for a new workboat and returning repair jobs.</summary>
internal static class Drydock
{
    internal static void Draw(CanvasItem layer, Vector2 berth, float heading, float unit,
        double clock, Color accent, bool reduced, float pixels)
    {
        var state = YardCycle.Sample(clock);
        var cycle = new PortCycle(0, (float)clock, state.Lock > 0 ? .5f : 0, 0, 0, state.Door,
            state.Lock, 0, state.Visibility, state.Thrust);
        var scale = Vector2.One * unit;
        bool detail = pixels >= 12;
        float alpha = state.Visibility;
        var hull = new Color(Colors.White, alpha);
        var steel = Colors.White.Lerp(accent, .17f);
        var trim = new Color(steel, alpha);
        float x = 32 + state.Ship;
        layer.DrawSetTransform(berth, heading, scale);
        void Image(string id, float u, float v, float w, float h, Color tint) =>
            layer.DrawTextureRect(GridArt.Get(id), new Rect2(u, v, w, h), false, tint);
        BerthHangar.Deck(layer, cycle, accent, null);
        if (detail)
        {
            BerthHangar.Drives(layer, berth, heading, unit, cycle, reduced);
            layer.DrawSetTransform(berth, heading, scale);
        }
        // The 160×96 vessel sits between two tracks. At launch only the
        // moving hull, both installed panels and the windows leave the tracks.
        for (int side = -1; side <= 1; side += 2)
        {
            float y = side < 0 ? -72 : 48;
            Image("pr_drydock_rail", 7, y, 192, side * 24, steel);
        }
        if (state.Thrust > .005f)
        {
            float length = state.Thrust * 53;
            float height = length * GridArt.Get("traffic_jet").GetHeight() / GridArt.Get("traffic_jet").GetWidth();
            for (int jet = -11; jet <= 11; jet += 22)
                Image("traffic_jet", x - length + 3, jet - height * .5f, length, height,
                    new Color(Colors.White, state.Thrust * alpha));
        }
        Image("pr_drydock_keel", x, -48, 160, 96, hull);
        for (int side = -1; side <= 1; side += 2)
        {
            var lift = state.Panel(side);
            bool loaded = lift.Towing > 0;
            float py = side < 0 ? -47 : 15;
            if (lift.Scorch > 0)
                Image("pr_drydock_burn", x + 30, py, 96, side * 32, new Color(Colors.White, lift.Scorch * alpha));
            if (!loaded || lift.Visible > 0)
                Image("pr_drydock_panel", loaded ? 62 + lift.X : x + 30,
                    py + (loaded ? side * lift.Y : 0), 96, side * 32,
                    loaded ? new Color(steel, lift.Visible) : trim);
            if (lift.Visible > 0)
            {
                float u = 88 + lift.X, v = side * (53 + lift.Y);
                if (detail && lift.Y > 2)
                {
                    float length = 27;
                    var jet = GridArt.Get("traffic_jet");
                    float cross = length * jet.GetHeight() / jet.GetWidth();
                    Image("traffic_jet", u + 54, v - cross * .5f, -length, cross, new Color(Colors.White,lift.Visible));
                }
                Image("pr_drydock_mule", u, v - 21, 56, side * 42, new Color(Colors.White,lift.Visible));
            }
            if (!detail) continue;
            // Five fixed heat marks. The welder follows the same smooth travel
            // function as the contact points, then parks behind the stern.
            float seamY = side * 36;
            float seamX = 46 + 116 * state.Rail;
            for (int i = 0; i < 5; i++)
            {
                float glow = state.Afterheat(i);
                if (glow <= 0) continue;
                float contactX = 46 + 116 * YardCycle.Sample((.488 + i * .03) * YardCycle.Period).Rail;
                Image("pr_quay_seam", contactX - 8, seamY - 8, 16, 16,
                    new Color(Colors.White, (reduced ? .36f : .95f) * glow));
            }
            Image("pr_drydock_head", seamX - 14, side < 0 ? -76 : 34, 28, 42 * side, steel);
            if (state.Weld > 0)
                Image("pr_bot_arc", seamX - 22, seamY - 22, 44, 44, new Color(Colors.White,
                    state.Weld * (reduced ? .32f : .85f + .14f * Mathf.Sin((float)clock * 22))));
        }
        if (state.Power > 0)
            Image("pr_drydock_window", x + 104, -16, 32, 32, new Color(Colors.White,state.Power * alpha));
        BerthHangar.Foreground(layer, cycle, accent);
        layer.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }
}
