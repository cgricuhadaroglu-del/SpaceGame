using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;

namespace Uzay.Sim.World;

/// <summary>
/// Gemi boyutu (görev 117-119; docs/gemi-olcegi.md). Sabit boyut yok: sınıf ızgara hücresinden, kamera yarıçaptan türetilir.
/// </summary>
public static class ShipScale
{
    public static readonly string[] ClassKeys = { "SIZE_S", "SIZE_M", "SIZE_L", "SIZE_XL", "SIZE_XXL" };

    /// <summary>Kamera ölçeği: 2-8 birim yarıçap arası 1; dev gemide uzaklaşır, minik gemide yaklaşır (0.5-4).</summary>
    public static float CameraScale(float radius) =>
        radius > 8f ? MathF.Min(4f, radius / 8f) : radius < 2f ? MathF.Max(0.5f, radius / 2f) : 1f;
}

/// <summary>Tersane boyut sınıfı (görev 118; karar 340: bütçe + tersane sınıfı + tayfa). İstasyon seviyesi 1-2: L'ye kadar, 3: XL, 4: XXL.</summary>
public static class Shipyard
{
    public static int MaxClass(Station st) => st.Level >= 4 ? 4 : st.Level >= 3 ? 3 : 2;
}

/// <summary>
/// Görev grupları (görev 120-122; GDD: otomatik filolar, uzak savaşa atlama, karma savaş çözümü).
/// Bir kontrol grubu haritadaki rota hedefine gönderilir: kapıdan çıkar, atlama başına 60 sn yol gider, orada görev yapar.
/// Görevler: "mine" (kazı geliri), "patrol" (korsan avı, ödül + savaş daha sık), "hold" (bekle).
/// Tehlike 1+ sistemde (ya da devriyede) 4-7 dakikada bir korsan saldırır: 30 sn uyarı verilir, oyuncu oraya atlayabilir;
/// atlamazsa savaş otomatik çözülür (iki tarafın can ve ateş gücüyle; kayıplar gemilere dağıtılır).
/// </summary>
public static class TaskGroups
{
    public const float HopTime = 60f;
    public const float AlertTime = 30f;
    public const float BattleMin = 240f, BattleMax = 420f;
    public const float WorkPeriod = 60f;
    /// <summary>Kazı geliri: birim kazı hızı başına dakikada kredi (varsayım).</summary>
    public const float MineIncome = 22f;
    public const float PatrolIncome = 40f;
    public static readonly string[] Missions = { "mine", "patrol", "hold", "explore" };

    public static IEnumerable<Ship> GroupShips(Simulation sim, int group) => Fleet.Members(sim).Where(s => s.Group == group);

    /// <summary>Grubu hedef sisteme gönder. Dönen: giden gemi sayısı (0: olmadı).</summary>
    public static int Send(Simulation sim, int group, int toSystem, string mission)
    {
        if (toSystem == sim.CurrentSystem.Id || toSystem < 0 || toSystem >= sim.Galaxy.Systems.Count) return 0;
        var path = sim.Galaxy.Path(sim.CurrentSystem.Id, toSystem);
        if (path is null || !sim.Galaxy[toSystem].Known) return 0;
        var ships = GroupShips(sim, group).Where(s => Scouting.CanScout(sim, s)).ToList();
        if (ships.Count == 0) return 0;
        var list = ships.Select(s => new RemoteShip(s.Design.Blueprint.Id, s.HullHp, s.FleetSlot, s.Style, s.Kills, s.Ammo, s.Group)).ToList();
        foreach (var s in ships) sim.Remove(s);
        int hops = Math.Max(1, path.Count - 1);
        sim.Mech.TaskGroups.Add(new TaskGroup(++sim.Mech.GroupSerial, toSystem, mission, hops * HopTime, false, NextBattle(sim), WorkPeriod, list));
        return list.Count;
    }

    /// <summary>Kaçan gemileri komşu sistemde bekleyen gruba koyar (görev 126).</summary>
    internal static void Escape(Simulation sim, Ship s, int toSystem)
    {
        var g = sim.Mech.TaskGroups.FirstOrDefault(x => x.System == toSystem && x.Mission == "hold" && !x.Returning);
        var rs = new RemoteShip(s.Design.Blueprint.Id, s.HullHp, s.FleetSlot, s.Style, s.Kills, s.Ammo, s.Group);
        sim.Remove(s);
        if (g is null) sim.Mech.TaskGroups.Add(new TaskGroup(++sim.Mech.GroupSerial, toSystem, "hold", 5f, false, 9999f, WorkPeriod, new List<RemoteShip> { rs }));
        else g.Ships.Add(rs);
    }

