namespace Uzay.Sim.World;

/// <summary>Teknoloji: kimlik, çağ (= açtığı kademe), bedel (araştırma puanı), açtığı parçalar ve gövdeler.</summary>
/// Gear: araştırmak için filoda bu etiketli parça olmalı (rol eşyası: araştırmacının arkeoloji kiti, madencinin sondası).
/// Rep: "taraf:değer" itibar şartı (ırk motorları).
public sealed record TechDef(string Id, int Era, float Cost, string[] Parts, string[]? Hulls = null, string Gear = "", string Rep = "")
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
        new("t_missiles", 2, 25, new[] { "missile_rack", "rocket_salvo" }),
        new("t_reactive", 2, 25, new[] { "armor_reactive" }),
        new("t_shields", 2, 30, new[] { "shield_t2" }),
        new("t_command", 2, 30, Array.Empty<string>()),
        new("t_autoguns", 2, 28, new[] { "cannon_t2", "turret" }),
        // v0.61: silah, zırh ve motor aileleri
        new("t_rotary", 2, 28, new[] { "gatling" }),
        new("t_marksman", 2, 28, new[] { "sniper_cannon" }),
        new("t_pulse_optics", 2, 28, new[] { "pulse_laser", "disruptor" }),
        new("t_composites", 2, 26, new[] { "armor_composite", "armor_ceramic" }),
        new("t_pulse_drive", 2, 26, new[] { "engine_pulse" }),
        new("t_optics", 2, 28, new[] { "laser_t2", "ecm_suite" }),
        new("t_gimbal", 2, 28, Array.Empty<string>()),
        new("t_supply", 2, 30, new[] { "supply_bay", "fabricator", "quarters_large" }),
        new("t_tractor", 2, 26, new[] { "tractor_beam" }),
        new("t_colonization", 2, 30, Array.Empty<string>()),
        // tur 32: füze sistemi ve kondansatör
        new("t_magazines", 2, 26, new[] { "missile_magazine" }),
        new("t_missile_emp", 2, 28, Array.Empty<string>()),
        new("t_capacitors", 2, 28, new[] { "capacitor" }),
        new("t_drive_tuning", 2, 26, new[] { "engine_ion", "engine_vector", "engine_heavy" }),
        new("t_prospecting", 2, 24, new[] { "mining_laser_t2", "prospector", "ore_hold" }),
        new("t_survey", 2, 24, new[] { "archaeology_kit", "survey_scanner" }),
        new("t_brokerage", 2, 24, new[] { "market_link" }),
        new("t_frigates", 2, 32, new[] { "repair_beam" }, new[] { "hull_frigate", "hull_freighter", "hull_destroyer" }),
        // 3. çağ: T3
        new("t_rail", 3, 50, new[] { "cannon_t3", "turret_heavy", "turret_light_t3", "flak_t3" }),
        new("t_beams", 3, 50, new[] { "laser_t3", "ion_cannon", "pd_heavy" }),
        new("t_torpedo", 3, 50, new[] { "torpedo_launcher", "missile_t3" }),
        new("t_thermal", 3, 40, new[] { "radiator_large" }),
        new("t_missile_ap", 3, 48, Array.Empty<string>()),
        new("t_guidance", 3, 45, Array.Empty<string>()),
        // 27-30. tur (C7): parça varyantları; parçaları veriden üretilir, teknoloji yalnız kilidi açar
        new("t_variants", 2, 30, Array.Empty<string>()),
        new("t_overcharge", 3, 45, Array.Empty<string>()),
        new("t_heavy_drive", 3, 45, new[] { "engine_large", "scanner_long", "engine_medium_t3", "thruster_large" }),
        new("t_cruisers", 3, 55, Array.Empty<string>(), new[] { "hull_cruiser" }),
        new("t_carriers", 3, 55, new[] { "hangar" }),
        new("t_damage_control", 3, 45, new[] { "repair_bay" }),
        new("t_servos", 3, 45, new[] { "turret_gatling" }),
        new("t_close_assault", 3, 48, new[] { "scatter_t3", "thermal_lance", "plasma_thrower" }),
        new("t_dense_alloys", 3, 42, new[] { "armor_dense" }),
        new("t_lattice", 3, 45, new[] { "armor_crystal" }, Rep: "orun:20"),
        new("t_bio_plating", 3, 45, new[] { "armor_bio" }),
        new("t_nuclear_drive", 3, 46, new[] { "engine_nuclear" }),
        new("t_ion_grid", 3, 44, new[] { "engine_ion_array" }),
        new("t_drone_wings", 3, 50, Array.Empty<string>()),
        new("t_shield_matrix", 3, 48, new[] { "shield_t3" }),
        new("t_afterburners", 3, 45, new[] { "engine_afterburner", "engine_small_t3" }),
        new("t_union_drive", 3, 45, new[] { "engine_mavi", "mavi_beam" }, Rep: "republic_a:30"),
        new("t_deep_mining", 3, 45, new[] { "drill_heavy", "refinery" }, Gear: "prospector"),
        new("t_xenology", 3, 48, new[] { "probe_launcher", "xeno_decoder" }, Gear: "archaeology"),
        new("t_bulk_freight", 3, 42, new[] { "cargo_bay_t3", "smuggler_hold" }),
        // 4. çağ: T4
        new("t_plasma", 4, 80, new[] { "plasma_t4", "turret_plasma", "turret_t4" }),
        new("t_aegis", 4, 75, new[] { "shield_t4" }),
        new("t_nanite", 4, 70, new[] { "armor_nanite", "armor_wide_t4", "armor_wedge_t4", "armor_tri_t4", "armor_bevel_t4", "armor_round_t4" }),
        new("t_power", 4, 70, new[] { "reactor_large", "capacitor_large" }),
        new("t_missile_t4", 4, 78, new[] { "missile_t4" }),
        new("t_capital", 4, 85, new[] { "thruster_capital", "siege_cannon", "missile_silo", "pd_battery", "reactor_capital", "shield_capital", "cargo_hold_capital", "armor_bulkhead", "capacitor_bank" }, new[] { "hull_carrier" }),
        new("t_hardened", 4, 70, Array.Empty<string>()),
        new("t_targeting", 4, 75, Array.Empty<string>()),
        new("t_rapid_repair", 4, 70, new[] { "repair_beam_t4" }),
        new("t_lances", 4, 75, new[] { "laser_t4", "pulse_laser_t4" }),
        new("t_gauss", 4, 78, new[] { "gatling_t4", "sniper_t4" }),
        // 13.12 20:00Z: rol ve ırk parçaları (rol eşyası olmadan açılmayan dallar: kullanıcı "araştırmacıya açılan item ile bazı şeyler araştırılsın")
        new("t_fusion_drive", 4, 75, new[] { "engine_fusion", "engine_plasma", "engine_torch" }),
        new("t_orun_drive", 4, 70, new[] { "engine_orun", "orun_chime" }, Rep: "orun:30"),
        new("t_ash_drive", 4, 80, new[] { "engine_kul", "kul_dust" }, Gear: "xeno"),
        new("t_core_mining", 4, 70, new[] { "mining_laser_t4" }, Gear: "drill_heavy"),
        new("t_keeper_science", 4, 75, new[] { "analysis_lab" }, Gear: "archaeology"),
        // 5. çağ: T5
        new("t_void", 5, 120, new[] { "void_lance" }),
        new("t_nova", 5, 130, new[] { "turret_nova" }),
        new("t_fusion", 5, 110, new[] { "reactor_fusion" }),
        new("t_titan", 5, 140, new[] { "armor_t5", "engine_titan", "turret_siege", "hangar_capital" }, new[] { "hull_battleship" }),
        new("t_swarm_drones", 5, 100, Array.Empty<string>()),
        new("t_swarm_missiles", 5, 110, new[] { "missile_t5" }),
        new("t_antimatter", 5, 120, new[] { "engine_antimatter" }),
        new("t_gravitics", 5, 130, new[] { "engine_grav" }),
        new("t_dreadnought", 5, 160, new[] { "engine_colossus", "spinal_lance", "reactor_core" }, new[] { "hull_dreadnought" }),
    };

    public const int Era2Needs = 3;
    public const int EraNeeds = 3, MaxEra = 5;

    // ---- uzun ilerleme eğrisi (kullanıcı 13.12 18:03Z: teknoloji hemen kazanılmasın, T5 oyun sonunda)
    /// <summary>Çağdan çıkmak için o çağdan gereken teknoloji sayısı (dizin = çağ).</summary>
    public static readonly int[] NeedsToLeave = { 0, 3, 5, 6, 6, 0 };
    /// <summary>Çağın teknolojilerinin açılabileceği en erken oyun günü (1 gün = 5 dk). Hileler ve ResearchAll hariç.</summary>
    public static readonly int[] EraMinDay = { 0, 0, 15, 84, 180, 264 }; // 13.12 20:58Z: ilk açılışlar 1,25 saatte (ilk 3 saat yeni parçasız kalıyordu), sonra 7 / 15 / 22 saat
    /// <summary>Teknoloji maliyet çarpanı (dizin = çağ).</summary>
    public static readonly float[] EraCost = { 1, 1, 1, 1.6f, 2.5f, 4f };
    public static int Needs(int era) => NeedsToLeave[Math.Clamp(era, 0, MaxEra)];
    /// <summary>Çağ henüz takvimden dolayı kapalı mı.</summary>
    public static bool TimeLocked(Simulation sim, int era) => !sim.Mech.ResearchAll && sim.Day < EraMinDay[Math.Clamp(era, 0, MaxEra)];

    /// <summary>Kredi yatırımı: istasyonda, çağ başına artan fiyatla 5 puan.</summary>
    public const float InvestPoints = 5f, InvestBase = 250f;
    /// <summary>Laboratuvar: lab etiketli sağlam parça başına dakikada 1 puan.</summary>
    public const float LabPerMinute = 1f;

    public static float Earned(Simulation sim) =>
        sim.Mech.ResearchExtra + Career.Get(sim, "scans") * 3 + Career.Get(sim, "signals") * 4 + Career.Get(sim, "ruins") * 10 * TechWeb.LorePointFactor(sim)
        + Career.Get(sim, "inscriptions") * 6 * TechWeb.LorePointFactor(sim) + Career.Get(sim, "scout_reports") * 3 + Career.Get(sim, "planet_surveys") * 2 + sim.Mech.ResearchBonus;

    public static float Points(Simulation sim) => Earned(sim) - sim.Mech.ResearchSpent;

    public static bool Has(Simulation sim, string id) => sim.Mech.Techs.Contains(id);

    /// <summary>Bulunulan çağ: teknoloji sayısı, ana hikâyenin açtığı tavanı aşamaz (kullanıcı 13.12 19:27Z: hemen gelişmemeli).</summary>
    public static int Era(Simulation sim) => Math.Min(RawEra(sim), MainStory.EraCap(sim));

    /// <summary>Hikâye tavanı olmadan, yalnız teknoloji sayısına göre çağ.</summary>
    public static int RawEra(Simulation sim)
    {
        int era = 1;
        while (era < MaxEra && sim.Mech.Techs.Count(t => Techs.FirstOrDefault(x => x.Id == t)?.Era == era) >= Needs(era)) era++;
        return era;
    }

    /// <summary>Bir sonraki çağ ana hikâye yüzünden mi kapalı (arayüz nedeni gösterir).</summary>
    public static bool StoryLocked(Simulation sim) => RawEra(sim) > Era(sim) || (Era(sim) < MaxEra && Era(sim) >= MainStory.EraCap(sim));

    public static bool Available(Simulation sim, TechDef t) => !Has(sim, t.Id) && t.Era <= Era(sim) && !TimeLocked(sim, t.Era) && Missing(sim, t) == "";

    /// <summary>Rol eşyası ya da itibar şartı eksikse nedeni ("gear:etiket" / "rep:taraf:değer"), yoksa "".</summary>
    public static string Missing(Simulation sim, TechDef t)
    {
        if (sim.Mech.ResearchAll) return "";
        if (t.Gear != "" && !MainStory.HasGear(sim, t.Gear)) return "gear:" + t.Gear;
        if (t.Rep != "" && t.Rep.Split(':') is [var who, var v] && float.TryParse(v, System.Globalization.CultureInfo.InvariantCulture, out float need)
            && Reputation.Get(sim, who) < need) return "rep:" + t.Rep;
        return "";
    }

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

    /// <summary>Yatırım fiyatı çağın karesiyle artar ve günde en çok <see cref="InvestPerDay"/> kez yapılır (parayla hızlı atlama olmasın).</summary>
    public static float InvestPrice(Simulation sim) => InvestBase * Era(sim) * Era(sim);
    public const int InvestPerDay = 3;

    public static TradeResult Invest(Simulation sim, Flight.Ship player)
    {
        if (sim.DockedStation(player) is null) return TradeResult.NotDocked;
        float price = InvestPrice(sim);
        if (sim.Mech.InvestDay == sim.Day && sim.Mech.InvestToday >= InvestPerDay) return TradeResult.Busy;
        if (sim.Credits < price) return TradeResult.NotEnoughCredits;
        if (sim.Mech.InvestDay != sim.Day) { sim.Mech.InvestDay = sim.Day; sim.Mech.InvestToday = 0; }
        sim.Mech.InvestToday++;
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
    public static float PingRange(Simulation sim) => (Has(sim, "t_sensors") ? 1.5f : 1f) * TechWeb.PingFactor(sim);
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
    public static float ScoutTime(Simulation sim) => (Has(sim, "t_scout_drive") ? 0.6f : 1f) * TechWeb.ScoutTimeFactor(sim);
    public static float ScoutLoss(Simulation sim) => Has(sim, "t_scout_drive") ? 0.5f : 1f;
}
