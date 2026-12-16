using Uzay.Sim.Data;

namespace SpaceNext;

public static partial class Hooks
{
    // A192 HullDef.Width uses Max on the row lengths. The SizeClass getter
    // rescans every row through LINQ up to four times. These rendering-only
    // equivalents have no iterators, allocate nothing, and see edits immediately.
    public static int DisplayWidth(HullDef hull)
    {
        int width = 0;
        foreach (var row in hull.Layout) width = Math.Max(width, row.Length);
        return width;
    }

    public static int DisplaySize(HullDef hull)
    {
        int cells = 0;
        foreach (var row in hull.Layout)
            foreach (char c in row)
                if (c != '.' && ++cells == 200) return 4;
        return cells < 30 ? 0 : cells < 60 ? 1 : cells < 100 ? 2 : 3;
    }
}
