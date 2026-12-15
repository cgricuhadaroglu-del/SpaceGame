using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;

namespace Uzay.Sim.Combat;

/// <summary>
/// Silah, zırh ve motor karakteri (v0.61, kullanıcı 15.12: "motor çeşitliliği gerekli... zırhlar ve silahlar da farklılaşmalı").
/// Kurallar veriyle sürülür (PartDef alanları), burada yalnız ortak hesap durur:
///  - dönen namlu (SpinUp): tetik basılıyken hızlanır, bırakınca yavaşlar; atış hızı SpinFloor..1 arası;
///  - darbe (Burst/BurstPause): art arda N atış, sonra bekleme;
///  - sapma (Jitter): belirlenimci (gemi, parça, adım) karması, sim rastgele akışına dokunmaz;
///  - menzil hasarı (RangeDamage): merminin kat ettiği yol oranında doğrusal;
///  - katman çarpanları (VsShield/VsArmor/VsHull) ve zırh malzemesi direnci (Kinetic/Energy/ExplosiveResist);
///  - kristal zırh emdiği enerji hasarının bir kısmını kalkana verir;
///  - motor toparlanması (Spool): itki ağırlıklı ortalama süre.
/// </summary>
public static class Arsenal
{
    /// <summary>Dönen namlunun durağan atış hızı oranı ve yavaşlama hızı (hızlanmanın katı).</summary>
    public const float SpinFloor = 0.3f, SpinDown = 1.5f;
    /// <summary>Kristal zırhın emdiği enerji hasarından kalkana geçen pay.</summary>
    public const float CrystalToShield = 0.3f;

    public static float SpinFactor(PartDef def, float spin) => def.SpinUp > 0 ? SpinFloor + (1f - SpinFloor) * Math.Clamp(spin, 0f, 1f) : 1f;

    /// <summary>Her adım: tetik basılı ve silah çalışabiliyorsa hızlanır, değilse yavaşlar.</summary>
    public static void StepSpin(Ship ship, int part, PartDef def, bool firing, float dt)
    {
        if (def.SpinUp <= 0) return;
        float s = ship.Spin[part] + (firing ? dt / def.SpinUp : -dt * SpinDown / def.SpinUp);
        ship.Spin[part] = Math.Clamp(s, 0f, 1f);
    }

    /// <summary>Atıştan sonraki bekleme (sn, çarpansız): darbe dolduysa uzun ara.</summary>
    public static float BaseCooldown(Ship ship, int part, PartDef def)
    {
        float rate = def.FireRate * SpinFactor(def, ship.Spin[part]);
        if (def.Burst > 1)
        {
            if (++ship.BurstShots[part] >= def.Burst) { ship.BurstShots[part] = 0; return def.BurstPause; }
        }
        return 1f / rate;
    }

    /// <summary>Sapma açısı (radyan): -J/2..+J/2, belirlenimci.</summary>
    public static float JitterAngle(PartDef def, int shipId, int part, long tick, int pellet = 0)
    {
        if (def.Jitter <= 0) return 0f;
        uint h = (uint)(shipId * 73856093) ^ (uint)(part * 19349663) ^ (uint)(tick * 83492791) ^ (uint)(pellet * 2654435761u);
        h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
        float u = (h & 0xFFFF) / 65535f - 0.5f;
        return u * def.Jitter * MathF.PI / 180f;
    }

    /// <summary>Menzil hasarı: ömrün harcanan oranına göre 1 → RangeDamage.</summary>
    public static float RangeFactor(Projectile p)
    {
        if (p.RangeDamage == 1f || p.Life0 <= 0) return 1f;
        float t = Math.Clamp(1f - p.Life / p.Life0, 0f, 1f);
        return 1f + (p.RangeDamage - 1f) * t;
    }

    /// <summary>Zırh malzemesinin hasar türüne çarpanı.</summary>
    public static float Resist(PartDef armor, DamageType type) => type switch
    {
        DamageType.Kinetic => armor.KineticResist,
        DamageType.Energy => armor.EnergyResist,
        _ => armor.ExplosiveResist,
    };

    /// <summary>İtki ağırlıklı ortalama toparlanma süresi (sn).</summary>
    public static float SpoolTime(ShipDesign d)
    {
        float t = 0, w = 0;
        foreach (var p in d.Parts)
            if (p.Def.Category == PartCategory.Engine && p.Def.Thrust > 0) { t += p.Def.Spool * p.Def.Thrust; w += p.Def.Thrust; }
        return w > 0 ? t / w : 0f;
    }

    /// <summary>Motor teknolojisi (görüntü ve arayüz): etiketlerden.</summary>
    public static string EngineTech(PartDef d)
    {
        foreach (var t in EngineTechs) if (d.HasTag(t)) return t;
        return "chemical";
    }
    public static readonly string[] EngineTechs = { "grav", "antimatter", "torch", "fusion", "nuclear", "plasma", "pulse", "ion", "afterburner", "vector" };

    /// <summary>Zırh malzemesi (görüntü ve arayüz): etiketlerden; yoksa çelik.</summary>
    public static string ArmorMaterial(PartDef d)
    {
        foreach (var t in Materials) if (d.HasTag(t)) return t;
        return "steel";
    }
    public static readonly string[] Materials = { "composite", "ceramic", "dense", "crystal", "bio", "reactive", "nanite" };
}
