using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Flight;

namespace Uzay.Sim.World;

/// <summary>Oyuncu üssü (karar 469-470, 513-516, 533-537). Kayıtta.</summary>
public sealed record BaseState(int Id, int System, float X, float Y, string Role, List<string> Modules, int ReadyDay,
    bool Governor = false, int DamagedUntil = -1);

/// <summary>Koloni (karar 471, 518-520). Pop bin kişi. Problem: "", disease, shortage, attack.</summary>
public sealed record ColonyState(int System, int Planet, string Type, float Pop, string Problem = "", int ProblemDay = -1);

/// <summary>Üs ya da koloniye saldırı uyarısı (karar 534): zamanında yetiş, yoksa kendiliğinden çözülür.</summary>
public sealed record SiteAlert(string Kind, int Index, int System, int Strength, float Timer);

/// <summary>Bekleyen karar olayı (karar 522, 537): iki seçenek.</summary>
public sealed record PendingChoice(string Kind, int BaseId);

/// <summary>Modül tanımı: kurulum fiyatı, günlük gelir, günlük araştırma, savunma, günlük bakım.</summary>
public sealed record ModuleDef(string Id, float Cost, float Income, float Research, int Defense, float Upkeep);

/// <summary>
/// 25-26. tur (görev 577-626): oyuncu üs ağı, koloniler, kendi cumhuriyetin, ittifaklar.
/// Hepsi günlük (5 dk) adımda işler; durum MechState'te.
/// </summary>
public static class Round25
{
    // ---------------------------------------------------------------- üsler
    public const float BaseCost = 12000f, GovernorCost = 5000f, LinkBonus = 0.1f, MaxLinkBonus = 0.3f, TaxRate = 0.1f, GovernorBonus = 0.15f;
    public const int BaseAlloy = 10, BaseMachinery = 6, BuildDays = 2, SlotsPerSystem = 2, MaxModules = 6, LinkJumps = 3, RaidDays = 3;
    public const float StationKeepOut = 120f, AlertTime = 150f;
    public static readonly string[] Roles = { "trade", "military", "research", "mining" };

    public static readonly ModuleDef[] Modules =
    {
        new("market", 8000, 220, 0, 0, 40),
        new("refinery", 9000, 260, 0, 0, 50),
        new("lab", 10000, 0, 3, 0, 60),
        new("habitat", 7000, 150, 0, 0, 30),
        new("turret", 6000, 0, 0, 2, 30),
        new("hangar", 9000, 0, 0, 3, 50),
        new("shipyard", 15000, 0, 0, 1, 80),
        new("depot", 6000, 0, 0, 0, 20),
    };

    public static ModuleDef Module(string id) => Modules.First(m => m.Id == id);

    public static TradeResult CanBuildBase(Simulation sim, Ship p)
    {
        if (Research.Era(sim) < 2) return TradeResult.NeedsResearch;          // karar 513: orta oyunda
        var sys = sim.CurrentSystem;
        if (!sys.Scanned) return TradeResult.NotSold;
        if (sim.Mech.Bases.Count(b => b.System == sys.Id) >= SlotsPerSystem) return TradeResult.NoSpace; // karar 514
        if (sim.Stations.Any(st => Vector2.Distance(st.Position, p.Position) < StationKeepOut)) return TradeResult.Busy;
        if (sim.Credits < BaseCost) return TradeResult.NotEnoughCredits;
        if (p.CargoOf("alloy") < BaseAlloy || p.CargoOf("machinery") < BaseMachinery) return TradeResult.NotEnoughCargo; // karar 515
        return TradeResult.Ok;
    }

    public static TradeResult BuildBase(Simulation sim, Ship p, string role)
    {
        var r = CanBuildBase(sim, p);
        if (r != TradeResult.Ok) return r;
        if (!Roles.Contains(role)) role = Roles[0];
        sim.Credits -= BaseCost;
        p.AddCargo("alloy", -BaseAlloy);
        p.AddCargo("machinery", -BaseMachinery);
        int id = sim.Mech.Bases.Count == 0 ? 1 : sim.Mech.Bases.Max(b => b.Id) + 1;
        sim.Mech.Bases.Add(new BaseState(id, sim.CurrentSystem.Id, p.Position.X, p.Position.Y, role, new List<string>(), sim.Day + BuildDays));
        Career.Add(sim, "bases");
        return TradeResult.Ok;
    }

    public static int BaseIndex(Simulation sim, int id) => sim.Mech.Bases.FindIndex(b => b.Id == id);

