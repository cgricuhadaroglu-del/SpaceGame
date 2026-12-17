using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Uzay.Sim.World;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;

namespace Uzay.Sim;

/// <summary>
/// Oyun dünyasının motordan bağımsız kökü. Godot katmanı yalnızca
/// <see cref="Update"/> çağırır, komutları <see cref="Ship.Control"/> ile verir ve durumu okuyup çizer.
/// Adım sırası: yapay zekâ → uçuş → silahlar → mermiler → yok olanları kaldır.
/// </summary>
public sealed class Simulation
{
    private readonly List<Ship> _ships = new();
    private readonly List<Projectile> _projectiles = new();
    private readonly List<HullPiece> _chunks = new();
    /// <summary>Gemilerden kopan gövde parçaları (süzülen enkaz).</summary>
    public IReadOnlyList<HullPiece> Chunks => _chunks;
    internal List<HullPiece> ChunkList => _chunks;
    public int NextChunkId { get; set; } = 1;
    private readonly List<CombatEvent> _events = new();
    private int _nextId = 1;

    public Simulation(FlightSettings? flight = null, CombatSettings? combat = null)
    {
        Flight = flight ?? FlightSettings.Default;
        Combat = combat ?? CombatSettings.Default;
        CurrentSystem = Galaxy[0];
    }

    // --- dünya ve oyuncu (adım 6, MVP-1 galaksi) ---
    private readonly Dictionary<string, GoodDef> _goods = new();
    private Random _rng = new(1234);
    private Random _lootRng = new(4321);
    internal Random FragmentRng = new(555);
    /// <summary>Son kopan parçadan beri kazılan miktar (kayıtta tutulmaz).</summary>
    public float MinedSinceFragment { get; set; }
    public int FragmentsSpawned { get; set; }
    public ExtractionTrail Extraction { get; } = new();
    private int _lostSystem = -1;
    private ShipDesign? _lostDesign;
    private int _lostCrew;
    private int _lostOfficers;
    private float _lostCargo;
    /// <summary>Son gemi kaybının raporu (yeni gemi verildiğinde dolar; arayüz gösterince null'lar).</summary>
    public World.LossReport? LastLoss { get; set; }
    public int ShipsLost => (int)World.Career.Get(this, "ships_lost");
    /// <summary>Kariyer sayaçları (World.Career).</summary>
    public Dictionary<string, float> CareerStats { get; } = new();
    /// <summary>Süren savaş (yoksa null) ve son biten savaşın özeti (arayüz gösterince null'lar).</summary>
    public World.BattleState? Battle { get; set; }
    public World.BattleReport? LastBattle { get; set; }
    /// <summary>Haritada seçilen rota hedefi (World.Route) ve varış bildirimi (arayüz false'a çeker).</summary>
    public int? RouteTarget { get; set; }
    /// <summary>Oyuncu gemisinin adı, boyası, amblemi (World.Livery).</summary>
    public World.LiveryData Livery { get; set; } = World.Livery.Default;
    /// <summary>Zorluk çarpanları (World.Difficulty). Yeni oyunda seçilir, kayıtta.</summary>
    public World.DifficultyData Difficulty { get; set; } = World.Difficulty.Normal;
    /// <summary>Başlangıç senaryosu (World.Scenarios).</summary>
    public string ScenarioId { get; set; } = "";
    public bool RouteArrived { get; set; }
    public int NextWreckId { get; set; } = 1;
    /// <summary>Tersanede satılan tasarımlar (Main doldurur; kayıttan filo kurarken de kullanılır).</summary>
    public List<ShipDesign> ShipyardDesigns { get; } = new();
    /// <summary>Parça kataloğu (oyunda Main verir; testlerde boş olabilir): ırk donanımı için.</summary>
    public Data.GameCatalog? Catalog { get; set; }
    public Dictionary<string, ShipDesign> RaceDesigns { get; } = new();
    /// <summary>Irka özel hazır gemiler (Blueprint.Race dolu; v0.57). Ortak tersane listesine girmez: World.RaceKit seçer.</summary>
    public List<ShipDesign> RaceShips { get; } = new();
    /// <summary>Demo sınırları açık (World.DemoMode).</summary>
    public bool DemoMode { get; set; }
    /// <summary>Bilinen fiyatlar (World.PriceBook): "istasyon|mal" → son görülen.</summary>
    public Dictionary<string, World.PriceQuote> Prices { get; } = new();
    public float PriceTimer { get; set; }
    /// <summary>Filo madencilerinin satışlardan kazandığı toplam kredi.</summary>
    public float FleetIncome { get; set; }

    // ---- mürettebat (World/Crew.cs)
    public int CrewTotal { get; set; }
    public int CrewIdle { get; internal set; }
    public float Morale { get; set; } = 70;
    public float WagesOwed { get; set; }
    public float CrewDayTimer { get; set; }
    public int CrewDeserted { get; set; }
    /// <summary>Geçen oyun günü (Crew.DaySeconds).</summary>
    public int Day { get; set; }
    public List<World.Officer> Officers { get; } = new();
    /// <summary>6. tur durumu (World/Mech.cs).</summary>
    public World.MechState Mech { get; set; } = new();
    /// <summary>Ana hikâye ve bölge yayları (World.MainStory).</summary>
    public World.MainStoryState MainStory { get; set; } = new();
    /// <summary>Öğrenilmiş doktrin ağı düğümleri (World.TechWeb).</summary>
    public List<string> TechWeb { get; set; } = new();
    /// <summary>Benzersiz gemi tasarımları ("unique_*" şablonları; tersanede satılmaz, hikâye ödülü). Oyun doldurur.</summary>
    public Dictionary<string, ShipDesign> UniqueDesigns { get; } = new();
    /// <summary>Yalnız NPC'lerin kullandığı tasarımlar (v0.44: Örgü robot gemileri orgu_*).</summary>
    public Dictionary<string, ShipDesign> NpcDesigns { get; } = new();
    /// <summary>Ağ değişince artar (önbellek).</summary>
    public int TechWebVersion { get; set; }
    /// <summary>Son varan konvoyun kimliği ve son konvoy sonucu (arayüz gösterince null'lar).</summary>
    public int LastEscortArrived { get; set; }
    public (float Reward, bool Ok)? LastEscortResult { get; set; }
    public HashSet<string> OfficersTaken { get; } = new();
    /// <summary>Kurtarma sinyalleri (World.Rescue).</summary>
    public List<World.RescueBeacon> Beacons { get; } = new();
    public World.RescueReport? LastRescue { get; set; }
    /// <summary>Kurtarma sinyalinin yanında beliren bekçi korsan sayısı (arayüz bildirimi okuyup sıfırlar).</summary>
    public int BeaconAmbush { get; set; }
    /// <summary>Okunmuş kadim yerler (World.Lore): "gate:id", "ruin:sistem", "mega:silent", "awake".</summary>
    public List<string> Lore { get; } = new();
    public float LoreProgress { get; set; }
    public string? LoreReading { get; set; }
    public World.LoreReport? LastLore { get; set; }
    /// <summary>Süreli kapalı kapılar: kapı kimliği → kalan saniye (World.GateClosure).</summary>
    public Dictionary<string, float> ClosedGates { get; } = new();
    /// <summary>Açılmış başarımlar (World.Achievements) ve arayüzün göstereceği yeni açılanlar.</summary>
    public HashSet<string> Achievements { get; } = new();
    public Queue<string> NewAchievements { get; } = new();
    public float AchievementTimer { get; set; }
    public Dictionary<string, int> CrewPools { get; } = new();
    /// <summary>Bu güncellemede kaybedilen filo gemileri (bildirim için, karar 324).</summary>
    public List<string> FleetLost { get; } = new();
    /// <summary>Bu güncellemede toplanan kargo (görüntü katmanı için bildirim).</summary>
    public List<(string Good, float Amount)> Pickups { get; } = new();
    private float _pirateTimer;
    private float _respawnTimer = -1;
    private float _summaryTimer;
    private float _trafficTimer;
    private bool _prewarmTraffic;
    private Vector2 _lostAt;

