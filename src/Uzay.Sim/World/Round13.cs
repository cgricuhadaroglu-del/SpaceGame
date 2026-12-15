using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;

namespace Uzay.Sim.World;

/// <summary>
/// Parça yükseltme zincirleri (görev 283-284, 313): aynı kategori ve aynı ayak izindeki bir üst kademe.
/// Tasarım bozulmaz: yalnız aynı genişlik/yükseklikte parça yerine geçer. Kilitli kademe atlanmaz.
/// </summary>
public static class Upgrades
{
    public static readonly string[][] Chains =
    {
        new[] { "cannon", "cannon_t2", "cannon_t3", "plasma_t4", "void_lance" },
        new[] { "laser", "laser_t2", "laser_t3", "laser_t4" },
        new[] { "missile_rack", "missile_t3", "missile_t5" },
        new[] { "turret_heavy", "turret_plasma", "turret_nova" },
        new[] { "reactor_large", "reactor_fusion" },
        new[] { "shield_generator", "shield_t2", "shield_t3", "shield_t4" },
        // 17. tur (görev 377-381, 421-423): taret, hafif taret, nokta savunma, şarapnel, geniş zırh, motor
        new[] { "turret", "turret_t4" },
        new[] { "turret_light", "turret_light_t3" },
        new[] { "point_defense", "pd_heavy" },
        new[] { "flak_cannon", "flak_t3" },
        new[] { "scatter_cannon", "scatter_t3" },
        new[] { "gatling", "gatling_t4" },
        new[] { "sniper_cannon", "sniper_t4" },
        new[] { "pulse_laser", "pulse_laser_t4" },
        new[] { "armor_plate_wide", "armor_wide_t4" },
        new[] { "engine_medium", "engine_medium_t3" },
        new[] { "armor_plate", "armor_reactive", "armor_nanite", "armor_t5" },
    };

    /// <summary>Yükseltme ücreti: fiyat farkı + yeni parçanın %15'i işçilik.</summary>
    public const float Fee = 0.15f;

    /// <summary>Açık olan en yüksek sonraki kademe (yoksa null).</summary>
    public static PartDef? Next(Simulation sim, GameCatalog cat, PartDef d)
    {
        foreach (var chain in Chains)
        {
            int i = Array.IndexOf(chain, d.Id);
            if (i < 0) continue;
            PartDef? best = null;
            for (int k = i + 1; k < chain.Length; k++)
            {
                if (!cat.Parts.TryGetValue(chain[k], out var n) || n.Width != d.Width || n.Height != d.Height || n.Category != d.Category) continue;
                if (Research.PartLocked(sim, n.Id)) break;
                best = n;
            }
            return best;
        }
        return null;
    }

    /// <summary>Yükseltme planı. Skipped: güç yetmediği için bekletilen değişim sayısı (görev 329-330).</summary>
    public sealed record Plan(Blueprint Blueprint, int Swaps, float Cost, float PowerBefore = 0, float PowerAfter = 0, int Skipped = 0);