    /// <summary>Modül fiyatı: askeri üste savunma modülleri %25 ucuz.</summary>
    public static float ModuleCost(BaseState b, ModuleDef m) => b.Role == "military" && m.Defense > 0 ? m.Cost * 0.75f : m.Cost;

    public static TradeResult AddModule(Simulation sim, int baseId, string module)
    {
        int i = BaseIndex(sim, baseId);
        if (i < 0 || Modules.All(m => m.Id != module)) return TradeResult.NoMarket;
        var b = sim.Mech.Bases[i];
        if (b.Modules.Count >= MaxModules) return TradeResult.NoSpace;
        float cost = ModuleCost(b, Module(module));
        if (sim.Credits < cost) return TradeResult.NotEnoughCredits;
        sim.Credits -= cost;
        sim.Mech.Bases[i] = b with { Modules = b.Modules.Append(module).ToList() };
        Career.Add(sim, "modules");
        return TradeResult.Ok;
    }

    public static TradeResult HireGovernor(Simulation sim, int baseId)
    {
        int i = BaseIndex(sim, baseId);
        if (i < 0) return TradeResult.NoMarket;
        if (sim.Mech.Bases[i].Governor) return TradeResult.Busy;
        if (sim.Credits < GovernorCost) return TradeResult.NotEnoughCredits;
        sim.Credits -= GovernorCost;
        sim.Mech.Bases[i] = sim.Mech.Bases[i] with { Governor = true };
        return TradeResult.Ok;
    }

    /// <summary>Bağlı üsler (karar 469): LinkJumps atlama içindeki her başka üs +%10, en çok +%30.</summary>
    public static float LinkFactor(Simulation sim, BaseState b)
    {
        int links = sim.Mech.Bases.Count(o => o.Id != b.Id && (o.System == b.System || (sim.Galaxy.Path(b.System, o.System) is { } path && path.Count <= LinkJumps)));
        return 1f + MathF.Min(MaxLinkBonus, LinkBonus * links);
    }

    public static float RoleFactor(BaseState b, ModuleDef m) => (b.Role, m.Id) switch
    {
        ("trade", "market") or ("trade", "habitat") => 1.25f,
        ("mining", "refinery") => 1.5f,
        ("research", "lab") => 1.5f,
        _ => 1f,
    };

    public static bool Ready(Simulation sim, BaseState b) => sim.Day >= b.ReadyDay;

    public static int Defense(Simulation sim, BaseState b)
    {
        int d = 1 + b.Modules.Sum(m => Module(m).Defense);
        if (b.Role == "military") d = (int)MathF.Ceiling(d * 1.5f);
        if (sim.Mech.Policy == "military") d += 2;
        return d;
    }

    /// <summary>Üssün günlük net geliri (karar 535): modül geliri × rol × bağ × vali × politika − bakım − vergi.</summary>
    public static (float Gross, float Upkeep, float Tax, float Research) Daily(Simulation sim, BaseState b)
    {
        if (!Ready(sim, b) || b.DamagedUntil >= sim.Day) return (0, b.Modules.Sum(m => Module(m).Upkeep), 0, 0);
        float k = LinkFactor(sim, b) * (b.Governor ? 1f + GovernorBonus : 1f) * (sim.Mech.Policy == "trade" ? 1.2f : 1f);
        float gross = b.Modules.Sum(m => Module(m).Income * RoleFactor(b, Module(m))) * k;
        float res = b.Modules.Sum(m => Module(m).Research * RoleFactor(b, Module(m))) * (sim.Mech.Policy == "science" ? 1.25f : 1f);
        float upkeep = b.Modules.Sum(m => Module(m).Upkeep);
        bool taxed = sim.Mech.OwnRepublic is null && Reputation.RepublicOf(sim, sim.Galaxy[b.System]) is not null;
        return (gross, upkeep, taxed ? gross * TaxRate : 0, res);
    }

    /// <summary>Oyuncu yakınındaki kendi üssü (onarım/ikmal modülleri için).</summary>
    public static BaseState? Near(Simulation sim, Ship p, float range = 60f) =>
        sim.Mech.Bases.FirstOrDefault(b => b.System == sim.CurrentSystem.Id && Ready(sim, b) && Vector2.Distance(new Vector2(b.X, b.Y), p.Position) < range);

