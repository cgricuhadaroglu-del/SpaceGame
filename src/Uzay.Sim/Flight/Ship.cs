using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;

namespace Uzay.Sim.Flight;

/// <summary>
/// Dünyadaki bir gemi. Konum = kütle merkezi (dünya birimi). Açı 0 = +X yönü,
/// pozitif açı saat yönünde (Godot ekran koordinatlarıyla aynı, +Y aşağı).
/// </summary>
public sealed class Ship
{
    private readonly FlightSettings _flight;

    public Ship(int id, ShipDesign design, FlightSettings settings, int faction = 0)
    {
        Id = id;
        Design = design;
        Faction = faction;
        _flight = settings;
        CurrentStats = design.Stats;
        Performance = FlightPerformance.From(design.Stats, settings);

        int n = design.Parts.Count;
        PartHp = design.Parts.Select(p => p.Def.Hp).ToArray();
        Cooldown = new float[n];
        TurretAngle = new float[n];
        Spin = new float[n];
        BurstShots = new int[n];
        SpoolTime = Combat.Arsenal.SpoolTime(design);
        // kademeli ilk atış (görev 194): 3+ silahlı gemide namlular aynı karede değil, dalga dalga ateşler
        if (design.Parts.Count(p => p.Def.IsGun) >= 3)
            for (int i = 0; i < n; i++)
                if (design.Parts[i].Def is { IsGun: true, FireRate: > 0 } g && g.DamageType != Data.DamageType.Explosive) Cooldown[i] = (i * 0.618f % 1f) * MathF.Min(0.6f / g.FireRate, 0.8f);
        HullMax = HullHp = design.Hull.Hp;
        ShieldMax = Shield = design.Stats.ShieldCapacity;
        RefreshWeaponInfo();
        AmmoMax = design.Parts.Sum(p => p.Def.Magazine);
        Ammo = AmmoMax;
        Thrusters = World.Thrusters.Of(design);
        MissileMax = World.Missiles.Stock(design);
        Missiles = MissileMax;
        HasCapacitor = design.Parts.Any(p => p.Def.Capacity > 0);
        Charge = design.Parts.Sum(p => p.Def.Capacity);
    }

    public int Id { get; }
    public ShipDesign Design { get; }
    /// <summary>0 = oyuncu tarafı, 1 = korsan. Farklı taraflar birbirine düşmandır (dilim).</summary>
    public int Faction { get; }
    public AiKind Ai { get; set; } = AiKind.None;
    /// <summary>Korsan YZ rolünü zorla (null: tasarımdan türet). Denge aracı oyuncu gemisini kuşatıcı oynatır.</summary>
    public PirateRole? AiRole { get; set; }
    /// <summary>Görsel şekil dili (karar 418): "" varsayılan, "mavi", "kehribar", "korsan". Simülasyonu etkilemez.</summary>
    public string Style { get; set; } = "";
    /// <summary>NPC tüccar görevi (yalnız Ai = Trader).</summary>
    public TradeRun? Trade { get; set; }

    // ---- filo (AiKind.Wingman) ----
    public FleetOrder Order { get; set; } = FleetOrder.Escort;
    public FleetRisk Risk { get; set; } = FleetRisk.Cautious;
    /// <summary>Geri çekilme eşiği: can bu oranın altına inince istasyona döner. 0 = kapalı.</summary>
    public float RetreatAt { get; set; } = 0.3f;
    /// <summary>Eşik otomasyonu (karar 345): madenci ambar bu orana dolunca satışa gider.</summary>
    public float SellAt { get; set; } = 1f;
    /// <summary>Elle geri çekilme emri (karar 316): istasyona kaçar ve "toplan" emrine kadar orada bekler.</summary>
    public bool HoldAtStation { get; set; }
    public FleetState FleetState { get; set; }
    /// <summary>Düzendeki sıra (0..4).</summary>
    public int FleetSlot { get; set; }

