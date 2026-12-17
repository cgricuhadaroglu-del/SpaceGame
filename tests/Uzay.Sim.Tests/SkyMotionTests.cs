using System.Numerics;
using Uzay.Game;

namespace Uzay.Sim.Tests;

public sealed class SkyMotionTests
{
    private static readonly SkyMotion.Plane[] Planes =
        [SkyMotion.Far, SkyMotion.Bank, SkyMotion.Rift, SkyMotion.Middle, SkyMotion.Plume, SkyMotion.Near, SkyMotion.Dust];

    private static float Wrapped(float offset, float pitch) => offset - pitch * MathF.Round(offset / pitch);

    [Theory]
    [InlineData(-500000, 500000)]
    [InlineData(0, 0)]
    [InlineData(4200, -7000)]
    public void FlightMovesNearLayersFasterThanDistantStars(int x, int y)
    {
        float previous = 0;
        var p = new Vector2(x, y);
        foreach (var layer in Planes)
        {
            var (a, pitch) = SkyMotion.Project(layer, p, 1, -7021, 1, 1);
            var (b, _) = SkyMotion.Project(layer, p + new Vector2(128, -64), 1, -7021, 1, 1);
            var shift = Wrapped(a.X - b.X, pitch);
            Assert.True(shift > previous);
            Assert.InRange(Math.Abs(shift - 128 * layer.Depth), 0, .001f);
            Assert.InRange(Math.Abs(Wrapped(b.Y - a.Y, pitch) - 64 * layer.Depth), 0, .001f);
            previous = shift;
        }
    }

    [Theory]
    [InlineData(.01f)]
    [InlineData(1)]
    [InlineData(6)]
    [InlineData(20)]
    public void WholePeriodsMatchEvenForNegativeCoordinates(float zoom)
    {
        foreach (var layer in Planes)
        {
            var p = new Vector2(-815, -437);
            var (a, pitch) = SkyMotion.Project(layer, p, zoom, 99, 3, 1.2f);
            var (b, _) = SkyMotion.Project(layer, p - new Vector2(layer.Pitch / layer.Depth), zoom, 99, 3, 1.2f);
            Assert.True(pitch > 0);
            Assert.InRange(Math.Abs(Wrapped(a.X - b.X, pitch)), 0, .001f);
            Assert.InRange(Math.Abs(Wrapped(a.Y - b.Y, pitch)), 0, .001f);
        }
    }

    [Fact]
    public void ZoomAndViewportKeepTheSameCelestialCoordinates()
    {
        foreach (var layer in Planes)
        {
            var p = new Vector2(9201, -8854);
            var (a, pitch) = SkyMotion.Project(layer, p, .2f, 553, 3, .78f);
            var (b, enlarged) = SkyMotion.Project(layer, p, 4, 553, 3, 1.65f);
            Assert.True(enlarged > pitch);
            Assert.True(Vector2.Distance(a / pitch, b / enlarged) < .00001f);
        }
    }

    [Fact]
    public void ReenteringASystemRestoresTheSameView()
    {
        var p = new Vector2(-6300, -1);
        var start = SkyMotion.Project(SkyMotion.Rift, p, 1, int.MinValue, 4, 1);
        var next = SkyMotion.Project(SkyMotion.Rift, p, 1, int.MinValue + 1, 4, 1);
        Assert.NotEqual(start.Center, next.Center);
        Assert.Equal(start, SkyMotion.Project(SkyMotion.Rift, p, 1, int.MinValue, 4, 1));
        Assert.NotEqual(start.Center, SkyMotion.Project(SkyMotion.Rift, p, 1, int.MinValue, 5, 1).Center);
    }
}
