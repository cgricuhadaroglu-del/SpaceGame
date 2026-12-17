using System.Numerics;
using Uzay.Game;
using Uzay.Sim.Data;
using Uzay.Sim.World;

namespace Uzay.Sim.Tests;

public sealed class PortLayoutTests
{
    private static readonly Vector2[] Outward =
        [Vector2.UnitX, Vector2.UnitY, -Vector2.UnitX, -Vector2.UnitY];

    [Theory]
    [InlineData("frontier", "ESWN")]
    [InlineData("trade", "ESWN")]
    [InlineData("forge", "SNN")]
    [InlineData("farm", "ESWN")]
    [InlineData("mining", "SSSN")]
    [InlineData("refinery", "ESWN")]
    [InlineData("factory", "EESN")]
    [InlineData("alien", "ESWN")]
    public void HangarsUseDistinctSupportedPairsWithClearApproachLanes(string kind, string directions)
    {
        const float radius = 12.5f;
        var station = new Station(new StationDef { Id = "test", Kind = kind, X = 72, Y = -38, Radius = radius });
        var grid = station.Grid;
        Assert.Same(grid, PortLayout.Grid(kind));
        Assert.Equal(directions.Length, PortLayout.Count(grid));
        for (int level = 1; level <= StationGrowth.MaxLevel; level++)
        {
            station.Level = level;
            var cells = new HashSet<(int, int)>();
            var traffic = new HashSet<(int, int)>();
            float pitch = grid.Span(radius, level) / grid.Size;
            for (int slot = 0; slot < directions.Length; slot++)
            {
                int side = PortLayout.Side(grid, slot);
                Assert.Equal(directions[slot], "ESWN"[side]);
                var normal = Outward[side];
                var tangent = new Vector2(-normal.Y, normal.X);
                var center = PortLayout.Center(grid, radius, level, slot);
                Assert.True(Vector2.Dot(center, normal) > 0);
                Assert.True(station.TryDock(station.Position + normal * radius, out _));
                Assert.False(station.TryDock(station.Position + normal * (radius + .01f), out _));
                foreach (float offset in new[] { -.5f, .5f })
                {
                    var p = center + tangent * (offset * pitch);
                    var cell = grid.CellAt(p, radius, level);
                    Assert.Equal("lock", grid[cell.X, cell.Y]);
                    Assert.True(cells.Add(cell));
                    Assert.True(Vector2.Distance(grid.NearestDock(p, radius, level), p) < .0001f);
                    var floor = grid.CellAt(p - normal * pitch, radius, level);
                    Assert.NotNull(grid[floor.X, floor.Y]);
                    for (int step = 1; step <= grid.Size; step++)
                    {
                        var lane = grid.CellAt(p + normal * (step * pitch), radius, level);
                        Assert.Null(grid[lane.X, lane.Y]);
                        Assert.True(traffic.Add(lane));
                    }
                }
            }
            Assert.Equal(grid.DockCount - (kind == "mining" ? 2 : 0), cells.Count);
        }
    }
}
