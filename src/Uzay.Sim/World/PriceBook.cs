namespace Uzay.Sim.World;

/// <summary>Bir istasyonda görülen fiyat: alış (oyuncunun ödediği) ve satış (oyuncunun aldığı), görüldüğü oyun saniyesi.</summary>
public sealed record PriceQuote(string StationId, int System, string Good, float Buy, float Sell, float Seen)
{
    // Optional for legacy saves and reports that only quote a unit price.
    public MarketDepth? Depth { get; init; }
}

public sealed record MarketDepth(float Stock, float Target, float BasePrice, float SellFactor);

/// <summary>
/// Bilinen fiyatlar defteri (görev 52; karar 327 "keşfedilmeyen bilinmez" ile uyumlu: yalnız kenetlenilen istasyonlar).
/// Oyuncu bir istasyona kenetliyken 5 sn'de bir oradaki tüm malların fiyatı deftere yazılır. Defterden her mal için
/// bilinen en ucuz alış ve en iyi satış yeri çıkar; ne kadar eski olduğu da gösterilir (fiyatlar bu arada değişmiş olabilir).
/// </summary>
public static class PriceBook
{
    public const float Interval = 5f;

    private static string Key(string station, string good) => station + "|" + good;

    public static void Record(Simulation sim, Station st) => Record(sim, st, sim.CurrentSystem.Id);

    /// <summary>Başka sistemdeki istasyonu da yazar (casus raporu, görev 64).</summary>
    public static void Record(Simulation sim, Station st, int sys)
    {
        float now = Career.Get(sim, "play_time");
        if ((uint)sys >= sim.Galaxy.Systems.Count) return;
        var system = sim.Galaxy[sys];
        foreach (var m in st.Market)
        {
            float buy = Economy.UnitPrice(sim, system, m, true);
            float sell = Economy.UnitPrice(sim, system, m, false);
            string key = Key(st.Id, m.Good);
            var depth = Economy.Snapshot(sim, system, m);
            if (!float.IsFinite(buy) || buy <= 0 || !float.IsFinite(sell) || sell <= 0 ||
                !float.IsFinite(now) || !float.IsFinite(Economy.Estimate(depth, 1)))
            {
                sim.Prices.Remove(key);
                continue;
            }
            sim.Prices[key] = new PriceQuote(st.Id, sys, m.Good, buy, sell, now) { Depth = depth };
        }
    }

    public static void Step(Simulation sim, float dt)
    {
        if (sim.PlayerShip is not { } p || sim.DockedStation(p) is not { } st) { sim.PriceTimer = 0; return; }
        sim.PriceTimer -= dt;
        if (sim.PriceTimer > 0) return;
        sim.PriceTimer = Interval;
        Record(sim, st);
    }

    // Retain the charted price and age for navigation even after the estimate expires.
    public const float StaleMinutes = 10;
    public static float EstimatedSale(Simulation sim, PriceQuote quote, int amount)
    {
        float age = AgeMinutes(sim, quote);
        if (!float.IsFinite(age) || age < 0 || age >= StaleMinutes ||
            !float.IsFinite(quote.Sell) || quote.Sell <= 0) return float.NaN;
        if (amount == 1) return quote.Sell;
        return quote.Depth is { } depth ? Economy.Estimate(depth, amount) : float.NaN;
    }

    public static IEnumerable<PriceQuote> Destinations(Simulation sim, Station source, string good)
    {
        foreach (var q in sim.Prices.Values)
        {
            if (q.Good != good || q.StationId == source.Id || !float.IsFinite(q.Sell) || q.Sell <= 0 ||
                (uint)q.System >= sim.Galaxy.Systems.Count || !float.IsFinite(q.Seen) || q.Seen < 0 ||
                q.Seen > Career.Get(sim, "play_time")) continue;
            var system = sim.Galaxy[q.System];
            // Consult chart identity only, never the remote inventory.
            if (system.Known && system.Stations.Any(s => s.Id == q.StationId)) yield return q;
        }
    }

    public static PriceQuote? BestBuy(Simulation sim, string good, string? exceptStation = null) =>
        sim.Prices.Values.Where(q => q.Good == good && q.StationId != exceptStation &&
            (uint)q.System < sim.Galaxy.Systems.Count && float.IsFinite(q.Buy) && q.Buy > 0 &&
            (q.Depth is null || q.Depth.Stock >= 1)).MinBy(q => q.Buy);

    public static PriceQuote? BestSell(Simulation sim, string good, string? exceptStation = null) =>
        sim.Prices.Values.Where(q => q.Good == good && q.StationId != exceptStation &&
            (uint)q.System < sim.Galaxy.Systems.Count && float.IsFinite(q.Sell) && q.Sell > 0).MaxBy(q => q.Sell);

    public static IEnumerable<string> Goods(Simulation sim) => sim.Prices.Values.Select(q => q.Good).Distinct();

    /// <summary>Kaç dakika önce görüldü.</summary>
    public static float AgeMinutes(Simulation sim, PriceQuote q) => (Career.Get(sim, "play_time") - q.Seen) / 60f;
}
