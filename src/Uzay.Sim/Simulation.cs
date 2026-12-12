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
    private float _pirateTimer;
    private float _respawnTimer = -1;
    private float _summaryTimer;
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
        _goods.Clear();
        foreach (var g in eco.Goods) _goods[g.Id] = g;
        _ships.Clear();
        _projectiles.Clear();
        Credits = eco.StartCredits;
        LastDock = null;
        SetCurrentSystem(galaxy.StartSystem);
    }

    /// <summary>Kayıt yüklerken: oyuncuyu doğrudan bir sisteme koyar (gemiler temizlenir).</summary>
    internal void RestoreSystem(int id)
    {
        _ships.Clear();
        _projectiles.Clear();
        SetCurrentSystem(id);
    }

    private void SetCurrentSystem(int id)
    {
        CurrentSystem = Galaxy[id];
        CurrentSystem.Visited = true;
        CurrentSystem.Known = true;
        foreach (var n in Galaxy.Neighbors(id)) Galaxy[n].Known = true;
        _pirateTimer = PirateInterval * 0.5f;
    }

    private float PirateInterval => Galaxy.Def.Danger.FirstOrDefault(d => d.Level == CurrentSystem.Danger)?.PirateInterval ?? Economy.PirateInterval;
    private int MaxPirates => Galaxy.Def.Danger.FirstOrDefault(d => d.Level == CurrentSystem.Danger)?.MaxPirates ?? Economy.MaxPirates;

    // ------------------------------------------------------------------ kapılar (karar 28, 336)

    /// <summary>Gemi bu kapıdan geçebilir mi: halkanın içinde ve yavaş.</summary>
    public bool CanUseGate(Ship ship, Gate gate) =>
        gate.System == CurrentSystem.Id &&
        Vector2.Distance(ship.Position, gate.Position) <= Galaxy.Def.GateRadius &&
        ship.Velocity.Length() <= Galaxy.Def.GateSpeed;

    /// <summary>Oyuncunun şu an kullanabildiği kapı (yoksa null).</summary>
    public Gate? PlayerGate() => PlayerShip is { } p ? CurrentSystem.Gates.FirstOrDefault(g => CanUseGate(p, g)) : null;

    /// <summary>Kapıdan karşı sisteme geçer. Oyuncu dönüş kapısının biraz içinde çıkar.</summary>
    public bool Jump(Gate gate)
    {
        if (PlayerShip is not { } p || !CanUseGate(p, gate)) return false;
        EnterSystem(gate.ToSystem, gate.System);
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
        float seconds = path.Count * Galaxy.Def.HopSeconds;
        World.Economy.StepStations(Galaxy.Systems.SelectMany(s => s.Stations), seconds);
        int from = path.Count >= 2 ? path[^2] : CurrentSystem.Id;
        EnterSystem(target, from);
        return path.Count;
    }

    private void EnterSystem(int target, int fromSystem)
    {
        var player = PlayerShip;
        _ships.RemoveAll(s => s != player);
        _projectiles.Clear();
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
        foreach (var st in Stations)
            if (Vector2.Distance(st.Position, ship.Position) <= st.Def.Radius) return st;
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
        return ship;
    }

    public bool Remove(Ship ship) => _ships.Remove(ship);

    public Ship? FindShip(int id)
    {
        foreach (var s in _ships) if (s.Id == id) return s;
        return null;
    }

    internal void AddProjectile(Projectile p) => _projectiles.Add(p);
    internal void Emit(CombatEvent e) => _events.Add(e);

    /// <summary>Gerçek kare süresiyle çağrılır; gereken sayıda sabit adım koşar.</summary>
    public int Update(double realDeltaSeconds)
    {
        _events.Clear();
        int steps = Clock.Advance(realDeltaSeconds);
        long firstTick = Clock.Tick - steps;
        for (int i = 1; i <= steps; i++)
            Step(firstTick + i);
        return steps;
    }

    private void StepRespawn(float dt)
    {
        if (_respawnTimer < 0) return;
        _respawnTimer -= dt;
        if (_respawnTimer > 0 || BasicDesign is null) return;
        _respawnTimer = -1;
        // kurtarma kapsülü (karar 328): bu sistemde en yakın istasyon; sistemde istasyon yoksa
        // son kenetlenilen istasyon, o da yoksa başlangıç sisteminin ilk istasyonu
        Station? st = NearestStation(_lostAt);
        int sysId = CurrentSystem.Id;
        if (st is not null) { }
        else if (LastDock is { } ld && FindStationInSystem(ld.System, ld.Station) is { } s1) { st = s1; sysId = ld.System; }
        else if (Galaxy[Galaxy.StartSystem].Stations.FirstOrDefault() is { } s2) { st = s2; sysId = Galaxy.StartSystem; }
        if (sysId != CurrentSystem.Id)
        {
            _ships.Clear();
            _projectiles.Clear();
            SetCurrentSystem(sysId);
        }
        var ship = Spawn(BasicDesign, st?.Position ?? Vector2.Zero, 0, 0);
        PlayerShipId = ship.Id;
    }

    private Station? FindStationInSystem(int system, string id) =>
        system >= 0 && system < Galaxy.Systems.Count ? Galaxy[system].Stations.FirstOrDefault(s => s.Id == id) : null;

    /// <summary>Korsan çıkışı: aralıkla, oyuncudan uzakta, istasyon yakınında değilken.</summary>
    private void StepPirates(float dt)
    {
        if (!PiratesEnabled || PirateDesign is null || PirateInterval <= 0) return;
        var player = PlayerShip;
        if (player is null) return;
        _pirateTimer -= dt;
        if (_pirateTimer > 0) return;
        _pirateTimer = PirateInterval;

        int pirates = _ships.Count(s => s.Ai == AiKind.Pirate);
        if (pirates >= MaxPirates) return;
        if (Stations.Any(st => Vector2.Distance(st.Position, player.Position) < st.Def.Radius * 4)) return; // istasyon güvenli

        float ang = (float)(_rng.NextDouble() * MathF.Tau);
        var pos = player.Position + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * 60f;
        Spawn(PirateDesign, pos, ang + MathF.PI, 1, AiKind.Pirate);
    }

    private void Step(long tick)
    {
        const float dt = (float)SimClock.StepSeconds;
        foreach (var s in _ships) s.SnapshotPrevious();
        foreach (var s in _ships)
            if (s.Ai == AiKind.Pirate) PirateAi.Think(s, this);
        foreach (var s in _ships) FlightModel.Step(s, Flight, dt);
        foreach (var s in _ships) CombatModel.UpdateShip(s, this, dt);
        foreach (var s in _ships) Mining.Step(this, s, dt);
        CombatModel.StepProjectiles(this, dt);
        World.Economy.StepStations(this, dt);
        // uzak sistemler: saniyede bir özet adım (karar 355)
        _summaryTimer += dt;
        if (_summaryTimer >= 1f)
        {
            World.Economy.StepStations(Galaxy.Systems.Where(x => x != CurrentSystem).SelectMany(x => x.Stations), _summaryTimer);
            _summaryTimer = 0;
        }
        if (PlayerShip is { } pl && DockedStation(pl) is { } dock) LastDock = (CurrentSystem.Id, dock.Id);

        foreach (var s in _ships)
        {
            if (!s.Destroyed) continue;
            if (s.Id == PlayerShipId)
            {
                // Kayıp (karar 465 basit hali): kargo gider, kredi ve yedek parçalar kalır
                PlayerShipId = null;
                _respawnTimer = Economy.RespawnDelay;
                _lostAt = s.Position;
            }
            else if (s.Ai == AiKind.Pirate)
            {
                PiratesKilled++;
                Credits += Economy.PirateBounty;
            }
        }
        _ships.RemoveAll(s => s.Destroyed);

        StepRespawn(dt);
        StepPirates(dt);
        Stepped?.Invoke(tick);
    }
}
