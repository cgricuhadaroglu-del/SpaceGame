using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;

namespace Uzay.Sim.World;

/// <summary>
/// Atış kuralları (görev 137-139, 144). Gemi boyutu sabit değil: hedef sınıfı gövde ızgarasından (docs/gemi-olcegi.md kural 8).
/// </summary>
public static class Gunnery
{
    /// <summary>Hedef boyutu 0 küçük (S), 1 orta (M), 2 büyük (L ve üstü).</summary>
    public static int TargetSize(Ship s) => Math.Min(2, s.Design.SizeClass);

    /// <summary>Büyük silah küçük hedefe zor işler (fark başına -%15), küçük silah büyük zırha az (fark başına -%5).</summary>
    public static float SizeFactor(int weapon, Ship target)
    {
        int d = weapon - TargetSize(target);
        return d > 0 ? 1f - 0.15f * d : d < 0 ? 1f + 0.05f * d : 1f;
    }

    /// <summary>Sıyırma olasılığı: hız/40 × (küçük %30, orta %12, büyük %0); büyük silah küçük hedefe +%10.</summary>
    public static float EvadeChance(Ship s, int weaponSize)
    {
        float baseC = TargetSize(s) switch { 0 => 0.3f, 1 => 0.12f, _ => 0f };
        float extra = Ecm.Evade(s) + (s.InColumn ? 0.08f : 0f) + s.EvadeBonus; // ECM ve kol dizilişi (görev 227, 234) her boyutta
        if (baseC <= 0) return extra;
        float speed = Math.Clamp(s.Velocity.Length() / 40f, 0f, 1f);
        return MathF.Min(0.6f, speed * baseC + (weaponSize > TargetSize(s) ? 0.1f * speed : 0f) + extra);
    }

    public static bool Evades(Simulation sim, Ship s, Projectile p) =>
        !s.Disabled && sim.CombatRng.NextDouble() < EvadeChance(s, p.Size);

    /// <summary>İyon (görev 139): kalkana ek hasar kadar sök, motorları 1,2 sn zayıflat.</summary>
    public static void IonHit(Ship s, float dmg)
    {
        s.Shield = MathF.Max(0, s.Shield - dmg);
        s.IonTimer = MathF.Max(s.IonTimer, 1.2f);
    }

    public static readonly string[] SubsystemKeys = { "SUBSYS_ANY", "SUBSYS_WEAPONS", "SUBSYS_ENGINES" };

    /// <summary>Hedefli ateş (görev 144): oyuncunun (ve odak ateşindeki filonun) hedefine isabetlerin yarısı seçilen parçaya gider.</summary>
    public static int AimedPart(Simulation sim, Ship target, Projectile p, int part, Vector2 pt)
    {
        int mode = sim.Mech.Subsystem;
        if (mode == 0 || sim.PlayerShip is not { } pl) return part;
        int? tid = pl.Control.TargetId ?? pl.CurrentTargetId;
        if (tid != target.Id) return part;
        bool mine = p.OwnerId == pl.Id || (sim.Mech.FocusFire && sim.FindShip(p.OwnerId)?.Ai == AiKind.Wingman);
        if (!mine || sim.CombatRng.NextDouble() >= 0.5) return part;
        int best = -1; float bestD = float.MaxValue;
        var local = FlightModel.Rotate(pt - target.Position, -target.Angle);
        for (int i = 0; i < target.Design.Parts.Count; i++)
        {
            var def = target.Design.Parts[i].Def;
            bool want = mode == 1 ? def.IsGun : def.Category == PartCategory.Engine;
            if (!want || !target.IsPartAlive(i)) continue;
            float d = Vector2.DistanceSquared(target.Design.PartCenterLocal(i), local);
            if (d < bestD) { bestD = d; best = i; }
        }
        return best >= 0 ? best : part;
    }
}

/// <summary>Nokta savunma, onarım ışını ve dronlar (görev 140, 142, 143).</summary>
public static class Systems8
{
    public const float DroneRelaunch = 12f;
    public const float DroneLeash = 90f;
    public const float DroneIdle = 20f;