    /// <summary>Tersane ve depo modülleri (görev 586): yakındaki üs filoyu onarır ve mermiyi doldurur.</summary>
    private static void Service(Simulation sim, float dt)
    {
        if (sim.PlayerShip is not { } p || sim.Battle is not null || Near(sim, p) is not { } b) return;
        bool yard = b.Modules.Contains("shipyard"), depot = b.Modules.Contains("depot");
        if (!yard && !depot) return;
        foreach (var s in Fleet.Members(sim).Append(p))
        {
            if (yard) s.HullHp = MathF.Min(s.HullMax, s.HullHp + s.HullMax * 0.02f * dt);
            if (depot && s.AmmoMax > 0 && s.Ammo < s.AmmoMax) s.Ammo = Math.Min(s.AmmoMax, s.Ammo + 1);
        }
    }

    // ---------------------------------------------------------------- koloniler
    public const float ColonyCost = 15000f;
    public const int ColonyFood = 20, ColonyWater = 10, ProblemDays = 5;
    public static readonly Dictionary<string, float> PopCap = new() { ["ocean"] = 10, ["rock"] = 6, ["desert"] = 4, ["ice"] = 3 };

    /// <summary>Koloni kurulabilir gezegen (yanında, taranmış, yaşanabilir türde, koloni yok), yoksa -1.</summary>
    public static int ColonySite(Simulation sim, Ship p)
    {
        var sys = sim.CurrentSystem;
        for (int i = 0; i < sys.Planets.Count; i++)
        {
            var pl = sys.Planets[i];
            if (!PopCap.ContainsKey(pl.Type) || !Surveys.Done(sim, sys.Id, i) || sim.Mech.Colonies.Any(c => c.System == sys.Id && c.Planet == i)) continue;
            if (Vector2.Distance(Surveys.PlanetPos(sys, pl), p.Position) <= pl.Size + Surveys.Reach) return i;
        }
        return -1;
    }

    public static TradeResult CanColonize(Simulation sim, Ship p)
    {
        if (!Research.Has(sim, "t_colonization")) return TradeResult.NeedsResearch; // karar 518
        if (ColonySite(sim, p) < 0) return TradeResult.NotDocked;
        if (sim.Credits < ColonyCost) return TradeResult.NotEnoughCredits;
        if (p.CargoOf("food") < ColonyFood || p.CargoOf("water") < ColonyWater) return TradeResult.NotEnoughCargo;
        return TradeResult.Ok;
    }

    public static TradeResult Colonize(Simulation sim, Ship p)
    {
        var r = CanColonize(sim, p);
        if (r != TradeResult.Ok) return r;
        int i = ColonySite(sim, p);
        sim.Credits -= ColonyCost;
        p.AddCargo("food", -ColonyFood);
        p.AddCargo("water", -ColonyWater);
        sim.Mech.Colonies.Add(new ColonyState(sim.CurrentSystem.Id, i, sim.CurrentSystem.Planets[i].Type, 1f));
        Career.Add(sim, "colonies");
        return TradeResult.Ok;
    }

    public static float FixCost(ColonyState c) => c.Problem switch { "disease" => 2000, "shortage" => 1500, _ => 0 };

    /// <summary>Koloni sorununu öde ve çöz (karar 519): ilaç / erzak gönder.</summary>
    public static TradeResult FixProblem(Simulation sim, int index)
    {
        if (index < 0 || index >= sim.Mech.Colonies.Count) return TradeResult.NoMarket;
        var c = sim.Mech.Colonies[index];
        float cost = FixCost(c);
        if (cost <= 0) return TradeResult.NoMarket;
        if (sim.Credits < cost) return TradeResult.NotEnoughCredits;
        sim.Credits -= cost;
        sim.Mech.Colonies[index] = c with { Problem = "", ProblemDay = -1 };
        return TradeResult.Ok;
    }

    /// <summary>Koloni günlük getirisi (karar 520): kredi, araştırma, itibar.</summary>
    public static (float Credits, float Research, float Rep) ColonyDaily(Simulation sim, ColonyState c)
    {
        float k = c.Problem == "shortage" ? 0.5f : 1f;
        float pol = sim.Mech.Policy == "trade" ? 1.2f : 1f, sci = sim.Mech.Policy == "science" ? 1.25f : 1f;
        return (c.Pop * 40f * k * pol, c.Pop * 0.3f * sci, c.Pop * 0.02f);
    }

    // ---------------------------------------------------------------- kendi cumhuriyetin
    public const float FoundCost = 50000f, FoundCredits = 100000f, FoundRep = 60f, PolicyChangeCost = 10000f, SupportCooldownDays = 3;
    public const int SupportShips = 4, FoundBases = 2, FoundColonies = 1, PolicyDays = 20, ChoiceEveryDays = 7;
    public static readonly string[] Policies = { "trade", "military", "science" };

