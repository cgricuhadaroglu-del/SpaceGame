using Uzay.Game;

namespace Uzay.Sim.Tests;

public class QuaySequenceTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    public void ReverseJetsDoNotFireOnClampedOrPoweredVisitors(int index)
    {
        int braking=0, reversing=0, scanning=0;
        for (int tick=0;tick<60*PortCycle.Period(index);tick++)
        {
            var c=PortCycle.Sample(index,tick/60d);
            Assert.InRange(c.CounterThrust,0,1);
            if (c.CounterThrust>0)
            {
                Assert.Equal(0,c.Throttle);
                Assert.Equal(0,c.Clamp);
                Assert.False(c.Docked);
                Assert.Equal(0,c.Turn);
                if (c.Phase<PortCycle.Arrival) braking++;
                else reversing++;
            }
            var tool=HoistCycle.Sample(index,c.Transfer);
            if (tool.Scan<=0) continue;
            Assert.Equal(1,c.Clamp);
            Assert.Equal(0,c.Distance);
            Assert.Equal(CargoMount.Claw,tool.Mount);
            Assert.Equal(1,tool.Grip);
            Assert.Equal(1,tool.Lift);
            scanning++;
        }
        Assert.True(braking>50 && reversing>30 && scanning>30);
    }

    [Fact]
    public void TheArcLeavesASeamOnlyBehindItsTip()
    {
        for(int i=0; i<DroneCycle.BeadCount; i++)
        {
            float peak=0;
            var bead=DroneCycle.WeldPoint(1,112,DroneCycle.BeadPhase(i));
            for(int n=0;n<=1000;n++)
            {
                float t=n/1000f;
                float heat=DroneCycle.BeadHeat(i,t);
                if (heat<=0) continue;
                Assert.InRange(t,.37f,.95f);
                var tip=DroneCycle.WeldPoint(1,112,t);
                Assert.True(bead.X<=tip.X);
                Assert.Equal(bead.Y,tip.Y);
                peak=Math.Max(peak,heat);
            }
            Assert.True(peak>.95f);
        }
    }

    [Fact]
    public void HeatedJigsFollowBothDirectionsOfTheAssemblyCarriage()
    {
        for(int stage=0;stage<12;stage++)
        {
            int active=3-Math.Abs(stage%6-3);
            for(int die=0;die<4;die++)
            {
                var heat=PortCycle.DieHeat(stage+.18f,die);
                Assert.Equal(active==die, heat>.9f);
                Assert.Equal(heat,PortCycle.DieHeat(stage+.18f+6,die),4);
            }
        }
    }
}
