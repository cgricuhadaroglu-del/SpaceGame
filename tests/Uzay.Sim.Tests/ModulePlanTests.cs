using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Xunit;
namespace Uzay.Sim.Tests;

public class ModulePlanTests
{
    static readonly GameCatalog Cat=Round5Tests.Cat;
    static HullDef Hull=>Cat.Hulls["hull_frigate"];
    static PartDef? Lookup(string id)=>Cat.Parts.GetValueOrDefault(id);

    [Fact]
    public void FirstPieceDefinesHullAndRotation()
    {
        var seed=ModulePlan.Seed(Hull,Cat.Parts["bridge"],90)!;
        Assert.Equal(new[]{"#","#"},seed.Hull.Layout);
        Assert.Equal(new PartPlacement("bridge",.5f,1,90),seed.Parts.Single());
        var triangle=ModulePlan.Seed(Hull,Cat.Parts["armor_tri"],270)!;
        Assert.Equal(CellShapes.Char("tri",270),triangle.Hull.Layout[0][0]);
    }
    [Fact]
    public void DetachedPlanBecomesValidAfterJoiningAndIsRebased()
    {
        var parts=new List<PartPlacement>{new("reactor_small",-2,0),new("bridge",1,-.5f),new("engine_small",-3.5f,-.5f)};
        var plan=ModulePlan.Fit(Hull,parts,Lookup)!;
        BuildResult Build(ModulePlan.Layout p)=>ShipBuilder.Build(new Blueprint{Id="test",Hull=Hull.Id,Shape=p.Hull.Layout,Parts=p.Parts},Cat);
        Assert.Contains(Build(plan).Issues,i=>i.Code==BuildIssueCode.BadShape);
        parts.Add(new("corridor",-.5f,-.5f));
        var joined=ModulePlan.Fit(Hull,parts,Lookup)!;
        Assert.True(Build(joined).IsValid);
        Assert.Equal(-2,parts[0].X);
        Assert.Equal(2,joined.Parts[0].X);
        Assert.Equal(8,joined.Hull.Cells);
    }
    [Fact]
    public void RefuseLossyAndOversizeLayouts()
    {
        PartPlacement p=new("engine_small",.5f,.5f);
        Assert.Null(ModulePlan.Fit(Hull,new[]{p,p},Lookup));
        Assert.Null(ModulePlan.Fit(Hull,new[]{p with { X=.2f }},Lookup));
        Assert.Null(ModulePlan.Fit(Hull,new[]{p,p with {X=62.5f}},Lookup));
    }
}
