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
            float change = Spillover(sim, faction, other, amount);
            if (change != 0) Add(sim, other, change);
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

    /// <summary>Orun parçasını (boşluk mızrağı) satın almak için gereken Orun güveni (görev 83, varsayım).</summary>
    public const float OrunPartTrust = 10f;

    private static float Spillover(Simulation sim, string owner, string other, float amount) =>
        amount * Law.Relation(sim, owner, other) / 100f * Law.Spill;

    private static float TradeGain(float value) =>
        float.IsFinite(value) && value > 0 ? MathF.Min(3f, value / 400f) : 0;

    /// <summary>Tek işlemin bu tarafa net etkisi. İtibar sınırları ve dolaylı ilişkiler dahildir.</summary>
    public static float TradeDelta(Simulation sim, string faction, float value)
    {
        float gain = TradeGain(value);
        if (gain == 0) return 0;
        if (sim.CurrentSystem.RareZone)
        {
            if (faction != "orun") return 0;
        }
        else
        {
            if (RepublicOf(sim, sim.CurrentSystem) is not { } owner) return 0;
            if (faction != owner)
            {
                if (!Republics(sim).Contains(faction)) return 0;
                gain = Spillover(sim, owner, faction, gain);
            }
        }
        float previous = Get(sim, faction);
        return Math.Clamp(previous + gain, Min, Max) - previous;
    }

    public static void OnTrade(Simulation sim, float value)
    {
        float gain = TradeGain(value);
        if (gain == 0) return;
        if (sim.CurrentSystem.RareZone) { Add(sim, "orun", gain); return; }
        if (RepublicOf(sim, sim.CurrentSystem) is { } r) Help(sim, r, gain);
    }

    public static IEnumerable<string> Republics(Simulation sim) =>
        sim.Galaxy.Def.Factions.Where(f => f.Kind == FactionKind.Republic).Select(f => f.Id);

    internal static float PriceBonus(Simulation sim, StarSystem system) =>
        RepublicOf(sim, system) is { } r ? Math.Clamp(Get(sim, r), 0, Max) * PricePerPoint : 0;

    public static float BuyFactor(Simulation sim) => 1 - PriceBonus(sim, sim.CurrentSystem);
    public static float SellFactor(Simulation sim) => 1 + PriceBonus(sim, sim.CurrentSystem);
}
