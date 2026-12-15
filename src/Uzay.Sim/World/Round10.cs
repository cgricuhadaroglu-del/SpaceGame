using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;

namespace Uzay.Sim.World;

/// <summary>Ara noktalar (görev 197): Shift+sağ tık ile grup sırayla birkaç noktaya gider.</summary>
public static class Waypoints
{
    public const float ArriveSlack = 4f;

    /// <summary>Etkin grubun (yoksa filonun) sırasına nokta ekle. Hareket etmeyen gemi hemen yola çıkar.</summary>
    public static int Queue(Simulation sim, Vector2 at)
    {
        var ships = Fleet.Members(sim).Where(s => sim.Mech.ActiveGroup == 0 || s.Group == sim.Mech.ActiveGroup).Where(s => s.Order != FleetOrder.Scout).ToList();
        int i = 0;
        foreach (var s in ships)
        {
            float spacing = 4f + s.Design.Radius * 2f;
            var p = at + new Vector2((i % 3 - 1) * spacing, (i / 3) * spacing);
            if (s.Order != FleetOrder.Move)
            {
                s.Order = FleetOrder.Move; s.MoveTarget = p; s.OrderTarget = 0; s.HoldAtStation = false; s.FleetState = FleetState.Working;
                sim.Mech.Waypoints.RemoveAll(w => w.Ship == s.Id);
            }
            else sim.Mech.Waypoints.Add(new Waypoint(s.Id, p.X, p.Y));
            i++;
        }
        return i;
    }

    public static IEnumerable<Vector2> Of(Simulation sim, int shipId) =>
        sim.Mech.Waypoints.Where(w => w.Ship == shipId).Select(w => new Vector2(w.X, w.Y));

    /// <summary>Normal "git" emri sırayı siler.</summary>
    public static void Clear(Simulation sim, Ship s) => sim.Mech.Waypoints.RemoveAll(w => w.Ship == s.Id);

    public static void Step(Simulation sim)
    {
        var list = sim.Mech.Waypoints;
        if (list.Count == 0) return;
        foreach (var s in Fleet.Members(sim))
        {
            int i = list.FindIndex(w => w.Ship == s.Id);
            if (i < 0) continue;
            if (s.Order != FleetOrder.Move) { Clear(sim, s); continue; }
            if (Vector2.Distance(s.Position, s.MoveTarget) > ArriveSlack + s.Design.Radius) continue;
            s.MoveTarget = new Vector2(list[i].X, list[i].Y);
            list.RemoveAt(i);
        }
        list.RemoveAll(w => sim.FindShip(w.Ship) is null);
    }
}

/// <summary>Grup düzeyi ayarlar (görev 199, 213).</summary>
public static class GroupTools
{
    public static readonly float[] RetreatSteps = { 0f, 0.3f, 0.6f };

    /// <summary>Grubun tüm gemilerinin çekilme eşiğini sıradakine al. Dönen: yeni eşik.</summary>
    public static float CycleRetreat(Simulation sim, int group)
    {
        var ships = Fleet.Members(sim).Where(s => s.Group == group).ToList();
        if (ships.Count == 0) return 0;
        int i = Array.IndexOf(RetreatSteps, ships[0].RetreatAt);
        float next = RetreatSteps[(Math.Max(i, 0) + 1) % RetreatSteps.Length];
        foreach (var s in ships) s.RetreatAt = next;
        return next;
    }

    /// <summary>Taşıyıcı kanatları (görev 213): geri çağrılınca dron kalkmaz, uçanlar hangara iner.</summary>
    public static bool ToggleDrones(Simulation sim)
    {
        sim.Mech.DronesRecalled = !sim.Mech.DronesRecalled;
        return sim.Mech.DronesRecalled;
    }

    public static int DronesOut(Simulation sim) => sim.Ships.Count(s => s.Ai == AiKind.Drone && s.Faction == 0 && !s.Destroyed);
}

