namespace Uzay.Sim.World;

/// <summary>Yüklemede kısa özet verisi (karar 344: dünya kapalıyken durur, açılışta kısa özet).</summary>
public sealed record RecapData(
    string System, string OwnerNameKey, string? DockedStationId, string ShipNameKey, float Hull, float HullMax,
    float Cargo, float CargoCap, float Credits, float WagesOwed, int Contracts, string? RouteTo, float Wanted,
    IReadOnlyList<EventRecord> RecentEvents, float PlayTime, int FleetShips);

/// <summary>
/// "Kaldığın yer" özeti. Dünya kapalıyken işlemediği için (karar 344) olan biteni değil, nerede kalındığını ve açık
/// işleri hatırlatır: konum, gemi, para, borç, sözleşmeler, rota, aranma ve son iki olay.
/// </summary>
public static class Recap
{
    public static RecapData Build(Simulation sim)
    {
        var p = sim.PlayerShip;
        var sys = sim.CurrentSystem;
        float wanted = sim.Wanted.Count > 0 ? sim.Wanted.Values.Max() : 0;
        string? route = sim.RouteTarget is { } rt ? (sim.Galaxy[rt].Visited ? sim.Galaxy[rt].Name : "?") : null;
        return new RecapData(
            sys.Name, sim.Galaxy.Faction(sys.Owner).NameKey, p is null ? null : sim.DockedStation(p)?.Id,
            p?.Design.Blueprint.NameKey ?? "", p?.HullHp ?? 0, p?.HullMax ?? 0, p?.CargoUsed ?? 0, p?.CargoCapacity ?? 0,
            sim.Credits, sim.WagesOwed, sim.Contracts.Count, route, wanted,
            sim.EventLog.TakeLast(2).Reverse().ToList(), Career.Get(sim, "play_time"), Fleet.Count(sim));
    }
}
