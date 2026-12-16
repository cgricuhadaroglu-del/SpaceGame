using System.Numerics;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;
namespace Uzay.Sim.Tests;

public class CrewOrdersTests
{
    static (Simulation,Ship,int[]) Setup()
    {
        var sim=Round5Tests.NewSim();
        sim.Remove(sim.PlayerShip!);
        var bp=new Blueprint {Id="orders",Hull="hull_frigate",Parts=new(){
            new("reactor_small",2,3),new("bridge",8,3.5f),new("laser",8,2.5f),new("laser",6,2.5f)}};
        var s=sim.Spawn(ShipBuilder.Build(bp,Round5Tests.Cat).Design!,new Vector2(7000,7000));
        sim.PlayerShipId=s.Id;
        sim.Update(1.0/60);
        foreach(var m in sim.Mech.Roster) Roster.SetOrders(sim,m.Id,new(0,0,0));
        int[] guns=Enumerable.Range(0,s.Design.Parts.Count).Where(i=>s.Design.Parts[i].Def.Id=="laser").ToArray();
        Assert.Equal(2,guns.Length);
        return (sim,s,guns);
    }

    [Fact]
    public void PreferredModuleAndCancellation()
    {
        var (sim,s,guns)=Setup();
        int id=sim.Mech.Roster[0].Id;
        var order=new CrewOrders(3,1,0).Assign(s.Design.Parts[guns[1]]);
        Roster.SetOrders(sim,id,order);
        Assert.Equal(order,sim.Mech.Clone().Roster[0].Orders);
        var c=Logistics.State(s);
        c.Buffer[guns[0]]=0; c.Buffer[guns[1]]=1;
        sim.Update(1.0/60);
        var a=s.Agents!.Single(x=>x.Member==id);
        Assert.Equal(guns[1],a.Part);
        Assert.Equal(1,c.Incoming![guns[1]]);
        Roster.SetRole(sim,id,CrewRole.Engineer);
        Assert.Equal(0,c.Incoming[guns[1]]);
        Assert.Null(a.Path);
        Assert.Null(sim.Mech.Roster[0].Orders);
    }

    [Fact]
    public void NoEnergyFromDestroyedSource()
    {
        var (sim,s,guns)=Setup();
        var c=Logistics.State(s);
        c.Buffer[guns[0]]=0;
        Roster.SetOrders(sim,sim.Mech.Roster[0].Id,new(3,0,0));
        sim.Update(1.0/60);
        int source=s.Agents!.First(a=>a.Task==1).Source;
        s.PartHp[source]=0;
        CampTests.Run(sim,5);
        Assert.Equal(0,c.Buffer[guns[0]]);
        Assert.Equal(0,c.Incoming![guns[0]]);
    }

    [Fact]
    public void StandWatchUntilDeliveryNeededThenReturn()
    {
        var (sim,s,guns)=Setup();
        int id=sim.Mech.Roster[0].Id;
        var c=Logistics.State(s);
        Roster.SetOrders(sim,id,new CrewOrders(3,0,2).Assign(s.Design.Parts[guns[0]]));
        CampTests.Run(sim,5);
        var a=s.Agents!.Single(x=>x.Member==id);
        for (int i=0;i<60;i++)
        {
            sim.Update(1.0/60);
            Assert.Equal(4,a.Task);
        }
        c.Buffer[guns[0]]=0;
        CampTests.Run(sim,1);
        Assert.True(a.Task is 1 or 2 || s.Deliveries>0);
        CampTests.Run(sim,30);
        Assert.True(s.Deliveries>0);
        Assert.Equal(4,a.Task);
        Assert.Equal(guns[0],a.Part);
    }
}
