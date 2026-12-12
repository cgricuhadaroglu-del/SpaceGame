using System.Numerics;
using Uzay.Sim;
using Uzay.Sim.AI;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

public class SalvageTests
{
    private static readonly GameCatalog Cat = TestData.LoadCatalog();
    private static readonly GalaxyDef Def = TestData.LoadGalaxy();
    private static readonly EconomyDef Eco = TestData.LoadEconomy();

    private static (Simulation sim, Ship p) World()
    {
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim.SetupGalaxy(GalaxyGenerator.Generate(Def, Eco, 42), Eco);
        sim.BasicDesign = ShipBuilder.Build(TestData.LoadBlueprint(Eco.BasicShip), Cat).Design;
        sim.PiratesEnabled = false;
        sim.TrafficEnabled = false;
        var p = sim.Spawn(sim.BasicDesign!, sim.Stations[0].Position + new Vector2(60, 0));
        sim.PlayerShipId = p.Id;
        return (sim, p);
    }

    private static void Run(Simulation sim, float seconds)
    {
        for (int i = 0; i < (int)(seconds * 60); i++) sim.Update(1.0 / 60);
    }

    [Fact]
    public void PlayerLoss_LeavesWreck_ThatCanBeRecovered_AndSaves()
    {
        var (sim, p) = World();
        p.AddCargo("crystal", 3);
        var lostAt = p.Position;
        p.Destroyed = true;
        Run(sim, 0.1f);
        var w = Assert.Single(sim.CurrentSystem.Wrecks);
        Assert.True(w.FromPlayer);
        Assert.Equal(3, w.Cargo["crystal"], 2);

        // kayıt enkazı korur
        var save = SaveSystem.Capture(sim, "t");
        var (sim2, _) = World();
        SaveSystem.Restore(sim2, save, Cat);
        Assert.Single(sim2.CurrentSystem.Wrecks);

        Run(sim, Eco.RespawnDelay + 0.5f);
        var np = sim.PlayerShip!;
        Assert.Equal(0, np.CargoOf("crystal"), 2);
        np.Position = lostAt;
        np.Velocity = Vector2.Zero;
        Run(sim, 0.1f);
        Assert.Equal(3, np.CargoOf("crystal"), 2);
        Assert.Empty(sim.CurrentSystem.Wrecks);
    }

    [Fact]
    public void Pickup_RespectsCargoLimit()
    {
        var (sim, p) = World();
        p.AddCargo("iron_ore", p.CargoFree - 2);
        var w = new Wreck { Id = 99, Position = p.Position, Cargo = new() { ["crystal"] = 5 }, Life = 100 };
        sim.CurrentSystem.Wrecks.Add(w);
        Run(sim, 0.05f);
        Assert.Equal(2, p.CargoOf("crystal"), 2);
        Assert.Equal(3, w.Cargo["crystal"], 2);
        Assert.Single(sim.CurrentSystem.Wrecks);
    }

    [Fact]
    public void Pirates_DropLoot_AndLootPlayerWrecks_AndWrecksExpire()
    {
        var (sim, p) = World();
        sim.PirateDesign = ShipBuilder.Build(TestData.LoadBlueprint("pirate_raider"), Cat).Design;
        int drops = 0;
        for (int i = 0; i < 20; i++)
        {
            var pirate = sim.Spawn(sim.PirateDesign!, p.Position + new Vector2(200 + i * 5, 0), 0, 1, AiKind.Pirate);
            if (Salvage.Drop(sim, pirate, false, new System.Random(i)) is not null) drops++;
        }
        Assert.InRange(drops, 10, 20); // çoğu korsan bir şey bırakır

        sim.CurrentSystem.Wrecks.Clear();
        var far = p.Position + new Vector2(300, 0);
        var wreck = new Wreck { Id = 1, Position = far, Cargo = new() { ["food"] = 10 }, Life = 1000, FromPlayer = true };
        sim.CurrentSystem.Wrecks.Add(wreck);
        var looter = sim.Spawn(sim.PirateDesign!, far + new Vector2(2, 0), 0, 1, AiKind.Pirate);
        looter.Control = default;
        Salvage.Step(sim, 4f);
        Assert.True(wreck.Total < 10);

        var loot = new Wreck { Id = 2, Position = far + new Vector2(0, 100), Cargo = new() { ["food"] = 1 }, Life = 1 };
        sim.CurrentSystem.Wrecks.Add(loot);
        Salvage.Step(sim, 1.5f);
        Assert.DoesNotContain(loot, sim.CurrentSystem.Wrecks);
    }
}
