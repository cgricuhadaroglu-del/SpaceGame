namespace Uzay.Game;

/// <summary>Çekirdek (System.Numerics, dünya birimi) ↔ Godot (piksel) dönüşümleri.</summary>
public static class Units
{
    /// <summary>1 hücre = 1 dünya birimi = bu kadar piksel (sanat hattında @1x sprite ölçüsü).</summary>
    public const float PixelsPerUnit = 16f;

    public static Godot.Vector2 ToPixels(System.Numerics.Vector2 v) => new(v.X * PixelsPerUnit, v.Y * PixelsPerUnit);
    public static System.Numerics.Vector2 ToWorld(Godot.Vector2 v) => new(v.X / PixelsPerUnit, v.Y / PixelsPerUnit);
}
