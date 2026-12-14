using System.Numerics;
using Uzay.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Uzay.Sim.Tests;

/// <summary>14.12: sistem karakteri + adlı yerler (her sistem ayrı), garantili sinyal, oyun sonrası dalga/bölge/önerilen hedef.</summary>
public class AftermathTests
{
    private readonly ITestOutputHelper _out;
    public AftermathTests(ITestOutputHelper o) => _out = o;

    private static Simulation Sim() { var s = MainStoryTests.Sim(); s.Mech.ResearchAll = true; return s; }

    private static void FinishMain(Simulation sim)
    {
        var main = MainStory.State(sim, MainStory.MainId)!;
        main.Step = StoryBook.Get(MainStory.MainId)!.Steps.Count; main.Done = true;
    }

    [Fact]
    public void Traits_DifferFromNeighbours_AndAreDeterministic()
    {
        var a = Sim(); var b = Sim();
        var g = a.Galaxy;
        foreach (var s in g.Systems)
        {
            var t = SystemTraits.Of(g, s);
            Assert.NotEqual("plain", t.Id);
            Assert.Equal(t.Id, SystemTraits.Of(b.Galaxy, b.Galaxy[s.Id]).Id);
            foreach (int n in g.Neighbors(s.Id))
            {
                Assert.NotEqual(t.Id, SystemTraits.Of(g, g[n]).Id);
                foreach (int n2 in g.Neighbors(n)) if (n2 != s.Id) Assert.NotEqual(t.Id, SystemTraits.Of(g, g[n2]).Id);
            }
        }
        _out.WriteLine(string.Join(" ", g.Systems.GroupBy(s => SystemTraits.Of(g, s).Id).Select(x => $"{x.Key}:{x.Count()}")));
    }

    [Fact]
    public void Landmarks_HaveUniqueNames_AndChartingPaysOnce()
    {
        var sim = Sim();
        var g = sim.Galaxy;
        var names = g.Systems.SelectMany(s => SystemTraits.Marks(g, s)).Select(l => l.Name).ToList();
        Assert.True(names.Count >= g.Systems.Count);
        Assert.Equal(names.Count, names.Distinct().Count());
        var sys = g.Systems.First(s => s.Id != g.StartSystem);
        var mark = SystemTraits.Marks(g, sys)[0];
        sim.DebugEnterSystem(sys.Id, mark.Pos);
        float before = sim.Mech.ResearchBonus;
        CampTests.Run(sim, 1);
        Assert.True(SystemTraits.Seen(sim, sys, mark.Index));
        Assert.Equal(before + 4, sim.Mech.ResearchBonus);
        CampTests.Run(sim, 1);
        Assert.Equal(before + 4, sim.Mech.ResearchBonus);
        Assert.Equal(1, Career.Get(sim, "landmarks"));
    }

    [Fact]
    public void EverySystem_HasSomethingToFind()
    {
        var sim = Sim();
        foreach (var s in sim.Galaxy.Systems)
            Assert.True(Signals.Of(sim, s).Count > 0 || Signals.HasOtherContent(sim, s), $"boş sistem {s.Id}");
        var kinds = sim.Galaxy.Systems.SelectMany(s => Signals.Of(sim, s)).Select(x => x.Kind).Distinct().ToList();
        _out.WriteLine(string.Join(",", kinds));
        Assert.True(kinds.Count >= 5);
    }

    [Fact]
    public void AfterMain_TideGrows_ContractsPayMore()
    {
        var sim = Sim();
        Assert.False(Aftermath.Active(sim));
        Assert.Equal(0, Aftermath.Tide(sim));
        float era = Aftermath.ContractScale(sim);
        FinishMain(sim);
        Assert.True(Aftermath.Active(sim));
        sim.Day = 5000;
        Aftermath.Step(sim);
        Assert.Equal("begin", sim.Mech.LastAftermath);
        sim.Mech.AfterDay = sim.Day - Aftermath.TideDays * 3;
        Assert.Equal(3, Aftermath.Tide(sim));
        Assert.True(Aftermath.ContractScale(sim) > era);
        sim.Mech.AfterDay = sim.Day - Aftermath.TideDays * 99;
        Assert.Equal(Aftermath.MaxTide, Aftermath.Tide(sim));
    }

    [Fact]
    public void ClearingCamps_PacifiesRegion_AndPays()
    {
        var sim = Sim();
        FinishMain(sim);
        Aftermath.Step(sim);
        var sys = sim.Galaxy.Systems.First(s => s.Id != sim.Galaxy.StartSystem && Camps.Sites(sim, s).Count > 0);
        int house = Aftermath.HouseOf(sim, sys);
        var (_, need, total) = Aftermath.Progress(sim, house);
        Assert.InRange(need, 1, total);
        float credits = sim.Credits;
        foreach (var s in Aftermath.Region(sim, house))
        {
            for (int i = 0; i < Camps.Count(sim, s); i++) sim.Mech.CampCleared[$"{s.Id}:{i}"] = sim.Day;
            Aftermath.OnCampCleared(sim, s);
        }
        Assert.True(Aftermath.Pacified(sim, house));
        Assert.True(sim.Credits > credits);
        Assert.Equal(1, Career.Get(sim, "regions_pacified"));
        Assert.All(Aftermath.Region(sim, house), s => Assert.True(Camps.Cleared(sim, s, 0) || Camps.Count(sim, s) == 0));
    }

    [Fact]
    public void Tracker_SuggestsOneGoal_AndShowsRegionGoalAfterMain()
    {
        var sim = Sim();
        var list = QuestLog.Entries(sim);
        Assert.True(list.Count(e => e.Suggested) <= 1);
        FinishMain(sim);
        list = QuestLog.Entries(sim);
        Assert.Single(list, e => e.Suggested);
        Assert.Contains(list, e => e.Kind.StartsWith("goal_region"));
        Assert.Equal("epilogue", StoryBook.Get(Aftermath.TrailId)!.Kind);
        MainStory.PlaceSide(sim);
        var trail = MainStory.State(sim, Aftermath.TrailId)!;
        Assert.True(trail.Anchor >= 0, "Gri İz yerleşmedi");
        Assert.Contains(QuestLog.Entries(sim), e => e.Id.StartsWith(Aftermath.TrailId));
        // her adımın savaşsız yolu
        foreach (var st in StoryBook.Get(Aftermath.TrailId)!.Steps.Where(x => !x.IsChoice))
            Assert.Contains(st.Alts!, a => a.Role != "combat" && a.Type != "kill");
    }
}
