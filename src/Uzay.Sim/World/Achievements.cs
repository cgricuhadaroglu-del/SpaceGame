namespace Uzay.Sim.World;

/// <summary>Başarım tanımı: Stat değeri Threshold'a ulaşınca açılır. Hidden: açılana dek adı gizli.</summary>
public sealed record AchievementDef(string Id, string Stat, float Threshold, bool Hidden = false);

/// <summary>
/// Başarımlar (karar 332: orta, 50-80 hedef; şu an 50). Saniyede bir kontrol edilir, açılan kayda yazılır ve kart/bildirim olur.
/// Kimlikler Steam başarım API adlarıyla birebir kullanılacak (ACH_ + büyük harf). Kaynak: kariyer sayaçları ve oyun durumu.
/// </summary>
public static class Achievements
{
    public static readonly AchievementDef[] All =
    {
        new("first_jump", "jumps", 1), new("explorer", "visited", 10), new("cartographer", "visited", 20),
        new("first_blood", "pirates", 1), new("pirate_hunter", "pirates", 25), new("pirate_bane", "pirates", 100),
        new("nest_breaker", "nests", 1), new("nest_sweeper", "nests", 5),
        new("first_trade", "trade_income", 1000), new("merchant", "trade_income", 20000), new("tycoon", "credits", 50000),
        new("prospector", "mined", 100), new("deep_core", "mined", 1000),
        new("contractor", "contracts", 5), new("reliable", "contracts", 25),
        new("flotilla", "fleet", 3), new("captor", "prizes", 1), new("surveyor", "scans", 5),
        new("first_contact", "contact", 1), new("grey_dust", "ash", 1, Hidden: true),
        new("survivor", "ships_lost", 1), new("rescuer", "rescues", 1), new("full_bridge", "officers", 3),
        new("trusted", "rep_max", 60), new("veteran", "battles", 20),
        // 4. tur (görev 67): 25 başarım daha → 50
        new("inscription_reader", "inscriptions", 1), new("lorekeeper", "lore", 5), new("full_sequence", "lore", 8),
        new("gate_awake", "awake", 1, Hidden: true), new("ruin_diver", "ruins", 1), new("ruin_scholar", "ruins", 3),
        new("wonders", "wonders", 3), new("first_tower", "towers_built", 1), new("fortress", "max_towers", 3),
        new("raid_breaker", "raids_repelled", 1), new("raid_wall", "raids_repelled", 5), new("spymaster", "spy_missions", 1),
        new("saboteur", "sabotages", 3), new("burned", "spies_caught", 1, Hidden: true), new("heir", "legacy", 1),
        new("year_one", "day", 100), new("rush_courier", "rush_deliveries", 5), new("gate_runner", "jumps", 50),
        new("scholar", "codex", 40), new("everywhere", "visited_all", 1), new("armada", "fleet", 5),
        new("ace_crew", "officer_max", 3), new("weathered", "hazards_seen", 2), new("war_hardened", "battles", 100),
        new("magnate", "credits", 200000),
        // 5. tur (görev 78-79): sonlar + Kül → 54
        new("ending_seal", "ending_seal", 1, Hidden: true), new("ending_orun", "ending_orun", 1, Hidden: true),
        new("ending_open", "ending_open", 1, Hidden: true), new("ash_hunter", "ash_killed", 10),
        // 11-12. tur: kademeler, benzersiz olaylar, savaş → 64
        new("one_of_a_kind", "uniques", 1), new("legend_hunter", "uniques", 5), new("all_legends", "uniques", 35, Hidden: true),
        new("new_era", "era", 3), new("final_era", "era", 5), new("polymath", "techs", 52),
        new("ace", "aces", 1), new("wormhole_rider", "wormholes", 1, Hidden: true), new("prober", "probes", 5), new("no_one_left", "wrecks_recovered", 1),
        // 13-14. tur → 70
        new("elite_slayer", "elites", 1), new("elite_hunter", "elites", 10), new("upgrader", "upgrades", 10),
        new("reverse_engineer", "reversed", 1), new("tech_buyer", "techs_bought", 1), new("fleet_commander", "abilities", 10),
        // 15-16. tur → 73
        new("bounty_hunter", "bounties", 1), new("bounty_lord", "bounties", 10), new("legend_seeker", "uniques", 15),
        // 17-18. tur → 77
        new("armada_breaker", "armadas", 1), new("half_charted", "map_milestones", 2), new("full_map", "map_milestones", 4, Hidden: true),
        new("legend_master", "uniques", 20),
        // 19-20. tur → 80
        new("beacon_keeper", "beacons", 5), new("unstoppable", "momentum_max", 1), new("quartermaster", "supplied", 300),
        // 21-24. tur → 85
        new("warlord_slayer", "warlords", 1), new("network_runner", "beacon_jumps", 5), new("far_explorer", "group_scans", 10),
        new("chart_seller", "charts_sold", 20), new("legend_collector", "uniques", 25),
        // 25-26. tur → 93
        new("first_base", "bases", 1), new("base_network", "bases", 4), new("first_colony", "colonies", 1),
        new("founder", "republics_founded", 1), new("allied", "alliances", 1), new("defender", "sites_defended", 3),
        new("contractor_designer", "design_orders", 1), new("royalty_earner", "royalties", 2000),
        // 27-30. tur → 98
        new("fire_fighter", "fires_out", 10), new("damage_control", "breaches_fixed", 10), new("refitter", "refits", 5),
        new("relic_finder", "relics", 1), new("relic_hoarder", "relics", 5, Hidden: true),
    };

