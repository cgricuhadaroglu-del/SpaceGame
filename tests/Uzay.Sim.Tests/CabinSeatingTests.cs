using System.Numerics;
using SpaceNext;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;

namespace Uzay.Sim.Tests;

public class CabinSeatingTests
{
    static Ship Cabin(int count)
    {
        var file=Path.Combine(TestData.DataDir,"..","..","tests","Uzay.Sim.Tests","Fixtures","fleet-contract.json");
        var bp=GameCatalog.Parse<Blueprint[]>(File.ReadAllText(file),file).Single(x=>x.Id=="deck_cinder");
        var s=Round5Tests.NewSim(false).Spawn(ShipBuilder.Build(bp,Round5Tests.Cat).Design!,Vector2.Zero);
        s.Agents=[];
        for(int i=0;i<count;i++)
        {
            var home=Roster.HomeOf(s,i,count);
            s.Agents.Add(new(){Member=i,Pos=home,Dest=home});
        }
        return s;
    }

    static DeckLife.Pose[] Read(Ship s)
    {
        var poses=Enumerable.Range(0,s.Agents!.Count).Select(i=>DeckLife.Sample(s,i,2)).ToArray();
        DeckLife.SeatCabins(s,poses);
        return poses;
    }

    [Fact]
    public void CrowdedCinderLeavesClearanceAndAllHandsStayInOwnRoom()
    {
        var s=Cabin(16);
        var agents=s.Agents!;
        var originals=agents.Select(a=>a.Pos).ToArray();
        var doors=Doors.For(s.Design);
        int Room(Vector2 v)=>doors.Owner[(int)v.X,(int)v.Y];
        var poses=Read(s);
        Assert.Equal(poses,Read(s));
        for(int i=0;i<poses.Length;i++)
        {
            Assert.False(poses[i].Hidden);
            Assert.InRange(poses[i].Scale,.48f,.66f);
            Assert.Equal(originals[i],agents[i].Pos);
            Assert.Equal(Room(originals[i]),Room(poses[i].Position));
            for(int j=0;j<i;j++)Assert.True(Vector2.Distance(poses[i].Position,poses[j].Position)>.47f);
        }
    }

    [Fact]
    public void CarrierKeepsPhysicalGripAndDoesNotDisplaceSeatedNeighbours()
    {
        var s=Cabin(16);
        var before=Read(s);
        var mover=s.Agents![0];
        mover.Task=6;
        mover.Carry=4;
        mover.Path=[mover.Pos+Vector2.UnitX];
        var after=Read(s);
        Assert.Equal(mover.Pos,after[0].Position);
        Assert.Equal(1,after[0].Scale);
        // A crewmate can stop looking at a departing partner while keeping
        // the same seat, scale, visibility and wrist-pad timing.
        for(int i=1;i<after.Length;i++)
        {
            Assert.NotEqual(0,after[i].Partner);
            Assert.Equal(before[i] with { Facing=after[i].Facing, Partner=after[i].Partner },after[i]);
        }
    }
}
