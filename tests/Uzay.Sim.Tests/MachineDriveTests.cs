using SpaceNext;

namespace Uzay.Sim.Tests;

public class MachineDriveTests
{
    [Theory]
    [InlineData(15)]
    [InlineData(24)]
    [InlineData(60)]
    [InlineData(144)]
    public void GovernorTracksLoadRegardlessOfFrameRate(int fps)
    {
        var stepped = new MachineDrive();
        var direct = new MachineDrive();
        foreach (var drive in new[] { stepped, direct }) drive.Sample(0,1,0,0);
        for (int i=1; i<=3*fps; i++) stepped.Sample(i/(double)fps,1,i<=fps?1:0,0);
        direct.Sample(1,1,1,0);
        direct.Sample(3,1,0,0);
        Assert.Equal(direct.Turns,stepped.Turns,5);
        Assert.Equal(direct.Load,stepped.Load,5);
        Assert.InRange(stepped.Load,.20f,.25f);
    }

    [Fact]
    public void IdleTurnsPauseAndPowerLossHoldThenResumeWithoutCatchup()
    {
        var m = new MachineDrive();
        m.Sample(0,1,0,0);
        m.Sample(1,1,0,0);
        Assert.Equal(.17f,m.Turns,5);
        m.Sample(1,1,1,1);
        Assert.Equal(0,m.Load);
        m.Sample(60,0,1,1);
        Assert.Equal(.17f,m.Turns,5);
        m.Sample(61,1,0,0);
        Assert.Equal(.34f,m.Turns,5);
    }

    [Fact]
    public void HeatDrivesCoolingAndReloadResetsPhase()
    {
        var m = new MachineDrive();
        m.Sample(43,1,0,0);
        m.Sample(44,1,0,1);
        Assert.InRange(m.Turns,.4f,.55f);
        Assert.True(m.Load>.9f);
        m.Sample(0,1,0,0);
        Assert.Equal(0,m.Turns);
        Assert.Equal(0,m.Load);
    }
}
