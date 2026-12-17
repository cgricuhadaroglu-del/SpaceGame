using System.Collections.Generic;
using Godot;
using Uzay.Sim;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>Bağlamsal ipucu kartı (karar 392): sistem adının altında, her ipucu bir kez, 14 sn; ayarlardan kapatılır.</summary>
public partial class TipCard : CanvasLayer
{
    private PanelContainer _panel = null!;
    private Label _text = null!;
    private float _life, _check;

    public override void _Ready()
    {
        Layer = 6;
        _panel = new PanelContainer
        {
            AnchorTop = 1, AnchorBottom = 1, OffsetLeft = 20, OffsetRight = 420, OffsetTop = -20, OffsetBottom = -20, GrowVertical = Control.GrowDirection.Begin, Visible = false,
        };
        Paper.Apply(_panel);
        AddChild(_panel);
        var v = new VBoxContainer();
        _panel.AddChild(v);
        var head = new HBoxContainer();
        var t = Paper.Title(TranslationServer.Translate("TIP_TITLE"), 17);
        t.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        head.AddChild(t);
        head.AddChild(Paper.Button(TranslationServer.Translate("TIP_OFF"), () => { Settings.Tips = false; Settings.Save(); _panel.Visible = false; }, false));
        head.AddChild(Paper.Button("×", () => _panel.Visible = false, false));
        v.AddChild(head);
        _text = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(380, 0) };
        _text.AddThemeColorOverride("font_color", Paper.Ink);
        v.AddChild(_text);
        FlightConsole.DockTip(_panel,_text);
    }

    public void Sync(Simulation sim, double delta)
    {
        if (_panel.Visible)
        {
            _life -= (float)delta;
            _panel.Modulate = new Color(1, 1, 1, Mathf.Clamp(_life / 1.5f, 0, 1));
            if (_life <= 0) _panel.Visible = false;
            return;
        }
        if (!Settings.Tips) return;
        _check -= (float)delta;
        if (_check > 0) return;
        _check = 1f;
        if (Tips.Next(sim, Settings.TipsSeen) is not { } id) return;
        Settings.TipsSeen.Add(id);
        Settings.Save();
        _text.Text = TranslationServer.Translate("TIP_" + id.ToUpperInvariant());
        _panel.Visible = true;
        UiFx.In(_panel);
        _life = 14f;
    }
}
