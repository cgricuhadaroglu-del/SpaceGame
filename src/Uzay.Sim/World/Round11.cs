using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Combat;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;

namespace Uzay.Sim.World;

/// <summary>Elektronik karıştırıcı (görev 234): sağlam "ecm" etiketli parça başına +%15 sıyırma, en çok +%25.</summary>
public static class Ecm
{
    public const float PerPart = 0.15f, Max = 0.25f;

    public static float Evade(Ship s)
    {
        float e = 0;
        for (int i = 0; i < s.PartHp.Length; i++)
            if (s.PartHp[i] > 0 && s.Design.Parts[i].Def.HasTag("ecm")) e += PerPart;
        return MathF.Min(Max, e);
    }
}

/// <summary>Grup hedef önceliği (görev 229): 0 en yakın, 1 en büyük, 2 en zayıf (canı en az).</summary>
public static class TargetPriority
{
    public static readonly string[] Keys = { "PRIO_NEAREST", "PRIO_BIGGEST", "PRIO_WEAKEST" };
    public const float Reach = 140f;

    public static int Of(Simulation sim, int group) =>
        group > 0 && group < sim.Mech.GroupPriority.Count ? sim.Mech.GroupPriority[group] : 0;

    public static void Cycle(Simulation sim, int group)
    {
        while (sim.Mech.GroupPriority.Count <= Groups.Max) sim.Mech.GroupPriority.Add(0);
        sim.Mech.GroupPriority[group] = (sim.Mech.GroupPriority[group] + 1) % Keys.Length;
    }

    /// <summary>YZ'den sonra: savaşan grup gemisinin hedefini önceliğe göre değiştir.</summary>
    public static void Apply(Simulation sim)
    {
        if (sim.Mech.GroupPriority.Count == 0) return;
        foreach (var s in Fleet.Members(sim))
        {
            int pr = Of(sim, s.Group);
            if (pr == 0 || s.Control.TargetId is null || s.MaxWeaponRange <= 0 || Stances.Of(sim, s.Group) == 3) continue;
            // Grup önceliği yalnız otomatik hedef seçimi içindir.
            if (s.Disabled || s.FleetState == FleetState.Retreating || s.Order == FleetOrder.GateRetreat ||
                (s.Order == FleetOrder.Attack && s.OrderTarget != 0) ||
                (sim.Mech.FocusFire && sim.PlayerShip is { } p && s.Control.TargetId == (p.Control.TargetId ?? p.CurrentTargetId))) continue;
            Ship? best = null; float bestScore = float.MinValue;
            foreach (var o in sim.Ships)
            {
                if (o.Destroyed || o.Faction == s.Faction || o.Disabled || o.Ai is AiKind.Trader) continue;
                if (Vector2.Distance(o.Position, s.Position) > Reach) continue;
                float score = pr == 1 ? o.Design.Hull.SizeClass * 1000 + o.HullMax : -(o.HullHp + o.Shield);
                if (score > bestScore) { bestScore = score; best = o; }
            }
            if (best is not null && best.Id != s.Control.TargetId) FleetAi.Fight(s, best);
        }
    }
}

/// <summary>Gemiyi koru emri (görev 228): eskort belirli bir filo gemisinin (ör. taşıyıcı) yanında kalır, ona yaklaşanı vurur.</summary>
public static class Protect
{
    public const float Guard = 90f;

    public static bool Set(Simulation sim, Ship escort, Ship ward)
    {
        if (escort == ward || ward.Ai != AiKind.Wingman || escort.MaxWeaponRange <= 0) return false;
        escort.Order = FleetOrder.Protect; escort.OrderTarget = ward.Id; escort.HoldAtStation = false; escort.FleetState = FleetState.Working;
        return true;
    }

