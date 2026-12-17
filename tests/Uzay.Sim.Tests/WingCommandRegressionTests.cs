using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;

namespace Uzay.Sim.Tests;

public class WingCommandRegressionTests
{
    static readonly ShipDesign Raider = ShipBuilder.Build(TestData.LoadBlueprint("pirate_raider"), TestData.LoadCatalog()).Design!;

    static (Simulation sim, Ship wing, Ship enemy) Battle()
    {
        var sim = new Simulation { PiratesEnabled = false, EventsEnabled = false, TrafficEnabled = false };
        sim.PlayerShipId = sim.Spawn(Raider, Vector2.Zero).Id;
        var wing = sim.Spawn(Raider, new(50,0), 0, 0, AiKind.Wingman);
        wing.Group = 1;
        Groups.Select(sim, 1);
        var enemy = sim.Spawn(Raider, new(65,0), MathF.PI, 1, AiKind.Pirate);
        return (sim, wing, enemy);
    }

    [Fact]
    public void RallyHoldsFormationUntilExpirationDespiteNearbyHostilesAndFocus()
    {
        var (sim, wing, enemy) = Battle();
        sim.Mech.FocusFire = true;
        sim.PlayerShip!.Control.TargetId = enemy.Id;
        FleetAi.Think(wing, sim);
        Assert.Equal(enemy.Id, wing.Control.TargetId);
        Assert.Equal(1, Rally.Call(sim));
        FleetAi.Think(wing, sim);
        Assert.Null(wing.Control.TargetId);
        Assert.False(wing.Control.Fire);
        Rally.Step(sim, Rally.Duration);
        FleetAi.Think(wing, sim);
        Assert.Equal(enemy.Id, wing.Control.TargetId);
    }

    [Fact]
    public void DisabledAndSpecialAssignmentsDoNotConsumeRally()
    {
        var (sim, wing, _) = Battle();
        wing.Disabled = true;
        var scout = sim.Spawn(Raider, new(29,0), 0, 0, AiKind.Wingman);
        scout.Order = FleetOrder.Scout;
        var trader = sim.Spawn(Raider, new(21,0), 0, 0, AiKind.Wingman);
        trader.Order = FleetOrder.Trade;
        Assert.Equal(0, Rally.Call(sim));
        Assert.Equal(0, sim.Mech.RallyCd);
        wing.Disabled = false;
        Assert.Equal(1, Rally.Call(sim));
        Assert.Equal(FleetOrder.Scout, scout.Order);
        Assert.Equal(FleetOrder.Trade, trader.Order);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void PriorityCannotReplaceCommandedTarget(bool focus)
    {
        var (sim, wing, enemy) = Battle();
        var decoy = sim.Spawn(Raider, new(60,0), 0, 1, AiKind.Pirate);
        decoy.HullHp = 1;
        TargetPriority.Cycle(sim, 1);
        TargetPriority.Cycle(sim, 1);
        if (focus)
        {
            sim.PlayerShip!.Control.TargetId = enemy.Id;
            sim.Mech.FocusFire = true;
        }
        else Assert.Equal(1, Groups.Attack(sim, enemy));
        FleetAi.Think(wing, sim);
        TargetPriority.Apply(sim);
        Assert.Equal(enemy.Id, wing.Control.TargetId);
    }

    [Fact]
    public void OrdersRejectFriendlyOrDisabledTargetsAndSkipDisabledWings()
    {
        var (sim, wing, enemy) = Battle();
        Assert.Equal(0, Groups.Attack(sim, sim.PlayerShip!));
        enemy.Disabled = true;
        Assert.Equal(0, Groups.Attack(sim, enemy));
        enemy.Disabled = false;
        wing.Disabled = true;
        Assert.Equal(0, Groups.Attack(sim, enemy));
        Assert.Equal(0, Groups.GateRetreat(sim));
    }

    [Fact]
    public void EscapeAndRecallClearCombatAndOrderState()
    {
        var (sim, wing, enemy) = Battle();
        Groups.Attack(sim, enemy);
        FleetAi.Think(wing, sim);
        Assert.Equal(1, Groups.GateRetreat(sim));
        Assert.Null(wing.Control.TargetId);
        Assert.False(wing.Control.Fire);
        Groups.Attack(sim, enemy);
        Fleet.RetreatAll(sim);
        Fleet.Recall(sim);
        Assert.Equal(0, wing.OrderTarget);
        Assert.Equal(FleetOrder.Escort, wing.Order);
        Assert.False(wing.HoldAtStation);
    }

    [Fact]
    public void PiratesIgnoreStaleFriendlyTargetsFromBandLeader()
    {
        var (sim, _, pirate) = Battle();
        var leader = sim.Spawn(Raider, new(82,0), MathF.PI, 1, AiKind.Pirate);
        leader.Leader = true;
        leader.Band = pirate.Band = 42;
        leader.Control.TargetId = pirate.Id;
        PirateAi.Think(pirate, sim);
        Assert.NotEqual(pirate.Id, pirate.Control.TargetId);
    }

    [Fact]
    public void DistantDuelDoesNotSuppressLargerFleetEngagement()
    {
        var sim = new Simulation();
        for (int i = 0; i < 10; i++)
        for (int side = 0; side < 2; side++)
            sim.Spawn(Raider, new((i == 0 ? 800 : 0) + side * 40, i * 7), 0, side, AiKind.Pirate);
        foreach (var ship in sim.Ships) PirateAi.Think(ship, sim);
        Assert.True(FleetTactics.Status(sim, 0).Engaged);
        Assert.True(FleetTactics.Status(sim, 1).Engaged);
    }
}