    /// <summary>Eşik (karar 521): 2 üs, 1 koloni, 100.000 kr ve bir cumhuriyette 60 itibar.</summary>
    public static (bool Bases, bool Colonies, bool Credits, bool Rep) FoundNeeds(Simulation sim) =>
        (sim.Mech.Bases.Count(b => Ready(sim, b)) >= FoundBases, sim.Mech.Colonies.Count >= FoundColonies, sim.Credits >= FoundCredits,
         RepublicIds(sim).Any(r => Reputation.Get(sim, r) >= FoundRep));

    public static bool CanFound(Simulation sim)
    {
        if (sim.Mech.OwnRepublic is not null) return false;
        var n = FoundNeeds(sim);
        return n.Bases && n.Colonies && n.Credits && n.Rep;
    }

    public static TradeResult Found(Simulation sim, string name, string policy)
    {
        if (sim.Mech.OwnRepublic is not null) return TradeResult.Busy;
        if (!CanFound(sim)) return TradeResult.NeedsTrust;
        sim.Credits -= FoundCost;
        sim.Mech.OwnRepublic = string.IsNullOrWhiteSpace(name) ? "Republic" : name.Trim();
        sim.Mech.Policy = Policies.Contains(policy) ? policy : Policies[0];
        sim.Mech.PolicyDay = sim.Day;
        sim.Mech.LastCeremony = true;                     // tören (karar 521)
        Career.Add(sim, "republics_founded");
        return TradeResult.Ok;
    }

    public static TradeResult SetPolicy(Simulation sim, string policy)
    {
        if (sim.Mech.OwnRepublic is null) return TradeResult.NeedsTrust;
        if (!Policies.Contains(policy) || policy == sim.Mech.Policy) return TradeResult.NoMarket;
        if (sim.Day - sim.Mech.PolicyDay < PolicyDays) return TradeResult.Busy;
        if (sim.Credits < PolicyChangeCost) return TradeResult.NotEnoughCredits;
        sim.Credits -= PolicyChangeCost;
        sim.Mech.Policy = policy;
        sim.Mech.PolicyDay = sim.Day;
        return TradeResult.Ok;
    }

    public static float SupportCooldown(Simulation sim) => sim.Mech.Policy == "military" ? SupportCooldownDays / 2f : SupportCooldownDays;

    /// <summary>Cumhuriyetin destek filosu (karar 523): 4 devriye gemisi gelir.</summary>
    public static TradeResult CallSupport(Simulation sim)
    {
        if (sim.Mech.OwnRepublic is null) return TradeResult.NeedsTrust;
        if (sim.PlayerShip is not { } p) return TradeResult.NoMarket;
        if (sim.Mech.SupportReadyDay > sim.Day) return TradeResult.Busy;
        var armed = sim.ShipyardDesigns.Where(d => d.Parts.Any(x => x.Def.IsGun) && d.Hull.SizeClass <= 2).ToList();
        if (armed.Count == 0 && sim.BasicDesign is { } basic) armed.Add(basic);
        if (armed.Count == 0) return TradeResult.NoMarket;
        for (int i = 0; i < SupportShips; i++)
        {
            var s = sim.Spawn(armed[i % armed.Count], p.Position + new Vector2(-30 - 8 * i, (i % 2 == 0 ? -1 : 1) * (10 + 4 * i)), p.Angle, 0, AiKind.Patrol);
            s.PatrolLife = Warbands.PatrolLife * 2;
        }
        sim.Mech.SupportReadyDay = sim.Day + (int)MathF.Ceiling(SupportCooldown(sim));
        Career.Add(sim, "support_calls");
        return TradeResult.Ok;
    }

    public static readonly string[] ChoiceKinds = { "festival", "smugglers", "refugees" };

