using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

public class EchoLogTests
{
    [Fact]
    public void SurveyPausesOutsideAndDeliveryPaysOnlyOnce()
    {
        var sim=Round5Tests.NewSim();
        sim.MainStory.On=true;
        var s=sim.PlayerShip!;
        Assert.True(EchoLog.Accept(sim));
        Assert.False(EchoLog.Accept(sim));
        var e=sim.MainStory.Echo;
        s.Teleport(EchoLog.Point(sim),0);
        EchoLog.Step(sim,2);
        s.Teleport(s.Position+new System.Numerics.Vector2(30,0),0);
        EchoLog.Step(sim,20);
        Assert.Equal(2,sim.MainStory.Clone().Echo.Elapsed);
        for(int i=0;i<2;i++)
        {
            s.Teleport(EchoLog.Point(sim),0);
            EchoLog.Step(sim,10);
        }
        Assert.True(e.Returning);
        Assert.True(EchoLog.ToggleExtra(e));
        s.Teleport(EchoLog.Point(sim),0);
        EchoLog.Step(sim,6);
        Assert.True(e.Extra);
        Assert.False(EchoLog.ToggleExtra(e));
        s.Teleport(EchoLog.Point(sim),0);
        float before=sim.Credits;
        float research=sim.Mech.ResearchExtra;
        Assert.True(EchoLog.Resolve(sim,true));
        Assert.False(EchoLog.Resolve(sim,true));
        Assert.Equal(before+220,sim.Credits);
        Assert.Equal(research+20,sim.Mech.ResearchExtra);
        Assert.True(MainStory.HasFlag(sim,"echo_0_archive"));
        sim.MainStory.Arcs.RemoveAll(a=>a.Id==MainStory.MainId);
        sim.MainStory.Era=2;
        Assert.True(EchoLog.Accept(sim));
        Assert.Equal(4,EchoLog.Seconds(e));
    }

    [Theory]
    [InlineData("crew","crew",2)]
    [InlineData("archive","archive",1)]
    public void TimestampMustMatchBeforeTheNextRecording(string first,string second,int match)
    {
        var sim=Round5Tests.NewSim();
        var e=sim.MainStory.Echo;
        e.Decisions.AddRange(new[]{first,second});
        e.SystemId=sim.CurrentSystem.Id;
        e.Node=2;
        sim.PlayerShip!.Teleport(EchoLog.Point(sim),0);
        EchoLog.Step(sim,40);
        Assert.True(e.Comparing);
        Assert.False(EchoLog.Compare(e,0));
        Assert.True(e.Hint);
        Assert.True(EchoLog.Compare(e,match));
        Assert.False(EchoLog.Compare(e,match));
        Assert.False(sim.MainStory.Clone().Echo.Comparing);
        Assert.True(EchoLog.Seconds(e)>0);
    }

    [Fact]
    public void ReplySelectsAReceiverAndPersists()
    {
        var sim=Round5Tests.NewSim();
        var e=sim.MainStory.Echo;
        e.SystemId=sim.CurrentSystem.Id;
        e.Decisions.AddRange(new[]{"crew","archive","crew"});
        e.Node=1;
        var quiet=sim.MainStory.Clone().Echo;
        Assert.True(EchoLog.Answer(e,true));
        Assert.False(EchoLog.Answer(e,false));
        Assert.True(EchoLog.Answer(quiet,false));
        Assert.Equal(EchoLog.Seconds(quiet)+6,EchoLog.Seconds(e));
        Assert.Equal(1,sim.MainStory.Clone().Echo.Reply);
    }
}
