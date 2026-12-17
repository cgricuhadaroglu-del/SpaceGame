using Uzay.Game;

namespace Uzay.Sim.Tests;

public class HoistCycleTests
{
    [Fact]
    public void ArmCanOnlyReachAnAlignedAndLatchedShip()
    {
        for (int index = 0; index < 3; index++)
        {
            bool reachesShip = false;
            for (int tick = 0; tick < PortCycle.Period(index) * 60; tick++)
            {
                var visit = PortCycle.Sample(index, tick / 60d);
                var arm = HoistCycle.Sample(index, visit.Transfer);
                if (arm.Reach == 0 && arm.Grip == 0) continue;
                Assert.True(visit.Docked);
                Assert.Equal(0, visit.Distance);
                Assert.Equal(0, visit.Turn);
                Assert.Equal(1, visit.Door);
                Assert.Equal(1, visit.Clamp);
                reachesShip |= arm.Reach == 1 && arm.Grip == 1;
            }
            Assert.True(reachesShip);
        }
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, true)]
    [InlineData(2, false)]
    public void EachVisitMovesOneParcelAndReturnsTheCarriage(int index, bool unload)
    {
        var initial = HoistCycle.Sample(index, 0);
        var end = HoistCycle.Sample(index, 1);
        Assert.Equal(unload ? CargoMount.Vessel : CargoMount.Bay, initial.Mount);
        Assert.Equal(unload ? CargoMount.Bay : CargoMount.Vessel, end.Mount);
        foreach (var rest in new[] { initial, end })
        {
            Assert.Equal(HoistCycle.Home, rest.Carriage(135));
            Assert.Equal(0, rest.Grip);
            Assert.Equal(0, rest.Lift);
        }

        int swaps = 0;
        var previous = initial.Mount;
        for (int step = 1; step <= 1000; step++)
        {
            var pose = HoistCycle.Sample(index, step / 1000f);
            if (pose.Mount != previous)
            {
                swaps++;
                Assert.Equal(0, pose.Lift);
                Assert.Equal(1, pose.Grip);
                bool atShip = pose.Mount == CargoMount.Vessel || previous == CargoMount.Vessel;
                Assert.Equal(atShip ? 135 : HoistCycle.Home, pose.Carriage(135));
            }
            if (pose.Reach > 0 && pose.Reach < 1 && pose.Mount == CargoMount.Claw)
            {
                Assert.Equal(1, pose.Grip);
                Assert.Equal(1, pose.Lift);
            }
            previous = pose.Mount;
        }
        Assert.Equal(2, swaps);
    }

    [Theory]
    [InlineData(15)]
    [InlineData(24)]
    [InlineData(60)]
    [InlineData(120)]
    public void HandoverDoesNotDependOnRenderCadence(int fps)
    {
        float last = HoistCycle.Home;
        int n = fps * 6;
        for (int frame = 0; frame <= n; frame++)
        {
            float t = frame / (float)n;
            var arm = HoistCycle.Sample(0, t);
            float parcel = arm.Mount == CargoMount.Vessel ? 135 : arm.Carriage(135);
            // Peak speed of the cubic is 1.5 times mean speed.
            Assert.InRange(parcel - last, 0, 1.5f * (135 - HoistCycle.Home) / (.38f * n) + .001f);
            Assert.Equal(arm, HoistCycle.Sample(2, t));
            last = parcel;
        }
        Assert.Equal(135, last);
    }
}
