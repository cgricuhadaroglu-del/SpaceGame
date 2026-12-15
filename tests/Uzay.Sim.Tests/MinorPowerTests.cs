using Uzay.Sim.Data;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

public class MinorPowerTests
{
    [Theory]
    [InlineData(42)]
    [InlineData(7)]
    [InlineData(1234)]
    public void MinorPowers_OwnFewSystems_MajorsMore(int seed)
    {
        var def = TestData.LoadGalaxy();
        var g = GalaxyGenerator.Generate(def, TestData.LoadEconomy(), seed);
        var minors = def.Factions.Where(f => f.Minor).Select(f => f.Id).ToList();
        Assert.Equal(2, minors.Count);
        foreach (var m in minors)
        {
            int n = g.Systems.Count(s => s.Owner == m);
            Assert.InRange(n, 1, Math.Max(1, (int)MathF.Round(g.Systems.Count * 0.08f)));
        }
        foreach (var r in def.Factions.Where(f => f.Kind == FactionKind.Republic && !f.Minor && !f.Elder))
            Assert.True(g.Systems.Count(s => s.Owner == r.Id) > 2, $"{r.Id}: {g.Systems.Count(s => s.Owner == r.Id)} sistem; " + string.Join(",", g.Systems.Select(s => s.Owner)));
        // başlangıç sistemi büyük bir cumhuriyetin
        Assert.False(g.Faction(g.Systems[g.StartSystem].Owner).Minor);
    }

    [Fact]
    public void HelpingLeague_HurtsItsRival_PleasesItsAlly()
    {
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim.SetupGalaxy(GalaxyGenerator.Generate(TestData.LoadGalaxy(), TestData.LoadEconomy(), 42), TestData.LoadEconomy());
        Reputation.Help(sim, "minor_league", 10);
        Assert.True(Reputation.Get(sim, "republic_b") < 0);
        Assert.Equal(10 * Law.Relation(sim, "minor_league", "republic_a") / 100f * Law.Spill, Reputation.Get(sim, "republic_a"), 2); // ittifak zinciri
        Assert.Contains("minor_guild", Reputation.Republics(sim));
    }
}