    public static void Step(Simulation sim, float dt)
    {
        sim.Beams.Clear();
        var list = sim.ProjectileList;
        foreach (var s in sim.Ships.ToList())
        {
            if (s.IonTimer > 0) s.IonTimer = MathF.Max(0, s.IonTimer - dt);
            if (s.Destroyed || s.Disabled) continue;
            var parts = s.Design.Parts;
            int hangarDrones = 0;
            for (int i = 0; i < parts.Count; i++)
            {
                if (!s.IsPartAlive(i)) continue;
                var def = parts[i].Def;
                if (def.HasTag("pd") && s.PowerOk)
                {
                    s.Cooldown[i] = MathF.Max(0, s.Cooldown[i] - dt);
                    if (s.Cooldown[i] > 0) continue;
                    // en yakın düşman güdümlü mermi
                    int hit = -1; float bd = def.Range * def.Range;
                    for (int k = 0; k < list.Count; k++)
                    {
                        var p = list[k];
                        if (p.Faction == s.Faction || (p.Homing <= 0 && !p.Missile)) continue;
                        float d = Vector2.DistanceSquared(p.Position, s.Position);
                        if (d < bd) { bd = d; hit = k; }
                    }
                    Vector2 pos;
                    if (hit < 0)
                    {
                        // füze yoksa düşman dronu (görev 255)
                        if (Round12.PdShootDrone(sim, s, def) is not { } dp) continue;
                        pos = dp;
                    }
                    else { pos = list[hit].Position; if (Missiles.PdHit(sim, list[hit])) list.RemoveAt(hit); }
                    s.Cooldown[i] = 1f / MathF.Max(0.1f, def.FireRate * s.CrewFactor);
                    var muzzle = s.Position + FlightModel.Rotate(s.Design.PartCenterLocal(i), s.Angle);
                    sim.Emit(new CombatEvent(CombatEventKind.Fired, muzzle, s.Id, i, DamageType.Energy, def.Id));
                    sim.Emit(new CombatEvent(CombatEventKind.Hit, pos, 0, -1, DamageType.Energy, def.Id));
                    sim.Beams.Add((muzzle, pos, 1));
                    Career.Add(sim, "pd_kills");
                }
                else if (def.RepairRate > 0 && s.PowerOk) Repair(sim, s, i, def, dt);
                else if (def.Category == PartCategory.Hangar) hangarDrones += Math.Max(1, def.Drones) + Round19.HangarBonus(sim, s, 1) + TechWeb.ExtraDrones(sim, s); // dron kanadı (görev 430)
            }
            if (hangarDrones > 0 && s.Ai != AiKind.Drone) Hangar(sim, s, hangarDrones, dt);
        }
        // sahipsiz ya da boşta kalan dronlar hangara döner (kaybolur)
        foreach (var d in sim.Ships.Where(x => x.Ai == AiKind.Drone).ToList())
        {
            var owner = sim.FindShip(d.DroneOwner);
            if (owner is null || owner.Destroyed) { sim.Remove(d); continue; }
            if (owner.Faction == 0 && sim.Mech.DronesRecalled && Vector2.Distance(d.Position, owner.Position) < owner.Design.Radius + 6) { sim.Remove(d); continue; }
            if (CombatModel.FindNearestHostile(owner, sim, DroneLeash * 1.5f) is null)
            {
                d.DroneTimer += dt;
                if (d.DroneTimer > DroneIdle && Vector2.Distance(d.Position, owner.Position) < owner.Design.Radius + 8) sim.Remove(d);
            }
            else d.DroneTimer = 0;
        }
    }

