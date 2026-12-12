using System.Numerics;
using Uzay.Sim.Combat;
using Uzay.Sim.Flight;
using Uzay.Sim.World;

namespace Uzay.Sim.AI;

/// <summary>Filo görevi (karar 323 MVP: kaz, koru, saldır).</summary>
public enum FleetOrder { Escort, Mine, Attack }

/// <summary>Risk politikası: temkinli yalnız yakına gelen düşmana karşılık verir, cesur arar.</summary>
public enum FleetRisk { Cautious, Bold }

/// <summary>Filo gemisinin anlık durumu (kayda girmez).</summary>
public enum FleetState { Working, ToStation, Retreating }

/// <summary>
/// Otomatik filo pilotu (karar 14, 21, 345): görev + iki politika (risk, geri çekilme eşiği).
/// Eskort oyuncunun arkasında düzen tutar ve yakına gelen düşmana saldırır. Madenci en yakın asteroidi kazar,
/// ambar dolunca malı alan en yakın istasyona satar (kredi oyuncuya). Saldırı sistemdeki düşmanları avlar.
/// Can eşiğin altına düşerse en yakın istasyona kaçar, varınca kendini onarır (kredi yeterse) ve göreve döner.
/// </summary>
public static class FleetAi
{
    public const float CautiousRange = 40f;
    public const float BoldRange = 110f;
    public const float AttackRange = 2000f;

    public static void Think(Ship ship, Simulation sim)
    {
        ref var c = ref ship.Control;
        c.Mine = false;
        c.Fire = false;
        var player = sim.PlayerShip;

        // geri çekilme (karar 316-317 basit hali, eşik politikası karar 345)
        if (ship.RetreatAt > 0 && ship.HullHp < ship.HullMax * ship.RetreatAt) ship.FleetState = FleetState.Retreating;
        // mermili gemi mermisi bitince ikmale döner (GDD: filolar kendiliğinden ikmale döner)
        if (ship.AmmoMax > 0 && ship.Ammo <= 0 && ship.MaxWeaponRange > 0 && !ship.HasEnergyWeapon) ship.FleetState = FleetState.Retreating;
        if (ship.FleetState == FleetState.Retreating)
        {
            var st = sim.NearestStation(ship.Position);
            if (st is null) { ship.FleetState = FleetState.Working; return; }
            if (Arrive(ship, st.Position, sim.Economy.DockSpeed * 0.6f, fast: true) && sim.DockedStation(ship) == st)
            {
                Repair.Apply(sim, ship, st);
                Resupply.Apply(sim, ship, st);
                bool fixedUp = ship.HullHp >= ship.HullMax * 0.99f || Repair.Cost(ship) > sim.Credits;
                bool stocked = ship.Ammo > 0 || ship.AmmoMax == 0 || ship.HasEnergyWeapon || sim.Credits < Resupply.PricePerRound;
                if (fixedUp && stocked && !ship.HoldAtStation) ship.FleetState = FleetState.Working;
            }
            return;
        }

        float engage = ship.Risk == FleetRisk.Bold ? BoldRange : CautiousRange;
        if (ship.Order == FleetOrder.Attack) engage = AttackRange;
        bool armed = ship.MaxWeaponRange > 0;
        var threat = armed ? CombatModel.FindNearestHostile(ship, sim, engage) : null;
        // eskort: oyuncuya yaklaşan düşmana da karşılık verir
        if (armed && threat is null && ship.Order == FleetOrder.Escort && player is not null)
            threat = CombatModel.FindNearestHostile(player, sim, engage);

        if (ship.Order == FleetOrder.Mine)
        {
            var danger = CombatModel.FindNearestHostile(ship, sim, CautiousRange);
            if (danger is not null && (!armed || ship.Risk == FleetRisk.Cautious))
            {
                // madenci savaşmaz: istasyona kaç
                var st = sim.NearestStation(ship.Position);
                if (st is not null) Arrive(ship, st.Position, 0, fast: true);
                c.Fire = armed;
                return;
            }
            if (danger is not null) { Fight(ship, danger); return; }
            MineStep(ship, sim);
            return;
        }

        if (threat is not null) { Fight(ship, threat); return; }
        c.TargetId = null;
        if (player is null) { Stop(ship); return; }
        // düzen: oyuncunun arkasında, sıraya göre yana açılır
        int slot = ship.FleetSlot;
        var back = player.Velocity.Length() > 1f ? -Vector2.Normalize(player.Velocity) : -new Vector2(MathF.Cos(player.Angle), MathF.Sin(player.Angle));
        var side = new Vector2(-back.Y, back.X);
        float spread = (slot % 2 == 0 ? 1 : -1) * (1 + slot / 2) * 7f;
        var spot = player.Position + back * (10f + player.Design.Radius + (slot / 2) * 4f) + side * spread;
        FollowPoint(ship, spot, player.Velocity);
    }

