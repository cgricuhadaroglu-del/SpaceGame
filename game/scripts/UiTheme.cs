using Godot;

namespace Uzay.Game;

/// <summary>
/// Oyun içi arayüzün tek tasarım dili (14.12 arayüz yenilemesi): renk belirteçleri, yazı tipleri ve
/// Godot varsayılan temasının tamamı. Paneller tek tek renk vermek yerine buradaki belirteçleri kullanır.
/// Görünüm: koyu cam panel + krem yazı + kehribar vurgu; kâğıt görünüm yalnız atölyede (Paper.ApplyWorkshop).
/// Yazı tipleri: Barlow (gövde) + Barlow Semi Condensed (başlık), SIL OFL (assets/fonts/OFL-Barlow.txt).
/// </summary>
public static class UiTheme
{
    /// <summary>true = kâğıt görünüm (Ayarlar > Erişilebilirlik > Panel görünümü). Kullanıcı kararı 14.12: ikisi de seçilebilir, varsayılan koyu cam.</summary>
    public static bool PaperLook;
    private static Color P(Color glass, Color paper) => PaperLook ? paper : glass;

    // ---- renk belirteçleri (koyu cam / kâğıt)
    public static Color Panel => P(new(0.075f, 0.085f, 0.11f, 0.97f), new(0.93f, 0.89f, 0.8f, 1f));
    public static Color Surface => P(new(0.115f, 0.13f, 0.165f), new(0.975f, 0.95f, 0.885f));
    public static Color Surface2 => P(new(0.155f, 0.172f, 0.215f), new(0.27f, 0.22f, 0.18f));
    public static Color Surface3 => P(new(0.2f, 0.22f, 0.27f), new(0.36f, 0.29f, 0.22f));
    public static Color Field => P(new(0.045f, 0.05f, 0.07f), new(0.985f, 0.965f, 0.91f));
    public static Color Line => P(new(1f, 1f, 1f, 0.09f), new(0.12f, 0.1f, 0.09f, 0.16f));
    public static Color LineStrong => P(new(1f, 1f, 1f, 0.18f), new(0.12f, 0.1f, 0.09f, 0.4f));
    /// <summary>Panel üstündeki yazı.</summary>
    public static Color Text => P(new(0.93f, 0.9f, 0.83f), new(0.12f, 0.1f, 0.09f));
    public static Color TextStrong => P(Colors.White, new(0.05f, 0.04f, 0.03f));
    public static Color TextDim => P(new(0.68f, 0.66f, 0.62f), new(0.36f, 0.32f, 0.28f));
    public static Color TextFaint => P(new(0.47f, 0.46f, 0.45f), new(0.55f, 0.5f, 0.45f));
    /// <summary>Düğme üstündeki yazı (kâğıtta da düğmeler koyu ceviz).</summary>
    public static Color ButtonText => new(0.95f, 0.92f, 0.85f);
    /// <summary>Vurgu (v0.50): soğuk mavi. Kehribar vurgu menülerin tamamını kehribara boyuyordu (kullanıcı notu 15.12); kehribar yalnız uyarı ve enerji.</summary>
    public static Color Accent => P(new(0.36f, 0.68f, 0.97f), new(0.2f, 0.42f, 0.7f));
    /// <summary>Enerji göstergesi rengi (uçuş şeridi).</summary>
    public static Color Energy => new(0.96f, 0.78f, 0.36f);
    public static Color Good => P(new(0.42f, 0.78f, 0.5f), new(0.2f, 0.5f, 0.27f));
    public static Color Bad => P(new(0.93f, 0.42f, 0.36f), new(0.72f, 0.24f, 0.18f));
    public static Color Warn => P(new(0.96f, 0.72f, 0.3f), new(0.72f, 0.46f, 0.08f));
    public static Color Info => P(new(0.38f, 0.84f, 0.78f), new(0.16f, 0.5f, 0.46f));
    public static Color Dim => TextDim;
    /// <summary>Modal panelin arkasındaki karartma.</summary>
    public static Color Backdrop => new(0.01f, 0.015f, 0.03f, 0.55f);
    /// <summary>Kart/satır zemini üstünde seçili vurgu.</summary>
    public static Color AccentSoft => new(Accent, 0.16f);

    // ---- ölçüler
    public const int Radius = 8, RadiusSmall = 6;
    public const int FontBody = 16, FontSmall = 14, FontTiny = 12, FontTitle = 26, FontHead = 18;

