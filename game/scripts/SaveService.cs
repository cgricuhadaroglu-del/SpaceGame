using System;
using Godot;
using Uzay.Sim;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>
/// Kayıt dosyaları: user://saves/{auto,manual}.json (Windows'ta %APPDATA%/Godot/app_userdata/Uzay/saves).
/// Kurallar ve biçim Uzay.Sim.World.SaveSystem içinde; burası yalnız dosya okur/yazar.
/// İki yuva (otomatik + elle) + dönen yedekler user://saves/backups (karar 394, kural Uzay.Sim.World.Backups).
/// Steam Cloud yayında.
/// </summary>
public static class SaveService
{
    public const string Dir = "user://saves";
    public const string Auto = "auto";
    public const string Manual = "manual";

    public const string BackupDir = Dir + "/backups";

    private static string PathOf(string slot) => $"{Dir}/{slot}.json";

    /// <summary>Yedek dosyaları, en yeni önce (ad, değişme zamanı).</summary>
    public static System.Collections.Generic.List<Backups.Entry> ListBackups()
    {
        var list = new System.Collections.Generic.List<Backups.Entry>();
        using var dir = DirAccess.Open(BackupDir);
        if (dir is null) return list;
        foreach (var f in dir.GetFiles())
        {
            if (!f.EndsWith(".json")) continue;
            ulong t = FileAccess.GetModifiedTime($"{BackupDir}/{f}");
            list.Add(new Backups.Entry(f[..^5], DateTimeOffset.FromUnixTimeSeconds((long)t).LocalDateTime));
        }
        list.Sort((a, b) => b.Time.CompareTo(a.Time));
        return list;
    }

    /// <summary>Üzerine yazmadan önce eski kaydı yedekle (kurala göre) ve fazla yedekleri sil.</summary>
    private static void Rotate(string slot)
    {
        if (!Exists(slot)) return;
        var (backup, delete) = Backups.Plan(slot, ListBackups(), DateTime.Now, slot == Manual);
        DirAccess.MakeDirRecursiveAbsolute(BackupDir);
        foreach (var d in delete) DirAccess.RemoveAbsolute($"{BackupDir}/{d}.json");
        if (backup) DirAccess.CopyAbsolute(PathOf(slot), $"{BackupDir}/{Backups.NameFor(slot, DateTime.Now)}.json");
    }

    /// <summary>Yedek yuvası adı: Read() ile okunabilir.</summary>
    public static string BackupSlot(string name) => "backups/" + name;

    public static bool Write(Simulation sim, string slot)
    {
        try
        {
            DirAccess.MakeDirRecursiveAbsolute(Dir);
            Rotate(slot);
            var save = SaveSystem.Capture(sim, DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
            // önce geçici dosyaya yaz, sonra taşı: yazarken kapanırsa eski kayıt bozulmasın
            string tmp = PathOf(slot) + ".tmp";
            using (var f = FileAccess.Open(tmp, FileAccess.ModeFlags.Write))
            {
                if (f is null) return false;
                f.StoreString(SaveSystem.ToJson(save));
            }
            DirAccess.RenameAbsolute(tmp, PathOf(slot));
            LegacyStore.Update(sim); // miras (görev 65)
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