    /// <summary>Karar olayını seç (karar 522/537). option 0 ya da 1.</summary>
    public static TradeResult Choose(Simulation sim, int option)
    {
        if (sim.Mech.Choice is not { } c) return TradeResult.NoMarket;
        string? rep = sim.Mech.Bases.FirstOrDefault(b => b.Id == c.BaseId) is { } b ? Reputation.RepublicOf(sim, sim.Galaxy[b.System]) : null;
        void Rep(float v) { if (rep is not null) Reputation.Add(sim, rep, v); }
        switch (c.Kind, option)
        {
            case ("festival", 0): if (sim.Credits < 1500) return TradeResult.NotEnoughCredits; sim.Credits -= 1500; Rep(5); break;
            case ("festival", 1): break;
            case ("smugglers", 0): sim.Credits += 1200; Rep(-3); break;
            case ("smugglers", 1): sim.Credits += 600; break;
            case ("refugees", 0): if (sim.Credits < 800) return TradeResult.NotEnoughCredits; sim.Credits -= 800; Rep(8); break;
            case ("refugees", 1): Rep(-3); break;
            default: return TradeResult.NoMarket;
        }
        sim.Mech.Choice = null;
        Career.Add(sim, "decisions");
        return TradeResult.Ok;
    }

    // ---------------------------------------------------------------- ittifak (karar 525)
    public const float AllyRep = 70f, BreakRep = 50f, AllyCost = 20000f;

    public static IEnumerable<string> RepublicIds(Simulation sim) =>
        sim.Galaxy.Def.Factions.Where(f => f.Kind == Data.FactionKind.Republic).Select(f => f.Id);

    public static TradeResult Ally(Simulation sim, string faction)
    {
        if (!RepublicIds(sim).Contains(faction)) return TradeResult.NoMarket;
        if (sim.Mech.Allies.Contains(faction)) return TradeResult.Busy;
        if (Reputation.Get(sim, faction) < AllyRep) return TradeResult.NeedsTrust;
        if (sim.Credits < AllyCost) return TradeResult.NotEnoughCredits;
        sim.Credits -= AllyCost;
        sim.Mech.Allies.Add(faction);
        foreach (var s in sim.Galaxy.Systems.Where(s => s.Owner == faction)) s.Known = true; // ortak görüş
        Career.Add(sim, "alliances");
        return TradeResult.Ok;
    }

    public static void BreakAlliance(Simulation sim, string faction) => sim.Mech.Allies.Remove(faction);

    /// <summary>Müttefik sistemde devriye iki kat hızlı gelir.</summary>
    public static float PatrolFactor(Simulation sim) => sim.Mech.Allies.Contains(sim.CurrentSystem.Owner) ? 0.5f : 1f;

    // ---------------------------------------------------------------- saldırı uyarısı (karar 534)
    public static void OnEnter(Simulation sim)
    {
        if (sim.Mech.SiteAlert is not { } a || a.System != sim.CurrentSystem.Id || sim.PlayerShip is null) return;
        int before = sim.Ships.Count;
        Warbands.Launch(sim, a.Strength);
        sim.Mech.SiteFight = sim.Ships.Skip(before).Where(s => s.Faction == 1).Select(s => s.Id).ToList();
        sim.Mech.SiteAlert = null;
        sim.Mech.LastSite = "defend|" + sim.CurrentSystem.Name;
    }

    private static void StepFight(Simulation sim)
    {
        if (sim.Mech.SiteFight is not { Count: > 0 } ids) return;
        if (ids.Any(id => sim.FindShip(id) is { Destroyed: false, Disabled: false })) return;
        sim.Mech.SiteFight = null;
        sim.Credits += MathF.Round(1500 * Research.Era(sim) * sim.Difficulty.Income);
        Career.Add(sim, "sites_defended");
        sim.Mech.LastSite = "saved|" + sim.CurrentSystem.Name;
    }

    private static void Resolve(Simulation sim, SiteAlert a)
    {
        int def = a.Kind == "base" && a.Index < sim.Mech.Bases.Count ? Defense(sim, sim.Mech.Bases[a.Index]) : 2;
        bool won = def * 2 >= a.Strength;
        if (won) { sim.Mech.LastSite = "held|" + sim.Galaxy[a.System].Name; return; }
        if (a.Kind == "base" && a.Index < sim.Mech.Bases.Count)
            sim.Mech.Bases[a.Index] = sim.Mech.Bases[a.Index] with { DamagedUntil = sim.Day + RaidDays };
        else if (a.Kind == "colony" && a.Index < sim.Mech.Colonies.Count)
        {
            var c = sim.Mech.Colonies[a.Index];
            sim.Mech.Colonies[a.Index] = c with { Pop = MathF.Max(0.5f, c.Pop * 0.8f) };
        }
        sim.Mech.LastSite = "lost|" + sim.Galaxy[a.System].Name;
    }

