using System.Numerics;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;

namespace Uzay.Sim.Tests;

public class ShipSupplyTests
{
    static (Simulation,Ship) Start()
    {
        var sim=Round5Tests.NewSim(false);
        var bp=new Blueprint { Id="workshop", Hull="hull_cruiser", Shape=["############","############","############"],
            Parts=[new("cargo_bay",1,1),new("fabricator",3,1),new("reactor_small",5,1),new("bridge",7,.5f),
                new("engine_small",7.5f,1.5f),new("laser",9,.5f),new("cannon",11,.5f)] };
        var result=ShipBuilder.Build(bp,Round5Tests.Cat);
        Assert.True(result.IsValid,string.Join(" ",result.Issues));
        var s=sim.Spawn(result.Design!,sim.Stations[0].Position);
        sim.PlayerShipId=s.Id;
        return (sim,s);
    }

    [Fact]
    public void StarterLockerSharesTheExistingHoldAndDoesNotSplitCases()
    {
        var sim=Round5Tests.NewSim();
        var s=sim.PlayerShip!;
        var station=sim.Stations[0];
        s.Teleport(station.Position,0);
        s.ClearCargo();
        sim.Credits=100;
        s.AddCargo("food",s.CargoCapacity-1.5f);
        Assert.Equal(TradeResult.Ok,Ordnance.Buy(sim,station));
        Assert.Equal(.5f,s.CargoFree);
        Assert.Equal(TradeResult.NotEnoughSpace,Ordnance.Buy(sim,station));
        Assert.Equal(1,RoomCargo.For(s).Slots.Single(x=>x.Good==Ordnance.Case).Count);
        Assert.Equal(0,RoomCargo.For(s).Unassigned(Ordnance.Case));
        Assert.Equal(70,sim.Credits);
    }

    [Fact]
    public void SavedLockerRetainsOneCaseAndDoesNotChargeTwice()
    {
        var sim=Round5Tests.NewSim();
        var s=sim.PlayerShip!;
        s.Teleport(sim.Stations[0].Position,0);
        sim.Credits=100;
        Assert.Equal(TradeResult.Ok,Ordnance.Buy(sim,sim.Stations[0]));
        var data=SaveSystem.ToJson(SaveSystem.Capture(sim));
        var copy=Round5Tests.NewSim();
        SaveSystem.Restore(copy,SaveSystem.FromJson(data),Round5Tests.Cat);
        Assert.Equal(70,copy.Credits);
        Assert.Equal(1,copy.PlayerShip!.CargoOf(Ordnance.Case));
        Assert.Equal(0,RoomCargo.For(copy.PlayerShip).Unassigned(Ordnance.Case));
    }

    [Fact]
    public void BoxLivesInOneHoldAndOnlyFeedsTwentyFreeSlots()
    {
        var (sim,s)=Start();
        var st=sim.Stations[0];
        sim.Credits=Ordnance.Price;
        Assert.Equal(TradeResult.Ok,Ordnance.Buy(sim,st));
        Assert.Equal(0,sim.Credits);
        Assert.Equal(TradeResult.NotEnoughCredits,Ordnance.Buy(sim,st));
        Assert.Equal(1,s.CargoUsed);
        Assert.Single(RoomCargo.For(s).Slots,c=>c.Good==Ordnance.Case);
        s.Ammo-=19;
        Assert.False(Ordnance.Reload(s));
        s.Ammo--;
        Assert.True(Ordnance.Reload(s));
        Assert.Equal(s.AmmoMax,s.Ammo);
        Assert.Equal(0,s.CargoUsed);
        Assert.False(Ordnance.Reload(s));
        s.AddCargo("iron_ore",s.CargoCapacity);
        sim.Credits=100;
        Assert.Equal(TradeResult.NotEnoughSpace,Ordnance.Buy(sim,st));
        Assert.Equal(100,sim.Credits);
        s.Teleport(st.Position+Vector2.UnitX*200,0);
        Assert.Equal(TradeResult.NotDocked,Ordnance.Buy(sim,st));
    }