    public EconomyDef Economy { get; private set; } = new();
    public Galaxy Galaxy { get; private set; } = GalaxyGenerator.SingleSystem(new EconomyDef());
    /// <summary>Oyuncunun bulunduğu, tam simüle edilen sistem (karar 355).</summary>
    public StarSystem CurrentSystem { get; private set; } = null!;
    public IReadOnlyList<Station> Stations => CurrentSystem.Stations;
    public IReadOnlyList<Asteroid> Asteroids => CurrentSystem.Asteroids;
    /// <summary>Son kenetlenilen istasyon (sistem, istasyon): gemi kaybında yeniden doğma yeri.</summary>
    public (int System, string Station)? LastDock { get; set; }
    public float Credits { get; set; }
    /// <summary>Oyuncunun yedek parçaları (satın alınan, gemiden sökülen).</summary>
    public Dictionary<string, int> Inventory { get; } = new();
    public int? PlayerShipId { get; set; }
    public Ship? PlayerShip => PlayerShipId is int id ? FindShip(id) : null;
    /// <summary>Kayıpta verilen temel gemi tasarımı.</summary>
    public ShipDesign? BasicDesign { get; set; }
    public ShipDesign? PirateDesign { get; set; }
    /// <summary>Korsan yuvası tasarımı (sabit, silahlı üs).</summary>
    public ShipDesign? NestDesign { get; set; }
    /// <summary>Savunma kulesi şablonu (World.Defense).</summary>
    public ShipDesign? TowerDesign { get; set; }
    /// <summary>İstasyon kimliği → kule sayısı (World.Defense).</summary>
    public Dictionary<string, int> Towers { get; } = new();
    public World.Raid? Raid { get; set; }
    public World.RaidReport? LastRaid { get; set; }
    /// <summary>Süren casus görevleri (World.Espionage).</summary>
    public List<World.SpyMission> Spies { get; } = new();
    public World.SpyReport? LastSpy { get; set; }
    /// <summary>Bu kariyerin kimliği (miras dosyasında anahtar) ve başta uygulanan miras.</summary>
    public string CareerId { get; set; } = "";
    /// <summary>Son teslimatın hızlı teslim primi (arayüz okuyup sıfırlar).</summary>
    public float LastRushBonus { get; set; }
    /// <summary>İstasyon kimliği → oyuncunun orada alıp sattığı birim (World.StationGrowth).</summary>
    public Dictionary<string, float> StationTrade { get; } = new();
    public World.StationLevelUp? LastStationLevel { get; set; }
    public World.LegacyBonus? Legacy { get; set; }
    public int NestsDestroyed { get; internal set; }
    /// <summary>Taraf kimliği → itibar (-100..100).</summary>
    public Dictionary<string, float> Reputation { get; } = new();
    /// <summary>Cumhuriyet başına aranma (0..100; karar 410). 50 ve üstünde o tarafın istasyonları iş yapmaz.</summary>
    public Dictionary<string, float> Wanted { get; } = new();
    /// <summary>Cumhuriyetler arası ilişki ("a|b" sıralı anahtar).</summary>
    public Dictionary<string, float> Relations { get; } = new();
    public float ScanTimer { get; set; }
    /// <summary>Arayüzün henüz göstermediği tarama: el konan miktar, ceza; arayüz gösterince null yapar.</summary>
    public (float Seized, float Fine, string Faction)? LastScan { get; set; }
    internal Random LawRng = new(77);
    /// <summary>Sıkı denetim (olay): süre boyunca tarama olasılığı iki katı.</summary>
    public float CrackdownTimer { get; set; }
    /// <summary>Toplam satılan mal (rehberli görev ve kariyer özeti için).</summary>
    public int GoodsSold { get; set; }
    /// <summary>Uzaylı olayları (World/Species.cs), birer kez.</summary>
    public bool ContactMade { get; set; }
    /// <summary>Tarama ilerlemesi (sn), satılmamış tarama verisi, arayüze sonuç.</summary>
    public float ScanProgress { get; set; }
    public int SurveyData { get; set; }
    public World.ScanResult? LastScanResult { get; set; }
    public bool SignalHeard { get; set; }
    public bool AshSeen { get; set; }
    /// <summary>Rehberli açılış görevi adımı (karar 400). -1 = kapalı/bitti.</summary>
    public int TutorialStep { get; set; } = -1;
    /// <summary>Adım başındaki sayaç değerleri (ilerlemeyi ölçmek için).</summary>
    public float TutorialBase { get; set; }
    public int TutorialBaseSystem { get; set; }
    /// <summary>Arayüzün göstermediği tamamlanan adım (ödül bildirimi), yoksa -1.</summary>
    public int TutorialJustDone { get; set; } = -1;
    public float EventTimer { get; set; } = -1;
    /// <summary>Son olaylar (en yeni sonda, en çok 10). Arayüz son kaydı kart olarak gösterir.</summary>
    public List<World.EventRecord> EventLog { get; } = new();
    /// <summary>Arayüzün henüz göstermediği son olay; arayüz gösterince null yapar.</summary>
    public World.EventRecord? NewEvent { get; set; }
    public bool EventsEnabled { get; set; } = true;
    internal Random EventRng = new(99);
    /// <summary>Atış zarları (görev 138, 144): belirlenimci.</summary>
    internal Random CombatRng = new(4711);
    /// <summary>Hangar dronu tasarımı (görev 142).</summary>
    public ShipDesign? DroneDesign { get; set; }
    /// <summary>Bu adımdaki ışınlar (nokta savunma 1, onarım 2): yalnız çizim.</summary>
    public List<(Vector2 From, Vector2 To, int Kind)> Beams { get; } = new();
    /// <summary>Kabul edilmiş teslimat sözleşmeleri.</summary>
    public List<Contract> Contracts { get; } = new();
    /// <summary>İstasyon teklifleri ("sistem/istasyon" → liste). Kaydedilmez: yüklemede yeniden üretilir.</summary>
    public Dictionary<string, List<Contract>> ContractOffers => _offers;
    private readonly Dictionary<string, List<Contract>> _offers = new();
    public int ContractSerial { get; internal set; }
    public int ContractsCompleted { get; internal set; }
    /// <summary>Açılmış ansiklopedi kartları (Codex).</summary>
    public HashSet<string> CodexUnlocked { get; } = new();
    private float _nestTimer;
    /// <summary>NPC tüccar tasarımları (boşsa trafik yok).</summary>
    public List<ShipDesign> TraderDesigns { get; } = new();
    public bool TrafficEnabled { get; set; } = true;
    /// <summary>Bu oturumda tamamlanan tüccar seferleri (istasyona teslim ya da kapıdan çıkış).</summary>
    public int TradeRunsCompleted { get; private set; }
    /// <summary>Oyuncu gemisi yok olduysa yeniden doğmaya kalan süre, yoksa -1.</summary>
    public float RespawnIn => _respawnTimer;
    public int PiratesKilled { get; internal set; }
    /// <summary>Kendiliğinden korsan çıkışı (kapalıyken yalnız elle çağrılır; deneme/otomatik kontrol için).</summary>
    public bool PiratesEnabled { get; set; } = true;