    // ---------------------------------------------------------------- günlük
    public static void OnNewDay(Simulation sim)
    {
        var m = sim.Mech;
        float credits = 0, research = 0;
        for (int i = 0; i < m.Bases.Count; i++)
        {
            var b = m.Bases[i];
            var (g, u, t, r) = Daily(sim, b);
            credits += g - u - t; research += r;
            if (!Ready(sim, b) || b.DamagedUntil >= sim.Day) continue;
            int danger = sim.Galaxy[b.System].Danger;
            if (danger < 1 || m.SiteAlert is not null) continue;
            double roll = new Random(unchecked(sim.Galaxy.Seed * 41 + b.Id * 977 + sim.Day * 13)).NextDouble();
            if (roll < 0.06 * danger * MathF.Max(0.2f, 1f - 0.1f * Defense(sim, b)))
            {
                m.SiteAlert = new SiteAlert("base", i, b.System, 3 + danger * 2, AlertTime);
                m.LastSite = "alert|" + sim.Galaxy[b.System].Name;
            }
        }
        for (int i = 0; i < m.Colonies.Count; i++)
        {
            var c = m.Colonies[i];
            var (cr, rs, rep) = ColonyDaily(sim, c);
            credits += cr; research += rs;
            if (Reputation.RepublicOf(sim, sim.Galaxy[c.System]) is { } rr) Reputation.Add(sim, rr, rep);
            float cap = PopCap.GetValueOrDefault(c.Type, 3);
            float grow = c.Problem == "disease" ? -0.15f * c.Pop : c.Problem == "" ? 0.2f : 0f;
            c = c with { Pop = Math.Clamp(c.Pop + grow, 0.5f, cap) };
            if (c.Problem != "" && sim.Day - c.ProblemDay >= ProblemDays) c = c with { Problem = "", ProblemDay = -1 }; // kendiliğinden geçer (kayıpla)
            else if (c.Problem == "")
            {
                double roll = new Random(unchecked(sim.Galaxy.Seed * 53 + c.System * 31 + c.Planet * 7 + sim.Day * 17)).NextDouble();
                if (roll < 0.05) { c = c with { Problem = "disease", ProblemDay = sim.Day }; m.LastSite = "disease|" + sim.Galaxy[c.System].Name; }
                else if (roll < 0.09) { c = c with { Problem = "shortage", ProblemDay = sim.Day }; m.LastSite = "shortage|" + sim.Galaxy[c.System].Name; }
                else if (roll < 0.11 && sim.Galaxy[c.System].Danger >= 1 && m.SiteAlert is null)
                {
                    m.SiteAlert = new SiteAlert("colony", i, c.System, 4 + 2 * sim.Galaxy[c.System].Danger, AlertTime);
                    m.LastSite = "alert|" + sim.Galaxy[c.System].Name;
                }
            }
            m.Colonies[i] = c;
        }
        if (credits != 0) { sim.Credits = MathF.Max(0, sim.Credits + MathF.Round(credits * sim.Difficulty.Income)); Career.Add(sim, "network_income", MathF.Max(0, credits)); }
        m.ResearchExtra += research;
        m.LastNetwork = credits;
        DesignOrders.OnNewDay(sim);
        // karar olayı: valisi olan üs ya da kendi cumhuriyetin varsa haftada bir
        if (m.Choice is null && sim.Day % ChoiceEveryDays == 0 && (m.OwnRepublic is not null || m.Bases.Any(b => b.Governor)))
        {
            var gb = m.Bases.FirstOrDefault(b => b.Governor) ?? m.Bases.FirstOrDefault();
            m.Choice = new PendingChoice(ChoiceKinds[(sim.Day / ChoiceEveryDays) % ChoiceKinds.Length], gb?.Id ?? 0);
        }
        // ittifak itibar düşünce bozulur
        foreach (var f in m.Allies.ToList()) if (Reputation.Get(sim, f) < BreakRep) { m.Allies.Remove(f); m.LastSite = "ally_broken|" + f; }
    }

    public static void Step(Simulation sim, float dt)
    {
        if (sim.Mech.SiteAlert is { } a)
        {
            float t = a.Timer - dt;
            if (t <= 0) { sim.Mech.SiteAlert = null; Resolve(sim, a); }
            else sim.Mech.SiteAlert = a with { Timer = t };
        }
        StepFight(sim);
        sim.Mech.Tick25 += dt;
        if (sim.Mech.Tick25 >= 1f) { Service(sim, sim.Mech.Tick25); sim.Mech.Tick25 = 0; }
        if (sim.Mech.NetworkDay != sim.Day)
        {
            if (sim.Mech.NetworkDay >= 0) OnNewDay(sim);
            sim.Mech.NetworkDay = sim.Day;
        }
    }
}
