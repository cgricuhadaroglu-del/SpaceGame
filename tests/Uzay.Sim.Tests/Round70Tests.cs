using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Xunit;

namespace Uzay.Sim.Tests;

/// <summary>v0.70: omurga kuralı (ince boyun), ırk gemilerinin boyun ölçüsü, saçmalı silahın hasar/sn gösterimi.</summary>
public class Round70Tests
{
    private static readonly GameCatalog Cat = TestData.LoadCatalog();
    private static ShipDesign Design(string id) => ShipBuilder.Build(TestData.LoadBlueprint(id), Cat).Design!;

    [Fact]
    public void RaceShips_HaveNoFatalNeck()
    {
        foreach (var race in new[] { "kehribar", "mavi", "korsan", "orun", "kul", "orgu" })
            foreach (var role in new[] { "hauler", "corvette", "frigate", "cruiser", "battleship", "dreadnought" })
            {
                var c = DesignCells.For(Design(race + "_" + role));
                Assert.True(c.NeckLoss <= 0.45f, $"{race}_{role}: 1-3 kare kopunca gövdenin %{c.NeckLoss * 100:0} kadarı köprüden ayrılıyor");
            }
    }

    [Fact]
    public void Keel_ReinforcesCellsWhoseLossSplitsTheShip()
    {
        // iki blok, arada iki kare eninde boyun: boyun kareleri güçlenir, blok içi kareler sıradan kalır
        var c = DesignCells.For(Design("kul_corvette"));
        Assert.True(c.NeckLoss >= HullDamage.KeelLoss);
        Assert.Contains(c.Keel, k => k > 1.5f);
        Assert.All(c.Keel, k => Assert.InRange(k, 1f, HullDamage.KeelMax));
        var thick = DesignCells.For(Design("heavy_cruiser"));
        Assert.All(thick.Keel, k => Assert.Equal(1f, k));
    }

    [Fact]
    public void Dps_CountsPellets()
    {
        var d = Design("kul_corvette"); // kul_dust: 5 saçma
        float sum = 0;
        foreach (var p in d.Parts) if (p.Def.IsGun) sum += p.Def.Damage * System.Math.Max(1, p.Def.Pellets) * p.Def.SustainedRate;
        Assert.Equal(sum, d.Stats.Dps, 1);
        Assert.Contains(d.Parts, p => p.Def.Pellets > 1);
    }
}

/// <summary>v0.70: tayfa kapıdan yürür (kapı yerleri simülasyonda).</summary>
public class DoorPathTests
{
    private static readonly GameCatalog Cat = TestData.LoadCatalog();

    [Fact]
    public void CrewPath_CrossesRoomWallsOnlyAtDoors()
    {
        int checkedPaths = 0, wallCrossings = 0; string msg = "";
        foreach (var id in new[] { "kehribar_frigate", "mavi_cruiser", "heavy_cruiser", "orun_battleship", "korsan_cruiser" })
        {
            var d = ShipBuilder.Build(TestData.LoadBlueprint(id), Cat).Design!;
            var map = Uzay.Sim.World.Doors.For(d);
            Assert.NotEmpty(map.Sites);
            // her odanın en az bir kapısı var
            for (int i = 0; i < d.Parts.Count; i++)
                if (map.Room[i]) Assert.Contains(map.Sites, s => s.Pa == i || s.Pb == i);
            var rooms = Enumerable.Range(0, d.Parts.Count).Where(i => map.Room[i]).ToList();
            for (int a = 0; a < rooms.Count; a++)
                for (int b = a + 1; b < rooms.Count; b += 3)
                {
                    var from = d.Parts[rooms[a]].CellCenter; var to = d.Parts[rooms[b]].CellCenter;
                    var path = Uzay.Sim.World.Logistics.Path(d, from, to, doors: true);
                    path.Insert(0, from);
                    checkedPaths++;
                    for (int k = 1; k < path.Count; k++)
                    {
                        int ax = (int)path[k - 1].X, ay = (int)path[k - 1].Y, bx = (int)path[k].X, by = (int)path[k].Y;
                        if (System.Math.Abs(ax - bx) + System.Math.Abs(ay - by) != 1) continue;
                        if (map.Wall(ax, ay, bx, by)) { wallCrossings++; msg += $"{id}: {d.Parts[rooms[a]].Def.Id}->{d.Parts[rooms[b]].Def.Id} duvar ({ax},{ay})-({bx},{by}) sahipler {map.Owner[ax, ay]}/{map.Owner[bx, by]}; "; }
                    }
                }
        }
        Assert.True(checkedPaths > 50);
        Assert.True(wallCrossings == 0, msg);
    }

    [Fact]
    public void PlainPath_IsUnchanged_ForSupplyRules()
    {
        // ikmal ve müdahale hesapları eski (kapısız) yolu kullanır: denge değişmedi
        var d = ShipBuilder.Build(TestData.LoadBlueprint("heavy_cruiser"), Cat).Design!;
        var a = d.Parts[0].CellCenter; var b = d.Parts[^1].CellCenter;
        Assert.True(Uzay.Sim.World.Logistics.Path(d, a, b).Count <= Uzay.Sim.World.Logistics.Path(d, a, b, doors: true).Count + 0);
    }
}
