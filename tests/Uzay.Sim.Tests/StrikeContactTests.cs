using System.Numerics;
using SpaceNext;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;

namespace Uzay.Sim.Tests;

public class StrikeContactTests
{
    [Theory]
    [InlineData("laser", DamageType.Energy)]
    [InlineData("cannon", DamageType.Kinetic)]
    [InlineData("cannon_t3", DamageType.Kinetic)]
    [InlineData("missile_rack", DamageType.Explosive)]
    [InlineData("torpedo_launcher", DamageType.Explosive)]
    [InlineData("turret_plasma", DamageType.Energy)]
    [InlineData("ion_cannon", DamageType.Energy)]
    public void HitCarriesOneWeaponAndItsContactBearing(string id, DamageType type)
    {
        var catalog = TestData.LoadCatalog();
        var design = ShipBuilder.Build(TestData.LoadBlueprint("heavy_hauler"),catalog).Design!;
        var sim = new Simulation(TestData.LoadFlight(),TestData.LoadCombat());
        var s = sim.Spawn(design,new(11,7),1.2f,1);
        var point = s.Position + new Vector2(-2,3);
        var e = new CombatEvent(CombatEventKind.Hit,point,s.Id,0,type,id);
        var cues = new BattleTimeline();
        cues.Advance(1,4,.2);
        cues.Record(e with { Kind = CombatEventKind.ShieldHit },s);
        Assert.Empty(cues.Live);
        cues.Record(e,s);
        cues.Record(e,s);
        var contact = Assert.Single(cues.Live,c=>c.WeaponId==id);
        Assert.Equal(type,catalog.Parts[id].DamageType);
        Assert.Equal(type,contact.Damage);
        Assert.Equal(MathF.Atan2(3,-2),contact.Outward,5);
        Assert.Equal(point,contact.Position);
        Assert.False(cues.Advance(1,4,.2));
        Assert.Equal(contact,Assert.Single(cues.Live,c=>c.WeaponId==id));
    }

    [Fact]
    public void DetachedTilesDoNotSpawnExtraMissileFronts()
    {
        var cues = new BattleTimeline();
        cues.Advance(1,20,1);
        var e = new CombatEvent(CombatEventKind.Hit,Vector2.One,31,0,DamageType.Explosive,"missile_rack");
        cues.Record(e,null);
        cues.Record(e with { Kind = CombatEventKind.HullBreak, Position = new(3,2) },null);
        cues.Record(e with { Kind = CombatEventKind.PartDestroyed, Position = new(2,2) },null);
        Assert.Single(cues.Live,c=>c.WeaponId==e.WeaponId);
    }
}