    public GoodDef Good(string id) => _goods.TryGetValue(id, out var g) ? g : new GoodDef { Id = id, BasePrice = 10 };
    public IReadOnlyDictionary<string, GoodDef> Goods => _goods;

    /// <summary>Tek sistemlik dünya (dilim, eski testler): economy.json'daki istasyon ve taşlar.</summary>
    public void SetupWorld(EconomyDef eco) => SetupGalaxy(GalaxyGenerator.SingleSystem(eco), eco);

    /// <summary>Galaksiyi kurar; oyuncu başlangıç sistemindedir.</summary>
    public void SetupGalaxy(Galaxy galaxy, EconomyDef eco)
    {
        Economy = eco;
        Galaxy = galaxy;
        _rng = new Random(galaxy.Seed);
        FragmentRng = new Random(galaxy.Seed + 555); MinedSinceFragment = 0; FragmentsSpawned = 0;
        _lootRng = new Random(galaxy.Seed ^ 0x5a17);
        NextWreckId = 1;
        _goods.Clear();
        foreach (var g in eco.Goods) _goods[g.Id] = g;
        _ships.Clear(); _gridStale = true;
        _projectiles.Clear(); _chunks.Clear();
        Credits = eco.StartCredits;
        CrewTotal = eco.StartCrew; Morale = 70; WagesOwed = 0; CrewDayTimer = 0; CrewDeserted = 0; CrewPools.Clear();
        Reputation.Clear(); Wanted.Clear(); ScanTimer = 0; LastScan = null;
        LawRng = new Random(galaxy.Seed ^ 0x1a77);
        EventRng = new Random(galaxy.Seed ^ 0x3e17); EventTimer = -1; EventLog.Clear(); NewEvent = null; CrackdownTimer = 0;
        GoodsSold = 0; TutorialStep = -1; TutorialJustDone = -1; ContactMade = SignalHeard = AshSeen = false; ScanProgress = 0; SurveyData = 0; LastScanResult = null; CareerStats.Clear(); Livery = World.Livery.Default; RouteTarget = null; RouteArrived = false; Battle = null; LastBattle = null; LastLoss = null; Officers.Clear(); OfficersTaken.Clear(); Beacons.Clear(); ClosedGates.Clear(); Achievements.Clear(); NewAchievements.Clear(); Prices.Clear(); Day = 0; LastRescue = null; BeaconAmbush = 0; Lore.Clear(); LoreProgress = 0; LoreReading = null; LastLore = null; Towers.Clear(); Raid = null; LastRaid = null; Spies.Clear(); LastSpy = null; Legacy = null; StationTrade.Clear(); LastStationLevel = null; StoryStage = 0; Ending = null; GateHold = null; TraceProgress = 0; AshTimer = 0; LastStory = null; _lostDesign = null; _respawnTimer = -1; Mech = new World.MechState(); MainStory = new World.MainStoryState(); TechWeb = new List<string>(); TechWebVersion++;
        World.Law.InitRelations(this);
        Contracts.Clear();
        CodexUnlocked.Clear();
        _offers.Clear();
        LastDock = null;
        SetCurrentSystem(galaxy.StartSystem);
    }

    /// <summary>Kayıt yüklerken: oyuncuyu doğrudan bir sisteme koyar (gemiler temizlenir).</summary>
    internal void RestoreSystem(int id)
    {
        _ships.Clear(); _gridStale = true;
        _projectiles.Clear(); _chunks.Clear();
        SetCurrentSystem(id);
    }

    private void SetCurrentSystem(int id)
    {
        Extraction.Reset(Clock.Tick);
        CurrentSystem = Galaxy[id];
        CurrentSystem.Visited = true;
        CurrentSystem.Known = true;
        foreach (var n in Galaxy.Neighbors(id)) Galaxy[n].Known = true;
        _pirateTimer = PirateInterval * 0.5f;
        _trafficTimer = 2f;
        _offers.Clear(); // sisteme her girişte istasyonlar yeni teklif hazırlar
        World.Codex.OnEnterSystem(this, CurrentSystem);
        ScanProgress = 0;
        World.Species.OnEnterSystem(this);
        World.Lore.OnEnterSystem(this, CurrentSystem);
        World.Defense.OnEnterSystem(this);
        World.Elders.OnEnterSystem(this);
        _prewarmTraffic = true;
    }