    /// <summary>Grubu oyuncunun bulunduğu sisteme geri çağır.</summary>
    public static bool Recall(Simulation sim, int id)
    {
        int i = sim.Mech.TaskGroups.FindIndex(g => g.Id == id);
        if (i < 0) return false;
        var g = sim.Mech.TaskGroups[i];
        int hops = Math.Max(1, (sim.Galaxy.Path(g.System, sim.CurrentSystem.Id)?.Count ?? 2) - 1);
        sim.Mech.TaskGroups[i] = g with { Returning = true, Travel = hops * HopTime };
        if (sim.Mech.Alert?.GroupId == id) sim.Mech.Alert = null;
        return true;
    }

    public static void SetMission(Simulation sim, int id, string mission)
    {
        int i = sim.Mech.TaskGroups.FindIndex(g => g.Id == id);
        if (i >= 0) sim.Mech.TaskGroups[i] = sim.Mech.TaskGroups[i] with { Mission = mission };
    }

    private static float NextBattle(Simulation sim) => BattleMin + (float)sim.EventRng.NextDouble() * (BattleMax - BattleMin);

    internal static ShipDesign? DesignOf(Simulation sim, string id) =>
        sim.ShipyardDesigns.FirstOrDefault(d => d.Blueprint.Id == id)
        ?? (sim.PirateDesign?.Blueprint.Id == id ? sim.PirateDesign : null)
        ?? sim.PirateVariants.FirstOrDefault(d => d.Blueprint.Id == id)
        ?? RaceKit.Find(sim, id);

    public static float Dps(ShipDesign d) => d.Parts.Where(p => p.Def.IsGun).Sum(p => p.Def.Damage * p.Def.Pellets * p.Def.SustainedRate);
    public static float MineRate(ShipDesign d) => d.Parts.Where(p => p.Def.Category == PartCategory.MiningLaser).Sum(p => p.Def.MineRate);

    public static void Step(Simulation sim, float dt)
    {
        var list = sim.Mech.TaskGroups;
        for (int i = list.Count - 1; i >= 0; i--)
        {
            var g = list[i];
            if (g.Ships.Count == 0) { list.RemoveAt(i); continue; }
            if (g.Travel > 0)
            {
                float left = g.Travel - dt;
                if (left > 0 || !g.Returning) { list[i] = g with { Travel = MathF.Max(0, left) }; continue; }
                // döndü: oyuncunun yanına katılır
                list.RemoveAt(i);
                Rejoin(sim, g);
                continue;
            }
            var sys = sim.Galaxy[g.System];
            float work = g.WorkTimer - dt;
            if (work <= 0)
            {
                work += WorkPeriod;
                float income = g.Mission switch
                {
                    "mine" => g.Ships.Sum(s => DesignOf(sim, s.Design) is { } d ? MineRate(d) : 0) * MineIncome,
                    "patrol" => sys.Danger >= 1 ? PatrolIncome * g.Ships.Count(s => DesignOf(sim, s.Design) is { } d && Dps(d) > 0) : 0,
                    "explore" => Round21.Explore(sim, g.System) >= 0 ? 0 : 0, // keşif görevi (görev 502)
                    _ => 0,
                };
                if (income > 0) { sim.Credits += MathF.Round(income * sim.Difficulty.Income); Career.Add(sim, "group_income", income); }
            }
            float bt = g.BattleTimer;
            if (sys.Danger >= 1 || g.Mission == "patrol") bt -= dt * (g.Mission == "patrol" ? 1.5f : 1f);
            if (bt <= 0 && sim.Mech.Alert is null)
            {
                int enemies = Math.Clamp(2 + sys.Danger * 2 + (g.Mission == "patrol" ? 1 : 0), 2, 9);
                sim.Mech.Alert = new RemoteAlert(g.Id, g.System, enemies, AlertTime);
                sim.Mech.LastRemote = $"alert|{sys.Name}|{enemies}";
                bt = NextBattle(sim);
            }
            list[i] = g with { WorkTimer = work, BattleTimer = MathF.Max(bt, 0) };
        }
        if (sim.Mech.Alert is { } a)
        {
            float t = a.Timer - dt;
            if (t > 0) sim.Mech.Alert = a with { Timer = t };
            else { sim.Mech.Alert = null; Resolve(sim, a); }
        }
    }

    private static void Rejoin(Simulation sim, TaskGroup g)
    {
        if (sim.PlayerShip is not { } p) { sim.Mech.TaskGroups.Add(g with { Travel = 30f }); return; }
        int k = 0;
        foreach (var r in g.Ships)
        {
            if (DesignOf(sim, r.Design) is not { } d) continue;
            var s = Fleet.Add(sim, d, p.Position - new Vector2(14 + k * 5, (k % 2) * 6), r.Style);
            s.HullHp = MathF.Min(r.HullHp, s.HullMax); s.Kills = r.Kills; s.Group = r.Group;
            if (r.Ammo >= 0) s.Ammo = Math.Min(r.Ammo, s.AmmoMax);
            s.Order = FleetOrder.Escort;
            k++;
        }
        sim.Mech.LastRemote = $"back|{k}";
    }