    /// <summary>Çalışan madencilik lazerlerinin en uzun menzili (0 = lazer yok).</summary>
    public float MiningRange
    {
        get
        {
            float r = 0;
            for (int i = 0; i < Design.Parts.Count; i++)
                if (Design.Parts[i].Def.Category == PartCategory.MiningLaser && IsPartAlive(i)) r = MathF.Max(r, Design.Parts[i].Def.Range);
            return r;
        }
    }

    /// <summary>Sağlam parçalarla hesaplanan güncel değerler (parça kopunca değişir).</summary>
    public ShipStats CurrentStats { get; private set; }
    public FlightPerformance Performance { get; private set; }

    public Vector2 Position { get; set; }
    public Vector2 Velocity { get; set; }
    public float Angle { get; set; }
    public float AngularVelocity { get; set; }
    public ShipControl Control;

    // --- savaş durumu ---
    private float _hullHp;
    /// <summary>
    /// Gövde canı. Kare kare hasarlı gemide ayrı havuz yoktur: değer karelerin toplam canından türer (Combat.HullDamage).
    /// Doğrudan artırmak hasarlı kareleri iyileştirir; azaltmak (yangın, radyasyon) bütün karelere eşit dağılır.
    /// </summary>
    public float HullHp
    {
        get => Cells is { } c ? c.Sum / c.TotalMax * HullMax : _hullHp;
        set
        {
            if (Cells is null)
            {
                if (value >= _hullHp && value >= HullMax || HullMax <= 0 || !Combat.HullDamage.Applies(this)) { _hullHp = value; return; }
                Combat.HullDamage.Ensure(this);
            }
            Combat.HullDamage.SetTotal(this, value);
        }
    }
    /// <summary>Kare kare gövde canı (ilk gövde hasarında kurulur; null = bütün kareler sağlam).</summary>
    public Combat.HullCells? Cells { get; internal set; }
    /// <summary>Kare durumu her değiştiğinde artar (görüntü önbelleği için).</summary>
    public int CellVersion { get; internal set; }
    /// <summary>Kalan gövde karesi oranı (0-1).</summary>
    public float HullShare => Cells?.Share ?? 1f;
    public float HullMax { get; }
    public float Shield { get; set; }
    public float ShieldMax { get; private set; }
    public float ShieldRegenTimer { get; set; }
    public float[] PartHp { get; }
    public float[] Cooldown { get; }
    /// <summary>Dönen namlu hızı 0..1 ve darbe içindeki atış sayısı (v0.61, Combat/Arsenal.cs). Kayda yazılmaz.</summary>
    public float[] Spin { get; }
    public int[] BurstShots { get; }
    /// <summary>Motor toparlanması: itkinin tama çıkma süresi (sn) ve o anki gaz düzeyi 0..1 (ileri itki).</summary>
    public float SpoolTime { get; set; }
    public float Throttle { get; set; }
    /// <summary>Mermi deposu (lojistik, GDD MVP: istasyonda ikmal). Yalnız oyuncu tarafı harcar.</summary>
    public int Ammo { get; set; }
    /// <summary>Atanmış mürettebat; -1 = hesaba katılmaz (NPC).</summary>
    public int Crew { get; set; } = -1;
    /// <summary>Subay etkileri (World.Officers.Apply); NPC'de 1.</summary>
    public float ThrustBonus { get; set; } = 1f;
    public float DamageBonus { get; set; } = 1f;
    /// <summary>Alan hasarı çarpanı (görev 227 yayılma dizilişi).</summary>
    public float SplashTaken { get; set; } = 1f;
    /// <summary>Kol dizilişinde yerinde (görev 227): kaçınma +%8.</summary>
    public bool InColumn { get; set; }
    /// <summary>Oyuncunun verdiği ad (görev 243); boşsa tasarım adı.</summary>
    public string CustomName { get; set; } = "";
    /// <summary>Katıldığı savaş sayısı (görev 244).</summary>
    public int Battles { get; set; }
    public float ShieldBonus { get; set; } = 1f;
    // 13. tur (görev 280-296)
    public bool Scaled { get; set; }
    /// <summary>Düşman hasar çarpanı (çağ + seçkin).</summary>
    public float Threat { get; set; } = 1f;
    /// <summary>Gelen hasar böleni (çağ + seçkin).</summary>
    public float Toughness { get; set; } = 1f;
    public bool Elite { get; set; }
    /// <summary>Baskı 0-1: ağır ateş altında atış yavaşlar.</summary>
    public float Suppression { get; set; }
    public float BurnTimer { get; set; }
    public float BurnDps { get; set; }
    /// <summary>Komutan yeteneği "kaçınma".</summary>
    public float EvadeBonus { get; set; }
    // 15. tur
    public float ShieldBreakTimer { get; set; }
    /// <summary>Seçkin niteliği: 0 yok, 1 zırhlı, 2 keskin, 3 hızlı.</summary>
    public int EliteTrait { get; set; }
    /// <summary>Isı (Cosmoteer C4): atışla artar, gövde ve radyatör soğutur.</summary>
    public float Heat { get; set; }
    public bool Overheated { get; set; }
    /// <summary>Aşırı yük modu: hızlı atış, fazla ısı.</summary>
    public bool Overload { get; set; }
    /// <summary>Mürettebat lojistiği + yangın/yırtılma durumu (C11/C12); yakın simde tembel kurulur.</summary>
    public World.CrewState? CrewLog { get; set; }
    /// <summary>Arayüz bayrakları (bir kare): yangın başladı, gövde yırtıldı. Sayaçlar başarımlar için.</summary>
    public bool FireStarted { get; set; }
    public bool BreachOpened { get; set; }
    public int FiresOut { get; set; }
    public int BreachesFixed { get; set; }
    private bool? _aegis;
    public bool HasAegis => _aegis ??= Design.Parts.Any(p => p.Def.HasTag("aegis"));
    /// <summary>Bulutsu etkileri (World.Nebulae.Apply).</summary>
    public float SpeedFactor { get; set; } = 1f;
    public float ShieldRegenFactor { get; set; } = 1f;
    public float CrewFactor => Uzay.Sim.World.Crew.Factor(Crew, Uzay.Sim.World.Crew.Needed(this));
    public int AmmoMax { get; }
    public bool HasEnergyWeapon => Design.Parts.Any(p => p.Def.IsGun && p.Def.Magazine == 0);
    public bool UsesAmmo => Ai is AiKind.None or AiKind.Wingman;
    /// <summary>Taretlerin dünya açısı.</summary>
    public float[] TurretAngle { get; }
    public int? CurrentTargetId { get; set; }
    public bool Destroyed { get; set; }
    /// <summary>Savunma kulesiyse bağlı olduğu istasyon (World.Defense).</summary>
    public string? TowerOf { get; set; }
    /// <summary>Etkisiz (karar 408): korsan gövdesi eşik altına inince ateş edemez, kımıldayamaz; ele geçirilebilir.</summary>
    public bool Disabled { get; set; }
    /// <summary>Etkisiz gemi bu süre dolunca mürettebatı tarafından batırılır.</summary>
    public float DisabledTimer { get; set; }
    public float MaxWeaponRange { get; private set; }
    public float MainProjectileSpeed { get; private set; } = 40f;
    public bool PowerOk => CurrentStats.PowerBalance >= 0;
    public float ImpactReceived { get; internal set; }
    public float ImpactDealt { get; internal set; }
    /// <summary>Kademeli güç (görev 171): üretim / tüketim, 0-1. Reaktör kaybında silahlar yavaşlar, hemen susmaz.</summary>
    public float PowerRatio => CurrentStats.PowerDraw <= 0 ? 1f : Math.Clamp((CurrentStats.PowerOutput + CapFeed) / CurrentStats.PowerDraw, 0f, 1f);

