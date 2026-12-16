using System.Text.Json.Serialization;

namespace Uzay.Sim.World;

/// <summary>Kayıp filo gemisinin enkaz işareti (görev 105, karar 324).</summary>
public sealed record LostMarker(int System, float X, float Y, int Day, string NameKey);

/// <summary>Filodan komşu sisteme gönderilen keşif gemisi (görev 104).</summary>
public sealed record ScoutTrip(string Design, float HullHp, int Slot, int FromSystem, int ToSystem, float Timer, string Style, bool Auto = false, int Hops = 0);

/// <summary>Sistemde aktif taramayla bulunan gizli sinyal (görev 107-108).</summary>
public sealed record Signal(int System, int Index, string Kind, float X, float Y, bool Found, bool Done);

/// <summary>Görev grubundaki gemi (görev 120): sistem dışında özetle izlenir.</summary>
public sealed record RemoteShip(string Design, float HullHp, int Slot, string Style, int Kills, int Ammo, int Group);

/// <summary>Başka sistemde çalışan görev grubu (görev 120). Travel &gt; 0 iken yolda; Returning ise oyuncuya dönüyor.</summary>
public sealed record TaskGroup(int Id, int System, string Mission, float Travel, bool Returning, float BattleTimer, float WorkTimer, List<RemoteShip> Ships);

/// <summary>Uzak savaş uyarısı (görev 121-122).</summary>
public sealed record RemoteAlert(int GroupId, int System, int Enemies, float Timer);

/// <summary>Adlı korsan kaptan (görev 147).</summary>
public sealed record NemesisInfo(string Name, int Level, int Escapes, bool Met, bool Dead);

/// <summary>Geçici anomali (görev 149).</summary>
public sealed record Anomaly(int System, float X, float Y, string Kind, float Life, bool Scanned);

/// <summary>Maden karakolu (görev 152).</summary>
public sealed record Outpost(int System, int Planet, string Good, int Richness, int DamagedUntil, int Level = 1);

/// <summary>Dev gemi enkazı (görev 177).</summary>
public sealed record Derelict(int System, float X, float Y, string Design, float Angle, bool Done);

/// <summary>Grup ara noktası (görev 197).</summary>
public sealed record Waypoint(int Ship, float X, float Y);

/// <summary>Tersane siparişi (görev 200): Left saniye sonra hazır.</summary>
public sealed record YardOrder(string Station, int System, string Design, float Left);

/// <summary>Kayıp koloni gemisi (görev 216).</summary>
public sealed record Castaway(int System, float X, float Y, bool Done);

/// <summary>Gezgin tüccar (görev 239).</summary>
public sealed record Merchant(int System, float X, float Y, string Part, int Sold);

/// <summary>Korsan akın filosu (görev 132-133).</summary>
public sealed record BandInfo(int Id, int Size, int LeaderId, bool Broken);