    /// <summary>Uzak savaşı otomatik çöz (görev 121). Lanchester benzeri: tarafların can / ateş gücü oranı; kazanan kaybedeni temizler.</summary>
    public static (bool won, int lost, int kills) Resolve(Simulation sim, RemoteAlert a)
    {
        int gi = sim.Mech.TaskGroups.FindIndex(x => x.Id == a.GroupId);
        if (gi < 0) return (false, 0, 0);
        var g = sim.Mech.TaskGroups[gi];
        var pd = sim.PirateDesign;
        float eHp = pd is null ? 100 : pd.Hull.Hp + pd.Stats.ShieldCapacity, eDps = pd is null ? 6 : Dps(pd);
        float B = eHp * a.Enemies, b = eDps * a.Enemies * sim.Difficulty.EnemyDamage;
        var ours = g.Ships.Select(s => (s, d: DesignOf(sim, s.Design))).Where(x => x.d is not null).ToList();
        float A = ours.Sum(x => x.s.HullHp + x.d!.Stats.ShieldCapacity);
        float aDps = ours.Sum(x => Dps(x.d!) * Veterans.Factor(x.s.Kills));
        float tA = aDps > 0 ? B / aDps : float.MaxValue, tB = b > 0 ? A / b : float.MaxValue;
        bool won = tA < tB;
        // alınan hasar: düşman eridikçe ateşi azalır (yarısı)
        float taken = won ? b * tA * 0.5f : A;
        int kills = won ? a.Enemies : (int)MathF.Floor(a.Enemies * MathF.Min(1, tB / MathF.Max(0.01f, tA)) * 0.5f);
        var rng = new Random(unchecked(sim.Galaxy.Seed * 53 + a.GroupId * 811 + sim.Day));
        var survivors = new List<RemoteShip>();
        int lost = 0;
        // hasar ön saftan başlar: canı az olan önce düşer
        float left = taken;
        foreach (var x in ours.OrderBy(x => x.s.HullHp + rng.NextDouble() * 20))
        {
            float hp = x.s.HullHp + x.d!.Stats.ShieldCapacity;
            float hit = MathF.Min(left, hp);
            left -= hit;
            float hull = x.s.HullHp - MathF.Max(0, hit - x.d.Stats.ShieldCapacity);
            if (hull <= 0.5f)
            {
                // yenilgide bir kısmı kaçar (karar 316): %40 enkazdan kurtulup komşuya
                if (!won && rng.NextDouble() < 0.4) { survivors.Add(x.s with { HullHp = x.d.Hull.Hp * 0.15f }); continue; }
                lost++;
                sim.Mech.LostMarkers.Add(new LostMarker(g.System, 0, 0, sim.Day, x.d.Blueprint.NameKey));
                Career.Add(sim, "fleet_lost");
                continue;
            }
            survivors.Add(x.s with { HullHp = hull });
        }
        // leşler sağ kalanlara paylaşılır (kıdem)
        if (kills > 0 && survivors.Count > 0)
            for (int k = 0; k < kills; k++) { int j = k % survivors.Count; survivors[j] = survivors[j] with { Kills = survivors[j].Kills + 1 }; }
        sim.Credits += kills * sim.Economy.PirateBounty * sim.Difficulty.Income;
        if (kills > 0) { Career.Add(sim, "remote_kills", kills); }
        if (won) Career.Add(sim, "remote_wins");
        if (survivors.Count == 0) sim.Mech.TaskGroups.RemoveAt(gi);
        else if (won) sim.Mech.TaskGroups[gi] = g with { Ships = survivors };
        else
        {
            // yenilen grup en yakın güvenli sisteme çekilir ve oyuncuya döner
            int hops = Math.Max(1, (sim.Galaxy.Path(g.System, sim.CurrentSystem.Id)?.Count ?? 2) - 1);
            sim.Mech.TaskGroups[gi] = g with { Ships = survivors, Returning = true, Travel = hops * HopTime };
        }
        sim.Mech.LastRemote = $"{(won ? "won" : "lost")}|{sim.Galaxy[g.System].Name}|{kills}|{lost}";
        return (won, lost, kills);
    }