    private float PirateInterval => (Galaxy.Def.Danger.FirstOrDefault(d => d.Level == CurrentSystem.Danger)?.PirateInterval ?? Economy.PirateInterval) / MathF.Max(Difficulty.PirateFrequency, 0.05f) * (World.SoftStart.Protected(this, CurrentSystem.Id) ? World.SoftStart.PirateDelay : 1f);
    /// <summary>Görülecek yerler (tur 31) kurulsun mu; testlerde kapalı.</summary>
    public bool SightsEnabled { get; set; }
    private int MaxPirates => World.SoftStart.Protected(this, CurrentSystem.Id) ? World.SoftStart.MaxPirates
        : Galaxy.Def.Danger.FirstOrDefault(d => d.Level == CurrentSystem.Danger)?.MaxPirates ?? Economy.MaxPirates;

    // ------------------------------------------------------------------ kapılar (karar 28, 336)

    /// <summary>Gemi bu kapıdan geçebilir mi: halkanın içinde ve yavaş.</summary>
    public bool CanUseGate(Ship ship, Gate gate) =>
        gate.System == CurrentSystem.Id &&
        StructureGrid.Gate.InOpening(ship.Position - gate.Position, Galaxy.Def.GateRadius) &&
        ship.Velocity.Length() <= Galaxy.Def.GateSpeed;

    /// <summary>Oyuncunun şu an kullanabildiği kapı (yoksa null).</summary>
    public Gate? PlayerGate() => PlayerShip is { } p ? CurrentSystem.Gates.FirstOrDefault(g => CanUseGate(p, g)) : null;

    /// <summary>Kapıdan karşı sisteme geçer. Oyuncu dönüş kapısının biraz içinde çıkar.</summary>
    public bool Jump(Gate gate)
    {
        if (PlayerShip is not { } p || !CanUseGate(p, gate) || World.GateClosure.Blocks(this, gate)) return false;
        EnterSystem(gate.ToSystem, gate.System);
        World.Career.Add(this, "jumps");
        return true;
    }

    /// <summary>
    /// Hızlı atlama (karar 336): bir kapıdayken keşfedilmiş sistemler üzerinden hedefe.
    /// Her atlama HopSeconds oyun zamanı harcar (uzak sistemler o kadar ilerler). Dönen: atlama sayısı, olmazsa -1.
    /// </summary>
    public int FastTravel(int target)
    {
        if (PlayerShip is null || PlayerGate() is null) return -1;
        if (target == CurrentSystem.Id || !Galaxy[target].Visited) return -1;
        var path = Galaxy.Path(CurrentSystem.Id, target, onlyVisited: true);
        if (path is null) return -1;
        // kapalı kapıdan geçen hızlı atlama yok (görev 40)
        for (int i = 0, hopFrom = CurrentSystem.Id; i < path.Count; hopFrom = path[i], i++)
            if (Galaxy[hopFrom].Gates.FirstOrDefault(g => g.ToSystem == path[i]) is { } pg && World.GateClosure.Blocks(this, pg)) return -1;
        float seconds = path.Count * Galaxy.Def.HopSeconds * World.Roster.NavFactor(this);
        World.Economy.StepStations(Galaxy.Systems.SelectMany(s => s.Stations), seconds);
        int from = path.Count >= 2 ? path[^2] : CurrentSystem.Id;
        EnterSystem(target, from);
        return path.Count;
    }

    /// <summary>
    /// Uzak savaşa atlama (görev 122): kapıda olmak gerekmez; bilinen sistemler üzerinden yol, atlama başına HopSeconds geçer.
    /// Dönen: atlama sayısı, olmazsa -1.
    /// </summary>
    public int RemoteJump(int target)
    {
        if (PlayerShip is null || target == CurrentSystem.Id) return -1;
        var path = Galaxy.Path(CurrentSystem.Id, target);
        if (path is null) return -1;
        if (!World.Fuel.TryPay(this, World.Fuel.ForHops(path.Count))) return -1; // kapısız uzun atlama yakıt yer (14.12)
        float seconds = (path.Count - 1) * Galaxy.Def.HopSeconds;
        World.Economy.StepStations(Galaxy.Systems.SelectMany(s => s.Stations), seconds);
        int from = path.Count >= 2 ? path[^2] : CurrentSystem.Id;
        EnterSystem(target, from);
        World.Career.Add(this, "jumps");
        return path.Count - 1;
    }

    /// <summary>Solucan deliği (görev 240): kapısız, zamansız geçiş; filo da gelir.</summary>
    public void WarpTo(int target)
    {
        if (target < 0 || target == CurrentSystem.Id) return;
        EnterSystem(target, -1);
        World.Career.Add(this, "jumps");
    }

    private void EnterSystem(int target, int fromSystem)
    {
        var player = PlayerShip;
        _ships.RemoveAll(s => s != player && s.Ai != AiKind.Wingman); _gridStale = true;
        _projectiles.Clear(); _chunks.Clear();
        SetCurrentSystem(target);
        if (player is null) return;
        var back = CurrentSystem.GateTo(fromSystem);
        var pos = back is not null
            ? back.Position - Vector2.Normalize(back.Position) * Galaxy.Def.GateRadius * 2.5f
            : CurrentSystem.Stations.FirstOrDefault()?.Position ?? Vector2.Zero;
        float ang = MathF.Atan2(-pos.Y, -pos.X); // içeri bak
        player.Teleport(pos, ang);
        player.Velocity = Vector2.Zero;
        player.AngularVelocity = 0;
        player.Control = default;
        World.Fleet.Regroup(this, pos, ang);
        World.Rescue.OnEnterSystem(this);
        World.MainStory.OnEnter(this);
    }

    /// <summary>İstasyonu tüm galakside arar.</summary>
    public (StarSystem System, Station Station)? FindStationAnywhere(string id)
    {
        foreach (var sys in Galaxy.Systems)
            foreach (var st in sys.Stations)
                if (st.Id == id) return (sys, st);
        return null;
    }

    public Station? FindStation(string id) => Stations.FirstOrDefault(s => s.Id == id);

    /// <summary>Gemi bir istasyonun yanaşma alanında ve yavaşsa o istasyon.</summary>
    public Station? DockedStation(Ship ship)
    {
        if (ship.Velocity.Length() > Economy.DockSpeed) return null;
        if (World.Elders.ClosedHere(this)) return null; // Kül istasyonu yanıt vermez
        foreach (var st in Stations)
            if (st.TryDock(ship.Position, out _)) return st;
        return null;
    }

    public Station? NearestStation(Vector2 p) => Stations.OrderBy(s => Vector2.DistanceSquared(s.Position, p)).FirstOrDefault();

