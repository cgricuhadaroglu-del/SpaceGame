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
    /// <summary>Hangar (görev 142): avcı dronu taşır ve fırlatır.</summary>
    Hangar,
    /// <summary>Yardımcı donanım (görev 143): onarım ışını vb.</summary>
    Utility,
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
    /// <summary>Teknoloji kademesi 1-5 (kullanıcı 13.12: her şey teknolojiyle açılır). T1 baştan açık.</summary>
    public int Tier { get; init; } = 1;
    /// <summary>Çizim kimliği (yoksa Id): kademeli sürümler temel çizimi kullanır.</summary>
    public string? Sprite { get; init; }
    /// <summary>Benzersiz olay ödülü (dükkânda satılmaz, kilit yok).</summary>
    public bool Unique { get; init; }
    public string Art => Sprite ?? Id;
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
    /// <summary>Zırh malzemesi (v0.61): kinetik ve enerji hasar çarpanı (1'in altı dirençli, üstü kırılgan).</summary>
    public float KineticResist { get; init; } = 1f;
    public float EnergyResist { get; init; } = 1f;

    // --- Silah karakteri (v0.61, Combat/Arsenal.cs) ---
    /// <summary>Dönen namlu: tam atış hızına çıkma süresi (sn). 0 = hep tam hız. Durağan hız <see cref="Combat.Arsenal.SpinFloor"/> katı.</summary>
    public float SpinUp { get; init; }
    /// <summary>Darbe: art arda atış sayısı; sonra <see cref="BurstPause"/> sn beklenir. 0 = sürekli ateş.</summary>
    public int Burst { get; init; }
    public float BurstPause { get; init; }
    /// <summary>Atış başına rastgele sapma (derece, toplam koni).</summary>
    public float Jitter { get; init; }
    /// <summary>Menzil sonundaki hasar çarpanı (namluda 1, doğrusal). Pompalı &lt; 1, keskin nişancı &gt; 1.</summary>
    public float RangeDamage { get; init; } = 1f;
    /// <summary>Silaha özel katman çarpanları (hasar türü çarpanının üstüne): kalkan bozucu, ısıl mızrak.</summary>
    public float VsShield { get; init; } = 1f;
    public float VsArmor { get; init; } = 1f;
    public float VsHull { get; init; } = 1f;
    /// <summary>Atış başına ikmal yükü (mürettebat taşıması): şeritli silahlarda 1'in altı.</summary>
    public float ShotLoad { get; init; } = 1f;
    /// <summary>Sürekli ateşte saniyedeki atış (darbe arası bekleme dahil).</summary>
    public float SustainedRate => Burst > 1 && FireRate > 0 ? Burst / ((Burst - 1) / FireRate + BurstPause) : FireRate;

    // --- Motor teknolojisi (v0.61) ---
    /// <summary>İtkinin sıfırdan tama çıkma süresi (sn). 0 = anında. İyon ve nükleer yavaş toparlar.</summary>
    public float Spool { get; init; }

    /// <summary>Kondansatör sığası (enerji tamponu, tur 32).</summary>
    public float Capacity { get; init; }

    public bool IsGun => Category is PartCategory.Weapon or PartCategory.Turret;
    /// <summary>Onarım ışını: saniyede gövde puanı (görev 143).</summary>
    public float RepairRate { get; init; }
    /// <summary>Hangardaki dron sayısı (görev 142).</summary>
    public int Drones { get; init; }
    public bool HasTag(string t) => Array.IndexOf(Tags, t) >= 0;
    /// <summary>Silah boyutu 0 küçük, 1 orta, 2 büyük (görev 137): hücre alanından; "heavy" etiketi büyük yapar.</summary>
    public int WeaponSize => HasTag("heavy") ? 2 : Width * Height <= 2 ? 0 : Width * Height <= 4 ? 1 : 2;

    /// <summary>Biçimli zırh (1×1): "wedge", "tri", "bevel", "round" (<see cref="Ships.CellShapes"/>). Yalnız aynı biçimli gövde karesine konur.</summary>
    public string? Shape { get; init; }
    /// <summary>En küçük gövde boyut sınıfı (0 S .. 4 XXL): büyük gemi parçaları küçük gövdeye takılmaz.</summary>
    public int MinClass { get; init; }

    public string[] Tags { get; init; } = Array.Empty<string>();
}