    /// <summary>
    /// Uzak savaşa atla (görev 122): oyuncu hızlı atlamayla oraya gider (atlama başına zaman geçer), grup filoya katılır,
    /// akın filosu gelir ve savaş gerçek zamanlı oynanır.
    /// </summary>
    public static bool JumpIn(Simulation sim)
    {
        if (sim.Mech.Alert is not { } a || sim.PlayerShip is null || sim.Battle is not null) return false;
        int gi = sim.Mech.TaskGroups.FindIndex(x => x.Id == a.GroupId);
        if (gi < 0) { sim.Mech.Alert = null; return false; }
        if (sim.CurrentSystem.Id != a.System && sim.RemoteJump(a.System) < 0) return false;
        var g = sim.Mech.TaskGroups[gi];
        sim.Mech.TaskGroups.RemoveAt(gi);
        sim.Mech.Alert = null;
        Rejoin(sim, g);
        Warbands.Launch(sim, a.Enemies);
        Career.Add(sim, "remote_jumps");
        return true;
    }
}

/// <summary>Kontrol grupları ve grup emirleri (görev 123-124, karar 346: kendi gemin + grup seçimi/emirleri).</summary>
public static class Groups
{
    public const int Max = 5;

    /// <summary>
    /// Rollere göre alt filolar (13.12 büyük filo): 1 hat gemileri (L+ savaş), 2 avcı/eskort (S-M savaş),
    /// 3 destek (hangar, onarım), 4 ekonomi (madenci, kargo). 5. grup elle kullanım için boş kalır. Dönen: atanan gemi.
    /// </summary>
    public static int AutoByRole(Simulation sim)
    {
        int n = 0;
        foreach (var s in Fleet.Members(sim))
        {
            s.Group = RoleGroup(s.Design);
            n++;
        }
        return n;
    }

    public static int RoleGroup(ShipDesign d) => DesignTools.Role(d) switch
    {
        "SUPPORT" => 3,
        "MINING" or "CARGO" => 4,
        _ => d.Hull.SizeClass >= 2 ? 1 : 2,
    };

    public static readonly string[] NameKeys = { "", "GROUP_LINE", "GROUP_ESCORT", "GROUP_SUPPORT", "GROUP_ECONOMY", "GROUP_FREE" };

    public static void Cycle(Ship s) => s.Group = (s.Group + 1) % (Max + 1);

    /// <summary>Etkin grubu seç (aynı tuş tekrar: kaldırır).</summary>
    public static void Select(Simulation sim, int g) => sim.Mech.ActiveGroup = sim.Mech.ActiveGroup == g ? 0 : g;

    /// <summary>Noktaya yakın (r birim) filo gemilerini gruba ata. Dönen: atanan sayı.</summary>
    public static int AssignNear(Simulation sim, int g, Vector2 at, float r = 40f)
    {
        int n = 0;
        foreach (var s in Fleet.Members(sim).Where(s => Vector2.Distance(s.Position, at) < r + s.Design.Radius)) { s.Group = g; n++; }
        return n;
    }

    public static int Count(Simulation sim, int g) => Fleet.Members(sim).Count(s => s.Group == g);

    /// <summary>Etkin gruba (yoksa tüm filoya) "buraya git".</summary>
    public static int MoveTo(Simulation sim, Vector2 at)
    {
        var ships = Targets(sim);
        int i = 0;
        foreach (var s in ships)
        {
            // gemiler hedef çevresinde yarıçaplarına göre aralıklı dizilir (sabit boyut yok)
            float spacing = 4f + s.Design.Radius * 2f;
            var off = new Vector2((i % 3 - 1) * spacing, (i / 3) * spacing);
            s.Order = FleetOrder.Move; s.MoveTarget = at + off; s.OrderTarget = 0; s.HoldAtStation = false;
            Waypoints.Clear(sim, s);
            s.FleetState = FleetState.Working;
            i++;
        }
        return i;
    }

    /// <summary>Etkin gruba "şuna saldır".</summary>
    public static int Attack(Simulation sim, Ship target)
    {
        if (target.Destroyed || target.Disabled || target.Surrendered || sim.FindShip(target.Id) != target ||
            target.Faction == (sim.PlayerShip?.Faction ?? 0)) return 0;
        var ships = Targets(sim).Where(s => s.MaxWeaponRange > 0 && s.Faction != target.Faction).ToList();
        foreach (var s in ships) { s.Order = FleetOrder.Attack; s.OrderTarget = target.Id; s.HoldAtStation = false; s.FleetState = FleetState.Working; }
        return ships.Count;
    }

    private static List<Ship> Targets(Simulation sim) =>
        Fleet.Members(sim).Where(s => sim.Mech.ActiveGroup == 0 || s.Group == sim.Mech.ActiveGroup).Where(s => !s.Disabled && s.Order != FleetOrder.Scout).ToList();

    /// <summary>Kapıdan kaçış (görev 126, karar 316-317): grup en yakın kapıya gider ve komşu sisteme çıkar. Moral düşer.</summary>
    public static int GateRetreat(Simulation sim)
    {
        var ships = Targets(sim);
        foreach (var s in ships)
        {
            s.Order = FleetOrder.GateRetreat; s.HoldAtStation = false; s.FleetState = FleetState.Working; s.OrderTarget = 0;
            s.Control.TargetId = null; s.Control.Fire = false;
            Waypoints.Clear(sim, s);
        }
        if (ships.Count > 0) sim.Morale = MathF.Max(0, sim.Morale - 3 * ships.Count);
        return ships.Count;
    }

