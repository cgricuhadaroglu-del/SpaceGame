namespace Uzay.Sim.Data;

/// <summary>Dilim ekonomisi. Dosya: game/data/economy.json.</summary>
public sealed record EconomyDef
{
    public List<GoodDef> Goods { get; init; } = new();
    public List<StationDef> Stations { get; init; } = new();
    public List<AsteroidFieldDef> Fields { get; init; } = new();
    public float StartCredits { get; init; } = 500;
    /// <summary>Başlangıç mürettebatı (temel gemiyi tam kadro yapar).</summary>
    public int StartCrew { get; init; } = 6;
    /// <summary>Oyuncunun başladığı istasyon.</summary>
    public string StartStation { get; init; } = "";
    /// <summary>Başlangıç ve kayıpta verilen temel gemi (karar 465'in basit hali).</summary>
    public string BasicShip { get; init; } = "";
    /// <summary>Korsanların kullandığı şablon.</summary>
    public string PirateShip { get; init; } = "";
    /// <summary>Tehlikeli sistemlerde akıncıya karışan korsan tasarımları (görev 74).</summary>
    public List<string> PirateVariants { get; init; } = new();
    /// <summary>Kül gölgesi (görev 79).</summary>
    public string AshShip { get; init; } = "";
    /// <summary>Korsan çıkış aralığı (sn) ve aynı anda en fazla korsan.</summary>
    public float PirateInterval { get; init; } = 90;
    public int MaxPirates { get; init; } = 2;
    /// <summary>Korsan başına ödül (kredi).</summary>
    public float PirateBounty { get; init; } = 120;
    /// <summary>Gemi kaybında yeniden doğma bekleme süresi (sn).</summary>
    public float RespawnDelay { get; init; } = 3;
    /// <summary>Yanaşma için en yüksek hız.</summary>
    public float DockSpeed { get; init; } = 4;
    /// <summary>Alış ve satış fiyatı farkı (oran, ör. 0.05 = %5 yukarı/aşağı).</summary>
    public float Spread { get; init; } = 0.06f;
    /// <summary>Parça istasyona geri satılırken fiyatın bu oranı ödenir.</summary>
    /// <summary>Tersanede satılan filo gemileri (blueprint kimlikleri).</summary>
    public List<string> FleetShips { get; init; } = new();
    public float PartResale { get; init; } = 0.5f;
    public int Seed { get; init; } = 1234;

    // ---- korsan yuvası
    /// <summary>Yuvanın şablonu (boşsa yuva yok).</summary>
    public string PirateNest { get; init; } = "";
    /// <summary>Savunma kulesi şablonu (World.Defense).</summary>
    public string DefenseTower { get; init; } = "defense_tower";
    public float NestBounty { get; init; } = 1500;
    /// <summary>Oyuncu bu mesafedeyken yuva korsan çıkarır.</summary>
    public float NestRange { get; init; } = 220;
    public float NestLaunchInterval { get; init; } = 20;

    // ---- NPC trafiği (karar 313: orta yoğunluk, ekonomiyi yansıtır)
    /// <summary>Cumhuriyet sisteminde aynı anda en fazla tüccar; sahipsiz sistemde yarısı, korsan bölgesinde yok.</summary>
    public int MaxTraders { get; init; } = 4;
    /// <summary>Yeni tüccar aralığı (sn), istasyon sayısına bölünür.</summary>
    public float TrafficInterval { get; init; } = 24;
    /// <summary>Tüccar başına taşınan mal.</summary>
    public float TraderCargo { get; init; } = 15;
    /// <summary>Tüccarların kullandığı şablonlar.</summary>
    public List<string> TraderShips { get; init; } = new();

    // ---- olay kartları (karar 360: takvim hafifçe olay üretir, sıkı süre yok)
    public float EventIntervalMin { get; init; } = 240;
    public float EventIntervalMax { get; init; } = 420;
    public List<EventDef> Events { get; init; } = new();
    /// <summary>Başlangıç senaryoları (karar 339).</summary>
    public List<ScenarioDef> Scenarios { get; init; } = new();
}