    private static void Repair(Simulation sim, Ship s, int i, PartDef def, float dt)
    {
        Ship? best = null; float bestF = 0.98f;
        foreach (var o in sim.Ships)
        {
            if (o == s || o.Destroyed || o.Faction != s.Faction || o.Ai is AiKind.Drone or AiKind.Trader) continue;
            if (Vector2.Distance(o.Position, s.Position) > def.Range + o.Design.Radius) continue;
            // görev 389: kalkan açığı da sayılır (yarım ağırlıkla)
            float f = o.HullHp / MathF.Max(1, o.HullMax);
            if (o.ShieldMax > 0) f = MathF.Min(f, 0.5f + 0.5f * o.Shield / o.ShieldMax);
            if (f < bestF) { bestF = f; best = o; }
        }
        if (best is null) return;
        float rate = def.RepairRate * Round19.RepairFactor(sim, s); // hızlı onarım (görev 435)
        best.HullHp = MathF.Min(best.HullMax, best.HullHp + rate * dt);
        Round17.BeamShield(best, rate * 0.5f, dt);
        sim.Beams.Add((s.Position + FlightModel.Rotate(s.Design.PartCenterLocal(i), s.Angle), best.Position, 2));
        Career.Add(sim, "repair_beam", def.RepairRate * dt);
    }

    private static void Hangar(Simulation sim, Ship s, int capacity, float dt)
    {
        if (sim.DroneDesign is null || (s.Faction == 0 && sim.Mech.DronesRecalled)) return;
        s.DroneTimer = MathF.Max(0, s.DroneTimer - dt);
        if (s.DroneTimer > 0) return;
        if (CombatModel.FindNearestHostile(s, sim, DroneLeash) is null) return;
        int have = sim.Ships.Count(x => x.Ai == AiKind.Drone && x.DroneOwner == s.Id);
        if (have >= capacity) return;
        var d = sim.Spawn(sim.DroneDesign, s.Position + FlightModel.Rotate(new Vector2(-s.Design.Radius - 2, have % 2 == 0 ? 3 : -3), s.Angle), s.Angle, s.Faction, AiKind.Drone);
        d.DroneOwner = s.Id;
        d.Style = s.Style;
        d.Velocity = s.Velocity;
        s.DroneTimer = DroneRelaunch / Math.Max(1, capacity);
        Career.Add(sim, "drones_launched");
    }

    /// <summary>Dron pilotu: sahibinin çevresindeki düşmana saldırır, yoksa yanında süzülür.</summary>
    public static void DroneThink(Ship d, Simulation sim)
    {
        var owner = sim.FindShip(d.DroneOwner);
        if (owner is null) return;
        // dron kanadı (görev 167): önce sahibinin hedefine saldırır
        Ship? foe = null;
        if ((owner.Control.TargetId ?? owner.CurrentTargetId) is int tid && sim.FindShip(tid) is { Destroyed: false } t && t.Faction != owner.Faction
            && Vector2.Distance(t.Position, owner.Position) < DroneLeash * 1.5f) foe = t;
        foe ??= CombatModel.FindNearestHostile(owner, sim, DroneLeash);
        bool recalled = owner.Faction == 0 && sim.Mech.DronesRecalled; // kanat geri çağrıldı (görev 213): hangara dön
        if (foe is not null && !recalled) { FleetAi.Fight(d, foe); return; }
        ref var c = ref d.Control;
        c.Fire = false; c.TargetId = null;
        if (recalled && Vector2.Distance(d.Position, owner.Position) < owner.Design.Radius + 6) { d.DroneTimer = DroneIdle + 1; }
        var spot = recalled ? owner.Position : owner.Position + FlightModel.Rotate(new Vector2(-owner.Design.Radius - 4, (d.Id % 2 == 0 ? 1 : -1) * (owner.Design.Radius + 3)), owner.Angle);
        var to = spot - d.Position;
        c.TargetAngle = MathF.Atan2(to.Y, to.X);
        c.Thrust = to.Length() > 3 ? Math.Clamp(to.Length() / 15f, 0.2f, 1f) : 0;
        c.Strafe = 0;
    }
}

