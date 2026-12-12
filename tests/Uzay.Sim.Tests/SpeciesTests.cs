using System.Numerics;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

public class SpeciesTests
{
    private static readonly GameCatalog Cat = TestData.LoadCatalog();
    private static readonly EconomyDef Eco = TestData.LoadEconomy();

    [Theory]
    [InlineData(42)]
    [InlineData(9)]
    public void RareZone_HasAlienOutpost_AndVoidShards_FarFromStart(int seed)
    {
        var g = GalaxyGenerator.Generate(TestData.LoadGalaxy(), Eco, seed);
        var rare = Assert.Single(g.Systems.Where(s => s.RareZone));
        Assert.NotEqual(g.StartSystem, rare.Id);
        Assert.NotEqual(FactionKind.Pirate, g.Faction(rare.Owner).Kind);
        Assert.Contains(rare.Stations, s => s.Def.Kind == "alien" && s.Entry(Species.RareGood) is not null);
        Assert.Contains(rare.Asteroids, a => a.Good == Species.RareGood);
        Assert.DoesNotContain(g.Systems.Where(s => !s.RareZone).SelectMany(s => s.Asteroids), a => a.Good == Species.RareGood);
        var ids = g.Systems.SelectMany(s => s.Asteroids).Select(a => a.Id).ToList();
        Assert.Equal(ids.Count, ids.Distinct().Count());
        Assert.Equal(2, TestData.LoadGalaxy().Species.Count);
    }

    [Fact]
    public void Signal_Then_Contact_Then_Ash_EachOnce_AndSaved()
    {
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim.SetupGalaxy(GalaxyGenerator.Generate(TestData.LoadGalaxy(), Eco, 42), Eco);
        sim.PiratesEnabled = false; sim.TrafficEnabled = false; sim.EventsEnabled = false;
        var p = sim.Spawn(ShipBuilder.Build(TestData.LoadBlueprint(Eco.BasicShip), Cat).Design!, Vector2.Zero);
        sim.PlayerShipId = p.Id;
        var rare = Species.RareSystem(sim)!;
        int nb = sim.Galaxy.Neighbors(rare.Id).First();
        sim.DebugEnterSystem(nb, Vector2.Zero);
        Assert.Equal("signal", sim.NewEvent?.Id);
        sim.NewEvent = null;
        sim.DebugEnterSystem(rare.Id, Vector2.Zero);
        Assert.Equal("contact", sim.NewEvent?.Id);
        Assert.True(Codex.IsUnlocked(sim, "species:orun"));
        sim.NewEvent = null;
        sim.DebugEnterSystem(nb, Vector2.Zero);
        sim.DebugEnterSystem(rare.Id, Vector2.Zero);
        Assert.Null(sim.NewEvent); // bir kez
        float m = sim.Morale;
        p.AddCargo(Species.RareGood, 1);
        sim.Update(1.0 / 60);
        Assert.Equal("ash", sim.EventLog[^1].Id);
        Assert.True(sim.Morale < m);
        var save = SaveSystem.Capture(sim, "t");
        var sim2 = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim2.SetupGalaxy(GalaxyGenerator.Generate(TestData.LoadGalaxy(), Eco, 42), Eco);
        SaveSystem.Restore(sim2, save, Cat);
        Assert.True(sim2.ContactMade && sim2.SignalHeard && sim2.AshSeen);
        Assert.Null(sim2.NewEvent);
    }
}
