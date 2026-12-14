using Godot;

namespace Uzay.Game;

/// <summary>Kâğıt görünümlü panel stili (atölye masası hissi, karar 423/426). Editör ve istasyon paneli ortak.</summary>
public static class Paper
{
    /// <summary>Panel yazı rengi (14.12: koyu cam temada açık krem). Kâğıt üstü çizimler InkDark kullanır.</summary>
    public static Color Ink => UiTheme.Text;
    /// <summary>Kâğıt ve sanat üstündeki koyu mürekkep (atölye, gemi kartı, mermi gölgesi).</summary>
    public static readonly Color InkDark = new(0.12f, 0.1f, 0.09f);

    /// <summary>Oyun içi panel: koyu cam kutu. Tema varsayılandan gelir (UiTheme.Install).</summary>
    public static void Apply(PanelContainer p)
    {
        UiTheme.Install();
        p.AddThemeStyleboxOverride("panel", UiTheme.PanelBox());
        if (UiTheme.PanelTheme is { } pt) p.Theme = pt;
    }

    

    /// <summary>Eski kâğıt görünüm: yalnız atölye (gemi yapımı, karar 423/426).</summary>
    public static void ApplyWorkshop(PanelContainer p)
    {
        var style = new StyleBoxFlat
        {
            BgColor = new Color(0.93f, 0.89f, 0.8f, 1f), // opak: arkadaki bildirim yazıları panelden sızmasın
            ShadowColor = new Color(0f, 0f, 0f, 0.45f), ShadowSize = 14, ShadowOffset = new Vector2(0, 6),
            BorderColor = InkDark,
            CornerRadiusTopLeft = 6, CornerRadiusTopRight = 6, CornerRadiusBottomLeft = 6, CornerRadiusBottomRight = 6,
            ContentMarginLeft = 14, ContentMarginRight = 14, ContentMarginTop = 12, ContentMarginBottom = 12,
        };
        style.SetBorderWidthAll(3);
        p.AddThemeStyleboxOverride("panel", style);
        var theme = new Theme();
        theme.SetColor("font_color", "Label", InkDark);
        theme.SetColor("default_color", "RichTextLabel", InkDark);
        // sekmeler: açık kâğıt zemin, mürekkep yazı
        var sheet = new StyleBoxFlat { BgColor = new Color(0.98f, 0.95f, 0.88f), BorderColor = new Color(InkDark, 0.5f) };
        sheet.SetBorderWidthAll(1);
        sheet.SetContentMarginAll(10);
        theme.SetStylebox("panel", "TabContainer", sheet);
        var tabOn = new StyleBoxFlat { BgColor = new Color(0.98f, 0.95f, 0.88f), BorderColor = new Color(InkDark, 0.5f) };
        tabOn.SetBorderWidthAll(1);
        tabOn.SetContentMarginAll(6);
        var tabOff = new StyleBoxFlat { BgColor = new Color(0.82f, 0.77f, 0.67f) };
        tabOff.SetContentMarginAll(6);
        theme.SetStylebox("tab_selected", "TabContainer", tabOn);
        theme.SetStylebox("tab_unselected", "TabContainer", tabOff);
        theme.SetStylebox("tab_hovered", "TabContainer", tabOff);
        theme.SetColor("font_selected_color", "TabContainer", InkDark);
        theme.SetColor("font_unselected_color", "TabContainer", new Color(InkDark, 0.7f));
        theme.SetColor("font_hovered_color", "TabContainer", InkDark);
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
        var bDisabled = Btn(new Color(0.78f, 0.73f, 0.64f), new Color(InkDark, 0.15f), 0, 2);
        foreach (var type in new[] { "Button", "OptionButton", "MenuButton", "CheckButton" })
        {
            theme.SetStylebox("normal", type, bNormal); theme.SetStylebox("hover", type, bHover); theme.SetStylebox("pressed", type, bPressed);
            theme.SetStylebox("disabled", type, bDisabled); theme.SetStylebox("focus", type, new StyleBoxEmpty());
            theme.SetColor("font_color", type, new Color(0.97f, 0.93f, 0.84f)); theme.SetColor("font_hover_color", type, Colors.White);
            theme.SetColor("font_pressed_color", type, amber.Lightened(0.3f)); theme.SetColor("font_disabled_color", type, new Color(InkDark, 0.4f));
            theme.SetColor("font_focus_color", type, Colors.White); theme.SetColor("font_hover_pressed_color", type, Colors.White);
        }
        // ilerleme çubuğu: koyu oluk, kehribar dolgu
        var groove = new StyleBoxFlat { BgColor = new Color(0.24f, 0.2f, 0.17f), BorderColor = InkDark }; groove.SetCornerRadiusAll(5); groove.SetBorderWidthAll(1);
        var fill = new StyleBoxFlat { BgColor = amber.Darkened(0.1f), BorderColor = amber.Lightened(0.3f) }; fill.SetCornerRadiusAll(4); fill.BorderWidthTop = 2;
        theme.SetStylebox("background", "ProgressBar", groove); theme.SetStylebox("fill", "ProgressBar", fill);
        theme.SetColor("font_color", "ProgressBar", new Color(1f, 0.97f, 0.9f));
        var sep = new StyleBoxLine { Color = new Color(InkDark, 0.25f), Thickness = 1 };
        theme.SetStylebox("separator", "HSeparator", sep);
        // metin kutusu ve liste: açık kâğıt zemin, mürekkep yazı, kehribar seçim
        var field = new StyleBoxFlat { BgColor = new Color(0.98f, 0.96f, 0.9f), BorderColor = new Color(InkDark, 0.55f) };
        field.SetBorderWidthAll(1); field.SetCornerRadiusAll(4); field.ContentMarginLeft = 8; field.ContentMarginRight = 8; field.ContentMarginTop = 4; field.ContentMarginBottom = 4;
        var fieldOn = (StyleBoxFlat)field.Duplicate(); fieldOn.BorderColor = new Color(0.85f, 0.55f, 0.15f); fieldOn.SetBorderWidthAll(2);
        theme.SetStylebox("normal", "LineEdit", field); theme.SetStylebox("focus", "LineEdit", fieldOn);
        theme.SetColor("font_color", "LineEdit", InkDark); theme.SetColor("font_placeholder_color", "LineEdit", new Color(InkDark, 0.45f)); theme.SetColor("caret_color", "LineEdit", InkDark);
        theme.SetStylebox("panel", "ItemList", field); theme.SetStylebox("focus", "ItemList", new StyleBoxEmpty());
        var sel = new StyleBoxFlat { BgColor = new Color(0.95f, 0.72f, 0.3f, 0.55f) }; sel.SetCornerRadiusAll(3);
        var hov = new StyleBoxFlat { BgColor = new Color(0.95f, 0.72f, 0.3f, 0.2f) }; hov.SetCornerRadiusAll(3);
        theme.SetStylebox("selected", "ItemList", sel); theme.SetStylebox("selected_focus", "ItemList", sel); theme.SetStylebox("hovered", "ItemList", hov);
        theme.SetColor("font_color", "ItemList", InkDark); theme.SetColor("font_selected_color", "ItemList", InkDark); theme.SetColor("font_hovered_color", "ItemList", InkDark);
        p.Theme = theme;
    }

