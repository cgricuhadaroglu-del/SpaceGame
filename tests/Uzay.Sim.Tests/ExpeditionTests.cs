using System.Numerics;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

public class ExpeditionTests
{
    static Ship Factory(Simulation sim)
    {
        var bp=new Blueprint{Id="plant",Hull="hull_cruiser",Shape=["############","############","############"],
            Parts=[new("cargo_bay",1,1),new("cargo_bay",3,1),new("refinery",5,1),new("fabricator",7,1),
                   new("reactor_small",9,1),new("bridge",11,.5f),new("engine_small",11.5f,1.5f)]};
        var result=ShipBuilder.Build(bp,Round5Tests.Cat);
        Assert.True(result.IsValid,string.Join(" ",result.Issues));
        var ship=sim.Spawn(result.Design!,new Vector2(80,-35));
        sim.PlayerShipId=ship.Id;
        return ship;
    }

    [Fact]
    public void HitSpillsOnlyDestroyedRoomAndPickupDoesNotDuplicate()
    {
        var sim=Round5Tests.NewSim(false);
        var s=Factory(sim);
        s.AddCargo("iron_ore",8);
        s.AddCargo("ice",3);
        var hold=RoomCargo.For(s);
        var ice=hold.Slots.First(x=>x.Good=="ice");
        if(ice.Part==0)hold.Transfer(ice,hold.Slots.First(x=>x.Part==1));
        float lost=hold.Slots.Where(x=>x.Part==0).Sum(x=>x.Count);
        Assert.True(lost>0);
        CombatModel.ApplyHit(sim,s,s.Position,0,s.PartHp[0]+1,DamageType.Kinetic);
        Assert.False(s.IsPartAlive(0));
        Assert.True(s.ImpactReceived>0);
        Salvage.Spill(sim,s,0);
        Salvage.Step(sim,.01f);
        Assert.Equal(lost,sim.CurrentSystem.Wrecks.Sum(w=>w.Total),3);
        Assert.Equal(3,s.CargoOf("ice"));
        Assert.Equal(11-lost,s.CargoUsed,3);
        Assert.All(hold.Slots.Where(x=>x.Part==0),slot=>Assert.Null(slot.Good));
        foreach(var w in sim.CurrentSystem.Wrecks.ToArray())
        {
            s.Teleport(w.Position,0);
            Salvage.Step(sim,.01f);
        }
        Assert.Empty(sim.CurrentSystem.Wrecks);
        Assert.Equal(11,s.CargoUsed,3);
    }

    [Fact]
    public void ManualProcessingNeedsAWorkingAccessibleRoomAndConsumesExactlyOnce()
    {
        var sim=Round5Tests.NewSim(false);
        var s=Factory(sim);
        var recipes=Manufacturing.Recipes;
        Assert.Equal(Manufacturing.Status.MissingStock,Manufacturing.Make(sim,s,recipes[0]));
        s.AddCargo("iron_ore",3);
        s.AddCargo("copper_ore",2);
        s.AddCargo("crystal",1);
        foreach(int index in new[]{0,3,5})
            Assert.Equal(Manufacturing.Status.Ready,Manufacturing.Make(sim,s,recipes[index]));
        Assert.Equal(1,s.CargoUsed);
        Assert.Equal(1,s.CargoOf(FieldRepair.Good));
        s.AddCargo("ice",2);
        s.DestroyPart(4);
        Assert.Equal(Manufacturing.Status.Offline,Manufacturing.Make(sim,s,recipes[1]));
        s.DestroyPart(2);
        Assert.Equal(Manufacturing.Status.MissingRoom,Manufacturing.Make(sim,s,recipes[1]));
        Assert.Equal(2,s.CargoOf("ice"));
    }

    [Fact]
    public void ChainAccountsForExistingOrdersAndRejectsOverflowAsOneOperation()
    {
        var sim=Round5Tests.NewSim(false);
        var s=Factory(sim);
        var m=sim.Mech;
        var recipes=Manufacturing.Recipes;
        Manufacturing.Enqueue(m,recipes[0]);
        Assert.True(Manufacturing.EnqueueChain(m,s,recipes[5]));
        Assert.Equal(new[]{"alloy","electronics",FieldRepair.Good},m.WorkOrders);
        while(m.WorkOrders.Count<Manufacturing.MaxOrders-1)Manufacturing.Enqueue(m,recipes[1]);
        Assert.False(Manufacturing.EnqueueChain(m,s,recipes[4]));
        Assert.Equal(Manufacturing.MaxOrders-1,m.WorkOrders.Count);
    }

    [Fact]
    public void QueueWaitsForCrewThenMakesExactlyOneBatchAndKeepsRemainingOrders()
    {
        var sim=Round5Tests.NewSim(false);
        var s=Factory(sim);
        s.AddCargo("iron_ore",3);
        sim.Mech.AutoFactoryPaused=true;
        Assert.True(Manufacturing.Enqueue(sim.Mech,Manufacturing.Recipes[0]));
        Assert.True(Manufacturing.Enqueue(sim.Mech,Manufacturing.Recipes[1]));
        Fabricator.Step(sim,.01f);
        var log=Logistics.State(s);
        foreach(var member in sim.Mech.Roster)Roster.SetOrders(sim,member.Id,new(0,0,0));
        for(int i=0;i<300;i++)
        {
            Roster.Step(sim,s,log,1f/30);
            Fabricator.Step(sim,1f/30);
        }
        Assert.Equal(3,s.CargoOf("iron_ore"));
        Assert.Equal(0,sim.Mech.WorkSeconds);
        Roster.SetOrders(sim,sim.Mech.Roster.First().Id,new(3,0,0));
        bool carried=false;
        for(int i=0;i<900&&sim.Mech.WorkOrders.Count==2;i++)
        {
            Roster.Step(sim,s,log,1f/30);
            carried|=s.Agents!.Any(a=>a.Carry==4);
            Fabricator.Step(sim,1f/30);
        }
        Assert.True(carried);
        Assert.Equal(0,s.CargoOf("iron_ore"));
        Assert.Equal(1,s.CargoOf("alloy"));
        var saved=sim.Mech.Clone();
        Assert.True(saved.AutoFactoryPaused);
        Assert.Equal("water",Assert.Single(saved.WorkOrders));
        Manufacturing.Cancel(saved,0);
        Assert.Empty(saved.WorkOrders);
        Assert.Single(sim.Mech.WorkOrders);
    }