/// <summary>
/// 6. tur (görev 93-116) durumunun tek kayıt kabı. Kayıtta tek alan ("Mech") olarak saklanır; eski kayıtta boş gelir.
/// [JsonIgnore] alanlar arayüz bildirimleri içindir, kayda girmez.
/// </summary>
public sealed class MechState
{
    /// <summary>Enerji dağılımı (görev 93): 0 dengeli, 1 silah, 2 kalkan, 3 motor.</summary>
    public int PowerMode { get; set; }
    public int Prisoners { get; set; }
    public float RepairKitTimer { get; set; }
    public Dictionary<string, float> OfficerXp { get; set; } = new();
    public int CaptainLevelSeen { get; set; } = 1;
    public SkillTree CommandSkills { get; set; } = new();
    public int CommandId { get; set; } = -1;
    public float OrderSeconds { get; set; }
    public float OrderCooldown { get; set; }
    /// <summary>Filo dizilişi (görev 100): 0 kama, 1 sıra, 2 halka.</summary>
    public int Formation { get; set; }
    /// <summary>Odak ateşi (görev 95): filo oyuncunun hedefine saldırır.</summary>
    public bool FocusFire { get; set; }
    public List<LostMarker> LostMarkers { get; set; } = new();
    public List<ScoutTrip> Scouts { get; set; } = new();
    public List<Signal> Signals { get; set; } = new();
    public List<int> SignalSystems { get; set; } = new();
    public float PingCooldown { get; set; }
    public float ResearchSpent { get; set; }
    public float ResearchBonus { get; set; }
    public List<string> Techs { get; set; } = new();
    /// <summary>Yıldız haritası satın alınan istasyonlar ("sistem/istasyon").</summary>
    public List<string> ChartsBought { get; set; } = new();
    /// <summary>Söylentiyle haritada işaretlenen sistemler (görev 109).</summary>
    public List<int> Rumors { get; set; } = new();
    /// <summary>Bugün söylenti alınan istasyonlar ('gün/sistem/istasyon').</summary>
    public List<string> RumorsBought { get; set; } = new();
    public float WarbandTimer { get; set; } = -1;
    public float PatrolTimer { get; set; } = -1;

    // ---- 7. tur (görev 117-136)
    public List<TaskGroup> TaskGroups { get; set; } = new();
    public int GroupSerial { get; set; }
    /// <summary>Bekleyen uzak savaş (görev 122): oyuncu süre dolmadan oraya atlayabilir.</summary>
    public RemoteAlert? Alert { get; set; }
    /// <summary>Etkin kontrol grubu 0 yok, 1-3 (görev 123-124).</summary>
    public int ActiveGroup { get; set; }
    /// <summary>Acil güç (görev 130): kalan etkin süre, ardından aşırı ısınma ve soğuma.</summary>
    public float OverdriveTimer { get; set; }
    public float OverdriveCooldown { get; set; }
    public List<BandInfo> Bands { get; set; } = new();
    public int BandSerial { get; set; }
    /// <summary>Taranan gezegenler "sistem/sıra" (görev 127).</summary>
    public List<string> Surveyed { get; set; } = new();
    /// <summary>Satılmamış gezegen verileri: her biri yatak zenginliği 0-3 (görev 128).</summary>
    public List<int> PlanetData { get; set; } = new();
    // ---- 8. tur (görev 137-154)
    /// <summary>Hedefli ateş: 0 herhangi, 1 silahlar, 2 motorlar (görev 144).</summary>
    public int Subsystem { get; set; }
    public NemesisInfo? Nemesis { get; set; }
    public List<Anomaly> Anomalies { get; set; } = new();
    public List<int> Discovered { get; set; } = new();
    public List<Outpost> Outposts { get; set; } = new();
    public int OutpostDay { get; set; } = -1;
    // ---- 9. tur (görev 167-196)
    /// <summary>Alt filo duruşları, grup numarasına göre (0 kullanılmaz).</summary>
    public List<int> GroupStances { get; set; } = new();
    public List<Derelict> Derelicts { get; set; } = new();
    /// <summary>Açılmış kadim kapılar "a|b".</summary>
    public List<string> AncientGates { get; set; } = new();
    /// <summary>Gösterilmiş ilk kez ipuçları.</summary>
    public List<string> Tips { get; set; } = new();
    // ---- 10. tur (görev 197-226)
    public List<Waypoint> Waypoints { get; set; } = new();
    public bool DronesRecalled { get; set; }
    public List<YardOrder> YardOrders { get; set; } = new();
    public int EchoScans { get; set; }
    public List<Castaway> Castaways { get; set; } = new();
    public List<int> AncientCaches { get; set; } = new();
    public int CartoRank { get; set; }
    /// <summary>Enkaz zarı atılmış sistemler (keşif raporu ile oyuncu girişi aynı sonucu versin).</summary>
    public List<int> DerelictChecked { get; set; } = new();
    [JsonIgnore] public int Crits { get; set; }
    [JsonIgnore] public float RescueProgress { get; set; }
    [JsonIgnore] public float Tick10 { get; set; }
    [JsonIgnore] public HashSet<int> Critical { get; } = new();
    [JsonIgnore] public string? LastYard { get; set; }
    [JsonIgnore] public string? LastTreasure { get; set; }
    [JsonIgnore] public string? LastCarto { get; set; }
    [JsonIgnore] public string? LastCritical { get; set; }
    [JsonIgnore] public int FrontBand { get; set; }
    [JsonIgnore] public float SupplyTimer { get; set; }
    [JsonIgnore] public bool Brownout { get; set; }
    [JsonIgnore] public float DerelictProgress { get; set; }
    [JsonIgnore] public string? LastDerelict { get; set; }
    [JsonIgnore] public int LastLongScan { get; set; }
    [JsonIgnore] public string? LastFront { get; set; }
    [JsonIgnore] public float? LastBrownout { get; set; }
    [JsonIgnore] public string? LastTip { get; set; }
    [JsonIgnore] public string? LastAncient { get; set; }
    [JsonIgnore] public int LastSystem { get; set; } = -1;
    [JsonIgnore] public float AnomalyProgress { get; set; }
    [JsonIgnore] public string? LastNemesis { get; set; }
    [JsonIgnore] public string? LastAnomaly { get; set; }
    [JsonIgnore] public string? LastDiscovery { get; set; }
    [JsonIgnore] public string? LastOutpost { get; set; }
    [JsonIgnore] public float SurveyProgress { get; set; }
    [JsonIgnore] public string? LastSurvey { get; set; }
    [JsonIgnore] public string? LastRemote { get; set; }
    [JsonIgnore] public string? LastMorale { get; set; }
    // v0.44 taktik katmanı (Tactics): grup niyeti, saat, bildirim; Escaped kayda girer (sistem → oraya kaçan gemi sayısı)
    [JsonIgnore] public Dictionary<int, TacticState> Tactic { get; set; } = new();
    [JsonIgnore] public float TacticClock { get; set; }
    [JsonIgnore] public float TacticTime { get; set; }
    [JsonIgnore] public string? LastTactic { get; set; }
    [JsonIgnore] public bool LastTacticHelp { get; set; }
    [JsonIgnore] public Dictionary<int, int> CampFled { get; set; } = new();
    public Dictionary<int, int> Escaped { get; set; } = new();
    [JsonIgnore] public string? LastVeteran { get; set; }
    [JsonIgnore] public int InFormation { get; set; }

