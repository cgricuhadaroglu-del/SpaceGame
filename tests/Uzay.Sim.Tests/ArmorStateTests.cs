using System.Numerics;
using SpaceNext;
using Uzay.Sim.Combat;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;

namespace Uzay.Sim.Tests;

public class ArmorStateTests
{
    private static readonly ShipDesign Model=ShipBuilder.Build(TestData.LoadBlueprint("heavy_hauler"),TestData.LoadCatalog()).Design!;
    private static Ship Spawn()
    {
        var sim=new Simulation(TestData.LoadFlight(),TestData.LoadCombat());
        return sim.Spawn(Model,Vector2.Zero,0,faction:1);
    }

    [Theory]
    [InlineData(0,0)]
    [InlineData(35,3)]
    [InlineData(36,2)]
    [InlineData(70,2)]
    [InlineData(71,1)]
    [InlineData(96,0)]
    [InlineData(100,0)]
    public void ClassifiesPlateByRemainingStrength(int hp,int expected) =>
        Assert.Equal(expected,ArmorState.Stage(hp,100));

    [Fact]
    public void VisibleBandsRefreshBeforeHalfHealthAndResetOnRepair()
    {
        var s=Spawn();
        Assert.Equal(0UL,ArmorState.Stamp(s));
        Assert.Null(s.Cells);
        var cells=HullDamage.Ensure(s);
        int k=Array.IndexOf(cells.D.Core,true);
        Assert.True(k>=0);
        var stamps=new HashSet<ulong>{0};
        for(int j=1;j<=3;j++)
        {
            cells.Hp[k]=cells.MaxOf(k)*new[]{0,.83f,.6f,.21f}[j];
            Assert.Equal(j,ArmorState.Cell(cells,k));
            ulong hash=ArmorState.Stamp(s);
            Assert.True(stamps.Add(hash));
            cells.Hp[k]*=.99f;
            Assert.Equal(hash,ArmorState.Stamp(s));
        }
        s.RepairAll();
        Assert.Equal(0UL,ArmorState.Stamp(s));
        Assert.Null(s.Cells);
    }

    [Fact]
    public void ModuleScarStaysOnAnAttachedTileAndVanishesWithTheMount()
    {
        var ship=Spawn();
        var cells=HullDamage.Ensure(ship);
        int i=Array.FindIndex(cells.D.PartCells,group=>group.Length>1);
        int[] tiles=cells.D.PartCells[i];
        int k=tiles[^1];
        ship.PartHp[i]*=.5f;
        cells.Hp[k]*=.8f;
        Assert.Equal(2,ArmorState.Part(ship,i));
        Assert.Equal(k,ArmorState.Site(ship,i));
        Assert.False(ArmorState.Broken(cells,i));
        cells.Hp[k]=0;
        cells.Recount();
        Assert.True(ArmorState.Broken(cells,i));
        Assert.NotEqual(k,ArmorState.Site(ship,i));
        foreach(int id in tiles)cells.Hp[id]=0;
        cells.Recount();
        Assert.Equal(-1,ArmorState.Site(ship,i));
    }

    [Fact]
    public void LatchesRequireTwoLiveSquarePlates()
    {
        string[] shape=["##a","#."];
        Assert.True(ArmorState.Coupled(shape,null,0,0,false));
        Assert.True(ArmorState.Coupled(shape,null,0,0,true));
        Assert.False(ArmorState.Coupled(shape,null,1,0,false));
        Assert.False(ArmorState.Coupled(shape,null,1,0,true));
        Assert.False(ArmorState.Coupled(shape,null,2,0,true));
        Assert.False(ArmorState.Coupled(shape,null,0,1,true));
        var ship=Spawn();
        var cells=HullDamage.Ensure(ship);
        var rows=ship.Design.Hull.Layout;
        int y=Array.FindIndex(rows,r=>r.Contains("##"));
        int x=rows[y].IndexOf("##",StringComparison.Ordinal);
        Assert.True(ArmorState.Coupled(rows,cells,x,y,false));
        cells.Hp[y*cells.D.W+x+1]=0;
        cells.Recount();
        Assert.False(ArmorState.Coupled(rows,cells,x,y,false));
        ship.RepairAll();
        Assert.True(ArmorState.Coupled(rows,ship.Cells,x,y,false));
    }
}
