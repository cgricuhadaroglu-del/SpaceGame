using System.Numerics;
using SpaceNext;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;

namespace Uzay.Sim.Tests;

public class ProductionCycleTests
{
    [Fact]
    public void BeltAndPalletUseTheSamePitchAndStopWhileDiesAreClosed()
    {
        float last = 0;
        for (int n = 0; n <= 100; n++)
        {
            var pose = new ProductionCycle(n/100f,"electronics");
            Assert.InRange(pose.PalletY,Math.Max(22,last),106);
            Assert.InRange(pose.Stroke,0,1);
            if (pose.Stroke > 0)
            {
                Assert.Equal(64,pose.PalletY);
                Assert.Equal(42,pose.Infeed);
                Assert.Equal(0,pose.Outfeed);
            }
            if (pose.Outfeed > 0) Assert.Equal(1,pose.Pressed);
            last = pose.PalletY;
        }
        Assert.Equal(106,last);
    }

    [Theory]
    [InlineData("electronics")]
    [InlineData("alloy")]
    public void WrongOrMissingShipmentsCannotDriveTheProductionLine(string output)
    {
        var file = Path.Combine(TestData.DataDir,"..","..","tests","Uzay.Sim.Tests","Fixtures","fleet-contract.json");
        var bp = GameCatalog.Parse<Blueprint[]>(File.ReadAllText(file)).Single(b=>b.Id=="deck_cinder");
        var sim = Round5Tests.NewSim(false);
        var ship = sim.Spawn(ShipBuilder.Build(bp, Round5Tests.Cat).Design!,Vector2.Zero);
        sim.PlayerShipId = ship.Id;
        var recipe = Manufacturing.Recipes.Single(r=>r.Output==output);
        foreach (var (good,count) in recipe.Inputs) ship.AddCargo(good,count);
        Assert.Equal(Manufacturing.Status.Ready,Manufacturing.Check(ship,recipe,out int room));
        var work = sim.Mech;
        Assert.True(Manufacturing.Enqueue(work,recipe));
        work.WorkSeconds = Manufacturing.Duration(recipe)*.5f;
        ProductionCycle Read() => ProductionCycle.Sample(sim,ship,room);

        Assert.Equal(default,Read());
        work.WorkDelivered.AddRange(Manufacturing.Loads(work,ship,recipe,room));
        var current = work.WorkDelivered[0];
        foreach (var stale in new[]
        {
            current with { Revision = current.Revision+1 }, current with { ShipId = current.ShipId+1 },
            current with { Room = room+1 }, current with { Count = current.Count-.5f }
        })
        {
            work.WorkDelivered[0] = stale;
            Assert.Equal(default,Read());
        }
        work.WorkDelivered[0] = current;
        Assert.Equal(new ProductionCycle(.5f,output),Read());
        Assert.Equal(Read(),Read());
        foreach (var (good,count) in recipe.Inputs) Assert.Equal(count,ship.CargoOf(good));
        ship.PartHp[room] = 0;
        Assert.Equal(default,Read());
        ship.PartHp[room] = ship.Design.Parts[room].Def.Hp;
        Manufacturing.Cancel(work,0);
        Assert.Equal(default,Read());
    }
}
