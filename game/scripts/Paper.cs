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
            BgColor = new Color(0.93f, 0.89f, 0.8f, 1f), // opak: arkadaki bildirim yazıları panelden sızmasın
            ShadowColor = new Color(0f, 0f, 0f, 0.45f), ShadowSize = 14, ShadowOffset = new Vector2(0, 6),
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
        // düğmeler (sanat turu v0.44): ceviz zemin, krem yazı, kehribar alt çizgi; üzerine gelince kehribar çerçeve
        StyleBoxFlat Btn(Color bg, Color border, int all, int bottom)
        {
            var sb = new StyleBoxFlat { BgColor = bg, BorderColor = border, ContentMarginLeft = 10, ContentMarginRight = 10, ContentMarginTop = 4, ContentMarginBottom = 5 };
            sb.SetCornerRadiusAll(5); sb.SetBorderWidthAll(all); sb.BorderWidthBottom = bottom;
            return sb;
        }
        var amber = new Color(0.93f, 0.62f, 0.16f);
        var bNormal = Btn(new Color(0.27f, 0.22f, 0.18f), amber.Darkened(0.25f), 0, 2);
        var bHover = Btn(new Color(0.36f, 0.29f, 0.22f), amber, 1, 2);
        var bPressed = Btn(new Color(0.18f, 0.14f, 0.12f), amber, 1, 1);
        var bDisabled = Btn(new Color(0.78f, 0.73f, 0.64f), new Color(Ink, 0.15f), 0, 2);
        foreach (var type in new[] { "Button", "OptionButton", "MenuButton", "CheckButton" })
        {
            theme.SetStylebox("normal", type, bNormal); theme.SetStylebox("hover", type, bHover); theme.SetStylebox("pressed", type, bPressed);
            theme.SetStylebox("disabled", type, bDisabled); theme.SetStylebox("focus", type, new StyleBoxEmpty());
            theme.SetColor("font_color", type, new Color(0.97f, 0.93f, 0.84f)); theme.SetColor("font_hover_color", type, Colors.White);
            theme.SetColor("font_pressed_color", type, amber.Lightened(0.3f)); theme.SetColor("font_disabled_color", type, new Color(Ink, 0.4f));
            theme.SetColor("font_focus_color", type, Colors.White); theme.SetColor("font_hover_pressed_color", type, Colors.White);
        }
        // ilerleme çubuğu: koyu oluk, kehribar dolgu
        var groove = new StyleBoxFlat { BgColor = new Color(0.24f, 0.2f, 0.17f), BorderColor = Ink }; groove.SetCornerRadiusAll(5); groove.SetBorderWidthAll(1);
        var fill = new StyleBoxFlat { BgColor = amber.Darkened(0.1f), BorderColor = amber.Lightened(0.3f) }; fill.SetCornerRadiusAll(4); fill.BorderWidthTop = 2;
        theme.SetStylebox("background", "ProgressBar", groove); theme.SetStylebox("fill", "ProgressBar", fill);
        theme.SetColor("font_color", "ProgressBar", new Color(1f, 0.97f, 0.9f));
        var sep = new StyleBoxLine { Color = new Color(Ink, 0.25f), Thickness = 1 };
        theme.SetStylebox("separator", "HSeparator", sep);
        // metin kutusu ve liste: açık kâğıt zemin, mürekkep yazı, kehribar seçim
        var field = new StyleBoxFlat { BgColor = new Color(0.98f, 0.96f, 0.9f), BorderColor = new Color(Ink, 0.55f) };
        field.SetBorderWidthAll(1); field.SetCornerRadiusAll(4); field.ContentMarginLeft = 8; field.ContentMarginRight = 8; field.ContentMarginTop = 4; field.ContentMarginBottom = 4;
        var fieldOn = (StyleBoxFlat)field.Duplicate(); fieldOn.BorderColor = new Color(0.85f, 0.55f, 0.15f); fieldOn.SetBorderWidthAll(2);
        theme.SetStylebox("normal", "LineEdit", field); theme.SetStylebox("focus", "LineEdit", fieldOn);
        theme.SetColor("font_color", "LineEdit", Ink); theme.SetColor("font_placeholder_color", "LineEdit", new Color(Ink, 0.45f)); theme.SetColor("caret_color", "LineEdit", Ink);
        theme.SetStylebox("panel", "ItemList", field); theme.SetStylebox("focus", "ItemList", new StyleBoxEmpty());
        var sel = new StyleBoxFlat { BgColor = new Color(0.95f, 0.72f, 0.3f, 0.55f) }; sel.SetCornerRadiusAll(3);
        var hov = new StyleBoxFlat { BgColor = new Color(0.95f, 0.72f, 0.3f, 0.2f) }; hov.SetCornerRadiusAll(3);
        theme.SetStylebox("selected", "ItemList", sel); theme.SetStylebox("selected_focus", "ItemList", sel); theme.SetStylebox("hovered", "ItemList", hov);
        theme.SetColor("font_color", "ItemList", Ink); theme.SetColor("font_selected_color", "ItemList", Ink); theme.SetColor("font_hovered_color", "ItemList", Ink);
        p.Theme = theme;
    }

    /// <summary>Kart: açık kâğıt zemin, ince çerçeve, sol kenarda renk şeridi. İçine VBox döner.</summary>
    public static VBoxContainer Card(Control parent, Color accent)
    {
        var pc = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        var sb = new StyleBoxFlat { BgColor = new Color(0.98f, 0.95f, 0.88f), BorderColor = new Color(Ink, 0.35f), ContentMarginLeft = 12, ContentMarginRight = 10, ContentMarginTop = 7, ContentMarginBottom = 8 };
        sb.SetBorderWidthAll(1); sb.BorderWidthLeft = 5; sb.SetCornerRadiusAll(5);
        sb.BorderColor = accent.Darkened(0.1f);
        pc.AddThemeStyleboxOverride("panel", sb);
        var v = new VBoxContainer();
        v.AddThemeConstantOverride("separation", 5);
        pc.AddChild(v);
        parent.AddChild(pc);
        return v;
    }

    /// <summary>Rozet: renkli zemin üstünde kısa etiket.</summary>
    public static Control Badge(string text, Color col)
    {
        var pc = new PanelContainer { SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        var sb = new StyleBoxFlat { BgColor = col.Darkened(0.15f), BorderColor = col.Lightened(0.35f), ContentMarginLeft = 8, ContentMarginRight = 8, ContentMarginTop = 1, ContentMarginBottom = 2 };
        sb.SetBorderWidthAll(1); sb.SetCornerRadiusAll(9);
        pc.AddThemeStyleboxOverride("panel", sb);
        var l = new Label { Text = text };
        l.AddThemeFontSizeOverride("font_size", 13); l.AddThemeColorOverride("font_color", new Color(1f, 0.98f, 0.92f));
        pc.AddChild(l);
        return pc;
    }

    public static readonly Color Good = new(0.25f, 0.55f, 0.3f), Bad = new(0.72f, 0.26f, 0.2f), Warn = new(0.8f, 0.55f, 0.12f), Info = new(0.28f, 0.48f, 0.72f), Dim = new(0.45f, 0.42f, 0.38f);

    /// <summary>Bölüm başlığı: kehribar şerit + başlık + ince çizgi.</summary>
    public static Control Head(string text, int size = 17)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        row.AddChild(new ColorRect { Color = new Color(0.93f, 0.62f, 0.16f), CustomMinimumSize = new Vector2(5, size + 4) });
        var l = new Label { Text = text };
        l.AddThemeFontSizeOverride("font_size", size);
        row.AddChild(l);
        var line = new ColorRect { Color = new Color(Ink, 0.18f), CustomMinimumSize = new Vector2(0, 1), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        row.AddChild(line);
        return row;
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
