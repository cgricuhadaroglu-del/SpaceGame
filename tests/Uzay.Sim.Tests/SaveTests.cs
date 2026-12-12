using System.Numerics;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;

namespace Uzay.Sim.Tests;

public class SaveTests
{
    private static readonly GameCatalog Cat = TestData.LoadCatalog();

    private static Simulation NewWorld()
    {
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        var eco = TestData.LoadEconomy();
        sim.SetupWorld(eco);
        sim.BasicDesign = ShipBuilder.Build(TestData.LoadBlueprint(eco.BasicShip), Cat).Design;
        var p = sim.Spawn(sim.BasicDesign!, sim.FindStation(eco.StartStation)!.Position);
        sim.PlayerShipId = p.Id;
        return sim;
    }

    [Fact]
    public void RoundTrip_KeepsProgress()
    {
        var sim = NewWorld();
        var p = sim.PlayerShip!;
        sim.Credits = 1234;
        sim.Inventory["cargo_bay"] = 2;
        p.AddCargo("crystal", 4.5f);
        p.Teleport(new Vector2(50, 20), 1.0f);
        p.HullHp = 30;
        sim.Stations[0].Market[0].Stock = 3;
        sim.Asteroids[5].Amount = 1;
        // bir parçayı kopar
        p.DestroyPart(0);

        string json = SaveSystem.ToJson(SaveSystem.Capture(sim, "test"));

        var sim2 = NewWorld();
        SaveSystem.Restore(sim2, SaveSystem.FromJson(json), Cat);
        var q = sim2.PlayerShip!;
        Assert.Single(sim2.Ships);
        Assert.Equal(1234, sim2.Credits);
        Assert.Equal(2, sim2.Inventory["cargo_bay"]);
        Assert.Equal(4.5f, q.CargoOf("crystal"), 3);
        Assert.Equal(new Vector2(50, 20), q.Position);
        Assert.Equal(30, q.HullHp, 3);
        Assert.Equal(0, q.PartHp[0]);
        Assert.Equal(p.CurrentStats.Mass, q.CurrentStats.Mass, 3);
        Assert.Equal(3, sim2.Stations[0].Market[0].Stock, 3);
        Assert.Equal(1, sim2.Asteroids[5].Amount, 3);
        Assert.Equal(sim.Asteroids[6].Amount, sim2.Asteroids[6].Amount, 3);
    }

    [Fact]
    public void UserDesign_IsEmbeddedInSave()
    {
        var sim = NewWorld();
        var bp = TestData.LoadBlueprint("heavy_hauler") with { Id = "user_benim", NameKey = "Benim gemim" };
        sim.ReplacePlayerShip(ShipBuilder.Build(bp, Cat).Design!);
        var json = SaveSystem.ToJson(SaveSystem.Capture(sim));

        var sim2 = NewWorld();
        SaveSystem.Restore(sim2, SaveSystem.FromJson(json), Cat);
        Assert.Equal("user_benim", sim2.PlayerShip!.Design.Blueprint.Id);
        Assert.Equal("hull_hauler", sim2.PlayerShip.Design.Hull.Id);
    }

    [Fact]
    public void BrokenDesign_FallsBackToBasicShip()
    {
        var sim = NewWorld();
        var save = SaveSystem.Capture(sim);
        save = save with { Player = save.Player! with { Blueprint = save.Player.Blueprint with { Hull = "no_such_hull" } } };
        var sim2 = NewWorld();
        SaveSystem.Restore(sim2, save, Cat);
        Assert.NotNull(sim2.PlayerShip);
        Assert.Equal(sim2.BasicDesign, sim2.PlayerShip!.Design);
    }

    [Fact]
    public void NewerVersion_IsRejected_AndGarbageThrowsSaveException()
    {
        var save = SaveSystem.Capture(NewWorld()) with { Version = SimInfo.SaveFormatVersion + 1 };
        Assert.Throws<SaveException>(() => SaveSystem.Restore(NewWorld(), save, Cat));
        Assert.Throws<SaveException>(() => SaveSystem.FromJson("{ bozuk"));
    }
}
