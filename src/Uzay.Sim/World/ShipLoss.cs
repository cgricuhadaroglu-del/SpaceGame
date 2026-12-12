using Uzay.Sim.Data;
using Uzay.Sim.Ships;

namespace Uzay.Sim.World;

/// <summary>Gemi kaybı raporu: arayüz gösterince null'a çeker.</summary>
public sealed record LossReport(string LostNameKey, bool Rebuilt, float Cost, int CrewLost, float CargoInWreck, string? StationId, int System, int OfficersStranded = 0);

/// <summary>
/// Gemi kaybı (karar 328: kurtarma kapsülü + yenileme bedeli + kargo/mürettebat kaybı riski; karar 465: her dost
/// istasyonda bedava temel gemi, kilitlenme olmasın).
/// Kapsül en yakın DOST istasyona iner (korsan sistemi ya da seni geri çeviren cumhuriyet değil). Kaybedilen tasarım
/// yenileme bedeline (fiyatın yarısı, varsayım) parası yetiyorsa aynı gemiyle döner; yetmiyorsa ya da kaybedilen
/// zaten temel gemiyse bedava temel gemi verilir. Mürettebatın dörtte biri kapsüle sığmaz (karar 329: kurtarma
/// görevi sonraya). Kargo enkazda kalır (karar 330).
/// </summary>
public static class ShipLoss
{
    public const float RebuildShare = 0.5f;
    public const float CrewLossShare = 0.25f;

    public static float RebuildCost(ShipDesign d, float share = RebuildShare) => MathF.Round(Fleet.Price(d) * share);

    public static bool IsBasic(Simulation sim, ShipDesign d) =>
        sim.BasicDesign is null || d.Blueprint.Id == sim.BasicDesign.Blueprint.Id;

    public static bool Friendly(Simulation sim, StarSystem sys)
    {
        var f = sim.Galaxy.Faction(sys.Owner);
        if (f.Kind == FactionKind.Pirate) return false;
        return Reputation.RepublicOf(sim, sys) is not { } r || Law.WantedOf(sim, r) < Law.RefuseAt;
    }

    /// <summary>Kayıp anı: mürettebat kaybı. Kaybedilen kişi sayısını döndürür.</summary>
    public static int OnLost(Simulation sim)
    {
        int lost = (int)MathF.Ceiling(sim.CrewTotal * CrewLossShare);
        sim.CrewTotal = Math.Max(0, sim.CrewTotal - lost);
        return lost;
    }

    /// <summary>Kapsülün ineceği yer: bu sistemde dost istasyon, yoksa son kenetlenilen (dostsa), yoksa kapı ağında en yakın dost sistemin ilk
    /// istasyonu, o da yoksa başlangıç sistemi.</summary>
    public static (int System, Station? Station) Destination(Simulation sim, System.Numerics.Vector2 lostAt)
    {
        var here = sim.CurrentSystem;
        if (Friendly(sim, here) && sim.NearestStation(lostAt) is { } st) return (here.Id, st);
        if (sim.LastDock is { } ld && ld.System >= 0 && ld.System < sim.Galaxy.Systems.Count && Friendly(sim, sim.Galaxy[ld.System])
            && sim.Galaxy[ld.System].Stations.FirstOrDefault(x => x.Id == ld.Station) is { } lds) return (ld.System, lds);
        var seen = new HashSet<int> { here.Id };
        var q = new Queue<int>();
        q.Enqueue(here.Id);
        while (q.Count > 0)
        {
            int id = q.Dequeue();
            foreach (var n in sim.Galaxy.Neighbors(id))
            {
                if (!seen.Add(n)) continue;
                var sys = sim.Galaxy[n];
                if (Friendly(sim, sys) && sys.Stations.Count > 0) return (n, sys.Stations[0]);
                q.Enqueue(n);
            }
        }
        var start = sim.Galaxy[sim.Galaxy.StartSystem];
        return (start.Id, start.Stations.FirstOrDefault());
    }

    /// <summary>Yeni gemi: yenileme bedeli yetiyorsa aynı tasarım, yoksa bedava temel gemi.</summary>
    public static (ShipDesign Design, bool Rebuilt, float Cost) Replacement(Simulation sim, ShipDesign? lost)
    {
        if (lost is null || IsBasic(sim, lost)) return (sim.BasicDesign ?? lost!, false, 0);
        float cost = RebuildCost(lost, sim.Difficulty.RebuildShare);
        if (sim.Credits >= cost) { sim.Credits -= cost; return (lost, true, cost); }
        return (sim.BasicDesign!, false, 0);
    }
}
