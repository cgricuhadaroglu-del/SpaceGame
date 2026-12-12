using Godot;

namespace Uzay.Game;

/// <summary>Kâğıt görünümlü panel stili (atölye masası hissi, karar 423/426). Editör ve istasyon paneli ortak.</summary>
public static class Paper
{
    public static readonly Color Ink = new(0.12f, 0.1f, 0.09f);

    public static void Apply(PanelContainer p)
    {
        var style = new StyleBoxFlat
        {
            BgColor = new Color(0.93f, 0.89f, 0.8f, 0.96f),
            BorderColor = Ink,
            CornerRadiusTopLeft = 6, CornerRadiusTopRight = 6, CornerRadiusBottomLeft = 6, CornerRadiusBottomRight = 6,
            ContentMarginLeft = 14, ContentMarginRight = 14, ContentMarginTop = 12, ContentMarginBottom = 12,
        };
        style.SetBorderWidthAll(3);
        p.AddThemeStyleboxOverride("panel", style);
        var theme = new Theme();
        theme.SetColor("font_color", "Label", Ink);
        theme.SetColor("default_color", "RichTextLabel", Ink);
        // sekmeler: açık kâğıt zemin, mürekkep yazı
        var sheet = new StyleBoxFlat { BgColor = new Color(0.98f, 0.95f, 0.88f), BorderColor = new Color(Ink, 0.5f) };
        sheet.SetBorderWidthAll(1);
        sheet.SetContentMarginAll(10);
        theme.SetStylebox("panel", "TabContainer", sheet);
        var tabOn = new StyleBoxFlat { BgColor = new Color(0.98f, 0.95f, 0.88f), BorderColor = new Color(Ink, 0.5f) };
        tabOn.SetBorderWidthAll(1);
        tabOn.SetContentMarginAll(6);
        var tabOff = new StyleBoxFlat { BgColor = new Color(0.82f, 0.77f, 0.67f) };
        tabOff.SetContentMarginAll(6);
        theme.SetStylebox("tab_selected", "TabContainer", tabOn);
        theme.SetStylebox("tab_unselected", "TabContainer", tabOff);
        theme.SetStylebox("tab_hovered", "TabContainer", tabOff);
        theme.SetColor("font_selected_color", "TabContainer", Ink);
        theme.SetColor("font_unselected_color", "TabContainer", new Color(Ink, 0.7f));
        theme.SetColor("font_hovered_color", "TabContainer", Ink);
        p.Theme = theme;
    }

    public static Label Title(string text, int size = 22)
    {
        var l = new Label { Text = text };
        l.AddThemeFontSizeOverride("font_size", size);
        return l;
    }

    public static Button Button(string text, System.Action onPress, bool expand = true)
    {
        var b = new Button { Text = text, SizeFlagsHorizontal = expand ? Control.SizeFlags.ExpandFill : Control.SizeFlags.ShrinkBegin };
        b.Pressed += () => AudioDirector.Ui("ui_click");
        b.Pressed += onPress;
        return b;
    }
}
