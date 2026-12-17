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

    [Fact]
    public void CategoryMoveKeepsFirstPickedModuleWhenNarrowing()
    {
        PartPlacement[] parts=[new("laser",1,.5f),new("cannon",3,.5f),new("laser",5,.5f)];
        var group=WorkshopBatch.Match(parts,parts[1],true,Get);
        var edit=Move(parts,group.ToArray(),0,1)!;
        Assert.Equal("cannon",edit.Selection[0].Part);
        var only=Assert.Single(WorkshopBatch.Match(edit.Parts,edit.Selection[0],false,Get));
        Assert.Equal(parts[1] with {Y=1.5f},only);
    }

    [Fact]
    public void FourTurnsDoNotWalkEvenWidthGroupAcrossDeck()
    {
        PartPlacement[] original=[new("corridor",1.5f,1.5f),new("corridor",2.5f,1.5f)];
        var turn=new WorkshopBatch.Turn();
        var parts=original.ToList();
        var history=new EditHistory<List<PartPlacement>>();
        for(int n=0;n<4;n++)
        {
            var preview=turn.Preview(parts,1);
            var edit=WorkshopBatch.TryTurn(Deck,parts,parts,preview,Get,BuildSettings.Default)!;
            Assert.Equal(preview,edit.Parts);
            history.Push(parts);
            parts=edit.Parts;
        }
        Assert.Equal(original,parts);
        var previous=history.Undo(parts)!;
        Assert.Equal(270,previous[0].Rot);
        Assert.Equal(original,history.Redo(previous)!);
    }

    [Fact]
    public void TurnCannotLandOnIdenticalUnselectedPart()
    {
        PartPlacement[] parts=[new("corridor",1.5f,1.5f),new("corridor",2.5f,1.5f),
                               new("corridor",2.5f,.5f,90)];
        var pick=parts[..2];
        var preview=new WorkshopBatch.Turn().Preview(pick,1);
        Assert.Equal(parts[2],preview[0]);
        Assert.Null(WorkshopBatch.TryTurn(Deck,parts,pick,preview,Get,BuildSettings.Default));
        Assert.Equal(pick,parts[..2]);
    }

    [Fact]
    public void FlipIsReversibleAndDoesNotReorderUnselectedEquipment()
    {
        PartPlacement[] parts=[new("corridor",1.5f,.5f),new("laser",5,1.5f),new("corridor",1.5f,1.5f,90)];
        PartPlacement[] pick=[parts[2],parts[0]];
        var turn=new WorkshopBatch.Turn();
        var preview=turn.Preview(pick,0);
        var flip=WorkshopBatch.TryTurn(Deck,parts,pick,preview,Get,BuildSettings.Default)!;
        Assert.Same(parts[1],flip.Parts[1]);
        Assert.Equal(270,flip.Selection[0].Rot);
        Assert.Equal(preview,flip.Selection);
        Assert.Equal(pick,turn.Preview(flip.Selection,0));
    }
}