    /// <summary>FleetAi içinden çağrılır.</summary>
    public static void Think(Ship ship, Simulation sim)
    {
        if (sim.FindShip(ship.OrderTarget) is not { Destroyed: false } ward) { ship.Order = FleetOrder.Escort; return; }
        var threat = CombatModel.FindNearestHostile(ward, sim, Guard + ward.Design.Radius);
        if (threat is not null) { FleetAi.Fight(ship, threat); return; }
        ship.Control.TargetId = null; ship.Control.Fire = false;
        var back = -new Vector2(MathF.Cos(ward.Angle), MathF.Sin(ward.Angle));
        var side = new Vector2(-back.Y, back.X);
        float r = ward.Design.Radius + ship.Design.Radius + 6f;
        var spot = ward.Position + side * ((ship.FleetSlot % 2 == 0 ? 1 : -1) * r) + back * (r * 0.3f);
        FleetAi.FollowPoint(ship, spot, ward.Velocity);
    }
}

/// <summary>Sonda (görev 241): istasyondan alınır, bilinen komşu bir sistemi uzaktan keşfeder.</summary>
public static class Probes
{
    public const float Price = 180f;

    public static TradeResult Buy(Simulation sim, Ship player)
    {
        if (sim.DockedStation(player) is null) return TradeResult.NotDocked;
        float price = MathF.Round(Price * Reputation.BuyFactor(sim));
        if (sim.Credits < price) return TradeResult.NotEnoughCredits;
        sim.Credits -= price;
        sim.Mech.Probes++;
        return TradeResult.Ok;
    }

    /// <summary>Hedef: gezilmemiş, gezilmiş bir sisteme komşu sistem.</summary>
    public static bool CanTarget(Simulation sim, int sys) =>
        !sim.Galaxy[sys].Visited && sim.Galaxy.Neighbors(sys).Any(n => sim.Galaxy[n].Visited);

    public static bool Launch(Simulation sim, int sys)
    {
        if (sim.Mech.Probes <= 0 || !CanTarget(sim, sys)) return false;
        sim.Mech.Probes--;
        var s = sim.Galaxy[sys];
        s.Visited = true; s.Known = true;
        foreach (var n in sim.Galaxy.Neighbors(sys)) sim.Galaxy[n].Known = true;
        Codex.OnEnterSystem(sim, s);
        Derelicts.Generate(sim, s);
        Career.Add(sim, "probes");
        sim.Mech.LastProbe = s.Name;
        return true;
    }
}

/// <summary>Gezgin tüccar (görev 239): bazı sistemlerde nadir parça satan gemi; yanına gelip T ile alınır.</summary>
public static class Merchants
{
    public const float Chance = 0.12f, Reach = 30f, Markup = 1.6f;

    public static void OnEnter(Simulation sim)
    {
        var sys = sim.CurrentSystem;
        sim.Mech.Merchant = null;
        var rng = new Random(unchecked(sim.Galaxy.Seed * 151 + sys.Id * 37 + sim.Day * 7));
        if (rng.NextDouble() >= Chance || sys.Stations.Count == 0 && sys.Danger == 0) return;
        string part = Exploration10.RareParts[rng.Next(Exploration10.RareParts.Length)];
        float a = (float)(rng.NextDouble() * MathF.Tau), r = 120 + (float)rng.NextDouble() * 160;
        var pos = sys.StarPosition + new Vector2(MathF.Cos(a), MathF.Sin(a)) * r;
        sim.Mech.Merchant = new Merchant(sys.Id, pos.X, pos.Y, part, 0);
    }

    public static Merchant? Near(Simulation sim, Ship p) =>
        sim.Mech.Merchant is { } m && m.System == sim.CurrentSystem.Id && m.Sold < 2 && Vector2.Distance(new Vector2(m.X, m.Y), p.Position) < Reach ? m : null;

    public static float PriceOf(Simulation sim, string part, float basePrice) => MathF.Round(basePrice * Markup);

    public static TradeResult Buy(Simulation sim, Ship p, float basePrice)
    {
        if (Near(sim, p) is not { } m) return TradeResult.NotDocked;
        float price = PriceOf(sim, m.Part, basePrice);
        if (sim.Credits < price) return TradeResult.NotEnoughCredits;
        sim.Credits -= price;
        sim.Inventory[m.Part] = sim.Inventory.GetValueOrDefault(m.Part) + 1;
        sim.Mech.Merchant = m with { Sold = m.Sold + 1 };
        Career.Add(sim, "merchant_buys");
        return TradeResult.Ok;
    }
}

/// <summary>Savaş yardımcıları (görev 230, 231, 235, 245).</summary>
public static class Combat11
{
    public const float AutoRetreatAt = 0.3f, DamageControlRate = 0.02f, ReinforceAt = 0.5f;

