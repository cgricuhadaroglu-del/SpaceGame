using Uzay.Game;

namespace Uzay.Sim.Tests;

public class ConsoleLayoutTests
{
    [Theory]
    [InlineData(768)]
    [InlineData(854)]
    [InlineData(1024)]
    [InlineData(1152)]
    [InlineData(1280)]
    [InlineData(1366)]
    [InlineData(1920)]
    [InlineData(3440)]
    public void EmergencyRowsRemainClearOfTheRadarAndCommands(int width)
    {
        for (int count = 2; count <= 7; ++count)
        {
            var meter = ConsoleLayout.Fit(width, 384, count);
            var tiles = Enumerable.Range(0, count).Select(i => meter.Slot(i,count)).ToArray();
            Assert.True(meter.Width >= 138);
            Assert.True(meter.Top > 110);
            foreach (var slot in tiles)
            {
                Assert.InRange(slot.X, 266, width - 222 - meter.Width);
                Assert.True(slot.Y + meter.Height <= 384);
                Assert.Single(tiles.Where(b => Math.Abs(slot.X-b.X)<meter.Width && Math.Abs(slot.Y-b.Y)<meter.Height));
            }
        }
    }

    [Theory]
    [InlineData(-0.1f, 0)]
    [InlineData(0, 0)]
    [InlineData(0.001f, 1)]
    [InlineData(0.5f, 8)]
    [InlineData(0.999f, 15)]
    [InlineData(1, 16)]
    [InlineData(1.3f, 16)]
    public void GaugeDoesNotRoundLowToEmptyOrNearlyFullToFull(float fraction, int expected) =>
        Assert.Equal(expected, ConsoleLayout.Segments(fraction, 16));
}