    public bool IsPartAlive(int i) => PartHp[i] > 0;

    // --- kargo ve madencilik ---
    private readonly Dictionary<string, float> _cargo = new();
    public IReadOnlyDictionary<string, float> Cargo => _cargo;
    public float CargoCapacity => CurrentStats.Cargo;
    public float CargoUsed => _cargo.Values.Sum();
    public float CargoFree => MathF.Max(0, CargoCapacity - CargoUsed);
    public float CargoOf(string good) => _cargo.GetValueOrDefault(good);
    public int? MiningTargetId { get; set; }

    public void AddCargo(string good, float amount)
    {
        float v = _cargo.GetValueOrDefault(good) + amount;
        if (v <= 0.0001f) _cargo.Remove(good);
        else _cargo[good] = v;
        World.RoomCargo.Changed(this,good);
    }

    public void ClearCargo() { _cargo.Clear(); World.RoomCargo.Clear(this); }

    /// <summary>Bir önceki adımdaki değerler; görüntü katmanı Alpha ile ara değer bulur.</summary>
    public Vector2 PrevPosition { get; internal set; }
    public float PrevAngle { get; internal set; }

    public Vector2 InterpolatedPosition(float alpha) => Vector2.Lerp(PrevPosition, Position, alpha);
    public float InterpolatedAngle(float alpha) => PrevAngle + Angles.Delta(PrevAngle, Angle) * alpha;

