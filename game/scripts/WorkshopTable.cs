using Godot;

namespace Uzay.Game;

/// <summary>
/// Atölye masası arka planı (karar 423): ahşap masa + kesim matı. Ekran uzayında çizilir.
/// Plan kâğıdı ızgarası ikincil (karar 426) olarak gövdenin altında EditorOverlay'de.
/// </summary>
public partial class WorkshopTable : Control
{
    public override void _Ready()
    {
        SetAnchorsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Ignore;
    }

    public override void _Draw()
    {
        var size = GetViewportRect().Size;
        DrawRect(new Rect2(Vector2.Zero, size), new Color(0.42f, 0.29f, 0.19f));
        // tahta şeritleri
        var rng = new RandomNumberGenerator { Seed = 4 };
        for (float y = 0; y < size.Y; y += 90f)
        {
            DrawRect(new Rect2(0, y, size.X, 90f), new Color(0.45f + rng.RandfRange(-0.03f, 0.03f), 0.31f, 0.2f));
            DrawLine(new Vector2(0, y), new Vector2(size.X, y), new Color(0.25f, 0.16f, 0.1f), 2f);
            for (int k = 0; k < 6; k++)
            {
                float x = rng.RandfRange(0, size.X);
                DrawLine(new Vector2(x, y + rng.RandfRange(15, 75)), new Vector2(x + rng.RandfRange(80, 260), y + rng.RandfRange(15, 75)),
                    new Color(0.35f, 0.23f, 0.15f, 0.6f), 1.5f);
            }
        }
        // kesim matı (orta alan)
        var mat = new Rect2(size.X * 0.2f, size.Y * 0.12f, size.X * 0.56f, size.Y * 0.76f);
        DrawRect(mat.Grow(6), new Color(0.1f, 0.14f, 0.12f));
        DrawRect(mat, new Color(0.17f, 0.29f, 0.24f));
        for (float x = mat.Position.X; x < mat.End.X; x += 24f)
            DrawLine(new Vector2(x, mat.Position.Y), new Vector2(x, mat.End.Y), new Color(1, 1, 1, 0.05f), 1f);
        for (float y = mat.Position.Y; y < mat.End.Y; y += 24f)
            DrawLine(new Vector2(mat.Position.X, y), new Vector2(mat.End.X, y), new Color(1, 1, 1, 0.05f), 1f);
    }
}
