// Roslyn compiles these methods using only the framework libraries already
// referenced by the exported simulation.
internal static class Rows
{
    internal static int Count(string[] layout)
    {
        if (layout == null) throw new ArgumentNullException("source");
        int count = 0;
        foreach (string row in layout)
        {
            if (row == null) throw new ArgumentNullException("source");
            foreach (char c in row)
                if (c != '.') count = checked(count + 1);
        }
        return count;
    }

    internal static int Width(string[] layout)
    {
        int width = 0;
        foreach (string row in layout)
            if (row.Length > width) width = row.Length;
        return width;
    }
}