/// <summary>Rol bazlı hedef (görev 154): büyük silahlı gemi büyük hedefe, küçük silahlı hızlı gemi küçük hedefe yönelir; hasarlıya hafif öncelik.</summary>
public static class TargetPicker
{
    public static int MainWeaponSize(Ship s)
    {
        var parts = s.Design.Parts;
        int count = 0, total = 0;
        for (int i = 0; i < parts.Count; i++)
        {
            var def = parts[i].Def;
            if (!def.IsGun || def.HasTag("pd")) continue;
            total += def.WeaponSize;
            count++;
        }
        return count == 0 ? 0 : (int)MathF.Round((float)((double)total / count));
    }

    public static Ship? Pick(Ship ship, Simulation sim, float range)
    {
        Ship? best = null; float bestScore = float.MaxValue;
        var cand = sim.QueryBuffer; cand.Clear();
        sim.Grid.Query(ship.Position, range, cand);
        int ws = MainWeaponSize(ship);
        foreach (var o in cand)
        {
            if (o == ship || o.Destroyed || o.Disabled || o.Faction == ship.Faction) continue;
            float d = Vector2.Distance(o.Position, ship.Position);
            if (d > range) continue;
            float pref = 1f + 0.35f * Math.Abs(ws - Gunnery.TargetSize(o));
            float hp = o.HullHp / MathF.Max(1, o.HullMax);
            float score = (d + 10f) * pref * (0.7f + 0.3f * hp);
            if (score < bestScore) { bestScore = score; best = o; }
        }
        return best;
    }
}

/// <summary>Adlı korsan kaptan (görev 147): akınları zaman zaman o yönetir; %25 canda kaçar ve güçlenip döner; iki kaçıştan sonra savaşır.</summary>
public static class Nemesis
{
    public static readonly string[] Names = { "Kızıl Vargen", "Demir Sela", "Kör Tamar", "Yarım Ay Ruk", "Kül Dişli Oza", "Sessiz Merk" };
    public const float Chance = 0.4f;
    public const int MaxEscapes = 2;
    public const float Bounty = 1500f;

    public static void OnWarband(Simulation sim, Ship leader)
    {
        var n = sim.Mech.Nemesis;
        if (n is { Dead: true }) return;
        if (n is null)
        {
            var rng = new Random(unchecked(sim.Galaxy.Seed * 61 + 7));
            sim.Mech.Nemesis = n = new NemesisInfo(Names[rng.Next(Names.Length)], 0, 0, false, false);
        }
        bool leads = !n.Met || sim.EventRng.NextDouble() < Chance;
        if (!leads) return;
        leader.Nemesis = true;
        sim.Mech.Nemesis = n with { Met = true };
        sim.Mech.LastNemesis = $"appear|{n.Name}|{n.Level}";
    }

    public static float DamageBonus(Simulation sim) => 1.25f + 0.1f * (sim.Mech.Nemesis?.Level ?? 0);

    /// <summary>Simulation'ın yok olma döngüsünden.</summary>
    public static void OnDestroyed(Simulation sim, Ship s)
    {
        if (!s.Nemesis || sim.Mech.Nemesis is not { Dead: false } n) return;
        sim.Mech.Nemesis = n with { Dead = true };
        sim.Credits += Bounty * sim.Difficulty.Income;
        Career.Add(sim, "nemesis_down");
        sim.Mech.LastNemesis = $"dead|{n.Name}|{Bounty * sim.Difficulty.Income}";
    }

    public static void Step(Simulation sim)
    {
        if (sim.Mech.Nemesis is not { Dead: false } n) return;
        foreach (var s in sim.Ships.Where(s => s.Nemesis && !s.Destroyed).ToList())
        {
            if (n.Escapes < MaxEscapes && s.HullHp < s.HullMax * 0.25f)
            {
                sim.Remove(s);
                sim.Mech.Nemesis = n with { Escapes = n.Escapes + 1, Level = n.Level + 1 };
                sim.Mech.LastNemesis = $"escape|{n.Name}|{n.Level + 1}";
                Career.Add(sim, "nemesis_escapes");
                return;
            }
        }
    }
}

