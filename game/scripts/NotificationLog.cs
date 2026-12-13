using System;
using System.Collections.Generic;
using Godot;

namespace Uzay.Game;

/// <summary>
/// Bildirim geçmişi (karar 391: öncelikli bildirim, oto-duraklatma yok). Her ekran bildirimi buraya düşer; önemliler
/// (kayıp, olay kartı, başarım, kapı mühürü, kurtarma) kırmızı-turuncu işaretlidir. N tuşu sağda kağıt paneli açar/kapatır.
/// Oyun kaydına girmez (varsayım: oturumluk geçmiş, en çok 60 satır).
/// </summary>
public partial class NotificationLog : CanvasLayer
{
    public const int Max = 60;
    private bool _importantOnly; // günlük süzgeci (görev 188)
    private readonly List<(string Time, string Text, bool Important)> _items = new();
    private PanelContainer _panel = null!;
    private VBoxContainer _list = null!;
    private Label _title = null!;
    public bool IsOpen => _panel.Visible;
    public int UnreadImportant { get; private set; }

    public override void _Ready()
    {
        Layer = 9;
        _panel = new PanelContainer
        {
            AnchorLeft = 1, AnchorRight = 1, AnchorTop = 0, AnchorBottom = 1,
            OffsetLeft = -440, OffsetRight = -16, OffsetTop = 64, OffsetBottom = -240, Visible = false,
        };
        Paper.Apply(_panel);
        if (_panel.GetThemeStylebox("panel") is StyleBoxFlat sb) // arkadaki HUD yazısı sızmasın: tam opak
        {
            var o = (StyleBoxFlat)sb.Duplicate();
            o.BgColor = new Color(o.BgColor, 1f);
            _panel.AddThemeStyleboxOverride("panel", o);
        }
        AddChild(_panel);
        var v = new VBoxContainer();
        _panel.AddChild(v);
        var head = new HBoxContainer();
        _title = Paper.Title("", 22);
        _title.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
        head.AddChild(_title);
        var only = new CheckBox { Text = TranslationServer.Translate("LOG_IMPORTANT_ONLY"), FocusMode = Control.FocusModeEnum.None };
        only.AddThemeColorOverride("font_color", Paper.Ink);
        only.AddThemeColorOverride("font_pressed_color", Paper.Ink);
        only.AddThemeColorOverride("font_hover_color", Paper.Ink);
        only.Toggled += on => { _importantOnly = on; Rebuild(); };
        head.AddChild(only);
        head.AddChild(Paper.Button("×", () => _panel.Visible = false, false));
        v.AddChild(head);
        var scroll = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        _list = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _list.AddThemeConstantOverride("separation", 6);
        scroll.AddChild(_list);
        v.AddChild(scroll);
    }

    public void Add(string text, bool important, string time)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        if (_items.Count > 0 && _items[^1].Text == text) return;
        _items.Add((time, text, important));
        if (_items.Count > Max) _items.RemoveAt(0);
        if (important && !IsOpen) UnreadImportant++;
        if (IsOpen) Rebuild();
    }

    public void Toggle()
    {
        _panel.Visible = !_panel.Visible;
        if (_panel.Visible) { UnreadImportant = 0; Rebuild(); UiFx.In(_panel); }
    }

    public void Close() => _panel.Visible = false;

    private void Rebuild()
    {
        _title.Text = string.Format(TranslationServer.Translate("LOG_TITLE"), _items.Count);
        foreach (var c in _list.GetChildren()) c.QueueFree();
        if (_items.Count == 0)
            _list.AddChild(new Label { Text = TranslationServer.Translate("LOG_EMPTY"), Modulate = new Color(1, 1, 1, 0.6f) });
        for (int i = _items.Count - 1; i >= 0; i--)
        {
            var (t, text, imp) = _items[i];
            if (_importantOnly && !imp) continue;
            var row = new HBoxContainer();
            var bar = new ColorRect { CustomMinimumSize = new Vector2(4, 0), Color = imp ? new Color(0.85f, 0.35f, 0.2f) : new Color(Paper.Ink, 0.2f) };
            row.AddChild(bar);
            var time = new Label { Text = t, CustomMinimumSize = new Vector2(48, 0), VerticalAlignment = VerticalAlignment.Top };
            time.AddThemeColorOverride("font_color", new Color(Paper.Ink, 0.55f));
            time.AddThemeFontSizeOverride("font_size", 13);
            row.AddChild(time);
            var l = new Label { Text = text, AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            l.AddThemeColorOverride("font_color", Paper.Ink);
            l.AddThemeFontSizeOverride("font_size", 14);
            row.AddChild(l);
            _list.AddChild(row);
        }
    }
}