    /// <summary>Kart: panelden bir ton açık yüzey, sol kenarda renk şeridi. İçine VBox döner.</summary>
    public static VBoxContainer Card(Control parent, Color accent)
    {
        var pc = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        var sb = UiTheme.Box(UiTheme.Surface, UiTheme.RadiusSmall, UiTheme.Line, 1, 12, 8);
        sb.BorderWidthLeft = 4;
        sb.BorderColor = accent;
        pc.AddThemeStyleboxOverride("panel", sb);
        var v = new VBoxContainer();
        v.AddThemeConstantOverride("separation", 5);
        pc.AddChild(v);
        parent.AddChild(pc);
        return v;
    }

    /// <summary>Rozet: renk tonlu hap; yazı aynı rengin açığı (koyu ve kâğıt zeminde okunur).</summary>
    public static Control Badge(string text, Color col)
    {
        var pc = new PanelContainer { SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        var sb = UiTheme.Box(UiTheme.PaperLook ? col.Darkened(0.1f) : new Color(col.Darkened(0.35f), 0.85f), 10, new Color(col, 0.75f), 1, 8, 1);
        sb.ContentMarginBottom = 2;
        pc.AddThemeStyleboxOverride("panel", sb);
        var l = new Label { Text = text };
        l.AddThemeFontSizeOverride("font_size", 13);
        l.AddThemeFontOverride("font", UiTheme.Strong);
        l.AddThemeColorOverride("font_color", UiTheme.PaperLook ? new Color(1f, 0.98f, 0.92f) : col.Lightened(0.55f));
        pc.AddChild(l);
        return pc;
    }

    public static Color Good => UiTheme.Good;
    public static Color Bad => UiTheme.Bad;
    public static Color Warn => UiTheme.Warn;
    public static Color Info => UiTheme.Info;
    public static Color Dim => UiTheme.TextDim;

    /// <summary>Bölüm başlığı: kehribar şerit + başlık + ince çizgi.</summary>
    public static Control Head(string text, int size = 17)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 8);
        row.AddChild(new ColorRect { Color = UiTheme.Accent, CustomMinimumSize = new Vector2(3, size + 2), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter });
        var l = new Label { Text = text };
        l.AddThemeFontSizeOverride("font_size", size + 1);
        l.AddThemeFontOverride("font", UiTheme.HeadFont);
        row.AddChild(l);
        var line = new ColorRect { Color = UiTheme.Line, CustomMinimumSize = new Vector2(0, 1), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        row.AddChild(line);
        return row;
    }

