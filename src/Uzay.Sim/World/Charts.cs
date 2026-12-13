namespace Uzay.Sim.World;

/// <summary>
/// İstasyonda keşif bilgisi satın alma (görev 109; GDD: sis + belirsiz ipuçları/söylentiler).
/// Yıldız haritası (350 ¢, istasyon başına bir kez): istasyonun cumhuriyetine ait 2 kapı içindeki sistemler gezilmiş sayılır,
/// 3 kapı içindekiler haritada belirir. Korsan ve sahipsiz istasyonlar harita satmaz.
/// Söylenti (90 ¢, istasyon başına günde bir): 4 kapı içindeki gezilmemiş, ilginç bir sistemi (kalıntı, mega yapı, yazıtlı kapı,
/// Orun bölgesi, korsan yuvası) haritada "?" ile işaretler.
/// </summary>
public static class Charts
{
    public const float ChartPrice = 350f;
    public const float RumorPrice = 90f;

    private static string Key(Simulation sim, Station st) => sim.CurrentSystem.Id + "/" + st.Id;

    public static bool ChartAvailable(Simulation sim, Station st) =>
        Reputation.RepublicOf(sim, sim.CurrentSystem) is not null && !sim.Mech.ChartsBought.Contains(Key(sim, st));

    public static TradeResult BuyChart(Simulation sim, Flight.Ship player)
    {
        if (sim.DockedStation(player) is not { } st) return TradeResult.NotDocked;
        if (Law.Refused(sim)) return TradeResult.Wanted;
        if (!ChartAvailable(sim, st)) return TradeResult.NoMarket;
        if (sim.Credits < ChartPrice) return TradeResult.NotEnoughCredits;
        sim.Credits -= ChartPrice;
        sim.Mech.ChartsBought.Add(Key(sim, st));
        string owner = sim.CurrentSystem.Owner;
        foreach (var (id, d) in Distances(sim, sim.CurrentSystem.Id, 3))
        {
            var sys = sim.Galaxy[id];
            sys.Known = true;
            if (d <= 2 && sys.Owner == owner) sys.Visited = true;
        }
        Career.Add(sim, "charts");
        return TradeResult.Ok;
    }

    public static bool RumorAvailable(Simulation sim, Station st) =>
        !sim.Mech.RumorsBought.Contains(sim.Day + "/" + Key(sim, st));

    /// <summary>Döner: işaretlenen sistem (yoksa null; para alınmaz).</summary>
    public static (TradeResult, int?) BuyRumor(Simulation sim, Flight.Ship player)
    {
        if (sim.DockedStation(player) is not { } st) return (TradeResult.NotDocked, null);
        if (!RumorAvailable(sim, st)) return (TradeResult.NoMarket, null);
        if (sim.Credits < RumorPrice) return (TradeResult.NotEnoughCredits, null);
        var pick = Distances(sim, sim.CurrentSystem.Id, 4)
            .Select(x => sim.Galaxy[x.id])
            .Where(s => !s.Visited && !sim.Mech.Rumors.Contains(s.Id) && Interesting(s))
            .OrderBy(s => (s.Id * 7919 + sim.Day) % 97).FirstOrDefault();
        sim.Mech.RumorsBought.Add(sim.Day + "/" + Key(sim, st));
        if (pick is null) return (TradeResult.NotSold, null);
        sim.Credits -= RumorPrice;
        pick.Known = true;
        sim.Mech.Rumors.Add(pick.Id);
        return (TradeResult.Ok, pick.Id);
    }

    public static bool Interesting(StarSystem s) =>
        s.Ruin is not null || s.Mega is not null || s.InscribedGate is not null || s.RareZone || s.NestAlive;

    /// <summary>İpucu metni anahtarı: söylentideki sistemin türü.</summary>
    public static string RumorKind(StarSystem s) =>
        s.Mega is not null ? "mega" : s.Ruin is not null ? "ruin" : s.InscribedGate is not null ? "inscription" : s.RareZone ? "rare" : "nest";

    public static List<(int id, int d)> Distances(Simulation sim, int from, int max)
    {
        var dist = new Dictionary<int, int> { [from] = 0 };
        var q = new Queue<int>();
        q.Enqueue(from);
        while (q.Count > 0)
        {
            int c = q.Dequeue();
            if (dist[c] >= max) continue;
            foreach (var n in sim.Galaxy.Neighbors(c))
                if (!dist.ContainsKey(n)) { dist[n] = dist[c] + 1; q.Enqueue(n); }
        }
        return dist.Where(kv => kv.Key != from).Select(kv => (kv.Key, kv.Value)).ToList();
    }
}