    /// <summary>Oyuncu gemisini başka bir tasarımla değiştirir (editörden dönüş), konum ve kargo korunur.</summary>
    public Ship ReplacePlayerShip(ShipDesign design)
    {
        var old = PlayerShip;
        var ship = Spawn(design, old?.Position ?? Vector2.Zero, old?.Angle ?? 0f, 0);
        if (old is not null)
        {
            foreach (var (g, a) in old.Cargo) ship.AddCargo(g, MathF.Min(a, ship.CargoFree));
            Remove(old);
        }
        PlayerShipId = ship.Id;
        return ship;
    }

    public SimClock Clock { get; } = new();
    public FlightSettings Flight { get; }
    public CombatSettings Combat { get; }
    public IReadOnlyList<Ship> Ships => _ships;
    public IReadOnlyList<Projectile> Projectiles => _projectiles;
    internal List<Projectile> ProjectileList => _projectiles;

    /// <summary>Son <see cref="Update"/> içinde oluşan olaylar (görüntü/ses için).</summary>
    public IReadOnlyList<CombatEvent> Events => _events;

    /// <summary>Her sabit adımın sonunda tetiklenir (test ve hata ayıklama için).</summary>
    public event Action<long>? Stepped;

    public Ship Spawn(ShipDesign design, Vector2 position, float angle = 0f, int faction = 0, AiKind ai = AiKind.None)
    {
        var ship = new Ship(_nextId++, design, Flight, faction) { Ai = ai };
        ship.Teleport(position, angle);
        _ships.Add(ship);
        _gridStale = true;
        return ship;
    }

    public bool Remove(Ship ship) { _gridStale = true; return _ships.Remove(ship); }

    /// <summary>Kimlikler artan sırada eklenir (Spawn), liste sıralı kalır: ikili arama (görev 72).</summary>
    public Ship? FindShip(int id)
    {
        int lo = 0, hi = _ships.Count - 1;
        if (hi < 0) return null;
        // Contiguous spawn IDs are common in new battles. Verify the actual ID because
        // removals and system jumps leave gaps, in which case binary search still applies.
        int slot = id - _ships[0].Id;
        if ((uint)slot < (uint)_ships.Count && _ships[slot].Id == id) return _ships[slot];
        while (lo <= hi)
        {
            int mid = (lo + hi) >> 1;
            int v = _ships[mid].Id;
            if (v == id) return _ships[mid];
            if (v < id) lo = mid + 1; else hi = mid - 1;
        }
        return null;
    }

    /// <summary>Gemi ızgarası; Update içinde YZ'den ve mermilerden önce yeniden kurulur.</summary>
    public World.SpatialGrid Grid
    {
        get { if (_gridStale) { _grid.Rebuild(_ships); _gridStale = false; } return _grid; }
    }
    private readonly World.SpatialGrid _grid = new();
    private bool _gridStale = true;
    /// <summary>Gemiler eklendi/çıkarıldı/ışınlandı: ızgara bir sonraki sorguda yeniden kurulur.</summary>
    public void InvalidateGrid() => _gridStale = true;
    /// <summary>Izgara sorguları için paylaşılan tampon (tek iş parçacığı).</summary>
    internal List<Ship> QueryBuffer { get; } = new();

    internal void AddProjectile(Projectile p) => _projectiles.Add(p);
    internal void Emit(CombatEvent e) => _events.Add(e);

    /// <summary>Gerçek kare süresiyle çağrılır; gereken sayıda sabit adım koşar.</summary>
    public int Update(double realDeltaSeconds)
    {
        _events.Clear();
        Pickups.Clear();
        FleetLost.Clear();
        int steps = Clock.Advance(realDeltaSeconds);
        long firstTick = Clock.Tick - steps;
        for (int i = 1; i <= steps; i++)
            Step(firstTick + i);
        return steps;
    }

    /// <summary>Art arda kayıp (v0.72): yeni gemiyle aynı sistemde 3 dakika dolmadan yine düşülürse kapsül o sisteme inmez.</summary>
    private float _sinceRespawn = float.MaxValue;
    private int _streakSystem = -1;
    private bool _lossStreak;

    private void StepRespawn(float dt)
    {
        if (_respawnTimer < 0) { if (_sinceRespawn < 1e6f) _sinceRespawn += dt; return; }
        _respawnTimer -= dt;
        if (_respawnTimer > 0 || BasicDesign is null) return;
        _respawnTimer = -1;
        // kurtarma kapsülü (karar 328/465): en yakın dost istasyon; yenileme bedeli yetmezse bedava temel gemi
        var (sysId, st) = World.ShipLoss.Destination(this, _lostAt, avoidHere: _lossStreak);
        _sinceRespawn = 0; _streakSystem = sysId;
        if (sysId != CurrentSystem.Id)
        {
            _ships.RemoveAll(s => s.Ai != AiKind.Wingman); _gridStale = true;
            _projectiles.Clear(); _chunks.Clear();
            SetCurrentSystem(sysId);
        }
        var (design, rebuilt, cost) = World.ShipLoss.Replacement(this, _lostDesign);
        var ship = Spawn(design, st?.Position ?? Vector2.Zero, 0, 0);
        PlayerShipId = ship.Id;
        LastLoss = new World.LossReport(_lostDesign?.Blueprint.NameKey ?? "", rebuilt, cost, _lostCrew, _lostCargo, st?.Id, sysId, _lostOfficers);
        _lostDesign = null;
        if (sysId != _lostSystem) World.Fleet.Regroup(this, ship.Position, 0);
    }

    private Station? FindStationInSystem(int system, string id) =>
        system >= 0 && system < Galaxy.Systems.Count ? Galaxy[system].Stations.FirstOrDefault(s => s.Id == id) : null;

    /// <summary>Korsan çeşitleri (görev 74): dalıcı ve nişancı. Boşsa yalnız PirateDesign.</summary>
    public List<ShipDesign> PirateVariants { get; } = new();

    // ------------------------------------------------------------------ hikâye (görev 77-79, World/Story.cs)
    public int StoryStage { get; set; }
    public string? Ending { get; set; }
    public float? GateHold { get; set; }
    public float TraceProgress { get; set; }
    public float AshTimer { get; set; }
    public World.StoryReport? LastStory { get; set; }
    /// <summary>Kül gölgesi tasarımı (economy.json ashShip).</summary>
    public ShipDesign? AshDesign { get; set; }

