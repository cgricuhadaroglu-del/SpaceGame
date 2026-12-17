namespace Uzay.Sim.World;

/// <summary>A one-minute stationary forecast. No traffic, trades, events
/// or future reputation gains are assumed. Quotes remain snapshots.</summary>
public static class LocalProduction
{
    public readonly record struct Forecast(float Stock, float Buy, float Sell);

    public static Forecast? Preview(Simulation sim, Station station, string good)
    {
        // Access checks precede all reads of inventory, including for known ports.
        if (sim.PlayerShip is not {} player || sim.DockedStation(player) != station ||
            station.Entry(good) is not {} || !sim.CurrentSystem.Stations.Contains(station)) return null;
        var future = new Station(station.Def) { Level = station.Level };
        foreach (var entry in future.Market)
        {
            if (station.Entry(entry.Good) is not {} now || !float.IsFinite(now.Stock)) return null;
            entry.Stock = now.Stock;
        }
        // Match the active system's tick size even under input starvation.
        for (int i=0; i<60*SimClock.TicksPerSecond; i++)
            Economy.StepStation(future, (float)SimClock.StepSeconds);
        if (future.Entry(good) is not {} next) return null;
        return new(next.Stock,
            next.Stock < 1 ? float.NaN : Economy.UnitPrice(sim, sim.CurrentSystem, next, true),
            Economy.UnitPrice(sim, sim.CurrentSystem, next, false));
    }
}
