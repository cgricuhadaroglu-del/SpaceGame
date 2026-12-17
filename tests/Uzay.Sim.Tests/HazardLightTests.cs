using SpaceNext;

namespace Uzay.Sim.Tests;

public class HazardLightTests
{
    [Fact]
    public void FireAndArcHaveDifferentSources()
    {
        var cold = HazardLight.Read(.14f,0,.6f,0,false,false,false);
        Assert.False(cold.Alert);
        var fire = HazardLight.Read(.14f,0,.6f,2,false,false,false);
        Assert.True(fire.Alert);
        Assert.Equal(1,fire.Heat);
        Assert.Equal(0,fire.Arc);
        var arc = HazardLight.Read(.14f,0,.6f,0,true,false,false);
        Assert.True(arc.Arc > .4f);
        Assert.Equal(0,arc.Heat);
        Assert.False(HazardLight.Read(.14f,0,1,0,true,false,false).Alert);
        Assert.False(HazardLight.Read(.14f,0,.6f,1,true,true,false).Alert);
        Assert.False(HazardLight.Read(.14f,0,0,1,true,false,false).Alert);
    }

    [Fact]
    public void SteadyLightHasNoFlicker()
    {
        static HazardLight Read(float t,bool steady) => HazardLight.Read(t,3,.44f,.2f,true,false,steady);
        Assert.Equal(Read(0,true),Read(8.32f,true));
        Assert.Equal(Read(7.5f,false),Read(7.5f,false));
        Assert.NotEqual(Read(7.5f,false),Read(8,false));
    }
}
