using System;
using System.Collections.Generic;

namespace Uzay.Game;

// Texture coverage metadata only. The artwork, filtering and UVs are unchanged.
// A retained cell includes a transparent apron for bilinear and mip filtering.
internal static class SkyCoverage
{
    internal const int Edge = 32;
    internal const int Guard = 8;
    internal readonly record struct Cell(int X, int Y);
    internal static Cell[]? Read(ReadOnlySpan<byte> rgba, int side)
    {
        if (side <= 0 || side > 2048 || side % Edge != 0 || rgba.Length < side * side * 4)
            return null;
        int n = side / Edge;
        var used = new bool[n * n];
        int count = 0;
        for (int y = 0; y < side; y++)
        for (int x = 0; x < side; x++)
        {
            if (rgba[4 * (y * side + x) + 3] == 0) continue;
            int x0 = Math.Max(0, x - Guard) / Edge;
            int x1 = Math.Min(side - 1, x + Guard) / Edge;
            int y0 = Math.Max(0, y - Guard) / Edge;
            int y1 = Math.Min(side - 1, y + Guard) / Edge;
            for (int row = y0; row <= y1; row++)
            for (int col = x0; col <= x1; col++)
            {
                int index = row * n + col;
                if (used[index]) continue;
                used[index] = true;
                if (++count > used.Length / 2) return null;
            }
        }
        if (count == 0) return null;
        var cells = new List<Cell>(count);
        for (int i = 0; i < used.Length; i++)
            if (used[i]) cells.Add(new Cell(i % n * Edge, i / n * Edge));
        return cells.ToArray();
    }
}
