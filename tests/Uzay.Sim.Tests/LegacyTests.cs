using System.Collections.Generic;
using System.Linq;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

public class LegacyTests
{
    private static readonly GameCatalog Cat = TestData.LoadCatalog();
    private static readonly EconomyDef Eco = TestData.LoadEconomy();

    private static Simulation World()
    {
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim.SetupGalaxy(GalaxyGenerator.Generate(TestData.LoadGalaxy(), Eco, 42), Eco);
        sim.PiratesEnabled = false; sim.TrafficEnabled = false; sim.EventsEnabled = false;
        sim.BasicDesign = ShipBuilder.Build(TestData.LoadBlueprint(Eco.BasicShip), Cat).Design!;
        sim.PlayerShipId = sim.Spawn(sim.BasicDesign, sim.Stations[0].Position).Id;
        sim.Update(1.0 / 60);
        return sim;
    }

    [Fact]
    public void Record_KeepsBestScorePerCareer()
    {
        var sim = World();
        sim.CareerId = "a";
        sim.PiratesKilled = 10; // 100 puan
        var d = Legacy.Record(null, sim);
        Assert.Equal(Career.Score(sim), d.Scores["a"], 2);
        sim.PiratesKilled = 2;
        d = Legacy.Record(d, sim);
        Assert.True(d.Scores["a"] >= 100);
        Assert.Single(d.Scores);
    }

    [Fact]
    public void Bonus_FromOtherCareers_Capped_AndApplied()
    {
        Assert.Null(Legacy.BonusFor(null));
        var data = new LegacyData(new Dictionary<string, float> { ["a"] = 300, ["b"] = 5000, ["me"] = 9999 });
        var b = Legacy.BonusFor(data, "me")!;
        Assert.Equal(2, b.Careers);
        Assert.Equal(5000, b.BestScore);
        Assert.Equal(Legacy.MaxCredits, b.Credits);
        Assert.Equal(Legacy.MaxRep, b.Reputation);
        Assert.Equal(Career.Ranks[^1].Key, b.RankKey);
        var small = Legacy.BonusFor(new LegacyData(new() { ["x"] = 250 }))!;
        Assert.Equal(500, small.Credits);
        Assert.Equal(2, small.Reputation);

        var sim = World();
        float cr = sim.Credits;
        var f = Reputation.Republics(sim).First();
        float rep = Reputation.Get(sim, f);
        Legacy.Apply(sim, small);
        Assert.Equal(cr + 500, sim.Credits, 1);
        Assert.Equal(rep + 2, Reputation.Get(sim, f), 2);
        var json = SaveSystem.ToJson(SaveSystem.Capture(sim));
        var sim2 = World();
        SaveSystem.Restore(sim2, SaveSystem.FromJson(json)!, Cat);
        Assert.Equal(small, sim2.Legacy);
    }
}

public class CalendarTests
{
    [Fact]
    public void YearAndDay()
    {
        Assert.Equal(Calendar.StartYear, Calendar.Year(0));
        Assert.Equal(1, Calendar.DayOfYear(0));
        Assert.Equal(Calendar.StartYear + 1, Calendar.Year(Calendar.YearLength));
        Assert.Equal(37, Calendar.DayOfYear(36));
    }

    [Fact]
    public void RushBonus_OnlyUntilBonusDay_NoStrictDeadline()
    {
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        var c = new Contract { Id = "c", FromStation = "a", ToStation = "b", Good = "food", Amount = 5, Reward = 400, Jumps = 2 };
        var s = Calendar.Stamp(sim, c);
        Assert.Equal(3, s.BonusDay);
        Assert.Equal(100, Calendar.RushBonus(sim, s));
        sim.Day = 3;
        Assert.Equal(100, Calendar.RushBonus(sim, s));
        sim.Day = 4;
        Assert.Equal(0, Calendar.RushBonus(sim, s));
        Assert.Equal(0, Calendar.RushBonus(sim, c)); // damgasız
    }
}

public class StationGrowthTests
{
    [Fact]
    public void Levels_FromTrade_SpeedUpProduction_AndSurviveSave()
    {
        Assert.Equal(1, StationGrowth.LevelFor(0));
        Assert.Equal(2, StationGrowth.LevelFor(150));
        Assert.Equal(4, StationGrowth.LevelFor(5000));
        var eco = TestData.LoadEconomy();
        var cat = TestData.LoadCatalog();
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim.SetupGalaxy(GalaxyGenerator.Generate(TestData.LoadGalaxy(), eco, 42), eco);
        sim.BasicDesign = ShipBuilder.Build(TestData.LoadBlueprint(eco.BasicShip), cat).Design!;
        var st = sim.Stations.First(s => s.Market.Count > 0);
        sim.PlayerShipId = sim.Spawn(sim.BasicDesign, st.Position).Id;
        sim.Update(1.0 / 60);
        StationGrowth.OnTrade(sim, st, 520);
        Assert.Equal(3, st.Level);
        Assert.Equal(3, sim.LastStationLevel!.Level);
        Assert.Equal(1.5f, StationGrowth.RateFactor(st), 3);
        Assert.Equal(1200 - 520, StationGrowth.ToNext(sim, st), 1);
        var json = SaveSystem.ToJson(SaveSystem.Capture(sim));
        var sim2 = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim2.SetupGalaxy(GalaxyGenerator.Generate(TestData.LoadGalaxy(), eco, 42), eco);
        sim2.BasicDesign = sim.BasicDesign;
        SaveSystem.Restore(sim2, SaveSystem.FromJson(json)!, cat);
        Assert.Equal(3, sim2.FindStationAnywhere(st.Id)!.Value.Station.Level);
    }