    public static float Value(Simulation sim, string stat) => stat switch
    {
        "visited" => sim.Galaxy.Systems.Count(s => s.Visited),
        "pirates" => sim.PiratesKilled,
        "nests" => sim.NestsDestroyed,
        "contracts" => sim.ContractsCompleted,
        "credits" => sim.Credits,
        "fleet" => Fleet.Members(sim).Count(),
        "officers" => sim.Officers.Count,
        "contact" => sim.ContactMade ? 1 : 0,
        "ash" => sim.AshSeen ? 1 : 0,
        "rep_max" => sim.Reputation.Count == 0 ? 0 : sim.Reputation.Values.Max(),
        "lore" => Lore.Found(sim),
        "awake" => Lore.IsAwake(sim) ? 1 : 0,
        "wonders" => sim.Galaxy.Systems.Count(s => s.Visited && s.Mega is not null),
        "max_towers" => sim.Towers.Count == 0 ? 0 : sim.Towers.Values.Max(),
        "legacy" => sim.Legacy is null ? 0 : 1,
        "day" => sim.Day,
        "era" => Research.Era(sim),
        "codex" => sim.CodexUnlocked.Count,
        "visited_all" => sim.Galaxy.Systems.All(s => s.Visited) ? 1 : 0,
        "officer_max" => sim.Officers.Count == 0 ? 0 : sim.Officers.Max(o => o.Level),
        "hazards_seen" => (sim.CodexUnlocked.Contains("site:radiation") ? 1 : 0) + (sim.CodexUnlocked.Contains("site:storm") ? 1 : 0),
        _ => Career.Get(sim, stat),
    };

    public static float Progress(Simulation sim, AchievementDef a) => Math.Clamp(Value(sim, a.Stat) / a.Threshold, 0f, 1f);

    public static void Step(Simulation sim, float dt)
    {
        sim.AchievementTimer -= dt;
        if (sim.AchievementTimer > 0) return;
        sim.AchievementTimer = 1f;
        Check(sim);
    }

    /// <summary>Açılmamışları denetler; yeni açılanları döndürür (sim.NewAchievements kuyruğuna da ekler).</summary>
    public static List<AchievementDef> Check(Simulation sim)
    {
        var fresh = new List<AchievementDef>();
        if (sim.Mech.Cheated) return fresh; // hileli kayıt (karar 205)
        foreach (var a in All)
        {
            if (sim.Achievements.Contains(a.Id) || Value(sim, a.Stat) < a.Threshold) continue;
            sim.Achievements.Add(a.Id);
            sim.NewAchievements.Enqueue(a.Id);
            fresh.Add(a);
        }
        return fresh;
    }

    public static string SteamName(AchievementDef a) => "ACH_" + a.Id.ToUpperInvariant();
}
