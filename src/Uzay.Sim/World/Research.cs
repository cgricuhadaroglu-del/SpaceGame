namespace Uzay.Sim.World;

/// <summary>Teknoloji: kimlik, çağ (= açtığı kademe), bedel (araştırma puanı), açtığı parçalar ve gövdeler.</summary>
public sealed record TechDef(string Id, int Era, float Cost, string[] Parts, string[]? Hulls = null)
{
    public string[] HullIds => Hulls ?? Array.Empty<string>();
}

/// <summary>
/// Araştırma ve kademeler (görev 110-111; kullanıcı 13.12 11:42Z: silahlar tier tier, her şey teknolojiyle açılır).
/// 5 çağ = 5 kademe (T1-T5). T1 parça/gövde baştan açık; T2+ her parça ve gövde bir teknolojiye bağlıdır,
/// araştırılmadan dükkânda satılmaz, tersanede o gövde ya da parçayı taşıyan gemi alınmaz, editörde kilitli görünür.
/// Bir sonraki çağ, bulunulan çağdan <see cref="EraNeeds"/> teknoloji sonra açılır.
/// Puan keşiften gelir (tarama 3, sinyal 4, kalıntı 10, yazıt 6, keşif raporu 3, gezegen 2, bonus), ayrıca
/// istasyonda kredi yatırımı ve araştırma laboratuvarı parçası (lab etiketi) ile.
/// Elde edilmiş parçalar (envanter, ganimet, benzersiz ödül) kilitten etkilenmez.
/// </summary>
public static class Research
{
    public static readonly TechDef[] Techs =
    {
        // 1. çağ: destek teknolojileri
        new("t_sensors", 1, 10, Array.Empty<string>()),
        new("t_kits", 1, 10, Array.Empty<string>()),
        new("t_logistics", 1, 15, Array.Empty<string>()),
        new("t_tactics", 1, 15, Array.Empty<string>()),
        new("t_scout_drive", 1, 12, Array.Empty<string>()),
        // 2. çağ: T2
        new("t_flak", 2, 25, new[] { "flak_cannon", "point_defense" }),
        new("t_missiles", 2, 25, new[] { "missile_rack" }),
        new("t_reactive", 2, 25, new[] { "armor_reactive" }),
        new("t_shields", 2, 30, new[] { "shield_t2" }),
        new("t_command", 2, 30, Array.Empty<string>()),
        new("t_autoguns", 2, 28, new[] { "cannon_t2", "turret" }),
        new("t_optics", 2, 28, new[] { "laser_t2", "ecm_suite" }),
        new("t_gimbal", 2, 28, Array.Empty<string>()),
        new("t_supply", 2, 30, new[] { "supply_bay" }),
        new("t_tractor", 2, 26, new[] { "tractor_beam" }),
        new("t_colonization", 2, 30, Array.Empty<string>()),
        new("t_frigates", 2, 32, new[] { "repair_beam" }, new[] { "hull_frigate", "hull_freighter", "hull_destroyer" }),
        // 3. çağ: T3
        new("t_rail", 3, 50, new[] { "cannon_t3", "turret_heavy", "turret_light_t3", "flak_t3" }),
        new("t_beams", 3, 50, new[] { "laser_t3", "ion_cannon", "pd_heavy" }),
        new("t_torpedo", 3, 50, new[] { "torpedo_launcher", "missile_t3" }),
        new("t_thermal", 3, 40, new[] { "radiator_large" }),
        // 27-30. tur (C7): parça varyantları; parçaları veriden üretilir, teknoloji yalnız kilidi açar
        new("t_variants", 2, 30, Array.Empty<string>()),
        new("t_overcharge", 3, 45, Array.Empty<string>()),
        new("t_heavy_drive", 3, 45, new[] { "engine_large", "scanner_long", "engine_medium_t3" }),
        new("t_cruisers", 3, 55, Array.Empty<string>(), new[] { "hull_cruiser" }),
        new("t_carriers", 3, 55, new[] { "hangar" }),
        new("t_damage_control", 3, 45, Array.Empty<string>()),
        new("t_servos", 3, 45, Array.Empty<string>()),
        new("t_drone_wings", 3, 50, Array.Empty<string>()),
        new("t_shield_matrix", 3, 48, new[] { "shield_t3" }),
        // 4. çağ: T4
        new("t_plasma", 4, 80, new[] { "plasma_t4", "turret_plasma", "turret_t4" }),
        new("t_aegis", 4, 75, new[] { "shield_t4" }),
        new("t_nanite", 4, 70, new[] { "armor_nanite", "armor_wide_t4" }),
        new("t_power", 4, 70, new[] { "reactor_large" }),
        new("t_capital", 4, 85, Array.Empty<string>(), new[] { "hull_carrier" }),
        new("t_hardened", 4, 70, Array.Empty<string>()),
        new("t_targeting", 4, 75, Array.Empty<string>()),
        new("t_rapid_repair", 4, 70, Array.Empty<string>()),
        new("t_lances", 4, 75, new[] { "laser_t4" }),
        // 5. çağ: T5
        new("t_void", 5, 120, new[] { "void_lance" }),
        new("t_nova", 5, 130, new[] { "turret_nova" }),
        new("t_fusion", 5, 110, new[] { "reactor_fusion" }),
        new("t_titan", 5, 140, new[] { "armor_t5" }, new[] { "hull_battleship" }),
        new("t_swarm_drones", 5, 100, Array.Empty<string>()),
        new("t_swarm_missiles", 5, 110, new[] { "missile_t5" }),
        new("t_dreadnought", 5, 160, Array.Empty<string>(), new[] { "hull_dreadnought" }),
    };

