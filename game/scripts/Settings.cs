using System.Linq;
using System.Collections.Generic;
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
    // ses (karar 402: kanal mikseri)
    public static float VolMaster = 0.8f, VolMusic = 0.6f, VolSfx = 0.8f, VolUi = 0.7f;
    // erişilebilirlik (karar 305, 395, 428)
    public static bool ScreenShake = true;
    /// <summary>Görsel efekt kalitesi (karar 398): 0 düşük, 1 orta, 2 yüksek. Parçacık sıklığı ve üst sınırı buna bağlı.</summary>
    public static int VfxQuality = 2;
    public static readonly float[] VfxScales = { 0.35f, 0.65f, 1f };
    public static readonly int[] VfxCaps = { 400, 900, 1600 };
    public static float VfxScale => VfxScales[Mathf.Clamp(VfxQuality, 0, 2)];
    public static int VfxCap => VfxCaps[Mathf.Clamp(VfxQuality, 0, 2)];
    /// <summary>14.12 görsel tur: bloom, ekran efektleri ve distorsiyon ayrı ayrı kapatılabilir (kalite Düşük'te üçü de kapalı).</summary>
    public static bool Bloom = true, PostFx = true, Distortion = true;
    /// <summary>Blender ile üretilen yeni sanat seti (assets/sprites_bl). Kapalıyken eski SVG çizimleri. Ayar dosyası: display/new_art; komut satırı --art=old|new.</summary>
    public static bool NewArt = true;
    /// <summary>0 = normal, 1 = renk körü dostu işaretler, 2 = yüksek kontrast.</summary>
    public static int AccessMode;
    /// <summary>Panel görünümü (14.12 kullanıcı kararı): 0 koyu cam (varsayılan), 1 kâğıt.</summary>
    public static int PanelLook;
    /// <summary>Uçuş ekranı yoğunluğu (14.12 kullanıcı isteği "olabildiğince sade"): 0 sade (varsayılan), 1 normal, 2 ayrıntılı.</summary>
    public static int HudDensity;
    /// <summary>Bağlamsal ipuçları (karar 392) ve görülenler.</summary>
    public static bool Tips = true;
    /// <summary>Alt eylem çubuğu görünsün mü (görev 189). Tuşları bilen oyuncu kapatabilir.</summary>
    public static bool ActionBar = true;
    /// <summary>Mini harita (görev 208) ve dev gemi ağır çekimi (görev 211).</summary>
    public static bool Minimap = true, SlowMo = true;
    /// <summary>Hata raporu yerel dosyaya yazılsın mı (karar 380: varsayılan kapalı).</summary>
    public static bool CrashReports;
    /// <summary>Bildirilen son rapor dosyasının adı.</summary>
    public static string LastReportSeen = "";
    public static readonly HashSet<string> TipsSeen = new();
    private static bool _loaded;

    public static void LoadAndApply(SceneTree tree)
    {
        if (!_loaded)
        {
            var cfg = new ConfigFile();
            UiScaleIndex = AutoUiScale();
            if (cfg.Load(FilePath) == Error.Ok)
            {
                Fullscreen = (bool)cfg.GetValue("display", "fullscreen", false);
                UiScaleIndex = Mathf.Clamp((int)cfg.GetValue("display", "ui_scale", AutoUiScale()), 0, UiScales.Length - 1);
                VfxQuality = Mathf.Clamp((int)cfg.GetValue("display", "vfx", 2), 0, 2);
                Bloom = (bool)cfg.GetValue("display", "bloom", true);
                NewArt = (bool)cfg.GetValue("display", "new_art", true);
                PostFx = (bool)cfg.GetValue("display", "postfx", true);
                Distortion = (bool)cfg.GetValue("access", "distortion", true);
                Locale = (string)cfg.GetValue("game", "locale", "");
                VolMaster = (float)cfg.GetValue("audio", "master", VolMaster);
                VolMusic = (float)cfg.GetValue("audio", "music", VolMusic);
                VolSfx = (float)cfg.GetValue("audio", "sfx", VolSfx);
                VolUi = (float)cfg.GetValue("audio", "ui", VolUi);
                ScreenShake = (bool)cfg.GetValue("access", "shake", ScreenShake);
                AccessMode = Mathf.Clamp((int)cfg.GetValue("access", "mode", 0), 0, 2);
                PanelLook = 0; // v0.50: kâğıt (kehribar/krem) görünüm kaldırıldı; tek görünüm koyu cam
                HudDensity = Mathf.Clamp((int)cfg.GetValue("display", "hud_density", 0), 0, 2);
                Tips = (bool)cfg.GetValue("game", "tips", true);
                ActionBar = (bool)cfg.GetValue("game", "action_bar", true);
                Minimap = (bool)cfg.GetValue("game", "minimap", true);
                SlowMo = (bool)cfg.GetValue("access", "slowmo", true);
                CrashReports = (bool)cfg.GetValue("game", "crash_reports", false);
                LastReportSeen = (string)cfg.GetValue("game", "last_report", "");
                TipsSeen.Clear();
                foreach (var t in ((string)cfg.GetValue("game", "tips_seen", "")).Split(',', System.StringSplitOptions.RemoveEmptyEntries)) TipsSeen.Add(t);
                Keybinds.Load(cfg);
            }
            _loaded = true;
        }
        if (OS.GetCmdlineUserArgs().Any(a => a == "--paper-look")) PanelLook = 1; // bulutta görsel kontrol
        if (OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--hud=")) is { } hudArg && int.TryParse(hudArg[6..], out int hd)) HudDensity = Mathf.Clamp(hd, 0, 2);
        // bulutta görsel kontrol: --gfx=0|1|2 kalite, --no-post ekran efektleri kapalı
        if (OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--gfx=")) is { } gq && int.TryParse(gq[6..], out int gqi)) VfxQuality = Mathf.Clamp(gqi, 0, 2);
        if (OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--art=")) is { } artArg) NewArt = artArg != "--art=old"; // bulutta karşılaştırma
        if (OS.GetCmdlineUserArgs().Any(a => a == "--no-post")) { PostFx = false; Bloom = false; } // bulutta görsel kontrol
        UiTheme.Install();
        if (OS.GetCmdlineUserArgs().Any(a => a.StartsWith("--ui-scale="))) UiScaleIndex = Mathf.Clamp(AutoUiScale(), 0, UiScales.Length - 1);
        Apply(tree);
    }

    /// <summary>İlk açılışta (kayıtlı ayar yokken) küçük ekranlarda arayüz %125: 1366x768'de yazılar okunur kalsın.</summary>
    private static int AutoUiScale()
    {
        if (OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--ui-scale=")) is { } arg && int.TryParse(arg.Split('=')[1], out int forced)) return forced;
        if (DisplayServer.GetName() == "headless") return 0;
        return DisplayServer.ScreenGetSize().Y <= 800 ? 1 : 0;
    }

    public static void Apply(SceneTree tree)
    {
        if (DisplayServer.GetName() != "headless")
            DisplayServer.WindowSetMode(Fullscreen ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed);
        tree.Root.ContentScaleFactor = UiScales[UiScaleIndex];
        if (!string.IsNullOrEmpty(Locale)) TranslationServer.SetLocale(Locale);
        AudioDirector.ApplyVolumes(VolMaster, VolMusic, VolSfx, VolUi);
    }

    public static void Save()
    {
        var cfg = new ConfigFile();
        cfg.SetValue("display", "fullscreen", Fullscreen);
        cfg.SetValue("display", "ui_scale", UiScaleIndex);
        cfg.SetValue("display", "vfx", VfxQuality);
        cfg.SetValue("display", "bloom", Bloom);
        cfg.SetValue("display", "new_art", NewArt);
        cfg.SetValue("display", "postfx", PostFx);
        cfg.SetValue("access", "distortion", Distortion);
        cfg.SetValue("game", "locale", Locale);
        cfg.SetValue("audio", "master", VolMaster);
        cfg.SetValue("audio", "music", VolMusic);
        cfg.SetValue("audio", "sfx", VolSfx);
        cfg.SetValue("audio", "ui", VolUi);
        cfg.SetValue("access", "shake", ScreenShake);
        cfg.SetValue("access", "mode", AccessMode);
        cfg.SetValue("display", "panel_look", PanelLook);
        cfg.SetValue("display", "hud_density", HudDensity);
        cfg.SetValue("game", "tips", Tips);
        cfg.SetValue("game", "action_bar", ActionBar);
        cfg.SetValue("game", "minimap", Minimap);
        cfg.SetValue("access", "slowmo", SlowMo);
        cfg.SetValue("game", "crash_reports", CrashReports);
        cfg.SetValue("game", "last_report", LastReportSeen);
        cfg.SetValue("game", "tips_seen", string.Join(",", TipsSeen));
        Keybinds.Save(cfg);
        cfg.Save(FilePath);
    }
}
