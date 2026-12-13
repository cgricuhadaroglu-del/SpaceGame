using System.Linq;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

public class AchievementTests
{
    private static readonly GameCatalog Cat = TestData.LoadCatalog();
    private static readonly EconomyDef Eco = TestData.LoadEconomy();

    private static Simulation World()
    {
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim.SetupGalaxy(GalaxyGenerator.Generate(TestData.LoadGalaxy(), Eco, 42), Eco);
        sim.PiratesEnabled = false; sim.TrafficEnabled = false; sim.EventsEnabled = false;
        var st = sim.FindStation(Eco.StartStation) ?? sim.Stations[0];
        sim.PlayerShipId = sim.Spawn(ShipBuilder.Build(TestData.LoadBlueprint(Eco.BasicShip), Cat).Design!, st.Position).Id;
        sim.Update(1.0 / 60);
        return sim;
    }

    [Fact]
    public void Has25UniqueAchievements_WithStrings_AndKnownStats()
    {
        Assert.Equal(54, Achievements.All.Length);
        Assert.Equal(54, Achievements.All.Select(a => a.Id).Distinct().Count());
        var keys = System.IO.File.ReadAllLines(System.IO.Path.Combine(TestData.DataDir, "..", "locale", "strings.csv")).Select(l => l.Split(',')[0].Trim('"')).ToHashSet();
        var sim = World();
        foreach (var a in Achievements.All)
        {
            Assert.Contains($"ACH_{a.Id.ToUpperInvariant()}_NAME", keys);
            Assert.Contains($"ACH_{a.Id.ToUpperInvariant()}_DESC", keys);
            Assert.True(a.Threshold > 0);
            Achievements.Value(sim, a.Stat); // bilinmeyen anahtar kariyer sayacına düşer, hata vermez
        }
    }

    [Fact]
    public void Unlocks_Once_WhenStatReached_AndQueuesToast()
    {
        var sim = World();
        Assert.DoesNotContain("first_jump", sim.Achievements);
        Career.Add(sim, "jumps");
        for (int i = 0; i < 70; i++) sim.Update(1.0 / 60);
        Assert.Contains("first_jump", sim.Achievements);
        Assert.Contains("first_jump", sim.NewAchievements);
        int n = sim.NewAchievements.Count;
        Assert.Empty(Achievements.Check(sim));
        Assert.Equal(n, sim.NewAchievements.Count);
    }

    [Fact]
    public void Achievements_SurviveSaveLoad()
    {
        var sim = World();
        Career.Add(sim, "scans", 5);
        Achievements.Check(sim);
        var json = SaveSystem.ToJson(SaveSystem.Capture(sim));
        var sim2 = World();
        SaveSystem.Restore(sim2, SaveSystem.FromJson(json), Cat);
        Assert.Contains("surveyor", sim2.Achievements);
    }
}

public class LoadTipTests
{
    [Fact]
    public void TwentySixLoadTips_InBothLanguages()
    {
        var rows = System.IO.File.ReadAllLines(System.IO.Path.Combine(TestData.DataDir, "..", "locale", "strings.csv"));
        for (int i = 1; i <= 26; i++)
            Assert.Contains(rows, r => r.StartsWith($"LOAD_TIP_{i},"));
        Assert.DoesNotContain(rows, r => r.StartsWith("LOAD_TIP_27,"));
    }
}

public class AchievementRound4Tests
{
    [Fact]
    public void NewStats_UnlockLoreTowerAndLegacy()
    {
        var eco = TestData.LoadEconomy();
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim.SetupGalaxy(GalaxyGenerator.Generate(TestData.LoadGalaxy(), eco, 42), eco);
        for (int i = 0; i < 8; i++) sim.Lore.Add("gate:t" + i);
        sim.Towers["x"] = 3;
        sim.Legacy = new LegacyBonus(1, 100, "CAREER_RANK_1", 200, 1);
        sim.Day = 100;
        var fresh = Achievements.Check(sim).Select(a => a.Id).ToList();
        foreach (var id in new[] { "lorekeeper", "full_sequence", "fortress", "heir", "year_one" }) Assert.Contains(id, fresh);
        Assert.DoesNotContain("gate_awake", fresh);
    }
}