    private static void MineStep(Ship ship, Simulation sim)
    {
        ref var c = ref ship.Control;
        if (ship.FleetState == FleetState.ToStation || ship.CargoFree < 0.5f || ship.CargoUsed >= ship.CargoCapacity * ship.SellAt - 0.01f)
        {
            ship.FleetState = FleetState.ToStation;
            if (ship.CargoUsed < 0.01f) { ship.FleetState = FleetState.Working; return; }
            // malı alan en yakın istasyon
            var st = sim.Stations
                .Where(s => ship.Cargo.Keys.Any(g => s.Entry(g) is not null))
                .OrderBy(s => Vector2.DistanceSquared(s.Position, ship.Position)).FirstOrDefault();
            if (st is null || Law.Refused(sim)) { Stop(ship); return; } // aranırken satamaz: bekler
            if (Arrive(ship, st.Position, sim.Economy.DockSpeed * 0.6f) && sim.DockedStation(ship) == st)
            {
                float before = sim.Credits;
                foreach (var (g, v) in ship.Cargo.ToList())
                    if (st.Entry(g) is not null && (int)v > 0) Economy.Sell(sim, ship, st, g, (int)v);
                foreach (var (g, v) in ship.Cargo.ToList()) ship.AddCargo(g, -v); // küsurat ve alınmayan mal
                sim.FleetIncome += sim.Credits - before;
                ship.FleetState = FleetState.Working;
            }
            return;
        }
        var rock = sim.Asteroids.Where(a => a.Amount > 0)
            .OrderBy(a => Vector2.DistanceSquared(a.Position, ship.Position)).FirstOrDefault();
        if (rock is null) { Stop(ship); return; }
        float range = ship.MiningRange;
        if (range <= 0) { Stop(ship); return; }
        var to = rock.Position - ship.Position;
        float d = to.Length() - rock.Radius;
        if (d > range * 0.7f) { Arrive(ship, rock.Position - Vector2.Normalize(to) * (rock.Radius + range * 0.5f), 0); return; }
        Stop(ship);
        c.TargetAngle = MathF.Atan2(to.Y, to.X);
        c.Mine = true;
    }

    /// <summary>Korsan pilotuyla aynı savaş davranışı: tercih edilen mesafede dön, hizalanınca ateş.</summary>
    private static void Fight(Ship ship, Ship target)
    {
        ref var c = ref ship.Control;
        c.TargetId = target.Id;
        var toTarget = target.Position - ship.Position;
        float dist = toTarget.Length();
        float range = ship.MaxWeaponRange > 0 ? ship.MaxWeaponRange : 30f;
        float preferred = range * 0.6f;
        float aim = CombatModel.LeadAngle(ship.Position, ship.Velocity, target, ship.MainProjectileSpeed);
        c.TargetAngle = aim;
        c.Thrust = dist > preferred + 4 ? 1f : dist < preferred - 4 ? -0.6f : 0f;
        c.Strafe = (ship.Id % 2 == 0 ? 1f : -1f) * 0.6f;
        float err = MathF.Abs(Angles.Delta(ship.Angle, aim));
        c.Fire = dist < range * 0.95f && err < 0.3f;
    }

    private static void Stop(Ship ship)
    {
        ref var c = ref ship.Control;
        c.Strafe = 0;
        var v = ship.Velocity;
        if (v.Length() < 0.5f) { c.Thrust = 0; return; }
        float ang = MathF.Atan2(-v.Y, -v.X);
        c.TargetAngle = ang;
        c.Thrust = MathF.Cos(Angles.Delta(ship.Angle, ang)) > 0.85f ? 0.6f : 0f;
    }

    /// <summary>Hedef noktaya varış: yaklaştıkça yavaşlar. Döner: hedefe vardı mı.</summary>
    private static bool Arrive(Ship ship, Vector2 target, float arriveSpeed, bool fast = false)
    {
        var to = target - ship.Position;
        float d = to.Length();
        float top = ship.Performance.TopSpeed * (fast ? 1f : 0.7f);
        float want = MathF.Min(top, MathF.Max(arriveSpeed, d * 0.4f));
        if (d < 2f) want = 0;
        var desired = d > 0.01f ? to / d * want : Vector2.Zero;
        Steer(ship, desired);
        return d < 6f && ship.Velocity.Length() <= MathF.Max(arriveSpeed, 0.5f) + 0.5f;
    }

    private static void FollowPoint(Ship ship, Vector2 spot, Vector2 baseVel)
    {
        var to = spot - ship.Position;
        float d = to.Length();
        float top = ship.Performance.TopSpeed;
        var desired = baseVel + (d > 0.01f ? to / d * MathF.Min(top, d * 0.5f) : Vector2.Zero);
        if (desired.Length() > top) desired = Vector2.Normalize(desired) * top;
        Steer(ship, desired);
    }

    private static void Steer(Ship ship, Vector2 desiredVel)
    {
        ref var c = ref ship.Control;
        var err = desiredVel - ship.Velocity;
        c.Strafe = 0;
        if (err.Length() < 0.5f)
        {
            c.Thrust = 0;
            if (desiredVel.Length() > 0.5f) c.TargetAngle = MathF.Atan2(desiredVel.Y, desiredVel.X);
            return;
        }
        float ang = MathF.Atan2(err.Y, err.X);
        c.TargetAngle = ang;
        float cos = MathF.Cos(Angles.Delta(ship.Angle, ang));
        c.Thrust = cos > 0.85f ? Math.Clamp(err.Length() / 4f, 0.2f, 1f) : 0f;
    }
}
