using Godot;

namespace Uzay.Game;

/// <summary>Oyuncu hasar alınca ekran kenarında kısa kırmızı parlama (karar 428). Ayarlardan sarsıntıyla birlikte kapanır.</summary>
public partial class DamageFlash : CanvasLayer
{
    private Control _c = null!;
    private float _a;

    public override void _Ready()
    {
        Layer = 15;
        _c = new Control { AnchorRight = 1, AnchorBottom = 1, MouseFilter = Control.MouseFilterEnum.Ignore };
        _c.Draw += Draw;
        AddChild(_c);
    }

    public void Flash(float amount)
    {
        if (!Settings.ScreenShake) return;
        _a = Mathf.Min(0.8f, _a + amount);
    }

    public override void _Process(double delta)
    {
        if (_a <= 0) return;
        _a = Mathf.Max(0, _a - (float)delta * 1.8f);
        _c.QueueRedraw();
    }

    private void Draw()
    {
        if (_a <= 0.01f) return;
        var size = _c.Size;
        // kenardan içeri doğru sönen bantlar
        for (int i = 0; i < 12; i++)
        {
            float w = 6, inset = i * w;
            var col = new Color(0.9f, 0.1f, 0.08f, _a * (1f - i / 12f) * 0.5f);
            _c.DrawRect(new Rect2(inset, inset, size.X - inset * 2, w), col);
            _c.DrawRect(new Rect2(inset, size.Y - inset - w, size.X - inset * 2, w), col);
            _c.DrawRect(new Rect2(inset, inset + w, w, size.Y - inset * 2 - w * 2), col);
            _c.DrawRect(new Rect2(size.X - inset - w, inset + w, w, size.Y - inset * 2 - w * 2), col);
        }
    }
}