    internal void SnapshotPrevious()
    {
        PrevPosition = Position;
        PrevAngle = Angle;
    }

    /// <summary>Işınlama: ara değer bulmayı da sıfırlar.</summary>
    public void Teleport(Vector2 position, float angle)
    {
        Position = PrevPosition = position;
        Angle = PrevAngle = Angles.Normalize(angle);
        for (int i = 0; i < TurretAngle.Length; i++)
            TurretAngle[i] = Angles.Normalize(Angle + Design.Parts[i].Rot * MathF.PI / 180f);
    }

    /// <summary>Parçayı doğrudan yok eder (kayıt yükleme, deneme). Savaşta hasar CombatModel üzerinden gelir.</summary>
    public void DestroyPart(int index)
    {
        if (PartHp[index] <= 0) return;
        PartHp[index] = 0;
        OnPartDestroyed(index);
    }

    /// <summary>Kopmuş tek parçayı tam cana döndürür (sahada onarım kiti, görev 96).</summary>
    public void RestorePart(int index)
    {
        if (index < 0 || index >= PartHp.Length) return;
        PartHp[index] = Design.Parts[index].Def.Hp;
        Combat.HullDamage.RestoreUnder(this, index);
        OnPartDestroyed(-1);
    }

    /// <summary>Korsan teslim oldu (görev 94): Disabled ile birlikte; fidye istenebilir.</summary>
    public bool Surrendered { get; set; }
    /// <summary>Teslim olma zarı atıldı mı (bir kez).</summary>
    public bool SurrenderRolled { get; set; }
    /// <summary>Keşif emriyle sistemden çıkıyor (görev 104): bu kapıya gidiyor.</summary>
    public string? ScoutGate { get; set; }
    /// <summary>Koruma emrinin istasyonu (görev 102).</summary>
    public string? GuardStation { get; set; }
    /// <summary>Cumhuriyet devriyesinin kalan görev süresi (görev 97).</summary>
    public float PatrolLife { get; set; }