    /// <summary>
    /// Tasarımın yükseltilmiş hâli. Değişen parça yoksa null. Güç güvenli (görev 330): yükseltme güç açığı
    /// doğuracaksa önce reaktör yükseltmeleri tutulur, sonra en çok güç isteyen değişimler geri alınır.
    /// </summary>
    public static Plan? For(Simulation sim, GameCatalog cat, ShipDesign d)
    {
        var orig = d.Blueprint.Parts;
        var target = new string?[orig.Count];
        for (int i = 0; i < orig.Count; i++)
            if (cat.Parts.TryGetValue(orig[i].Part, out var def) && Next(sim, cat, def) is { } n) target[i] = n.Id;
        if (target.All(t => t is null)) return null;

        float powerBefore = d.Stats.PowerBalance;
        float Balance() =>
            orig.Select((pl, i) => cat.Parts.TryGetValue(target[i] ?? pl.Part, out var pd) ? pd.PowerOutput - pd.PowerDraw : 0).Sum();
        int skipped = 0;
        // güç açığı: en çok ek güç isteyen değişimi geri al (reaktör değişimleri hep kalır)
        while (Balance() < 0 && powerBefore >= 0)
        {
            int worst = -1; float worstDelta = 0;
            for (int i = 0; i < orig.Count; i++)
            {
                if (target[i] is not { } t) continue;
                var a = cat.Parts[orig[i].Part]; var b = cat.Parts[t];
                float delta = (b.PowerDraw - b.PowerOutput) - (a.PowerDraw - a.PowerOutput);
                if (delta > worstDelta) { worstDelta = delta; worst = i; }
            }
            if (worst < 0) break;
            target[worst] = null;
            skipped++;
        }
        if (target.All(t => t is null)) return null;

        int swaps = 0; float cost = 0;
        var parts = new List<PartPlacement>();
        for (int i = 0; i < orig.Count; i++)
        {
            if (target[i] is { } t)
            {
                var a = cat.Parts[orig[i].Part]; var b = cat.Parts[t];
                swaps++;
                cost += MathF.Max(0, b.Price - a.Price) + b.Price * Fee;
                parts.Add(orig[i] with { Part = t });
            }
            else parts.Add(orig[i]);
        }
        string baseId = d.Blueprint.Id.Split('+')[0];
        // kimlik belirlenimci olsun: string hash süreçten sürece değişir, bu yüzden FNV kullan
        uint h = 2166136261;
        foreach (var p in parts) foreach (char c in p.Part) h = (h ^ c) * 16777619;
        string id = baseId + "+u" + h.ToString("x8");
        return new Plan(d.Blueprint with { Id = id, Parts = parts }, swaps, MathF.Round(cost), powerBefore, Balance(), skipped);
    }

    /// <summary>Filo gemisini yükselt (istasyonda). Can oranı ve emirler korunur.</summary>
    public static TradeResult Apply(Simulation sim, GameCatalog cat, Ship s)
    {
        if (sim.PlayerShip is not { } p || sim.DockedStation(p) is null) return TradeResult.NotDocked;
        if (s.Ai != AiKind.Wingman) return TradeResult.NoMarket;
        if (For(sim, cat, s.Design) is not { } plan) return TradeResult.NoMarket;
        if (plan.Cost > sim.Credits) return TradeResult.NotEnoughCredits;
        var built = ShipBuilder.Build(plan.Blueprint, cat);
        if (built.Design is not { } nd) return TradeResult.NoMarket;
        sim.Credits -= plan.Cost;
        float hpRatio = s.HullHp / MathF.Max(1, s.HullMax);
        var n = Fleet.Add(sim, nd, s.Position, s.Style);
        n.Group = s.Group; n.Risk = s.Risk; n.RetreatAt = s.RetreatAt; n.Kills = s.Kills; n.SellAt = s.SellAt;
        n.Angle = s.Angle; n.CustomName = s.CustomName; n.Battles = s.Battles; n.Order = s.Order; n.FleetSlot = s.FleetSlot;
        n.HullHp = n.HullMax * hpRatio;
        sim.Remove(s);
        Career.Add(sim, "upgrades", plan.Swaps);
        return TradeResult.Ok;
    }

    /// <summary>Tüm filo (görev 313): parası yettiği kadar sırayla. Dönen: yükseltilen gemi sayısı.</summary>
    public static int ApplyAll(Simulation sim, GameCatalog cat)
    {
        int n = 0;
        foreach (var s in Fleet.Members(sim).ToList())
            if (Apply(sim, cat, s) == TradeResult.Ok) n++;
        return n;
    }

    public static float CostAll(Simulation sim, GameCatalog cat) =>
        Fleet.Members(sim).Sum(s => For(sim, cat, s.Design)?.Cost ?? 0);
}

/// <summary>Komutan yetenekleri (görev 307-310, 319): filo çapında kısa süreli emir, teknolojiyle açılır.</summary>
public static class Abilities
{
    public sealed record Def(string Id, string Tech, float Duration, float Cooldown);

    public static readonly Def[] Defs =
    {
        new("barrage", "t_tactics", 8, 90),
        new("shield_wall", "t_shields", 8, 90),
        new("evasive", "t_command", 6, 75),
    };

    public const float BarrageDamage = 1.3f, WallShield = 1.5f, EvadeBonus = 0.15f;

