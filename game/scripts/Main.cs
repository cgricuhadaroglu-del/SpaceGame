using Godot;
using Uzay.Sim;

namespace Uzay.Game;

/// <summary>
/// Adım 1 iskelet sahnesi: simülasyonu sabit adımla koşturur, durumu gösterir.
/// Kural yok; yalnızca Godot ↔ Uzay.Sim bağlantısının çalıştığını kanıtlar.
/// </summary>
public partial class Main : Node2D
{
    private static readonly Key[] SpeedKeys = { Key.Key1, Key.Key2, Key.Key3, Key.Key4 };

    private readonly Simulation _sim = new();
    private Label _info = null!;
    private float _angle;

    public override void _Ready()
    {
        _info = GetNode<Label>("Hud/Info");
        _sim.Stepped += _ => _angle += (float)(SimClock.StepSeconds * Mathf.Pi / 2); // yer tutucu: saniyede çeyrek tur
    }

    public override void _Process(double delta)
    {
        _sim.Update(delta);
        QueueRedraw();

        var c = _sim.Clock;
        _info.Text =
            $"{Tr("GAME_TITLE")}  v0 (iskelet)\n" +
            $"{Tr("HUD_TICK")}: {c.Tick}   {Tr("HUD_SPEED")}: {c.Speed}x" +
            (c.Paused ? $"   {Tr("HUD_PAUSED")}" : "") + "\n" +
            Tr("HUD_HELP");
    }

    public override void _Draw()
    {
        // Yer tutucu gemi: düz kutu (adım 2'ye kadar).
        DrawSetTransform(Vector2.Zero, _angle, Vector2.One);
        DrawRect(new Rect2(-40, -20, 80, 40), new Color(0.95f, 0.7f, 0.35f));
        DrawRect(new Rect2(30, -6, 18, 12), new Color(0.3f, 0.8f, 1.0f));
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is not InputEventKey { Pressed: true, Echo: false } key) return;

        if (key.Keycode == Key.Space)
            _sim.Clock.Paused = !_sim.Clock.Paused;
        else if (key.Keycode == Key.L)
            TranslationServer.SetLocale(TranslationServer.GetLocale().StartsWith("tr") ? "en" : "tr");
        else
        {
            int i = System.Array.IndexOf(SpeedKeys, key.Keycode);
            if (i >= 0) _sim.Clock.Speed = SimClock.AllowedSpeeds[i];
        }
    }
}