    /// <summary>Kapıya varan kaçak gemiler komşu sistemde bekleyen gruba geçer.</summary>
    internal static void StepRetreat(Simulation sim)
    {
        foreach (var s in Fleet.Members(sim).Where(s => !s.Disabled && s.Order == FleetOrder.GateRetreat).ToList())
        {
            var gate = sim.CurrentSystem.Gates.OrderBy(g => Vector2.DistanceSquared(g.Position, s.Position)).FirstOrDefault();
            if (gate is null) { s.Order = FleetOrder.Escort; continue; }
            if (Vector2.Distance(gate.Position, s.Position) < sim.Galaxy.Def.GateRadius * 0.8f)
            {
                if (Scouting.CanScout(sim, s)) { TaskGroups.Escape(sim, s, gate.ToSystem); Career.Add(sim, "gate_escapes"); }
                else s.Order = FleetOrder.Escort; // özel tasarım sistem dışında izlenemez: kapıda bekler
            }
        }
    }
}

/// <summary>Filo gemisi kıdemi (görev 125): 3 / 8 / 15 leşte rütbe; rütbe başına hasar ve kalkan +%6.</summary>
public static class Veterans
{
    public static readonly int[] Thresholds = { 3, 8, 15 };
    public static readonly string[] RankKeys = { "RANK_0", "RANK_1", "RANK_2", "RANK_3" };
    public const float PerRank = 0.06f;

    public static int Rank(int kills) => Thresholds.Count(t => kills >= t);
    public static float Factor(int kills) => 1f + PerRank * Rank(kills);

    /// <summary>Düşen düşman: son vuran filo gemisine (ya da savaş sayacına) yazılır.</summary>
    public static void OnDestroyed(Simulation sim, Ship dead)
    {
        if (dead.Faction == 0 || dead.LastHitBy == 0) return;
        if (sim.FindShip(dead.LastHitBy) is not { } killer || killer.Faction != 0) return;
        if (sim.Battle is { } b)
        {
            b.Kills[killer.Id] = b.Kills.GetValueOrDefault(killer.Id) + 1;
            b.Names[killer.Id] = killer.Design.Blueprint.NameKey;
        }
        Round12.OnKill(sim, killer);
        Round13.OnKill(sim, dead);
        Round19.OnKill(sim, dead);
        if (killer.Ai != AiKind.Wingman) return;
        int before = Rank(killer.Kills);
        killer.Kills++;
        if (Rank(killer.Kills) > before) sim.Mech.LastVeteran = $"{killer.Design.Blueprint.NameKey}|{Rank(killer.Kills)}";
    }
}

/// <summary>Acil güç (görev 130): 8 sn hasar ×1.4, itki ×1.3, kalkan dolumu ×1.3; ardından 5 sn aşırı ısınma (hasar ×0.7), toplam 35 sn bekleme.</summary>
public static class Overdrive
{
    public const float Active = 8f, Overheat = 5f, Cooldown = 35f;

    public static bool Ready(Simulation sim) => sim.Mech.OverdriveCooldown <= 0;
    public static bool On(Simulation sim) => sim.Mech.OverdriveTimer > 0;
    public static bool Hot(Simulation sim) => !On(sim) && sim.Mech.OverdriveCooldown > Cooldown - Active - Overheat;

    public static bool Fire(Simulation sim)
    {
        if (!Ready(sim) || sim.PlayerShip is null) return false;
        sim.Mech.OverdriveTimer = Active;
        sim.Mech.OverdriveCooldown = Cooldown;
        Career.Add(sim, "overdrives");
        return true;
    }

    public static void Step(Simulation sim, float dt)
    {
        sim.Mech.OverdriveTimer = MathF.Max(0, sim.Mech.OverdriveTimer - dt);
        sim.Mech.OverdriveCooldown = MathF.Max(0, sim.Mech.OverdriveCooldown - dt);
    }
}

/// <summary>
/// Diziliş bonusları (görev 131): yerinde (kendi noktasına 25 birim + yarıçap) duran eskort gemileri için.
/// Kama: filo hasarı +%10. Sıra: filo kalkan dolumu +%25. Halka: amiral kalkanı dolumu yerindeki gemi başına +%6 (en çok +%30).
/// </summary>
public static class FormationBonus
{
    public const float Slack = 25f;
    /// <summary>Yayılma dizilişinde yerindeki gemi patlama/sıçrama hasarının %60'ını alır (görev 227).</summary>
    public const float SpreadSplash = 0.6f;
    public const int Count = 6;

