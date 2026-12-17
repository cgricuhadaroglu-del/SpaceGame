using System.Numerics;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;

namespace Uzay.Sim.Tests;

public sealed class StructureGridTests
{
    [Theory]
    [InlineData("frontier", 148, 8)]
    [InlineData("trade", 132, 8)]
    [InlineData("forge", 134, 6)]
    [InlineData("farm", 192, 8)]
    [InlineData("mining", 120, 10)]
    [InlineData("refinery", 180, 8)]
    [InlineData("factory", 140, 8)]
    [InlineData("alien", 112, 8)]
    public void PortUsesTheAuthoredCellsAndConnectedDocks(string kind, int count, int docks)
    {
        var station = new Station(new StationDef { Kind = kind, Id = "test", X = 71, Y = -133, Radius = 12 });
        var grid = station.Grid;
        Assert.Equal(kind, grid.Kind);
        Assert.Equal(16, grid.Size);
        Assert.Equal(docks, grid.DockCount);
        Assert.Equal(count, Enumerable.Range(0, 256).Count(i => grid[i % 16, i / 16] != null));
        for (int level = 1; level <= StationGrowth.MaxLevel; level++)
        {
            station.Level = level;
            const float r = 12;
            Assert.True(station.TryDock(station.Position, out _));
            foreach (var side in new[] { Vector2.UnitX, Vector2.UnitY, -Vector2.UnitX, -Vector2.UnitY })
            {
                Assert.True(station.TryDock(station.Position + side * r, out var berth));
                var cell = grid.CellAt(berth - station.Position, r, level);
                Assert.Equal("lock", grid[cell.X, cell.Y]);
                Assert.False(station.TryDock(station.Position + side * (r + .01f), out _));
                var target = grid.Approach(side * 100, r, level);
                Assert.InRange(target.Length(), .01f, .6f * r);
                var inside = grid.CellAt(target, r, level);
                Assert.NotNull(grid[inside.X, inside.Y]);
            }
        }
    }

    [Fact]
    public void GateBanksEncloseTheOriginalJumpRadius()
    {
        var grid = StructureGrid.Gate;
        const float radius = 10;
        Assert.Equal(32, grid.Size);
        Assert.True(grid.InOpening(Vector2.Zero, radius));
        Assert.True(grid.InOpening(new Vector2(6, -8), radius));
        Assert.False(grid.InOpening(new Vector2(6, -8.01f), radius));
        for (int x = 0; x < grid.Size; x++)
        for (int y = 0; y < grid.Size; y++)
        {
            Assert.Equal(grid[x, y], grid[grid.Size - y - 1, x]);
            var point = grid.Center(x, y, radius);
            Assert.Equal((x, y), grid.CellAt(point, radius));
            Assert.Equal(point.Length() <= radius, grid.InOpening(point, radius));
            if (grid[x, y] != null) Assert.False(grid.InOpening(point, radius));
        }
        Assert.Equal("generator", grid[14, 1]);
        Assert.Equal("coil", grid[23, 7]);
    }

    [Fact]
    public void TradeRunTargetsAnInteriorCellWhileSpawnAndDockingStayCentered()
    {
        var eco = TestData.LoadEconomy();
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim.SetupWorld(eco);
        sim.TraderDesigns.Add(ShipBuilder.Build(TestData.LoadBlueprint(eco.TraderShips[0]), TestData.LoadCatalog()).Design!);
        var source = sim.Stations[0];
        var sink = sim.Stations[1];
        Assert.Equal("frontier", source.Grid.Kind);
        Assert.Equal("forge", sink.Grid.Kind);
        foreach (var st in sim.Stations)
        foreach (var entry in st.Market) entry.Stock = entry.Target;
        var good = source.Market.First(m => sink.Entry(m.Good) is { Target: > 3 });
        good.Stock += 12;
        sink.Entry(good.Good)!.Stock = 0;
        var trader = sim.SpawnTrader(midRoute: false);
        Assert.NotNull(trader);
        Assert.Equal(14f, Vector2.Distance(source.Position, trader.Position), 3);
        var goal = trader.Trade!.Destination;
        Assert.Equal(sink.Id, trader.Trade.Station);
        Assert.NotEqual(sink.Position, goal);
        Assert.True(sink.TryDock(goal, out _));
        trader.Teleport(goal, 0);
        trader.Velocity = Vector2.UnitX * eco.DockSpeed;
        Assert.Same(sink, sim.DockedStation(trader));
        trader.Velocity += Vector2.UnitX * .01f;
        Assert.Null(sim.DockedStation(trader));
    }
}
