using System.Numerics;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;

namespace Uzay.Sim;

/// <summary>
/// Oyun dünyasının motordan bağımsız kökü. Godot katmanı yalnızca
/// <see cref="Update"/> çağırır, komutları <see cref="Ship.Control"/> ile verir ve durumu okuyup çizer.
/// </summary>
public sealed class Simulation
{
    private readonly List<Ship> _ships = new();
    private int _nextId = 1;

    public Simulation(FlightSettings? flight = null)
    {
        Flight = flight ?? FlightSettings.Default;
    }

    public SimClock Clock { get; } = new();
    public FlightSettings Flight { get; }
    public IReadOnlyList<Ship> Ships => _ships;

    /// <summary>Her sabit adımın sonunda tetiklenir (test ve hata ayıklama için).</summary>
    public event Action<long>? Stepped;

    public Ship Spawn(ShipDesign design, Vector2 position, float angle = 0f)
    {
        var ship = new Ship(_nextId++, design, Flight);
        ship.Teleport(position, angle);
        _ships.Add(ship);
        return ship;
    }

    public bool Remove(Ship ship) => _ships.Remove(ship);

    /// <summary>Gerçek kare süresiyle çağrılır; gereken sayıda sabit adım koşar.</summary>
    public int Update(double realDeltaSeconds)
    {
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
        foreach (var s in _ships) FlightModel.Step(s, Flight, dt);
        Stepped?.Invoke(tick);
    }
}
