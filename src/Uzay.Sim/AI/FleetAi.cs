using System.Numerics;
using Uzay.Sim.Combat;
using Uzay.Sim.Flight;
using Uzay.Sim.World;

namespace Uzay.Sim.AI;

/// <summary>Filo görevi (karar 323: kaz, eşlik, saldır; 6. tur: istasyonu koru, ticaret rotası, keşif).</summary>
public enum FleetOrder { Escort, Mine, Attack, Guard, Trade, Scout, Move, GateRetreat, Salvage, Protect }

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
        c.TargetId = null;
        var player = sim.PlayerShip;

        // kapıdan kaçış (görev 126): her şeyden önce
        if (ship.Order == FleetOrder.GateRetreat)
        {
            var gate = sim.CurrentSystem.Gates.OrderBy(g => Vector2.DistanceSquared(g.Position, ship.Position)).FirstOrDefault();
            if (gate is null) ship.Order = FleetOrder.Escort;
            else { Arrive(ship, gate.Position, 0, fast: true); return; }
        }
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

        if (ship.Order == FleetOrder.Scout) { ScoutStep(ship, sim); return; }

        // Çağrı süresince yakın tehdit ve odak ateşi eskortu dizilişten koparmasın.
        if (sim.Mech.RallyTimer > 0 && ship.Order == FleetOrder.Escort &&
            player is { Destroyed: false, Disabled: false })
        {
            FollowPoint(ship, FormationSpot(sim, player, ship.FleetSlot), player.Velocity);
            return;
        }

        // odak ateşi (görev 95): oyuncunun hedefine hepsi birden
        bool armedF = ship.MaxWeaponRange > 0;
        if (armedF && sim.Mech.FocusFire && ship.Order != FleetOrder.Mine && ship.Order != FleetOrder.Trade && player is not null
            && (player.Control.TargetId ?? player.CurrentTargetId) is int fid && sim.FindShip(fid) is { Destroyed: false, Disabled: false } focus
            && focus.Faction != ship.Faction && Vector2.Distance(focus.Position, ship.Position) < AttackRange)
        { Fight(ship, focus); return; }

        // grup emirleri (görev 124): belirli hedefe saldır, noktaya git (orada yakına gelenle savaşır)
        if (ship.Order == FleetOrder.Attack && ship.OrderTarget != 0)
        {
            if (armedF && sim.FindShip(ship.OrderTarget) is { Destroyed: false, Disabled: false, Surrendered: false } ot && ot.Faction != ship.Faction) { Fight(ship, ot); return; }
            ship.OrderTarget = 0; ship.Order = FleetOrder.Move; ship.MoveTarget = ship.Position;
        }
        if (ship.Order == FleetOrder.Move)
        {
            var near = armedF ? CombatModel.FindNearestHostile(ship, sim, CautiousRange) : null;
            if (near is not null) { Fight(ship, near); return; }
            c.TargetId = null;
            Arrive(ship, ship.MoveTarget, 0);
            return;
        }
        if (ship.Order == FleetOrder.Trade) { TradeStep(ship, sim); return; }
        if (ship.Order == FleetOrder.Salvage) { SalvageStep(ship, sim); return; }
        if (ship.Order == FleetOrder.Guard) { GuardStep(ship, sim); return; }
        if (ship.Order == FleetOrder.Protect) { World.Protect.Think(ship, sim); return; }

        float engage = ship.Risk == FleetRisk.Bold ? BoldRange : CautiousRange;
        if (ship.Order == FleetOrder.Attack) engage = AttackRange;
        bool armed = ship.MaxWeaponRange > 0;
        var threat = armed ? TargetPicker.Pick(ship, sim, engage) : null; // rol bazlı (görev 154)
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
        FollowPoint(ship, FormationSpot(sim, player, ship.FleetSlot), player.Velocity);
    }

    /// <summary>
    /// Diziliş (görev 100): 0 kama (arkada V), 1 sıra (arkada yan yana tek çizgi), 2 halka (oyuncunun çevresinde), 3 kol, 4 yayılma.
    /// </summary>
    public static Vector2 FormationSpot(Simulation sim, Ship player, int slot)
    {
        var back = player.Velocity.Length() > 1f ? -Vector2.Normalize(player.Velocity) : -new Vector2(MathF.Cos(player.Angle), MathF.Sin(player.Angle));
        var side = new Vector2(-back.Y, back.X);
        // aralık en büyük filo gemisinin yarıçapından (docs/gemi-olcegi.md kural 3): zırhlı filoda dizi açılır
        float unit = Fleet.Spacing(sim);
        float baseD = 3f + unit + player.Design.Radius;
        switch (sim.Mech.Formation)
        {
            case 1:
            {
                float off = (slot % 2 == 0 ? 1 : -1) * ((slot + 1) / 2) * unit * 1.3f;
                return player.Position + back * baseD + side * off;
            }
            case 2:
            {
                int n = Math.Max(1, Fleet.Count(sim));
                float a = MathF.Tau * slot / Math.Max(n, 3) + MathF.Atan2(back.Y, back.X);
                return player.Position + new Vector2(MathF.Cos(a), MathF.Sin(a)) * (baseD + 4f + unit * n / 8f);
            }
            case 3:
            {
                // kol (görev 227): arka arkaya tek sıra, dar geçit ve kapı için
                return player.Position + back * (baseD + slot * unit * 1.2f);
            }
            case 5:
            {
                // ön hat (görev 341): oyuncunun önünde yan yana duvar
                float off = (slot % 2 == 0 ? 1 : -1) * ((slot + 1) / 2) * unit * 1.4f;
                return player.Position - back * (baseD + 6f + (slot / 8) * unit * 1.6f) + side * off;
            }
            case 4:
            {
                // yayılma (görev 227): geniş ızgara, patlama hasarı azalır
                int row = slot / 4, col = slot % 4;
                float off = (col - 1.5f) * unit * 2.6f;
                return player.Position + back * (baseD + row * unit * 2.4f) + side * off;
            }
            default:
            {
                float spread = (slot % 2 == 0 ? 1 : -1) * (1 + slot / 2) * unit;
                return player.Position + back * (baseD + (slot / 2) * unit * 0.6f) + side * spread;
            }
        }
    }

    public const float GuardRange = 110f;

    /// <summary>Cumhuriyet devriyesi (görev 97): 400 birim içindeki en yakın korsana saldırır, yoksa oyuncunun yakınında süzülür.</summary>
    public static void PatrolThink(Ship ship, Simulation sim)
    {
        var threat = CombatModel.FindNearestHostile(ship, sim, 400f);
        if (threat is not null)
        {
            bool formed = false;
            if (sim.Mech.Big != null) threat = FleetTactics.Coordinate(ship,threat,sim,out formed);
            Fight(ship,threat);
            if (formed) FleetTactics.Steer(ship,threat,sim);
            return;
        }
        ship.Control.TargetId = null;
        ship.Control.Fire = false;
        if (sim.PlayerShip is { } p && Vector2.Distance(p.Position, ship.Position) > 40f) Arrive(ship, p.Position + new Vector2(25, 15 * (ship.Id % 3 - 1)), 0);
        else Stop(ship);
    }

    /// <summary>İstasyonu koru (görev 102): istasyonun 110 birim çevresindeki düşmana saldırır, yoksa yanında bekler.</summary>
    private static void GuardStep(Ship ship, Simulation sim)
    {
        var st = ship.GuardStation is { } gid ? sim.FindStation(gid) : null;
        st ??= sim.NearestStation(ship.Position);
        if (st is null) { Stop(ship); return; }
        ship.GuardStation = st.Id;
        if (ship.MaxWeaponRange > 0)
        {
            var threat = CombatModel.FindNearestHostile(ship, sim, GuardRange * 1.5f);
            if (threat is not null && Vector2.Distance(threat.Position, st.Position) < GuardRange) { Fight(ship, threat); return; }
        }
        ship.Control.TargetId = null;
        float a = MathF.Tau * ship.FleetSlot / 6f;
        var spot = st.Position + new Vector2(MathF.Cos(a), MathF.Sin(a)) * (st.Def.Radius + 10f);
        if (Vector2.Distance(spot, ship.Position) > 3f) Arrive(ship, spot, 0); else Stop(ship);
    }

    /// <summary>
    /// Ticaret rotası (görev 101): sistemdeki istasyonlar arasında en kârlı malı alır, satar. Alış oyuncunun kredisiyle
    /// (kredinin en çok %40'ı), kâr filo gelirine yazılır. Kârlı rota yoksa ya da aranıyorsa istasyonda bekler.
    /// </summary>
    private static void TradeStep(Ship ship, Simulation sim)
    {
        if (ship.CargoCapacity <= 0 || Law.Refused(sim)) { Stop(ship); return; }
        if (ship.CargoUsed > 0.5f && ship.Trade is { Station: { } sellId, Good: { } good })
        {
            var sell = sim.FindStation(sellId);
            if (sell is null) { ship.Trade = null; return; }
            if (Arrive(ship, sell.Position, sim.Economy.DockSpeed * 0.6f) && sim.DockedStation(ship) == sell)
            {
                float before = sim.Credits;
                int n = (int)ship.CargoOf(good);
                if (n > 0) Economy.Sell(sim, ship, sell, good, n);
                foreach (var (g, v) in ship.Cargo.ToList()) ship.AddCargo(g, -v);
                sim.FleetIncome += sim.Credits - before - ship.Trade.Amount;
                Career.Add(sim, "fleet_trades");
                ship.Trade = null;
            }
            return;
        }
        if (ship.CargoUsed > 0.5f) foreach (var (g, v) in ship.Cargo.ToList()) ship.AddCargo(g, -v);
        var plan = BestRoute(sim, ship);
        if (plan is null)
        {
            var home = sim.NearestStation(ship.Position);
            if (home is not null) Arrive(ship, home.Position, 0); else Stop(ship);
            return;
        }
        var (buy, sellSt, gd, amount) = plan.Value;
        if (Arrive(ship, buy.Position, sim.Economy.DockSpeed * 0.6f) && sim.DockedStation(ship) == buy)
        {
            float before = sim.Credits;
            if (Economy.Buy(sim, ship, buy, gd, amount) == TradeResult.Ok)
                ship.Trade = new TradeRun { Destination = sellSt.Position, Station = sellSt.Id, Good = gd, Amount = before - sim.Credits };
        }
    }

    /// <summary>En kârlı alış-satış çifti: (alış istasyonu, satış istasyonu, mal, miktar). Birim kâr en az %8.</summary>
    public static (Station buy, Station sell, string good, int amount)? BestRoute(Simulation sim, Ship ship)
    {
        float budget = sim.Credits * 0.4f;
        (Station, Station, string, int)? best = null;
        float bestProfit = 0;
        foreach (var a in sim.Stations)
            foreach (var m in a.Market)
            {
                if (m.Stock < 3) continue;
                float bp = Economy.BuyPrice(sim, a, m.Good);
                if (bp <= 0 || float.IsInfinity(bp)) continue;
                foreach (var b in sim.Stations)
                {
                    if (b == a || b.Entry(m.Good) is null) continue;
                    float sp = Economy.SellPrice(sim, b, m.Good);
                    if (sp < bp * 1.08f) continue;
                    int n = (int)MathF.Min(MathF.Min(ship.CargoFree, m.Stock - 1), budget / bp);
                    if (n < 1) continue;
                    float profit = (sp - bp) * n;
                    if (profit > bestProfit) { bestProfit = profit; best = (a, b, m.Good, n); }
                }
            }
        return best;
    }

    /// <summary>Keşif (görev 104): gemi seçilen kapıya uçar, kapıda sistemden çıkar (World.Scouting sürdürür).</summary>
    private static void ScoutStep(Ship ship, Simulation sim)
    {
        var gate = sim.CurrentSystem.Gates.FirstOrDefault(g => g.Id == ship.ScoutGate);
        if (gate is null) { ship.Order = FleetOrder.Escort; return; }
        Arrive(ship, gate.Position, 3f, fast: true);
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

    /// <summary>Enkaz toplama (görev 148): tehlikede istasyona kaçar; dolunca ya da enkaz bitince malı satar.</summary>
    private static void SalvageStep(Ship ship, Simulation sim)
    {
        var danger = CombatModel.FindNearestHostile(ship, sim, CautiousRange);
        if (danger is not null)
        {
            if (ship.MaxWeaponRange > 0 && ship.Risk == FleetRisk.Bold) { Fight(ship, danger); return; }
            var st = sim.NearestStation(ship.Position);
            if (st is not null) Arrive(ship, st.Position, 0, fast: true);
            return;
        }
        if (ship.FleetState != FleetState.ToStation && ship.CargoFree >= 0.5f)
        {
            var w = SalvageOrder.Collect(sim, ship);
            if (w is not null) { Arrive(ship, w.Position, 0); return; }
        }
        if (ship.CargoUsed < 0.01f) { ship.FleetState = FleetState.Working; Stop(ship); return; }
        ship.FleetState = FleetState.ToStation;
        MineStep(ship, sim); // satış yolu madenciyle aynı
    }

    /// <summary>Korsan pilotuyla aynı savaş davranışı: tercih edilen mesafede dön, hizalanınca ateş.</summary>
    internal static void Fight(Ship ship, Ship target)
    {
        ref var c = ref ship.Control;
        c.TargetId = target.Id;
        var toTarget = target.Position - ship.Position;
        float dist = toTarget.Length();
        float range = ship.MaxWeaponRange > 0 ? ship.MaxWeaponRange : 30f;
        var st = World.CombatStance.Apply(ship, range); // tasarıma kayıtlı duruş (tur 34)
        float preferred = st.Preferred;
        float aim = CombatModel.LeadAngle(ship.Position, ship.Velocity, target, ship.MainProjectileSpeed);
        float face = aim + st.AngleOffset;
        c.TargetAngle = face;
        if (st.AngleOffset == 0f)
            c.Thrust = dist > preferred + 4 ? 1f : dist < preferred - 4 ? -0.6f : 0f;
        else
        {
            // borda/kıç: gövde hedefe bakmıyor; mesafeyi hız vektörünün hedefe izdüşümüyle ayarla
            var dirT = toTarget / MathF.Max(dist, 0.01f);
            float fwdDot = MathF.Cos(ship.Angle) * dirT.X + MathF.Sin(ship.Angle) * dirT.Y;
            float want = dist > preferred + 4 ? 1f : dist < preferred - 4 ? -1f : 0f;
            c.Thrust = MathF.Abs(fwdDot) > 0.3f ? Math.Clamp(want * MathF.Sign(fwdDot), -0.6f, 1f) : 0f;
            c.Strafe = MathF.Abs(fwdDot) <= 0.3f && want != 0 ? want * -MathF.Sign(MathF.Cos(ship.Angle) * dirT.Y - MathF.Sin(ship.Angle) * dirT.X) : 0f;
        }
        if (st.AngleOffset == 0f || st.Strafe != 0f) c.Strafe = st.AngleOffset == 0f ? st.Strafe : c.Strafe;
        float err = MathF.Abs(Angles.Delta(ship.Angle, face));
        c.Fire = dist < range * 0.95f && (st.AnyAngleFire || err < 0.3f);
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

    internal static void FollowPoint(Ship ship, Vector2 spot, Vector2 baseVel)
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
