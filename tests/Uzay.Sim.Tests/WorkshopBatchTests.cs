using SpaceNext;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;

namespace Uzay.Sim.Tests;

public class WorkshopBatchTests
{
    static readonly HullDef Deck=new(){Id="sample",Layout=["######","######","######","######"]};
    static PartDef? Get(string id)=>Round5Tests.Cat.Parts.GetValueOrDefault(id);
    static WorkshopBatch.Change? Move(PartPlacement[] all,PartPlacement[] pick,int dx,int dy,bool swap=false)=>
        WorkshopBatch.TryMove(Deck,all,pick,dx,dy,swap,Get,BuildSettings.Default);

    [Fact]
    public void SelectMatchesUsesIdOrCategory()
    {
        PartPlacement[] parts=[new("laser",1,.5f),new("cannon",3,.5f),new("laser",5,.5f),new("corridor",1.5f,2.5f)];
        Assert.Equal(2,WorkshopBatch.Match(parts,parts[0],false,Get).Count);
        Assert.Equal(3,WorkshopBatch.Match(parts,parts[0],true,Get).Count);
    }

    [Fact]
    public void AtomicShiftPreservesOrderRotationAndSource()
    {
        PartPlacement[] old=[new("corridor",.5f,.5f),new("cannon",4,2.5f,180),new("corridor",1.5f,.5f)];
        var edit=Move(old,[old[0],old[2]],1,0)!;
        Assert.Equal(.5f,old[0].X);
        Assert.Equal(1.5f,edit.Parts[0].X);
        Assert.Same(old[1],edit.Parts[1]);
        Assert.Equal(2.5f,edit.Parts[2].X);
        Assert.Equal(2,edit.Selection.Count);
        Assert.Equal(edit.Parts[2],edit.Selection[1]);
    }

    [Fact]
    public void OccupiedAndOffHullNeverPartiallyApply()
    {
        PartPlacement[] old=[new("corridor",.5f,.5f),new("corridor",1.5f,.5f),new("corridor",2.5f,.5f)];
        Assert.Null(Move(old,[old[0],old[1]],1,0));
        Assert.Null(Move(old,old,-1,0));
        Assert.Equal(.5f,old[0].X);
    }

    [Fact]
    public void SwapRespectsRotatedFootprintsAndFocus()
    {
        PartPlacement[] old=[new("laser",.5f,1,90),new("cannon",1.5f,1,270),new("quarters",3,1)];
        var edit=Move(old,[old[0]],1,0,true)!;
        Assert.Equal(old[0] with{X=1.5f},edit.Selection.Single());
        Assert.Equal(old[1] with{X=.5f},edit.Parts[1]);
        Assert.Null(Move(old,[old[1]],1,0,true));
        Assert.Null(Move(old,[old[0],old[1]],1,0,true));
    }
}
