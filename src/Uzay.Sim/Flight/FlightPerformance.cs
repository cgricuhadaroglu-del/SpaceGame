using Uzay.Sim.Ships;

namespace Uzay.Sim.Flight;

/// <summary>Gemi istatistiklerinden türeyen uçuş değerleri (editördeki canlı istatistik paneli de bunu gösterir).</summary>
public readonly record struct FlightPerformance(
    float ForwardAccel,
    float ManeuverAccel,
    float AngularAccel,
    float TopSpeed,
    float MaxTurnRate,
    /// <summary>Durağandan 180 derece dönme süresi (sn), yaklaşık.</summary>
    float HalfTurnSeconds)
{
    public static FlightPerformance From(ShipStats s, FlightSettings f)
    {
        float fwd = s.MainThrust / s.Mass;
        float man = s.ManeuverThrust / s.Mass;
        float ang = s.Inertia > 0 ? s.Torque / s.Inertia : 0;
        float top = f.LinearDamping > 0 ? MathF.Min(fwd / f.LinearDamping, f.MaxSpeed) : f.MaxSpeed;
        return new FlightPerformance(fwd, man, ang, top, f.MaxTurnRate, HalfTurnTime(MathF.PI, ang, f.MaxTurnRate));
    }

    private static float HalfTurnTime(float angle, float accel, float maxRate)
    {
        if (accel <= 0) return float.PositiveInfinity;
        // Hızlan - (gerekirse sabit hız) - yavaşla profili.
        float accelAngle = maxRate * maxRate / accel; // hızlanma + yavaşlamada geçen toplam açı
        if (accelAngle >= angle) return 2f * MathF.Sqrt(angle / accel);
        return 2f * maxRate / accel + (angle - accelAngle) / maxRate;
    }
}
