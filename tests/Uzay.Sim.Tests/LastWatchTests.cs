using System.Numerics;
using Uzay.Sim.World;

namespace Uzay.Sim.Tests;

public class LastWatchTests
{
    static Simulation Reload(Simulation sim)
    {
        var copy = Round5Tests.NewSim(false);
        SaveSystem.Restore(copy,SaveSystem.FromJson(SaveSystem.ToJson(SaveSystem.Capture(sim))),Round5Tests.Cat);
        return copy;
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SignalLeadsToARealLocationAndOnlyOnePayment(bool tow)
    {
        var sim = Round5Tests.NewSim();
        Assert.Equal(LastWatch.Stage.Silent,LastWatch.Phase(sim));
        Assert.NotNull(Events.Fire(sim,"distress"));
        Assert.Equal(LastWatch.Stage.Offer,LastWatch.Phase(sim));
        Assert.Null(LastWatch.Target(sim));
        Assert.Equal(1,LastWatch.Source(sim));
        Assert.True(LastWatch.Accept(sim));
        Assert.False(LastWatch.Accept(sim));
        Assert.False(LastWatch.Choose(sim,tow));
        Assert.False(LastWatch.Deliver(sim));
        Assert.Single(QuestLog.Entries(sim),e=>e.Kind=="watch");
        var start = LastWatch.Target(sim)!.Value;
        sim = Reload(sim);
        Assert.Equal(start,LastWatch.Target(sim));
        sim.PlayerShip!.Teleport(start,0);
        Assert.True(LastWatch.Choose(sim,tow));
        Assert.False(LastWatch.Choose(sim,!tow));
        Assert.False(LastWatch.Recover(sim));
        var next = LastWatch.Target(sim)!.Value;
        sim = Reload(sim);
        Assert.Equal(next,LastWatch.Target(sim));
        sim.PlayerShip!.Teleport(next,0);
        Assert.True(LastWatch.Recover(sim));
        Assert.False(LastWatch.Recover(sim));
        Assert.False(LastWatch.Deliver(sim));
        var p = sim.PlayerShip!;
        p.Teleport(sim.Stations[0].Position,0);
        p.Velocity = Vector2.UnitY*(sim.Economy.DockSpeed+1);
        Assert.False(LastWatch.Deliver(sim));
        p.Velocity = Vector2.Zero;
        var money = sim.Credits;
        var research = sim.Mech.ResearchExtra;
        sim.Morale=98;
        Assert.True(LastWatch.Deliver(sim));
        Assert.Equal(money+(tow ? 360 : 240),sim.Credits);
        Assert.Equal(research+(tow ? 0 : 18),sim.Mech.ResearchExtra);
        Assert.Equal(tow ? 100 : 98,sim.Morale);
        Assert.True(MainStory.HasFlag(sim,tow ? "watch_rescued" : "watch_published"));
        sim = Reload(sim);
        Assert.NotNull(Events.Fire(sim,"distress"));
        Assert.False(LastWatch.Deliver(sim));
        Assert.False(LastWatch.Accept(sim));
        Assert.Null(LastWatch.Target(sim));
        Assert.DoesNotContain(QuestLog.Entries(sim),e=>e.Kind=="watch");
    }

    [Fact]
    public void LocalSweepDoesNotRevealUnvisitedPortsOrAnotherSystem()
    {
        var sim = Round5Tests.NewSim();
        Assert.True(LastWatch.Accept(sim));
        var sys=sim.CurrentSystem;
        var relay=LastWatch.Target(sim)!.Value;
        Assert.True(Vector2.Distance(relay,sys.StarPosition)>=100);
        sys.Visited=false;
        Assert.Null(LastWatch.Origin(sim));
        Assert.Null(LastWatch.Target(sim));
        Assert.DoesNotContain(QuestLog.Entries(sim),e=>e.Kind=="watch");
        sys.Visited=true;
        sim.DebugEnterSystem(sim.Galaxy.Systems.First(s=>s.Id!=sys.Id).Id,relay);
        Assert.Null(LastWatch.Target(sim));
        Assert.False(LastWatch.Choose(sim,true));
        Assert.Equal(sys.Id,QuestLog.Entries(sim).Single(e=>e.Kind=="watch").System);
    }

    [Fact]
    public void SameSeedHasSameBearingButRouteDecisionChangesTheDestination()
    {
        var a=Round5Tests.NewSim();
        var b=Round5Tests.NewSim();
        LastWatch.Accept(a);
        LastWatch.Accept(b);
        var relay=LastWatch.Target(a)!.Value;
        Assert.Equal(relay,LastWatch.Target(b));
        a.PlayerShip!.Teleport(relay,0);
        b.PlayerShip!.Teleport(relay,0);
        Assert.True(LastWatch.Choose(a,true));
        Assert.True(LastWatch.Choose(b,false));
        Assert.NotEqual(LastWatch.Target(a),LastWatch.Target(b));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void OptionalRecoveryIsReversibleUntilSecuredAndOnlyPaysAtHome(bool tow)
    {
        var sim = Round5Tests.NewSim();
        Assert.False(LastWatch.ToggleDetour(sim));
        Assert.True(LastWatch.Accept(sim));
        sim.PlayerShip!.Teleport(LastWatch.Target(sim)!.Value,0);
        Assert.True(LastWatch.Choose(sim,tow));
        var original = LastWatch.Target(sim)!.Value;
        sim.PlayerShip.Teleport(original,0);
        Assert.True(LastWatch.Recover(sim));
        int fee = LastWatch.Payment(sim);
        var bank = sim.Credits;
        Assert.True(LastWatch.ToggleDetour(sim));
        var extra = LastWatch.Target(sim)!.Value;
        Assert.NotEqual(original, extra);
        Assert.False(LastWatch.RetrieveExtra(sim));
        Assert.True(LastWatch.ToggleDetour(sim));
        Assert.True(LastWatch.Returning(LastWatch.Phase(sim)));
        Assert.Equal(fee,LastWatch.Payment(sim));
        Assert.True(LastWatch.ToggleDetour(sim));
        sim = Reload(sim);
        Assert.Equal(extra, LastWatch.Target(sim));
        Assert.Equal(tow ? "LW_POD" : "LW_BOX",LastWatch.Instruction(LastWatch.Phase(sim)));
        Assert.Single(QuestLog.Entries(sim),e=>e.Kind=="watch");
        sim.PlayerShip!.Teleport(extra,0);
        sim.PlayerShip.Velocity = Vector2.UnitX * (sim.Economy.DockSpeed + 1);
        Assert.False(LastWatch.RetrieveExtra(sim));
        sim.PlayerShip.Velocity = Vector2.Zero;
        Assert.True(LastWatch.RetrieveExtra(sim));
        sim = Reload(sim);
        Assert.Equal(bank,sim.Credits);
        Assert.False(LastWatch.RetrieveExtra(sim));
        Assert.False(LastWatch.ToggleDetour(sim));
        Assert.Equal(fee + LastWatch.ExtraPay, LastWatch.Payment(sim));
        sim.PlayerShip!.Teleport(sim.Stations[0].Position,0);
        Assert.True(LastWatch.Deliver(sim));
        Assert.False(LastWatch.Deliver(sim));
        Assert.False(LastWatch.ToggleDetour(sim));
        Assert.Equal(bank + fee + LastWatch.ExtraPay, sim.Credits);
    }
}
