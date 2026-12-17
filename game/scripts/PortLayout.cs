using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Numerics;
using Uzay.Sim.Data;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>Paired locks from the immutable station plan. A slot is not necessarily a compass side.</summary>
internal static class PortLayout
{
    private readonly record struct Berth(Vector2 Cells, int Side);
    private static readonly ConcurrentDictionary<StructureGrid, Berth[]> Plans = new();
    private static readonly ConcurrentDictionary<string, StructureGrid> Previews = new();

    // A preview may show a different hull than the first station of the current system.
    internal static StructureGrid Grid(string kind) => Previews.GetOrAdd(kind, static key =>
        new Station(new StationDef { Id = "preview", Kind = key }).Grid);

    private static Berth[] Slots(StructureGrid grid) => Plans.GetOrAdd(grid, Find);
    internal static int Count(StructureGrid grid) => Slots(grid).Length;
    internal static int Side(StructureGrid grid, int slot) => Slots(grid)[slot].Side;
    internal static Vector2 Center(StructureGrid grid, float radius, int level, int slot) =>
        Slots(grid)[slot].Cells * (grid.Span(radius, level) / grid.Size);

    private static Berth[] Find(StructureGrid grid)
    {
        var slots = new List<Berth>(grid.DockCount / 2);
        // Clockwise from east, then plan order within a side. The forge has two
        // north-facing locks. The mine's single-lock pads cannot host a gantry.
        for (int side = 0; side < 4; side++)
        {
            var (dx, dy) = side switch { 0 => (1, 0), 1 => (0, 1), 2 => (-1, 0), _ => (0, -1) };
            int tx = dy == 0 ? 0 : 1, ty = dx == 0 ? 0 : 1;
            for (int y = 0; y < grid.Size; y++)
            for (int x = 0; x < grid.Size; x++)
            {
                if (grid[x, y] != "lock" || grid[x + tx, y + ty] != "lock") continue;
                if (grid[x - dx, y - dy] == null || grid[x + tx - dx, y + ty - dy] == null) continue;
                bool clear = true;
                for (int i = 1; i < grid.Size; i++)
                {
                    int u = x + i * dx, v = y + i * dy;
                    if (grid[u, v] == null && grid[u + tx, v + ty] == null) continue;
                    clear = false;
                    break;
                }
                if (!clear) continue;
                var center = new Vector2(x + .5f * (1 + tx), y + .5f * (1 + ty));
                slots.Add(new Berth(center - new Vector2(grid.Size / 2), side));
            }
        }
        return slots.ToArray();
    }
}
