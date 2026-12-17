using System.Numerics;
using SpaceNext;
using Uzay.Sim.Combat;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;

namespace Uzay.Sim.Tests;

public class CombatFuseTests
{
    [Fact]
    public void PreignitionDoesNotCreateAnImpactOrReplayWhenPaused()
    {
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        var design = ShipBuilder.Build(TestData.LoadBlueprint("heavy_hauler"),TestData.LoadCatalog()).Design!;
        var ship = sim.Spawn(design,new(10,5),.71f,1);
        ship.Velocity = new(2,3);
        var timeline = new BattleTimeline();
        timeline.Advance(7,60,1);
        var hit = new CombatEvent(CombatEventKind.ShipDestroyed,ship.Position,ship.Id,Radius:design.Radius);
        timeline.Record(hit,ship);
        var end = timeline.Live[^1];
        int count = timeline.Live.Count;
        Assert.True(end.Death);
        Assert.Equal(0f,end.Fuse(1));
        double now = end.Start - .035;
        Assert.InRange(end.Fuse(now),.7f,.8f);
        Assert.False(timeline.Advance(7,60,1));
        Assert.Equal(count,timeline.Live.Count);
        Assert.True(Vector2.Distance(ship.Position + ship.Velocity*(float)(now-1),end.Point(now))<.001f);
        Assert.Equal(0f,end.Fuse(end.Start));
        Assert.Equal(0f,end.Fuse(end.Start+.05));
        timeline.Advance(8,61,now);
        Assert.Empty(timeline.Live);
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void BurstTimingComesOnlyFromDelayedSecondaryCues(bool kinetic,bool active)
    {
        var cue = new BattleTimeline.Cue(kinetic ? BattleTimeline.Style.Strike : BattleTimeline.Style.Magazine,
            1,2,Vector2.Zero,Vector2.Zero,1,3,1,1);
        Assert.Equal(active,cue.Fuse(2.95)>0);
        Assert.Equal(0f,cue.Fuse(2.85));
        Assert.Equal(0f,cue.Fuse(3.01));
    }
}
