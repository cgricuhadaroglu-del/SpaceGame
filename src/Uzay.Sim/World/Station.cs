using System.Numerics;
using Uzay.Sim.Data;

namespace Uzay.Sim.World;

public sealed class MarketEntry
{
    public required string Good { get; init; }
    public float Stock { get; set; }
    public float Target { get; init; }
    public float RatePerMinute { get; init; }
}

public sealed class Station
{
    public Station(StationDef def)
    {
        Def = def;
        Grid = StructureGrid.ForStation(def);
        Position = new Vector2(def.X, def.Y);
        Market = def.Market.Select(m => new MarketEntry { Good = m.Good, Stock = m.Stock, Target = m.Target, RatePerMinute = m.Rate }).ToList();
    }

    public StationDef Def { get; }
    public StructureGrid Grid { get; }
    public string Id => Def.Id;
    public Vector2 Position { get; }
    public List<MarketEntry> Market { get; }
    /// <summary>Seviye 1-4 (World.StationGrowth); oyuncunun ticaretiyle büyür.</summary>
    public int Level { get; set; } = 1;

    /// <summary>Yanaşma alanından gemiye en yakın bağlı iskeleyi dünya konumuyla verir.</summary>
    public bool TryDock(Vector2 position, out Vector2 dock)
    {
        var offset = position - Position;
        dock = default;
        if (!(offset.Length() <= Def.Radius) || Grid.DockCount == 0) return false;
        dock = Position + Grid.NearestDock(offset, Def.Radius, Level);
        return true;
    }

    public MarketEntry? Entry(string good)
    {
        // A production step looks up each ingredient more than once. Avoid
        // allocating a predicate per ingredient and keep the original order.
        foreach (var entry in Market)
            if (entry.Good == good) return entry;
        return null;
    }
}

public sealed class Asteroid
{
    public int Id { get; init; }
    public Vector2 Position { get; init; }
    public float Radius { get; init; }
    public required string Good { get; init; }
    public float Amount { get; set; }
    public float StartAmount { get; init; }
    /// <summary>Görsel çeşit (3 sprite, plan).</summary>
    public int Variant { get; init; }
}
