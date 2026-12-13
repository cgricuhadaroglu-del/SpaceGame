namespace Uzay.Sim.World;

/// <summary>
/// Kariyer sayaçları (karar 401 kariyer özeti, karar 390 savaş özeti). Kayıtta sözlük olarak tutulur; yeni sayaç
/// eklemek eski kayıtları bozmaz. Anahtarlar: play_time,
/// trade_income, mined, jumps, battles, damage_dealt, damage_taken, ships_lost, fleet_lost, prizes, scans.
/// </summary>
public static class Career
{
    public static void Add(Simulation sim, string key, float v = 1) =>
        sim.CareerStats[key] = sim.CareerStats.GetValueOrDefault(key) + v;

    public static float Get(Simulation sim, string key) => sim.CareerStats.GetValueOrDefault(key);

    /// <summary>Kariyer ekranındaki bir satır: metin anahtarı (CAREER_*) ve değer (biçimlenmiş).</summary>
    public sealed record Line(string Key, string Value);

    /// <summary>Kaba ün puanı: unvan için (karar 352 miras ünü ileride bundan beslenebilir).</summary>
    public static float Score(Simulation sim) =>
        Get(sim, "trade_income") / 100f + sim.PiratesKilled * 10 + sim.NestsDestroyed * 60 + sim.ContractsCompleted * 15
        + sim.Galaxy.Systems.Count(s => s.Visited) * 5 + Get(sim, "scans") * 4 + Get(sim, "prizes") * 12
        + Lore.Found(sim) * 25 + Get(sim, "uniques") * 40 + Get(sim, "elites") * 8 + (sim.Ending is null ? 0 : 500); // kadim parçalar ve son (görev 78)

    public static readonly (float Min, string Key)[] Ranks =
    {
        (0, "CAREER_RANK_0"), (60, "CAREER_RANK_1"), (200, "CAREER_RANK_2"), (500, "CAREER_RANK_3"), (1200, "CAREER_RANK_4"),
    };

    public static string RankKey(Simulation sim)
    {
        float s = Score(sim);
        return Ranks.Last(r => s >= r.Min).Key;
    }

    public static IReadOnlyList<Line> Lines(Simulation sim)
    {
        var t = TimeSpan.FromSeconds(Get(sim, "play_time"));
        int visited = sim.Galaxy.Systems.Count(s => s.Visited);
        return new List<Line>
        {
            new("CAREER_PLAY_TIME", $"{(int)t.TotalHours}:{t.Minutes:00}"),
            new("CAREER_CREDITS", $"{sim.Credits:0} ¢"),
            new("CAREER_TRADE_INCOME", $"{Get(sim, "trade_income"):0} ¢"),
            new("CAREER_GOODS_SOLD", $"{sim.GoodsSold}"),
            new("CAREER_MINED", $"{Get(sim, "mined"):0}"),
            new("CAREER_CONTRACTS", $"{sim.ContractsCompleted}"),
            new("CAREER_SYSTEMS", $"{visited} / {sim.Galaxy.Systems.Count}"),
            new("CAREER_JUMPS", $"{Get(sim, "jumps"):0}"),
            new("CAREER_SCANS", $"{Get(sim, "scans"):0}"),
            new("CAREER_CODEX", $"{sim.CodexUnlocked.Count}"),
            new("CAREER_BATTLES", $"{Get(sim, "battles"):0}"),
            new("CAREER_PIRATES", $"{sim.PiratesKilled}"),
            new("CAREER_NESTS", $"{sim.NestsDestroyed}"),
            new("CAREER_PRIZES", $"{Get(sim, "prizes"):0}"),
            new("CAREER_DAMAGE", $"{Get(sim, "damage_dealt"):0} / {Get(sim, "damage_taken"):0}"),
            new("CAREER_SHIPS_LOST", $"{Get(sim, "ships_lost"):0}"),
            new("CAREER_FLEET_LOST", $"{Get(sim, "fleet_lost"):0}"),
            // 13. tur (görev 277): yeni sayaçlar
            new("CAREER_TECHS", $"{sim.Mech.Techs.Count} / {Research.Techs.Length}"),
            new("CAREER_RESEARCH_INVESTED", $"{Get(sim, "research_invested"):0} ¢"),
            new("CAREER_UNIQUES", $"{Get(sim, "uniques"):0} / {Uniques.Defs.Length}"),
            new("CAREER_ELITES", $"{Get(sim, "elites"):0}"),
            new("CAREER_ACES", $"{Get(sim, "aces"):0}"),
            new("CAREER_UPGRADES", $"{Get(sim, "upgrades"):0}"),
            new("CAREER_PROBES", $"{Get(sim, "probes"):0}"),
            new("CAREER_WORMHOLES", $"{Get(sim, "wormholes"):0}"),
            new("CAREER_MERCHANT_BUYS", $"{Get(sim, "merchant_buys"):0}"),
            new("CAREER_WRECKS", $"{Get(sim, "wrecks_recovered"):0}"),
            new("CAREER_DERELICTS", $"{Get(sim, "derelicts"):0}"),
            new("CAREER_RESCUES", $"{Get(sim, "rescues"):0}"),
        };
    }
}
