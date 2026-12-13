using Uzay.Sim.Data;

namespace Uzay.Sim.World;

/// <summary>Bir sesin çalma biçimi: ses kimliği, perde ve kazanç çarpanı.</summary>
public readonly record struct SoundCue(string Id, float Pitch, float Gain);

/// <summary>
/// Silah ve patlama seslerinin seçimi (karar 527-530, görev 601-606). Görüntü katmanından bağımsız, test edilebilir.
/// Silah: türe göre ses (top, lazer, ışın, plazma, füze, ağır), kademe yükseldikçe perde düşer ve ses dolgunlaşır.
/// Patlama: gövde boyut sınıfına göre küçük / büyük / dev; özel anlar (amiral gemisi, savaş ağası) her zaman duyulur.
/// </summary>
public static class SoundPick
{
    /// <summary>Kademe başına perde düşüşü ve kazanç artışı.</summary>
    public const float PitchPerTier = 0.06f, GainPerTier = 0.08f;

    public static string WeaponSound(PartDef def)
    {
        var t = def.Tags;
        if (t.Contains("missile") || t.Contains("torpedo")) return t.Contains("torpedo") || t.Contains("heavy") ? "shot_heavy" : "shot_missile";
        if (t.Contains("plasma") || t.Contains("nova")) return "shot_plasma";
        if (t.Contains("beam")) return "shot_beam";
        if (t.Contains("heavy") || t.Contains("rail")) return "shot_heavy";
        if (t.Contains("pd")) return "shot_energy";
        return def.DamageType switch
        {
            DamageType.Energy => "shot_energy",
            DamageType.Explosive => "shot_missile",
            _ => "shot_kinetic",
        };
    }

    public static SoundCue Weapon(PartDef def)
    {
        int tier = Math.Clamp(def.Tier, 1, 5);
        return new SoundCue(WeaponSound(def), 1.04f - PitchPerTier * (tier - 1), 0.85f + GainPerTier * (tier - 1));
    }

    /// <summary>Gemi patlaması: boyut sınıfı 0-1 küçük, 2-3 büyük, 4+ dev. Özel an ise en az büyük ve uzaktan da duyulur.</summary>
    public static SoundCue Explosion(int sizeClass, float radius, bool special)
    {
        string id = sizeClass >= 4 || radius > 12f ? "explosion_huge" : sizeClass >= 2 || radius > 4.5f || special ? "explosion_big" : "explosion_small";
        float pitch = id == "explosion_small" ? 1.05f - 0.05f * sizeClass : id == "explosion_big" ? 1f - 0.04f * (sizeClass - 2) : 0.92f;
        return new SoundCue(id, MathF.Max(0.75f, pitch), special ? 1.2f : 1f);
    }

    /// <summary>Uzaktan duyulma tabanı: büyük patlama ve özel anlar uzakta da kısık duyulur (karar 529).</summary>
    public static float MinGain(string id, bool special) => special ? 0.5f : id switch { "explosion_huge" => 0.45f, "explosion_big" => 0.3f, _ => 0f };

    /// <summary>
    /// Kalabalık savaş (karar 530): duyma menzilindeki atış sayısından uzak savaş uğultusu düzeyi (0..1).
    /// Yakındaki sesler tek tek çalar, gerisi uğultuya karışır.
    /// </summary>
    public static float Murmur(int shotsPerSecondFar) => Math.Clamp(shotsPerSecondFar / 40f, 0f, 1f);

    /// <summary>Yakın öncelik: aynı karede en çok bu kadar ateş sesi çalınır, en yakındakiler seçilir.</summary>
    public const int NearShotsPerFrame = 6;
}
