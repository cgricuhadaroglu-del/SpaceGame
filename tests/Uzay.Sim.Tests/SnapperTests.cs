using System.Numerics;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;

namespace Uzay.Sim.Tests;

public class SnapperTests
{
    private static readonly GameCatalog Cat = TestData.LoadCatalog();
    private static readonly HullDef Hauler = Cat.Hulls["hull_hauler"];
    private static PartDef P(string id) => Cat.Parts[id];

    [Fact]
    public void SnapsFlushToNeighbour_AndAligns()
    {
        var bridge = new PlacedPart(P("bridge"), 5f, 3.5f, 0, 2, 1); // x 4..6, y 3..4
        var r = PlacementSnapper.Snap(Hauler, new[] { bridge }, P("armor_plate"), 0, new Vector2(6.7f, 3.6f));
        Assert.True(r.Snapped);
        Assert.Equal(6.5f, r.Center.X, 3);   // sağ yüze yaslandı
        Assert.Equal(3.5f, r.Center.Y, 3);   // hizalandı
        Assert.NotNull(r.Socket);
        Assert.Equal(6f, r.Socket!.Value.X, 3);
    }

    [Fact]
    public void SlidesAlongEdge_WhenNoAlignmentNearby()
    {
        var cargo = new PlacedPart(P("cargo_bay"), 5f, 4f, 0, 2, 2); // x 4..6, y 3..5
        var r = PlacementSnapper.Snap(Hauler, new[] { cargo }, P("armor_plate"), 0, new Vector2(6.6f, 4.0f));
        Assert.True(r.Snapped);
        Assert.Equal(6.5f, r.Center.X, 3);
        Assert.Equal(4.0f, r.Center.Y, 3); // kenar boyunca serbest
    }

    [Fact]
    public void FarFromParts_SnapsWeaklyToGrid()
    {
        var r = PlacementSnapper.Snap(Hauler, Array.Empty<PlacedPart>(), P("armor_plate"), 0, new Vector2(2.6f, 2.45f));
        Assert.True(r.Snapped);
        Assert.Equal(new Vector2(2.5f, 2.5f), r.Center);
        Assert.Null(r.Socket);
    }

    [Fact]
    public void FreePosition_IsKept_WhenNothingIsClose()
    {
        var desired = new Vector2(2.2f, 2.8f); // kenarlar 1.7 / 2.3: ızgara çizgisine 0.3 uzak
        var r = PlacementSnapper.Snap(Hauler, Array.Empty<PlacedPart>(), P("armor_plate"), 0, desired);
        Assert.False(r.Snapped);
        Assert.Equal(desired, r.Center);
    }

    [Fact]
    public void OverhangingPart_IsHittable()
    {
        var bp = TestData.LoadBlueprint("heavy_hauler");
        bp = bp with { Parts = bp.Parts.Where(p => !(p.Part == "armor_plate" && p.X == 8.5f && p.Y == 3.5f)).Append(new PartPlacement("armor_plate", 8.8f, 3.5f)).ToList() };
        var r = ShipBuilder.Build(bp, Cat);
        Assert.True(r.IsValid, string.Join(", ", r.Issues));
        var d = r.Design!;
        // gövde dışındaki x=9.2 noktası parçaya ait
        Assert.True(d.TryHit(d.CellToLocal(new Vector2(9.2f, 3.5f)), out int part));
        Assert.Equal("armor_plate", d.Parts[part].Def.Id);
    }
}