/// <summary>
/// Anomaliler (görev 149): sisteme girişte %35 olasılıkla geçici (10 dk) bir anomali belirir. Yanında yavaşça tarama
/// basılı tutulunca 6 sn'de taranır. Çekim kuyusu gemileri içine çeker (taraması araştırma +6), iyon fırtınası içindeki
/// kalkanların dolmasını durdurur (taraması 300 ¢), yankı bir söylenti sistemi açar (+4 araştırma).
/// </summary>
public static class Anomalies
{
    public static readonly string[] Kinds = { "gravity", "ion_storm", "echo" };
    public const float Chance = 0.35f, Life = 600f, Radius = 60f, ScanTime = 6f, Reach = 25f;

    public static void OnEnter(Simulation sim)
    {
        var sys = sim.CurrentSystem;
        sim.Mech.Anomalies.RemoveAll(a => a.System == sys.Id);
        var rng = new Random(unchecked(sim.Galaxy.Seed * 113 + sys.Id * 977 + sim.Day * 31));
        if (rng.NextDouble() >= Chance) return;
        float ang = (float)(rng.NextDouble() * MathF.Tau), r = 160 + (float)rng.NextDouble() * 220;
        var pos = sys.StarPosition + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * r;
        string kind = Wormholes.Maybe(Kinds[rng.Next(Kinds.Length)], new Random(unchecked(sim.Galaxy.Seed * 59 + sys.Id * 211 + sim.Day)));
        sim.Mech.Anomalies.Add(new Anomaly(sys.Id, pos.X, pos.Y, kind, Life, false));
    }

    public static IEnumerable<Anomaly> Here(Simulation sim) => sim.Mech.Anomalies.Where(a => a.System == sim.CurrentSystem.Id);

    public static Anomaly? Near(Simulation sim, Ship p) =>
        Here(sim).FirstOrDefault(a => !a.Scanned && Vector2.Distance(new Vector2(a.X, a.Y), p.Position) < Reach + Radius * 0.3f);

    public static void Effects(Simulation sim, float dt)
    {
        var list = sim.Mech.Anomalies;
        for (int i = list.Count - 1; i >= 0; i--)
        {
            var a = list[i];
            float life = a.Life - dt;
            if (life <= 0) { list.RemoveAt(i); continue; }
            list[i] = a with { Life = life };
            if (a.System != sim.CurrentSystem.Id) continue;
            var c = new Vector2(a.X, a.Y);
            foreach (var s in sim.Ships)
            {
                if (s.Destroyed || s.Ai is AiKind.Nest or AiKind.Tower) continue;
                var to = c - s.Position;
                float d = to.Length();
                if (d > Radius || d < 0.5f) continue;
                if (a.Kind is "gravity" or "wormhole") s.Velocity += to / d * 5f * (1 - d / Radius) * dt;
                else if (a.Kind == "ion_storm") s.ShieldRegenTimer = MathF.Max(s.ShieldRegenTimer, 0.5f);
            }
        }
    }

    /// <summary>Tarama adımı; anomali taranıyorsa true.</summary>
    public static bool Step(Simulation sim, float dt)
    {
        if (sim.PlayerShip is not { } p || !p.Control.Scan || Near(sim, p) is not { } a) { sim.Mech.AnomalyProgress = 0; return false; }
        sim.Mech.AnomalyProgress += dt * p.CrewFactor;
        if (sim.Mech.AnomalyProgress >= ScanTime) Complete(sim, a);
        return true;
    }

