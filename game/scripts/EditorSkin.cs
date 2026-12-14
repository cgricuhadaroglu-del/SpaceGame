using System.Collections.Generic;
using Godot;
using Uzay.Sim.Data;

namespace Uzay.Game;

/// <summary>
/// Atölye görünümü (v0.48): koyu tersane. Paneller oyunun cam temasında, düğmeler nötr (vurgu rengi yalnız seçili
/// ve ana eylemde), her parça kategorisinin tek bir rengi var (palet karosu, kategori çipi). Renkler UiTheme jetonlarından.
/// </summary>
public static class EditorSkin
{
    private static Theme? _theme;

    public static Theme Theme
    {
        get
        {
            if (_theme is not null) return _theme;
            UiTheme.Install();
            var t = new Theme();
            UiTheme.Fill(t);
            var normal = UiTheme.Box(UiTheme.Surface2, UiTheme.RadiusSmall, UiTheme.Line, 1, 10, 5);
            var hover = UiTheme.Box(UiTheme.Surface3, UiTheme.RadiusSmall, UiTheme.LineStrong, 1, 10, 5);
            var pressed = UiTheme.Box(new Color(UiTheme.Accent, 0.22f), UiTheme.RadiusSmall, UiTheme.Accent, 1, 10, 5);
            var disabled = UiTheme.Box(new Color(UiTheme.Surface, 0.6f), UiTheme.RadiusSmall, new Color(1, 1, 1, 0.03f), 1, 10, 5);
            foreach (var type in new[] { "Button", "OptionButton", "MenuButton", "CheckButton" })
            {
                t.SetStylebox("normal", type, normal); t.SetStylebox("hover", type, hover); t.SetStylebox("pressed", type, pressed);
                t.SetStylebox("hover_pressed", type, pressed); t.SetStylebox("disabled", type, disabled); t.SetStylebox("focus", type, new StyleBoxEmpty());
                t.SetColor("font_color", type, UiTheme.Text); t.SetColor("font_hover_color", type, UiTheme.TextStrong);
                t.SetColor("font_pressed_color", type, UiTheme.TextStrong); t.SetColor("font_hover_pressed_color", type, UiTheme.TextStrong);
                t.SetColor("font_disabled_color", type, UiTheme.TextFaint); t.SetColor("font_focus_color", type, UiTheme.Text);
                t.SetFontSize("font_size", type, 15);
            }
            t.SetStylebox("separator", "VSeparator", new StyleBoxLine { Color = UiTheme.Line, Thickness = 1, Vertical = true });
            return _theme = t;
        }
    }

    public static void Reset() => _theme = null;

    /// <summary>Atölye paneli: koyu cam, ince çerçeve, yumuşak gölge.</summary>
    public static void Apply(PanelContainer p, int pad = 14)
    {
        var sb = UiTheme.Box(UiTheme.Panel, UiTheme.Radius, UiTheme.LineStrong, 1, pad, pad - 2);
        sb.ShadowColor = new Color(0, 0, 0, 0.5f); sb.ShadowSize = 12; sb.ShadowOffset = new Vector2(0, 4);
        p.AddThemeStyleboxOverride("panel", sb);
        p.Theme = Theme;
    }

    /// <summary>Kategori rengi: palet karosunun üst şeridi ve kategori çipinin alt çizgisi.</summary>
    public static Color Cat(PartCategory c) => c switch
    {
        PartCategory.Reactor => new(0.52f, 0.86f, 0.42f),
        PartCategory.Engine => new(0.98f, 0.62f, 0.22f),
        PartCategory.Weapon => new(0.94f, 0.4f, 0.36f),
        PartCategory.Turret => new(0.95f, 0.48f, 0.68f),
        PartCategory.Shield => new(0.36f, 0.8f, 0.95f),
        _ => Other((int)c),
    };

    private static readonly Color[] Rest =
    {
        new(0.78f, 0.78f, 0.74f), new(0.82f, 0.64f, 0.42f), new(0.72f, 0.56f, 0.96f), new(0.96f, 0.86f, 0.45f),
        new(0.4f, 0.86f, 0.74f), new(0.52f, 0.66f, 0.96f), new(0.7f, 0.74f, 0.82f),
    };
    private static Color Other(int i) => Rest[Mathf.PosMod(i - 5, Rest.Length)];

    private static readonly Dictionary<(Color, int), StyleBoxFlat> Tiles = new();

    /// <summary>Palet karosu kutusu: durum 0 normal, 1 üzerinde, 2 seçili.</summary>
    public static StyleBoxFlat Tile(Color cat, int state)
    {
        if (Tiles.TryGetValue((cat, state), out var sb)) return sb;
        sb = state switch
        {
            2 => UiTheme.Box(new Color(UiTheme.Accent, 0.2f), UiTheme.RadiusSmall, UiTheme.Accent, 2, 6, 6),
            1 => UiTheme.Box(UiTheme.Surface3, UiTheme.RadiusSmall, new Color(cat, 0.9f), 1, 6, 6),
            _ => UiTheme.Box(UiTheme.Surface, UiTheme.RadiusSmall, new Color(cat, 0.5f), 1, 6, 6),
        };
        if (state != 2) sb.BorderWidthTop = 3;
        Tiles[(cat, state)] = sb;
        return sb;
    }

    public static void StyleTile(Button b, Color cat)
    {
        b.AddThemeStyleboxOverride("normal", Tile(cat, 0)); b.AddThemeStyleboxOverride("hover", Tile(cat, 1));
        b.AddThemeStyleboxOverride("pressed", Tile(cat, 2)); b.AddThemeStyleboxOverride("hover_pressed", Tile(cat, 2));
    }

    /// <summary>Kategori çipi: nötr düğme, altında kategori renginde çizgi.</summary>
    public static void StyleChip(Button b, Color? cat)
    {
        var col = cat ?? UiTheme.TextDim;
        var n = UiTheme.Box(UiTheme.Surface2, UiTheme.RadiusSmall, new Color(col, 0.85f), 0, 9, 4); n.BorderWidthBottom = 2;
        var h = UiTheme.Box(UiTheme.Surface3, UiTheme.RadiusSmall, col, 0, 9, 4); h.BorderWidthBottom = 2;
        var p = UiTheme.Box(new Color(col, 0.28f), UiTheme.RadiusSmall, col, 1, 9, 4); p.BorderWidthBottom = 2;
        b.AddThemeStyleboxOverride("normal", n); b.AddThemeStyleboxOverride("hover", h);
        b.AddThemeStyleboxOverride("pressed", p); b.AddThemeStyleboxOverride("hover_pressed", p);
    }

    public static string Hex(Color c) => "#" + c.ToHtml(false);
    public static string Good => Hex(UiTheme.Good);
    public static string Bad => Hex(UiTheme.Bad);
    public static string Warn => Hex(UiTheme.Warn);
    public static string Info => Hex(UiTheme.Info);
    public static string Dim => Hex(UiTheme.TextDim);
}
