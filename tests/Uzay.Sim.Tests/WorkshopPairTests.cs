using SpaceNext;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;

namespace Uzay.Sim.Tests;

public class WorkshopPairTests
{
    static readonly HullDef Deck=new(){Id="pair",Layout=["######","######","######","######"]};
    static PartDef? Def(string id)=>Round5Tests.Cat.Parts.GetValueOrDefault(id);
    static WorkshopBatch.Change? Spread(PartPlacement[] all,int dir,int axis=1)=>
        WorkshopBatch.TrySpread(Deck,all,[all[0]],axis,dir,Def,BuildSettings.Default);

    [Fact]
    public void MirroredShiftPreservesSelectionAndOppositeSpacing()
    {
        PartPlacement[] start=[new("corridor",1.5f,1.5f),new("laser",4,.5f),new("corridor",1.5f,2.5f)];
        var change=Spread(start,1)!;
        Assert.Equal(2,change.Selection.Count);
        Assert.Equal(.5f,change.Selection[0].Y);
        Assert.Equal(3.5f,change.Selection[1].Y);
        Assert.Same(start[1],change.Parts[1]);
        Assert.Equal(start,Spread(change.Parts.ToArray(),-1)!.Parts);
        Assert.Null(Spread(start,-1));
        Assert.Null(Spread(change.Parts.ToArray(),1));
    }

    [Fact]
    public void OneBlockedBankRejectsTheEntireMove()
    {
        PartPlacement[] p=[new("corridor",1.5f,1.5f),new("corridor",1.5f,2.5f),new("corridor",1.5f,3.5f)];
        Assert.Null(Spread(p,1));
        Assert.Equal(1.5f,p[0].Y);
        Assert.Null(Spread([p[0],p[2]],1));
    }

    [Fact]
    public void ExistingPartnerIsAPlacedObjectEvenAtFractionalCoordinates()
    {
        PartPlacement[] p=[new("laser",2,3.1f,270),new("laser",2,.9f,90),new("corridor",1,1)];
        var pair=WorkshopBatch.Partners(Deck,p,[p[0]],1);
        Assert.Equal(2,pair.Count);
        Assert.Same(p[1],pair[1]);
        var check=WorkshopBatch.Reflect(Deck,p,[p[0]],1,Def,_=>0,BuildSettings.Default);
        Assert.Empty(check.Blocked);
        Assert.Same(p[1],Assert.Single(check.Matched));
        Assert.Empty(WorkshopBatch.Partners(Deck,p,[p[0] with{Y=3.11f}],1));
    }

    [Fact]
    public void FourBanksExpandInOneEditWithOriginalFocus()
    {
        PartPlacement[] p=[new("corridor",1.5f,1.5f),new("corridor",1.5f,2.5f)];
        var check=WorkshopBatch.Reflect(Deck,p,[p[0]],3,Def,_=>2,BuildSettings.Default);
        var edit=WorkshopBatch.KeepPartners(p,[p[0]],check);
        Assert.Equal(check.Edit!.Parts,edit.Parts);
        Assert.Same(p[0],edit.Selection[0]);
        Assert.Equal(4,edit.Selection.Count);
        var spread=Spread(edit.Parts.ToArray(),1,3)!;
        Assert.Equal(4,spread.Parts.Select(m=>(m.X,m.Y)).Distinct().Count());
        Assert.All(spread.Parts,m=>Assert.True(m.X is .5f or 5.5f && m.Y is .5f or 3.5f));
    }
}
