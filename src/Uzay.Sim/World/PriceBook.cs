namespace Uzay.Sim.World;

/// <summary>Bir istasyonda görülen fiyat: alış (oyuncunun ödediği) ve satış (oyuncunun aldığı), görüldüğü oyun saniyesi.</summary>
public sealed record PriceQuote(string StationId, int System, string Good, float Buy, float Sell, float Seen);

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
        var system = sim.Galaxy[sys];
        foreach (var m in st.Market)
        {
            float buy = Economy.UnitPrice(sim, system, m, true);
            float sell = Economy.UnitPrice(sim, system, m, false);
            if (float.IsFinite(buy) && float.IsFinite(sell) && buy > 0 && sell > 0)
                sim.Prices[Key(st.Id, m.Good)] = new PriceQuote(st.Id, sys, m.Good, buy, sell, now);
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

    public static PriceQuote? BestBuy(Simulation sim, string good, string? exceptStation = null) =>
        sim.Prices.Values.Where(q => q.Good == good && q.StationId != exceptStation).MinBy(q => q.Buy);

    public static PriceQuote? BestSell(Simulation sim, string good, string? exceptStation = null) =>
        sim.Prices.Values.Where(q => q.Good == good && q.StationId != exceptStation).MaxBy(q => q.Sell);

    public static IEnumerable<string> Goods(Simulation sim) => sim.Prices.Values.Select(q => q.Good).Distinct();

    /// <summary>Kaç dakika önce görüldü.</summary>
    public static float AgeMinutes(Simulation sim, PriceQuote q) => (Career.Get(sim, "play_time") - q.Seen) / 60f;
}
