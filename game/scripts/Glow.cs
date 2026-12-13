using Godot;

namespace Uzay.Game;

/// <summary>
/// Yumuşak ışık dokuları (sanat turu v0.44): sert daire yerine merkezden sönen hale, uzun ışık çizgisi ve halka.
/// Toplamalı (additive) katmanlarda kullanılır; dokular bir kez üretilir, hepsi tek çizim çağrısıdır.
/// </summary>
public static class Glow
{
    private static Texture2D? _soft, _hot, _ring;

    private static Texture2D Radial(float[] offsets, Color[] colors, int size = 128)
    {
        var g = new Gradient { Offsets = offsets, Colors = colors };
        return new GradientTexture2D
        {
            Gradient = g, Width = size, Height = size, Fill = GradientTexture2D.FillEnum.Radial,
            FillFrom = new Vector2(0.5f, 0.5f), FillTo = new Vector2(1f, 0.5f),
        };
    }

    /// <summary>Geniş, yumuşak hale.</summary>
    public static Texture2D Soft => _soft ??= Radial(new[] { 0f, 0.25f, 0.6f, 1f },
        new[] { new Color(1, 1, 1, 1f), new Color(1, 1, 1, 0.55f), new Color(1, 1, 1, 0.12f), new Color(1, 1, 1, 0f) });
    /// <summary>Sıcak çekirdek: ortası dolu, kenarı hızlı söner.</summary>
    public static Texture2D Hot => _hot ??= Radial(new[] { 0f, 0.45f, 0.75f, 1f },
        new[] { new Color(1, 1, 1, 1f), new Color(1, 1, 1, 0.9f), new Color(1, 1, 1, 0.25f), new Color(1, 1, 1, 0f) });
    /// <summary>Şok halkası: ince parlak çember, içi boş.</summary>
    public static Texture2D Ring => _ring ??= Radial(new[] { 0f, 0.62f, 0.8f, 0.9f, 1f },
        new[] { new Color(1, 1, 1, 0f), new Color(1, 1, 1, 0.04f), new Color(1, 1, 1, 0.9f), new Color(1, 1, 1, 0.25f), new Color(1, 1, 1, 0f) }, 256);

    public static void Disc(CanvasItem ci, Vector2 pos, float radius, Color color, Texture2D? tex = null) =>
        ci.DrawTextureRect(tex ?? Soft, new Rect2(pos - new Vector2(radius, radius), new Vector2(radius * 2, radius * 2)), false, color);

    /// <summary>Uzun ışık çizgisi: baş <paramref name="head"/> noktasında, kuyruk <paramref name="dir"/> tersine uzanır.</summary>
    public static void Streak(CanvasItem ci, Vector2 head, Vector2 dir, float length, float width, Color color, Texture2D? tex = null)
    {
        ci.DrawSetTransform(head - dir * length * 0.5f, dir.Angle(), Vector2.One);
        ci.DrawTextureRect(tex ?? Soft, new Rect2(-length * 0.5f, -width * 0.5f, length, width), false, color);
        ci.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    public static void Shock(CanvasItem ci, Vector2 pos, float radius, Color color) => Disc(ci, pos, radius, color, Ring);
}
