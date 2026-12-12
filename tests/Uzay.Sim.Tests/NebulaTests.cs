using System.Linq;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

public class NebulaTests
{
    private static readonly GameCatalog Cat = TestData.LoadCatalog();
    private static readonly EconomyDef Eco = TestData.LoadEconomy();

    [Fact]
    public void Generation_IsDeterministic_SomeSystemsHaveNebulae_NotStart()
    {
        var a = GalaxyGenerator.Generate(TestData.LoadGalaxy(), Eco, 42);
        var b = GalaxyGenerator.Generate(TestData.LoadGalaxy(), Eco, 42);
        Assert.Equal(a.Systems.Select(s => s.Nebula), b.Systems.Select(s => s.Nebula));
        int n = a.Systems.Count(s => s.Nebula is not null);
        Assert.InRange(n, 2, a.Systems.Count - 2);
        Assert.Null(a.Systems[a.StartSystem].Nebula);
        Assert.Contains(a.Systems, s => s.Nebula?.Kind == "ion");
        Assert.Contains(a.Systems, s => s.Nebula?.Kind == "dust");
    }

    private static Simulation WithNebula(string kind)
    {
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim.SetupGalaxy(GalaxyGenerator.Generate(TestData.LoadGalaxy(), Eco, 42), Eco);
        sim.PiratesEnabled = false; sim.TrafficEnabled = false; sim.EventsEnabled = false;
        var st = sim.FindStation(Eco.StartStation) ?? sim.Stations[0];
        sim.PlayerShipId = sim.Spawn(ShipBuilder.Build(TestData.LoadBlueprint("patrol_corvette"), Cat).Design!, st.Position).Id;
        sim.Update(1.0 / 60);
        sim.CurrentSystem.Nebula = new Nebula(kind, sim.PlayerShip!.Position, 50);
        return sim;
    }

    [Fact]
    public void Dust_CapsSpeed()
    {
        var sim = WithNebula("dust");
        var p = sim.PlayerShip!;
        p.Velocity = new System.Numerics.Vector2(1000, 0);
        sim.Update(1.0 / 60);
        Assert.Equal(Nebulae.DustSpeed, p.SpeedFactor);
        Assert.True(p.Velocity.Length() <= sim.Flight.MaxSpeed * Nebulae.DustSpeed + 0.01f);
    }

    [Fact]
    public void Ion_StopsShieldRegen_OutsideItRegens()
    {
        var sim = WithNebula("ion");
        var p = sim.PlayerShip!;
        Assert.True(p.ShieldMax > 0);
        p.Shield = 0; p.ShieldRegenTimer = 0;
        for (int i = 0; i < 120; i++) sim.Update(1.0 / 60);
        Assert.Equal(0, p.Shield);
        sim.CurrentSystem.Nebula = sim.CurrentSystem.Nebula! with { Center = p.Position + new System.Numerics.Vector2(500, 0) };
        for (int i = 0; i < 120; i++) sim.Update(1.0 / 60);
        Assert.True(p.Shield > 0);
    }
}
