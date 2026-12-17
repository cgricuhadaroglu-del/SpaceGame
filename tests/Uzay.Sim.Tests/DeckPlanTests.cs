using System.Numerics;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

public class DeckPlanTests
{
    [Fact]
    public void StockShipRoomsHaveAReachableWorkPoint()
    {
        var catalog = TestData.LoadCatalog();
        foreach (var id in TestData.BlueprintIds)
        {
            var result = ShipBuilder.Build(TestData.LoadBlueprint(id), catalog);
            Assert.True(result.IsValid, id);
            var design = result.Design!;
            var map = Doors.For(design);
            for (int i = 0; i < design.Parts.Count; i++)
            {
                if (!map.Room[i]) continue;
                var part = design.Parts[i];
                Assert.True(map.Accessible(part.CellCenter),
                    $"{id} · {part.Def.Id} [{i}] {part.CellCenter}");
            }
        }
    }

    static Blueprint Freighter=>TestData.LoadBlueprint("heavy_hauler");
    static ShipDesign Passage(string link)
    {
        var bp=new Blueprint
        {
            Id="passage",Hull="hull_frigate",Shape=["##.##.##..","##########"],
            Parts=[new("reactor_small",1,1),new(link,2.5f,1.5f),new("cargo_bay",4,1),
                   new("corridor",5.5f,1.5f),new("shield_generator",7,1),new("bridge",9,1.5f)],
            Deck=DeckPlan.Empty.Hatch(new(2,1,false,true)).Hatch(new(4,1,false,true))
        };
        return ShipBuilder.Build(bp,Round5Tests.Cat).Design!;
    }

    [Theory]
    [InlineData("corridor",true)]
    [InlineData("door",true)]
    [InlineData("armor_plate",false)]
    public void CrewCrossesCargoRoomThroughBothDoorsOrCannotDeliver(string link,bool connected)
    {
        var d=Passage(link);
        var from=new Vector2(1.5f,1.5f);
        var to=new Vector2(7.5f,1.5f);
        var path=Logistics.Path(d,from,to,true);
        Assert.Equal(connected,path.Count>0);
        Assert.Equal(connected,CrewDispatch.FindSource(d,4)>=0);
        Assert.Equal(connected,Doors.For(d).Accessible(from));
        if(connected)
        {
            Assert.Contains(new Vector2(3.5f,1.5f),path);
            Assert.Contains(new Vector2(4.5f,1.5f),path);
        }
        var sim=Round5Tests.NewSim();
        var s=Spawn(sim,d);
        Roster.Active(sim,s);
        foreach(var m in sim.Mech.Roster)Roster.SetOrders(sim,m.Id,new(0,0,0));
        int id=sim.Mech.Roster.First().Id;
        Roster.SetOrders(sim,id,new CrewOrders(3,0,0).Assign(d.Parts[4]));
        var agent=s.Agents!.Single(a=>a.Member==id);
        var log=Logistics.State(s);
        log.Buffer[4]=0;
        bool entered=false,exited=false;
        for(int tick=0;tick<600 && s.Deliveries==0;tick++)
        {
            Roster.Step(sim,s,log,1f/60);
            if(agent.Carry==2 && (int)agent.Pos.X==3)entered=true;
            if(entered && agent.Carry==2 && (int)agent.Pos.X==5)exited=true;
        }
        Assert.Equal(connected,exited);
        Assert.Equal(connected,s.Deliveries>0);
        Assert.Equal(connected,log.Buffer[4]>0);
    }

    [Fact]
    public void CrewUsesFasterCorridorAndCannotCutThroughClosedWall()
    {
        var bp=new Blueprint{Id="detour",Hull="hull_frigate",Shape=["####","####"],
            Parts=[new("corridor",.5f,1.5f),new("bridge",2,1.5f),new("corridor",3.5f,1.5f),
                ..Enumerable.Range(0,4).Select(x=>new PartPlacement("corridor",x+.5f,.5f))],
            Deck=DeckPlan.Empty.Hatch(new(0,1,false,true)).Hatch(new(2,1,false,true))};
        var d=ShipBuilder.Build(bp,Round5Tests.Cat).Design!;
        var path=Logistics.Path(d,new(.5f,1.5f),new(3.5f,1.5f),true);
        Assert.Contains(new Vector2(1.5f,.5f),path);
        var closed=ShipBuilder.Build(bp with {Deck=bp.Deck.Hatch(new(0,1,false,false))},Round5Tests.Cat).Design!;
        Assert.True(Doors.For(closed).Wall(0,1,1,1));
        Assert.True(Logistics.Path(closed,new(.5f,1.5f),new(1.5f,1.5f),true).Count>1);
    }