    public static bool InPlace(Simulation sim, Ship s, Ship player) =>
        s.Order == FleetOrder.Escort && s.FleetState == FleetState.Working && s.CurrentTargetId is null
        && Vector2.Distance(s.Position, FleetAi.FormationSpot(sim, player, s.FleetSlot)) < Slack + s.Design.Radius;

    public static void Apply(Simulation sim)
    {
        sim.Mech.InFormation = 0;
        if (sim.PlayerShip is not { } p) return;
        int n = 0;
        foreach (var s in Fleet.Members(sim))
        {
            s.DamageBonus *= Veterans.Factor(s.Kills);
            s.ShieldBonus *= Veterans.Factor(s.Kills);
            s.SplashTaken = 1f; s.InColumn = false;
            if (!InPlace(sim, s, p)) continue;
            n++;
            if (sim.Mech.Formation == 0) s.DamageBonus *= 1.1f;
            else if (sim.Mech.Formation == 1) s.ShieldBonus *= 1.25f;
            else if (sim.Mech.Formation == 4) s.SplashTaken = SpreadSplash;
            else if (sim.Mech.Formation == 3) s.InColumn = true;
        }
        sim.Mech.InFormation = n;
        Round15.ApplyVanguard(sim, n);
        if (sim.Mech.Formation == 2) p.ShieldBonus *= 1f + MathF.Min(0.3f, 0.06f * n);
    }
}

/// <summary>
/// Akın lideri ve düşman morali (görev 132-133). Akın filosunun ilk gemisi lider: hasarı +%25, lider yaşarken akın +%10.
/// Lider düşerse ya da akın gemilerinin %60'ı giderse moral kırılır: kalanlar %35 teslim olur, diğerleri kaçar
/// (oyuncudan 320 birim uzaklaşınca sistemden çıkar, ödül yok).
/// </summary>
public static class Morale
{
    public const float BreakLoss = 0.6f;
    public const float SurrenderShare = 0.35f;
    public const float FleeDistance = 320f;

    public static void Apply(Simulation sim)
    {
        foreach (var b in sim.Mech.Bands)
        {
            bool leader = sim.FindShip(b.LeaderId) is { Destroyed: false, Disabled: false };
            foreach (var s in sim.Ships)
                if (s.Band == b.Id && !s.Destroyed) s.DamageBonus = s.Nemesis ? Nemesis.DamageBonus(sim) : s.Leader ? 1.25f : leader && !b.Broken ? 1.1f : 1f;
        }
    }

    public static void Step(Simulation sim)
    {
        var bands = sim.Mech.Bands;
        for (int i = bands.Count - 1; i >= 0; i--)
        {
            var b = bands[i];
            var alive = sim.Ships.Where(s => s.Band == b.Id && !s.Destroyed && !s.Disabled && !s.Routed).ToList();
            if (alive.Count == 0 && !sim.Ships.Any(s => s.Band == b.Id && !s.Destroyed)) { bands.RemoveAt(i); continue; }
            if (b.Broken) continue;
            if (Tactics.Unbreakable(sim, b.Id)) { if (sim.FindShip(b.LeaderId) is not { Destroyed: false } && !b.Broken) { bands[i] = b with { Broken = true }; foreach (var s in alive) if (s.Style == "orgu") s.IonTimer = MathF.Max(s.IonTimer, 6f); sim.Mech.LastTactic = "9|" + alive.Count + "|"; } continue; }
            bool leaderGone = sim.FindShip(b.LeaderId) is not { Destroyed: false, Disabled: false };
            bool losses = alive.Count <= b.Size * (1 - BreakLoss);
            if (!leaderGone && !losses) continue;
            bands[i] = b with { Broken = true };
            if (alive.Count == 0) continue; // hepsi zaten kaçıyor (taktik kaçış): ayrıca kırılma bildirimi yok
            Break(sim, alive, leaderGone);
        }
        // kaçanlar uzaklaşınca sistemden çıkar
        if (sim.PlayerShip is { } p)
            foreach (var s in sim.Ships.Where(s => s.Routed && !s.Destroyed).ToList())
                if (Vector2.Distance(s.Position, p.Position) > FleeDistance) sim.Remove(s);
    }

    private static void Break(Simulation sim, List<Ship> ships, bool leader)
    {
        int surrendered = 0, fled = 0;
        foreach (var s in ships)
        {
            double roll = new Random(unchecked(sim.Galaxy.Seed * 97 + s.Id * 4243)).NextDouble();
            if (roll < SurrenderShare && PirateAi.RoleOf(s) != PirateRole.Brawler) { Prize.ForceSurrender(sim, s); surrendered++; }
            else { s.Routed = true; s.RoutedFor = 0; s.FleeTo = sim.CurrentSystem.Gates.OrderBy(g => Vector2.DistanceSquared(g.Position, s.Position)).FirstOrDefault()?.Position; fled++; if (s.Camp != 0) sim.Mech.CampFled[s.Camp - 1] = sim.Mech.CampFled.GetValueOrDefault(s.Camp - 1) + 1; }
        }
        Career.Add(sim, "routs");
        sim.Mech.LastMorale = $"{(leader ? 1 : 0)}|{surrendered}|{fled}";
    }

