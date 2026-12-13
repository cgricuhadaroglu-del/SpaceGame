using System.Linq;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

public class RescueTests
{
    private static readonly GameCatalog Cat = TestData.LoadCatalog();
    private static readonly EconomyDef Eco = TestData.LoadEconomy();

    private static Simulation World()
    {
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim.SetupGalaxy(GalaxyGenerator.Generate(TestData.LoadGalaxy(), Eco, 42), Eco);
        sim.PiratesEnabled = false; sim.TrafficEnabled = false; sim.EventsEnabled = false;
        sim.BasicDesign = ShipBuilder.Build(TestData.LoadBlueprint(Eco.BasicShip), Cat).Design!;
        var st = sim.FindStation(Eco.StartStation) ?? sim.Stations[0];
        sim.PlayerShipId = sim.Spawn(sim.BasicDesign, st.Position + new System.Numerics.Vector2(60, 0)).Id;
        sim.CrewTotal = 8;
        sim.Update(1.0 / 60);
        return sim;
    }

    private static void Kill(Simulation sim)
    {
        var p = sim.PlayerShip!;
        Combat.CombatModel.ApplyHit(sim, p, p.Position, -1, 1e6f, DamageType.Kinetic);
        for (int i = 0; i < (int)((sim.Economy.RespawnDelay + 0.5f) * 60); i++) sim.Update(1.0 / 60);
    }

    [Fact]
    public void Loss_StrandsSomeOfficersAndCrew_InBeacon()
    {
        var sim = World();
        sim.Officers.AddRange(new[] { new Officer("A", OfficerRole.Pilot, 1, 0), new Officer("B", OfficerRole.Gunner, 2, 1), new Officer("C", OfficerRole.Engineer, 3, 2) });
        Kill(sim);
        var b = Assert.Single(sim.Beacons);
        Assert.Equal(3, b.Officers.Count + sim.Officers.Count);
        Assert.Equal(1, b.Crew); // 8'in dörtte biri = 2 kayıp, yarısı kapsülde
        Assert.NotNull(sim.PlayerShip);
    }

    [Fact]
    public void FlyingSlowlyToBeacon_RecoversEveryone_FilledRolePaysThanks()
    {
        var sim = World();
        var p = sim.PlayerShip!;
        sim.Beacons.Add(new RescueBeacon(sim.CurrentSystem.Id, p.Position.X + 100, p.Position.Y, new() { new Officer("A", OfficerRole.Pilot, 2, 0), new Officer("B", OfficerRole.Gunner, 1, 1) }, 3));
        sim.Officers.Add(new Officer("Z", OfficerRole.Gunner, 1, 4));
        int crew = sim.CrewTotal; float cr = sim.Credits;
        sim.Update(1.0 / 60);
        Assert.Single(sim.Beacons); // uzakta
        p.Teleport(new System.Numerics.Vector2(p.Position.X + 100, p.Position.Y), 0);
        p.Velocity = System.Numerics.Vector2.Zero;
        sim.Update(1.0 / 60);
        Assert.Empty(sim.Beacons);
        Assert.Contains(sim.Officers, o => o.Name == "A");
        Assert.Equal("Z", Officers.Get(sim, OfficerRole.Gunner)!.Name);
        Assert.Equal(crew + 3, sim.CrewTotal);
        Assert.Equal(cr + Rescue.ThanksPerLevel, sim.Credits, 1);
        Assert.NotNull(sim.LastRescue);
    }

    [Fact]
    public void Beacon_SurvivesSaveLoad()
    {
        var sim = World();
        sim.Beacons.Add(new RescueBeacon(3, 10, 20, new() { new Officer("A", OfficerRole.Pilot, 2, 0) }, 2));
        var json = SaveSystem.ToJson(SaveSystem.Capture(sim));
        var sim2 = World();
        SaveSystem.Restore(sim2, SaveSystem.FromJson(json), Cat);
        var b = Assert.Single(sim2.Beacons);
        Assert.Equal(20, b.Y);
        Assert.Equal("A", b.Officers[0].Name);
    }

    [Fact]
    public void EnteringBeaconSystem_SpawnsPirateGuardsOnce()
    {
        var sim = World();
        var p = sim.PlayerShip!;
        var home = sim.CurrentSystem;
        var gate = home.Gates.First(g => !GateClosure.Blocks(sim, g));
        var target = sim.Galaxy[gate.ToSystem];
        sim.PirateDesign = ShipBuilder.Build(TestData.LoadBlueprint("pirate_raider"), Cat).Design!;
        sim.Beacons.Add(new RescueBeacon(target.Id, 50, 50, new() { new Officer("A", OfficerRole.Pilot, 1, 0) }, 2));
        sim.PiratesEnabled = true;
        p.Teleport(gate.Position, 0); p.Velocity = System.Numerics.Vector2.Zero;
        Assert.True(sim.Jump(gate));
        int guards = sim.Ships.Count(s => s.Ai == Uzay.Sim.AI.AiKind.Pirate);
        Assert.Equal(Rescue.GuardCount(sim, target), guards);
        Assert.True(sim.Beacons[0].Guarded);
        Assert.Equal(guards, sim.BeaconAmbush);
        Assert.All(sim.Ships.Where(s => s.Ai == Uzay.Sim.AI.AiKind.Pirate), s => Assert.True(System.Numerics.Vector2.Distance(s.Position, new(50, 50)) < 30));
        // geri dön ve yeniden gir: yeni bekçi yok
        var back = target.GateTo(home.Id)!;
        p.Teleport(back.Position, 0); p.Velocity = System.Numerics.Vector2.Zero;
        Assert.True(sim.Jump(back));
        sim.BeaconAmbush = 0;
        var again = home.GateTo(target.Id)!;
        p.Teleport(again.Position, 0); p.Velocity = System.Numerics.Vector2.Zero;
        Assert.True(sim.Jump(again));
        Assert.Equal(0, sim.BeaconAmbush);
    }
}