    static ShipDesign D(DeckPlan? deck=null)=>ShipBuilder.Build(Freighter with{Deck=deck},Round5Tests.Cat).Design!;
    static Ship Spawn(Simulation sim,ShipDesign d)
    {
        sim.Remove(sim.PlayerShip!);
        var ship=sim.Spawn(d,new Vector2(50,100));
        sim.PlayerShipId=ship.Id;
        return ship;
    }
    [Fact]
    public void NewPaintMotifsCanReplaceEachOtherWithoutTouchingTheBase()
    {
        var deck=DeckPlan.Empty.Brush(new(1,1,0,0x031538));
        for(int motif=8;motif<=11;motif++)
        {
            deck=deck.Brush(new(1,1,3,0x63dfbf,motif,3,true));
            Assert.Equal(2,deck.Paint.Length);
            Assert.Equal(motif,deck.Paint.Single(m=>m.Layer==3).Motif);
        }
        Assert.Same(deck,deck.Brush(new(1,1,3,0,12)));
    }

    [Fact]
    public void PaintHasIndependentLayersAndFollowsHullRebase()
    {
        var d=D();
        var a=new Mark(3,2,0,0x114477);
        var b=new Mark(3,2,1,0xff5500,2,3,true);
        var one=DeckPlan.Empty.Brush(a);
        var two=one.Brush(b);
        Assert.Single(one.Paint);
        Assert.Equal(a,Assert.Single(two.Brush(b,true).Paint));
        var moved=two.Hatch(new(3,2,false,true)).Reserve(4,3,"iron_ore").Filter(3,2,2).Shift(d.Hull,1,0)!;
        Assert.Equal(4,moved.Doors.Single().X);
        Assert.Equal(5,moved.Bins.Single().X);
        Assert.Equal(4,moved.Stores.Single().X);
        Assert.Equal(b with{X=4},moved.Paint[1]);
        Assert.Null(moved.Shift(d.Hull,99,0));
        var exp=BlueprintShare.Export(Freighter with{Deck=moved});
        var imported=BlueprintShare.Import(exp,Round5Tests.Cat,Array.Empty<string>());
        Assert.Equal(moved.Paint,imported.Blueprint!.Deck!.Paint);
        Assert.Equal(moved.Doors,imported.Blueprint.Deck.Doors);
    }
    [Fact]
    public void OpeningChangesWalkPathAndClosingKeepsAlternateExit()
    {
        var auto=Doors.For(D());
        Assert.False(Doors.CanPlace(auto,new(-1,0,false,true)));
        var edge=Enumerable.Range(0,auto.Owner.GetLength(0)).SelectMany(x=>
            Enumerable.Range(0,auto.Owner.GetLength(1)).SelectMany(y=>new[]{new Bulkhead(x,y,false,true),new Bulkhead(x,y,true,true)}))
            .First(e=>Doors.CanPlace(auto,e)&&!Doors.Has(auto,e));
        var plan=DeckPlan.Empty.Hatch(edge);
        var design=D(plan);
        var open=Doors.For(design);
        Assert.True(Doors.Has(open,edge));
        Assert.False(Doors.Has(auto,edge));
        Assert.Single(Logistics.Path(design,new(edge.X+.5f,edge.Y+.5f),new(edge.X2+.5f,edge.Y2+.5f),true));
        Assert.True(Doors.CanClose(open,edge));
        var close=open.Sites.Select(p=>Bulkhead.Between(p.Ax,p.Ay,p.Bx,p.By,false)).First(p=>!p.Matches(edge)&&Doors.CanClose(open,p));
        var changed=Doors.For(D(plan.Hatch(close)));
        Assert.True(Doors.Has(changed,edge));
        Assert.False(Doors.Has(changed,close));
    }
    [Fact]
    public void LastExitCannotBeSealed()
    {
        var bp=new Blueprint{Id="bridge",Hull="hull_frigate",Shape=["####"],Parts=[new("bridge",1,.5f),new("corridor",2.5f,.5f),new("engine_small",3.5f,.5f)]};
        var exit=new Bulkhead(1,0,false,false);
        var d=ShipBuilder.Build(bp with{Deck=DeckPlan.Empty.Hatch(exit)},Round5Tests.Cat).Design!;
        var map=Doors.For(d);
        Assert.True(Doors.Has(map,exit));
        Assert.False(Doors.CanClose(map,exit));
        Assert.False(Doors.CanPlace(map,new(0,0,false,true)));
    }
    [Fact]
    public void CargoPriorityTransfersAndWithdrawalConserveGoods()
    {
        var pilot=Round5Tests.NewSim();
        var sample=RoomCargo.For(Spawn(pilot,D())).Slots.Last();
        var s=Spawn(pilot,D(DeckPlan.Empty.Reserve(sample.X,sample.Y,"iron_ore")));
        var hold=RoomCargo.For(s);
        s.AddCargo("iron_ore",3);
        var slot=hold.At(sample.X,sample.Y)!;
        Assert.Equal(3,slot.Count);
        var other=hold.Slots.First();
        Assert.Equal(3,hold.Transfer(slot,other));
        Assert.Equal(3,s.CargoUsed);
        s.AddCargo("copper",6);
        var copper=hold.Slots.First(c=>c.Good=="copper");
        Assert.Equal(0,hold.Transfer(copper,slot));
        s.AddCargo("iron_ore",-2);
        Assert.Equal(1,other.Count);
        Assert.Equal(s.CargoUsed,hold.Slots.Sum(c=>c.Count)+hold.Loose,3);
        s.ClearCargo();
        Assert.All(hold.Slots,p=>Assert.Null(p.Good));
    }
    [Fact]
    public void EmptyAndFilteredDepotsFallBackAndReplenish()
    {
        var d=D();
        var sim=Round5Tests.NewSim();
        int r=d.Parts.ToList().FindIndex(p=>p.Def.Category==PartCategory.Reactor);
        var room=d.Parts[r];
        var s=Spawn(sim,d);
        while(RoomStores.Take(s,r,2)){}
        Assert.Equal(0,RoomStores.Quantity(s,r,2));
        Assert.False(RoomStores.Take(s,r,2));
        RoomStores.Tick(s,1);
        Assert.True(RoomStores.Take(s,r,2));
        var locked=Spawn(sim,D(DeckPlan.Empty.Filter((int)room.CX,(int)room.CY,1)));
        Assert.False(RoomStores.Take(locked,r,2));
        Assert.True(RoomStores.Take(locked,r,1));
    }
    [Fact]
    public void SavedStocksAndPaintAreIndependentOfEditorAndShip()
    {
        var sim=Round5Tests.NewSim();
        var d=D(DeckPlan.Empty.Brush(new(3,2,1,0x121212,2)));
        var ship=Spawn(sim,d);
        int i=d.Parts.ToList().FindIndex(p=>p.Def.Category==PartCategory.Reactor);
        Assert.True(RoomStores.Take(ship,i,2));
        float n=RoomStores.Quantity(ship,i,2);
        ship.AddCargo("iron_ore",2);
        var hold=RoomCargo.For(ship);
        hold.Transfer(hold.Slots.First(c=>c.Count>0),hold.Slots.Last());
        Logistics.State(ship).Buffer[0]=1.25f;
        var save=SaveSystem.Capture(sim);
        RoomStores.Tick(ship,10);
        var restored=Round5Tests.NewSim();
        SaveSystem.Restore(restored,SaveSystem.FromJson(SaveSystem.ToJson(save)),Round5Tests.Cat);
        var player=restored.PlayerShip!;
        Assert.Equal(n,RoomStores.Quantity(player,i,2));
        Assert.Equal(1.25f,Logistics.State(player).Buffer[0]);
        Assert.Equal(2,RoomCargo.For(player).Slots.Last().Count);
        Assert.Equal(d.Blueprint.Deck!.Paint,player.Design.Blueprint.Deck!.Paint);
    }
}
