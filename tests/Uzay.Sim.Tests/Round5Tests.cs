using System.Numerics;
using Uzay.Sim;
using Uzay.Sim.AI;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

/// <summary>5. tur (görev 73-92) için küçük testler.</summary>
public class Round5Tests
{
    internal static readonly Uzay.Sim.Data.GameCatalog Cat = TestData.LoadCatalog();
    internal static ShipDesign D(string id) => ShipBuilder.Build(TestData.LoadBlueprint(id), Cat).Design!;

    internal static Simulation NewSim(bool player = true)
    {
        var eco = TestData.LoadEconomy();
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim.SetupGalaxy(GalaxyGenerator.Generate(TestData.LoadGalaxy(), eco, 42), eco);
        sim.PiratesEnabled = false; sim.TrafficEnabled = false; sim.EventsEnabled = false;
        sim.BasicDesign = D(eco.BasicShip);
        sim.PirateDesign = D(eco.PirateShip);
        foreach (var id in eco.TraderShips) sim.TraderDesigns.Add(D(id));
        if (player)
        {
            var st = sim.Stations.First();
            sim.PlayerShipId = sim.Spawn(sim.BasicDesign, st.Position + new Vector2(30, 0)).Id;
        }
        sim.Update(1.0 / 60);
        return sim;
    }

    [Fact]
    public void OrunTraders_InRareZone()
    {
        var sim = NewSim();
        var rare = sim.Galaxy.Systems.First(s => s.RareZone);
        sim.DebugEnterSystem(rare.Id, Vector2.Zero);
        var t = sim.SpawnTrader(midRoute: true);
        if (t is not null) Assert.Equal(Species.OrunStyle, t.Style);
        var normal = sim.Galaxy.Systems.First(s => !s.RareZone && s.Stations.Count > 1);
        sim.DebugEnterSystem(normal.Id, Vector2.Zero);
        var t2 = sim.SpawnTrader(midRoute: true);
        if (t2 is not null) Assert.NotEqual(Species.OrunStyle, t2.Style);
    }
}
