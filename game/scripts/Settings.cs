using Godot;

namespace Uzay.Game;

/// <summary>
/// Basit ayarlar (dilim): tam ekran, arayüz ölçeği, dil. user://settings.cfg içinde.
/// Karar 398 (orta ayarlar + VFX kalitesi) ve 383 (tuş atama) sonra genişler.
/// </summary>
public static class Settings
{
    private const string FilePath = "user://settings.cfg";
    public static readonly float[] UiScales = { 1f, 1.25f, 1.5f };

    public static bool Fullscreen;
    public static int UiScaleIndex;
    public static string Locale = "";
    private static bool _loaded;

    public static void LoadAndApply(SceneTree tree)
    {
        if (!_loaded)
        {
            var cfg = new ConfigFile();
            if (cfg.Load(FilePath) == Error.Ok)
            {
                Fullscreen = (bool)cfg.GetValue("display", "fullscreen", false);
                UiScaleIndex = Mathf.Clamp((int)cfg.GetValue("display", "ui_scale", 0), 0, UiScales.Length - 1);
                Locale = (string)cfg.GetValue("game", "locale", "");
            }
            _loaded = true;
        }
        Apply(tree);
    }

    public static void Apply(SceneTree tree)
    {
        if (DisplayServer.GetName() != "headless")
            DisplayServer.WindowSetMode(Fullscreen ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed);
        tree.Root.ContentScaleFactor = UiScales[UiScaleIndex];
        if (!string.IsNullOrEmpty(Locale)) TranslationServer.SetLocale(Locale);
    }

    public static void Save()
    {
        var cfg = new ConfigFile();
        cfg.SetValue("display", "fullscreen", Fullscreen);
        cfg.SetValue("display", "ui_scale", UiScaleIndex);
        cfg.SetValue("game", "locale", Locale);
        cfg.Save(FilePath);
    }
}
