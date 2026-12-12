using Uzay.Sim;

namespace Uzay.Sim.Tests;

public class SimClockTests
{
    [Fact]
    public void OneSecondAtNormalSpeed_Runs60Steps()
    {
        var clock = new SimClock();
        int total = 0;
        for (int i = 0; i < 60; i++) total += clock.Advance(1.0 / 60);
        // Kayan nokta birikimi nedeniyle 59 veya 60 olabilir; kalan bir sonraki karede koşar.
        Assert.InRange(total, 59, 60);
        total += clock.Advance(1.0 / 600);
        Assert.Equal(60, total);
    }

    [Fact]
    public void StepCount_IsIndependentOfFrameRate()
    {
        var a = new SimClock();
        var b = new SimClock();
        for (int i = 0; i < 30; i++) a.Advance(1.0 / 30);   // 30 FPS, 1 sn
        for (int i = 0; i < 144; i++) b.Advance(1.0 / 144); // 144 FPS, 1 sn
        a.Advance(1e-6); b.Advance(1e-6);
        Assert.Equal(a.Tick, b.Tick);
    }

    [Fact]
    public void Paused_RunsNoSteps()
    {
        var clock = new SimClock { Paused = true };
        Assert.Equal(0, clock.Advance(1.0));
        Assert.Equal(0, clock.Tick);
    }

    [Theory]
    [InlineData(0.5, 30)]
    [InlineData(2.0, 120)]
    [InlineData(4.0, 240)]
    public void Speed_ScalesSteps(double speed, int expected)
    {
        var clock = new SimClock { Speed = speed };
        long total = 0;
        for (int i = 0; i < 100; i++) total += clock.Advance(0.01);
        total += clock.Advance(1e-6);
        Assert.Equal(expected, total);
    }

    [Fact]
    public void InvalidSpeed_Throws()
    {
        var clock = new SimClock();
        Assert.Throws<ArgumentOutOfRangeException>(() => clock.Speed = 3.0);
    }

    [Fact]
    public void HugeFrame_IsCapped()
    {
        var clock = new SimClock();
        Assert.Equal(SimClock.MaxStepsPerFrame, clock.Advance(10.0));
        Assert.Equal(0, clock.Advance(0)); // birikmiş fazlalık atıldı
    }
}
