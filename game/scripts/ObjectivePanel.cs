using Godot;
using Uzay.Sim;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>
/// Rehberli görev paneli + hedef işareti (karar 400/403). Sol ortada kağıt kart; hedef ekrandaysa nabız gibi atan halka,
/// ekran dışındaysa kenarda ok. Ayarlardan bağımsız: görev atlanınca kaybolur.
/// </summary>
public partial class ObjectivePanel : CanvasLayer
{
    private Simulation? _sim;
    private PanelContainer _panel = null!;
    private Label _title = null!, _text = null!;
    private Marker _marker = null!;

    public override void _Ready()
    {
        Layer = 4;
        _marker = new Marker { MouseFilter = Control.MouseFilterEnum.Ignore };
        _marker.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(_marker);
        _panel = new PanelContainer { Position = new Vector2(20, 262), CustomMinimumSize = new Vector2(360, 0), Visible = false };
        Paper.Apply(_panel);
        AddChild(_panel);
        var v = new VBoxContainer();
        _panel.AddChild(v);
        _title = Paper.Title("", 18);
        v.AddChild(_title);
        _text = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(340, 0) };
        _text.AddThemeColorOverride("font_color", Paper.Ink);
        v.AddChild(_text);
        var skip = Paper.Button(TranslationServer.Translate("TUTORIAL_SKIP"), () => { if (_sim is not null) Tutorial.Skip(_sim); }, false);
        skip.SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd;
        v.AddChild(skip);
    }

    public void Sync(Simulation sim)
    {
        _sim = sim;
        bool on = Tutorial.Active(sim);
        _panel.Visible = on;
        _marker.Target = on && Tutorial.Target(sim) is { } t ? Units.ToPixels(t)
            : Route.NextGate(sim) is { } rg ? Units.ToPixels(rg.Position) : null; // rota: sıradaki kapı
        _marker.QueueRedraw();
        if (!on) return;
        int n = sim.TutorialStep;
        _title.Text = string.Format(TranslationServer.Translate("TUTORIAL_HEADER"), n + 1, Tutorial.Count) + "  " + TranslationServer.Translate($"TUTORIAL_{n}_TITLE");
        _text.Text = string.Format(TranslationServer.Translate($"TUTORIAL_{n}_TEXT"), Keybinds.Label("mine"), Keybinds.Label("trade"), Keybinds.Label("map"), Keybinds.Label("jump"), Keybinds.Label("capture"));
    }

    private partial class Marker : Control
    {
        public Vector2? Target;

        public override void _Draw()
        {
            if (Target is not { } t) return;
            var screen = GetViewport().GetCanvasTransform() * t;
            var size = GetViewportRect().Size;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.GetTicksMsec() / 220f);
            var col = new Color(1f, 0.82f, 0.3f, 0.9f);
            var margin = 40f;
            if (screen.X > margin && screen.Y > margin && screen.X < size.X - margin && screen.Y < size.Y - margin)
            {
                DrawArc(screen, 46 + 8 * pulse, 0, Mathf.Tau, 48, col, 3f, true);
                DrawArc(screen, 30, 0, Mathf.Tau, 48, new Color(col, 0.4f), 2f, true);
                return;
            }
            var c = size / 2;
            var dir = (screen - c).Normalized();
            float k = Mathf.Min((size.X / 2 - margin) / Mathf.Max(Mathf.Abs(dir.X), 0.001f), (size.Y / 2 - margin) / Mathf.Max(Mathf.Abs(dir.Y), 0.001f));
            var tip = c + dir * k;
            var a1 = tip - dir * 26 + dir.Orthogonal() * 14;
            var a2 = tip - dir * 26 - dir.Orthogonal() * 14;
            DrawColoredPolygon(new[] { tip, a1, a2 }, new Color(col, 0.7f + 0.3f * pulse));
            DrawPolyline(new[] { tip, a1, a2, tip }, Paper.Ink, 2.5f, true);
        }
    }
}
