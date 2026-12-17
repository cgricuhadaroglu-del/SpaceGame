using SpaceNext;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;

namespace Uzay.Sim.Tests;

public class WorkshopReviewTests
{
    static readonly HullDef Hull=new(){Id="bench",Layout=["######","######","######","######"]};
    static PartDef? Def(string id)=>Round5Tests.Cat.Parts.GetValueOrDefault(id);
    static WorkshopBatch.Reflection Inspect(PartPlacement[] parts,PartPlacement[] pick,int mode=1,int available=20)=>
        WorkshopBatch.Reflect(Hull,parts,pick,mode,Def,_=>available,BuildSettings.Default);

    [Fact]
    public void FourWayGroupUsesOneUndoAndLeavesOriginalUntouched()
    {
        PartPlacement[] parts=[new("corridor",.5f,.5f)];
        var view=Inspect(parts,parts,3);
        Assert.Equal(3,view.Added.Count);
        var edit=Assert.IsType<WorkshopBatch.Change>(view.Edit);
        Assert.Equal(4,edit.Parts.Count);
        Assert.Equal(3,edit.Selection.Count);
        Assert.Single(parts);
        var h=new EditHistory<List<PartPlacement>>();
        h.Push(parts.ToList());
        Assert.Equal(parts,h.Undo(edit.Parts)!);
    }

    [Fact]
    public void ExistingPairIsNotChargedAgain()
    {
        PartPlacement[] pair=[new("laser",.5f,1,90),new("laser",.5f,3,270)];
        var view=Inspect(pair,pair,1,0);
        Assert.Empty(view.Added);
        Assert.Empty(view.Blocked);
        Assert.Null(view.Edit);
        Assert.Equal(2,view.Matched.Count);
    }

    [Fact]
    public void WrongOrientationAndLackOfInventoryPreventEntireEdit()
    {
        PartPlacement[] parts=[new("laser",.5f,1,90),new("laser",.5f,3,90),new("corridor",2.5f,.5f)];
        var view=Inspect(parts,[parts[0],parts[2]]);
        Assert.Single(view.Blocked);
        Assert.Single(view.Added);
        Assert.Null(view.Edit);
        var low=Inspect([parts[2]],[parts[2]],3,2);
        Assert.True(low.Short);
        Assert.Null(low.Edit);
        Assert.Equal(3,parts.Length);
    }

    [Fact]
    public void NoNewPartWhenCentredOrSelectionStale()
    {
        PartPlacement[] parts=[new("quarters",3,2)];
        Assert.Empty(Inspect(parts,parts,3).Added);
        Assert.Null(Inspect(parts,[new("corridor",1.5f,.5f)]).Edit);
    }

    [Fact]
    public void TwoReflectionsOfTheSameLocationAreAddedOnce()
    {
        PartPlacement[] parts=[new("corridor",.5f,.5f),new("corridor",.5f,3.5f)];
        var change=Inspect(parts,parts,3,2).Edit!;
        Assert.Equal(4,change.Parts.Count);
        Assert.Equal(4,change.Parts.Select(p=>(p.X,p.Y)).Distinct().Count());
    }
}