    /// <summary>Amiral gemisi %30 altına inince filo bir kez geri çekilir (ayar).</summary>
    public static void AutoRetreat(Simulation sim)
    {
        if (!sim.Mech.AutoRetreat || sim.Battle is null || sim.PlayerShip is not { } p) { if (sim.Battle is null) sim.Mech.AutoRetreatDone = false; return; }
        if (sim.Mech.AutoRetreatDone || p.HullHp > p.HullMax * AutoRetreatAt || Fleet.Count(sim) == 0) return;
        sim.Mech.AutoRetreatDone = true;
        Fleet.RetreatAll(sim);
        sim.Mech.LastAutoRetreat = true;
    }

    /// <summary>Savaş dışında hasar kontrolü: yarı hasarlı (yok olmamış) parçalar saniyede %2 toparlar.</summary>
    public static void DamageControl(Simulation sim)
    {
        bool dc = Research.Has(sim, "t_damage_control"); // hasar kontrol ekipleri (görev 337): iki kat, savaşta da yarım hızla
        if (sim.Battle is not null && !dc) return;
        float rate = DamageControlRate * (dc ? (sim.Battle is null ? 2f : 0.5f) : 1f);
        foreach (var s in sim.Ships)
        {
            if (s.Faction != 0 || s.Destroyed || s.Ai is AiKind.Drone) continue;
            for (int i = 0; i < s.PartHp.Length; i++)
            {
                float max = s.Design.Parts[i].Def.Hp;
                if (s.PartHp[i] > 0 && s.PartHp[i] < max) s.PartHp[i] = MathF.Min(max, s.PartHp[i] + max * rate);
            }
        }
    }

    /// <summary>Akın takviyesi: tehlike 2+ sistemde akının yarısı düşünce bir kez ikinci dalga gelir.</summary>
    public static void Reinforce(Simulation sim)
    {
        if (sim.CurrentSystem.Danger < 2 || sim.PlayerShip is not { } p) return;
        foreach (var b in sim.Mech.Bands.ToList())
        {
            if (b.Broken || b.Size < 6 || sim.Mech.Reinforced.Contains(b.Id)) continue;
            int alive = sim.Ships.Count(s => s.Band == b.Id && !s.Destroyed && !s.Disabled && !s.Routed);
            if (alive == 0 || alive > b.Size * ReinforceAt) continue;
            sim.Mech.Reinforced.Add(b.Id);
            var lead = sim.Ships.FirstOrDefault(s => s.Band == b.Id && !s.Destroyed) ?? p;
            var dir = lead.Position - p.Position;
            dir = dir.LengthSquared() < 1 ? new Vector2(1, 0) : Vector2.Normalize(dir);
            int made = Warbands.LaunchAt(sim, p.Position + dir * 260f, 3 + sim.CurrentSystem.Danger);
            sim.Mech.Reinforced.Add(sim.Mech.BandSerial); // takviye dalgası tekrar takviye çağırmaz
            if (made > 0) sim.Mech.LastReinforce = made;
            break;
        }
    }

    /// <summary>İstasyonda otomatik cephane (ayar): yanaşınca yakındaki filo gemilerinin cephanesi ücretle dolar.</summary>
    public static void AutoResupply(Simulation sim)
    {
        if (!sim.Mech.AutoResupply || sim.PlayerShip is not { } p || sim.DockedStation(p) is not { } st || Law.Refused(sim)) return;
        foreach (var s in Fleet.Members(sim).Append(p))
        {
            if (Vector2.Distance(s.Position, st.Position) > st.Def.Radius + 40f) continue;
            // Unpack paid-for reserves before billing automatic station service.
            while (Ordnance.Reload(s)) { }
            int need = s.AmmoMax - s.Ammo;
            if (need <= 0) continue;
            int afford = (int)MathF.Min(need, MathF.Floor(sim.Credits / Resupply.PricePerRound));
            if (afford <= 0) return;
            sim.Credits -= afford * Resupply.PricePerRound;
            s.Ammo += afford;
        }
    }
}

