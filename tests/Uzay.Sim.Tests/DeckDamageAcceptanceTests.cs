using System.Numerics;
using SpaceNext;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;

namespace Uzay.Sim.Tests;

public class DeckDamageAcceptanceTests
{
    static Ship ShipWithCrew()
    {
        var file = Path.Combine(TestData.DataDir, "..", "..", "tests", "Uzay.Sim.Tests", "Fixtures", "fleet-contract.json");
        var plan = GameCatalog.Parse<Blueprint[]>(File.ReadAllText(file),file).Single(x=>x.Id=="deck_poyraz");
        var model = ShipBuilder.Build(plan,Round5Tests.Cat).Design!;
        var ship = Round5Tests.NewSim(false).Spawn(model,Vector2.Zero);
        ship.Agents=[new CrewAgent { Task=2, Carry=1 }];
        return ship;
    }

    [Fact]
    public void AChangeOfWeakestPlateRefreshesTheModuleScarWithinOneBand()
    {
        var ship=ShipWithCrew();
        var cells=HullDamage.Ensure(ship);
        int part=Array.FindIndex(cells.D.PartCells,p=>p.Length>1);
        var a=cells.D.PartCells[part][0];
        var b=cells.D.PartCells[part][1];
        ship.PartHp[part]*=.22f;
        cells.Hp[a]=cells.MaxOf(a)*.78f;
        cells.Hp[b]=cells.MaxOf(b)*.87f;
        Assert.Equal(a,ArmorState.Site(ship,part));
        var old=ArmorState.Stamp(ship);
        cells.Hp[a]=cells.MaxOf(a)*.82f;
        Assert.Equal(old,ArmorState.Stamp(ship));
        cells.Hp[b]=cells.MaxOf(b)*.74f;
        Assert.Equal(b,ArmorState.Site(ship,part));
        Assert.NotEqual(old,ArmorState.Stamp(ship));
        ship.RepairAll();
        Assert.Equal(0UL,ArmorState.Stamp(ship));
    }

    [Fact]
    public void JobAndLoadSurviveDisplayFilteringForMissingCells()
    {
        var ship=ShipWithCrew();
        var worker=ship.Agents![0];
        worker.Pos=new(-.5f,.5f);
        Assert.True(DeckLife.Sample(ship,0,2).Hidden);
        var door=Doors.For(ship.Design).Sites.First();
        worker.Pos=new(door.Ax+.5f,door.Ay+.5f);
        Assert.True(DeckLife.Aboard(ship,worker.Pos));
        var hull=HullDamage.Ensure(ship);
        hull.Hp[door.Ay*hull.D.W+door.Ax]=0;
        hull.Recount();
        Assert.False(DeckLife.Aboard(ship,worker.Pos));
        Assert.True(DeckLife.Sample(ship,0,2).Hidden);
        ship.RepairAll();
        Assert.False(DeckLife.Sample(ship,0,2).Hidden);
        Assert.Equal((2,1),(worker.Task,worker.Carry));
    }

    [Fact]
    public void StoppedTrafficDoesNotDriveTheTacticalHatch()
    {
        var ship=ShipWithCrew();
        var gate=Doors.For(ship.Design).Sites.First();
        var worker=ship.Agents![0];
        worker.Pos=gate.Mid;
        worker.Path=[worker.Dest=new(gate.Bx+.5f,gate.By+.5f)];
        for(int i=0;i<20;i++)
            Assert.Equal((1f,false),DeckLife.DoorReading(ship,gate));
        worker.Wait=.1f;
        Assert.Equal((0f,false),DeckLife.DoorReading(ship,gate));
        worker.Wait=0;
        worker.PathAt=worker.Path.Count;
        Assert.Equal((0f,false),DeckLife.DoorReading(ship,gate));
        worker.PathAt=0;
        ship.Disabled=true;
        Assert.Equal((0f,true),DeckLife.DoorReading(ship,gate));
        Assert.Equal(gate.Mid,worker.Pos);
    }

    [Fact]
    public void HatchAlertFollowsFireAndPressureLossWhileOpen()
    {
        var ship=ShipWithCrew();
        var gate=Doors.For(ship.Design).Sites.First(g=>g.Pa>=0);
        var worker=ship.Agents![0];
        worker.Pos=gate.Mid;
        worker.Path=[worker.Dest=new(gate.Bx+.5f,gate.By+.5f)];
        var log=Logistics.State(ship);
        log.Fire[gate.Pa]=.4f;
        Assert.Equal((1f,true),DeckLife.DoorReading(ship,gate));
        log.Fire[gate.Pa]=0;
        log.Holes.Add(gate.Mid);
        Assert.Equal((1f,true),DeckLife.DoorReading(ship,gate));
        log.Holes.Clear();
        Assert.Equal((1f,false),DeckLife.DoorReading(ship,gate));
    }
}
