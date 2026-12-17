using Godot;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>Tayfa, hareketli botlar ve gerçekten elde taşınan yükler aynı 16×16 ölçeği kullanır.</summary>
internal static class CourierArt
{
    private static readonly Rect2 Body = new(-8, -8, 16, 16);

    private static float Axis(float heading) => Mathf.Round(heading / (Mathf.Pi * .5f)) * (Mathf.Pi * .5f);

    internal static void DrawCrew(CanvasItem layer, CrewAgent agent, Vector2 center, float size)
    {
        var trim = agent.Role switch
        {
            CrewRole.Hauler => new Color("ffbc52"),
            CrewRole.Engineer => new Color("49d6ff"),
            CrewRole.Gunner => new Color("ff6651"),
            _ => Colors.White
        };
        int step = agent.Path == null ? 0 : (int)(agent.Walk * 5f) & 3;
        DrawSuit(layer, center, size, Mathf.Atan2(agent.Facing.Y, agent.Facing.X), trim, step);
    }

    internal static void DrawSuit(CanvasItem layer, Vector2 center, float size, float angle, Color trim, int step = 0)
    {
        layer.DrawSetTransform(center, Axis(angle), Vector2.One * (size / 16));
        if (step is 1 or 3)
        {
            var boot = GridArt.Get("suit_boot");
            int stride = step == 1 ? 5 : -5;
            layer.DrawTextureRect(boot, new Rect2(-4 + stride, -6, 8, 4), false);
            layer.DrawTextureRect(boot, new Rect2(-4 - stride, 2, 8, 4), false);
        }
        layer.DrawTextureRect(GridArt.Get("suit"), Body, false);
        layer.DrawTextureRect(GridArt.Get("suit_trim"), Body, false, trim);
        layer.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    internal static void DrawLoad(CanvasItem layer, CrewAgent courier, Vector2 center, float suitHeight)
    {
        string? sprite = (courier.Task, courier.Carry) switch
        {
            (2, 1) => "carry_ammo",
            (2, 2) => "carry_cell",
            (2, 3) => "carry_missile",
            (6, 4) => "carry_crate",
            _ => null
        };
        if (sprite == null) return;
        var heading = Mathf.Atan2(courier.Facing.Y, courier.Facing.X);
        layer.DrawSetTransform(center, Axis(heading), Vector2.One * (suitHeight / 16));
        layer.DrawTextureRect(GridArt.Get(sprite), new Rect2(6, -8, 16, 16), false);
        layer.DrawTextureRect(GridArt.Get("suit_gloves"), new Rect2(3, -8, 8, 16), false);
        layer.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }
}
