using Uzay.Game;
using Xunit;

namespace Uzay.Sim.Tests;

public class SkyCoverageTests
{
    [Theory]
    [InlineData(0,0,1)]
    [InlineData(127,127,1)]
    [InlineData(63,64,4)]
    [InlineData(32,95,4)]
    [InlineData(57,80,2)]
    [InlineData(55,80,1)]
    public void SingleTexelKeepsItsFilterFootprint(int x,int y,int expected)
    {
        var rgba = new byte[128*128*4];
        rgba[(x+y*128)*4+3] = 1;
        var cells = SkyCoverage.Read(rgba,128)!;
        Assert.Equal(expected,cells.Length);
        for(int j=Math.Max(0,y-8);j<=Math.Min(127,y+8);j++)
        for(int i=Math.Max(0,x-8);i<=Math.Min(127,x+8);i++)
            Assert.Single(cells,c=>c.X==i/32*32 && c.Y==j/32*32);
    }

    [Fact]
    public void UnknownEmptyOrDenseTexturesKeepOriginalDraw()
    {
        Assert.Null(SkyCoverage.Read(new byte[128],128));
        var input = new byte[128*128*4];
        Assert.Null(SkyCoverage.Read(input,128));
        Array.Fill(input,(byte)255);
        Assert.Null(SkyCoverage.Read(input,128));
    }
}