    public static bool Unlocked(Simulation sim, Def d) => sim.Mech.ResearchAll || Research.Has(sim, d.Tech);

    public static float CooldownOf(Simulation sim, string id) => sim.Mech.AbilityCd.GetValueOrDefault(id);

    public static bool Active(Simulation sim, string id) => sim.Mech.AbilityActive == id && sim.Mech.AbilityLeft > 0;

    public static TradeResult Use(Simulation sim, string id)
    {
        var d = Defs.FirstOrDefault(x => x.Id == id);
        if (d is null || sim.PlayerShip is null) return TradeResult.NoMarket;
        if (!Unlocked(sim, d)) return TradeResult.NeedsResearch;
        if (CooldownOf(sim, id) > 0 || sim.Mech.AbilityLeft > 0) return TradeResult.Busy;
        sim.Mech.AbilityActive = id;
        sim.Mech.AbilityLeft = d.Duration;
        sim.Mech.AbilityCd[id] = d.Cooldown;
        Career.Add(sim, "abilities");
        return TradeResult.Ok;
    }

    public static void Step(Simulation sim, float dt)
    {
        if (sim.Mech.AbilityLeft > 0) sim.Mech.AbilityLeft = MathF.Max(0, sim.Mech.AbilityLeft - dt);
        foreach (var k in sim.Mech.AbilityCd.Keys.ToList())
            sim.Mech.AbilityCd[k] = MathF.Max(0, sim.Mech.AbilityCd[k] - dt);
    }

    /// <summary>Kare başı etki (Round7.Apply içinde, çarpanlar sıfırlandıktan sonra).</summary>
    public static void Apply(Simulation sim)
    {
        var mine = Fleet.Members(sim).ToList();
        if (sim.PlayerShip is { } p) mine.Add(p);
        foreach (var s in mine) s.EvadeBonus = 0;
        if (sim.Mech.AbilityLeft <= 0) return;
        foreach (var s in mine)
            switch (sim.Mech.AbilityActive)
            {
                case "barrage": s.DamageBonus *= BarrageDamage; break;
                case "shield_wall": s.ShieldBonus *= WallShield; break;
                case "evasive": s.EvadeBonus = EvadeBonus; break;
            }
    }

    /// <summary>Doktrin ve yetenek birlikte: Round7.Apply çağırır.</summary>
    public static void ApplyAll(Simulation sim) { Apply(sim); Round17.Apply(sim); Round19.Apply(sim); Round21.Apply(sim); TechWeb.Apply(sim); }
}

/// <summary>
/// 13. tur (görev 277-301) ve 14. tur savaş kuralları: korsanların çağla güçlenmesi, seçkin korsan ve ganimeti,
/// arkadan vuruş, baskı ateşi, ray topu zırh delme, plazma yanığı, nova zinciri, akıllı füze, savaş araştırma puanı.
/// </summary>
public static class Round13
{
    public const float ThreatPerEra = 0.1f, ToughPerEra = 0.15f, EliteBase = 0.08f, ElitePerEra = 0.04f;
    public const float EliteDamage = 1.25f, EliteTough = 1.4f;
    public const float RearBonus = 1.15f, RailArmor = 1.3f, BurnShare = 0.15f, BurnTime = 3f, NovaArc = 0.35f, NovaRange = 24f;
    public const float SuppressDecay = 0.25f, SuppressSlow = 0.3f, PatrolPerEra = 0.12f;

    /// <summary>Korsan tehdit düzeyi: oyuncunun çağı (görev 280, 311-312). Çağ 1 = 0.</summary>
    public static int ThreatLevel(Simulation sim) => Research.Era(sim) - 1;

