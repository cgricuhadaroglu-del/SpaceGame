using System.Numerics;
using Uzay.Sim.Combat;
using Uzay.Sim.Flight;

namespace Uzay.Sim.AI;

/// <summary>NPC tüccarın görevi: bir istasyona mal götür ya da kapıdan çık (karar 313).</summary>
public sealed class TradeRun
{
    public Vector2 Destination { get; init; }
    /// <summary>Hedef istasyon (null = kapıya gidiyor).</summary>
    public string? Station { get; init; }
    /// <summary>Hedef kapı kimliği (null = istasyona gidiyor).</summary>
    public string? Gate { get; init; }
    public string? Good { get; init; }
    public float Amount { get; init; }
}

/// <summary>
/// Tüccar pilotu: hedefe hız sınırıyla uçar, yaklaşınca yavaşlar. Yakında düşman varsa
/// tam gazla kaçar (savaşmaz). Silahı varsa yalnız kendini korurken ateş eder (otomatik nişan).
/// </summary>
public static class TraderAi
{
    public const float CruiseFactor = 0.6f;
    public const float FleeRange = 40f;

    public static void Think(Ship ship, Simulation sim)
    {
        if (ship.Trade is not { } run) return;
        ref var c = ref ship.Control;
        var threat = CombatModel.FindNearestHostile(ship, sim, FleeRange);
        float top = ship.Performance.TopSpeed;
        var to = run.Destination - ship.Position;
        float d = to.Length();
        float want = threat is not null ? top : MathF.Min(top * CruiseFactor, d * 0.45f);
        var desired = d > 0.01f ? to / d * want : Vector2.Zero;
        var err = desired - ship.Velocity;
        c.Strafe = 0;
        c.Fire = threat is not null;
        if (err.Length() < 0.6f) { c.Thrust = 0; return; }
        float ang = MathF.Atan2(err.Y, err.X);
        c.TargetAngle = ang;
        float cos = MathF.Cos(Angles.Delta(ship.Angle, ang));
        c.Thrust = cos > 0.85f ? Math.Clamp(err.Length() / 4f, 0.2f, 1f) : 0f;
    }
}