    /// <summary>Tehlike 1: yalnız akıncı; 2: %25 çeşit; 3+: %45 çeşit (varsayım).</summary>
    public ShipDesign PickPirate(Random rng)
    {
        float share = CurrentSystem.Danger >= 3 ? 0.45f : CurrentSystem.Danger == 2 ? 0.25f : 0f;
        var pick = PirateVariants.Count == 0 || rng.NextDouble() >= share ? PirateDesign! : PirateVariants[rng.Next(PirateVariants.Count)];
        // korsan bölgesinde her beşinci çıkış korsanların kendi yamalı korveti (v0.57; rastgele akışı tüketmez)
        if (CurrentSystem.Danger >= 2 && _nextId % 5 == 0 && World.RaceKit.Ship(this, "korsan", "corvette") is { } own) return own;
        return World.Round15.Counter(this, pick, rng); // karşı uyum (görev 335)
    }

    /// <summary>Bu sistemdeki yuva gemisi (yoksa null).</summary>
    public Ship? Nest => _ships.FirstOrDefault(s => s.Ai == AiKind.Nest);

    /// <summary>Yuva: sistemde canlıysa yerinde durur; oyuncu yakınsa aralıkla korsan çıkarır.</summary>
    private void StepNest(float dt)
    {
        if (!CurrentSystem.NestAlive || NestDesign is null) return;
        var nest = Nest;
        if (nest is null)
        {
            nest = Spawn(NestDesign, CurrentSystem.NestPosition, 0, 1, AiKind.Nest);
            nest.Style = Galaxy.Def.Factions.FirstOrDefault(f => f.Kind == FactionKind.Pirate)?.ArtStyle ?? "";
            _nestTimer = Economy.NestLaunchInterval * 0.3f;
        }
        if (!PiratesEnabled || PirateDesign is null || PlayerShip is not { } player) return;
        if (Vector2.Distance(player.Position, nest.Position) > Economy.NestRange) return;
        _nestTimer -= dt;
        if (_nestTimer > 0) return;
        _nestTimer = Economy.NestLaunchInterval;
        if (_ships.Count(s => s.Ai == AiKind.Pirate && s.Camp == 0) >= MaxPirates + 1) return;
        var dir = Vector2.Normalize(player.Position - nest.Position);
        var pos = nest.Position + dir * (nest.Design.Radius + 8f);
        var pirate = Spawn(PickPirate(_rng), pos, MathF.Atan2(dir.Y, dir.X), 1, AiKind.Pirate);
        pirate.Style = nest.Style;
    }

    /// <summary>Korsan çıkışı: aralıkla, oyuncudan uzakta, istasyon yakınında değilken.</summary>
    private void StepPirates(float dt)
    {
        StepNest(dt);
        if (!PiratesEnabled || PirateDesign is null || PirateInterval <= 0) return;
        var player = PlayerShip;
        if (player is null) return;
        _pirateTimer -= dt;
        if (_pirateTimer > 0) return;
        _pirateTimer = PirateInterval * World.Camps.CalmFactor(this);

        int pirates = _ships.Count(s => s.Ai == AiKind.Pirate && s.Camp == 0);
        if (pirates >= MaxPirates) return;
        if (Stations.Any(st => Vector2.Distance(st.Position, player.Position) < st.Def.Radius * 4)) return; // istasyon güvenli

        float ang = (float)(_rng.NextDouble() * MathF.Tau);
        var pos = player.Position + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * 60f;
        var pirate = Spawn(PickPirate(_rng), pos, ang + MathF.PI, 1, AiKind.Pirate);
        pirate.Style = Galaxy.Def.Factions.FirstOrDefault(f => f.Kind == FactionKind.Pirate)?.ArtStyle ?? "";
    }

