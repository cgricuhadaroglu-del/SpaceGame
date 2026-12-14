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
        Assert.Equal("begin|" + Aftermath.TideDays, sim.Mech.LastAftermath);
        sim.Mech.AfterDay = sim.Day - Aftermath.TideDays * 3;
        Assert.Equal(3, Aftermath.Tide(sim));
        Assert.True(Aftermath.ContractScale(sim) > era);
        sim.Mech.AfterDay = sim.Day - Aftermath.TideDays * 99;
        Assert.Equal(Aftermath.MaxTide, Aftermath.Tide(sim));
    }

    [Fact]
    public void Tide_GivesPrepTime_WarnsBeforeEachWave_AndScalesWithDifficulty()
    {
        var sim = Sim();
        FinishMain(sim);
        sim.Day = 1000;
        Aftermath.Step(sim);
        // hazırlık: ilk dalgaya tam bir adım var, o sürede dalga 0 ve akın/kamp eki yok
        Assert.Equal(Aftermath.TideDays, Aftermath.DaysToNext(sim));
        Assert.Equal(0, Aftermath.WarbandExtra(sim));
        Assert.Contains(QuestLog.Entries(sim), e => e.Kind == "goal_tide");
        sim.Mech.LastAftermath = null;
        var seen = new List<string>();
        for (int d = 1; d <= Aftermath.TideDays * 2; d++)
        {
            sim.Day = 1000 + d;
            Aftermath.Step(sim);
            if (sim.Mech.LastAftermath is { } msg) { seen.Add(d + ":" + msg); sim.Mech.LastAftermath = null; }
        }
        _out.WriteLine(string.Join("  ", seen));
        // her dalgadan WarnDays gün önce bir uyarı, dalga gününde bir bildirim; uyarı tekrarlanmaz
        Assert.Equal(new[]
        {
            $"{Aftermath.TideDays - Aftermath.WarnDays}:soon|1|{Aftermath.WarnDays}", $"{Aftermath.TideDays}:tide|1",
            $"{Aftermath.TideDays * 2 - Aftermath.WarnDays}:soon|2|{Aftermath.WarnDays}", $"{Aftermath.TideDays * 2}:tide|2",
        }, seen.ToArray());
        // zorluk: Kolay seyrek ve alçak tavan, Zor sık ve yüksek tavan
        var easy = Sim(); easy.Difficulty = Difficulty.Presets[0].Data;
        var hard = Sim(); hard.Difficulty = Difficulty.Presets[2].Data;
        Assert.True(Aftermath.Interval(easy) > Aftermath.Interval(sim));
        Assert.True(Aftermath.Interval(hard) < Aftermath.Interval(sim));
        Assert.True(Aftermath.Cap(easy) < Aftermath.Cap(sim));
        Assert.True(Aftermath.Cap(hard) > Aftermath.Cap(sim));
        // en yüksek dalgada bile ek sınırlı: akın +3, kamp +1 (Normal)
        sim.Day = 5000;
        sim.Mech.AfterDay = sim.Day - Aftermath.TideDays * 99;
        Assert.Equal(3, Aftermath.WarbandExtra(sim));
        Assert.Equal(1, Aftermath.CampExtra(sim));
    }

    [Fact]
    public void LosingFlagship_PushesTideBack_AndStopsWarbands_NoSoftLock()
    {
        var sim = Sim();
        FinishMain(sim);
        sim.Day = 2000;
        Aftermath.Step(sim);
        sim.Mech.AfterDay = sim.Day - Aftermath.TideDays * 99; // uzun süredir tavanda
        Assert.Equal(Aftermath.MaxTide, Aftermath.Tide(sim));
        ShipLoss.OnLost(sim);
        Assert.Equal(Aftermath.MaxTide - 1, Aftermath.Tide(sim));
        Assert.True(Aftermath.Lull(sim));
        Assert.StartsWith("relief|", sim.Mech.LastAftermath);
        // art arda kayıplar dalgayı sıfıra kadar indirir; sıfırda da sükûnet verilir
        for (int i = 0; i < 10; i++) ShipLoss.OnLost(sim);
        Assert.Equal(0, Aftermath.Tide(sim));
        Assert.Equal(0, Aftermath.WarbandExtra(sim));
        // sükûnette akın filosu çıkmaz
        var sys = sim.Galaxy.Systems.First(s => s.Danger >= 1 && !SoftStart.Protected(sim, s.Id));
        sim.DebugEnterSystem(sys.Id, sys.StarPosition + new Vector2(300, 0));
        sim.Mech.WarbandTimer = 0.01f;
        float before = Career.Get(sim, "warbands");
        Warbands.Step(sim, 1f);
        Assert.Equal(before, Career.Get(sim, "warbands"));
        sim.Day += Aftermath.LullDays;
        Assert.False(Aftermath.Lull(sim));
        // ana hikâyeden önce kayıp hiçbir şeyi değiştirmez
        var early = Sim();
        ShipLoss.OnLost(early);
        Assert.Equal(-1, early.Mech.AfterDay);
        Assert.False(Aftermath.Lull(early));
    }

    [Fact]
    public void FieldContracts_FollowSystemCharacter_AndAdvanceOnTheRealThing()
    {
        var sim = Sim();
        sim.SightsEnabled = true;
        var g = sim.Galaxy;
        // her tür galakside teklif ediliyor; aynı istasyonda aynı tür iki kez çıkmıyor
        var kinds = new Dictionary<string, int>();
        int local = 0, field = 0;
        foreach (var sys in g.Systems.Where(s => s.Stations.Count > 0))
        {
            var offers = Contracts.Generate(sim, sys, sys.Stations[0]);
            foreach (var k in Contracts.FieldKinds) Assert.True(offers.Count(o => o.Kind == k) <= 1, $"{sys.Id}: {k} iki kez");
            foreach (var o in offers)
            {
                kinds[o.Kind] = kinds.GetValueOrDefault(o.Kind) + 1;
                if (!o.IsField) continue;
                field++;
                Assert.InRange(o.Jumps, 0, Contracts.FieldMaxJumps);
                Assert.True(o.Reward > 0 && o.Kills >= 1);
                if (Contracts.GroupOf(o.Kind) == SystemTraits.Group(SystemTraits.Of(g, g[o.ToSystem]).Id)) local++;
            }
        }
        _out.WriteLine(string.Join(" ", kinds.Select(k => $"{(k.Key.Length == 0 ? "delivery" : k.Key)}:{k.Value}")) + $"  yerel {local}/{field}");
        foreach (var k in Contracts.FieldKinds.Append(Contracts.Supply)) Assert.True(kinds.GetValueOrDefault(k) > 0, k + " hiç çıkmadı");
        // karakter eğiyor: saha işlerinin kayda değer kısmı hedef sistemin kendi işi (6 kümeden rastgele ~%17 olurdu)
        Assert.True(local >= field * 0.3f, $"yerel iş az: {local}/{field}");

        // haritalama: adlı yere yaklaşınca ilerler, herhangi bir istasyonda ödenir
        var from = g.Systems.First(s => s.Stations.Count > 0 && s.Id != g.StartSystem);
        var target = g.Systems.First(s => s.Id != g.StartSystem && SystemTraits.Unseen(sim, s).Count > 0);
        var chart = new Contract { Id = "t1", Kind = Contracts.Chart, FromSystem = from.Id, FromStation = from.Stations[0].Id, ToSystem = target.Id, ToStation = "", Good = "", Kills = SystemTraits.Unseen(sim, target).Count, Reward = 300 };
        sim.Contracts.Add(chart);
        foreach (var mark in SystemTraits.Marks(g, target)) { sim.DebugEnterSystem(target.Id, mark.Pos); CampTests.Run(sim, 1); }
        Assert.True(sim.Contracts[0].BountyDone);
        Assert.Contains(QuestLog.Entries(sim), e => e.Kind == "chart_return");
        // sinyal: çözülünce ilerler
        var sigSys = g.Systems.First(s => Signals.Of(sim, s).Any(x => !x.Done));
        sim.Contracts.Add(new Contract { Id = "t2", Kind = Contracts.SignalJob, FromSystem = from.Id, FromStation = from.Stations[0].Id, ToSystem = sigSys.Id, ToStation = "", Good = "", Kills = 1, Reward = 200 });
        sim.DebugEnterSystem(sigSys.Id, sigSys.StarPosition + new Vector2(200, 0));
        Signals.Resolve(sim, Signals.Of(sim, sigSys).First(x => !x.Done));
        Assert.True(sim.Contracts.First(c => c.Id == "t2").BountyDone);
        // başka sistemdeki iş başka sistemin sözleşmesini ilerletmez
        sim.Contracts.Add(new Contract { Id = "t3", Kind = Contracts.Raid, FromSystem = from.Id, FromStation = from.Stations[0].Id, ToSystem = from.Id, ToStation = "", Good = "", Kills = 1, Reward = 200 });
        Contracts.Advance(sim, Contracts.Raid, g.Systems.First(x => x.Id != from.Id).Id);
        Assert.False(sim.Contracts.First(c => c.Id == "t3").BountyDone);
        Contracts.Advance(sim, Contracts.Raid, from.Id);
        Assert.True(sim.Contracts.First(c => c.Id == "t3").BountyDone);
    }

    [Fact]
    public void SupplyContract_NeedsNoDeposit_AndPaysAboveMarket()
    {
        var sim = Sim();
        var g = sim.Galaxy;
        Contract? supply = null; StarSystem? at = null;
        foreach (var sys in g.Systems.Where(s => s.Stations.Count > 0))
        {
            sim.DebugEnterSystem(sys.Id, sys.Stations[0].Position);
            supply = Contracts.Offers(sim, sys.Stations[0]).FirstOrDefault(c => c.IsSupply);
            if (supply is not null) { at = sys; break; }
        }
        Assert.NotNull(supply);
        var st = at!.Stations[0];
        var ship = sim.PlayerShip!;
        CampTests.Run(sim, 1);
        Assert.Equal(st, sim.DockedStation(ship));
        float credits = sim.Credits;
        Assert.Equal(ContractResult.Ok, Contracts.Accept(sim, ship, st, supply!));
        Assert.Equal(credits, sim.Credits); // teminat yok, mal verilmez
        Assert.Equal(0, ship.CargoOf(supply!.Good));
        Assert.False(Contracts.CanDeliver(sim, ship, supply));
        ship.AddCargo(supply.Good, Math.Min(supply.Amount, ship.CargoFree));
        if (ship.CargoOf(supply.Good) < supply.Amount) return; // ambar küçükse teslim sınanamaz
        float market = Economy.SellPrice(sim, st, supply.Good) * supply.Amount;
        Assert.True(supply.Reward > market * 1.15f, $"tedarik {supply.Reward} pazar {market}");
        Assert.Equal(ContractResult.Ok, Contracts.Deliver(sim, ship, supply));
        Assert.Equal(credits + supply.Reward, sim.Credits, 1);
        Assert.Equal(1, Career.Get(sim, "supply_contracts"));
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
