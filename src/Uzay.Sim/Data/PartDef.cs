namespace Uzay.Sim.Data;

public enum DamageType
{
    Kinetic,
    Energy,
    /// <summary>Patlayıcı (füze): kalkana zayıf, zırha ve gövdeye güçlü.</summary>
    Explosive,
}

public enum PartCategory
{
    Reactor,
    Engine,
    Weapon,
    Turret,
    Shield,
    Armor,
    Cargo,
    MiningLaser,
    Bridge,
    /// <summary>Tarayıcı (karar 364): sistem taraması.</summary>
    Scanner,
}

/// <summary>
/// Tek parça veri kaydı (karar 303). Dosya: game/data/parts/&lt;id&gt;.json.
/// Birimler: kütle ton, itki kN benzeri soyut birim, enerji soyut birim.
/// Boyut hücre cinsinden (1 hücre = 1 dünya birimi).
/// </summary>
public sealed record PartDef
{
    public required string Id { get; init; }
    public required PartCategory Category { get; init; }
    public int Width { get; init; } = 1;
    public int Height { get; init; } = 1;
    public float Mass { get; init; }
    public float Hp { get; init; }
    public float PowerOutput { get; init; }
    public float PowerDraw { get; init; }
    /// <summary>Ana (ileri) itki. Yalnız motorlar.</summary>
    public float Thrust { get; init; }
    /// <summary>Manevra itkisi: geri, yana kayma.</summary>
    public float ManeuverThrust { get; init; }
    /// <summary>Dönüş torku (jiroskop, manevra iticileri).</summary>
    public float Torque { get; init; }
    public float Cargo { get; init; }

    // --- Silah / taret ---
    /// <summary>Atış başına hasar.</summary>
    public float Damage { get; init; }
    /// <summary>Saniyedeki atış.</summary>
    public float FireRate { get; init; }
    public float ProjectileSpeed { get; init; }
    /// <summary>Menzil (birim). Mermi ömrü = menzil / hız.</summary>
    public float Range { get; init; }
    public DamageType DamageType { get; init; } = DamageType.Kinetic;
    /// <summary>Taret dönüş hızı (radyan/sn).</summary>
    public float TurnRate { get; init; }

    // --- Kalkan üreteci ---
    public float ShieldCapacity { get; init; }
    /// <summary>Saniyede yenilenen kalkan (hasar aldıktan sonra kısa bir beklemeden sonra).</summary>
    public float ShieldRegen { get; init; }

    // --- Madencilik lazeri ---
    /// <summary>Saniyede kazılan birim.</summary>
    public float MineRate { get; init; }

    /// <summary>İstasyonda satın alma fiyatı (kredi).</summary>
    public float Price { get; init; }
    /// <summary>Mermili silah: gemi mermi deposuna kattığı mermi (karar 70: mermili silah ikmal ister, enerji silahı istemez).</summary>
    public int Magazine { get; init; }
    /// <summary>Atış başına saçma sayısı (şarapnel topu). 1 = tek mermi.</summary>
    public int Pellets { get; init; } = 1;
    /// <summary>Saçmaların yayılma açısı (derece, toplam).</summary>
    public float Spread { get; init; }
    /// <summary>Güdümlü mermi dönüş hızı (radyan/sn). 0 = güdümsüz.</summary>
    public float Homing { get; init; }
    /// <summary>Zırh: patlayıcı hasar çarpanı (reaktif zırh &lt; 1).</summary>
    public float ExplosiveResist { get; init; } = 1f;

    public bool IsGun => Category is PartCategory.Weapon or PartCategory.Turret;

    public string[] Tags { get; init; } = Array.Empty<string>();
}