    public static void Complete(Simulation sim, Anomaly a)
    {
        sim.Mech.AnomalyProgress = 0;
        int i = sim.Mech.Anomalies.IndexOf(a);
        if (i >= 0) sim.Mech.Anomalies[i] = a with { Scanned = true };
        string detail = "";
        switch (a.Kind)
        {
            case "gravity": sim.Mech.ResearchBonus += 3; detail = "3"; break; // 19:27Z oynama notu: anomali puanı yarıya
            case "wormhole": // solucan deliği (görev 240): bir sonraki adımda uzak gezilmemiş sisteme fırlatır
            {
                int t = Wormholes.PickTarget(sim, unchecked(sim.Galaxy.Seed * 17 + a.System * 5 + sim.Day));
                if (t >= 0) { sim.Mech.PendingWormhole = t; detail = sim.Galaxy[t].Name; }
                else { sim.Mech.ResearchBonus += 3; detail = "3"; }
                break;
            }
            case "ion_storm": sim.Credits += MathF.Round(300 * sim.Difficulty.Income); detail = MathF.Round(300 * sim.Difficulty.Income).ToString(); break;
            default:
                sim.Mech.ResearchBonus += 2;
                Exploration10.OnEcho(sim); // yankı zinciri (görev 215)
                // yankı bazen kadim bir kapıyı uyandırır (görev 180)
                if (new Random(unchecked(sim.Galaxy.Seed * 7 + a.System * 31 + sim.Day)).NextDouble() < 0.5
                    && AncientGates.Open(sim, unchecked(sim.Galaxy.Seed + a.System * 13 + sim.Day)) is var ag and >= 0)
                {
                    detail = sim.Galaxy[ag].Name;
                    sim.Mech.LastAncient = detail;
                    break;
                }
                var unknown = sim.Galaxy.Systems.Where(s => !s.Known).ToList();
                if (unknown.Count > 0)
                {
                    var t = unknown[new Random(unchecked(sim.Galaxy.Seed + a.System * 7 + sim.Day)).Next(unknown.Count)];
                    t.Known = true;
                    if (!sim.Mech.Rumors.Contains(t.Id)) sim.Mech.Rumors.Add(t.Id);
                    detail = t.Name;
                }
                break;
        }
        Career.Add(sim, "anomalies");
        // araştırmacı eşyası: arkeoloji kiti ya da ksenodeşifre ile anomaliden de Hane kroniği okunur (rol eşyası fark yaratır)
        if (MainStory.HasGear(sim, "archaeology") || MainStory.HasGear(sim, "xeno")) KeeperHouses.OnRead(sim, sim.Galaxy[a.System]);
        PartRefit.OnAnomaly(sim, a); // kalıntı parça (C7)
        if ((int)Career.Get(sim, "anomalies") % 4 == 0) ResearchQueue.Eureka(sim); // her dördüncü anomali ilham verir (görev 286; 19:27Z kısıldı)
        Codex.Unlock(sim, "site:anomaly");
        sim.Mech.LastAnomaly = $"{a.Kind}|{detail}";
    }
}

/// <summary>Keşif primi ve keşif yüzdesi (görev 150): ilk kez girilen her sistem 50 + 40 × tehlike ¢.</summary>
public static class Discovery
{
    public static float Bonus(StarSystem s) => 50f + 40f * s.Danger;

    public static float Percent(Simulation sim) => 100f * sim.Galaxy.Systems.Count(s => s.Visited) / Math.Max(1, sim.Galaxy.Systems.Count);

    public static void OnEnter(Simulation sim)
    {
        var sys = sim.CurrentSystem;
        if (sim.Mech.Discovered.Contains(sys.Id)) return;
        bool first = sim.Mech.Discovered.Count == 0;
        sim.Mech.Discovered.Add(sys.Id);
        if (first) return; // başlangıç sistemi
        float pay = MathF.Round(Bonus(sys) * sim.Difficulty.Income);
        sim.Credits += pay;
        Career.Add(sim, "discoveries");
        sim.Mech.LastDiscovery = $"{sys.Name}|{pay}|{Percent(sim):0}";
    }
}

/// <summary>
/// Maden karakolu (görev 152): taranmış, zenginliği 1+ olan gezegenin yanında kurulur (900 + 300 × zenginlik ¢).
/// Her gün 30 + 50 × zenginlik ¢ getirir. Tehlikeli sistemde günlük %8 × tehlike olasılıkla baskın: 2 gün gelir yok.
/// </summary>
public static class Outposts
{
    public static float Cost(int rich) => 900f + 300f * rich;
    public static float Income(int rich) => 30f + 50f * rich;
    public const float RaidPerDanger = 0.08f;
    public const int RaidDays = 2;

