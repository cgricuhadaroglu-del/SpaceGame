using System.Linq;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

public class ReportTests
{
    private static Simulation World()
    {
        var eco = TestData.LoadEconomy();
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim.SetupGalaxy(GalaxyGenerator.Generate(TestData.LoadGalaxy(), eco, 77), eco);
        var st = sim.FindStation(eco.StartStation) ?? sim.Stations[0];
        sim.PlayerShipId = sim.Spawn(ShipBuilder.Build(TestData.LoadBlueprint(eco.BasicShip), TestData.LoadCatalog()).Design!, st.Position).Id;
        return sim;
    }

    [Fact]
    public void Feedback_HasHeaderTextAndState_UnknownCategoryBecomesOther()
    {
        var sim = World();
        var r = Reports.Feedback("rant", "  Kapı çalışmadı  ", "0.13", "Windows", "2026-12-12 20:00", sim);
        Assert.Contains("category: other", r);
        Assert.Contains("Kapı çalışmadı", r);
        Assert.Contains("seed: 77", r);
        Assert.Contains("light_scout", r);
        Assert.DoesNotContain("seed:", Reports.Feedback("bug", "x", "0.13", "Linux", "t", null));
    }

    [Fact]
    public void Feedback_TextIsCapped()
    {
        var r = Reports.Feedback("idea", new string('a', 10000), "0.13", "Linux", "t", null);
        Assert.True(r.Length < Reports.MaxText + 300);
    }

    [Fact]
    public void Crash_KeepsLast40LogLines()
    {
        var log = Enumerable.Range(0, 100).Select(i => $"line {i}");
        var r = Reports.Crash("System.NullReferenceException", log, "0.13", "Linux", "t", World());
        Assert.Contains("line 99", r);
        Assert.DoesNotContain("line 59\n", r.Replace("\r", ""));
        Assert.Contains("NullReferenceException", r);
    }
}