    public static Label Title(string text, int size = 22)
    {
        var l = new Label { Text = text };
        l.AddThemeFontSizeOverride("font_size", size + 2);
        l.AddThemeFontOverride("font", UiTheme.TitleFont);
        return l;
    }

    public static Button Button(string text, System.Action onPress, bool expand = true)
    {
        var b = new Button { Text = text, SizeFlagsHorizontal = expand ? Control.SizeFlags.ExpandFill : Control.SizeFlags.ShrinkBegin };
        b.Pressed += () => AudioDirector.Ui("ui_click");
        b.Pressed += onPress;
        return b;
    }

    /// <summary>Soluk açıklama yazısı (yardım satırları).</summary>
    public static Label Note(string text, int size = UiTheme.FontSmall)
    {
        var l = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        l.AddThemeFontSizeOverride("font_size", size);
        l.AddThemeColorOverride("font_color", UiTheme.TextDim);
        return l;
    }

    /// <summary>Tuş kapağı çipi (ör. "Esc", "F2"): kısayolu görünür kılar.</summary>
    public static Control Key(string key)
    {
        var pc = new PanelContainer { SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, MouseFilter = Control.MouseFilterEnum.Ignore };
        var sb = UiTheme.Box(new Color(0, 0, 0, UiTheme.PaperLook ? 0.08f : 0.35f), 4, UiTheme.LineStrong, 1, 6, 0);
        sb.BorderWidthBottom = 2; sb.ContentMarginTop = 1; sb.ContentMarginBottom = 1;
        pc.AddThemeStyleboxOverride("panel", sb);
        var l = new Label { Text = key, MouseFilter = Control.MouseFilterEnum.Ignore };
        l.AddThemeFontSizeOverride("font_size", 12);
        l.AddThemeFontOverride("font", UiTheme.Strong);
        l.AddThemeColorOverride("font_color", UiTheme.TextDim);
        pc.AddChild(l);
        return pc;
    }

