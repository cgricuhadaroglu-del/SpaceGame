using System.Numerics;
using Uzay.Game;

namespace Uzay.Sim.Tests;

public class DroneCycleTests
{
    [Fact]
    public void TheCradleDoesNotMoveBeforeOrAfterService()
    {
        var idle = DroneCycle.Sample(1, 95, 0);
        Assert.Equal(DroneCycle.Pad, idle.Position);
        Assert.Equal(idle, DroneCycle.Sample(1, 95, 1));
        Assert.Equal(0, idle.Thrust);
        Assert.Equal(0, idle.Weld);
        Assert.True(idle.Reach < 15);
    }

    [Theory]
    [InlineData(0, .425f)]
    [InlineData(1, .485f)]
    [InlineData(2, .390f)]
    public void WeldingTipTracksTheEngineAtEveryPortLevel(int index, float width)
    {
        for (int level = 1; level <= 4; level++)
        {
            float scale = width * 16 * 64 / (160 * 2 * (1.345f + .085f*level));
            float center = 32 + (index==2 ? 80 : 64)*scale;
            float travel = 0;
            var last = DroneCycle.Sample(index, center, 0);
            for (int tick=1; tick<=600; tick++)
            {
                float t = tick/600f;
                var drone = DroneCycle.Sample(index, center, t);
                Assert.InRange(Vector2.Distance(drone.Position,last.Position),0,2.5f);
                if (drone.Position.X >= 15 && t is < .22f or > .78f)
                    Assert.True(drone.Position.Y <= -82);
                if (drone.Weld > 0)
                {
                    Assert.Equal(0,drone.Thrust);
                    Assert.InRange(t,.37f,.63f);
                    var tip = drone.Position + new Vector2(MathF.Cos(drone.Yaw), MathF.Sin(drone.Yaw))*drone.Reach;
                    Assert.InRange(80 - (tip.X-center)/scale, 11.99f, 22.01f);
                    Assert.InRange(48 - tip.Y/scale, 76.99f, 77.01f);
                    travel += drone.Position.X - last.Position.X;
                }
                last=drone;
            }
            Assert.InRange(travel/scale,9.98f,10.01f);
        }
    }

    [Fact]
    public void PausingAndSeekingDoNotAdvanceOrRestartTheWeld()
    {
        var weld = DroneCycle.Sample(2,98,.505f);
        Assert.Equal(1,weld.Weld);
        for (int i=0; i<50; ++i)
        {
            DroneCycle.Sample(0,88,.74f);
            Assert.Equal(weld,DroneCycle.Sample(2,98,.505f));
        }
    }

    [Fact]
    public void DroneIsBackBeforeTheMooringReleases()
    {
        for (int index=0; index<3; index++)
        {
            int flights = 0;
            for (int frame=0; frame<PortCycle.Period(index)*24; frame++)
            {
                var cycle = PortCycle.Sample(index, frame/24d);
                var pose = DroneCycle.Sample(index, 92, cycle.Transfer);
                if (pose.Position == DroneCycle.Pad) continue;
                Assert.True(cycle.Docked);
                Assert.Equal(1, cycle.Clamp);
                Assert.Equal(0, cycle.Throttle);
                flights++;
            }
            Assert.InRange(flights, 150, 198);
        }
    }
}
