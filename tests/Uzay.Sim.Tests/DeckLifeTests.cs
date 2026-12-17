using System.Numerics;
using SpaceNext;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;

namespace Uzay.Sim.Tests;

public class DeckLifeTests
{
    private static readonly ShipDesign Poyraz = Load();
    private static ShipDesign Load()
    {
        var file = Path.Combine(TestData.DataDir,"..","..","tests","Uzay.Sim.Tests","Fixtures","fleet-contract.json");
        var bp = GameCatalog.Parse<Blueprint[]>(File.ReadAllText(file),file).Single(x=>x.Id=="deck_poyraz");
        return ShipBuilder.Build(bp,Round5Tests.Cat).Design!;
    }
    static Ship Cabin(out int room)
    {
        var ship = Round5Tests.NewSim(false).Spawn(Poyraz, Vector2.Zero);
        room=Enumerable.Range(0,Poyraz.Parts.Count).First(i=>Logistics.IsQuarters(Poyraz.Parts[i].Def));
        var p = Poyraz.Parts[room].CellCenter;
        ship.Agents = [new(){Member=1,Pos=p-new Vector2(.45f,.44f)},new(){Member=2,Pos=p+new Vector2(.45f,-.44f)}];
        return ship;
    }

    [Fact]
    public void RestingPartnersTurnTowardEachOtherWithoutMoving()
    {
        var ship=Cabin(out int room);
        float t = 8.6f+2-(room%13)*.791f;
        var pose=DeckLife.Sample(ship,0,t);
        var other=DeckLife.Sample(ship,1,t);
        Assert.Equal(1,pose.Partner);
        Assert.Equal(0,other.Partner);
        Assert.True(MathF.Cos(pose.Facing!.Value)>.98f && MathF.Cos(other.Facing!.Value)<-.98f);
        Assert.Equal(ship.Agents![0].Pos,pose.Position);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    [InlineData(6)]
    public void AnOrderInterruptsBothPartners(int task)
    {
        var ship=Cabin(out _);
        ship.Agents![1].Task=task;
        Assert.Equal(-1,DeckLife.Sample(ship,0,2).Partner);
        Assert.Null(DeckLife.Sample(ship,1,2).Facing);
    }

    [Fact]
    public void NoIdlePosesWhileReturningHomeOrDuringFire()
    {
        var ship=Cabin(out int room);
        var a=ship.Agents![0];
        a.Path=[a.Pos];
        Assert.Null(DeckLife.Sample(ship,0,3).Facing);
        a.Path=null;
        Logistics.State(ship).Fire[room]=1;
        Assert.Null(DeckLife.Sample(ship,0,3).Facing);
    }

    [Fact]
    public void DoNotPairThroughABulkhead()
    {
        var s=Cabin(out int room);
        var agents=s.Agents!;
        var p=Poyraz.Parts[room];
        agents[0].Pos=new(p.CX,p.Rect.Y+.35f);
        agents[1].Pos=agents[0].Pos-Vector2.UnitY;
        Assert.Equal(-1,DeckLife.Sample(s,0,9).Partner);
    }

    [Fact]
    public void FootstepAndCargoUseSameLaneWithoutChangingDestination()
    {
        var s=Cabin(out _);
        var p=Poyraz.Parts.First(x=>Logistics.IsCorridor(x.Def)).CellCenter;
        var crew=s.Agents!;
        for(int i=0;i<2;i++)
        {
            var a=crew[i];
            a.Facing=new Vector2(i==0?1:-1,0);
            a.Pos=p;
            a.Task=2;
            a.Carry=1+i;
            a.Path=[a.Dest=p+a.Facing];
        }
        var x=DeckLife.Sample(s,0,1).Position;
        var y=DeckLife.Sample(s,1,1).Position;
        Assert.True(x.Y>p.Y+.19f && y.Y<p.Y-.19f);
        Assert.All(crew,a=> {Assert.Equal(p,a.Pos);Assert.Equal(p+a.Facing,a.Dest);});
        crew[0].Wait=.14f;
        Assert.Equal(p,DeckLife.Sample(s,0,1).Position);
        Assert.Equal(p,DeckLife.Sample(s,1,1).Position);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1.5707963f)]
    [InlineData(3.1415927f)]
    [InlineData(-1.5707963f)]
    public void TwoTechniciansCanReachOnePortWithoutOverlapping(float bearing)
    {
        var s=Cabin(out int room);
        var center=Poyraz.Parts[room].CellCenter;
        var target=center+new Vector2(MathF.Cos(bearing),MathF.Sin(bearing))*.56f;
        foreach(var a in s.Agents!)
        {
            a.Task=3;
            a.Wait=1;
            a.Part=room;
            a.Pos=center;
        }
        var poses=Enumerable.Range(0,2).Select(i=>DeckLife.AtBench(s,i,DeckLife.Sample(s,i,1),bearing,.56f)).ToArray();
        Assert.True(Vector2.Distance(poses[0].Position,poses[1].Position)>.60f);
        foreach(var q in poses)
        {
            var angle=q.Facing!.Value;
            Assert.True(Vector2.Distance(q.Position+.56f*new Vector2(MathF.Cos(angle),MathF.Sin(angle)),target)<.0001f);
        }
        Assert.All(s.Agents,a=>Assert.Equal(center,a.Pos));
    }

    [Fact]
    public void AOneTickWorkResetDoesNotMergeWorkersOrKeepAnOldOrder()
    {
        var s=Cabin(out int room);
        var a=s.Agents![0];
        a.Pos=Poyraz.Parts[room].CellCenter;
        a.Part=room;
        a.Task=3;
        a.Wait=.01f;
        var seat=new DeckLife.BenchSeat();
        var bench=new DeckLife.Pose(a.Pos+new Vector2(0,.32f),-.6f);
        Assert.Equal(bench,seat.Read(s,a,bench,2));
        a.Wait=0;a.Task=0;a.Part=-1;
        var free=new DeckLife.Pose(a.Pos);
        Assert.Equal(bench,seat.Read(s,a,free,2+(float)SimClock.StepSeconds));
        a.Task=1;
        Assert.Equal(free,seat.Read(s,a,free,2.05f));
        a.Task=0;
        Assert.Equal(free,seat.Read(s,a,free,2.06f));
    }

    [Fact]
    public void LostCellRemovesBothSuitAndCargo()
    {
        var s=Cabin(out _);
        var p=s.Agents![0].Pos;
        var h=HullDamage.Ensure(s);
        h.Hp[(int)p.Y*h.D.W+(int)p.X]=0;
        Assert.True(DeckLife.Sample(s,0,1).Hidden);
        Assert.Equal(-1,DeckLife.Sample(s,1,1).Partner);
    }

    [Fact]
    public void WristAndHeadingDependOnlyOnSimulationTime()
    {
        var s=Cabin(out _);
        var frames=Enumerable.Range(0,100).Select(n=>DeckLife.Sample(s,0,n*.1f)).ToArray();
        Assert.Contains(frames,x=>x.Pad==1 && x.Signal>.6f);
        Assert.Contains(frames,x=>x.Pad==0 && x.Signal==0);
        foreach(int fps in new[]{15,24,30,60,120})
        {
            for(int i=0;i<fps*4;i++)DeckLife.Sample(s,0,i/(float)fps);
            Assert.Equal(frames[40],DeckLife.Sample(s,0,4));
        }
    }
}