    /// <summary>
    /// Ortak panel başlığı: büyük başlık + (isteğe bağlı) soluk alt yazı + sağda araç yuvası + kapat düğmesi ve tuşu.
    /// Dönen HBox'ın "Tools" meta'sı araç yuvasıdır (sekme düğmeleri, arama kutusu buraya).
    /// </summary>
    public static HBoxContainer Header(string title, System.Action close, string? key, out Label titleLabel, out HBoxContainer tools, string? subtitle = null)
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 10);
        titleLabel = Title(title, 26);
        titleLabel.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter;
        row.AddChild(titleLabel);
        if (subtitle is not null)
        {
            var sub = new Label { Text = subtitle, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
            sub.AddThemeColorOverride("font_color", UiTheme.TextDim);
            sub.AddThemeFontSizeOverride("font_size", UiTheme.FontSmall);
            row.AddChild(sub);
        }
        tools = new HBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, Alignment = BoxContainer.AlignmentMode.End };
        tools.AddThemeConstantOverride("separation", 6);
        row.AddChild(tools);
        row.AddChild(CloseButton(close, key));
        return row;
    }

    /// <summary>Kapat düğmesi: × ve tuş ipucu; ipucu metni kapatma tuşunu söyler.</summary>
    public static Button CloseButton(System.Action close, string? key)
    {
        var b = new Button { Text = "×", FocusMode = Control.FocusModeEnum.None, CustomMinimumSize = new Vector2(38, 34), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        b.AddThemeFontSizeOverride("font_size", 24);
        b.TooltipText = TranslationServer.Translate("UI_CLOSE") + (key is null ? " (Esc)" : $" ({key} / Esc)");
        b.Pressed += () => AudioDirector.Ui("ui_click");
        b.Pressed += close;
        return b;
    }

    /// <summary>Paneli ortaya oturtur ve ekrana sığdırır (1366x768'de de taşmaz); arkasına karartma koyar.</summary>
    public static PanelFit Modal(PanelContainer p, float maxW, float maxH, bool dim = true, bool shrink = false)
    {
        p.AnchorLeft = p.AnchorRight = p.AnchorTop = p.AnchorBottom = 0.5f;
        var fit = new PanelFit { MaxW = maxW, MaxH = maxH, Dim = dim, Shrink = shrink, Name = "PanelFit" };
        p.AddChild(fit);
        return fit;
    }
}

/// <summary>Panelin boyutunu görünür alana göre ayarlar ve (isteğe bağlı) arkada karartma gösterir.</summary>
public partial class PanelFit : Node
{
    public float MaxW, MaxH;
    /// <summary>Boyutu sonradan değiştir (ör. menünün alt sayfaları).</summary>
    public void SetMax(float w, float h) { MaxW = w; MaxH = h; if (GetParent() is Control p) Fit(p); }
    /// <summary>true ise yükseklik içeriğe göre (en çok MaxH).</summary>
    public bool Shrink;
    public bool Dim;
    private ColorRect? _dim;
    private Vector2 _lastVp;

