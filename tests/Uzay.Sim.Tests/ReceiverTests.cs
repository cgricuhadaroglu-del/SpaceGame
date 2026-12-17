using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

public class ReceiverTests
{
    static Simulation Start(int pattern,int reply)
    {
        var sim=Round5Tests.NewSim();
        var story=sim.MainStory;
        story.On=true;
        story.Arcs.RemoveAll(a=>a.Id==MainStory.MainId);
        story.Era=3;
        story.Echo.Reply=reply;
        for(int i=0;i<4;i++)story.Echo.Decisions.Add((pattern&(1<<i))==0?"crew":"archive");
        Assert.False(EchoLog.Accept(sim));
        story.Era=4;
        Assert.True(EchoLog.Accept(sim));
        sim.PlayerShip!.Teleport(EchoLog.Point(sim),0);
        EchoLog.Step(sim,8);
        Assert.True(story.Echo.Tuning);
        return sim;
    }
    static Simulation Reload(Simulation sim)
    {
        var copy=Round5Tests.NewSim();
        SaveSystem.Restore(copy,SaveSystem.FromJson(SaveSystem.ToJson(SaveSystem.Capture(sim))),Round5Tests.Cat);
        return copy;
    }

    [Fact]
    public void EveryHistoryHasAUniqueLockAndTwoKeeperBearings()
    {
        for(int mask=0;mask<16;mask++)
        {
            var a=Start(mask,0);
            var b=Start(mask,1);
            foreach(var sim in new[]{a,b})
            {
                var e=sim.MainStory.Echo;
                Assert.Equal(mask,EchoLog.Code(e));
                Assert.Equal(0,EchoLog.Seconds(e));
                EchoLog.Step(sim,45);
                Assert.Equal(1,e.Node);
                Assert.False(EchoLog.SwitchBand(e,-1));
                Assert.False(EchoLog.SwitchBand(e,4));
                for(int i=0;i<4;i++)if((mask&(1<<i))!=0)Assert.True(EchoLog.SwitchBand(e,i));
                Assert.True(EchoLog.LockSignal(e));
                Assert.False(EchoLog.SwitchBand(e,0));
                Assert.False(EchoLog.LockSignal(e));
                Assert.False(EchoLog.Nearby(sim));
            }
            Assert.NotEqual(EchoLog.Point(a),EchoLog.Point(b));
        }
    }

    [Fact]
    public void ReceiverNeverReplacesTheMainObjectiveOrScansWhileOutOfRange()
    {
        var sim=MainStoryTests.Sim();
        var e=sim.MainStory.Echo;
        e.Decisions.AddRange(["archive","crew","crew","archive"]);
        e.SystemId=sim.CurrentSystem.Id;
        var entries=QuestLog.Entries(sim);
        Assert.Equal("main",entries[0].Kind);
        Assert.Equal("E_4_0",entries[1].Id);
        Assert.Equal(5,entries[1].Need);
        sim.PlayerShip!.Teleport(EchoLog.Point(sim),0);
        EchoLog.Step(sim,2);
        sim.PlayerShip.Teleport(EchoLog.Point(sim)+new System.Numerics.Vector2(11,0),0);
        EchoLog.Step(sim,20);
        Assert.Equal(2,e.Elapsed);
        sim.PlayerShip.Teleport(EchoLog.Point(sim),0);
        EchoLog.Step(sim,3);
        Assert.Equal("E_TUNE",QuestLog.Entries(sim)[1].Id);
        e.Pinned=false;
        Assert.DoesNotContain(QuestLog.Entries(sim),entry=>entry.Kind=="echo");
        Assert.Equal("main",QuestLog.Entries(sim)[0].Kind);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SaveResumesPartialLockAndScanAndCannotDuplicateThePayout(bool archive)
    {
        var sim=Start(5,1);
        var e=sim.MainStory.Echo;
        Assert.True(EchoLog.SwitchBand(e,0));
        Assert.False(EchoLog.LockSignal(e));
        sim=Reload(sim);
        e=sim.MainStory.Echo;
        Assert.True(e.Interference);
        Assert.Equal(1,e.Bands);
        Assert.True(EchoLog.SwitchBand(e,2));
        Assert.True(EchoLog.LockSignal(e));
        var point=EchoLog.Point(sim);
        sim.PlayerShip!.Teleport(point,0);
        EchoLog.Step(sim,2);
        sim=Reload(sim);
        e=sim.MainStory.Echo;
        Assert.Equal(point,EchoLog.Point(sim));
        Assert.Equal(2,e.Elapsed);
        Assert.False(EchoLog.Resolve(sim,archive));
        for(int i=0;i<2;i++)
        {
            sim.PlayerShip!.Teleport(EchoLog.Point(sim),0);
            EchoLog.Step(sim,12);
        }
        Assert.True(e.Returning);
        Assert.True(EchoLog.ToggleExtra(e));
        sim.PlayerShip!.Teleport(EchoLog.Point(sim),0);
        EchoLog.Step(sim,8);
        Assert.True(e.Extra);
        sim.PlayerShip!.Teleport(EchoLog.Point(sim),0);
        sim.Morale=60;
        int points=SkillTree.Budget(sim,null);
        float credits=sim.Credits, research=sim.Mech.ResearchExtra;
        Assert.True(EchoLog.Resolve(sim,archive));
        sim=Reload(sim);
        Assert.False(EchoLog.Resolve(sim,!archive));
        Assert.False(EchoLog.Accept(sim));
        Assert.Equal(points+1,SkillTree.Budget(sim,null));
        Assert.Equal(credits+1060,sim.Credits);
        Assert.Equal(research+12+(archive?12:0),sim.Mech.ResearchExtra);
        Assert.Equal(archive?64:72,sim.Morale);
        Assert.True(MainStory.HasFlag(sim,archive?"echo_4_archive":"echo_4_crew"));
        Assert.Equal(5,sim.MainStory.Echo.Chapter);
    }
}