    [Fact]
    public void SellingAtStation_CountsTrade()
    {
        var eco = TestData.LoadEconomy();
        var cat = TestData.LoadCatalog();
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim.SetupGalaxy(GalaxyGenerator.Generate(TestData.LoadGalaxy(), eco, 42), eco);
        sim.PiratesEnabled = false; sim.TrafficEnabled = false; sim.EventsEnabled = false;
        sim.BasicDesign = ShipBuilder.Build(TestData.LoadBlueprint(eco.BasicShip), cat).Design!;
        var st = sim.Stations.First(s => s.Market.Count > 0);
        var p = sim.Spawn(sim.BasicDesign, st.Position);
        sim.PlayerShipId = p.Id;
        sim.Update(1.0 / 60);
        var good = st.Market[0].Good;
        p.AddCargo(good, 5);
        Assert.Equal(TradeResult.Ok, Economy.Sell(sim, p, st, good, 5));
        Assert.Equal(5, StationGrowth.Trade(sim, st.Id), 2);
    }
}

public class PlatformTests
{
    [Fact]
    public void Sync_SendsUnlockedAchievementsAndGrowingStatsOnce()
    {
        var eco = TestData.LoadEconomy();
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim.SetupGalaxy(GalaxyGenerator.Generate(TestData.LoadGalaxy(), eco, 42), eco);
        var np = new Uzay.Sim.Platform.NullPlatform();
        var sync = new Uzay.Sim.Platform.PlatformSync(np);
        sync.Sync(sim);
        Assert.Empty(np.Unlocked);
        sim.Achievements.Add("first_jump");
        Career.Add(sim, "jumps", 3);
        Assert.True(sync.Sync(sim) > 0);
        Assert.Contains("ACH_FIRST_JUMP", np.Unlocked);
        Assert.Equal(3, np.Stats["STAT_JUMPS"]);
        int stores = np.StoreCount;
        Assert.Equal(0, sync.Sync(sim)); // değişiklik yok → gönderim yok
        Assert.Equal(stores, np.StoreCount);
        sim.CareerStats.Clear();
        sync.Sync(sim);
        Assert.Equal(3, np.Stats["STAT_JUMPS"]); // istatistik geri gitmez
    }

    [Fact]
    public void AchievementTable_HasAllWithLocalizedKeys()
    {
        var table = Uzay.Sim.Platform.PlatformSync.AchievementTable().Trim().Split('\n');
        Assert.Equal(Achievements.All.Length + 1, table.Length);
        var names = Achievements.All.Select(Achievements.SteamName).ToList();
        Assert.Equal(names.Count, names.Distinct().Count());
        Assert.All(names, n => Assert.True(n.Length <= 64));
    }
}

public class SpatialGridTests
{
    [Fact]
    public void NearestHostile_MatchesBruteForce_AndFindShipUsesIds()
    {
        var eco = TestData.LoadEconomy();
        var cat = TestData.LoadCatalog();
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim.SetupGalaxy(GalaxyGenerator.Generate(TestData.LoadGalaxy(), eco, 42), eco);
        var d = ShipBuilder.Build(TestData.LoadBlueprint(eco.BasicShip), cat).Design!;
        var rng = new Random(3);
        for (int i = 0; i < 300; i++)
            sim.Spawn(d, new System.Numerics.Vector2((float)rng.NextDouble() * 800 - 400, (float)rng.NextDouble() * 800 - 400), 0, i % 3);
        foreach (var s in sim.Ships.Take(60))
        {
            var brute = sim.Ships.Where(o => o != s && !o.Destroyed && !o.Disabled && o.Faction != s.Faction)
                .Select(o => (o, d2: System.Numerics.Vector2.DistanceSquared(o.Position, s.Position)))
                .Where(x => x.d2 <= 120f * 120f).OrderBy(x => x.d2).Select(x => x.o).FirstOrDefault();
            var got = Uzay.Sim.Combat.CombatModel.FindNearestHostile(s, sim, 120f);
            Assert.Equal(brute is null ? -1f : System.Numerics.Vector2.Distance(brute.Position, s.Position),
                got is null ? -1f : System.Numerics.Vector2.Distance(got.Position, s.Position), 3);
        }
        foreach (var s in sim.Ships) Assert.Same(s, sim.FindShip(s.Id));
        Assert.Null(sim.FindShip(99999));
        // yeni doğan gemi bir sonraki sorguda görünür
        var lone = sim.Spawn(d, new System.Numerics.Vector2(5000, 5000), 0, 0);
        var foe = sim.Spawn(d, new System.Numerics.Vector2(5030, 5000), 0, 1);
        Assert.Same(foe, Uzay.Sim.Combat.CombatModel.FindNearestHostile(lone, sim, 120f));
    }
}