/// <summary>Tersane siparişi (görev 200): XL ve XXL gemiler hemen teslim edilmez, inşa süresi vardır.</summary>
public static class YardOrders
{
    /// <summary>Saniye: XL 90, XXL 180 (oyun hızıyla hızlanır).</summary>
    public static float BuildTime(ShipDesign d) => d.Hull.SizeClass switch { >= 4 => 180f, 3 => 90f, _ => 0f };

    public static TradeResult Order(Simulation sim, Ship player, Station st, ShipDesign design)
    {
        if (BuildTime(design) <= 0) return Fleet.Buy(sim, player, st, design);
        if (sim.DockedStation(player) != st) return TradeResult.NotDocked;
        // komuta puanı: siparişteki gemiler de sayılır
        int pending = sim.Mech.YardOrders.Sum(o => Fleet.FindDesign(sim, o.Design) is { } od ? Fleet.ClassPoints[od.Hull.SizeClass] : 0);
        if (Fleet.Used(sim) + pending + Fleet.ClassPoints[design.Hull.SizeClass] > Fleet.Cap(sim)) return TradeResult.NoSpace;
        if (design.Hull.SizeClass > Shipyard.MaxClass(st)) return TradeResult.NeedsYard;
        if (Research.DesignLocked(sim, design)) return TradeResult.NeedsResearch;
        if (Elders.YardLocked(sim, design)) return TradeResult.NeedsResearch;
        float price = Fleet.Price(design);
        if (price > sim.Credits) return TradeResult.NotEnoughCredits;
        sim.Credits -= price;
        sim.Mech.YardOrders.Add(new YardOrder(st.Id, sim.CurrentSystem.Id, design.Blueprint.Id, BuildTime(design)));
        return TradeResult.Ok;
    }

    public static void Step(Simulation sim, float dt)
    {
        var list = sim.Mech.YardOrders;
        for (int i = list.Count - 1; i >= 0; i--)
        {
            var o = list[i];
            if (o.Left > 0) { list[i] = o with { Left = MathF.Max(0, o.Left - dt) }; continue; }
            // hazır: oyuncu o sistemdeyse istasyonun yanında filoya katılır
            if (sim.CurrentSystem.Id != o.System) continue;
            var st = sim.FindStation(o.Station);
            var d = Fleet.FindDesign(sim, o.Design);
            list.RemoveAt(i);
            if (st is null || d is null) continue;
            Fleet.Add(sim, d, st.Position + new Vector2(st.Def.Radius + d.Radius + 4, 0), sim.PlayerShip?.Style ?? "");
            sim.Mech.LastYard = d.Blueprint.NameKey;
        }
    }
}

/// <summary>Yeniden donatım (görev 202): istasyondaki filo gemisine başka tasarım uygula, eski gemi %60 değerle düşülür.</summary>
public static class Refit
{
    public const float TradeIn = 0.6f;

    public static float Cost(Ship s, ShipDesign to) => MathF.Max(0, MathF.Round(Fleet.Price(to) - Fleet.Price(s.Design) * TradeIn));

    public static TradeResult Apply(Simulation sim, Ship s, ShipDesign to)
    {
        if (sim.PlayerShip is not { } p || sim.DockedStation(p) is not { } st) return TradeResult.NotDocked;
        if (s.Ai != AiKind.Wingman || Vector2.Distance(s.Position, st.Position) > st.Def.Radius + 40f) return TradeResult.NotDocked;
        if (to.Hull.SizeClass > Shipyard.MaxClass(st)) return TradeResult.NeedsYard;
        int delta = Fleet.ClassPoints[to.Hull.SizeClass] - Fleet.ClassPoints[s.Design.Hull.SizeClass];
        if (Fleet.Used(sim) + delta > Fleet.Cap(sim)) return TradeResult.NoSpace;
        float cost = Cost(s, to);
        if (cost > sim.Credits) return TradeResult.NotEnoughCredits;
        sim.Credits -= cost;
        var n = Fleet.Add(sim, to, s.Position, s.Style);
        n.Group = s.Group; n.Risk = s.Risk; n.RetreatAt = s.RetreatAt; n.Kills = s.Kills; n.SellAt = s.SellAt;
        n.Angle = s.Angle;
        sim.Remove(s);
        return TradeResult.Ok;
    }
}

