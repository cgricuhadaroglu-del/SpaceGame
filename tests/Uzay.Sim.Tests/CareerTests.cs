using System.Linq;
using Uzay.Sim.Data;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

public class CareerTests
{
    private static Simulation World()
    {
        var eco = TestData.LoadEconomy();
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim.SetupGalaxy(GalaxyGenerator.Generate(TestData.LoadGalaxy(), eco, 42), eco);
        return sim;
    }

    [Fact]
    public void Lines_HaveTranslations_AndRankRises()
    {
        var sim = World();
        var lines = Career.Lines(sim);
        Assert.True(lines.Count >= 15);
        var keys = System.IO.File.ReadAllLines(System.IO.Path.Combine(TestData.DataDir, "..", "locale", "strings.csv")).Select(l => l.Split(',')[0]).ToHashSet();
        foreach (var l in lines) Assert.Contains(l.Key, keys);
        foreach (var r in Career.Ranks) Assert.Contains(r.Key, keys);
        Assert.Equal("CAREER_RANK_0", Career.RankKey(sim));
        Career.Add(sim, "trade_income", 100_000);
        Assert.Equal("CAREER_RANK_3", Career.RankKey(sim));
        Assert.Equal("0:00", lines[0].Value);
    }

    [Fact]
    public void Mining_And_Jumps_AreCounted()
    {
        var sim = World();
        Career.Add(sim, "jumps");
        Career.Add(sim, "jumps");
        Assert.Equal(2, Career.Get(sim, "jumps"));
        Assert.Contains(Career.Lines(sim), l => l.Key == "CAREER_JUMPS" && l.Value == "2");
    }
}
