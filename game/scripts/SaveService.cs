using System;
using Godot;
using Uzay.Sim;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>
/// Kayıt dosyaları: user://saves/{auto,manual}.json (Windows'ta %APPDATA%/Godot/app_userdata/Uzay/saves).
/// Kurallar ve biçim Uzay.Sim.World.SaveSystem içinde; burası yalnız dosya okur/yazar.
/// Varsayım: dilimde iki yuva yeter (otomatik + elle). Steam Cloud ve yedekler (karar 394) sonra.
/// </summary>
public static class SaveService
{
    public const string Dir = "user://saves";
    public const string Auto = "auto";
    public const string Manual = "manual";

    private static string PathOf(string slot) => $"{Dir}/{slot}.json";

    public static bool Write(Simulation sim, string slot)
    {
        try
        {
            DirAccess.MakeDirRecursiveAbsolute(Dir);
            var save = SaveSystem.Capture(sim, DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
            // önce geçici dosyaya yaz, sonra taşı: yazarken kapanırsa eski kayıt bozulmasın
            string tmp = PathOf(slot) + ".tmp";
            using (var f = FileAccess.Open(tmp, FileAccess.ModeFlags.Write))
            {
                if (f is null) return false;
                f.StoreString(SaveSystem.ToJson(save));
            }
            DirAccess.RenameAbsolute(tmp, PathOf(slot));
            return true;
        }
        catch (Exception e)
        {
            GD.PushError($"[Uzay] Kayıt yazılamadı: {e.Message}");
            return false;
        }
    }

    public static bool Exists(string slot) => FileAccess.FileExists(PathOf(slot));

    /// <summary>En yeni kayıt yuvası (yoksa null).</summary>
    public static string? Latest()
    {
        string? best = null;
        ulong bestTime = 0;
        foreach (var slot in new[] { Auto, Manual })
        {
            if (!Exists(slot)) continue;
            ulong t = FileAccess.GetModifiedTime(PathOf(slot));
            if (best is null || t > bestTime) { best = slot; bestTime = t; }
        }
        return best;
    }

    public static SaveGame Read(string slot)
    {
        var text = FileAccess.GetFileAsString(PathOf(slot));
        if (string.IsNullOrEmpty(text)) throw new SaveException($"{slot}: okunamadı");
        return SaveSystem.FromJson(text);
    }
}