/// <summary>Kritik vuruş ve reaktör patlaması (görev 204-205).</summary>
public static class Criticals
{
    public const float HeavyCrit = 0.12f, CritMul = 2f, BlastDamage = 30f;
    [ThreadStatic] private static int _depth;

    /// <summary>Ağır silah (boyut 3) %12 olasılıkla parçaya iki kat vurur. Belirlenimci: mermi kimliğinden.</summary>
    public static float Roll(Simulation sim, Projectile p, Ship target)
    {
        if (p.Size < 3) return 1f;
        uint h = unchecked((uint)(p.GetHashCode() * 2654435761u + (uint)target.Id * 40503u + (uint)sim.Galaxy.Seed));
        if ((h % 1000) / 1000f >= HeavyCrit) return 1f;
        sim.Mech.Crits++;
        return CritMul;
    }

    /// <summary>Reaktör parçası yok olunca yakına patlama hasarı (zincirleme en çok 2 kat).</summary>
    public static void ReactorBlast(Simulation sim, Ship ship, Vector2 at, PartDef def)
    {
        if (def.Category != PartCategory.Reactor || _depth >= 2) return;
        _depth++;
        try
        {
            float area = def.Width * def.Height;
            float radius = 6f + 2.5f * MathF.Sqrt(area);
            float dmg = BlastDamage * area;
            sim.Emit(new CombatEvent(CombatEventKind.PartDestroyed, at, ship.Id, -1, DamageType.Explosive, "reactor_blast"));
            foreach (var o in sim.Ships.ToList())
            {
                if (o.Destroyed || o.Ai == AiKind.Trader) continue;
                float d = Vector2.Distance(o.Position, at) - o.Design.Radius;
                if (d > radius) continue;
                float k = 1f - Math.Clamp(d / radius, 0f, 1f) * 0.7f;
                CombatModel.ApplyHit(sim, o, o.Position, -1, dmg * k * o.SplashTaken * sim.Combat.DamageScale, DamageType.Explosive, "reactor_blast");
            }
        }
        finally { _depth--; }
    }
}

/// <summary>Keşif derinliği (görev 215-219).</summary>
public static class Exploration10
{
    public static readonly string[] RareParts = { "void_lance", "turret_heavy", "torpedo_launcher", "ion_cannon", "reactor_large", "scanner_long", "shield_generator" };
    public static readonly int[] CartoSteps = { 10, 25, 50, 75 };
    public const float CastawayReach = 25f, CastawayTime = 5f;

    private static string Rare(Random rng) => RareParts[rng.Next(RareParts.Length)];

    /// <summary>Yankı zinciri: her 3 yankı taramasında kadim depo (nadir parça + kredi).</summary>
    public static void OnEcho(Simulation sim)
    {
        sim.Mech.EchoScans++;
        if (sim.Mech.EchoScans % 3 != 0) return;
        var rng = new Random(unchecked(sim.Galaxy.Seed * 61 + sim.Mech.EchoScans));
        string part = Rare(rng);
        sim.Inventory[part] = sim.Inventory.GetValueOrDefault(part) + 1;
        float pay = MathF.Round(800 * sim.Difficulty.Income);
        sim.Credits += pay;
        sim.Mech.LastTreasure = $"echo|{pay}|{part}";
    }

    /// <summary>Kayıp koloni gemisi: tehlikeli sistemde arada bir; yanında taramayı tut, kurtar.</summary>
    public static void OnEnter(Simulation sim, int prevSystem)
    {
        var sys = sim.CurrentSystem;
        if (sys.Danger >= 1 && !sim.Mech.Castaways.Any(c => c.System == sys.Id))
        {
            var rng = new Random(unchecked(sim.Galaxy.Seed * 233 + sys.Id * 17));
            if (rng.NextDouble() < 0.07)
            {
                float a = (float)(rng.NextDouble() * MathF.Tau), r = 150 + (float)rng.NextDouble() * 220;
                var pos = sys.StarPosition + new Vector2(MathF.Cos(a), MathF.Sin(a)) * r;
                sim.Mech.Castaways.Add(new Castaway(sys.Id, pos.X, pos.Y, false));
            }
        }
        // kadim kapıdan ilk geçiş: hedef sistemde kadim önbellek
        if (prevSystem >= 0 && sim.Mech.AncientGates.Contains(AncientGates.Key(prevSystem, sys.Id)) && !sim.Mech.AncientCaches.Contains(sys.Id))
        {
            sim.Mech.AncientCaches.Add(sys.Id);
            var rng = new Random(unchecked(sim.Galaxy.Seed * 89 + sys.Id));
            string part = Rare(rng);
            sim.Inventory[part] = sim.Inventory.GetValueOrDefault(part) + 1;
            float pay = MathF.Round(1000 * sim.Difficulty.Income);
            sim.Credits += pay;
            sim.Mech.LastTreasure = $"ancient|{pay}|{part}";
        }
    }

