using System.Numerics;
using Uzay.Game;

namespace Uzay.Sim.Tests;

public class WreckSplitTests
{
    private static WreckSplit Motor() => WreckSplit.Create([0,1,2,3],2,[15,15,15,15],3)!;

    [Fact]
    public void FourCellMotorTearsOnlyAlongTwoPairedJoints()
    {
        int[] source = [0,1,2,3];
        var split = WreckSplit.Create(source,2,[15,15,15,15],3)!;
        Assert.Equal(new[] { 0,1,2,3 }, source);
        Assert.Equal(new[] { false,true,false,true }, split.Joints.Select(j => j.Second));
        Assert.Equal(new byte[] {2,8,2,8}, split.Joints.Select(j => j.Edges));
    }

    [Fact]
    public void MissingEdgesCannotBridgeAHoleOrWrapARow()
    {
        Assert.Null(WreckSplit.Create([0,1,2],3,[15,15,15],0));
        Assert.Null(WreckSplit.Create([0,1,2,3],2,[13,7,13,7],0));
        Assert.Null(WreckSplit.Create([2,3,4,5],4,[15,15,15,15,15,15],0));
    }

    [Fact]
    public void SplitFollowsSimulationTimeAndHasNoInitialJump()
    {
        var split = Motor();
        Assert.Equal(default, split.At(split.Delay, .4f, .2f));
        var later = split.At(split.Delay + 1, 0, 0);
        Assert.Equal(later, split.At(split.Delay + 1, 0, 0));
        Assert.True(later.First.Angle * later.Second.Angle < 0);
        Vector2 Center(WreckSplit.Motion m, float x) =>
            Vector2.Transform(new Vector2(x,0), Matrix3x2.CreateRotation(m.Angle)) + m.Offset;
        var a = Center(later.First,-.5f);
        var b = Center(later.Second,.5f);
        Assert.True((a+b).Length() < 1e-5f);
        Assert.True(b.X - a.X > 2.7f);
    }

    [Fact]
    public void FractureInheritsAngularVelocityAtEachBearing()
    {
        var split = Motor();
        const float spin = .6f, dt = .4f;
        var pair = split.At(split.Delay + dt, spin * dt, spin);
        var arm = Vector2.Transform(new Vector2(.5f,0), Matrix3x2.CreateRotation(spin * dt + pair.Second.Angle));
        Assert.Equal(.5f * spin * (1 - MathF.Exp(-.08f * dt)) / .08f, (arm + pair.Second.Offset).Y, 5);
    }
}
