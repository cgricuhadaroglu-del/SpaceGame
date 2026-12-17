using System;
using System.Numerics;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>Orthographic moon positions and eclipses in planet-relative world units.</summary>
internal static class OrbitLight
{
    internal readonly record struct Frame(Vector2 Offset, float Depth, float Radius, float Rotation,
        float Light, Vector2 ShadowOffset, float ShadowRadius, float ShadowOpacity, bool InTransit)
    {
        public bool Front => Depth >= 0;
    }

    internal static float Spin(int seed, double seconds, float period)
    {
        double turns = SkyMotion.Phase(seed, 71) + (period > 0 ? seconds % period / period : 0);
        return (float)((turns - Math.Floor(turns)) * Math.Tau);
    }

    private static float Fade(float fraction)
    {
        float x = Math.Clamp(fraction, 0, 1);
        return x * x * (3 - 2 * x);
    }

    // The map specifies only the star's bearing. Assume it lies in the equatorial
    // plane and undo the foreshortening. Use the planet plane, not each moon's tilt,
    // so inclined moons can miss conjunction and all moons share a single light.
    internal static Vector3 Sun(float plane, float flat, float sunAngle)
    {
        flat = Math.Clamp(flat, 1e-6f, 1);
        var (sy, sx) = MathF.SinCos(sunAngle);
        float slope = MathF.Sin(sunAngle - plane) * MathF.Sqrt(1 - flat * flat) / flat;
        return Vector3.Normalize(new Vector3(sx, sy, slope));
    }

    // Angles are in radians. The observer is at +Z, the near half of the ring has local Y > 0.
    internal static Frame Project(Moon moon, double seconds, float planetRadius, float plane,
                                  float flat, float sunAngle)
    {
        flat = Math.Clamp(flat, 0, 1);
        float inclination = MathF.Sqrt(1 - flat * flat);
        var (s, c) = MathF.SinCos(Moons.Angle(moon, seconds));
        var (sin, cos) = MathF.SinCos(plane + moon.Tilt);
        Vector2 offset = new Vector2(c * cos - s * flat * sin, c * sin + s * flat * cos) * moon.Orbit;
        float depth = s * inclination;
        float radius = moon.Radius * (1 + .06f * depth);
        bool transit = depth > 0 && offset.Length() < planetRadius + radius;
        float rotation = moon.Irregular ? moon.Dir * Spin(moon.Seed, seconds, moon.Period * .27f)
                                        : MathF.Atan2(-offset.Y, -offset.X);

        var axis = Sun(plane, flat, sunAngle);
        var position = new Vector3(offset, depth * moon.Orbit);
        float along = Vector3.Dot(position, axis);
        Vector3 miss = position - along * axis;
        float distance = miss.Length();
        float light = 1, shadowRadius = 0, opacity = 0;
        var shadow = Vector2.Zero;
        if (along < 0)
        {
            // Traverse the penumbra over one apparent moon diameter.
            float obscured = Fade((planetRadius + moon.Radius - distance) / (2 * moon.Radius));
            light -= .86f * obscured;
        }
        else if (distance < planetRadius)
        {
            // First intersection of the shadow ray with the sphere, on the sunlit side.
            float halfChord = MathF.Sqrt(planetRadius * planetRadius - distance * distance);
            Vector3 hit = miss + halfChord * axis;
            var (sy, sx) = MathF.SinCos(sunAngle);
            var sun = new Vector2(sx, sy);
            float forward = hit.X * sx + hit.Y * sy;
            if (hit.Z > 0 && forward > 0)
            {
                // Foreshorten the spot at the limb. Keep the entire footprint on the
                // disc by moving its centre only along the projected ray.
                float lateral = offset.Y * sx - offset.X * sy;
                shadowRadius = Math.Clamp(planetRadius - MathF.Abs(lateral), 0, moon.Radius);
                float inner = planetRadius - shadowRadius;
                float limit = MathF.Sqrt(MathF.Max(0, inner * inner - lateral * lateral));
                shadow = MathF.Min(forward, limit) * sun + lateral * new Vector2(-sy, sx);
                opacity = Fade(hit.Z / (.45f * planetRadius)) * Fade(halfChord / (.5f * planetRadius))
                        * Fade(forward / moon.Radius) * Fade(shadowRadius / moon.Radius);
            }
        }
        return new(offset, depth, radius, rotation, light, shadow, shadowRadius, opacity, transit);
    }
}
