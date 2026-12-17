using System;
using System.Numerics;

namespace Uzay.Game;

/// <summary>One period of an authored sky layer, relative to the centre of the viewport.</summary>
internal static class SkyMotion
{
    internal readonly record struct Plane(float Pitch, float Depth, float Magnification);
    internal static readonly Plane Far = new(1043, .018f, .017f);
    internal static readonly Plane Bank = new(1680, .031f, .035f);
    internal static readonly Plane Rift = new(1830, .053f, .05f);
    internal static readonly Plane Middle = new(1187, .089f, .073f);
    internal static readonly Plane Plume = new(1520, .121f, .084f);
    internal static readonly Plane Near = new(1379, .226f, .142f);

    internal static readonly Plane Dust = new(1123, .355f, .158f);

    // One stable orientation per system. Never consume the simulation's random stream.
    internal static float Phase(int seed, uint channel)
    {
        uint bits = unchecked((uint)seed + 0x9e3779b9u * channel);
        bits = unchecked((bits ^ (bits >> 16)) * 0x7feb352du);
        bits = unchecked((bits ^ (bits >> 15)) * 0x846ca68bu);
        return ((bits ^ (bits >> 16)) >> 8) / 16777216f;
    }

    // Reduce in texture space before scaling. Zoom must never drag an entire
    // distant field along with the camera when the player is far from the origin.
    internal static (Vector2 Center, float Pitch) Project(Plane plane, Vector2 camera, float zoom,
                                                          int seed, uint channel, float density)
    {
        var pitch = plane.Pitch * density * (1 + MathF.Log2(Math.Clamp(zoom, .125f, 8f)) * plane.Magnification);
        float Shift(float pos, uint axis)
        {
            double phase = Phase(seed, axis) - (double)pos * plane.Depth / plane.Pitch;
            return (float)(phase - Math.Floor(phase) - .5) * pitch;
        }
        return (new(Shift(camera.X, 2 * channel), Shift(camera.Y, 2 * channel + 1)), pitch);
    }
}
