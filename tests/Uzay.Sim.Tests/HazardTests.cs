using System.Linq;
using System.Numerics;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

public class HazardTests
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
        sim.PlayerShipId = sim.Spawn(sim.BasicDesign, st.Position + new Vector2(60, 0)).Id;
        sim.Update(1.0 / 60);
        return sim;
    }

    private static void Run(Simulation sim, float seconds) { for (int i = 0; i < (int)(seconds * 60); i++) sim.Update(1.0 / 60); }

    [Fact]
    public void Placement_IsDeterministic_ClearOfStationsAndGates_NotInStart()
    {
        var a = GalaxyGenerator.Generate(TestData.LoadGalaxy(), Eco, 9);
        var b = GalaxyGenerator.Generate(TestData.LoadGalaxy(), Eco, 9);
        Assert.Equal(a.Systems.Select(s => s.Hazard), b.Systems.Select(s => s.Hazard));
        Assert.Null(a.Systems[a.StartSystem].Hazard);
        Assert.Contains(a.Systems, s => s.Hazard is not null);
        foreach (var s in a.Systems.Where(s => s.Hazard is not null))
        {
            var h = s.Hazard!;
            Assert.All(s.Stations, st => Assert.True(Vector2.Distance(st.Position, h.Center) > h.Radius));
            Assert.All(s.Gates, g => Assert.True(Vector2.Distance(g.Position, h.Center) > h.Radius));
        }
    }

    [Fact]
    public void Radiation_WearsHull_ButNotBelowFloor()
    {
        var sim = World();
        var p = sim.PlayerShip!;
        sim.CurrentSystem.Hazard = new Hazard("radiation", p.Position, 30);
        float hp = p.HullHp;
        p.Shield = 0;
        Run(sim, 5);
        Assert.True(p.HullHp < hp);
        Run(sim, 120);
        Assert.Equal(p.HullMax * Hazards.RadiationFloor, p.HullHp, 2);
        Assert.False(p.Destroyed);
    }

    [Fact]
    public void Storm_PushesShips()
    {
        var sim = World();
        var p = sim.PlayerShip!;
        sim.CurrentSystem.Hazard = new Hazard("storm", p.Position, 60);
        var start = p.Position;
        Run(sim, 2);
        Assert.True(Vector2.Distance(start, p.Position) > 3f);
        sim.CurrentSystem.Hazard = null;
    }
}
