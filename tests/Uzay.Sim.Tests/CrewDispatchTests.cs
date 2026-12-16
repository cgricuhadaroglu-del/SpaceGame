using System.Numerics;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

public class CrewDispatchTests
{
    static (Simulation sim, Ship ship, int shield) Setup()
    {
        var sim=Round5Tests.NewSim();
        sim.Remove(sim.PlayerShip!);
        var bp=new Blueprint { Id="dispatch", Hull="hull_frigate", Parts=new(){
            new("reactor_small",2,3),new("reactor_small",4,3),new("bridge",8,3.5f),
            new("shield_generator",6,3),new("quarters",4,1)} };
        var s=sim.Spawn(ShipBuilder.Build(bp,Round5Tests.Cat).Design!,new Vector2(7000,7000));
        sim.PlayerShipId=s.Id;
        sim.Update(1.0/60);
        foreach(var m in sim.Mech.Roster) Roster.SetOrders(sim,m.Id,new(0,0,0));
        return (sim,s,Enumerable.Range(0,s.Design.Parts.Count).Single(i=>CrewDispatch.Shield(s.Design.Parts[i].Def)));
    }

    [Fact]
    public void BatteryOnlyRechargesAfterArrival()
    {
        var (sim,s,shield)=Setup();
        var c=Logistics.State(s);
        c.Buffer[shield]=0;
        s.Shield=0;
        CampTests.Run(sim,1);
        Assert.Equal(0,s.Shield);
        int id=sim.Mech.Roster[0].Id;
        Roster.SetOrders(sim,id,new CrewOrders(3,0,0).Assign(s.Design.Parts[shield]));
        var a=s.Agents!.Single(x=>x.Member==id);
        for(int i=0;i<300 && a.Task!=2;i++) sim.Update(1.0/60);
        Assert.Equal(2,a.Carry);
        Assert.Equal(shield,a.Part);
        Assert.Equal(0,s.Shield);
        CampTests.Run(sim,4);
        Assert.True(s.Deliveries>0 && s.Shield>0);
    }

    [Fact]
    public void RespectSourceAndRecoverFromDestruction()
    {
        var (sim,s,shield)=Setup();
        var parts=s.Design.Parts;
        int nearest=CrewDispatch.FindSource(s.Design,shield,s);
        int other=Enumerable.Range(0,parts.Count).Single(i=>i!=nearest && parts[i].Def.Category==PartCategory.Reactor);
        var order=new CrewOrders(3,0,0).Assign(parts[shield]).From(parts[other]);
        int id=sim.Mech.Roster[0].Id;
        Roster.SetOrders(sim,id,order);
        Logistics.State(s).Buffer[shield]=0;
        sim.Update(1.0/60);
        Assert.Equal(other,s.Agents!.Single(a=>a.Member==id).Source);
        s.PartHp[other]=0;
        Assert.Equal(-1,order.ResolveDepot(s));
        Assert.Equal(nearest,CrewDispatch.FindSource(s.Design,shield,s,other));
    }

    [Fact]
    public void CopyOnlyWithinSharedCabin()
    {
        var (sim,s,shield)=Setup();
        var groups=sim.Mech.Roster.GroupBy(m=>CrewDispatch.Cabin(s,m.Id)).OrderByDescending(g=>g.Count()).ToList();
        Assert.True(groups.Count>=2);
        var lead=groups.First().First();
        var order=new CrewOrders(3,2,0).Assign(s.Design.Parts[shield]);
        Roster.SetOrders(sim,lead.Id,order);
        Assert.Equal(groups[0].Count()-1,CrewDispatch.ApplyCabin(sim,lead.Id));
        Assert.All(groups[0],m=>Assert.Equal(order,m.Orders));
        Assert.All(groups[1],m=>Assert.Equal(0,m.Orders!.Supply));
    }

    [Fact]
    public void HistoryCountsTrackBranches()
    {
        var history=new EditHistory<int>();
        history.Push(1);
        history.Push(2);
        Assert.Equal(2,history.Undo(3));
        Assert.Equal((1,1),(history.UndoCount,history.RedoCount));
        history.Push(4);
        Assert.Equal((2,0),(history.UndoCount,history.RedoCount));
    }

    [Theory]
    [InlineData("light_scout")]
    [InlineData("heavy_cruiser")]
    public void SupplyPathsStayOnTheDeck(string blueprint)
    {
        var d=ShipBuilder.Build(TestData.LoadBlueprint(blueprint),Round5Tests.Cat).Design!;
        int count=0;
        for(int i=0;i<d.Parts.Count;i++)
        {
            int j=CrewDispatch.FindSource(d,i);
            if(j<0)continue;
            var path=Logistics.Path(d,d.Parts[j].CellCenter,d.Parts[i].CellCenter,true);
            Assert.All(path,p=>Assert.True(d.Hull.IsCell((int)p.X,(int)p.Y)));
            count++;
        }
        Assert.True(count>0);
    }
}