    [JsonIgnore] public int? NewCaptainLevel { get; set; }
    [JsonIgnore] public string? LastPromotion { get; set; }
    [JsonIgnore] public string? LastScoutReport { get; set; }
    [JsonIgnore] public string? LastSignal { get; set; }
    [JsonIgnore] public string? LastWarband { get; set; }
    // tur 35: uzay öğeleri
    public List<string> CelestialSeen { get; set; } = new();
    [JsonIgnore] public List<Celestial>? CelestialCache { get; set; }
    [JsonIgnore] public int CelestialSystem { get; set; } = -1;
    [JsonIgnore] public float CelestialScan { get; set; }
    [JsonIgnore] public float PulseTimer { get; set; }
    [JsonIgnore] public bool LastPulse { get; set; }
    [JsonIgnore] public bool HorizonWarn { get; set; }
    [JsonIgnore] public string? LastCelestial { get; set; }
    // tur 34
    [JsonIgnore] public float FabTimer { get; set; }
    public bool AutoFactoryPaused { get; set; }
    public List<string> WorkOrders { get; set; } = new();
    public float WorkSeconds { get; set; }
    public int WorkRevision { get; set; }
    public List<Manufacturing.Shipment> WorkDelivered { get; set; } = new();
    [JsonIgnore] internal List<Manufacturing.Shipment> WorkPending { get; } = new();
    [JsonIgnore] internal float WorkRefresh { get; set; }
    [JsonIgnore] internal bool WorkReady { get; set; }
    [JsonIgnore] public string? LastFab { get; set; }
    [JsonIgnore] public List<HullChunk> Chunks { get; set; } = new();
    [JsonIgnore] public float RallyTimer { get; set; }
    [JsonIgnore] public float RallyCd { get; set; }
    // tur 33: adlı tayfa
    public List<CrewMember> Roster { get; set; } = new();
    public int RosterSerial { get; set; }
    public List<string> CrewFallen { get; set; } = new();
    [JsonIgnore] public int AgentCount { get; set; }
    [JsonIgnore] public float RosterTick { get; set; }
    [JsonIgnore] public string? LastCrewLevel { get; set; }
    [JsonIgnore] public string? LastCrewLost { get; set; }
    [JsonIgnore] public int LastCrewJoined { get; set; }
    // tur 32: füzeler, ateş modları
    public int MissileType { get; set; }
    public bool MissileSaver { get; set; }
    public int PlayerMissiles { get; set; } = -1;
    public int FireMode { get; set; }
    public Dictionary<int, int> GroupFire { get; set; } = new();
    public int MissilesJammed { get; set; }
    [JsonIgnore] public int MissilePlayer { get; set; } = -1;
    [JsonIgnore] public bool MissileDocked { get; set; }
    [JsonIgnore] public string? LastRestock { get; set; }
    // tur 31: kamplar ve görülecek yerler
    public Dictionary<string, int> CampCleared { get; set; } = new();
    // 14.12 sistem çeşitliliği ve oyun sonrası (SystemTraits.cs, Aftermath.cs)
    /// <summary>Yaklaşılmış adlı yerler ("sistem:sıra").</summary>
    public HashSet<string> LandmarksSeen { get; set; } = new();
    [JsonIgnore] public string? LastLandmark { get; set; }
    /// <summary>Ana hikâyenin bittiği gün (-1 = bitmedi); gelgit buradan sayar.</summary>
    public int AfterDay { get; set; } = -1;
    public int AfterTide { get; set; }
    /// <summary>Kayıp sonrası sükûnetin bittiği gün; uyarısı verilmiş son dalga kademesi (Aftermath).</summary>
    public int AfterLull { get; set; } = -1;
    public int AfterWarned { get; set; }
    /// <summary>Yatışmış bölgeler: hane kimliği → bitiş günü.</summary>
    public Dictionary<string, int> Pacified { get; set; } = new();
    /// <summary>Oyun sonrası bildirimi (arayüz sıfırlar): "begin", "tide|n", "region|hane|ödül".</summary>
    [JsonIgnore] public string? LastAftermath { get; set; }
    public List<string> SightsDone { get; set; } = new();
    public Dictionary<string, int> CampTruce { get; set; } = new();
    [JsonIgnore] public CampHail? CampHail { get; set; }
    [JsonIgnore] public HashSet<int> CampHailed { get; set; } = new();
    [JsonIgnore] public int CampDare { get; set; } = -1;
    [JsonIgnore] public int CampSystem { get; set; } = -1;
    [JsonIgnore] public Dictionary<int, int> CampLive { get; set; } = new();
    [JsonIgnore] public int SightSystem { get; set; } = -1;
    [JsonIgnore] public Dictionary<int, List<int>> SightWrecks { get; set; } = new();
    [JsonIgnore] public string? LastCamp { get; set; }
    [JsonIgnore] public string? LastSight { get; set; }
    [JsonIgnore] public int PingFlash { get; set; }
    /// <summary>Çözülmekte olan sinyal ve ilerleme (0-1).</summary>
    [JsonIgnore] public Signal? Resolving { get; set; }
    [JsonIgnore] public float SignalProgress { get; set; }

