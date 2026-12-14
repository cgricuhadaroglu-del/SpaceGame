using System;
using System.Linq;
using System.Numerics;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

public class EspionageTests
{
    private static readonly GameCatalog Cat = TestData.LoadCatalog();
    private static readonly EconomyDef Eco = TestData.LoadEconomy();

    private static (Simulation sim, Station st) World()
    {
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim.SetupGalaxy(GalaxyGenerator.Generate(TestData.LoadGalaxy(), Eco, 42), Eco);
        sim.PiratesEnabled = false; sim.TrafficEnabled = false; sim.EventsEnabled = false;
        sim.BasicDesign = ShipBuilder.Build(TestData.LoadBlueprint(Eco.BasicShip), Cat).Design!;
        var st = sim.FindStation(Eco.StartStation) ?? sim.Stations[0];
        sim.PlayerShipId = sim.Spawn(sim.BasicDesign, st.Position + new Vector2(st.Def.Radius * 0.9f, 0)).Id;
        sim.Update(1.0 / 60);
        return (sim, st);
    }

    [Fact]
    public void Send_CostsCredits_MaxTwo_NotAgainstHost()
    {
        var (sim, st) = World();
        var targets = Espionage.Targets(sim).ToList();
        Assert.NotEmpty(targets);
        Assert.DoesNotContain(Reputation.RepublicOf(sim, sim.CurrentSystem), targets);
        sim.Credits = 5000;
        Assert.Equal(TradeResult.Ok, Espionage.Send(sim, sim.PlayerShip!, st, targets[0], SpyKind.Info));
        Assert.Equal(5000 - Espionage.InfoCost, sim.Credits, 1);
        Assert.Equal(TradeResult.Ok, Espionage.Send(sim, sim.PlayerShip!, st, targets[0], SpyKind.Sabotage));
        Assert.Equal(TradeResult.NoSpace, Espionage.Send(sim, sim.PlayerShip!, st, targets[0], SpyKind.Info));
        Assert.Equal(TradeResult.NoMarket, Espionage.Send(sim, sim.PlayerShip!, st, Reputation.RepublicOf(sim, sim.CurrentSystem)!, SpyKind.Info));
    }

    [Fact]
    public void Info_RevealsSystemsAndPrices_OrCaughtDropsRep()
    {
        var (sim, _) = World();
        string target = Espionage.Targets(sim).First();
        int caught = 0, ok = 0;
        for (int seed = 0; seed < 40; seed++)
        {
            float rep = Reputation.Get(sim, target);
            var r = Espionage.Resolve(sim, new SpyMission(target, SpyKind.Info, 0, seed));
            if (r.Caught) { caught++; Assert.Equal(rep - Espionage.CaughtRep, Reputation.Get(sim, target), 2); }
            else
            {
                ok++;
                Assert.True(r.Systems > 0);
                Assert.All(sim.Galaxy.Systems.Where(s => s.Owner == target), s => Assert.True(s.Known));
                Assert.Contains(sim.Prices.Values, q => sim.Galaxy[q.System].Owner == target);
            }
        }
        Assert.True(caught > 0 && ok > caught);
    }

    [Fact]
    public void Sabotage_CrashesOneStock()
    {
        var (sim, _) = World();
        string target = Espionage.Targets(sim).First();
        for (int seed = 0; seed < 20; seed++)
        {
            var before = sim.Galaxy.Systems.Where(s => s.Owner == target).SelectMany(s => s.Stations).SelectMany(st => st.Market).Sum(m => m.Stock);
            var r = Espionage.Resolve(sim, new SpyMission(target, SpyKind.Sabotage, 0, seed));
            if (r.Caught) continue;
            Assert.NotNull(r.Good);
            var after = sim.Galaxy.Systems.Where(s => s.Owner == target).SelectMany(s => s.Stations).SelectMany(st => st.Market).Sum(m => m.Stock);
            Assert.True(after < before);
            return;
        }
        Assert.Fail("hiç başarılı sabotaj yok");
    }

    [Fact]
    public void TechTheft_GivesResearchPoints_CaughtCostsDoubleRep()
    {
        var (sim, _) = World();
        string target = Espionage.Targets(sim).First();
        int caught = 0, ok = 0;
        for (int seed = 0; seed < 40; seed++)
        {
            float rep = Reputation.Get(sim, target), pts = Research.Earned(sim);
            var r = Espionage.Resolve(sim, new SpyMission(target, SpyKind.Tech, 0, seed));
            if (r.Caught) { caught++; Assert.Equal(MathF.Max(-100, rep - 2 * Espionage.CaughtRep), Reputation.Get(sim, target), 2); }
            else { ok++; Assert.True(r.Systems > 0); Assert.Equal(pts + r.Systems, Research.Earned(sim), 1); }
        }
        Assert.True(caught > 0 && ok > 0);
        Assert.Equal(1, Research.Era(sim)); // çağ atlatmaz
    }

    [Fact]
    public void Mission_FinishesAfterADay_AndSurvivesSave()
    {
        var (sim, st) = World();
        sim.Credits = 5000;
        string target = Espionage.Targets(sim).First();
        Espionage.Send(sim, sim.PlayerShip!, st, target, SpyKind.Info);
        var json = SaveSystem.ToJson(SaveSystem.Capture(sim));
        var (sim2, _) = World();
        SaveSystem.Restore(sim2, SaveSystem.FromJson(json)!, Cat);
        Assert.Single(sim2.Spies);
        Espionage.Step(sim2, Crew.DaySeconds - 1);
        Assert.Null(sim2.LastSpy);
        Espionage.Step(sim2, 2);
        Assert.Empty(sim2.Spies);
        Assert.NotNull(sim2.LastSpy);
    }
}