    private void Step(long tick)
    {
        Extraction.Advance(tick);
        const float dt = (float)SimClock.StepSeconds;
        foreach (var s in _ships) s.SnapshotPrevious();
        World.Officers.Apply(this); // subay ve bulutsu etkileri uçuş/savaştan önce
        World.Nebulae.Apply(this);
        World.Lore.Apply(this);
        World.Power.Apply(this);
        World.Round7.Apply(this);
        _gridStale = true;
        int lodCount = _ships.Count;
        var lodFocus = PlayerShip?.Position ?? Vector2.Zero;
        foreach (var s in _ships)
            if (World.SimLod.SkipThink(this, s, tick, lodCount, lodFocus)) { } // uzak gemi: son emri sürdürür (karar 464)
            else if (s.Disabled) s.Control = new ShipControl(); // etkisiz: sürüklenir
            else if (s.Routed) World.Tactics.FleeThink(s, this);
            else if (s.Ai == AiKind.Pirate) PirateAi.Think(s, this);
            else if (s.Ai == AiKind.Trader) TraderAi.Think(s, this);
            else if (s.Ai == AiKind.Nest || s.Ai == AiKind.Tower) NestThink(s);
            else if (s.Ai == AiKind.Wingman) FleetAi.Think(s, this);
            else if (s.Ai == AiKind.Patrol) FleetAi.PatrolThink(s, this);
            else if (s.Ai == AiKind.Drone) World.Systems8.DroneThink(s, this);
        World.Stances.Apply(this); // alt filo duruşu (görev 169)
        World.TargetPriority.Apply(this); // grup hedef önceliği (görev 229)
        foreach (var s in _ships) FlightModel.Step(s, Flight, dt);
        foreach (var s in _ships)
            if (s.Ai == AiKind.Nest || s.Ai == AiKind.Tower) { s.Velocity = Vector2.Zero; s.AngularVelocity = 0; } // yuva ve kule sabit
        foreach (var s in _ships) CombatModel.UpdateShip(s, this, dt);
        foreach (var s in _ships) Mining.Step(this, s, dt);
        World.Hazards.Step(this, dt);
        _gridStale = true;
        CombatModel.StepProjectiles(this, dt);
        HullDamage.StepChunks(this, dt);
        World.Economy.StepStations(this, dt);
        // uzak sistemler: saniyede bir özet adım (karar 355)
        _gridStale = true; // adım sonu: dışarıdan (arayüz) sorgu taze konumlarla kurar
        _summaryTimer += dt;
        if (_summaryTimer >= 1f)
        {
            World.Economy.StepStations(Galaxy.Systems.Where(x => x != CurrentSystem).SelectMany(x => x.Stations), _summaryTimer);
            World.Codex.OnTick(this);
            _summaryTimer = 0;
        }
        if (PlayerShip is { } pl && DockedStation(pl) is { } dock) LastDock = (CurrentSystem.Id, dock.Id);

        foreach (var s in _ships)
        {
            if (!s.Destroyed) continue;
            World.Veterans.OnDestroyed(this, s);
            World.Nemesis.OnDestroyed(this, s);
            World.Breakup.OnDestroyed(this, s);
            if (s.Ai == AiKind.Drone) continue; // dron enkaz ve ödül bırakmaz
            if (s.Id != PlayerShipId && s.Ai != AiKind.Nest && s.Ai != AiKind.Tower && s.Ai != AiKind.Patrol && s.Faction != World.Story.AshFaction) World.Salvage.Drop(this, s, false, _lootRng);
            if (s.Id == PlayerShipId)
            {
                World.Salvage.Drop(this, s, true, _lootRng);
                // Kayıp (karar 328/330): kargo enkazda kalır (geri alınabilir), kredi ve yedek parçalar kalır
                PlayerShipId = null;
                _respawnTimer = Economy.RespawnDelay;
                _lostAt = s.Position;
                _lostSystem = CurrentSystem.Id;
                _lossStreak = _streakSystem == _lostSystem && _sinceRespawn < World.ShipLoss.StreakWindow;
                _lostDesign = s.Design;
                _lostCargo = s.CargoUsed;
                _lostCrew = World.ShipLoss.OnLost(this);
                _lostOfficers = World.Rescue.Strand(this, CurrentSystem.Id, s.Position, _lostCrew);
                World.Career.Add(this, "ships_lost");
            }
            else if (s.Ai == AiKind.Nest)
            {
                DestroyNest(CurrentSystem);
                NestsDestroyed++;
                Credits += Economy.NestBounty;
                World.Reputation.OnNestDestroyed(this);
                World.Contracts.OnPirateKilled(this, 2);
            }
            else if (s.Ai == AiKind.Tower) World.Defense.OnTowerLost(this, s);
            else if (s.Ai == AiKind.Wingman)
            {
                FleetLost.Add(s.Design.Blueprint.NameKey);
                World.LostShips.OnLost(this, s);
                World.Career.Add(this, "fleet_lost");
            }
            else if (s.Faction == World.Story.AshFaction)
            {
                // Kül gölgesi (görev 79): enkaz bırakmaz, korsan sayılmaz; ödül çift
                Credits += Economy.PirateBounty * 2 * Difficulty.Income;
                World.Career.Add(this, "ash_killed");
            }
            else if (s.Ai == AiKind.Pirate)
            {
                PiratesKilled++;
                Credits += Economy.PirateBounty * Difficulty.Income;
                World.Reputation.OnPirateKilled(this);
                World.Contracts.OnPirateKilled(this);
            }
        }
        _ships.RemoveAll(s => s.Destroyed); _gridStale = true;

        World.Salvage.Step(this, dt);
        World.Crew.Step(this, dt);
        World.Rescue.Step(this);
        World.Lore.Step(this, dt);
        World.Story.Step(this, dt);
        World.MainStory.Step(this, dt);
        World.Defense.Step(this, dt);
        World.Espionage.Step(this, dt);
        World.GateClosure.Step(this, dt);
        World.Achievements.Step(this, dt);
        World.PriceBook.Step(this, dt);
        World.Law.Step(this, dt);
        World.Events.Step(this, dt);
        World.Prize.Step(this, dt);
        World.Tutorial.Step(this);
        World.Species.Step(this);
        World.Scanning.Step(this, dt);
        World.Battle.Step(this, dt);
        World.Route.Step(this);
        World.Round6.Step(this, dt);
        World.Round7.Step(this, dt);
        World.Round8.Step(this, dt);
        World.Round9.Step(this, dt);
        World.Round10.Step(this, dt);
        World.Round11.Step(this, dt);
        World.Career.Add(this, "play_time", dt);
        StepRespawn(dt);
        StepPirates(dt);
        StepTraffic(dt);
        Stepped?.Invoke(tick);
    }

    // ------------------------------------------------------------------ NPC trafiği (karar 313)

    /// <summary>Bu sistemde aynı anda en fazla tüccar: sahibine göre.</summary>
    public int MaxTradersHere
    {
        get
        {
            var kind = Galaxy.Faction(CurrentSystem.Owner).Kind;
            int max = kind switch { FactionKind.Republic => Economy.MaxTraders, FactionKind.None => Economy.MaxTraders / 2, _ => 0 };
            return Stations.Count == 0 && CurrentSystem.Gates.Count < 2 ? 0 : max;
        }
    }

    private void StepTraffic(float dt)
    {
        // varış: istasyona teslim ya da kapıdan çıkış
        foreach (var s in _ships)
        {
            if (s.Ai != AiKind.Trader || s.Trade is not { } run || s.Destroyed) continue;
            var port = run.Station is null ? null : FindStation(run.Station);
            float reach = (port?.Def.Radius ?? Galaxy.Def.GateRadius) * 0.6f;
            if (Vector2.Distance(s.Position, port?.Position ?? run.Destination) > reach || s.Velocity.Length() > Economy.DockSpeed * 1.5f) continue;
            if (run.Station is not null && (port is null || !port.TryDock(s.Position, out _))) continue;
            if (run.Good is not null && port?.Entry(run.Good) is { } e)
                e.Stock += run.Amount;
            s.Trade = null; // kaldırılacak
            TradeRunsCompleted++;
            if (Contracts.Any(c => c.IsEscort && c.EscortShip == s.Id)) { LastEscortArrived = s.Id; World.Contracts.StepEscorts(this); }
        }
        _ships.RemoveAll(s => s.Ai == AiKind.Trader && s.Trade is null); _gridStale = true;

        if (!TrafficEnabled || TraderDesigns.Count == 0) return;
        int max = MaxTradersHere;
        if (max <= 0) return;
        if (_prewarmTraffic)
        {
            // sisteme girince yolda olan birkaç tüccar (boş sistem hissi olmasın)
            _prewarmTraffic = false;
            int n = Math.Max(1, max / 2);
            for (int i = 0; i < n; i++) SpawnTrader(midRoute: true);
            return;
        }
        _trafficTimer -= dt;
        if (_trafficTimer > 0) return;
        _trafficTimer = Economy.TrafficInterval / Math.Max(1, Stations.Count) * (0.7f + 0.6f * (float)_rng.NextDouble());
        if (_ships.Count(s => s.Ai == AiKind.Trader) < max) SpawnTrader(midRoute: false);
    }

    /// <summary>
    /// Ekonomiye göre bir sefer seçer: fazlası olan istasyondan ihtiyacı olana; ya da kapıdan gelen ithalat
    /// (ihtiyacı en büyük mal) / kapıya giden ihracat (fazlası en büyük mal); hiçbiri yoksa transit geçiş.
    /// </summary>
    /// <summary>Olay: oyuncunun çevresinde korsan.</summary>
    internal Ship? SpawnPirateNear(Vector2 center, float distance)
    {
        if (PirateDesign is null) return null;
        float ang = (float)(_rng.NextDouble() * MathF.Tau);
        var pos = center + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * distance;
        var pirate = Spawn(PirateDesign, pos, ang + MathF.PI, 1, AiKind.Pirate);
        pirate.Style = Galaxy.Def.Factions.FirstOrDefault(f => f.Kind == FactionKind.Pirate)?.ArtStyle ?? "";
        return pirate;
    }