    private static FontFile? _body, _strong, _title, _titleSemi;
    public static Font Body => _body ??= Load("Barlow-Medium.ttf");
    public static Font Strong => _strong ??= Load("Barlow-SemiBold.ttf");
    public static Font TitleFont => _title ??= Load("BarlowSemiCondensed-Bold.ttf");
    public static Font HeadFont => _titleSemi ??= Load("BarlowSemiCondensed-SemiBold.ttf");

    private static FontFile Load(string file)
    {
        var f = GD.Load<FontFile>("res://assets/fonts/" + file) ?? new FontFile();
        // Barlow'da olmayan işaretler (◈, ★, oklar) Godot'un yerleşik yazı tipinden gelsin
        if (ThemeDB.FallbackFont is { } fb && fb != f) f.Fallbacks = new Godot.Collections.Array<Font> { fb };
        f.Antialiasing = TextServer.FontAntialiasing.Gray;
        f.Hinting = TextServer.Hinting.Light;
        f.SubpixelPositioning = TextServer.SubpixelPositioning.Auto;
        return f;
    }

    private static bool _installed;

    /// <summary>Varsayılan temayı oyunun diliyle değiştirir: temasız her denetim (CanvasLayer altındakiler dahil) bunu kullanır.</summary>
    public static void Install()
    {
        if (_installed) return;
        _installed = true;
        PaperLook = Settings.PanelLook == 1;
        // varsayılan tema hep koyu cam: HUD, ipuçları, bildirimler oyun sahnesinin üstünde okunur kalsın.
        // Kâğıt görünümde yalnız Paper.Apply ile kurulan paneller kâğıt temasını alır (PanelTheme).
        bool paper = PaperLook;
        PaperLook = false;
        Fill(ThemeDB.GetDefaultTheme());
        if (ThemeDB.GetProjectTheme() is { } pt) Fill(pt);
        PaperLook = paper;
        _panelTheme = null;
    }

    private static Theme? _panelTheme;
    /// <summary>Kâğıt görünümde panellere verilen tema; koyu camda null (varsayılan tema yeter).</summary>
    public static Theme? PanelTheme
    {
        get
        {
            if (!PaperLook) return null;
            if (_panelTheme is null) { _panelTheme = new Theme(); Fill(_panelTheme); }
            return _panelTheme;
        }
    }

    /// <summary>Görünüm değişince (ayarlar) temayı yeniden doldur.</summary>
    public static void Reinstall() { _installed = false; Install(); }

    public static StyleBoxFlat Box(Color bg, int radius = RadiusSmall, Color? border = null, int borderWidth = 0, int padX = 10, int padY = 6)
    {
        var sb = new StyleBoxFlat { BgColor = bg, BorderColor = border ?? Colors.Transparent, AntiAliasing = true };
        sb.SetCornerRadiusAll(radius);
        sb.SetBorderWidthAll(borderWidth);
        sb.ContentMarginLeft = padX; sb.ContentMarginRight = padX; sb.ContentMarginTop = padY; sb.ContentMarginBottom = padY;
        return sb;
    }

    /// <summary>Koyu cam panel kutusu: ince açık çerçeve, üstte kehribar çizgi, yumuşak gölge.</summary>
    public static StyleBoxFlat PanelBox()
    {
        var sb = Box(Panel, Radius, LineStrong, 1, 18, 14);
        sb.ShadowColor = new Color(0, 0, 0, 0.5f); sb.ShadowSize = 18; sb.ShadowOffset = new Vector2(0, 6);
        return sb;
    }

    /// <summary>HUD kutusu: panelden daha saydam, köşede küçük bilgi blokları için.</summary>
    public static StyleBoxFlat HudBox(int pad = 10)
    {
        var sb = Box(new Color(0.05f, 0.06f, 0.085f, 0.78f), Radius, Line, 1, pad, pad - 3);
        return sb;
    }

