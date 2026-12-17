using Uzay.Game;

namespace Uzay.Sim.Tests;

public sealed class YardCycleTests
{
    [Fact]
    public void NewBuildAndRefitUseOneLockAndTwoDifferentWorkOrders()
    {
        Assert.False(YardCycle.Sample(5).Refit);
        Assert.True(YardCycle.Sample(25).Refit);
        Assert.True(YardCycle.Sample(5).Panel(-1).Visible > 0);
        Assert.Equal(0, YardCycle.Sample(25).Panel(-1).Visible);
        Assert.Equal(1, YardCycle.Sample(24).Strip().Skin);
        Assert.Equal(0, YardCycle.Sample(29).Strip().Skin);
        Assert.Equal(YardCycle.Sample(5), YardCycle.Sample(45));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(20)]
    public void JigsAndCarriersAreInterlockedDuringAssembly(int start)
    {
        int welds = 0, launches = 0;
        for (int i = 0; i < 2400; i++)
        {
            var state = YardCycle.Sample(start + i / 120d);
            if (state.Lock > 0)
            {
                Assert.Equal(0, state.Ship);
                Assert.Equal(0, state.Thrust);
                Assert.Equal(1, state.Door);
            }
            if (state.Rail > 0 || state.Panel(1).Visible > 0 || state.Panel(-1).Visible > 0)
                Assert.Equal(1, state.Lock);
            if (state.Weld > 0)
            {
                Assert.Equal(0, state.Panel(1).Towing);
                Assert.Equal(0, state.Panel(-1).Towing);
                Assert.Equal(0, state.Power);
                welds++;
            }
            if (state.Thrust > 0 && state.Power > 0)
            {
                Assert.Equal(0, state.Lock);
                Assert.Equal(0, state.Rail);
                launches++;
            }
        }
        Assert.True(welds > 200 && launches > 200);
    }

    [Fact]
    public void MountChangesOnlyAfterThePanelReachesItsSocket()
    {
        foreach (int side in new[] { -1, 1 })
        {
            var last = YardCycle.Sample(0).Panel(side);
            for (int i = 1; i < 1200; i++)
            {
                var lift = YardCycle.Sample(i / 60d).Panel(side);
                if (last.Towing != lift.Towing)
                {
                    Assert.Equal(0, lift.X);
                    Assert.Equal(0, lift.Y);
                    Assert.Equal(1, lift.Visible);
                }
                last = lift;
            }
        }
    }

    [Theory]
    [InlineData(24)]
    [InlineData(60)]
    [InlineData(137)]
    public void DamagedSkinLeavesBeforeFreshSkinArrives(int hz)
    {
        int stripped = 0, inspected = 0;
        for (int i = 0; i < 40 * hz; i++)
        {
            var t = i / (double)hz;
            var state = YardCycle.Sample(t);
            var strip = state.Strip();
            Assert.Equal(state, YardCycle.Sample(t));
            if (strip.Skin > 0)
            {
                Assert.True(state.Refit);
                Assert.Equal(0, state.Panel(1).Visible);
                Assert.Equal(0, state.Weld);
            }
            if (strip.Grip > 0)
            {
                Assert.Equal(1, state.Lock);
                Assert.Equal(0, state.Ship);
                Assert.InRange(strip.Offset, 0, 114);
                Assert.InRange(strip.Approach, 0, 83);
                if (strip.Offset > 0) Assert.Equal(0, strip.Approach);
                stripped++;
            }
            if (state.Inspection > 0)
            {
                Assert.Equal(1, state.Lock);
                Assert.Equal(0, state.Weld);
                Assert.False(state.Cleared);
                Assert.InRange(state.Sweep, 0, 1);
                inspected++;
            }
            if (state.Cleared)
            {
                Assert.Equal(0, state.Lock);
                Assert.Equal(0, state.Rail);
                Assert.Equal(1, state.Power);
            }
            if (state.Power > 0 && state.Thrust > 0) Assert.True(state.Cleared);
        }
        Assert.True(stripped > hz);
        Assert.True(inspected > 2 * hz);
    }
}