    public static Castaway? NearCastaway(Simulation sim, Ship p) =>
        sim.Mech.Castaways.FirstOrDefault(c => !c.Done && c.System == sim.CurrentSystem.Id && Vector2.Distance(new Vector2(c.X, c.Y), p.Position) < CastawayReach * (LongScan.Has(p) ? 1.6f : 1f));

    /// <summary>Tarama adımı (enkazdan önce). Dönen: kurtarma sürüyorsa true.</summary>
    public static bool StepRescue(Simulation sim, float dt)
    {
        if (sim.PlayerShip is not { } p || !p.Control.Scan || NearCastaway(sim, p) is not { } c) { sim.Mech.RescueProgress = 0; return false; }
        sim.Mech.RescueProgress += dt;
        if (sim.Mech.RescueProgress < CastawayTime) return true;
        sim.Mech.RescueProgress = 0;
        int i = sim.Mech.Castaways.IndexOf(c);
        if (i >= 0) sim.Mech.Castaways[i] = c with { Done = true };
        float pay = MathF.Round(350 * sim.Difficulty.Income);
        sim.Credits += pay;
        sim.Morale = MathF.Min(100, sim.Morale + 8);
        sim.CrewTotal += 2;
        if (Reputation.RepublicOf(sim, sim.CurrentSystem) is { } r) Reputation.Add(sim, r, 4);
        Career.Add(sim, "rescues");
        sim.Mech.LastTreasure = $"rescue|{pay}|";
        return true;
    }

    /// <summary>Kartograf unvanı: keşif yüzdesi eşiklerinde ödül.</summary>
    public static void StepCarto(Simulation sim)
    {
        int rank = sim.Mech.CartoRank;
        if (sim.Galaxy.Systems.Count < 8) return; // çok küçük deneme galaksisinde unvan yok
        if (rank >= CartoSteps.Length || Discovery.Percent(sim) < CartoSteps[rank]) return;
        sim.Mech.CartoRank = rank + 1;
        float pay = MathF.Round(500 * (rank + 1) * sim.Difficulty.Income);
        sim.Credits += pay;
        sim.Mech.LastCarto = $"{rank + 1}|{pay}";
    }

    /// <summary>Keşif gemisi raporu (görev 218): vardığı sistemde terk edilmiş gemi olup olmadığı bilinir.</summary>
    public static void OnScout(Simulation sim, StarSystem sys) => Derelicts.Generate(sim, sys);
}

/// <summary>10. tur adımları.</summary>
public static class Round10
{
    public static void Step(Simulation sim, float dt)
    {
        Waypoints.Step(sim);
        YardOrders.Step(sim, dt);
        sim.Mech.Tick10 += dt;
        if (sim.Mech.Tick10 < 1f) return;
        sim.Mech.Tick10 = 0;
        Exploration10.StepCarto(sim);
        // kritik hasar uyarısı (görev 224): filo gemisi %25 altına inince bir kez
        foreach (var s in Fleet.Members(sim))
        {
            float f = s.HullHp / MathF.Max(1, s.HullMax);
            if (f < 0.25f && sim.Mech.Critical.Add(s.Id)) sim.Mech.LastCritical = s.Design.Blueprint.NameKey;
            else if (f > 0.5f) sim.Mech.Critical.Remove(s.Id);
        }
    }
}