    public static void Fill(Theme t)
    {
        t.DefaultFont = Body;
        t.DefaultFontSize = FontBody;

        // ---- yazı
        foreach (var type in new[] { "Label", "RichTextLabel" })
        {
            t.SetColor(type == "Label" ? "font_color" : "default_color", type, Text);
            t.SetColor("font_shadow_color", type, Colors.Transparent);
        }
        t.SetFont("bold_font", "RichTextLabel", Strong);
        t.SetFont("normal_font", "RichTextLabel", Body);
        t.SetColor("font_outline_color", "Label", new Color(0, 0, 0, 0.85f));
        t.SetConstant("line_spacing", "Label", 2);

        // ---- düğmeler: koyu yüzey, üzerine gelince açılır, kehribar alt çizgi = birincil eylem hissi
        var bNormal = Box(Surface2, RadiusSmall, Line, 1, 12, 6);
        var bHover = Box(Surface3, RadiusSmall, new Color(Accent, 0.7f), 1, 12, 6);
        var bPressed = Box(Surface2.Lerp(Accent, 0.28f), RadiusSmall, Accent, 1, 12, 6); bPressed.ContentMarginTop = 7; bPressed.ContentMarginBottom = 5;
        var bDisabled = Box(PaperLook ? new Color(0.78f, 0.73f, 0.64f) : new Color(Surface, 0.7f), RadiusSmall, new Color(1, 1, 1, 0.04f), 1, 12, 6); 
        var bFocus = Box(Colors.Transparent, RadiusSmall, new Color(Accent, 0.9f), 2, 12, 6); bFocus.DrawCenter = false;
        foreach (var type in new[] { "Button", "OptionButton", "MenuButton", "LinkButton" })
        {
            t.SetStylebox("normal", type, bNormal); t.SetStylebox("hover", type, bHover); t.SetStylebox("pressed", type, bPressed);
            t.SetStylebox("hover_pressed", type, bPressed);
            t.SetStylebox("disabled", type, bDisabled); t.SetStylebox("focus", type, bFocus);
            t.SetColor("font_color", type, ButtonText); t.SetColor("font_hover_color", type, Colors.White);
            t.SetColor("font_pressed_color", type, Accent.Lightened(0.35f)); t.SetColor("font_hover_pressed_color", type, Colors.White);
            t.SetColor("font_focus_color", type, Colors.White); t.SetColor("font_disabled_color", type, TextFaint);
            t.SetFont("font", type, Strong);
            t.SetColor("icon_normal_color", type, ButtonText); t.SetColor("icon_disabled_color", type, TextFaint);
        }
        t.SetConstant("h_separation", "Button", 6);

        // onay kutuları: düz yazı + kendi çizdiğimiz kutu ikonları
        foreach (var type in new[] { "CheckBox", "CheckButton" })
        {
            var flat = Box(Colors.Transparent, RadiusSmall, null, 0, 4, 4);
            var cHov = Box(new Color(1, 1, 1, 0.05f), RadiusSmall, null, 0, 4, 4);
            t.SetStylebox("normal", type, flat); t.SetStylebox("pressed", type, flat); t.SetStylebox("hover", type, cHov);
            t.SetStylebox("hover_pressed", type, cHov); t.SetStylebox("disabled", type, flat); t.SetStylebox("focus", type, bFocus);
            t.SetColor("font_color", type, Text); t.SetColor("font_pressed_color", type, Text); t.SetColor("font_hover_color", type, TextStrong);
            t.SetColor("font_hover_pressed_color", type, TextStrong); t.SetColor("font_focus_color", type, Text); t.SetColor("font_disabled_color", type, TextFaint);
            t.SetConstant("h_separation", type, 8);
        }
        t.SetIcon("checked", "CheckBox", CheckIcon(true, false)); t.SetIcon("unchecked", "CheckBox", CheckIcon(false, false));
        t.SetIcon("checked_disabled", "CheckBox", CheckIcon(true, true)); t.SetIcon("unchecked_disabled", "CheckBox", CheckIcon(false, true));
        t.SetIcon("radio_checked", "CheckBox", CheckIcon(true, false, true)); t.SetIcon("radio_unchecked", "CheckBox", CheckIcon(false, false, true));
        t.SetIcon("checked", "CheckButton", SwitchIcon(true)); t.SetIcon("unchecked", "CheckButton", SwitchIcon(false));
        t.SetIcon("checked_disabled", "CheckButton", SwitchIcon(true)); t.SetIcon("unchecked_disabled", "CheckButton", SwitchIcon(false));

        // ---- metin kutusu, sayı kutusu
        var field = Box(Field, RadiusSmall, LineStrong, 1, 10, 6);
        var fieldOn = Box(Field, RadiusSmall, Accent, 2, 10, 6);
        foreach (var type in new[] { "LineEdit", "TextEdit" })
        {
            t.SetStylebox("normal", type, field); t.SetStylebox("focus", type, fieldOn); t.SetStylebox("read_only", type, field);
            t.SetColor("font_color", type, Text); t.SetColor("font_placeholder_color", type, TextFaint);
            t.SetColor("caret_color", type, Accent); t.SetColor("selection_color", type, new Color(Accent, 0.35f));
        }

        // ---- kaydırıcı
        var groove = Box(P(new Color(0.03f, 0.035f, 0.05f), new Color(0.24f, 0.2f, 0.17f)), 3, null, 0, 0, 3);
        var grooveFill = Box(new Color(Accent, 0.75f), 3, null, 0, 0, 3);
        t.SetStylebox("slider", "HSlider", groove);
        t.SetStylebox("grabber_area", "HSlider", grooveFill); t.SetStylebox("grabber_area_highlight", "HSlider", grooveFill);
        t.SetIcon("grabber", "HSlider", DotIcon(16, Text)); t.SetIcon("grabber_highlight", "HSlider", DotIcon(16, Colors.White));
        t.SetIcon("grabber_disabled", "HSlider", DotIcon(16, TextFaint));

        // ---- kaydırma çubukları: ince, yalnız tutamak görünür
        foreach (var (type, vertical) in new[] { ("VScrollBar", true), ("HScrollBar", false) })
        {
            var track = Box(new Color(1, 1, 1, 0.03f), 4, null, 0, 0, 0);
            var grab = Box(new Color(1, 1, 1, 0.2f), 4, null, 0, 0, 0);
            var grabHi = Box(new Color(Accent, 0.6f), 4, null, 0, 0, 0);
            if (vertical) { track.ContentMarginLeft = track.ContentMarginRight = 4; }
            else { track.ContentMarginTop = track.ContentMarginBottom = 4; }
            t.SetStylebox("scroll", type, track); t.SetStylebox("scroll_focus", type, track);
            t.SetStylebox("grabber", type, grab); t.SetStylebox("grabber_highlight", type, grabHi); t.SetStylebox("grabber_pressed", type, grabHi);
            foreach (var ic in new[] { "increment", "increment_highlight", "increment_pressed", "decrement", "decrement_highlight", "decrement_pressed" })
                t.SetIcon(ic, type, new ImageTexture());
        }

        // ---- sekmeler: altı çizili düz sekme şeridi (seçili sekme kehribar çizgi)
        var tabSel = Box(new Color(Accent, 0.12f), 0, Accent, 0, 14, 7); tabSel.BorderWidthBottom = 2; tabSel.CornerRadiusTopLeft = tabSel.CornerRadiusTopRight = RadiusSmall;
        var tabOff = Box(Colors.Transparent, 0, LineStrong, 0, 14, 7); tabOff.BorderWidthBottom = 1;
        var tabHov = Box(new Color(1, 1, 1, 0.05f), 0, new Color(Accent, 0.5f), 0, 14, 7); tabHov.BorderWidthBottom = 2; tabHov.CornerRadiusTopLeft = tabHov.CornerRadiusTopRight = RadiusSmall;
        var tabDis = Box(Colors.Transparent, 0, Line, 0, 14, 7); tabDis.BorderWidthBottom = 1;
        foreach (var type in new[] { "TabContainer", "TabBar" })
        {
            t.SetStylebox("tab_selected", type, tabSel); t.SetStylebox("tab_unselected", type, tabOff);
            t.SetStylebox("tab_hovered", type, tabHov); t.SetStylebox("tab_disabled", type, tabDis); t.SetStylebox("tab_focus", type, new StyleBoxEmpty());
            t.SetColor("font_selected_color", type, TextStrong); t.SetColor("font_unselected_color", type, TextDim);
            t.SetColor("font_hovered_color", type, Text); t.SetColor("font_disabled_color", type, TextFaint);
            t.SetFont("font", type, Strong);
            t.SetFontSize("font_size", type, FontBody);
        }
        var tabPanel = Box(P(new Color(0, 0, 0, 0.12f), new Color(0.985f, 0.96f, 0.9f)), RadiusSmall, null, 0, 10, 10);
        tabPanel.CornerRadiusTopLeft = 0; tabPanel.CornerRadiusTopRight = 0;
        t.SetStylebox("panel", "TabContainer", tabPanel);
        t.SetStylebox("tabbar_background", "TabContainer", new StyleBoxEmpty());
        t.SetConstant("side_margin", "TabContainer", 0);

        // ---- listeler ve ağaç
        var listBg = Box(P(new Color(0.04f, 0.045f, 0.065f, 0.9f), new Color(0.985f, 0.965f, 0.91f)), RadiusSmall, Line, 1, 6, 6);
        var sel = Box(new Color(Accent, 0.28f), 4, Accent, 0, 4, 2); sel.BorderWidthLeft = 3;
        var hov = Box(new Color(1, 1, 1, 0.06f), 4, null, 0, 4, 2);
        foreach (var type in new[] { "ItemList", "Tree" })
        {
            t.SetStylebox("panel", type, listBg); t.SetStylebox("focus", type, new StyleBoxEmpty());
            t.SetStylebox("selected", type, sel); t.SetStylebox("selected_focus", type, sel); t.SetStylebox("hovered", type, hov);
            t.SetColor("font_color", type, Text); t.SetColor("font_selected_color", type, TextStrong); t.SetColor("font_hovered_color", type, TextStrong);
            t.SetColor("guide_color", type, Line);
        }
        t.SetStylebox("cursor", "Tree", hov); t.SetStylebox("cursor_unfocused", "Tree", hov);
        t.SetStylebox("title_button_normal", "Tree", Box(Surface, 0)); t.SetColor("title_button_color", "Tree", Text);
        t.SetColor("children_hl_line_color", "Tree", Line); t.SetColor("parent_hl_line_color", "Tree", LineStrong); t.SetColor("relationship_line_color", "Tree", Line);
        t.SetColor("font_disabled_color", "Tree", TextFaint);
        t.SetConstant("v_separation", "Tree", 6); t.SetConstant("item_margin", "Tree", 14);
        t.SetConstant("v_separation", "ItemList", 6);

        // ---- açılır menü ve ipucu
        var popup = Box(P(new Color(0.09f, 0.1f, 0.13f, 0.99f), new Color(0.97f, 0.94f, 0.87f, 1f)), RadiusSmall, LineStrong, 1, 6, 6);
        popup.ShadowColor = new Color(0, 0, 0, 0.5f); popup.ShadowSize = 10;
        t.SetStylebox("panel", "PopupMenu", popup);
        t.SetStylebox("hover", "PopupMenu", Box(new Color(Accent, 0.25f), 4));
        t.SetColor("font_color", "PopupMenu", Text); t.SetColor("font_hover_color", "PopupMenu", TextStrong);
        t.SetColor("font_disabled_color", "PopupMenu", TextFaint); t.SetColor("font_separator_color", "PopupMenu", TextDim);
        t.SetConstant("v_separation", "PopupMenu", 8); t.SetConstant("item_start_padding", "PopupMenu", 10); t.SetConstant("item_end_padding", "PopupMenu", 10);
        t.SetStylebox("separator", "PopupMenu", new StyleBoxLine { Color = Line, Thickness = 1 });
        var tip = Box(P(new Color(0.06f, 0.07f, 0.09f, 0.97f), new Color(0.98f, 0.96f, 0.9f, 1f)), RadiusSmall, new Color(Accent, 0.6f), 1, 10, 7);
        tip.ShadowColor = new Color(0, 0, 0, 0.45f); tip.ShadowSize = 8;
        t.SetStylebox("panel", "TooltipPanel", tip);
        t.SetColor("font_color", "TooltipLabel", Text);
        t.SetFontSize("font_size", "TooltipLabel", FontSmall);
        t.SetColor("font_shadow_color", "TooltipLabel", Colors.Transparent);

        // ---- ilerleme çubuğu
        var pbBg = Box(P(new Color(0.03f, 0.035f, 0.05f), new Color(0.24f, 0.2f, 0.17f)), 4, Line, 1, 0, 0);
        var pbFill = Box(new Color(Accent, 0.9f), 4, null, 0, 0, 0);
        t.SetStylebox("background", "ProgressBar", pbBg); t.SetStylebox("fill", "ProgressBar", pbFill);
        t.SetColor("font_color", "ProgressBar", Colors.White); t.SetColor("font_outline_color", "ProgressBar", new Color(0, 0, 0, 0.8f));
        t.SetConstant("outline_size", "ProgressBar", 3); t.SetFontSize("font_size", "ProgressBar", FontSmall);

        // ---- ayırıcılar, panel
        t.SetStylebox("separator", "HSeparator", new StyleBoxLine { Color = Line, Thickness = 1 });
        t.SetStylebox("separator", "VSeparator", new StyleBoxLine { Color = Line, Thickness = 1, Vertical = true });
        t.SetConstant("separation", "HSeparator", 10); t.SetConstant("separation", "VSeparator", 10);
        t.SetStylebox("panel", "PanelContainer", new StyleBoxEmpty());
        t.SetStylebox("panel", "Panel", Box(Panel, Radius));
        t.SetStylebox("panel", "PopupPanel", popup);
        t.SetStylebox("panel", "AcceptDialog", popup);

        // ---- kapsayıcı aralıkları: biraz daha hava
        t.SetConstant("separation", "VBoxContainer", 6);
        t.SetConstant("separation", "HBoxContainer", 6);
        t.SetConstant("h_separation", "GridContainer", 10); t.SetConstant("v_separation", "GridContainer", 6);
        t.SetConstant("h_separation", "HFlowContainer", 6); t.SetConstant("v_separation", "HFlowContainer", 6);

        // SpinBox'ın iç LineEdit'i yukarıdaki LineEdit'ten gelir; oklar açık renk
        t.SetColor("up_icon_modulate", "SpinBox", Text); t.SetColor("down_icon_modulate", "SpinBox", Text);
    }

