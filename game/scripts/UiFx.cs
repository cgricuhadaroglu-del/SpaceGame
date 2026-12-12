using Godot;

namespace Uzay.Game;

/// <summary>
/// Kısa, yumuşak arayüz geçişleri (karar 451): panel açılırken 0,15 sn saydamlıktan gelir ve %96'dan büyür.
/// Konuma dokunulmaz (kapsayıcı düzeni bozulmasın diye). Ekran sarsıntısı kapalıysa (hareket hassasiyeti) yalnız solar.
/// </summary>
public static class UiFx
{
    public const float Duration = 0.15f;

    public static void In(Control c)
    {
        if (!c.IsInsideTree()) return;
        var tw = c.CreateTween().SetParallel().SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        c.Modulate = new Color(1, 1, 1, 0);
        tw.TweenProperty(c, "modulate:a", 1f, Duration);
        if (Settings.ScreenShake)
        {
            c.PivotOffset = c.Size / 2;
            c.Scale = new Vector2(0.96f, 0.96f);
            tw.TweenProperty(c, "scale", Vector2.One, Duration);
        }
    }
}
