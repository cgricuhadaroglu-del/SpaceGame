namespace Uzay.Sim.World;

/// <summary>Teknoloji: kimlik, çağ, bedel (araştırma puanı), açtığı parçalar.</summary>
public sealed record TechDef(string Id, int Era, float Cost, string[] Parts);

/// <summary>
/// Araştırma (görev 110-111; GDD: keşif/tür/ticaretle teknoloji, MVP 2 çağ). Puan keşiften gelir (ayrı sayaç yok):
/// tarama 3, sinyal 4, kalıntı 10, yazıt 6, keşif raporu 3, veri önbelleği +8. Harcanan puan kayıtta.
/// 1. çağ: açık. 2. çağ: 1. çağdan 3 teknoloji sonra. 2. çağ parçaları araştırılmadan dükkânda satılmaz
/// (zaten sahip olunan ve tersane gemilerindeki parçalar etkilenmez).
/// Varsayım: liste kodda (veri dosyası sonra; mod desteği gelince).
/// </summary>
public static class Research
{
    public static readonly TechDef[] Techs =
    {
        new("t_sensors", 1, 10, Array.Empty<string>()),
        new("t_kits", 1, 10, Array.Empty<string>()),
        new("t_logistics", 1, 15, Array.Empty<string>()),
        new("t_tactics", 1, 15, Array.Empty<string>()),
        new("t_scout_drive", 1, 12, Array.Empty<string>()),
        new("t_flak", 2, 25, new[] { "flak_cannon" }),
        new("t_missiles", 2, 25, new[] { "missile_rack", "torpedo_launcher" }),
        new("t_reactive", 2, 25, new[] { "armor_reactive" }),
        new("t_shields", 2, 30, Array.Empty<string>()),
        new("t_command", 2, 30, new[] { "hangar" }),
    };

    public const int Era2Needs = 3;

    public static float Earned(Simulation sim) =>
        Career.Get(sim, "scans") * 3 + Career.Get(sim, "signals") * 4 + Career.Get(sim, "ruins") * 10
        + Career.Get(sim, "inscriptions") * 6 + Career.Get(sim, "scout_reports") * 3 + Career.Get(sim, "planet_surveys") * 2 + sim.Mech.ResearchBonus;

    public static float Points(Simulation sim) => Earned(sim) - sim.Mech.ResearchSpent;

    public static bool Has(Simulation sim, string id) => sim.Mech.Techs.Contains(id);

    public static int Era(Simulation sim) => sim.Mech.Techs.Count(t => Techs.FirstOrDefault(x => x.Id == t)?.Era == 1) >= Era2Needs ? 2 : 1;

    public static bool Available(Simulation sim, TechDef t) => !Has(sim, t.Id) && t.Era <= Era(sim);

    public static TradeResult Learn(Simulation sim, string id)
    {
        var t = Techs.FirstOrDefault(x => x.Id == id);
        if (t is null || !Available(sim, t)) return TradeResult.NoMarket;
        if (Points(sim) < t.Cost) return TradeResult.NotEnoughCredits;
        sim.Mech.ResearchSpent += t.Cost;
        sim.Mech.Techs.Add(id);
        Career.Add(sim, "techs");
        return TradeResult.Ok;
    }

    /// <summary>Parça bir 2. çağ teknolojisine bağlı ve henüz araştırılmadı mı.</summary>
    public static bool PartLocked(Simulation sim, string partId) =>
        Techs.Any(t => t.Parts.Contains(partId) && !Has(sim, t.Id));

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