    public MechState Clone() => System.Text.Json.JsonSerializer.Deserialize<MechState>(System.Text.Json.JsonSerializer.Serialize(this))!;

    // 11. tur (görev 227-251)
    public List<int> GroupPriority { get; set; } = new();
    public int Probes { get; set; }
    public Merchant? Merchant { get; set; }
    public bool AutoRetreat { get; set; } = true;
    public bool AutoResupply { get; set; } = true;
    public List<int> Reinforced { get; set; } = new();
    public List<string> Journal { get; set; } = new();
    public int? PendingWormhole { get; set; }
    // tier ve benzersiz olaylar (kullanıcı 11:42Z)
    public float ResearchExtra { get; set; }
    /// <summary>Kum havuzu / test savaşı: her şey açık.</summary>
    public bool ResearchAll { get; set; }
    public List<UniqueState> Uniques { get; set; } = new();
    public List<string> Titles { get; set; } = new();
    [JsonIgnore] public List<int> UniqueGuards { get; set; } = new();
    [JsonIgnore] public float UniqueProgress { get; set; }
    [JsonIgnore] public string? LastUnique { get; set; }
    [JsonIgnore] public string? LastAce { get; set; }
    [JsonIgnore] public string? LastWreckSalvage { get; set; }
    [JsonIgnore] public int LastRanked { get; set; }
    [JsonIgnore] public bool AutoRetreatDone { get; set; }
    [JsonIgnore] public float Tick11 { get; set; }
    [JsonIgnore] public string? LastProbe { get; set; }
    [JsonIgnore] public bool LastAutoRetreat { get; set; }
    [JsonIgnore] public int LastReinforce { get; set; }
    [JsonIgnore] public string? LastWormhole { get; set; }
    // 13-14. tur (görev 277-326)
    public List<string> ResearchQueue { get; set; } = new();
    public List<string> Eureka { get; set; } = new();
    public List<string> Reversed { get; set; } = new();
    public string NotifiedTech { get; set; } = "";
    public string AbilityActive { get; set; } = "";
    public float AbilityLeft { get; set; }
    public Dictionary<string, float> AbilityCd { get; set; } = new();
    [JsonIgnore] public float Tick13 { get; set; }
    [JsonIgnore] public float Tick15 { get; set; }
    [JsonIgnore] public int PirateCounter { get; set; } = -1;
    [JsonIgnore] public bool Painting { get; set; }
    [JsonIgnore] public bool LastShieldBreak { get; set; }
    [JsonIgnore] public string? LastBounty { get; set; }
    [JsonIgnore] public string? LastTech { get; set; }
    [JsonIgnore] public string? LastAffordable { get; set; }
    [JsonIgnore] public string? LastEureka { get; set; }
    [JsonIgnore] public string? LastEliteLoot { get; set; }
    /// <summary>Nova zinciri çizimi için (arayüz okur ve temizler).</summary>
    [JsonIgnore] public List<(System.Numerics.Vector2 From, System.Numerics.Vector2 To)> NovaArcs { get; set; } = new();
    // ---- 17-18. tur (görev 377-426)
    public int Doctrine { get; set; }
    public bool DroneBomber { get; set; }
    public int MapMilestone { get; set; }
    public HashSet<string> StarTypes { get; set; } = new();
    public int ArmadaEra { get; set; }
    public ArmadaState? Armada { get; set; }
    /// <summary>Süren büyük savaşın dalga durumu (World/BigBattle.cs).</summary>
    public BigBattleState? Big { get; set; }
    /// <summary>Grup komutanları (Command.cs; yardımcı i = grup i+1).</summary>
    public List<Officer> Deputies { get; set; } = new();
    /// <summary>Komutayı devralan yardımcının adı (bildirim için).</summary>
    [JsonIgnore] public string? LastCommand { get; set; }
    /// <summary>Yakıt uyarısı ("need|n"), gaz devi toplama birikimi ve bu adımda toplanıyor mu (Fuel.cs).</summary>
    [JsonIgnore] public string? LastFuel { get; set; }
    public float FuelSkim { get; set; }
    /// <summary>Kapı ya da istasyona varınca bildirilecek uzak savaş raporları (RemoteNews.cs, Q496).</summary>
    public List<string> PendingReports { get; set; } = new();
    /// <summary>Savaş içi olay bildirimi ("allies|n" / "enemies|n").</summary>
    [JsonIgnore] public string? LastBattleEvent { get; set; }
    /// <summary>Subay eğitimi: son eğitim günü (ada göre) ve görülen filo leşi (Training.cs).</summary>
    public Dictionary<string, int> TrainedDay { get; set; } = new();
    public int FleetKillsSeen { get; set; }
    /// <summary>Eşik kuralları (AutoRules.cs) ve son otomatik işlem bildirimi.</summary>
    public AutoRuleSet Rules { get; set; } = new();
    [JsonIgnore] public string? LastAutoRule { get; set; }
    /// <summary>Günlük satış fiyatı geçmişi (PriceTrend.cs) ve anahtar sırası (eskiler atılır).</summary>
    public Dictionary<string, List<float>> Trend { get; set; } = new();
    public List<string> TrendOrder { get; set; } = new();
    [JsonIgnore] public bool Skimming { get; set; }
    public int ArmadasWon { get; set; }
    [JsonIgnore] public float Tick17 { get; set; }
    [JsonIgnore] public int LastMapMilestone { get; set; }
    [JsonIgnore] public string? LastStarType { get; set; }
    [JsonIgnore] public string? LastArmada { get; set; }
    [JsonIgnore] public int LastEliteCall { get; set; }
    // ---- 19-20. tur (görev 427-476)
    public List<int> Beacons { get; set; } = new();
    [JsonIgnore] public int Momentum { get; set; }
    [JsonIgnore] public float MomentumTimer { get; set; }
    [JsonIgnore] public float Tick19 { get; set; }
    [JsonIgnore] public string? LastGift { get; set; }
    // ---- 21-24. tur (görev 477-576)
    public float BeaconJumpCd { get; set; }
    public int SoldScans { get; set; }
    [JsonIgnore] public bool LastWarlord { get; set; }
    [JsonIgnore] public string? LastGroupScan { get; set; }
    // 25-26. tur (görev 577-626): üs ağı, koloni, cumhuriyet, ittifak
    public List<BaseState> Bases { get; set; } = new();
    public List<ColonyState> Colonies { get; set; } = new();
    public string? OwnRepublic { get; set; }
    public string Policy { get; set; } = "";
    public int PolicyDay { get; set; }
    public int SupportReadyDay { get; set; }
    public PendingChoice? Choice { get; set; }
    public List<string> Allies { get; set; } = new();
    public int InvestDay { get; set; } = -1;
    public int InvestToday { get; set; }
    /// <summary>Bu kayıtta hile kullanıldı (karar 205: başarımlar kapanır).</summary>
    public bool Cheated { get; set; }
    /// <summary>Hile: oyuncu gemisi hasar almaz.</summary>
    public bool God { get; set; }
    /// <summary>Son düşen kalıntı parça (bildirim için).</summary>
    [System.Text.Json.Serialization.JsonIgnore] public string? LastRelic { get; set; }
    public SiteAlert? SiteAlert { get; set; }
    public List<int>? SiteFight { get; set; }
    public int NetworkDay { get; set; } = -1;
    public bool Overload { get; set; }
    public List<string> OrdersDone { get; set; } = new();
    public List<DesignLicense> Licenses { get; set; } = new();
    [JsonIgnore] public float Tick25 { get; set; }
    [JsonIgnore] public float LastNetwork { get; set; }
    [JsonIgnore] public string? LastSite { get; set; }
    [JsonIgnore] public bool LastCeremony { get; set; }
}