    // ---- 7. tur (görev 117-136)
    /// <summary>Filo gemisinin düşürdüğü düşman sayısı (görev 125: kıdem).</summary>
    public int Kills { get; set; }
    /// <summary>Bu gemiyi en son vuran geminin kimliği (leş kime yazılır).</summary>
    public int LastHitBy { get; set; }
    /// <summary>Kontrol grubu 0 yok, 1-3 (görev 123).</summary>
    public int Group { get; set; }
    /// <summary>"Buraya git" emrinin hedefi (görev 124).</summary>
    public Vector2 MoveTarget { get; set; }
    /// <summary>Grup saldırı emrinin hedef gemisi (görev 124); 0 yok.</summary>
    public int OrderTarget { get; set; }
    /// <summary>Korsan akın filosu kimliği (görev 132); 0 akın değil.</summary>
    public int Band { get; set; }
    public bool Leader { get; set; }
    /// <summary>Seçkin takviye çağrısını kullandı (görev 390).</summary>
    public bool Called { get; set; }
    /// <summary>Kamp gemisi (tur 31): kamp sırası + 1, 0 = kamp dışı. CampPos yeri, CampRoam dolaşan av filosu.</summary>
    public int Camp { get; set; }
    public System.Numerics.Vector2 CampPos { get; set; }
    public bool CampRoam { get; set; }
    public bool CampCharge { get; set; }
    /// <summary>Fiziksel tayfa (tur 33), yoksa null. Deliveries: teslimat sayacı.</summary>
    public List<World.CrewAgent>? Agents { get; set; }
    public int Deliveries { get; set; }
    /// <summary>Yönlü itki payları (tur 34) ve çekici ışın hedefi.</summary>
    public World.Thrusters.Shares Thrusters { get; }
    public int TractorTarget { get; set; }
    // tur 32: füze stoğu ve kilit, ateş modu, kondansatör
    public int Missiles { get; set; }
    public int MissileMax { get; }
    public int LockId { get; set; }
    public float LockProgress { get; set; }
    public bool HasCapacitor { get; }
    public float Charge { get; set; }
    public float CapFeed { get; set; }
    /// <summary>Morali kırıldı, kaçıyor (görev 133).</summary>
    public bool Routed { get; set; }
    /// <summary>Taktik niyet (v0.44, World.Tactics), kaçış süresi ve kaçış hedefi (kapı).</summary>
    public World.Intent Intent { get; set; }
    public float RoutedFor { get; set; }
    public System.Numerics.Vector2? FleeTo { get; set; }

    // ---- 8. tur (görev 137-154)
    /// <summary>İyon vuruşu: motorlar bu süre zayıf (görev 139).</summary>
    public float IonTimer { get; set; }
    /// <summary>Dron ise sahibi (görev 142).</summary>
    public int DroneOwner { get; set; }
    public float DroneTimer { get; set; }
    /// <summary>Kaçan korsan dostlarına katılıp toparlandı (görev 145): artık kaçmaz.</summary>
    public bool Regrouped { get; set; }
    /// <summary>Adlı korsan kaptan (görev 147).</summary>
    public bool Nemesis { get; set; }
    /// <summary>Otomatik keşif (görev 151): dönmeden zincirle gezer.</summary>
    public bool ScoutAuto { get; set; }

    /// <summary>Tüm parçaları ve gövdeyi tam cana döndürür (istasyon onarımı).</summary>
    public void RepairAll()
    {
        for (int i = 0; i < PartHp.Length; i++) PartHp[i] = Design.Parts[i].Def.Hp;
        if (Cells is not null) { Cells = null; CellVersion++; } // kopan kareler de yerine konur
        HullHp = HullMax;
        OnPartDestroyed(-1); // istatistikleri yeniden hesapla
        Shield = ShieldMax;
    }

    public void RecomputeStats() => OnPartDestroyed(-1);

    /// <summary>Parça yok olunca itki, tork, enerji ve kalkan yeniden hesaplanır (kapanan sistemler).</summary>
    internal void OnPartDestroyed(int index)
    {
        var alive = Design.Parts.Where((_, i) => IsPartAlive(i)).ToList();
        var hull = Design.Hull;
        if (Cells is { } hc && hc.Alive < hc.D.Count) hull = hull with { Mass = hull.Mass * hc.Share }; // kopan kareler kütleden düşer
        var stats = ShipBuilder.ComputeStats(hull, alive);
        CurrentStats = stats;
        Performance = FlightPerformance.From(stats, _flight);
        ShieldMax = stats.ShieldCapacity;
        Shield = MathF.Min(Shield, ShieldMax);
        RefreshWeaponInfo();
    }

    private void RefreshWeaponInfo()
    {
        var guns = Design.Parts.Where((p, i) => p.Def.IsGun && IsPartAlive(i)).Select(p => p.Def).ToList();
        MaxWeaponRange = guns.Count > 0 ? guns.Max(g => g.Range) : 0f;
        if (guns.Count > 0) MainProjectileSpeed = guns.Average(g => g.ProjectileSpeed);
    }
}
