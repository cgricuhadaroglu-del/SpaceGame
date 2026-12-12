using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Combat;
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

    private void Step(long tick)
    {
        const float dt = (float)SimClock.StepSeconds;
        foreach (var s in _ships) s.SnapshotPrevious();
        foreach (var s in _ships)
            if (s.Ai == AiKind.Pirate) PirateAi.Think(s, this);
        foreach (var s in _ships) FlightModel.Step(s, Flight, dt);
        foreach (var s in _ships) CombatModel.UpdateShip(s, this, dt);
        CombatModel.StepProjectiles(this, dt);
        _ships.RemoveAll(s => s.Destroyed);
        Stepped?.Invoke(tick);
    }
}