/// <summary>Keşif günlüğü (görev 237) ve sistem keşif yıldızları (görev 238).</summary>
public static class Journal
{
    public const int Max = 80;

    public static void Add(Simulation sim, string kind, string arg)
    {
        string line = $"{sim.Day}|{kind}|{arg}";
        var j = sim.Mech.Journal;
        if (j.Count > 0 && j[^1] == line) return;
        j.Add(line);
        if (j.Count > Max) j.RemoveAt(0);
    }

    /// <summary>0-3 yıldız: gezildi, tüm gezegenler tarandı, bekleyen keşif (anomali, enkaz, kalıntı, kazazede) kalmadı.</summary>
    public static int Stars(Simulation sim, StarSystem s)
    {
        if (!s.Visited) return 0;
        int n = 1;
        if (s.Planets.Count == 0 || Enumerable.Range(0, s.Planets.Count).All(i => Surveys.Done(sim, s.Id, i))) n++;
        bool pending = sim.Mech.Anomalies.Any(a => a.System == s.Id && !a.Scanned)
                       || sim.Mech.Derelicts.Any(d => d.System == s.Id && !d.Done)
                       || sim.Mech.Castaways.Any(c => c.System == s.Id && !c.Done)
                       || s.Ruin is not null && !sim.Lore.Contains("ruin:" + s.Id);
        if (!pending) n++;
        return n;
    }

    /// <summary>Bu adımda üretilen olayları günlüğe yaz (arayüz bildirimleri sonradan temizler).</summary>
    public static void Collect(Simulation sim)
    {
        var m = sim.Mech;
        if (m.LastDerelict is { } d) Add(sim, "derelict", d);
        if (m.LastAncient is { } a) Add(sim, "ancient", a);
        if (m.LastTreasure is { } t) Add(sim, "treasure", t);
        if (m.LastCarto is { } c) Add(sim, "carto", c);
        if (m.LastFront is { } f && f.StartsWith("won")) Add(sim, "front", f);
        if (m.LastProbe is { } p) Add(sim, "probe", p);
        if (m.LastWormhole is { } w) Add(sim, "wormhole", w);
    }
}

/// <summary>Solucan deliği (görev 240): taranınca oyuncuyu ve yanındaki filoyu 3+ atlama ötedeki gezilmemiş sisteme fırlatır.</summary>
public static class Wormholes
{
    public const float Share = 0.3f;

    /// <summary>Anomali üretiminde: "gravity" yerine %30 solucan deliği.</summary>
    public static string Maybe(string kind, Random rng) => kind == "gravity" && rng.NextDouble() < Share ? "wormhole" : kind;

    public static int PickTarget(Simulation sim, int seed)
    {
        var from = sim.CurrentSystem.Id;
        var far = sim.Galaxy.Systems.Where(s => s.Id != from && !s.Visited && (sim.Galaxy.Path(from, s.Id)?.Count ?? 0) >= 3).ToList();
        if (far.Count == 0) far = sim.Galaxy.Systems.Where(s => s.Id != from && !s.Visited).ToList();
        if (far.Count == 0) return -1;
        return far[new Random(seed).Next(far.Count)].Id;
    }
}

/// <summary>11. tur adımları.</summary>
public static class Round11
{
    public static void OnEnter(Simulation sim) { Merchants.OnEnter(sim); Uniques.OnEnter(sim); Round17.OnEnter(sim); Round25.OnEnter(sim); }

    public static void Step(Simulation sim, float dt)
    {
        if (sim.Mech.PendingWormhole is int wt)
        {
            sim.Mech.PendingWormhole = null;
            sim.WarpTo(wt);
            sim.Mech.LastWormhole = sim.Galaxy[wt].Name;
            Career.Add(sim, "wormholes");
        }
        Combat11.AutoRetreat(sim);
        Uniques.Step(sim, dt);
        Round13.Step(sim, dt);
        Round31.Step(sim, dt);
        sim.Mech.Tick11 += dt;
        if (sim.Mech.Tick11 >= 1f)
        {
            sim.Mech.Tick11 = 0;
            Combat11.DamageControl(sim);
            Combat11.Reinforce(sim);
            Combat11.AutoResupply(sim);
            Research.StepLabs(sim, 1f);
        }
        Journal.Collect(sim);
    }
}
