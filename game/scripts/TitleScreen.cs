using System;
using Godot;
using Uzay.Sim;

namespace Uzay.Game;

/// <summary>
/// Ana menü (karar 361/459): arkada son kaydın dünyası ve oyuncunun son gemisi (duraklatılmış), solda logo ve düğmeler.
/// Logo yer tutucu: elle çizilmiş çizgi roman yazı logosu (karar 450) dış sanatçıdan gelene kadar yazı tipiyle.
/// </summary>
public partial class TitleScreen : CanvasLayer
{
    public event Action? ContinueRequested, NewGameRequested, SettingsRequested, QuitRequested;
    private Control _root = null!;
    private Label _logo = null!, _last = null!;

    public bool IsOpen => _root.Visible;

    public override void _Ready()
    {
        Layer = 9;
        _root = new Control { Visible = false };
        _root.SetAnchorsPreset(Control.LayoutPreset.FullRect);
        AddChild(_root);
        // sol tarafa koyu geçiş: arkadaki dünya sağda görünür kalır
        var shade = new TextureRect { Texture = Gradient(), StretchMode = TextureRect.StretchModeEnum.Scale, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize };
        shade.AnchorBottom = 1; shade.OffsetRight = 760;
        _root.AddChild(shade);

        var v = new VBoxContainer { Position = new Vector2(90, 150) };
        v.AddThemeConstantOverride("separation", 12);
        _root.AddChild(v);
        _logo = new Label { Text = "UZAY" };
        _logo.AddThemeFontSizeOverride("font_size", 150);
        _logo.AddThemeColorOverride("font_color", new Color(0.98f, 0.78f, 0.36f));
        _logo.AddThemeColorOverride("font_outline_color", Paper.Ink);
        _logo.AddThemeConstantOverride("outline_size", 18);
        _logo.AddThemeColorOverride("font_shadow_color", new Color(0.85f, 0.35f, 0.23f));
        _logo.AddThemeConstantOverride("shadow_offset_x", 6);
        _logo.AddThemeConstantOverride("shadow_offset_y", 6);
        v.AddChild(_logo);
        var sub = new Label { Text = TranslationServer.Translate("TITLE_SUBTITLE") + (Session.Demo ? "   ·   " + TranslationServer.Translate("TITLE_DEMO") : ""), Modulate = new Color(1, 1, 1, 0.75f) };
        sub.AddThemeFontSizeOverride("font_size", 18);
        v.AddChild(sub);
        v.AddChild(new Control { CustomMinimumSize = new Vector2(0, 30) });
        foreach (var (key, act) in new (string, Action)[]
        {
            ("TITLE_CONTINUE", () => ContinueRequested?.Invoke()),
            ("TITLE_NEW", () => NewGameRequested?.Invoke()),
            ("TITLE_SETTINGS", () => SettingsRequested?.Invoke()),
            ("TITLE_QUIT", () => QuitRequested?.Invoke()),
        })
        {
            var b = Paper.Button(TranslationServer.Translate(key), act, false);
            b.CustomMinimumSize = new Vector2(320, 48);
            b.AddThemeFontSizeOverride("font_size", 22);
            v.AddChild(b);
        }
        v.AddChild(new Control { CustomMinimumSize = new Vector2(0, 20) });
        _last = new Label { Modulate = new Color(1, 1, 1, 0.8f) };
        v.AddChild(_last);
    }

    private static GradientTexture2D Gradient()
    {
        var g = new Gradient();
        g.SetColor(0, new Color(0.05f, 0.04f, 0.06f, 0.92f));
        g.SetColor(1, new Color(0.05f, 0.04f, 0.06f, 0f));
        return new GradientTexture2D { Gradient = g, Width = 256, Height = 4, FillFrom = new Vector2(0.55f, 0), FillTo = new Vector2(1, 0) };
    }

    public void Open(Simulation sim)
    {
        _root.Visible = true;
        var p = sim.PlayerShip;
        _last.Text = p is null ? "" : string.Format(TranslationServer.Translate("TITLE_LAST_SHIP"),
            TranslationServer.Translate(p.Design.Blueprint.NameKey), sim.CurrentSystem.Name, sim.Credits);
    }

    public void Close() => _root.Visible = false;

    public override void _Process(double delta)
    {
        if (!_root.Visible) return;
        // logo hafifçe nefes alır
        float t = Time.GetTicksMsec() / 1000f;
        _logo.Rotation = Mathf.Sin(t * 0.8f) * 0.012f;
    }
}
