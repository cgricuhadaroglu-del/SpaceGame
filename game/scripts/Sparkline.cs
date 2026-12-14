using Godot;

namespace Uzay.Game;

/// <summary>Küçük çizgi grafik (ticaret eğilimi, 14.12): değerleri kutuya sığdırır, son noktayı işaretler.</summary>
public partial class Sparkline : Control
{
    public float[] Values = System.Array.Empty<float>();
    public Color LineColor = Colors.White;

    public override void _Draw()
    {
        if (Values.Length < 2) return;
        float min = float.MaxValue, max = float.MinValue;
        foreach (var v in Values) { if (v < min) min = v; if (v > max) max = v; }
        float span = Mathf.Max(max - min, max * 0.02f + 0.01f);
        var sz = Size;
        var pts = new Vector2[Values.Length];
        for (int i = 0; i < Values.Length; i++)
            pts[i] = new Vector2(2 + (sz.X - 4) * i / (Values.Length - 1), sz.Y - 3 - (sz.Y - 6) * (Values[i] - min) / span);
        DrawLine(new Vector2(2, sz.Y - 2), new Vector2(sz.X - 2, sz.Y - 2), new Color(LineColor, 0.25f), 1f);
        DrawPolyline(pts, LineColor, 1.5f, true);
        DrawCircle(pts[^1], 2.2f, LineColor);
    }
}
