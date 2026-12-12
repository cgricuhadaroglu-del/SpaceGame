using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

public class AmmoTests
{
    private static readonly GameCatalog Cat = TestData.LoadCatalog();
    private static ShipDesign D(string id) => ShipBuilder.Build(TestData.LoadBlueprint(id), Cat).Design!;

    private static (Simulation sim, Ship p, Station st) World()
    {
        var eco = TestData.LoadEconomy();
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim.SetupGalaxy(GalaxyGenerator.Generate(TestData.LoadGalaxy(), eco, 42), eco);
        sim.PiratesEnabled = false; sim.TrafficEnabled = false;
        var st = sim.Stations[0];
        var p = sim.Spawn(D("heavy_hauler"), st.Position);
        sim.PlayerShipId = p.Id;
        sim.Credits = 5000;
        return (sim, p, st);
    }

    [Fact]
    public void KineticGuns_UseAmmo_EnergyDoesNot_ResupplyAtStation()
    {
        var (sim, p, st) = World();
        Assert.Equal(160, p.AmmoMax); // 2 top × 80
        p.Teleport(st.Position + new Vector2(300, 0), 0);
        p.Control.Fire = true;
        for (int i = 0; i < 120; i++) { p.Control.Fire = true; sim.Update(1.0 / 60); }
        Assert.True(p.Ammo < p.AmmoMax);
        p.Ammo = 0;
        int shots = 0;
        for (int i = 0; i < 120; i++) { p.Control.Fire = true; sim.Update(1.0 / 60); shots += sim.Events.Count(e => e.Kind == Uzay.Sim.Combat.CombatEventKind.Fired && e.ShipId == p.Id); }
        Assert.Equal(0, shots); // mermi yok, top ateşlemez

        p.Teleport(st.Position, 0); p.Velocity = Vector2.Zero; p.Control = default;
        float c0 = sim.Credits;
        Assert.Equal(TradeResult.Ok, Resupply.Apply(sim, p, st));
        Assert.Equal(p.AmmoMax, p.Ammo);
        Assert.Equal(c0 - 160 * Resupply.PricePerRound, sim.Credits, 1);

        // NPC mermi harcamaz
        var pirate = sim.Spawn(D("pirate_raider"), st.Position + new Vector2(500, 0), 0, 1, AiKind.Pirate);
        Assert.False(pirate.UsesAmmo);

        // kayıt
        p.Ammo = 7;
        var save = SaveSystem.Capture(sim, "t");
        var (sim2, _, _) = World();
        SaveSystem.Restore(sim2, save, Cat);
        Assert.Equal(7, sim2.PlayerShip!.Ammo);
    }
}