    /// <summary>Yanındaki karakol kurulabilir gezegen (sıra), yoksa -1.</summary>
    public static int Buildable(Simulation sim, Ship p)
    {
        var sys = sim.CurrentSystem;
        for (int i = 0; i < sys.Planets.Count; i++)
        {
            if (!Surveys.Done(sim, sys.Id, i) || Has(sim, sys.Id, i)) continue;
            if (Vector2.Distance(Surveys.PlanetPos(sys, sys.Planets[i]), p.Position) > sys.Planets[i].Size + Surveys.Reach) continue;
            if (Surveys.Deposit(sim, sys.Id, i).richness >= 1) return i;
        }
        return -1;
    }

    public static bool Has(Simulation sim, int sys, int idx) => sim.Mech.Outposts.Any(o => o.System == sys && o.Planet == idx);

    public static TradeResult Build(Simulation sim, Ship p)
    {
        int idx = Buildable(sim, p);
        if (idx < 0) return TradeResult.NotDocked;
        var dep = Surveys.Deposit(sim, sim.CurrentSystem.Id, idx);
        float cost = Cost(dep.richness);
        if (sim.Credits < cost) return TradeResult.NotEnoughCredits;
        sim.Credits -= cost;
        sim.Mech.Outposts.Add(new Outpost(sim.CurrentSystem.Id, idx, dep.good, dep.richness, -1));
        Career.Add(sim, "outposts");
        return TradeResult.Ok;
    }

    public static float Daily(Simulation sim) => sim.Mech.Outposts.Where(o => o.DamagedUntil < sim.Day).Sum(o => Income(o.Richness) * LevelFactor(o.Level));

    /// <summary>Karakol seviyesi (görev 182): seviye başına gelir +%60, baskın olasılığı -%25; en çok 3.</summary>
    public const int MaxLevel = 3;
    public static float LevelFactor(int level) => 1f + 0.6f * (level - 1);
    public static float UpgradeCost(Outpost o) => MathF.Round(Cost(o.Richness) * 0.8f * o.Level);

    /// <summary>Oyuncunun yanındaki kendi karakolu (liste sırası) ya da -1.</summary>
    public static int NearOwn(Simulation sim, Ship p)
    {
        var sys = sim.CurrentSystem;
        for (int i = 0; i < sim.Mech.Outposts.Count; i++)
        {
            var o = sim.Mech.Outposts[i];
            if (o.System != sys.Id || o.Planet >= sys.Planets.Count) continue;
            var pl = sys.Planets[o.Planet];
            if (Vector2.Distance(Surveys.PlanetPos(sys, pl), p.Position) < pl.Size + Surveys.Reach) return i;
        }
        return -1;
    }

    public static TradeResult Upgrade(Simulation sim, Ship p)
    {
        int i = NearOwn(sim, p);
        if (i < 0) return TradeResult.NotDocked;
        var o = sim.Mech.Outposts[i];
        if (o.Level >= MaxLevel) return TradeResult.NoSpace;
        float cost = UpgradeCost(o);
        if (sim.Credits < cost) return TradeResult.NotEnoughCredits;
        sim.Credits -= cost;
        sim.Mech.Outposts[i] = o with { Level = o.Level + 1, DamagedUntil = -1 };
        return TradeResult.Ok;
    }

    public static void OnNewDay(Simulation sim)
    {
        float pay = MathF.Round(Daily(sim) * sim.Difficulty.Income);
        if (pay > 0) { sim.Credits += pay; Career.Add(sim, "outpost_income", pay); }
        var list = sim.Mech.Outposts;
        for (int i = 0; i < list.Count; i++)
        {
            var o = list[i];
            int danger = sim.Galaxy[o.System].Danger;
            if (danger < 1 || o.DamagedUntil >= sim.Day) continue;
            double roll = new Random(unchecked(sim.Galaxy.Seed * 29 + o.System * 131 + o.Planet * 17 + sim.Day * 7)).NextDouble();
            if (roll >= RaidPerDanger * danger * (1f - 0.25f * (o.Level - 1))) continue;
            list[i] = o with { DamagedUntil = sim.Day + RaidDays };
            sim.Mech.LastOutpost = $"raid|{sim.Galaxy[o.System].Name}";
        }
    }
}

