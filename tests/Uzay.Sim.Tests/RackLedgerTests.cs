using SpaceNext;
using Uzay.Sim.World;

namespace Uzay.Sim.Tests;

public class RackLedgerTests
{
    [Fact]
    public void StagingTransfersExactlyOneCompleteLoad()
    {
        float[] counts = [1, 2, 3, 1.75f, 4.25f, .5f];
        var shell = RackLedger.Read(counts, 1, 1, 4, true);
        var cell = RackLedger.Read(counts, 1, 2, 5, true);
        var rocket = RackLedger.Read(counts, 1, 3, 4, true);
        Assert.Equal(0, shell.SlotInMotion);
        Assert.Equal(3, cell.SlotInMotion);
        Assert.Equal(-1, rocket.SlotInMotion);
        Assert.Equal(0, cell.Fill(3));
        Assert.Equal(.25f, cell.Fill(4));
        Assert.Equal(.5f, rocket.Fill(0));
        Assert.Equal(.75f, shell.Fill(1));
        Assert.Equal(4.25f, counts[4]);
        Assert.Equal(1, RackLedger.Read(counts, 1, 2, 5, false).Fill(3));
    }

    [Fact]
    public void FreightDoesNotBorrowAdjacentShells()
    {
        float[] counts = [1, 0, 0, 4, 3, 2];
        var freight = RackLedger.Read(counts, 0, 4, 4, true);
        Assert.Equal(0, freight.Quantity);
        Assert.Equal(-1, freight.SlotInMotion);
        Assert.Equal(4, RackLedger.Read(null, 0, 1, 4, false).Quantity);
        Assert.Equal(0, RackLedger.Read(counts, 2, 1, 4, false).Quantity);
    }

    [Fact]
    public void CassetteFitsEverySourceInTheCatalog()
    {
        var defs = Round5Tests.Cat.Parts.Values.Where(RoomStores.IsSource);
        Assert.NotEmpty(defs);
        foreach (var def in defs)
        {
            float unit = Math.Min(1, Math.Min(def.Width,def.Height)*.5f);
            foreach (int kind in new[] {1,2,3})
            {
                int capacity = RoomStores.Limit(def,kind);
                for (int i=0; i<capacity; i++)
                {
                    var (x,y,pitch) = RackLedger.Seat(capacity,i);
                    Assert.True((31 + Math.Abs(x) + pitch*.5f)*unit <= 32*def.Width, def.Id);
                    Assert.True((y + pitch + 2)*unit <= 32*def.Height, def.Id);
                }
            }
        }
    }
}
