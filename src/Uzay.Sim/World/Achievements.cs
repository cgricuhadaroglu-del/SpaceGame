namespace Uzay.Sim.World;

/// <summary>Başarım tanımı: Stat değeri Threshold'a ulaşınca açılır. Hidden: açılana dek adı gizli.</summary>
public sealed record AchievementDef(string Id, string Stat, float Threshold, bool Hidden = false);

/// <summary>
/// Başarımlar (karar 332: orta, 50-80 hedef; MVP'de 25). Saniyede bir kontrol edilir, açılan kayda yazılır ve kart/bildirim olur.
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
