using System.Numerics;
using SpaceNext;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;

namespace Uzay.Sim.Tests;

public class ImpactCueTests
{
    [Theory]
    [InlineData(DamageType.Energy, false)]
    [InlineData(DamageType.Kinetic, false)]
    [InlineData(DamageType.Explosive, true)]
    public void DamageTypeSurvivesWithoutWeaponName(DamageType damage, bool blast)
    {
        var timeline = new BattleTimeline();
        timeline.Advance(1, 1, 0);
        timeline.Record(new(CombatEventKind.Hit, Vector2.One, 14, Type: damage), null);

        var cue = Assert.Single(timeline.Live);
        Assert.Equal(blast ? BattleTimeline.Style.Hull : BattleTimeline.Style.Strike, cue.Style);
        Assert.Equal(damage, cue.Damage);
        Assert.Equal(14, cue.Owner);
        Assert.Equal(Vector2.One, cue.Position);
    }

    [Fact]
    public void NearbyDuplicateKeepsTheWinningHitsMaterial()
    {
        var timeline = new BattleTimeline();
        timeline.Advance(1, 36, .6);
        var beam = new CombatEvent(CombatEventKind.Hit, Vector2.Zero, 5, Type: DamageType.Energy);
        var shell = beam with { Position = new(.15f, 0), Type = DamageType.Kinetic };
        timeline.Record(beam, null);
        timeline.Record(shell, null);
        timeline.Record(beam, null);

        var cue = Assert.Single(timeline.Live);
        Assert.Equal(shell.Position, cue.Position);
        Assert.Equal(DamageType.Kinetic, cue.Damage);
        Assert.False(timeline.Advance(1, 36, .6));
        Assert.Equal(cue, Assert.Single(timeline.Live));
        timeline.Advance(1, 60, 1);
        Assert.Empty(timeline.Live);
    }

    [Fact]
    public void InterceptDoesNotAcquireNearbyHullDebris()
    {
        var timeline = new BattleTimeline();
        timeline.Advance(1, 60, 1);
        var intercept = new CombatEvent(CombatEventKind.Hit, Vector2.One, 0, Type: DamageType.Energy);
        timeline.Record(intercept, null);
        timeline.Record(intercept with { ShipId = 4, Type = DamageType.Kinetic }, null);

        Assert.Equal(2, timeline.Live.Count);
        Assert.Equal(DamageType.Energy, Assert.Single(timeline.Live, cue => cue.Owner == 0).Damage);
        Assert.Equal(DamageType.Kinetic, Assert.Single(timeline.Live, cue => cue.Owner == 4).Damage);
    }
}
