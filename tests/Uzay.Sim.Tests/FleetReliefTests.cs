using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;

namespace Uzay.Sim.Tests;

public class FleetReliefTests
{
    static ShipDesign Design(string id) => ShipBuilder.Build(TestData.LoadBlueprint(id),TestData.LoadCatalog()).Design!;
    static readonly ShipDesign Raider = Design("pirate_raider");
    static Simulation Encounter(ShipDesign? specialist=null,int specialIndex=-1)
    {
        var sim = new Simulation { PiratesEnabled=false, TrafficEnabled=false, EventsEnabled=false };
        for (int row=0;row<9;row++)
        for (int side=0;side<2;side++)
            sim.Spawn((2*row+side==specialIndex ? specialist : null) ?? Raider,
                new Vector2(side==0?-24:24,(row-4)*8),side==0?0:MathF.PI,side,AiKind.Pirate);
        return sim;
    }

    static void Think(Simulation sim)
    {
        sim.InvalidateGrid();
        foreach (var s in sim.Ships) PirateAi.Think(s,sim);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ShieldOpeningHasPriorityOnlyDuringBreakWindow(bool broken)
    {
        var sim = Encounter(Design("korsan_frigate"),11);
        var target = sim.Ships[11];
        Assert.True(target.ShieldMax > 0);
        target.Shield = 0;
        target.ShieldBreakTimer = broken ? 1 : 0;
        Think(sim);
        var state = FleetTactics.Status(sim,0);
        Assert.Equal(broken ? FleetObjective.Breach : FleetObjective.Line,state.Objective);
        Assert.Equal(broken ? target.Id : sim.Ships[9].Id,state.FocusId);
    }

    [Fact]
    public void OverextendedVanguardBeatsTheMiddleOfAnUnbrokenLine()
    {
        var sim = Encounter();
        sim.Ships[13].Position -= new Vector2(17,0);
        Think(sim);
        var state = FleetTactics.Status(sim,0);
        Assert.Equal(sim.Ships[13].Id,state.FocusId);
        Assert.Equal(FleetObjective.Exposed,state.Objective);
        Assert.True(state.Pressure > 0);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void OneReadyNeighbourCoversSuppressedOrOverheatedPilot(bool heat)
    {
        var sim = Encounter();
        var hurt = sim.Ships[8];
        hurt.Overheated = heat;
        hurt.Suppression = heat ? 0 : .87f;
        Think(sim);
        var state = FleetTactics.Status(sim,0);
        Assert.Equal(9,state.Active);
        Assert.Equal(1,state.Regroup);
        Assert.Equal(1,state.Cover);
        Assert.Equal(FleetManeuver.Regroup,FleetTactics.Maneuver(sim,hurt));
        Assert.True(hurt.Control.Thrust<0);
        var guard = sim.Ships[6]; // equal distance to 6 and 10, stable lower ID
        Assert.Equal(FleetManeuver.Cover,FleetTactics.Maneuver(sim,guard));
        Assert.True(guard.Control.Thrust>0);
        Assert.Equal(hurt.Control.TargetId,guard.Control.TargetId);
        Assert.NotNull(guard.Control.TargetAngle);
    }

    [Fact]
    public void SpecialOrdersAndPlayerCannotBeUsedAsCover()
    {
        var sim = Encounter();
        sim.Ships[8].Suppression=.9f;
        sim.PlayerShipId=sim.Ships[6].Id;
        sim.Ships[10].Leader=true;
        Think(sim);
        Assert.Equal(FleetManeuver.None,FleetTactics.Maneuver(sim,sim.Ships[6]));
        Assert.Equal(FleetManeuver.None,FleetTactics.Maneuver(sim,sim.Ships[10]));
        Assert.Equal(1,FleetTactics.Status(sim,0).Cover);
        Assert.Equal(FleetManeuver.Cover,FleetTactics.Maneuver(sim,sim.Ships[4]));
    }

    [Fact]
    public void SniperBrakesEarlierAgainstFastClosingTarget()
    {
        float Drive(float vx)
        {
            var sim = Encounter(Design("pirate_sniper"),8);
            var sniper = sim.Ships[8];
            sniper.Position = sim.Ships[9].Position - new Vector2(sniper.MaxWeaponRange*.83f,0);
            sim.Ships[9].Velocity = new(vx,0);
            Think(sim);
            Assert.Equal(1,FleetTactics.Status(sim,0).Standoff);
            return sniper.Control.Thrust;
        }
        Assert.True(Drive(-6) < Drive(6));
    }
}