    [Fact]
    public void AutomaticDockServiceUsesPaidReservesBeforeCharging()
    {
        var (sim,s)=Start();
        sim.Credits=100;
        Assert.Equal(TradeResult.Ok,Ordnance.Buy(sim,sim.Stations[0]));
        s.Ammo-=22;
        Combat11.AutoResupply(sim);
        Assert.Equal(s.AmmoMax,s.Ammo);
        Assert.Equal(0,s.CargoOf(Ordnance.Case));
        Assert.Equal(67,sim.Credits);
        Combat11.AutoResupply(sim);
        Assert.Equal(67,sim.Credits);
    }

    [Fact]
    public void AutoPressWaitsForAnEntireCaseAndCrewBeforeSpendingAlloy()
    {
        var (sim,s)=Start();
        sim.Mech.AutoResupply=false;
        s.Teleport(s.Position+new Vector2(300,0),0);
        s.AddCargo("alloy",1);
        s.Ammo--;
        Fabricator.Step(sim,Fabricator.Interval);
        Assert.Equal(1,s.CargoOf("alloy"));
        Assert.Empty(sim.Mech.WorkOrders);
        s.Ammo-=19;
        Fabricator.Step(sim,Fabricator.Interval);
        Assert.Equal(Ordnance.Case,Manufacturing.Current(sim.Mech)?.Output);
        Assert.Equal(1,s.CargoOf("alloy"));
        bool freight=false;
        for(int i=0;i<2400 && s.Ammo<s.AmmoMax;i++)
        {
            sim.Update(1d/60);
            freight|=s.Agents?.Any(a=>a.Task==6 && a.Carry==4)==true;
        }
        Assert.True(freight,$"ammo={s.Ammo} of {s.AmmoMax}, cases={s.CargoOf(Ordnance.Case)}, pending={sim.Mech.WorkOrders.Count}, crew={s.Agents?.Count}, hold={s.CargoUsed}");
        Assert.Empty(sim.Mech.WorkOrders);
        Assert.Equal(s.AmmoMax,s.Ammo);
        Assert.Equal(0,s.CargoOf("alloy"));
        Assert.Equal(0,s.CargoOf(Ordnance.Case));
        Assert.Equal("ammo",sim.Mech.LastFab);
    }

    [Fact]
    public void FabricationTakesOneAlloyAndUsesRealStorage()
    {
        var (sim,s)=Start();
        var recipe=Manufacturing.Recipes.Single(r=>r.Output==Ordnance.Case);
        s.AddCargo("alloy",1);
        Assert.True(Manufacturing.Enqueue(sim.Mech,recipe));
        for(int i=0;i<2400 && sim.Mech.WorkOrders.Count!=0;i++)sim.Update(1d/60);
        Assert.Empty(sim.Mech.WorkOrders);
        Assert.Equal(0,s.CargoOf("alloy"));
        Assert.Equal(1,s.CargoOf(Ordnance.Case));
        Assert.Single(RoomCargo.For(s).Slots,c=>c.Good==Ordnance.Case);
        Assert.Equal(Manufacturing.Status.MissingStock,Manufacturing.Check(s,recipe));
        s.AddCargo("alloy",1);
        s.PartHp[1]=0;
        Assert.Equal(Manufacturing.Status.MissingRoom,Manufacturing.Make(sim,s,recipe));
        Assert.Equal(1,s.CargoOf("alloy"));
    }

