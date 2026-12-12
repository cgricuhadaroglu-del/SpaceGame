using System.Linq;
using Uzay.Sim.Data;
using System.Numerics;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

public class FragmentTests
{
    private static readonly GameCatalog Cat = TestData.LoadCatalog();
    private static readonly EconomyDef Eco = TestData.LoadEconomy();

    private static (Simulation sim, Ship p, Asteroid rock) World()
    {
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        var g = GalaxyGenerator.Generate(TestData.LoadGalaxy(), Eco, 42);
        sim.SetupGalaxy(g, Eco);
        sim.PiratesEnabled = false; sim.TrafficEnabled = false; sim.EventsEnabled = false;
        int sys = g.Systems.First(s => s.Asteroids.Count > 0).Id;
        sim.DebugEnterSystem(sys, Vector2.Zero);
        var rock = sim.Asteroids.First();
        var p = sim.Spawn(ShipBuilder.Build(TestData.LoadBlueprint(Eco.BasicShip), Cat).Design!, rock.Position + new Vector2(rock.Radius + 4, 0));
        sim.PlayerShipId = p.Id;
        p.Angle = MathF.PI; // kayaya dön
        return (sim, p, rock);
    }

    [Fact]
    public void Mining_DropsFragments_ThatCanBePickedUp()
    {
        var (sim, p, rock) = World();
        p.Control.Mine = true; p.Control.TargetAngle = MathF.PI;
        int frames = 0;
        while (sim.FragmentsSpawned == 0 && frames++ < 60 * 120) { p.Velocity = Vector2.Zero; sim.Update(1.0 / 60); }
        Assert.True(sim.FragmentsSpawned > 0, "kazı parça düşürmedi");
        var frag = sim.CurrentSystem.Wrecks.Single(w => w.Fragment);
        Assert.Equal(Mining.FragmentAmount, frag.Total, 3);
        Assert.True(Vector2.Distance(frag.Position, rock.Position) < rock.Radius * 2 + 4);
        // ambarda yer açıp yanına git: toplanır
        p.ClearCargo();
        p.Control.Mine = false;
        p.Teleport(frag.Position, 0); p.Velocity = Vector2.Zero;
        sim.Pickups.Clear();
        sim.Update(1.0 / 60);
        Assert.DoesNotContain(sim.CurrentSystem.Wrecks, w => w.Fragment);
        Assert.Contains(sim.Pickups, x => x.Amount > 0);
    }

    [Fact]
    public void Fragment_Expires_AndSurvivesSave()
    {
        var (sim, p, _) = World();
        p.Control.Mine = true; p.Control.TargetAngle = MathF.PI;
        int frames = 0;
        while (sim.FragmentsSpawned == 0 && frames++ < 60 * 120) { p.Velocity = Vector2.Zero; sim.Update(1.0 / 60); }
        p.Control.Mine = false;
        p.Teleport(p.Position + new Vector2(200, 0), 0); p.Velocity = Vector2.Zero;
        var save = SaveSystem.Capture(sim, "t");
        Assert.Contains(save.Wrecks, w => w.Fragment);
        for (int i = 0; i < (int)(Mining.FragmentLife * 60) + 60; i++) { p.Velocity = Vector2.Zero; sim.Update(1.0 / 60); }
        Assert.DoesNotContain(sim.CurrentSystem.Wrecks, w => w.Fragment);
    }
}
