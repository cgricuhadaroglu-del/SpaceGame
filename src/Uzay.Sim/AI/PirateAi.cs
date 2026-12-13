using System.Numerics;
using Uzay.Sim.Combat;
using Uzay.Sim.Flight;

namespace Uzay.Sim.AI;

public enum AiKind { None, Pirate, Trader, Nest, Wingman, Tower, Patrol }

/// <summary>Korsan rolü (karar 337: rol tabanlı akıllı YZ, türe özgü taktik yok). Tasarımdan türetilir.</summary>
public enum PirateRole { Flanker, Brawler, Sniper }

/// <summary>
/// Rol tabanlı korsan (görev 73). Kuşatıcı: orta mesafede hızlı çember. Dalıcı (ağır gövde ya da kısa menzil):
/// yakına girer, çember çizmez, en son kaçar. Nişancı (uzun menzil): menzilin ucunda durur, yaklaşılınca geri çekilir,
/// erken kaçar. Hepsi: menzildeki en hasarlı düşmana odaklanır (odak ateşi), yoksa en yakına.
/// </summary>
public static class PirateAi
{
    public const float SniperRange = 60f;
    public const float BrawlerHull = 150f;
    public const float FocusRange = 70f;

    public static PirateRole RoleOf(Ship ship) => ship.AiRole ?? (
        ship.MaxWeaponRange >= SniperRange ? PirateRole.Sniper
        : ship.HullMax >= BrawlerHull || (ship.MaxWeaponRange > 0 && ship.MaxWeaponRange < 30f) ? PirateRole.Brawler
        : PirateRole.Flanker);

    /// <summary>Menzildeki (FocusRange) en düşük gövde oranlı düşman; yoksa null.</summary>
    public static Ship? FocusTarget(Ship ship, Simulation sim)
    {
        Ship? best = null; float bestFrac = 2f;
        var cand = sim.QueryBuffer; cand.Clear();
        sim.Grid.Query(ship.Position, FocusRange, cand);
        foreach (var o in cand)
        {
            if (o == ship || o.Destroyed || o.Disabled || o.Faction == ship.Faction) continue;
            if (Vector2.DistanceSquared(o.Position, ship.Position) > FocusRange * FocusRange) continue;
            float f = o.HullHp / MathF.Max(1f, o.HullMax);
            if (f < bestFrac - 0.05f) { bestFrac = f; best = o; }
        }
        return best;
    }

    public static void Think(Ship ship, Simulation sim)
    {
        var target = FocusTarget(ship, sim) ?? CombatModel.FindNearestHostile(ship, sim, 120f);
        // toz bulutsusu: içindeki gemi yarı menzilden fark edilir (görev 46)
        if (target is not null && Vector2.Distance(target.Position, ship.Position) > 120f * World.Nebulae.DetectFactor(sim, target)) target = null;
        ref var c = ref ship.Control;
        if (target is null)
        {
            c.Thrust = 0; c.Strafe = 0; c.Fire = false; c.TargetAngle = null; c.TargetId = null;
            return;
        }

        var role = RoleOf(ship);
        c.TargetId = target.Id;
        var toTarget = target.Position - ship.Position;
        float dist = toTarget.Length();
        float range = ship.MaxWeaponRange > 0 ? ship.MaxWeaponRange : 30f;
        float preferred = role switch { PirateRole.Brawler => range * 0.4f, PirateRole.Sniper => range * 0.85f, _ => range * 0.6f };
        float aim = CombatModel.LeadAngle(ship.Position, ship.Velocity, target, ship.MainProjectileSpeed);

        float fleeAt = role switch { PirateRole.Brawler => 0.1f, PirateRole.Sniper => 0.3f, _ => 0.2f };
        if (ship.HullHp < ship.HullMax * fleeAt)
        {
            c.TargetAngle = MathF.Atan2(-toTarget.Y, -toTarget.X);
            c.Thrust = 1; c.Strafe = 0; c.Fire = false;
            return;
        }

        c.TargetAngle = aim;
        float side = ship.Id % 2 == 0 ? 1f : -1f;
        switch (role)
        {
            case PirateRole.Sniper:
                c.Thrust = dist > preferred + 4 ? 1f : dist < range * 0.6f ? -1f : 0f;
                c.Strafe = side * 0.3f;
                break;
            case PirateRole.Brawler:
                c.Thrust = dist > preferred + 2 ? 1f : dist < preferred - 4 ? -0.4f : 0f;
                c.Strafe = 0f;
                break;
            default:
                c.Thrust = dist > preferred + 4 ? 1f : dist < preferred - 4 ? -0.6f : 0f;
                c.Strafe = side;
                break;
        }
        float err = MathF.Abs(Angles.Delta(ship.Angle, aim));
        c.Fire = dist < range * 0.95f && err < 0.25f;
    }
}