    /// <summary>Akın filosu (görev 97): tasarımı tehlikeye göre karışık bir korsan.</summary>
    public Ship? SpawnPirateAt(Vector2 pos, float angle)
    {
        if (PirateDesign is null) return null;
        var pirate = Spawn(PickPirate(_rng), pos, angle, 1, AiKind.Pirate);
        pirate.Style = Galaxy.Def.Factions.FirstOrDefault(f => f.Kind == FactionKind.Pirate)?.ArtStyle ?? "";
        return pirate;
    }

    internal Ship? SpawnTrader(bool midRoute)
    {
        var gates = CurrentSystem.Gates;
        var stations = Stations;
        if (TraderDesigns.Count == 0 || (stations.Count == 0 && gates.Count < 2)) return null;

        Vector2 from, to; string? toStation = null, toGate = null, good = null; float amount = 0;
        var surplus = stations.SelectMany(st => st.Market.Select(m => (st, m, v: m.Stock - m.Target))).Where(x => x.v > 2).OrderByDescending(x => x.v).ToList();
        var need = stations.SelectMany(st => st.Market.Select(m => (st, m, v: m.Target - m.Stock))).Where(x => x.v > 2).OrderByDescending(x => x.v).ToList();
        double roll = _rng.NextDouble();

        var local = surplus.SelectMany(a => need.Where(b => b.m.Good == a.m.Good && b.st != a.st).Select(b => (a, b))).FirstOrDefault();
        if (local.a.st is not null && (roll < 0.5 || gates.Count == 0))
        {
            amount = MathF.Min(Economy.TraderCargo, local.a.v);
            local.a.m.Stock -= amount;
            from = local.a.st.Position; to = local.b.st.Position; toStation = local.b.st.Id; good = local.a.m.Good;
        }
        else if (gates.Count > 0 && stations.Count > 0 && (roll < 0.75 || surplus.Count == 0) && need.Count > 0)
        {
            var g = gates[_rng.Next(gates.Count)];
            var n = need[0];
            from = g.Position; to = n.st.Position; toStation = n.st.Id; good = n.m.Good; amount = Economy.TraderCargo;
        }
        else if (gates.Count > 0 && surplus.Count > 0)
        {
            var sp = surplus[0];
            var g = gates[_rng.Next(gates.Count)];
            amount = MathF.Min(Economy.TraderCargo, sp.v);
            sp.m.Stock -= amount;
            from = sp.st.Position; to = g.Position; toGate = g.Id; good = sp.m.Good;
        }
        else if (gates.Count >= 2)
        {
            int a = _rng.Next(gates.Count), b = (a + 1 + _rng.Next(gates.Count - 1)) % gates.Count;
            from = gates[a].Position; to = gates[b].Position; toGate = gates[b].Id;
        }
        else return null;

        var dir = to - from;
        if (dir.LengthSquared() < 1f) return null;
        var unit = Vector2.Normalize(dir);
        var pos = midRoute ? from + dir * (0.2f + 0.5f * (float)_rng.NextDouble()) : from + unit * 14f;
        var design = TraderDesigns[_rng.Next(TraderDesigns.Count)];
        string tstyle = TraderStyle();
        // ırkın kendi yük gemisi: kadim ırklarda hep, cumhuriyetlerde iki gemiden biri
        if (World.RaceKit.Ship(this, tstyle, "hauler") is { } rh && (tstyle is "orun" or "kul" or "orgu" || _nextId % 2 == 0)) design = rh;
        var ship = Spawn(design, pos, MathF.Atan2(unit.Y, unit.X), 0, AiKind.Trader);
        if (midRoute) ship.Velocity = unit * ship.Performance.TopSpeed * TraderAi.CruiseFactor * 0.8f;
        // Başlangıç ve teslim eşiği sabit. İstasyonun geliş yönüne bakan iskelesinden
        // içeri ilerle, merkezdeki gemilerle aynı noktaya yönelme.
        if (toStation is not null && FindStation(toStation) is { } port)
            to += port.Grid.Approach(from - to, port.Def.Radius, port.Level);
        ship.Trade = new TradeRun { Destination = to, Station = toStation, Gate = toGate, Good = good, Amount = amount };
        ship.Style = tstyle;
        return ship;
    }

    private string TraderStyle()
    {
        if (CurrentSystem.RareZone) return World.Species.OrunStyle; // Orun bölgesinde Orun gemileri (görev 76)
        var owner = Galaxy.Faction(CurrentSystem.Owner);
        if (owner.Kind == FactionKind.Republic) return owner.ArtStyle;
        var reps = Galaxy.Def.Factions.Where(f => f.Kind == FactionKind.Republic).ToList();
        return reps.Count == 0 ? "" : reps[_rng.Next(reps.Count)].ArtStyle;
    }

    // ------------------------------------------------------------------ korsan yuvası

    /// <summary>Hata ayıklama/görsel kontrol: oyuncuyu bir sistemde bir noktaya koyar.</summary>
    public void DebugEnterSystem(int id, Vector2 pos)
    {
        var p = PlayerShip;
        _ships.RemoveAll(s => s != p && s.Ai != AiKind.Wingman); _gridStale = true;
        _projectiles.Clear(); _chunks.Clear();
        SetCurrentSystem(id);
        p?.Teleport(pos, 0);
        if (p is not null) p.Velocity = Vector2.Zero;
        World.Fleet.Regroup(this, pos, 0);
    }

    /// <summary>Yuva pilotu: yerinden kıpırdamaz, menzildeki en yakın düşmana taretleriyle ateş eder.</summary>
    private void NestThink(Ship nest)
    {
        ref var c = ref nest.Control;
        c.Thrust = 0; c.Strafe = 0; c.TargetAngle = null;
        var target = CombatModel.FindNearestHostile(nest, this, nest.MaxWeaponRange > 0 ? nest.MaxWeaponRange : 40f);
        c.TargetId = target?.Id;
        c.Fire = target is not null;
    }

    /// <summary>Yuva yok edildi: sistemin tehlikesi bir düşer (kayıtta da uygulanır).</summary>
    internal static void DestroyNest(StarSystem sys)
    {
        if (!sys.NestAlive) return;
        sys.NestDestroyed = true;
        sys.Danger = Math.Max(0, sys.Danger - 1);
    }
}