    public override void _Ready()
    {
        if (GetParent() is not Control p) return;
        if (Dim && p.GetParent() is Node host)
        {
            _dim = new ColorRect { Color = UiTheme.Backdrop, MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
            _dim.SetAnchorsPreset(Control.LayoutPreset.FullRect);
            host.CallDeferred(Node.MethodName.AddChild, _dim);
            Callable.From(() => { if (IsInstanceValid(_dim) && IsInstanceValid(p) && _dim.GetParent() == p.GetParent()) host.MoveChild(_dim, p.GetIndex()); }).CallDeferred();
        }
        Fit(p);
    }

    public override void _Process(double delta)
    {
        if (GetParent() is not Control p) return;
        if (_dim is not null && IsInstanceValid(_dim)) _dim.Visible = p.Visible;
        var vp = p.GetViewportRect().Size;
        if (vp != _lastVp || (Shrink && p.Visible && Mathf.Abs(p.Size.Y - Mathf.Min(Mathf.Min(MaxH, vp.Y - 150f), Mathf.Max(120f, Need(p)))) > 1f)) Fit(p);
    }

    /// <summary>İçeriğin istediği yükseklik; kaydırma kabı varsa içindekinin boyu sayılır.</summary>
    private static float Need(Control p)
    {
        float need = p.GetCombinedMinimumSize().Y;
        AddScroll(p, ref need);
        return need;
    }

    // iç içe kaplardaki kaydırma kaplarını da say (ör. Filo: Panel > VBox > Scroll)
    private static void AddScroll(Node n, ref float need)
    {
        foreach (var ch in n.GetChildren())
        {
            if (ch is ScrollContainer sc)
            {
                if (sc.Visible && sc.GetChildCount() > 0 && sc.GetChild(0) is Control c)
                    need += Mathf.Max(0f, c.GetCombinedMinimumSize().Y - sc.GetCombinedMinimumSize().Y);
            }
            else if (ch is Control cc && cc.Visible) AddScroll(cc, ref need);
        }
    }

    private void Fit(Control p)
    {
        var vp = p.GetViewportRect().Size;
        _lastVp = vp;
        float w = Mathf.Min(MaxW, vp.X - 48f), h = Mathf.Min(MaxH, vp.Y - 150f);
        if (Shrink) h = Mathf.Min(h, Mathf.Max(120f, Need(p)));
        p.OffsetLeft = -Mathf.Round(w / 2f); p.OffsetRight = Mathf.Round(w / 2f);
        // üst çubuk (~50 px) ve alt eylem çubuğu arasında, hafif yukarıda
        p.OffsetTop = -Mathf.Round(h / 2f) + 8; p.OffsetBottom = Mathf.Round(h / 2f) + 8;
    }
}

/// <summary>Düğme vurguları (14.12 arayüz yenilemesi).</summary>
public static class ButtonStyle
{
    /// <summary>Birincil eylem: kehribar dolgu, koyu yazı. Bir ekranda en çok bir tane.</summary>
    public static T Primary<T>(T b) where T : Button
    {
        var a = UiTheme.Accent;
        var n = UiTheme.Box(a.Darkened(0.05f), UiTheme.RadiusSmall, a.Lightened(0.25f), 0, 14, 7); n.BorderWidthBottom = 2; n.BorderColor = a.Darkened(0.35f);
        var h = UiTheme.Box(a.Lightened(0.12f), UiTheme.RadiusSmall, a.Lightened(0.4f), 1, 14, 7); h.BorderWidthBottom = 2;
        var p = UiTheme.Box(a.Darkened(0.2f), UiTheme.RadiusSmall, a, 1, 14, 7);
        b.AddThemeStyleboxOverride("normal", n); b.AddThemeStyleboxOverride("hover", h); b.AddThemeStyleboxOverride("pressed", p); b.AddThemeStyleboxOverride("hover_pressed", p);
        var ink = new Color(0.12f, 0.08f, 0.03f);
        foreach (var c in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_hover_pressed_color", "font_focus_color" }) b.AddThemeColorOverride(c, ink);
        return b;
    }

    /// <summary>Tehlikeli eylem (çık, sil): kırmızımsı yazı, üzerine gelince kırmızı çerçeve.</summary>
    public static T Danger<T>(T b) where T : Button
    {
        b.AddThemeColorOverride("font_color", UiTheme.PaperLook ? new Color(1f, 0.8f, 0.75f) : UiTheme.Bad.Lightened(0.15f));
        var h = UiTheme.Box(UiTheme.Bad.Darkened(0.45f), UiTheme.RadiusSmall, UiTheme.Bad, 1, 12, 6); h.BorderWidthBottom = 2;
        b.AddThemeStyleboxOverride("hover", h);
        return b;
    }

    /// <summary>Hayalet düğme: zeminsiz, yalnız yazı; ikincil eylemler (geri, iptal).</summary>
    public static T Ghost<T>(T b) where T : Button
    {
        var n = UiTheme.Box(Colors.Transparent, UiTheme.RadiusSmall, UiTheme.LineStrong, 1, 12, 6);
        var h = UiTheme.Box(new Color(1, 1, 1, 0.06f), UiTheme.RadiusSmall, UiTheme.Accent, 1, 12, 6);
        b.AddThemeStyleboxOverride("normal", n); b.AddThemeStyleboxOverride("hover", h);
        b.AddThemeColorOverride("font_color", UiTheme.Text);
        b.AddThemeColorOverride("font_hover_color", UiTheme.TextStrong);
        return b;
    }

    /// <summary>Sekme gibi davranan düğme grubunda seçili olanı işaretler.</summary>
    public static void Selected(Button b, bool on)
    {
        if (!on) { foreach (var s in new[] { "normal", "hover" }) b.RemoveThemeStyleboxOverride(s); b.RemoveThemeColorOverride("font_color"); return; }
        var sel = UiTheme.Box(new Color(UiTheme.Accent, 0.22f), UiTheme.RadiusSmall, UiTheme.Accent, 1, 12, 6); sel.BorderWidthBottom = 2;
        b.AddThemeStyleboxOverride("normal", sel); b.AddThemeStyleboxOverride("hover", sel);
        b.AddThemeColorOverride("font_color", UiTheme.PaperLook ? new Color(0.12f, 0.08f, 0.03f) : Colors.White);
    }
}
