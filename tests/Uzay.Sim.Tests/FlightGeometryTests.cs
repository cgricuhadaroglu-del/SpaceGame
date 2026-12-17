using SpaceNext;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;

namespace Uzay.Sim.Tests;

public class FlightGeometryTests
{
    [Theory]
    [InlineData("light_scout")]
    [InlineData("pirate_raider")]
    [InlineData("heavy_hauler")]
    public void CachedMountsAgreeWithFullTraversalAndPreserveOrder(string key)
    {
        var design=ShipBuilder.Build(TestData.LoadBlueprint(key),TestData.LoadCatalog()).Design!;
        var map=FlightGeometry.For(design);
        var indices=Enumerable.Range(0, design.Parts.Count);
        Assert.Equal(indices.Where(i=>design.Parts[i].Def.Category==PartCategory.Engine), map.Engines);
        Assert.Equal(indices.Where(i=>{
            var part=design.Parts[i].Def;
            return part.Category==PartCategory.Reactor && part.Width==part.Height;
        }),map.Cores);
        Assert.Equal(indices.Where(i=>{
            var part=design.Parts[i].Def;
            return part.Category==PartCategory.Engine ||
                   part.Id is "reactor_small" or "fabricator" or "refinery" or "shield_generator" or "cargo_bay";
        }),map.Machines);
        Assert.Equal(design.Parts.Max(p=>Math.Max(p.Def.Width,p.Def.Height)),map.LongMount);
        Assert.Same(map,FlightGeometry.For(design));
        var replacement=new ShipDesign(design.Blueprint,design.Hull,design.Parts,design.Stats);
        Assert.NotSame(map,FlightGeometry.For(replacement));
    }

    [Theory]
    [InlineData(-21, 50, true)]
    [InlineData(-20, 50, false)]
    [InlineData(50, -20, false)]
    [InlineData(50, -21, true)]
    [InlineData(120, 50, false)]
    [InlineData(121, 50, true)]
    [InlineData(50, 120, false)]
    [InlineData(50, 121, true)]
    public void EdgeContactKeepsWholeExtent(float x,float y,bool hidden) =>
        Assert.Equal(hidden,FlightGeometry.Outside(0,0,100,100,x,y,20));

    [Fact]
    public void InvalidProjectionFallsBackToDrawing()
    {
        Assert.False(FlightGeometry.Outside(0,0,0,10,20,50,1));
        Assert.False(FlightGeometry.Outside(0,0,10,10,float.NaN,20,2));
        Assert.False(FlightGeometry.Outside(0,0,10,10,30,20,float.PositiveInfinity));
        Assert.False(FlightGeometry.Outside(0,0,10,10,30,20,-1));
    }

    [Theory]
    [InlineData(1f)]
    [InlineData(1.72f)]
    [InlineData(2.58f)]
    public void TrailingCornerOfLargestSlugSurvivesAllAngles(float scale)
    {
        float reach=FlightGeometry.RoundReach(scale);
        for(int angle=0;angle<360;angle++)
        {
            float radians=angle*MathF.PI/180f;
            float x=65*scale*(.89f*MathF.Cos(radians)+.5f*MathF.Sin(radians));
            Assert.False(FlightGeometry.Outside(0,0,100,100,-MathF.Abs(x),50,reach));
        }
        Assert.True(FlightGeometry.Outside(0,0,100,100,-reach-1,50,reach));
    }

    [Fact]
    public void DetailChangesOnlyWhenTheCameraLeavesTheDeadBand()
    {
        Assert.True(FlightGeometry.SmallFittings(false,.6f,70));
        Assert.False(FlightGeometry.SmallFittings(false,.65f,74));
        Assert.True(FlightGeometry.SmallFittings(true,.65f,74));
        Assert.False(FlightGeometry.SmallFittings(true,.71f,50));
        Assert.False(FlightGeometry.SmallFittings(true,.5f,81));
        Assert.False(FlightGeometry.SmallFittings(true,0,12));
    }
}