    // ---- çizilmiş küçük ikonlar (dosya gerektirmez)
    private static ImageTexture CheckIcon(bool on, bool disabled, bool radio = false)
    {
        const int s = 20;
        var img = Image.CreateEmpty(s, s, false, Image.Format.Rgba8);
        var edge = disabled ? TextFaint : on ? Accent : TextDim;
        var fill = on ? new Color(Accent, disabled ? 0.4f : 1f) : new Color(0, 0, 0, 0.35f);
        float r = radio ? s / 2f - 1.5f : 0;
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float cx = x + 0.5f - s / 2f, cy = y + 0.5f - s / 2f;
                bool inside, border;
                if (radio) { float d = Mathf.Sqrt(cx * cx + cy * cy); inside = d < r; border = inside && d > r - 2f; }
                else { float m = Mathf.Max(Mathf.Abs(cx), Mathf.Abs(cy)); inside = m < s / 2f - 1.5f; border = inside && m > s / 2f - 3.5f; }
                if (!inside) continue;
                img.SetPixel(x, y, border ? edge : fill);
            }
        if (on && !radio)
        {
            // tik işareti
            var ink = new Color(0.1f, 0.07f, 0.03f);
            for (int i = 0; i < 4; i++) { Plot(img, 5 + i, 9 + i, ink); Plot(img, 5 + i, 10 + i, ink); }
            for (int i = 0; i < 7; i++) { Plot(img, 8 + i, 12 - i, ink); Plot(img, 8 + i, 13 - i, ink); }
        }
        else if (on && radio)
            for (int y = 7; y < 13; y++) for (int x = 7; x < 13; x++) if ((x - 9.5f) * (x - 9.5f) + (y - 9.5f) * (y - 9.5f) < 7.5f) img.SetPixel(x, y, new Color(0.1f, 0.07f, 0.03f));
        return ImageTexture.CreateFromImage(img);
    }

    private static void Plot(Image img, int x, int y, Color c)
    {
        if (x >= 0 && y >= 0 && x < img.GetWidth() && y < img.GetHeight()) img.SetPixel(x, y, c);
    }

    private static ImageTexture SwitchIcon(bool on)
    {
        const int w = 38, h = 20;
        var img = Image.CreateEmpty(w, h, false, Image.Format.Rgba8);
        var track = on ? new Color(Accent, 0.85f) : new Color(1, 1, 1, 0.16f);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float cx = Mathf.Clamp(x + 0.5f, h / 2f, w - h / 2f), d = new Vector2(x + 0.5f - cx, y + 0.5f - h / 2f).Length();
                if (d < h / 2f - 0.5f) img.SetPixel(x, y, track);
                float kx = on ? w - h / 2f : h / 2f;
                if (new Vector2(x + 0.5f - kx, y + 0.5f - h / 2f).Length() < h / 2f - 3f) img.SetPixel(x, y, on ? Colors.White : TextDim);
            }
        return ImageTexture.CreateFromImage(img);
    }

    private static ImageTexture DotIcon(int s, Color c)
    {
        var img = Image.CreateEmpty(s, s, false, Image.Format.Rgba8);
        for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float d = new Vector2(x + 0.5f - s / 2f, y + 0.5f - s / 2f).Length();
                if (d < s / 2f - 0.5f) img.SetPixel(x, y, d > s / 2f - 2.5f ? new Color(Accent, 1f) : c);
            }
        return ImageTexture.CreateFromImage(img);
    }
}
