using Godot;
using Uzay.Game;
using Uzay.Sim.World;

namespace SpaceNext;

public static partial class Hooks
{
    static void PortTraffic(WorldDecor world, Vector2 center, float radius, float clock, float phase, Station station)
    {
        StationTraffic.DrawApproaches(world, center, radius, clock, phase, station, Gfx.Q >= 2 ? 3 : 1);
    }

    // Existing linked runtimes expect this signature and a null result to skip
    // the old orbital drawing pass.
    public static Texture2D? Service(string path, WorldDecor world, Station station, Vector2 c,
                                     float r, float t, string style)
    {
        uint seed = 23;
        foreach (var ch in station.Id) seed = unchecked(seed * 37 + ch);
        PortTraffic(world, c, r, Settings.ScreenShake ? t : 0f, (seed % 3141) * .002f, station);
        return null;
    }
}
