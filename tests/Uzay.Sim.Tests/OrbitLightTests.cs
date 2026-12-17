using System.Numerics;
using Uzay.Game;
using Uzay.Sim.World;

namespace Uzay.Sim.Tests;

public sealed class OrbitLightTests
{
    static readonly Moon Moon = new("ice", 1.5f, 24, 100, 0, 1, false, 0, 87);
    const float Quarter = MathF.PI / 2;
    static void Close(float a, float b) => Assert.InRange(MathF.Abs(a - b), 0, .0001f);

    [Theory]
    [InlineData(0)]
    [InlineData(.32f)]
    [InlineData(.74f)]
    [InlineData(1)]
    public void StarBearingAndOrbitalPlaneAgree(float flat)
    {
        const float plane = .9f, bearing = 2.1f;
        Vector3 sun = OrbitLight.Sun(plane, flat, bearing);
        Close(sun.Length(), 1);
        Close(MathF.Atan2(sun.Y, sun.X), bearing);
        float across = sun.Y * MathF.Cos(plane) - sun.X * MathF.Sin(plane);
        Close(across * MathF.Sqrt(1 - flat * flat), sun.Z * flat);
    }

    [Fact]
    public void SameProjectedDiscCanShowTransitOrOccultation()
    {
        var near = OrbitLight.Project(Moon, 25, 10, 0, .32f, Quarter);
        var far = OrbitLight.Project(Moon, 75, 10, 0, .32f, Quarter);
        Assert.True(near.Front && near.InTransit);
        Assert.False(far.Front || far.InTransit);
        Close(near.Depth, -far.Depth);
        Assert.True(near.Radius > Moon.Radius && far.Radius < Moon.Radius);
        Close(near.Offset.Length(), .32f * Moon.Orbit);
        Close(far.Offset.Length(), near.Offset.Length());
        Close(near.Light, 1);
        Close(near.ShadowOpacity, 1);
        Close(near.ShadowOffset.X, 0);
        Close(near.ShadowOffset.Y, 3.2f);
        Close(far.Light, .14f);
        Close(far.ShadowOpacity, 0);
    }

    [Fact]
    public void LightAndObserverDepthAreIndependent()
    {
        var a = OrbitLight.Project(Moon, 25, 10, 0, .65f, Quarter);
        var b = OrbitLight.Project(Moon, 25, 10, 0, .65f, -Quarter);
        Assert.True(a.Front && b.Front);
        Assert.False(a.InTransit);
        Assert.Equal(a.Offset, b.Offset);
        Close(a.ShadowOpacity, 1);
        Close(b.Light, .14f);
        Close(b.ShadowOpacity, 0);
        var hidden = OrbitLight.Project(Moon, 75, 10, 0, .65f, -Quarter);
        Close(hidden.Light, 1);
        Close(hidden.ShadowOpacity, 0);
    }

    [Fact]
    public void EclipseEntersPenumbraGraduallyAndCanMissAtHighTilt()
    {
        float LightAt(float distance)
        {
            float phase = MathF.PI - MathF.Asin(distance / Moon.Orbit);
            return OrbitLight.Project(Moon with { Phase = phase }, 0, 10, 0, .45f, 0).Light;
        }
        Close(LightAt(8.5f), .14f);
        Close(LightAt(10), .57f);
        Close(LightAt(11.5f), 1);
        Assert.True(LightAt(9.2f) < LightAt(9.7f));
        var high = Moon with { Tilt = .25f, Orbit = 48, Phase = MathF.PI };
        Close(OrbitLight.Project(high, 0, 8, 0, .32f, 0).Light, 1);
        Close(OrbitLight.Project(high with { Tilt = 0 }, 0, 8, 0, .32f, 0).Light, .14f);
    }

    [Fact]
    public void RotationFollowsTidalLockAndRetrogradeMotion()
    {
        var tilted = Moon with { Tilt = -.2f };
        var a = OrbitLight.Project(tilted, 13, 10, .4f, .33f, .6f);
        var b = OrbitLight.Project(tilted with { Dir = -1 }, 87, 10, .4f, .33f, .6f);
        Close(Vector2.Distance(a.Offset, b.Offset), 0);
        Close(MathF.Cos(a.Rotation) * a.Offset.X + MathF.Sin(a.Rotation) * a.Offset.Y, -a.Offset.Length());
        Close(Vector2.Distance(a.Offset, OrbitLight.Project(Moon, 13, 10, .2f, .33f, .6f).Offset), 0);
        Assert.NotEqual(a.Rotation, OrbitLight.Project(tilted with { Irregular = true }, 13, 10, .4f, .33f, .6f).Rotation);
    }

    [Fact]
    public void PausingRevisitingAndLargeTimesPreserveRotation()
    {
        double instant = 6400000000.25;
        var first = OrbitLight.Project(Moon, instant, 10, .1f, .32f, .3f);
        _ = OrbitLight.Project(Moon, 0, 10, 3, .5f, .1f);
        Assert.Equal(first, OrbitLight.Project(Moon, instant, 10, .1f, .32f, .3f));
        Close(Vector2.Distance(first.Offset, OrbitLight.Project(Moon, .25, 10, .1f, .32f, .3f).Offset), 0);
        float phase = OrbitLight.Spin(42, instant, 32);
        Close(phase, OrbitLight.Spin(42, .25, 32));
        Close(phase, OrbitLight.Spin(42, instant + 32, 32));
        Assert.NotEqual(phase, OrbitLight.Spin(43, instant, 32));
        Assert.NotEqual(phase, OrbitLight.Spin(42, instant + .01, 32));
    }

    [Fact]
    public void GeneratedShadowsStayOnDaySideAndFollowStarRays()
    {
        var galaxy = GalaxyGenerator.Generate(TestData.LoadGalaxy() with { SystemCount = 32 }, TestData.LoadEconomy(), 42);
        int shadows = 0, eclipses = 0, transits = 0;
        foreach (var system in galaxy.Systems)
        for (int i = 0; i < system.Planets.Count; i++)
        {
            var p = system.Planets[i];
            bool ring = Celestials.PlanetLook(galaxy.Seed, system.Id, i, p.Type).Ring;
            float flat = ring ? .32f + .1f * (i % 3) : .58f + .08f * (i % 3);
            float bearing = p.Angle + MathF.PI;
            var sun = new Vector2(MathF.Cos(bearing), MathF.Sin(bearing));
            foreach (var moon in Moons.For(galaxy.Seed, system, i))
            for (int k = 0; k < 72; k++)
            {
                var f = OrbitLight.Project(moon, k * moon.Period / 72, p.Size, .4f + .7f * i, flat, bearing);
                Close(new Vector3(f.Offset, moon.Orbit * f.Depth).Length(), moon.Orbit);
                Assert.InRange(f.Light, .1399f, 1);
                Assert.InRange(f.ShadowOpacity, 0, 1);
                if (f.Light < .2f) eclipses++;
                if (f.InTransit) transits++;
                if (f.ShadowOpacity == 0) continue;
                Close(f.Light, 1);
                var ray = f.Offset - f.ShadowOffset;
                Close(ray.X * sun.Y - ray.Y * sun.X, 0);
                Assert.True(Vector2.Dot(ray, sun) > 0);
                Assert.True(Vector2.Dot(f.ShadowOffset, sun) >= -.0001f);
                Assert.True(f.ShadowOffset.Length() + f.ShadowRadius <= p.Size + .0001f);
                if (f.ShadowOpacity > .5f) shadows++;
            }
        }
        Assert.True(shadows > 0 && eclipses > 0 && transits > 0);
    }
}