    [Fact]
    public void DriveAndLaserDrainTheirOwnBuffersAndAreRefilledByCarriers()
    {
        var (sim,s)=Start();
        var log=Logistics.State(s);
        Assert.True(Roster.Active(sim,s));
        Assert.Equal(1,CrewDispatch.Drive(s,0,10));
        Assert.Equal(4,log.Buffer[4]);
        Assert.Equal(1,CrewDispatch.Drive(s,1,10),3);
        Assert.Equal(3,log.Buffer[4]);
        Assert.Equal(4,log.Buffer[5]);
        for(int i=0;i<4;i++) Logistics.OnShot(sim,s,5);
        Assert.False(Logistics.CanFire(sim,s,5));
        CrewDispatch.Drive(s,1,30);
        Assert.Equal(0,CrewDispatch.Drive(s,1,1));
        var carried=new HashSet<int>();
        for(int i=0;i<1800 && (log.Buffer[4]==0 || log.Buffer[5]==0);i++)
        {
            Roster.Step(sim,s,log,1f/60);
            foreach(var a in s.Agents!.Where(a=>a.Task==2 && a.Carry==2))
            {
                Assert.Equal(2,a.Source);
                carried.Add(a.Part);
            }
        }
        Assert.Contains(4,carried);
        Assert.Contains(5,carried);
        Assert.True(Logistics.CanFire(sim,s,5));
        Assert.True(CrewDispatch.Drive(s,1,.1f)>0);
    }

    [Theory]
    [InlineData(4)]
    [InlineData(5)]
    public void AChargedCellAddsExactlyOneUnitAtDelivery(int room)
    {
        var (sim,s)=Start();
        Assert.True(Roster.Active(sim,s));
        var log=Logistics.State(s);
        log.Buffer[room]=0;
        bool carried=false;
        for(int i=0;i<1800 && log.Buffer[room]==0;i++)
        {
            Roster.Step(sim,s,log,1f/60);
            carried|=s.Agents!.Any(a=>a.Task==2 && a.Part==room && a.Carry==2);
        }
        Assert.True(carried);
        Assert.Equal(1,log.Buffer[room]);
    }

    [Theory]
    [InlineData("reactor_small",5,1.4f)]
    [InlineData("reactor_large",10,4f)]
    [InlineData("reactor_fusion",10,7f)]
    [InlineData("reactor_capital",17,8.5f)]
    [InlineData("reactor_core",18,23f)]
    public void EveryReactorHasItsOwnRating(string id,int capacity,float rate)
    {
        var def=Round5Tests.Cat.Parts[id];
        Assert.Equal(capacity,RoomStores.Limit(def,2));
        Assert.Equal(rate,RoomStores.CellsPerSecond(def),3);
    }

    [Fact]
    public void FlightResumesAfterTheFirstDeliveredCell()
    {
        var (sim,s)=Start();
        Assert.True(Roster.Active(sim,s));
        var log=Logistics.State(s);
        var flight=TestData.LoadFlight();
        s.Velocity=Vector2.Zero;
        s.Control.Thrust=1;
        log.Buffer[4]=0;
        for(int frame=0;frame<60;frame++)FlightModel.Step(s,flight,1f/60);
        Assert.Equal(Vector2.Zero,s.Velocity);
        for(int frame=0;frame<1800 && log.Buffer[4]==0;frame++)
            Roster.Step(sim,s,log,1f/60);
        Assert.Equal(1,log.Buffer[4]);
        FlightModel.Step(s,flight,1f/60);
        Assert.True(s.Velocity.Length()>0);
        Assert.InRange(log.Buffer[4],.95f,.99999f);
    }

    [Fact]
    public void ReactorSizeSetsCapacityAndRatingSetsRate()
    {
        var (_,s)=Start();
        var small=s.Design.Parts[2].Def;
        var large=Round5Tests.Cat.Parts["reactor_large"];
        Assert.True(RoomStores.Limit(large,2)>RoomStores.Limit(small,2));
        Assert.True(RoomStores.CellsPerSecond(large)>RoomStores.CellsPerSecond(small));
        Assert.True(RoomStores.Take(s,2,2));
        RoomStores.Tick(s,.5f);
        Assert.Equal(4.7f,RoomStores.Quantity(s,2,2),3);
        s.PartHp[2]=0;
        RoomStores.Tick(s,1);
        Assert.Equal(0,RoomStores.Quantity(s,2,2));
    }
}
