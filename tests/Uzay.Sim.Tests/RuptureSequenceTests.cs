using System.Numerics;
using SpaceNext;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;

namespace Uzay.Sim.Tests;

public class RuptureSequenceTests
{
    static Ship Cruiser()
    {
        var design = ShipBuilder.Build(TestData.LoadBlueprint("korsan_cruiser"),TestData.LoadCatalog()).Design!;
        var ship = new Simulation(TestData.LoadFlight(),TestData.LoadCombat()).Spawn(design,new(7,14),.73f,1);
        ship.Velocity = new(3,-2);
        return ship;
    }

    static int[] Cores(Ship ship) => Enumerable.Range(0,ship.Design.Parts.Count)
        .Where(i => ship.Design.Parts[i].Def.Category == PartCategory.Reactor).ToArray();

    [Fact]
    public void TwoPhysicalCoresYieldOnlyTwoFlashesAndDelayedFuseCoasts()
    {
        var ship = Cruiser();
        var t = new BattleTimeline();
        t.Advance(1,120,2);
        foreach (int i in Cores(ship))
        {
            var at = ship.Position + FlightModel.Rotate(ship.Design.PartCenterLocal(i),ship.Angle);
            var hit = new CombatEvent(CombatEventKind.PartDestroyed,at,ship.Id,i);
            t.Record(hit,ship);
            t.Record(hit with { PartIndex = -1, Type = DamageType.Explosive, WeaponId = "reactor_blast" },ship);
        }
        Assert.Equal(2,t.Live.Count);
        var second = t.Live[1];
        Assert.InRange(second.Start - t.Live[0].Start,.10,.18);
        Assert.True(second.Fuse(second.Start-.035) > .7f);
        Assert.Equal(0,second.Fuse(second.Start));
        Assert.False(t.Advance(1,120,2));
        var origin = ship.Position + FlightModel.Rotate(ship.Design.PartCenterLocal(second.Part),ship.Angle);
        Assert.True(Vector2.Distance(origin + .5f*ship.Velocity,second.Point(2.5)) < .001f);
        Assert.All(t.Live,c=>Assert.Equal(BattleTimeline.Style.Core,c.Style));
    }

    [Fact]
    public void DeathChainSkipsDestroyedReactorsAndKeepsTheHullLast()
    {
        var ship = Cruiser();
        var cores = Cores(ship);
        ship.PartHp[cores[0]] = 0;
        var t = new BattleTimeline();
        t.Advance(1,60,1);
        t.Record(new(CombatEventKind.ShipDestroyed,ship.Position,ship.Id,Radius:ship.Design.Radius),ship);
        var core = Assert.Single(t.Live,c=>c.Style == BattleTimeline.Style.Core);
        Assert.Equal(cores[1],core.Part);
        Assert.True(t.Live[^1].Start > core.Start);
        Assert.Equal(BattleTimeline.Style.Hull,t.Live[^1].Style);
        Assert.True(ship.IsPartAlive(cores[1]));
    }

    [Fact]
    public void ChunkSequenceUsesRadialDirectionAndNeverFakesAReactor()
    {
        var ship = Cruiser();
        var t = new BattleTimeline();
        t.Advance(1,60,1);
        t.Record(new(CombatEventKind.HullBreak,ship.Position+Vector2.UnitY,ship.Id),ship);
        t.Record(new(CombatEventKind.ChunkLost,ship.Position+Vector2.UnitX,ship.Id,Radius:4),ship);
        Assert.Equal(2,t.Live.Count);
        Assert.Equal(MathF.PI/2,t.Live[0].Outward,5);
        Assert.Equal(0,t.Live[1].Outward);
        Assert.InRange(t.Live[1].Start-t.Live[0].Start,.03,.06);
        Assert.All(t.Live,c=>Assert.Equal(BattleTimeline.Style.Fracture,c.Style));
        t.Advance(1,180,3);
        Assert.Empty(t.Live);
    }
}
