using System.Numerics;
using Uzay.Sim.Ships;

namespace Uzay.Sim.Flight;

/// <summary>
/// Dünyadaki bir gemi. Konum = kütle merkezi (dünya birimi). Açı 0 = +X yönü,
/// pozitif açı saat yönünde (Godot ekran koordinatlarıyla aynı, +Y aşağı).
/// </summary>
public sealed class Ship
{
    public Ship(int id, ShipDesign design, FlightSettings settings)
    {
        Id = id;
        Design = design;
        Performance = FlightPerformance.From(design.Stats, settings);
    }

    public int Id { get; }
    public ShipDesign Design { get; }
    public FlightPerformance Performance { get; }

    public Vector2 Position { get; set; }
    public Vector2 Velocity { get; set; }
    public float Angle { get; set; }
    public float AngularVelocity { get; set; }
    public ShipControl Control;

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
    }
}