    /// <summary>Yeni doğan düşmanı ölçekle (bir kez). Belirlenimci seçkin zarı.</summary>
    public static void Scale(Simulation sim, Ship s)
    {
        if (s.Scaled) return;
        s.Scaled = true;
        if (s.TowerOf is not null) return;
        int lvl = ThreatLevel(sim);
        if (s.Faction == 0 && s.Ai == AiKind.Patrol) // cumhuriyet devriyesi de çağla güçlenir (görev 391)
        {
            s.Threat = 1f + PatrolPerEra * lvl;
            s.Toughness = 1f + PatrolPerEra * lvl;
            return;
        }
        if (s.Faction != 1) return;
        s.Threat = 1f + ThreatPerEra * lvl;
        s.Toughness = 1f + ToughPerEra * lvl;
        if (s.Ai is AiKind.Pirate or AiKind.Patrol && sim.CurrentSystem.Danger >= 1)
        {
            uint h = unchecked((uint)(s.Id * 2654435761u) ^ (uint)sim.Galaxy.Seed * 40503u);
            if ((h % 1000) / 1000f < EliteBase + ElitePerEra * lvl)
            {
                s.Elite = true;
                s.Threat *= EliteDamage;
                s.Toughness *= EliteTough;
                Round15.RollTrait(sim, s);
                Round21.MaybeWarlord(sim, s);
            }
        }
    }

    /// <summary>İsabet çarpanı (TryHit içinde, ApplyHit'ten önce).</summary>
    public static float HitFactor(Simulation sim, Projectile p, Ship ship, int part)
    {
        float k = 1f / MathF.Max(0.1f, ship.Toughness);
        // arkadan vuruş (görev 291): mermi geminin baktığı yöne doğru gidiyorsa motor tarafından gelmiştir
        if (p.Velocity.LengthSquared() > 1f)
        {
            var fwd = new Vector2(MathF.Cos(ship.Angle), MathF.Sin(ship.Angle));
            if (Vector2.Dot(Vector2.Normalize(p.Velocity), fwd) > 0.5f) k *= Round15.RearBonus(sim, p);
        }
        // ray topu zırh deler (görev 296)
        k *= Round15.HitFactor(sim, p, ship);
        k *= Round17.DroneFactor(sim, p, ship);
        k *= Round21.StarHit(sim, p);
        k *= Round21.DefenseFactor(ship);
        k *= TechWeb.HitFactor(sim, p, ship); // doktrin ağı: rol zırhı, dron hasarı
        if (p.Rail && part >= 0 && part < ship.Design.Parts.Count && ship.Design.Parts[part].Def.Category == PartCategory.Armor) k *= RailArmor;
        return k;
    }

    /// <summary>İsabet sonrası (görev 292, 294, 295): baskı, plazma yanığı, nova zinciri.</summary>
    public static void AfterHit(Simulation sim, Projectile p, Ship ship, Vector2 at, float dmg)
    {
        float hard = Round15.HardenedFactor(sim, ship);
        ship.Suppression = MathF.Min(1f, ship.Suppression + hard * dmg / MathF.Max(20f, ship.HullMax * 0.2f));
        if (p.Plasma) { ship.BurnTimer = BurnTime; ship.BurnDps = MathF.Max(ship.BurnDps, hard * dmg * BurnShare); }
        if (p.Nova)
        {
            Ship? best = null; float bd = NovaRange * NovaRange;
            foreach (var o in sim.Ships)
            {
                if (o == ship || o.Destroyed || o.Faction == p.Faction || o.Ai == AiKind.Trader) continue;
                float d = Vector2.DistanceSquared(o.Position, at);
                if (d < bd) { bd = d; best = o; }
            }
            if (best is not null)
            {
                best.LastHitBy = p.OwnerId;
                CombatModel.ApplyHit(sim, best, best.Position, -1, dmg * NovaArc, DamageType.Energy, "nova_arc");
                sim.Mech.NovaArcs.Add((at, best.Position));
            }
        }
    }

    /// <summary>Akıllı füze (görev 293): hedefi ölen sürü füzesi en yakın düşmana döner.</summary>
    public static void Retarget(Simulation sim, Projectile p)
    {
        if (!p.Smart || p.Homing <= 0) return;
        if (p.HomingTargetId is int t && sim.FindShip(t) is { Destroyed: false }) return;
        Ship? best = null; float bd = 60f * 60f;
        foreach (var o in sim.Ships)
        {
            if (o.Destroyed || o.Faction == p.Faction || o.Ai == AiKind.Trader || o.Disabled) continue;
            float d = Vector2.DistanceSquared(o.Position, p.Position);
            if (d < bd) { bd = d; best = o; }
        }
        p.HomingTargetId = best?.Id;
    }

