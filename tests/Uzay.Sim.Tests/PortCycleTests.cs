using Uzay.Game;

namespace Uzay.Sim.Tests;

public sealed class PortCycleTests
{
    [Fact]
    public void DispatchIsStableAndStaggered()
    {
        Assert.Equal(11,PortCycle.LocalTime("station_outpost",11));
        double previous=PortCycle.LocalTime("trade",1.5);
        Assert.NotEqual(previous,PortCycle.LocalTime("mine",1.5));
        Assert.Equal(1,PortCycle.LocalTime("trade",2.5)-previous,10);
        Assert.Equal(previous,PortCycle.LocalTime("trade",1.5));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void ServiceWorksOnlyWithStationaryShipLockedAndDoorsClear(int index)
    {
        int locked = 0, welding = 0, carrying = 0;
        for (int frame=0;frame<PortCycle.Period(index)*120;frame++)
        {
            var c = PortCycle.Sample(index,frame/120d);
            Assert.InRange(c.Distance,0,1);
            Assert.InRange(c.Visibility,0,1);
            if (c.Clamp>0)
            {
                Assert.True(c.Docked);
                Assert.Equal(0,c.Distance);
                Assert.Equal(0,c.Throttle);
                Assert.Equal(1,c.Door);
                Assert.Equal(1,c.Visibility);
                locked++;
            }
            if (c.Turn>0)
            {
                Assert.False(c.Docked);
                Assert.Equal(0,c.Clamp);
                Assert.True(c.Distance > .35f);
            }
            var arm = HoistCycle.Sample(index,c.Transfer);
            var bot = DroneCycle.Sample(index,98,c.Transfer);
            if (arm.Mount == CargoMount.Claw) carrying++;
            if (bot.Weld > 0) welding++;
            if (arm.Reach>0 || bot.Position!=DroneCycle.Pad) Assert.Equal(1,c.Clamp);
            if (c.Transfer is 0 or 1)
            {
                Assert.Equal(0,bot.Weld);
                Assert.Equal(0,arm.Reach);
                Assert.Equal((c.Transfer==1) != (index==1) ? CargoMount.Vessel : CargoMount.Bay,arm.Mount);
            }
        }
        Assert.True(locked>800 && welding>0 && carrying>0);
    }

    [Theory]
    [InlineData(15)]
    [InlineData(24)]
    [InlineData(30)]
    [InlineData(60)]
    [InlineData(120)]
    public void RateAndPauseDoNotChangeFramesOrSkipHandoffs(int fps)
    {
        for (int index = 0;index < 3;index++)
        {
            float period=PortCycle.Period(index);
            int changes=0;
            var previous = PortCycle.Sample(index,0);
            for(int frame=1;frame<=period*fps;frame++)
            {
                var c=PortCycle.Sample(index,(double)frame/fps);
                if (frame % fps==0) Assert.Equal(PortCycle.Sample(index, frame/fps),c);
                if (previous.Phase > c.Phase) Assert.Equal(0,c.Visibility);
                else if (HoistCycle.Sample(index,previous.Transfer).Mount != HoistCycle.Sample(index,c.Transfer).Mount)
                {
                    changes++;
                    Assert.Equal(1,c.Clamp);
                    Assert.Equal(1,c.Door);
                }
                previous=c;
            }
            Assert.Equal(2,changes);
            var clock = new SimClock();
            clock.Advance(1d/fps);
            clock.Paused=true;
            double start=clock.SimSeconds+clock.Alpha*SimClock.StepSeconds;
            for(int i=0;i<fps;i++)clock.Advance(1d/fps);
            Assert.Equal(PortCycle.Sample(index,start+9),PortCycle.Sample(index,clock.SimSeconds+clock.Alpha*SimClock.StepSeconds+9));
        }
    }
}
