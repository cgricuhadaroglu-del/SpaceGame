using Godot;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>
/// Savaş sonrası kısa özet (karar 390): alt ortada kağıt kart, oyunu durdurmaz, 12 sn sonra kendiliğinden kapanır.
/// Sayılar Uzay.Sim.World.Battle'dan gelir.
/// </summary>
public partial class BattleCard : CanvasLayer
{
    private PanelContainer _panel = null!;
    private Label _title = null!, _text = null!;
    private float _life;
    public const float Life = 12f;

    public override void _Ready()
    {
        Layer = 6;
        _panel = new PanelContainer
        {
            AnchorLeft = 0.5f, AnchorRight = 0.5f, AnchorTop = 1, AnchorBottom = 1,
            OffsetLeft = -230, OffsetRight = 230, OffsetTop = -20, OffsetBottom = -20, GrowVertical = Control.GrowDirection.Begin,
            Visible = false,
        };
        Paper.Apply(_panel);
        AddChild(_panel);
        var v = new VBoxContainer();
        _panel.AddChild(v);
        var head = new HBoxContainer();
        var icon = new TextureRect { CustomMinimumSize = new Vector2(32, 32), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, Texture = ShipArt.Icon("ui_danger") };
        head.AddChild(icon);
        _title = Paper.Title("", 20);
        _title.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        head.AddChild(_title);
        head.AddChild(Paper.Button("×", Hide, false));
        v.AddChild(head);
        _text = new Label { CustomMinimumSize = new Vector2(420, 0) };
        _text.AddThemeColorOverride("font_color", Paper.Ink);
        v.AddChild(_text);
    }

    public static string Format(BattleReport r)
    {
        string T(string k) => TranslationServer.Translate(k);
        var lines = new System.Collections.Generic.List<string>
        {
            string.Format(T("BATTLE_DURATION"), r.Duration),
            string.Format(T("BATTLE_KILLS"), r.Kills) + (r.Captured > 0 ? "  " + string.Format(T("BATTLE_CAPTURED"), r.Captured) : ""),
            string.Format(T("BATTLE_DAMAGE"), r.DamageDealt, r.DamageTaken),
        };
        if (r.AmmoUsed > 0) lines.Add(string.Format(T("BATTLE_AMMO"), r.AmmoUsed));
        if (r.CreditsGained > 0) lines.Add(string.Format(T("BATTLE_CREDITS"), r.CreditsGained));
        if (r.PartsLost > 0) lines.Add(string.Format(T("BATTLE_PARTS"), r.PartsLost));
        if (r.FleetLost > 0) lines.Add(string.Format(T("BATTLE_FLEET"), r.FleetLost));
        return string.Join("\n", lines);
    }

    public void Show(BattleReport r)
    {
        _title.Text = TranslationServer.Translate(r.PlayerLost ? "BATTLE_TITLE_LOST" : r.Left ? "BATTLE_TITLE_LEFT" : "BATTLE_TITLE_WON");
        _text.Text = Format(r);
        _panel.Visible = true;
        UiFx.In(_panel);
        _life = Life;
        AudioDirector.Ui("ui_confirm");
    }

    public new void Hide() => _panel.Visible = false;

    public override void _Process(double delta)
    {
        if (!_panel.Visible) return;
        _life -= (float)delta;
        if (_life < 2f) _panel.Modulate = new Color(1, 1, 1, Mathf.Clamp(_life / 2f, 0, 1));
        if (_life <= 0) Hide();
    }
}
