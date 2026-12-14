using Godot;

namespace Uzay.Game;

/// <summary>
/// Atölye arka planı (v0.48): koyu tersane zemini, ince plan ızgarası, kenarlarda kararma. Ekran uzayında çizilir.
/// Eski ahşap masa + yeşil kesim matı panellerle ve parça renkleriyle çakışıyordu (kullanıcı notu 14.12).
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
        DrawRect(new Rect2(Vector2.Zero, size), new Color(0.055f, 0.068f, 0.092f));
        var c = size / 2f;
        // ortada hafif aydınlık: gemi öne çıksın
        for (int i = 6; i >= 1; i--)
            DrawCircle(c, size.Y * 0.14f * i, new Color(0.3f, 0.42f, 0.6f, 0.018f));
        var fine = new Color(0.55f, 0.7f, 0.95f, 0.035f);
        var bold = new Color(0.55f, 0.7f, 0.95f, 0.08f);
        int k = 0;
        for (float x = c.X % 32f; x < size.X; x += 32f, k++) DrawLine(new Vector2(x, 0), new Vector2(x, size.Y), fine, 1f);
        for (float y = c.Y % 32f; y < size.Y; y += 32f) DrawLine(new Vector2(0, y), new Vector2(size.X, y), fine, 1f);
        for (float x = c.X % 160f; x < size.X; x += 160f) DrawLine(new Vector2(x, 0), new Vector2(x, size.Y), bold, 1f);
        for (float y = c.Y % 160f; y < size.Y; y += 160f) DrawLine(new Vector2(0, y), new Vector2(size.X, y), bold, 1f);
    }
}
