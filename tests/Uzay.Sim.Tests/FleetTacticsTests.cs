using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;

namespace Uzay.Sim.Tests;

public class FleetTacticsTests
{
    static readonly ShipDesign Raider = ShipBuilder.Build(TestData.LoadBlueprint("pirate_raider"),TestData.LoadCatalog()).Design!;

    static Simulation Battle(int size=9, bool armada=false)
    {
        var sim = new Simulation { PiratesEnabled=false, TrafficEnabled=false, EventsEnabled=false };
        if (armada) sim.Mech.Big = new BigBattleState(sim.CurrentSystem.Id,3,1,100f,[71]);
        for (int row=0;row<size;row++)
        for (int team=0;team<2;team++)
        {
            var pos = new Vector2(team==0 ? -24 : 24,(row-(size-1)*.5f)*8);
            var s = sim.Spawn(Raider,pos,team==0 ? 0 : MathF.PI,team,
                              armada && team==0 ? AiKind.Patrol : AiKind.Pirate);
            if (armada && team==0) s.PatrolLife = 300;
            if (armada && team==1) s.Band = 71;
        }
        return sim;
    }

    static void Think(Simulation sim)
    {
        foreach (var ship in sim.Ships)
            if (ship.Ai==AiKind.Patrol) FleetAi.PatrolThink(ship,sim);
            else PirateAi.Think(ship,sim);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void WingsSpreadOnBothSidesWithoutLosingTargets(bool armada)
    {
        var sim=Battle(9,armada);
        Think(sim);
        for (int i=0;i<2;i++)
        {
            var state=FleetTactics.Status(sim,i);
            Assert.Equal(9,state.Active);
            Assert.True(state.Left>0 && state.Right>0 && state.Line>0);
            var left=sim.Ships.First(s=>s.Faction==i && FleetTactics.Maneuver(sim,s)==FleetManeuver.Left);
            var right=sim.Ships.First(s=>s.Faction==i && FleetTactics.Maneuver(sim,s)==FleetManeuver.Right);
            Assert.True(left.Control.Strafe<0 && right.Control.Strafe>0);
            Assert.NotNull(left.Control.TargetId);
            Assert.NotNull(right.Control.TargetId);
        }
        Assert.False(FleetTactics.Status(sim,Story.AshFaction).Engaged);
    }

    [Fact]
    public void AHitShipReversesBehindTheLineAndKeepsAiming()
    {
        var sim=Battle();
        var injured=sim.Ships[8];
        injured.HullHp=.33f*injured.HullMax;
        Think(sim);
        Assert.Equal(1,FleetTactics.Status(sim,0).Regroup);
        Assert.Equal(FleetManeuver.Regroup,FleetTactics.Maneuver(sim,injured));
        Assert.True(injured.Control.Thrust<0);
        Assert.NotNull(injured.Control.TargetAngle);
        Assert.NotNull(injured.Control.TargetId);
    }

    [Fact]
    public void SmallFightsAndDistantReinforcementsKeepIndividualSteering()
    {
        var sim=Battle(5);
        Think(sim);
        Assert.False(FleetTactics.Status(sim,0).Engaged);
        sim.Spawn(Raider,new Vector2(800,30),0,0,AiKind.Pirate);
        sim.Spawn(Raider,new Vector2(870,30),MathF.PI,1,AiKind.Pirate);
        Think(sim);
        Assert.False(FleetTactics.Status(sim,1).Engaged);
    }

    [Fact]
    public void ThePlayerAndSpecialPilotsDoNotParticipate()
    {
        var sim=Battle(15);
        sim.PlayerShipId=sim.Ships[0].Id;
        sim.Ships[1].Leader=true;
        sim.Ships[2].Camp=1;
        sim.Ships[3].AiRole=PirateRole.Flanker;
        sim.Ships[4].Elite=true;
        sim.Ships[5].Routed=true;
        sim.Ships[6].Nemesis=true;
        sim.Ships[7].Intent=Intent.Hold;
        sim.Ships[8].Band=18;
        Think(sim);
        Assert.True(FleetTactics.Status(sim,1).Engaged);
        foreach (var s in sim.Ships.Take(9)) Assert.Equal(FleetManeuver.None,FleetTactics.Maneuver(sim,s));
    }

    [Fact]
    public void OrdersExpireWhenOpposingPilotsLeave()
    {
        var sim=Battle();
        sim.Update(SimClock.StepSeconds);
        Assert.True(FleetTactics.Status(sim,0).Engaged);
        foreach(var s in sim.Ships.Where(s=>s.Faction==1).ToArray()) sim.Remove(s);
        sim.Update(SimClock.StepSeconds);
        Assert.False(FleetTactics.Status(sim,0).Engaged);
    }

    [Fact]
    public void BatchedStepsAndPausedSimulationHaveNoEffectOnSteering()
    {
        var split=Battle();
        var batched=Battle();
        for(int i=0;i<60;i++) split.Update(SimClock.StepSeconds);
        for(int i=0;i<15;i++) batched.Update(4*SimClock.StepSeconds);
        split.Clock.Paused=true;
        split.Update(.7);
        Assert.True(FleetTactics.Status(split,0).Engaged);
        Assert.Equal(FleetTactics.Status(split,1),FleetTactics.Status(batched,1));
        Assert.Equal(split.Ships.Select(s=>s.Position),batched.Ships.Select(s=>s.Position));
    }
}
