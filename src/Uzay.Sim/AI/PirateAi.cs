using System.Numerics;
using Uzay.Sim.Combat;
using Uzay.Sim.Flight;

namespace Uzay.Sim.AI;

public enum AiKind { None, Pirate, Trader, Nest, Wingman, Tower, Patrol, Drone }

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
        sim.Grid.Query(ship.Position, FocusRange, cand, ship.Faction);
        foreach (var o in cand)
        {
            if (o == ship || o.Destroyed || o.Disabled || o.Faction == ship.Faction) continue;
            if (Vector2.DistanceSquared(o.Position, ship.Position) > FocusRange * FocusRange) continue;
            float f = o.HullHp / MathF.Max(1f, o.HullMax);
            if (f < bestFrac - 0.05f) { bestFrac = f; best = o; }
        }
        return best;
    }

    private static Ship? LeaderOf(Ship ship, IReadOnlyList<Ship> ships)
    {
        if (ship.Band == 0 || ship.Leader) return null;
        for (int i = 0; i < ships.Count; i++)
        {
            var candidate = ships[i];
            if (candidate.Faction == ship.Faction && candidate.Band == ship.Band && candidate.Leader && !candidate.Routed && !candidate.Destroyed && !candidate.Disabled)
                return candidate;
        }
        return null;
    }

    private static Ship? NearestMate(Ship ship, IReadOnlyList<Ship> ships)
    {
        Ship? mate = null;
        float distance = 0;
        for (int i = 0; i < ships.Count; i++)
        {
            var o = ships[i];
            if (o == ship || o.Faction != ship.Faction || o.Ai != AiKind.Pirate || o.Destroyed || o.Disabled ||
                o.Routed || o.Intent is World.Intent.Withdraw or World.Intent.Flee || !(o.HullHp >= o.HullMax * 0.4f)) continue;
            float d = Vector2.DistanceSquared(o.Position, ship.Position);
            // Match stable OrderBy: keep the first ship at the same distance.
            if (mate == null || d.CompareTo(distance) < 0) { mate = o; distance = d; }
        }
        return mate;
    }

    public static void Think(Ship ship, Simulation sim)
    {
        // akın lideri hedef gösterir (görev 145): akın aynı hedefe yüklenir
        Ship? lead = LeaderOf(ship, sim.Ships);
        var leadTarget = lead?.Control.TargetId is int lt && sim.FindShip(lt) is { Destroyed: false, Disabled: false } ltg && ltg.Faction != ship.Faction && Vector2.Distance(ltg.Position, ship.Position) < 160f ? ltg : null;
        var target = leadTarget ?? FocusTarget(ship, sim) ?? CombatModel.FindNearestHostile(ship, sim, 120f);
        // toz bulutsusu: içindeki gemi yarı menzilden fark edilir (görev 46)
        if (target is not null && Vector2.Distance(target.Position, ship.Position) > 120f * World.Nebulae.DetectFactor(sim, target) * World.Celestials.DetectFactor(sim, target)) target = null;
        ref var c = ref ship.Control;
        if (target is null)
        {
            if (World.Camps.Idle(ship, sim)) return;
            if (World.BigBattle.Advance(ship, sim)) return; // armada yerinde beklemez
            c.Thrust = 0; c.Strafe = 0; c.Fire = false; c.TargetAngle = null; c.TargetId = null;
            return;
        }

        target = FleetTactics.Coordinate(ship,target,sim,out bool formed,obeyLeader: leadTarget != null);
        var role = RoleOf(ship);
        c.TargetId = target.Id;
        var toTarget = target.Position - ship.Position;
        float dist = toTarget.Length();
        float range = ship.MaxWeaponRange > 0 ? ship.MaxWeaponRange : 30f;
        float preferred = role switch { PirateRole.Brawler => range * 0.4f, PirateRole.Sniper => range * 0.85f, _ => range * 0.6f };
        float aim = CombatModel.LeadAngle(ship.Position, ship.Velocity, target, ship.MainProjectileSpeed);

        if (ship.Intent is World.Intent.Hold or World.Intent.Withdraw && World.Tactics.Think(ship, sim, target, dist, range, aim)) return;

        float fleeAt = role switch { PirateRole.Brawler => 0.1f, PirateRole.Sniper => 0.3f, _ => 0.2f };
        if (!formed && ship.HullHp < ship.HullMax * fleeAt && !ship.Regrouped && ship.Style != "orgu" && ship.Style != "kul")
        {
            // yeniden toplanma (görev 145): kaçmayan en yakın dosta git; yanına varınca savaşa döner
            var mate = NearestMate(ship, sim.Ships);
            if (mate is not null && Vector2.Distance(mate.Position, ship.Position) < 300f)
            {
                var toMate = mate.Position - ship.Position;
                if (toMate.Length() < 20f + mate.Design.Radius) { ship.Regrouped = true; }
                else
                {
                    c.TargetAngle = MathF.Atan2(toMate.Y, toMate.X);
                    c.Thrust = 1; c.Strafe = 0; c.Fire = false;
                    return;
                }
            }
            else
            {
                c.TargetAngle = MathF.Atan2(-toTarget.Y, -toTarget.X);
                c.Thrust = 1; c.Strafe = 0; c.Fire = false;
                return;
            }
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
        if (formed) FleetTactics.Steer(ship, target, sim);
    }
}