    public const int Era2Needs = 3;
    public const int EraNeeds = 3, MaxEra = 5;

    /// <summary>Kredi yatırımı: istasyonda, çağ başına artan fiyatla 5 puan.</summary>
    public const float InvestPoints = 5f, InvestBase = 250f;
    /// <summary>Laboratuvar: lab etiketli sağlam parça başına dakikada 1 puan.</summary>
    public const float LabPerMinute = 1f;

    public static float Earned(Simulation sim) =>
        sim.Mech.ResearchExtra + Career.Get(sim, "scans") * 3 + Career.Get(sim, "signals") * 4 + Career.Get(sim, "ruins") * 10
        + Career.Get(sim, "inscriptions") * 6 + Career.Get(sim, "scout_reports") * 3 + Career.Get(sim, "planet_surveys") * 2 + sim.Mech.ResearchBonus;

    public static float Points(Simulation sim) => Earned(sim) - sim.Mech.ResearchSpent;

    public static bool Has(Simulation sim, string id) => sim.Mech.Techs.Contains(id);

    public static int Era(Simulation sim)
    {
        int era = 1;
        while (era < MaxEra && sim.Mech.Techs.Count(t => Techs.FirstOrDefault(x => x.Id == t)?.Era == era) >= EraNeeds) era++;
        return era;
    }

    public static bool Available(Simulation sim, TechDef t) => !Has(sim, t.Id) && t.Era <= Era(sim);

    public static TradeResult Learn(Simulation sim, string id)
    {
        var t = Techs.FirstOrDefault(x => x.Id == id);
        if (t is null || !Available(sim, t)) return TradeResult.NoMarket;
        float cost = ResearchQueue.Cost(sim, t);
        if (Points(sim) < cost) return TradeResult.NotEnoughCredits;
        sim.Mech.ResearchSpent += cost;
        sim.Mech.Techs.Add(id);
        Career.Add(sim, "techs");
        return TradeResult.Ok;
    }

    /// <summary>Parça bir teknolojiye bağlı ve henüz araştırılmadı mı.</summary>
    public static bool PartLocked(Simulation sim, string partId)
    {
        if (sim.Mech.ResearchAll) return false;
        if (Data.Variants.IsVariant(partId)) // varyant (C7): temel parça + varyant teknolojisi
            return PartLocked(sim, Data.Variants.BaseOf(partId))
                || Data.Variants.Defs.TryGetValue(Data.Variants.VariantOf(partId)!, out var v) && v.Tech is { } vt && !Has(sim, vt);
        return Techs.Any(t => t.Parts.Contains(partId) && !Has(sim, t.Id));
    }