    /// <summary>Atış hızı çarpanı (baskı altında yavaş).</summary>
    public static float CooldownFactor(Ship s) => 1f + SuppressSlow * s.Suppression;

    /// <summary>Düşman düşünce (Veterans.OnDestroyed): araştırma puanı ve seçkin ganimeti (görev 282, 317).</summary>
    public static void OnKill(Simulation sim, Ship dead)
    {
        if (dead.Faction == 0) return;
        float pts = 0.3f * (1 + dead.Design.Hull.SizeClass) * (dead.Elite ? 3 : 1);
        sim.Mech.ResearchExtra += pts;
        if (!dead.Elite) return;
        Career.Add(sim, "elites");
        Round15.Bounty(sim);
        Round21.OnEliteKill(sim, dead);
        int era = Research.Era(sim);
        uint h = unchecked((uint)(dead.Id * 2246822519u) ^ (uint)sim.Galaxy.Seed);
        int tier = Math.Clamp(era + ((h % 4) == 0 ? 1 : 0), 2, Research.MaxEra);
        var pool = Research.Techs.Where(t => t.Era == tier).SelectMany(t => t.Parts).Distinct().ToList();
        if (pool.Count == 0) return;
        string part = pool[(int)(h / 7 % (uint)pool.Count)];
        sim.Inventory[part] = sim.Inventory.GetValueOrDefault(part) + 1;
        sim.Mech.LastEliteLoot = part;
    }

    /// <summary>Kare adımı (Round11.Step'ten).</summary>
    public static void Step(Simulation sim, float dt)
    {
        foreach (var s in sim.Ships)
        {
            if (!s.Scaled) Scale(sim, s);
            if (s.Suppression > 0) s.Suppression = MathF.Max(0, s.Suppression - SuppressDecay * dt);
        }
        Abilities.Step(sim, dt);
        Round15.Step(sim, dt);
        Round17.Step(sim, dt);
        Round19.Step(sim, dt);
        Round21.Step(sim, dt);
        Round25.Step(sim, dt);
        sim.Mech.Tick13 += dt;
        if (sim.Mech.Tick13 < 0.5f) return;
        float tick = sim.Mech.Tick13;
        sim.Mech.Tick13 = 0;
        // plazma yanığı: kalkan inikse gövdeye
        foreach (var s in sim.Ships.ToList())
        {
            if (s.BurnTimer <= 0 || s.Destroyed) continue;
            s.BurnTimer -= tick;
            if (s.Shield <= 0) CombatModel.ApplyHit(sim, s, s.Position, -1, s.BurnDps * tick, DamageType.Energy, "plasma_burn");
            if (s.BurnTimer <= 0) s.BurnDps = 0;
        }
        ResearchQueue.Step(sim);
    }
}

/// <summary>
/// Araştırma sırası, ilham, tersine mühendislik, cumhuriyetten teknoloji alımı (görev 284-290, 300, 315).
/// </summary>
public static class ResearchQueue
{
    public const float EurekaCut = 0.3f, ReverseCut = 0.25f, TradePerPoint = 45f, TradeRep = 40f;

    /// <summary>Teknolojinin bu oyundaki bedeli (ilham ve tersine mühendislik indirimiyle).</summary>
    public static float Cost(Simulation sim, TechDef t) =>
        MathF.Round(t.Cost * Research.EraCost[t.Era] * (sim.Mech.Eureka.Contains(t.Id) ? 1 - EurekaCut : 1) * (sim.Mech.Reversed.Contains(t.Id) ? 1 - ReverseCut : 1));

    public static void Toggle(Simulation sim, string id)
    {
        if (!sim.Mech.ResearchQueue.Remove(id) && !Research.Has(sim, id)) sim.Mech.ResearchQueue.Add(id);
    }

