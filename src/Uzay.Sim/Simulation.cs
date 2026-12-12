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
    }

    // --- dünya ve oyuncu (adım 6) ---
    private readonly List<Station> _stations = new();
    private readonly List<Asteroid> _asteroids = new();
    private readonly Dictionary<string, GoodDef> _goods = new();
    private Random _rng = new(1234);
    private float _pirateTimer;
    private float _respawnTimer = -1;
    private Vector2 _lostAt;

    public EconomyDef Economy { get; private set; } = new();
    public IReadOnlyList<Station> Stations => _stations;
    public IReadOnlyList<Asteroid> Asteroids => _asteroids;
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

    /// <summary>Ekonomi dünyasını kurar: istasyonlar, asteroit alanları, başlangıç kredisi.</summary>
    public void SetupWorld(EconomyDef eco)
    {
        Economy = eco;
        _rng = new Random(eco.Seed);
        _goods.Clear();
        foreach (var g in eco.Goods) _goods[g.Id] = g;
        _stations.Clear();
        _stations.AddRange(eco.Stations.Select(d => new Station(d)));
        _asteroids.Clear();
        int id = 1;
        foreach (var f in eco.Fields)
        {
            float totalW = f.Goods.Sum(g => g.Weight);
            for (int i = 0; i < f.Count; i++)
            {
                float ang = (float)(_rng.NextDouble() * MathF.Tau);
                float dist = MathF.Sqrt((float)_rng.NextDouble()) * f.Radius;
                float pick = (float)_rng.NextDouble() * totalW;
                string good = f.Goods[^1].Good;
                foreach (var g in f.Goods) { if (pick < g.Weight) { good = g.Good; break; } pick -= g.Weight; }
                float amount = f.MinAmount + (float)_rng.NextDouble() * (f.MaxAmount - f.MinAmount);
                _asteroids.Add(new Asteroid
                {
                    Id = id++,
                    Position = new Vector2(f.X + MathF.Cos(ang) * dist, f.Y + MathF.Sin(ang) * dist),
                    Radius = 1.2f + amount / f.MaxAmount * 2.6f,
                    Good = good,
                    Amount = amount,
                    StartAmount = amount,
                    Variant = _rng.Next(3),
                });
            }
        }
        Credits = eco.StartCredits;
        _pirateTimer = eco.PirateInterval * 0.5f;
    }

    public Station? FindStation(string id) => _stations.FirstOrDefault(s => s.Id == id);

    /// <summary>Gemi bir istasyonun yanaşma alanında ve yavaşsa o istasyon.</summary>
    public Station? DockedStation(Ship ship)
    {
        if (ship.Velocity.Length() > Economy.DockSpeed) return null;
        foreach (var st in _stations)
            if (Vector2.Distance(st.Position, ship.Position) <= st.Def.Radius) return st;
        return null;
    }

    public Station? NearestStation(Vector2 p) => _stations.OrderBy(s => Vector2.DistanceSquared(s.Position, p)).FirstOrDefault();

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
        var st = NearestStation(_lostAt);
        var ship = Spawn(BasicDesign, st?.Position ?? Vector2.Zero, 0, 0);
        PlayerShipId = ship.Id;
    }

    /// <summary>Korsan çıkışı: aralıkla, oyuncudan uzakta, istasyon yakınında değilken.</summary>
    private void StepPirates(float dt)
    {
        if (!PiratesEnabled || PirateDesign is null || Economy.PirateInterval <= 0) return;
        var player = PlayerShip;
        if (player is null) return;
        _pirateTimer -= dt;
        if (_pirateTimer > 0) return;
        _pirateTimer = Economy.PirateInterval;

        int pirates = _ships.Count(s => s.Ai == AiKind.Pirate);
        if (pirates >= Economy.MaxPirates) return;
        if (_stations.Any(st => Vector2.Distance(st.Position, player.Position) < st.Def.Radius * 4)) return; // istasyon güvenli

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