/// <summary>Savaş gücü (görev 153): taraf gücü ≈ √(toplam can × toplam ateş gücü). Oran 0-1 (bizim payımız).</summary>
public static class BattlePower
{
    public static float Of(IEnumerable<Ship> ships)
    {
        float hp = 0, dps = 0;
        foreach (var s in ships) { hp += (s.HullHp + s.Shield) * s.Toughness; dps += TaskGroups.Dps(s.Design) * s.DamageBonus * s.Threat; } // çağ ve seçkin (görev 346)
        return MathF.Sqrt(MathF.Max(0, hp * dps));
    }

    public static float Share(Simulation sim, float range = 200f)
    {
        if (sim.PlayerShip is not { } p) return 0.5f;
        var near = sim.Ships.Where(s => !s.Destroyed && !s.Disabled && !s.Routed && Vector2.Distance(s.Position, p.Position) < range && s.Ai != AiKind.Trader).ToList();
        float us = Of(near.Where(s => s.Faction == 0)), them = Of(near.Where(s => s.Faction != 0 && s.Ai != AiKind.Tower));
        return us + them <= 0 ? 0.5f : us / (us + them);
    }
}

/// <summary>Enkaz toplama emri (görev 148): filo gemisi sistemdeki enkazlara gider, kargoyu alır, dolunca satar.</summary>
public static class SalvageOrder
{
    public const float Pickup = 6f;

    public static Wreck? Next(Simulation sim, Ship s) =>
        sim.CurrentSystem.Wrecks.Where(w => w.Total > 0.01f).OrderBy(w => Vector2.DistanceSquared(w.Position, s.Position)).FirstOrDefault();

    /// <summary>Toplar; dönen: hedef enkaz (yoksa null, gemi satışa gider ya da bekler).</summary>
    public static Wreck? Collect(Simulation sim, Ship s)
    {
        var w = Next(sim, s);
        if (w is null) return null;
        if (Vector2.Distance(w.Position, s.Position) > Pickup + s.Design.Radius) return w;
        foreach (var g in w.Cargo.Keys.ToList())
        {
            float n = MathF.Min(w.Cargo[g], s.CargoFree);
            if (n <= 0.001f) break;
            s.AddCargo(g, n);
            if (w.Fragment) sim.Extraction.Record(ExtractionKind.Collection, s.Id, w.Id, g, w.Position, s.Position, n);
            w.Cargo[g] -= n;
            if (w.Cargo[g] <= 0.001f) w.Cargo.Remove(g);
            Career.Add(sim, "fleet_salvage", n);
        }
        return w;
    }
}

/// <summary>8. tur adımları ve etkileri.</summary>
public static class Round8
{
    public static void Step(Simulation sim, float dt)
    {
        Systems8.Step(sim, dt);
        Nemesis.Step(sim);
        Anomalies.Effects(sim, dt);
        if (sim.Mech.LastSystem != sim.CurrentSystem.Id)
        {
            int prev = sim.Mech.LastSystem;
            sim.Mech.LastSystem = sim.CurrentSystem.Id;
            Discovery.OnEnter(sim);
            Anomalies.OnEnter(sim);
            Round9.OnEnter(sim);
            Exploration10.OnEnter(sim, prev);
            Round11.OnEnter(sim);
        }
        if (sim.Mech.OutpostDay != sim.Day)
        {
            if (sim.Mech.OutpostDay >= 0) Outposts.OnNewDay(sim);
            sim.Mech.OutpostDay = sim.Day;
        }
    }
}