    /// <summary>Kaçan korsan: oyuncudan uzağa tam yol.</summary>
    public static void FleeThink(Ship ship, Simulation sim)
    {
        ref var c = ref ship.Control;
        var from = sim.PlayerShip?.Position ?? Vector2.Zero;
        var away = ship.Position - from;
        if (away.LengthSquared() < 0.01f) away = new Vector2(1, 0);
        c.TargetAngle = MathF.Atan2(away.Y, away.X);
        c.Thrust = 1; c.Strafe = 0; c.Fire = false; c.TargetId = null;
    }
}

/// <summary>
/// Gezegen taraması ve maden yatakları (görev 127-129). Yavaşça (hız &lt; 3) bir gezegenin yanında (yarıçap + 30 birim)
/// tarama tuşu basılı tutulunca 5 sn'de (tarayıcısız 15 sn) taranır. Her gezegenin belirlenimci bir yatağı vardır:
/// zenginlik 0-3 ve türüne göre maden. Veri istasyonda satılır: cumhuriyet istasyonu 150 + 120 × zenginlik öder,
/// diğerleri %60'ını (görev 128). Keşif sözleşmesi belirli sistemde 2 gezegen taratır (görev 129).
/// </summary>
public static class Surveys
{
    public const float Time = 5f;
    public const float Reach = 30f;
    public const float BasePrice = 150f, PerRichness = 120f, OtherShare = 0.6f;

    public static Vector2 PlanetPos(StarSystem sys, Planet p) => sys.StarPosition + new Vector2(MathF.Cos(p.Angle), MathF.Sin(p.Angle)) * p.Orbit;

    public static bool Done(Simulation sim, int sys, int idx) => sim.Mech.Surveyed.Contains($"{sys}/{idx}");

    public static int CountDone(Simulation sim, int sys) => sim.Mech.Surveyed.Count(k => k.StartsWith(sys + "/"));

    /// <summary>Yanındaki taranmamış gezegen (sıra), yoksa -1.</summary>
    public static int NearPlanet(Simulation sim, Ship p)
    {
        var sys = sim.CurrentSystem;
        for (int i = 0; i < sys.Planets.Count; i++)
            if (!Done(sim, sys.Id, i) && Vector2.Distance(PlanetPos(sys, sys.Planets[i]), p.Position) < sys.Planets[i].Size + Reach) return i;
        return -1;
    }

    public static (string good, int richness) Deposit(Simulation sim, int sys, int idx)
    {
        var rng = new Random(unchecked(sim.Galaxy.Seed * 389 + sys * 7417 + idx * 131));
        var pl = sim.Galaxy[sys].Planets[idx];
        string good = pl.Type switch
        {
            "ice" => "ice", "gas" => "gas", "ocean" => "water", "lava" => "crystal", "desert" => "copper_ore", _ => "iron_ore",
        };
        double r = rng.NextDouble();
        int rich = r < 0.25 ? 0 : r < 0.6 ? 1 : r < 0.88 ? 2 : 3;
        return (good, rich);
    }

    /// <summary>Tarama adımı; gezegen taraması yapıldıysa true (sistem taraması o karede çalışmaz).</summary>
    public static bool Step(Simulation sim, float dt)
    {
        if (sim.PlayerShip is not { } p || !p.Control.Scan || p.Velocity.Length() >= Scanning.MaxSpeed) { sim.Mech.SurveyProgress = 0; return false; }
        int idx = NearPlanet(sim, p);
        if (idx < 0) { sim.Mech.SurveyProgress = 0; return false; }
        sim.Mech.SurveyProgress += dt * p.CrewFactor;
        float need = Scanning.HasScanner(p) ? Time : Time * Scanning.NoScannerFactor;
        if (sim.Mech.SurveyProgress >= need) Complete(sim, idx);
        return true;
    }

    public static (string good, int richness) Complete(Simulation sim, int idx)
    {
        var sys = sim.CurrentSystem;
        sim.Mech.SurveyProgress = 0;
        sim.Mech.Surveyed.Add($"{sys.Id}/{idx}");
        var dep = Deposit(sim, sys.Id, idx);
        sim.Mech.PlanetData.Add(dep.richness);
        Career.Add(sim, "planet_surveys");
        Codex.Unlock(sim, "planet:" + sys.Planets[idx].Type);
        // keşif sözleşmesi ilerlemesi
        for (int i = 0; i < sim.Contracts.Count; i++)
        {
            var c = sim.Contracts[i];
            if (c.IsSurvey && c.ToSystem == sys.Id && !c.BountyDone) sim.Contracts[i] = c with { Progress = Math.Min(c.Kills, c.Progress + 1) };
        }
        sim.Mech.LastSurvey = $"{dep.good}|{dep.richness}";
        return dep;
    }