/// <summary>Olay kartı. Kind kodda tanımlı etkiyi seçer; Amount etkinin büyüklüğü (türe göre).</summary>
public sealed record EventDef
{
    public required string Id { get; init; }
    public required string Kind { get; init; }
    public float Weight { get; init; } = 1;
    public float Amount { get; init; }
}

public sealed record GoodDef
{
    public required string Id { get; init; }
    public float BasePrice { get; init; }
    /// <summary>Kaynak grubu rengi (karar 437), "#rrggbb".</summary>
    public string Color { get; init; } = "#cccccc";
    /// <summary>Kaçak mal (karar 412): cumhuriyet sisteminde devriye taramasında el konur, ceza + aranma.</summary>
    public bool Contraband { get; init; }
}

public sealed record StationDef
{
    public required string Id { get; init; }
    public string NameKey { get; init; } = "";
    /// <summary>Ad çevirisindeki {0} yerine gelen sözcük (üretilen istasyonlarda sistem adı).</summary>
    public string NameArg { get; init; } = "";
    /// <summary>Arketip kimliği (harita ekonomi katmanı simgesi için); el yapımı istasyonlarda boş.</summary>
    public string Kind { get; init; } = "";
    public float X { get; init; }
    public float Y { get; init; }
    /// <summary>Yanaşma yarıçapı (birim).</summary>
    public float Radius { get; init; } = 10;
    public List<MarketEntryDef> Market { get; init; } = new();
    public List<string> SellsParts { get; init; } = new();
    /// <summary>Üretim tarifleri (GDD MVP: 2-3 kısa zincir).</summary>
    public List<RecipeDef> Recipes { get; init; } = new();
}

/// <summary>
/// Üretim tarifi: Seconds saniyede bir kez In mallarını tüketip Out mallarını üretir.
/// Girdi yetmezse ya da çıktı deposu (hedefin 4 katı) doluysa durur. Böylece zincirler taşımaya bağlıdır.
/// </summary>
public sealed record RecipeDef
{
    public Dictionary<string, float> In { get; init; } = new();
    public Dictionary<string, float> Out { get; init; } = new();
    public float Seconds { get; init; } = 10;
}

/// <param name="Good">Mal kimliği.</param>
/// <param name="Stock">Başlangıç stoğu.</param>
/// <param name="Target">Fiyatın taban fiyata eşit olduğu "olağan" stok.</param>
/// <param name="Rate">Dakikada stok değişimi: + üretir, - tüketir.</param>
public sealed record MarketEntryDef(string Good, float Stock, float Target, float Rate);

public sealed record AsteroidFieldDef
{
    public float X { get; init; }
    public float Y { get; init; }
    public float Radius { get; init; } = 60;
    public int Count { get; init; } = 40;
    public List<FieldGoodDef> Goods { get; init; } = new();
    public float MinAmount { get; init; } = 10;
    public float MaxAmount { get; init; } = 40;
}

public sealed record FieldGoodDef(string Good, float Weight);

/// <summary>Başlangıç senaryosu: gemi, kredi çarpanı, ambar, itibar, mürettebat, ilk sözleşme türü.</summary>
public sealed record ScenarioDef
{
    public string Id { get; init; } = "";
    public string Ship { get; init; } = "";
    public float Credits { get; init; } = 1f;
    public Dictionary<string, float> Cargo { get; init; } = new();
    /// <summary>Başlangıç sisteminin sahibi cumhuriyete itibar.</summary>
    public float Reputation { get; init; }
    public int Crew { get; init; } = -1;
    /// <summary>"hunt", "delivery" ya da boş: başlangıç istasyonundan kabul edilen ilk sözleşme.</summary>
    public string Contract { get; init; } = "";
    /// <summary>Senaryoda rehber görev açılsın mı (ilk oyun senaryosu).</summary>
    public bool Tutorial { get; init; }
}
