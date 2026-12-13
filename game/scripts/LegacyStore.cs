using System;
using System.Text.Json;
using Godot;
using Uzay.Sim.Data;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>Miras dosyası (görev 65, karar 352): user://legacy.json, bütün kariyerlerin ün puanları. Kayıtlardan bağımsız.</summary>
public static class LegacyStore
{
    public const string FilePath = "user://legacy.json";

    public static LegacyData Load()
    {
        try
        {
            if (!FileAccess.FileExists(FilePath)) return LegacyData.Empty;
            var text = FileAccess.GetFileAsString(FilePath);
            return JsonSerializer.Deserialize<LegacyData>(text, GameCatalog.JsonOptions) ?? LegacyData.Empty;
        }
        catch (Exception e)
        {
            GD.PushWarning($"[Uzay] Miras dosyası okunamadı: {e.Message}");
            return LegacyData.Empty;
        }
    }

    /// <summary>Bu kariyerin puanını yazar (her kayıtta çağrılır).</summary>
    public static void Update(Uzay.Sim.Simulation sim)
    {
        try
        {
            var data = Legacy.Record(Load(), sim);
            using var f = FileAccess.Open(FilePath, FileAccess.ModeFlags.Write);
            f?.StoreString(JsonSerializer.Serialize(data, GameCatalog.JsonOptions));
        }
        catch (Exception e)
        {
            GD.PushWarning($"[Uzay] Miras dosyası yazılamadı: {e.Message}");
        }
    }
}
