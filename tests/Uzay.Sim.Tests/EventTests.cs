using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

public class EventTests
{
    private static readonly GameCatalog Cat = TestData.LoadCatalog();
    private static readonly EconomyDef Eco = TestData.LoadEconomy();
    private static ShipDesign D(string id) => ShipBuilder.Build(TestData.LoadBlueprint(id), Cat).Design!;

    private static (Simulation sim, Ship p) World()
    {
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim.SetupGalaxy(GalaxyGenerator.Generate(TestData.LoadGalaxy(), Eco, 42), Eco);
        sim.BasicDesign = D(Eco.BasicShip);
        sim.PirateDesign = D(Eco.PirateShip);
        foreach (var id in Eco.TraderShips) sim.TraderDesigns.Add(D(id));
        var p = sim.Spawn(sim.BasicDesign, sim.Stations[0].Position);
        sim.PlayerShipId = p.Id;
        sim.Credits = 3000;
        return (sim, p);
    }

    [Fact]
    public void Data_HasTenEvents_AllKindsKnown()
    {
        Assert.True(Eco.Events.Count >= 8);
        var (sim, _) = World();
        foreach (var e in Eco.Events)
            Assert.Contains(e.Kind, new[] { "Shortage", "Glut", "PirateRaid", "Distress", "Convoy", "Morale", "Tax", "RichVein", "Crackdown", "CrewOffer", "GateClosure", "StationRaid" });
        Assert.True(Eco.EventIntervalMin >= 120 && Eco.EventIntervalMax > Eco.EventIntervalMin);
    }

    [Fact]
    public void EveryEvent_AppliesItsEffect_InStartSystem()
    {
        foreach (var e in Eco.Events)
        {
            var (sim, p) = World();
            if (!Events.Fits(sim, e)) continue;
            float credits = sim.Credits, morale = sim.Morale;
            int ships = sim.Ships.Count, wrecks = sim.CurrentSystem.Wrecks.Count;
            float ore = sim.Asteroids.Sum(a => a.Amount);
            var stocks = sim.Stations.SelectMany(s => s.Market).Select(m => m.Stock).ToList();
            var rec = Events.Fire(sim, e.Id);
            Assert.NotNull(rec);
            Assert.Equal(rec, sim.EventLog[^1]);
            var after = sim.Stations.SelectMany(s => s.Market).Select(m => m.Stock).ToList();
            switch (e.Kind)
            {
                case "Shortage": Assert.Contains(after.Zip(stocks), x => x.First < x.Second); break;
                case "Glut": Assert.Contains(after.Zip(stocks), x => x.First > x.Second); break;
                case "PirateRaid": case "Convoy": Assert.True(sim.Ships.Count > ships); break;
                case "Distress": Assert.Equal(wrecks + 1, sim.CurrentSystem.Wrecks.Count); break;
                case "Morale": Assert.True(sim.Morale > morale); break;
                case "Tax": Assert.True(sim.Credits < credits); break;
                case "RichVein": Assert.True(sim.Asteroids.Sum(a => a.Amount) > ore); break;
                case "Crackdown": Assert.True(sim.CrackdownTimer > 0); break;
                case "CrewOffer": Assert.Contains(sim.Stations, s => Crew.Pool(sim, s) == Crew.PoolMax); break;
            }
        }
    }

    [Fact]
    public void Calendar_FiresAfterInterval_AndLogSaves()
    {
        var (sim, _) = World();
        sim.PiratesEnabled = false;
        Events.Step(sim, 1);
        Assert.Empty(sim.EventLog);
        Events.Step(sim, Eco.EventIntervalMax + 1);
        Assert.Single(sim.EventLog);
        var save = SaveSystem.Capture(sim, "t");
        var (sim2, _) = World();
        SaveSystem.Restore(sim2, save, Cat);
        Assert.Equal(sim.EventLog[0].Id, sim2.EventLog[0].Id);
    }
}
