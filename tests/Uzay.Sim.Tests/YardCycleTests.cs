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
        Assert.Equal(1, YardCycle.Sample(25).Panel(1).Scorch);
        Assert.Equal(0, YardCycle.Sample(29).Panel(1).Scorch);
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
}