    [Fact]
    public void IsolatedHoldCannotSupplyWorkshopOrTransferThroughArmor()
    {
        var sim=Round5Tests.NewSim(false);
        var bp=new Blueprint{Id="locked",Hull="hull_cruiser",Shape=["#############","#############","#############"],
            Parts=[new("cargo_bay",1,1),new("cargo_bay",4,1),new("refinery",6,1),new("fabricator",8,1),
                   new("reactor_small",10,1),new("bridge",12,.5f),new("engine_small",12.5f,1.5f),
                   new("armor_plate",2.5f,.5f),new("armor_plate",2.5f,1.5f),new("armor_plate",2.5f,2.5f)]};
        var s=sim.Spawn(ShipBuilder.Build(bp,Round5Tests.Cat).Design!,Vector2.Zero);
        sim.PlayerShipId=s.Id;
        s.AddCargo("iron_ore",3);
        var hold=RoomCargo.For(s);
        var source=hold.Slots.First(x=>x.Good=="iron_ore");
        Assert.False(hold.Accessible(source));
        Assert.Equal(0,hold.Available("iron_ore",2));
        Assert.Equal(0,hold.Transfer(source,hold.Slots.First(x=>x.Part==1)));
        Assert.Equal(Manufacturing.Status.NoPath,Manufacturing.Make(sim,s,Manufacturing.Recipes[0]));
        Assert.Equal(3,s.CargoOf("iron_ore"));
    }

    [Fact]
    public void CancelAfterPickupLeavesCargoAndDropsTheOldDelivery()
    {
        var sim=Round5Tests.NewSim(false);
        var s=Factory(sim);
        s.AddCargo("ice",2);
        Manufacturing.Enqueue(sim.Mech,Manufacturing.Recipes[1]);
        var log=Logistics.State(s);
        for(int i=0;i<900;i++)
        {
            Fabricator.Step(sim,1f/30);
            Roster.Step(sim,s,log,1f/30);
            if(s.Agents!.Any(a=>a.Carry==4))break;
        }
        Assert.Contains(s.Agents!,a=>a.Carry==4);
        Manufacturing.Cancel(sim.Mech,0);
        Roster.Step(sim,s,log,1f/30);
        Assert.DoesNotContain(s.Agents!,a=>a.Carry==4);
        Assert.Equal(2,s.CargoOf("ice"));
        Assert.Equal(0,s.CargoOf("water"));
        Assert.Empty(sim.Mech.WorkDelivered);
    }

    [Fact]
    public void WeatherIsStableAndKeepsOldWorldsAndSpawnSafe()
    {
        var def=TestData.LoadGalaxy();
        var eco=TestData.LoadEconomy();
        var old=GalaxyGenerator.Generate(def,eco,42,2);
        Assert.All(old.Systems,s=>Assert.Empty(s.Weather));
        var world=GalaxyGenerator.Generate(def,eco,42);
        var other=GalaxyGenerator.Generate(def,eco,42);
        Assert.Equal(other.Systems.SelectMany(x=>x.Weather),world.Systems.SelectMany(x=>x.Weather));
        Assert.All(world.Systems,sys=>{
            Assert.Contains(sys.Weather,x=>x.Kind=="solar" && x.Center==sys.StarPosition);
            Assert.Contains(sys.Weather,x=>x.Kind=="fog");
            foreach(var z in sys.Weather.Where(x=>x.Kind=="fog"))
            {
                Assert.All(sys.Stations,s=>Assert.True(Vector2.Distance(z.Center,s.Position)>z.Radius+55));
                Assert.All(sys.Gates,g=>Assert.True(Vector2.Distance(z.Center,g.Position)>z.Radius+55));
            }
        });
        Assert.All(world[world.StartSystem].Weather,z=>Assert.True(z.Center.Length()>z.Radius+120));
    }

    [Fact]
    public void FogCutsSensorRangeAndStarDrainsShieldThenHullWithAFloor()
    {
        var sim=Round5Tests.NewSim();
        var sys=sim.CurrentSystem;
        var s=sim.PlayerShip!;
        var normal=Sensors.Range(sim,s);
        s.Teleport(sys.Weather.First(z=>z.Kind=="fog").Center,0);
        Assert.Equal(normal*.45f,Sensors.Range(sim,s),3);
        s.Teleport(sys.StarPosition,0);
        float hp=s.HullHp;
        s.Shield=1;
        Hazards.Step(sim,1);
        Assert.Equal(0,s.Shield);
        Assert.Equal(hp,s.HullHp,2);
        Hazards.Step(sim,2);
        Assert.True(s.HullHp<hp);
        Hazards.Step(sim,10000);
        Assert.Equal(Hazards.RadiationFloor*s.HullMax,s.HullHp,2);
    }
}
