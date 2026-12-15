using System.Collections.Generic;
using Godot;

namespace Uzay.Game;

/// <summary>
/// Üst bilgi çubuğu (karar 424: elle çizilmiş ikon + renk kodu): kredi, kargo, gövde, kalkan, güç, tehlike.
/// İkon yoksa yalnız yazı görünür. Ayrıntılı değerler sağdaki metin panelinde kalır.
/// </summary>
public partial class HudBar : PanelContainer
{
    private readonly Dictionary<string, Label> _values = new();
    private static readonly string[] Keys = { "credits", "cargo", "danger", "date" }; // 14.12: gövde/kalkan/güç alt ortadaki gemi göstergesinde

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        AddThemeStyleboxOverride("panel", new StyleBoxFlat
        {
            BgColor = new Color(UiTheme.Panel, 0.82f),   // v0.70: tema jetonu (eskiden kahverengi sabit)
            BorderColor = UiTheme.LineStrong,
            CornerRadiusTopLeft = 10, CornerRadiusTopRight = 10, CornerRadiusBottomLeft = 10, CornerRadiusBottomRight = 10,
            ContentMarginLeft = 12, ContentMarginRight = 12, ContentMarginTop = 4, ContentMarginBottom = 4,
        });
        var row = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        row.AddThemeConstantOverride("separation", 18);
        AddChild(row);
        foreach (var k in Keys)
        {
            // üzerine gelince ne olduğunu söyleyen ipucu (görev 246)
            var item = new HBoxContainer { MouseFilter = MouseFilterEnum.Stop, TooltipText = Tr("TOPBAR_TIP_" + k.ToUpperInvariant()) };
            item.AddThemeConstantOverride("separation", 6);
            if (ShipArt.Icon("ui_" + k) is { } tex)
                item.AddChild(new TextureRect
                {
                    Texture = tex, CustomMinimumSize = new Vector2(30, 30),
                    ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                    StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
                    MouseFilter = MouseFilterEnum.Ignore,
                });
            var l = new Label { VerticalAlignment = VerticalAlignment.Center, MouseFilter = MouseFilterEnum.Ignore };
            l.AddThemeFontSizeOverride("font_size", 18);
            item.AddChild(l);
            row.AddChild(item);
            _values[k] = l;
        }
    }

    public override void _Process(double delta)
    {
        // CanvasLayer altında çapa yok: ekranın üst ortasına elle yerleştir
        var vp = GetViewportRect().Size;
        Size = GetCombinedMinimumSize();
        Position = new Vector2(Mathf.Round((vp.X - Size.X) / 2f), 8f);
    }

    /// <summary>Değer yazısı ve isteğe bağlı uyarı rengi.</summary>
    public void Set(string key, string text, Color? color = null)
    {
        if (!_values.TryGetValue(key, out var l)) return;
        l.Text = text;
        l.AddThemeColorOverride("font_color", color ?? new Color(0.95f, 0.91f, 0.82f));
    }
}
