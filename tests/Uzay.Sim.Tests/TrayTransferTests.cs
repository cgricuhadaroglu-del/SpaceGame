using System.Numerics;
using SpaceNext;
using Uzay.Sim.World;

namespace Uzay.Sim.Tests;

public class TrayTransferTests
{
    [Fact]
    public void NearShelfButBehindCornerDoesNotStageOrMoveStock()
    {
        var a = new CrewAgent { Task=1, Pos=Vector2.Zero, Dest=Vector2.UnitX,
            Path=[Vector2.UnitY,Vector2.UnitX] };
        Assert.Equal(0f,DeckLife.TrayReach(a,false));
        a.PathAt = 1;
        float t = DeckLife.TrayReach(a,false);
        Assert.InRange(t,.01f,.99f);
        Assert.Equal(t,DeckLife.TrayReach(a,false));
        Assert.Equal(Vector2.Zero,a.Pos);
        Assert.Equal(0,a.Carry);
        a.Pos = a.Dest;
        Assert.Equal(1f,DeckLife.TrayReach(a,false));
        a.Path = null;
        Assert.Equal(0f,DeckLife.TrayReach(a,false));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    public void PickupWaitDoesNotExtendReceiver(int kind)
    {
        var a = new CrewAgent { Task=kind==4?6:2, Carry=kind, Wait=.15f, Path=[Vector2.Zero] };
        Assert.Equal(1f,DeckLife.TrayReach(a,true));
        Assert.Equal(0f,DeckLife.TrayReach(a,false));
        a.Wait=.075f;
        Assert.Equal(.5f,DeckLife.TrayReach(a,true),4);
        a.Wait=0;
        Assert.Equal(0f,DeckLife.TrayReach(a,true));
        Assert.Equal(kind,a.Carry);
    }
}
