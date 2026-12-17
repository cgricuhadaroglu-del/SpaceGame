using System.Numerics;
using System.Runtime.CompilerServices;
using Uzay.Sim.World;

namespace Uzay.Sim.Combat;

/// <summary>Broad phase for large salvos. The endpoint and exact radius test
/// still belong to Round12. Mined-out rocks keep their existing cover semantics.</summary>
internal sealed class RockCover
{
    private static readonly ConditionalWeakTable<Simulation, RockCover> Cache = new();
    private readonly Dictionary<(int x, int y), List<Asteroid>> cells = new();
    private Asteroid[] snapshot = [];
    private bool valid;

    // Positions and radii are init-only. Compare references once per volley to
    // catch system transitions and even same-count replacement in a live list.
    internal static RockCover? For(Simulation sim, int shots)
    {
        var rocks = sim.CurrentSystem.Asteroids;
        if (shots < 16 || rocks.Count < 16) return null;
        var cover = Cache.GetValue(sim, static _ => new());
        if (!System.Runtime.InteropServices.CollectionsMarshal.AsSpan(rocks).SequenceEqual(cover.snapshot))
            cover.Rebuild(rocks);
        return cover.valid ? cover : null;
    }

    private const float Cell = 32;
    private static int Index(float position) => (int)MathF.Floor(position / Cell);

    private void Rebuild(List<Asteroid> rocks)
    {
        snapshot = rocks.ToArray();
        cells.Clear();
        valid = false;
        foreach (var rock in rocks)
        {
            var p = rock.Position;
            float r = rock.Radius;
            // Unusual modded coordinates and oversized objects use the linear path.
            if (!(r >= 0 && r <= Cell && MathF.Abs(p.X) < 1e9f && MathF.Abs(p.Y) < 1e9f)) return;
            for (int x = Index(p.X - r); x <= Index(p.X + r); x++)
            for (int y = Index(p.Y - r); y <= Index(p.Y + r); y++)
            {
                if (!cells.TryGetValue((x, y), out var bucket)) cells[(x, y)] = bucket = [];
                bucket.Add(rock);
            }
        }
        valid = true;
    }

    internal bool Blocks(Vector2 at) =>
        cells.TryGetValue((Index(at.X), Index(at.Y)), out var bucket) && Round12.BlockedByRock(bucket, at);
}
