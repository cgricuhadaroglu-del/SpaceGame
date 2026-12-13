using System.Numerics;
using Uzay.Sim.Combat;
using Uzay.Sim.Flight;

namespace Uzay.Sim.AI;

public enum AiKind { None, Pirate, Trader, Nest, Wingman, Tower }

/// <summary>
/// Basit rol tabanlı korsan (karar 337'nin dilimdeki hali): hedefe yaklaş, tercih edilen mesafede
/// etrafında dön, burun hizalanınca ateş et. Gövde çok hasarlıysa uzaklaş.
/// </summary>
public static class PirateAi
{
    public static void Think(Ship ship, Simulation sim)
    {
        var target = CombatModel.FindNearestHostile(ship, sim, 120f);
        // toz bulutsusu: içindeki gemi yarı menzilden fark edilir (görev 46)
        if (target is not null && Vector2.Distance(target.Position, ship.Position) > 120f * World.Nebulae.DetectFactor(sim, target)) target = null;
        ref var c = ref ship.Control;
        if (target is null)
        {
            c.Thrust = 0; c.Strafe = 0; c.Fire = false; c.TargetAngle = null; c.TargetId = null;
            return;
        }

        c.TargetId = target.Id;
        var toTarget = target.Position - ship.Position;
        float dist = toTarget.Length();
        float range = ship.MaxWeaponRange > 0 ? ship.MaxWeaponRange : 30f;
        float preferred = range * 0.6f;
        float aim = CombatModel.LeadAngle(ship.Position, ship.Velocity, target, ship.MainProjectileSpeed);

        bool fleeing = ship.HullHp < ship.HullMax * 0.2f;
        if (fleeing)
        {
            c.TargetAngle = MathF.Atan2(-toTarget.Y, -toTarget.X);
            c.Thrust = 1; c.Strafe = 0; c.Fire = false;
            return;
        }

        c.TargetAngle = aim;
        c.Thrust = dist > preferred + 4 ? 1f : dist < preferred - 4 ? -0.6f : 0f;
        // Id'ye göre sabit yönde çember çiz (deterministik)
        c.Strafe = (ship.Id % 2 == 0 ? 1f : -1f) * 0.6f;
        float err = MathF.Abs(Angles.Delta(ship.Angle, aim));
        c.Fire = dist < range * 0.95f && err < 0.25f;
    }
}
