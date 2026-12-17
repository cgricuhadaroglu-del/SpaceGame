using System;

namespace Uzay.Game;

/// <summary>Logical viewport coordinates. Center a short final row independently.</summary>
internal readonly record struct ConsoleLayout(int Columns, int Rows, int Width, int Height, int Left, int Top)
{
    internal const int SideClearance = 222;
    internal const int ListClearance = 266; // includes the nearby list and its margins
    internal static int Space(int viewport) => Math.Max(138, viewport - ListClearance - SideClearance);
    internal static int Start(int viewport, int extent) => Math.Max(ListClearance, (viewport - extent) / 2);

    internal static ConsoleLayout Fit(int viewport, int bottom, int count)
    {
        int available = Space(viewport);
        int columns = Math.Clamp(available / 138, 1, count);
        int rows = (count + columns - 1) / columns;
        columns = (count + rows - 1) / rows;
        int width = Math.Min(184, available / columns);
        int height = rows == 1 ? 62 : 52;
        return new(columns, rows, width, height, Start(viewport,columns * width), bottom - height * rows);
    }

    internal (int X, int Y) Slot(int index, int count)
    {
        int column = index % Columns, row = index / Columns;
        int indent = (Columns - Math.Min(Columns, count - row * Columns)) * Width / 2;
        return (Left + column * Width + indent, Top + row * Height);
    }

    // At least one illuminated segment while there is charge. A full bar is reserved for full capacity.
    internal static int Segments(float fraction, int count) =>
        !(fraction > 0) ? 0 : fraction >= 1 ? count : Math.Clamp((int)MathF.Round(fraction * count), 1, count - 1);
}
