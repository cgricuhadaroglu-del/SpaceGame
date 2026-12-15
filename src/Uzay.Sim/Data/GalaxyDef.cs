namespace Uzay.Sim.Data;

/// <summary>
/// Galaksi üretici ayarları (game/data/galaxy.json). Karar 354: seed + boyut + yoğunluk;
/// karar 362-363: sistem başına 3-8 gezegen, tür + rastgele özellik.
/// </summary>
public sealed record GalaxyDef
{
    /// <summary>Üretici kuralı değişince artırılır: eski kayıt aynı seed'den farklı galaksi üretir.</summary>
    public int GeneratorVersion { get; init; } = 1;
    public int SystemCount { get; init; } = 24;
    /// <summary>Harita yarıçapı (harita birimi; sistem içi birimden bağımsız).</summary>
    public float MapRadius { get; init; } = 100;
    /// <summary>Yıldız yoğunluğu: 1 = olağan. Büyüdükçe sistemler sıklaşır (karar 354).</summary>
    public float Density { get; init; } = 1;
    public int MaxGates { get; init; } = 4;
    /// <summary>Cumhuriyetler arası başlangıç ilişkisi (-100..100). Biriyle itibar kazanmak düşmanında itibar kaybettirir.</summary>
    public List<RelationDef> Relations { get; init; } = new();
    /// <summary>Uzaylı türleri (GDD MVP: 1 ortak, 1 gizem/tehdit).</summary>
    public List<SpeciesDef> Species { get; init; } = new();
    /// <summary>Nadir kaynak bölgesi: uzaylı karakolunun arketipi ve alan türü (normal üretimde seçilmez).</summary>
    public string RareArchetype { get; init; } = "";
    public string RareField { get; init; } = "";
    /// <summary>Ağaç dışı ek kapı hattı olasılığı (döngüler, alternatif rotalar).</summary>
    public float ExtraGateChance { get; init; } = 0.45f;

    /// <summary>Kapıların sistem merkezine uzaklığı (sistem birimi).</summary>
    public float GateDistance { get; init; } = 270;
    public float GateRadius { get; init; } = 10;
    /// <summary>Kapıdan geçmek için en yüksek hız.</summary>
    public float GateSpeed { get; init; } = 8;
    /// <summary>Hızlı atlamada (karar 336) her kapı geçişinin harcadığı oyun süresi (sn).</summary>
    public float HopSeconds { get; init; } = 20;

    public int PlanetsMin { get; init; } = 3;
    public int PlanetsMax { get; init; } = 8;

    public List<StarTypeDef> StarTypes { get; init; } = new();
    public List<PlanetTypeDef> PlanetTypes { get; init; } = new();
    public List<FactionDef> Factions { get; init; } = new();
    public List<StationArchetypeDef> Archetypes { get; init; } = new();
    public List<FieldArchetypeDef> FieldTypes { get; init; } = new();
    public List<DangerDef> Danger { get; init; } = new();
    /// <summary>Sistem adı heceleri: ön + son (+ isteğe bağlı numara).</summary>
    public List<string> NameStarts { get; init; } = new();
    public List<string> NameEnds { get; init; } = new();
}

public sealed record StarTypeDef(string Id, string Color, float Weight, float Size);
public sealed record PlanetTypeDef(string Id, string Color, float Weight);

/// <summary>Closed (v0.59): kapalı güç (Kül). Sistem tutar ama cumhuriyet değildir: pazar, itibar, sözleşme, kanun, tüccar yok;
/// istasyonlarına yanaşılmaz, nöbetçileri herkese düşmandır (<see cref="World.Elders"/>).</summary>
public enum FactionKind { None, Republic, Pirate, Closed }

public sealed record FactionDef
{
    public required string Id { get; init; }
    public string NameKey { get; init; } = "";
    public string Color { get; init; } = "#888888";
    public FactionKind Kind { get; init; }
    /// <summary>Bu tarafın gemilerinin şekil dili (art/source/variants/&lt;stil&gt;), boş = varsayılan çizim.</summary>
    public string ArtStyle { get; init; } = "";
    /// <summary>Küçük güç (GDD MVP: 2 büyük + 2 küçük güç): cumhuriyet kurallarıyla işler ama az sistem alır.</summary>
    public bool Minor { get; init; }
    /// <summary>Kadim ırk (v0.57: Kül, Sayıcılar): ana sahiplik dağıtımına girmez (Kül ayrıca Closed türündedir, Sayıcılar cumhuriyet);
    /// galaksi kurulduktan sonra ayrı bir adımda sahipsiz sınırdan birkaç sistem alır (<see cref="World.GalaxyGenerator"/> PlaceElders).</summary>
    public bool Elder { get; init; }
}

/// <summary>Üretilen istasyonların şablonu: pazar ve satılan parçalar (stok ±%30 oynar).</summary>
public sealed record StationArchetypeDef
{
    public required string Id { get; init; }
    public string NameKey { get; init; } = "";
    public float Weight { get; init; } = 1;
    public float Radius { get; init; } = 12;
    /// <summary>Hangi sahiplerin sisteminde çıkabilir.</summary>
    public List<FactionKind> Owners { get; init; } = new() { FactionKind.Republic, FactionKind.None };
    public List<MarketEntryDef> Market { get; init; } = new();
    /// <summary>Sonradan eklenen mallar (6. tur: onarım kiti): rastgele akışı tüketmez, eski seed galaksileri değişmez.</summary>
    public List<MarketEntryDef> ExtraMarket { get; init; } = new();
    public List<string> SellsParts { get; init; } = new();
    public List<RecipeDef> Recipes { get; init; } = new();
}

public sealed record FieldArchetypeDef
{
    public required string Id { get; init; }
    public float Weight { get; init; } = 1;
    public List<FieldGoodDef> Goods { get; init; } = new();
    public float MinAmount { get; init; } = 10;
    public float MaxAmount { get; init; } = 40;
}

/// <summary>Tehlike düzeyine göre korsan sıklığı. 0 = cumhuriyet çekirdeği, 1 = sınır, 2 = korsan bölgesi.</summary>
public sealed record DangerDef(int Level, float PirateInterval, int MaxPirates);

public sealed record RelationDef
{
    public required string A { get; init; }
    public required string B { get; init; }
    public float Value { get; init; }
}

public enum SpeciesKind { Partner, Mystery }

public sealed record SpeciesDef
{
    public required string Id { get; init; }
    public string NameKey { get; init; } = "";
    public SpeciesKind Kind { get; init; }
    public string Color { get; init; } = "#888888";
}