    public static bool HullLocked(Simulation sim, string hullId) =>
        !sim.Mech.ResearchAll && Techs.Any(t => t.HullIds.Contains(hullId) && !Has(sim, t.Id));

    /// <summary>Tasarımın gövdesi ya da bir parçası kilitli mi (tersane alımı, sipariş).</summary>
    public static bool DesignLocked(Simulation sim, Ships.ShipDesign d) =>
        HullLocked(sim, d.Hull.Id) || d.Parts.Any(p => PartLocked(sim, p.Def.Id));

    /// <summary>Parçayı ya da gövdeyi açan teknoloji (yoksa null).</summary>
    public static TechDef? UnlockerOf(string id) => Techs.FirstOrDefault(t => t.Parts.Contains(id) || t.HullIds.Contains(id));

    public static float InvestPrice(Simulation sim) => InvestBase * Era(sim);

    public static TradeResult Invest(Simulation sim, Flight.Ship player)
    {
        if (sim.DockedStation(player) is null) return TradeResult.NotDocked;
        float price = InvestPrice(sim);
        if (sim.Credits < price) return TradeResult.NotEnoughCredits;
        sim.Credits -= price;
        sim.Mech.ResearchExtra += InvestPoints;
        Career.Add(sim, "research_invested", price);
        return TradeResult.Ok;
    }

    /// <summary>Saniyelik adım: laboratuvar puanı.</summary>
    public static void StepLabs(Simulation sim, float dt)
    {
        if (sim.PlayerShip is not { } p) return;
        int labs = 0;
        for (int i = 0; i < p.PartHp.Length; i++) if (p.PartHp[i] > 0 && p.Design.Parts[i].Def.HasTag("lab")) labs++;
        foreach (var f in Fleet.Members(sim))
            for (int i = 0; i < f.PartHp.Length; i++) if (f.PartHp[i] > 0 && f.Design.Parts[i].Def.HasTag("lab")) labs++;
        if (labs > 0) sim.Mech.ResearchExtra += labs * LabPerMinute / 60f * dt;
    }

    // ---- etkiler
    /// <summary>t_sensors: ping menzili +%50, bekleme -%30.</summary>
    public static float PingRange(Simulation sim) => Has(sim, "t_sensors") ? 1.5f : 1f;
    public static float PingCooldown(Simulation sim) => Has(sim, "t_sensors") ? 0.7f : 1f;
    /// <summary>t_kits: onarım kiti gövdenin %45'ini doldurur.</summary>
    public static float KitShare(Simulation sim) => Has(sim, "t_kits") ? 0.45f : FieldRepair.HullShare;
    /// <summary>t_logistics: filo sınırı +1; t_command: +1.</summary>
    public static int FleetBonus(Simulation sim) => (Has(sim, "t_logistics") ? 1 : 0) + (Has(sim, "t_command") ? 1 : 0);
    /// <summary>t_tactics: filo hasarı +%10; t_command: +%10.</summary>
    public static float FleetDamage(Simulation sim) => 1f + (Has(sim, "t_tactics") ? 0.1f : 0) + (Has(sim, "t_command") ? 0.1f : 0);
    /// <summary>t_shields: oyuncu kalkan dolumu +%15.</summary>
    public static float ShieldRegen(Simulation sim) => Has(sim, "t_shields") ? 1.15f : 1f;
    /// <summary>t_scout_drive: keşif süresi -%40, kayıp olasılığı yarı.</summary>
    public static float ScoutTime(Simulation sim) => Has(sim, "t_scout_drive") ? 0.6f : 1f;
    public static float ScoutLoss(Simulation sim) => Has(sim, "t_scout_drive") ? 0.5f : 1f;
}
