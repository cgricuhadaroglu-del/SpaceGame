using Uzay.Sim.Data;

namespace Uzay.Sim.World;

/// <summary>
/// Cumhuriyetlerle itibar (karar 35/105 ilişkiler, 410 aranma temeli). -100..100, başlangıç 0.
/// Kazanç: korsan avı, yuva yıkımı, ticaret, sözleşme teslimi. Etki: o tarafın istasyonlarında fiyat
/// (en çok ±%10) ve kademe adı. Aranma ve cumhuriyetler arası ilişki: World/Law.cs.
/// </summary>
public static class Reputation
{
    public const float Min = -100, Max = 100;
    /// <summary>İtibar başına fiyat etkisi: 100 itibar = %10 indirim (alış) / %10 fazla (satış).</summary>
    public const float PricePerPoint = 0.001f;

    public static readonly (float From, string Key)[] Tiers =
    {
        (-100, "REP_HOSTILE"), (-30, "REP_NEUTRAL"), (10, "REP_KNOWN"), (40, "REP_FRIEND"), (75, "REP_ALLY"),
    };

    public static float Get(Simulation sim, string faction) =>
        sim.Reputation.TryGetValue(faction, out var v) ? v : 0f;

    public static void Add(Simulation sim, string faction, float amount)
    {
        if (string.IsNullOrEmpty(faction)) return;
        sim.Reputation[faction] = Math.Clamp(Get(sim, faction) + amount, Min, Max);
    }

    /// <summary>
    /// Bir cumhuriyete yardım (ticaret, sözleşme): ittifak zinciri (görev 41). Kazancın bir kısmı ona düşman olan
    /// cumhuriyetlerden düşer (ilişki -100 → kazancın %50'si kadar kayıp), dostlarına ise aynı oranla eklenir
    /// (ilişki +100 → %50). Tek halka: dostun dostuna yayılmaz. Korsan avı herkese yaradığı için yayılmaz.
    /// </summary>
    public static void Help(Simulation sim, string faction, float amount)
    {
        Add(sim, faction, amount);
        if (amount <= 0) return;
        foreach (var other in Republics(sim))
        {
            if (other == faction) continue;
            float rel = Law.Relation(sim, faction, other);
            if (rel != 0) Add(sim, other, amount * rel / 100f * Law.Spill);
        }
    }

    public static string TierKey(float rep)
    {
        string key = Tiers[0].Key;
        foreach (var t in Tiers) if (rep >= t.From) key = t.Key;
        return key;
    }

    /// <summary>Bu sistemin sahibi cumhuriyetse onun kimliği, değilse null.</summary>
    public static string? RepublicOf(Simulation sim, StarSystem sys) =>
        sim.Galaxy.Faction(sys.Owner).Kind == FactionKind.Republic ? sys.Owner : null;

    /// <summary>Korsan avı: sistem sahibi cumhuriyete +2, sahipsiz/korsan sistemde tüm cumhuriyetlere +1.</summary>
    public static void OnPirateKilled(Simulation sim)
    {
        if (RepublicOf(sim, sim.CurrentSystem) is { } r) Add(sim, r, 2);
        else foreach (var f in Republics(sim)) Add(sim, f, 1);
    }

    public static void OnNestDestroyed(Simulation sim)
    {
        foreach (var f in Republics(sim)) Add(sim, f, 20);
    }

    /// <summary>Ticaret: işlem değerinin 1/400'ü kadar (işlem başına en çok 3).</summary>
    /// <summary>Orun parçasını (boşluk mızrağı) satın almak için gereken Orun güveni (görev 83, varsayım).</summary>
    public const float OrunPartTrust = 10f;

    public static void OnTrade(Simulation sim, float value)
    {
        // Orun karakolunda ticaret Orun güvenini artırır (400 ¢ başına 1, işlem başına en çok 3)
        if (sim.CurrentSystem.RareZone) { Add(sim, "orun", MathF.Min(3f, value / 400f)); return; }
        if (RepublicOf(sim, sim.CurrentSystem) is { } r) Help(sim, r, MathF.Min(3f, value / 400f));
    }

    public static IEnumerable<string> Republics(Simulation sim) =>
        sim.Galaxy.Def.Factions.Where(f => f.Kind == FactionKind.Republic).Select(f => f.Id);

    /// <summary>Şu anki istasyonda fiyat çarpanı: alışta indirim, satışta prim.</summary>
    public static float BuyFactor(Simulation sim) =>
        RepublicOf(sim, sim.CurrentSystem) is { } r ? 1f - Math.Clamp(Get(sim, r), 0, Max) * PricePerPoint : 1f;
    public static float SellFactor(Simulation sim) =>
        RepublicOf(sim, sim.CurrentSystem) is { } r ? 1f + Math.Clamp(Get(sim, r), 0, Max) * PricePerPoint : 1f;
}