    /// <summary>Sıradaki ilk uygun teknolojiyi puan yetince öğren; ayrıca "alınabilir" bildirimi.</summary>
    public static void Step(Simulation sim)
    {
        sim.Mech.ResearchQueue.RemoveAll(id => Research.Has(sim, id));
        foreach (var id in sim.Mech.ResearchQueue.ToList())
        {
            var t = Research.Techs.FirstOrDefault(x => x.Id == id);
            if (t is null || !Research.Available(sim, t)) continue;
            if (Research.Learn(sim, id) == TradeResult.Ok) { sim.Mech.ResearchQueue.Remove(id); sim.Mech.LastTech = id; }
            break; // sıra: ilk uygun olan beklenir
        }
        // alınabilir teknoloji bildirimi (görev 300): bir kez
        if (sim.Mech.ResearchQueue.Count == 0)
        {
            float pts = Research.Points(sim);
            var ready = Research.Techs.Where(t => Research.Available(sim, t) && Cost(sim, t) <= pts).OrderBy(t => Cost(sim, t)).FirstOrDefault();
            if (ready is not null && sim.Mech.NotifiedTech != ready.Id) { sim.Mech.NotifiedTech = ready.Id; sim.Mech.LastAffordable = ready.Id; }
        }
    }

    /// <summary>İlham (görev 286): benzersiz olay ya da anomali bir teknolojiye %30 indirim verir.</summary>
    public static void Eureka(Simulation sim)
    {
        var pool = Research.Techs.Where(t => !Research.Has(sim, t.Id) && !sim.Mech.Eureka.Contains(t.Id) && t.Era <= Research.Era(sim) + 1).ToList();
        if (pool.Count == 0) return;
        var t = pool[(int)((uint)unchecked(sim.Galaxy.Seed * 31 + sim.Mech.Eureka.Count * 7919) % (uint)pool.Count)];
        sim.Mech.Eureka.Add(t.Id);
        sim.Mech.LastEureka = t.Id;
    }

    /// <summary>Tersine mühendislik (görev 287): araştırılmamış teknolojiye bağlı parçayı söküp incele.</summary>
    public static TradeResult Reverse(Simulation sim, string partId)
    {
        if (sim.Inventory.GetValueOrDefault(partId) <= 0) return TradeResult.NoMarket;
        var t = Research.UnlockerOf(partId);
        if (t is null || Research.Has(sim, t.Id) || sim.Mech.Reversed.Contains(t.Id)) return TradeResult.NoMarket;
        sim.Inventory[partId]--;
        if (sim.Inventory[partId] <= 0) sim.Inventory.Remove(partId);
        sim.Mech.Reversed.Add(t.Id);
        Career.Add(sim, "reversed");
        return TradeResult.Ok;
    }

    /// <summary>Envanterde tersine mühendisliğe uygun parçalar.</summary>
    public static IEnumerable<string> Reversible(Simulation sim) =>
        sim.Inventory.Where(kv => kv.Value > 0 && Research.UnlockerOf(kv.Key) is { } t && !Research.Has(sim, t.Id) && !sim.Mech.Reversed.Contains(t.Id)).Select(kv => kv.Key);

    /// <summary>Dost cumhuriyetten teknoloji satın al (görev 290; karar: teknoloji ticaretle de gelir).</summary>
    public static float TradePrice(Simulation sim, TechDef t) => MathF.Round(Cost(sim, t) * TradePerPoint);

    public static string? Seller(Simulation sim)
    {
        if (sim.PlayerShip is not { } p || sim.DockedStation(p) is null) return null;
        var r = Reputation.RepublicOf(sim, sim.CurrentSystem);
        return r is not null && Reputation.Get(sim, r) >= TradeRep ? r : null;
    }

    public static TradeResult Buy(Simulation sim, string id)
    {
        var t = Research.Techs.FirstOrDefault(x => x.Id == id);
        if (t is null || !Research.Available(sim, t)) return TradeResult.NoMarket;
        if (sim.PlayerShip is not { } p || sim.DockedStation(p) is null) return TradeResult.NotDocked;
        if (Seller(sim) is null) return TradeResult.NeedsTrust;
        float price = TradePrice(sim, t);
        if (sim.Credits < price) return TradeResult.NotEnoughCredits;
        sim.Credits -= price;
        sim.Mech.Techs.Add(id);
        Career.Add(sim, "techs");
        Career.Add(sim, "techs_bought");
        sim.Mech.LastTech = id;
        return TradeResult.Ok;
    }
}
