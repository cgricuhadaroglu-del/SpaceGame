using Godot;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>Uçuş ve tayfa planında yalnızca teslimat sırasında eldeki gerçek yükü gösterir.</summary>
internal static class CourierArt
{
    internal static void DrawLoad(CanvasItem layer, CrewAgent courier, Vector2 center, float suitHeight)
    {
        string? sprite = (courier.Task, courier.Carry) switch
        {
            (2, 1) => "carry_ammo",
            (2, 2) => "carry_cell",
            (2, 3) => "carry_missile",
            (6, 4) => "crate",
            _ => null
        };
        if (sprite == null) return;
        var facing = new Vector2(courier.Facing.X, courier.Facing.Y);
        if (facing.LengthSquared() < .01f) facing = Vector2.Right;
        // Yük kapıdan geçerken omuz genişliğini aşmaz. Elden ayrılmadan yön değiştirir.
        float side = suitHeight * (courier.Carry == 4 ? .72f : .96f);
        var grip = center + facing * (.31f * suitHeight + .41f * side);
        layer.DrawSetTransform(grip, facing.Angle(), Vector2.One);
        layer.DrawTextureRect(GridArt.Get(sprite), new Rect2(-side / 2, -side / 2, side, side), false);
        layer.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }
}
