using System.Numerics;
using SpaceNext;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;

namespace Uzay.Sim.Tests;

public class BattleTimelineTests
{
    static Ship NewShip()
    {
        var design = ShipBuilder.Build(TestData.LoadBlueprint("heavy_hauler"),TestData.LoadCatalog()).Design!;
        return new Simulation(TestData.LoadFlight(),TestData.LoadCombat()).Spawn(design,new(5,8),1.3f,1);
    }

    [Fact]
    public void HotMaterialTracksRotatedPlateAndDisappearsOnRepair()
    {
        var s=NewShip();
        var model=new BattleTimeline();
        model.Advance(1,1,0);
        var at=s.Design.PartCenterLocal(0);
        s.PartHp[0]*=.72f;
        model.Record(new(CombatEventKind.Hit,s.Position+FlightModel.Rotate(at,s.Angle),s.Id,0,DamageType.Energy),s);
        var mark=Assert.Single(model.Live,c=>c.Attached);
        Assert.True(Vector2.Distance(mark.Position,at)<.0001f);
        Assert.True(BattleTimeline.HasSurface(s,mark));
        s.RepairAll();
        Assert.False(BattleTimeline.HasSurface(s,mark));
    }

    [Fact]
    public void ASecondDamageDoesNotReviveARepairedMark()
    {
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        var s = sim.Spawn(NewShip().Design,new(5,8),1.3f,1);
        var model = new BattleTimeline();
        var at = s.Design.PartCenterLocal(0);
        s.PartHp[0] *= .72f;
        model.Record(new(CombatEventKind.Hit,s.Position+FlightModel.Rotate(at,s.Angle),s.Id,0,DamageType.Energy),s);
        model.ClearDetached(sim);
        Assert.Single(model.Live,c=>c.Attached);
        s.RepairAll();
        model.ClearDetached(sim);
        s.PartHp[0] *= .68f;
        Assert.DoesNotContain(model.Live,c=>c.Attached);
    }

    [Fact]
    public void DroppedCellCannotRetainHeat()
    {
        var s=NewShip();
        var model=new BattleTimeline();
        var hull=HullDamage.Ensure(s);
        int k=Array.IndexOf(hull.D.Core,true);
        hull.Hp[k]*=.51f;
        model.Record(new(CombatEventKind.Hit,HullDamage.CellWorld(s,k),s.Id,-1,DamageType.Energy),s);
        var mark=Assert.Single(model.Live,c=>c.Attached);
        hull.Hp[k]=0;
        Assert.False(BattleTimeline.HasSurface(s,mark));
    }

    [Fact]
    public void CollapseAndShieldHitsDoNotBurnHull()
    {
        var model=new BattleTimeline();
        foreach(var kind in new[]{CombatEventKind.ShieldBreak,CombatEventKind.ShieldHit,CombatEventKind.Fired})
            model.Record(new(kind,default,42),null);
        Assert.Empty(model.Live);
    }

    [Fact]
    public void RealReactorEventsCoalesceAndPauseDoesNotReplay()
    {
        var model=new BattleTimeline();
        Assert.True(model.Advance(2,60,1));
        CombatEvent blast=new(CombatEventKind.PartDestroyed,Vector2.One,2,-1,DamageType.Explosive,"reactor_blast");
        model.Record(blast,null);
        model.Record(blast,null);
        Assert.False(model.Advance(2,60,1));
        Assert.Equal(BattleTimeline.Style.Core, Assert.Single(model.Live).Style);
        model.Advance(2,180,3);
        Assert.Empty(model.Live);
    }

    [Fact]
    public void SalvosHaveABoundedCostAndCannotEraseTheDeathBurst()
    {
        var model=new BattleTimeline();
        model.Advance(1,60,1);
        model.Record(new(CombatEventKind.ShipDestroyed,default,7,Radius:8),null);
        for(int i=0;i<1000;i++)model.Record(new(CombatEventKind.Hit,new(i,2),3),null);
        Assert.Equal(BattleTimeline.Limit,model.Live.Count);
        Assert.Contains(model.Live,c=>c.Death);
        model.Advance(2,61,1.02);
        Assert.Empty(model.Live);
    }

    [Fact]
    public void DetachedShipExplosionsFollowMomentumAndExpire()
    {
        var s=NewShip();
        s.Velocity=new(8,0);
        var model=new BattleTimeline();
        model.Advance(1,60,1);
        model.Record(new(CombatEventKind.ShipDestroyed,s.Position,s.Id,Radius:s.Design.Radius),s);
        Assert.True(model.Live.Count>=2);
        var last=model.Live[^1];
        Assert.True(last.Age(1)<0);
        Assert.True(Vector2.Distance(s.Position+s.Velocity,last.Point(2))<.0001f);
        model.Advance(1,360,6);
        Assert.Empty(model.Live);
    }

    [Fact]
    public void MagazineIsNotConfusedWithAGunThatUsesAmmo()
    {
        var catalog=TestData.LoadCatalog();
        Assert.Equal(BattleTimeline.Style.Magazine,BattleTimeline.Material(catalog.Parts["missile_magazine"],default));
        Assert.Equal(BattleTimeline.Style.Hull,BattleTimeline.Material(catalog.Parts["cannon"],default));
        Assert.Equal(BattleTimeline.Style.Core,BattleTimeline.Material(catalog.Parts["reactor_small"],default));
    }
}
