using System.Runtime.CompilerServices;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;

namespace SpaceNext;

// A refit creates a new design. Only immutable mount indices belong here,
// never per-ship power, heat, damage, animation, targeting or stock.
internal sealed class FlightGeometry
{
    static readonly ConditionalWeakTable<ShipDesign, FlightGeometry> designs = new();
    public static FlightGeometry For(ShipDesign design) => designs.GetValue(design, static d => new(d));
    public readonly int[] Engines, Machines, Cores;
    public readonly int LongMount;

    FlightGeometry(ShipDesign design)
    {
        List<int> jets = [], machines = [], cores = [];
        for (int i=0; i<design.Parts.Count; i++)
        {
            var def=design.Parts[i].Def;
            LongMount=Math.Max(LongMount,Math.Max(def.Width,def.Height));
            if (def.Category==PartCategory.Engine) jets.Add(i);
            if (def.Category==PartCategory.Reactor && def.Width==def.Height) cores.Add(i);
            if (def.Category==PartCategory.Engine ||
                def.Id is "reactor_small" or "fabricator" or "refinery" or "shield_generator" or "cargo_bay")
                machines.Add(i);
        }
        Engines=jets.ToArray();
        Machines=machines.ToArray();
        Cores=cores.ToArray();
    }

    // Bounds describe the inverse-transformed visible canvas. Keep anything
    // tangent to an edge; invalid camera/geometry falls back to normal drawing.
    public static bool Outside(float left,float top,float right,float bottom,float x,float y,float radius)
    {
        if (!(right>left && bottom>top && radius>=0) || !float.IsFinite(radius) ||
            !float.IsFinite(x) || !float.IsFinite(y)) return false;
        return x+radius<left || x-radius>right || y+radius<top || y-radius>bottom;
    }

    // A rail slug has the longest tail. With pivot .39 its farthest corner
    // is 65 * sqrt(.89²+.5²) < 67. Exhaust of both torpedo jets fits as well.
    public static float RoundReach(float scale) => 68f*Math.Abs(scale);

    // Only subpixel mechanisms on ordinary, sealed hulls qualify. Two
    // thresholds keep the presentation stable during a slow camera pass.
    public static bool SmallFittings(bool active,float zoom,float projected) =>
        zoom>0 && zoom<=(active?.70f:.63f) && projected>0 && projected<=(active?80f:72f);
}
