namespace Uzay.Sim.World;

/// <summary>
/// Uzak rapor gecikmesi (karar Q496, MVP boşluk raporu madde 7, 14.12): uzak görev grubunun savaş sonucu
/// oyuncuya ancak bir kapıya ya da istasyona varınca ulaşır (haber ağı kapı ve istasyonlardan geçer).
/// Yardım çağrısı (alert) anında gelir, çünkü oyuncunun ona yetişme şansı olmalı. Para ve kayıplar anında işlenir; gecikmeli olan yalnız haberdir.
/// </summary>
public static class RemoteNews
{
    public static bool InNetwork(Simulation sim) =>
        sim.PlayerShip is { } p && (sim.PlayerGate() is not null || sim.DockedStation(p) is not null);

    /// <summary>Kare adımı: yeni uzak sonucu ağ dışındaysa beklet; ağa girince bekleyenleri teker teker bırak.</summary>
    public static void Step(Simulation sim)
    {
        var m = sim.Mech;
        if (m.LastRemote is { } r && (r.StartsWith("won|") || r.StartsWith("lost|")) && !InNetwork(sim))
        {
            m.PendingReports.Add(r);
            m.LastRemote = null;
        }
        if (m.LastRemote is null && m.PendingReports.Count > 0 && InNetwork(sim))
        {
            m.LastRemote = m.PendingReports[0];
            m.PendingReports.RemoveAt(0);
        }
    }
}