    public static float Value(Simulation sim, Station st) =>
        sim.Mech.PlanetData.Sum(r => BasePrice + PerRichness * r) * (IsRepublic(sim) ? 1f : OtherShare) * sim.Difficulty.Income;

    private static bool IsRepublic(Simulation sim) => sim.Galaxy.Faction(sim.CurrentSystem.Owner).Kind == FactionKind.Republic;

    public static TradeResult Sell(Simulation sim, Ship player)
    {
        if (sim.DockedStation(player) is not { } st) return TradeResult.NotDocked;
        if (sim.Mech.PlanetData.Count == 0) return TradeResult.NotSold;
        if (Law.Refused(sim)) return TradeResult.Wanted;
        sim.Credits += MathF.Round(Value(sim, st));
        if (IsRepublic(sim) && Reputation.RepublicOf(sim, sim.CurrentSystem) is { } r) Reputation.Help(sim, r, 1 + sim.Mech.PlanetData.Count / 3);
        sim.Mech.PlanetData.Clear();
        return TradeResult.Ok;
    }
}

/// <summary>Filo bakımı (görev 135): istasyona yanaşınca yakındaki (300 birim) tüm filo gemilerini tek seferde onar ve ikmal et.</summary>
public static class Maintenance
{
    public const float Reach = 300f;

    public static List<Ship> Ships(Simulation sim, Station st) =>
        Fleet.Members(sim).Where(s => Vector2.Distance(s.Position, st.Position) < Reach).ToList();

    public static float Cost(Simulation sim, Station st) =>
        Ships(sim, st).Sum(s => Repair.Cost(sim, s) + Resupply.Cost(s));

    public static TradeResult Apply(Simulation sim, Ship player, Station st)
    {
        if (sim.DockedStation(player) != st) return TradeResult.NotDocked;
        if (Law.Refused(sim)) return TradeResult.Wanted;
        float cost = Cost(sim, st);
        if (cost <= 0) return TradeResult.Ok;
        if (cost > sim.Credits) return TradeResult.NotEnoughCredits;
        sim.Credits -= cost;
        foreach (var s in Ships(sim, st))
        {
            s.RepairAll();
            s.Ammo = s.AmmoMax;
            s.Missiles = Missiles.Max(sim, s);
            s.FleetState = FleetState.Working;
            s.HoldAtStation = false;
        }
        Career.Add(sim, "maintenance");
        return TradeResult.Ok;
    }
}

/// <summary>Filo gideri (görev 136): her gün gemi başına fiyatının %0,4'ü (en az 4 ¢); tayfa maaşıyla aynı faturaya girer.</summary>
public static class Upkeep
{
    public const float Share = 0.007f;
    public const float Min = 6f;

    public static float PerShip(ShipDesign d) => MathF.Max(Min, MathF.Round(Fleet.Price(d) * Share));

    public static float Daily(Simulation sim)
    {
        float sum = Fleet.Members(sim).Sum(s => PerShip(s.Design));
        foreach (var g in sim.Mech.TaskGroups)
            foreach (var r in g.Ships)
                sum += TaskGroups.DesignOf(sim, r.Design) is { } d ? PerShip(d) : Min;
        foreach (var t in sim.Mech.Scouts) sum += TaskGroups.DesignOf(sim, t.Design) is { } d ? PerShip(d) : Min;
        return sum * TechWeb.UpkeepFactor(sim) * Command.UpkeepScale(Fleet.Total(sim));
    }
}

/// <summary>7. tur adımları (Simulation.Step sonu) ve etkileri (Power.Apply'dan sonra).</summary>
public static class Round7
{
    public static void Apply(Simulation sim)
    {
        FormationBonus.Apply(sim);
        Round12.Apply(sim);
        Abilities.ApplyAll(sim);
        Morale.Apply(sim);
        Tactics.Apply(sim);
        if (sim.PlayerShip is { } p)
        {
            if (Overdrive.On(sim)) { p.DamageBonus *= 1.4f; p.ThrustBonus *= 1.3f; p.ShieldBonus *= 1.3f; }
            else if (Overdrive.Hot(sim)) p.DamageBonus *= 0.7f;
        }
    }

    public static void Step(Simulation sim, float dt)
    {
        Overdrive.Step(sim, dt);
        TaskGroups.Step(sim, dt);
        Groups.StepRetreat(sim);
        Morale.Step(sim);
        Tactics.Step(sim, dt);
    }
}
