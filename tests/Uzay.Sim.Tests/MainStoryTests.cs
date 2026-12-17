using System.Numerics;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

/// <summary>
/// Ana hikâye + bölge hikâyeleri + doktrin ağı (kullanıcı 13.12 19:27-19:47Z): oyuncu ana zincire yönlendirilir, çağlar
/// hikâyeyle açılır, her adımın savaşsız bir yolu vardır, bölge hikâyeleri bir kez ve yere özgüdür, rol ağı rolüne etki eder.
/// </summary>
public class MainStoryTests
{
    static MainStoryTests() => TestData.LoadStory();

    internal static Simulation Sim()
    {
        var sim = Round5Tests.NewSim();
        sim.Update(1.0 / 60);
        MainStory.Start(sim);
        return sim;
    }

    private static ArcState MainArc(Simulation sim) => MainStory.State(sim, MainStory.MainId)!;
    private static StoryStep Cur(Simulation sim) => MainStory.CurrentStep(sim, MainArc(sim))!;

    [Fact]
    public void MapTracksEveryMainStoryStepWithoutChangingTheRoute()
    {
        var sim=Sim();
        var arc=MainArc(sim);
        var steps=StoryBook.Main!.Steps;
        var route=sim.RouteTarget;
        Assert.Equal(MainStory.SitePosition(sim,arc,Cur(sim)),CampaignGuide.Read(sim)!.Point);
        for(int i=0;i<steps.Count;i++)
        {
            arc.Step=i;
            var guide=Assert.IsType<CampaignGuide>(CampaignGuide.Read(sim));
            Assert.Equal((steps[i].Id,i+1,steps.Count),(guide.Step,guide.Index,guide.Count));
            Assert.InRange(guide.System,0,sim.Galaxy.Systems.Count-1);
            if(guide.Jump)
                Assert.Contains(sim.CurrentSystem.Gates,g=>g.Position==guide.Point && !GateClosure.Blocks(sim,g));
            else if(guide.System==sim.CurrentSystem.Id)
                Assert.Equal(MainStory.Target(sim),guide.Point);
            else Assert.Null(guide.Point);
            Assert.Equal(route,sim.RouteTarget);
        }
        arc.Done=true;
        Assert.Null(CampaignGuide.Read(sim));
    }

    [Fact]
    public void MissionMarkersSurviveSaveReloadOnEachStoryStep()
    {
        var sim=Sim();
        var arc=MainArc(sim);
        for(int i=0;i<StoryBook.Main!.Steps.Count;i++)
        {
            arc.Step=i;
            var before=CampaignGuide.Read(sim);
            var json=SaveSystem.ToJson(SaveSystem.Capture(sim));
            var copy=Round5Tests.NewSim();
            SaveSystem.Restore(copy,SaveSystem.FromJson(json),Round5Tests.Cat);
            Assert.Equal(before,CampaignGuide.Read(copy));
        }
    }

    [Fact]
    public void MissionCompassDoesNotRevealAnUnknownSystem()
    {
        var sim=Sim();
        var hidden=sim.Galaxy.Systems.First(s=>!s.Known);
        var mission=CampaignGuide.Read(sim)! with { System=hidden.Id };
        Assert.True(mission.Unknown(sim));
        Assert.Equal(sim.CurrentSystem.Id,mission.MarkerSystem(sim));
        Assert.False(hidden.Known);
        hidden.Known=true;
        Assert.Equal(hidden.Id,mission.MarkerSystem(sim));
    }

    private static void Tick(Simulation sim, int frames = 1)
    {
        for (int i = 0; i < frames; i++) sim.Update(1.0 / 60);
    }

    private static void DoSite(Simulation sim)
    {
        var p = sim.PlayerShip!;
        var pos = MainStory.SitePosition(sim, MainArc(sim), Cur(sim))!.Value;
        for (int i = 0; i < 60 * 15 && Cur(sim).Alts?.Any(a => a.Type == "site") == true; i++)
        {
            p.Teleport(pos, 0); p.Velocity = Vector2.Zero;
            Tick(sim);
        }
    }

    private static void Dock(Simulation sim)
    {
        var p = sim.PlayerShip!;
        var st = sim.Stations[0];
        p.Teleport(st.Position, 0); p.Velocity = Vector2.Zero;
        Tick(sim, 2);
    }

    [Fact]
    public void Start_PutsMainStoryFirst_AndCapsEra()
    {
        var sim = Sim();
        Assert.True(sim.MainStory.On);
        Assert.Equal("m1_signal", Cur(sim).Id);
        Assert.Equal("main", QuestLog.Entries(sim)[0].Kind);
        Assert.NotEmpty(sim.MainStory.Lines); // açılış diyaloğu
        // tüm 1. çağ teknolojileri öğrenilse bile hikâye 2. çağı açmadan çağ 1 kalır
        foreach (var t in Research.Techs.Where(t => t.Era == 1)) sim.Mech.Techs.Add(t.Id);
        Assert.True(Research.RawEra(sim) >= 2);
        Assert.Equal(1, Research.Era(sim));
        Assert.True(Research.StoryLocked(sim));
    }

    [Fact]
    public void FirstHour_Chain_SiteFightOrEscape_Choice_Fragment()
    {
        var sim = Sim();
        float c0 = sim.Credits;
        DoSite(sim);
        Assert.Equal("m1_crows", Cur(sim).Id);
        Assert.True(sim.Credits > c0);
        Assert.True(sim.Ships.Count(s => s.Faction == 1) >= 2); // Kuzgun'un izcileri doğdu
        Dock(sim); // kaçış yolu: istasyona yanaş
        Assert.True(MainStory.HasFlag(sim, "nehir_aboard")); // yoldaş Nehir istasyonda bekliyordu, gemiye bindi
        Assert.Equal("m1_table", Cur(sim).Id);
        var pending = MainStory.PendingChoice(sim);
        Assert.NotNull(pending);
        Assert.True(MainStory.Choose(sim, "main", "amber"));
        Assert.True(MainStory.HasFlag(sim, "told_amber"));
        Assert.True(Reputation.Get(sim, "republic_b") >= 10);
        Assert.Contains("story:1", sim.Lore);
        Assert.Equal(1, Lore.Found(sim));
    }

    [Fact]
    public void ActOne_End_OpensEraTwo_ByTrade()
    {
        var sim = Sim();
        var main = MainArc(sim);
        int net = StoryBook.Main!.Steps.FindIndex(s => s.Id == "m1_net");
        main.Step = net;
        MainStory.State(sim, "main")!.Progress.Clear();
        Tick(sim);
        foreach (var t in Research.Techs.Where(t => t.Era == 1)) sim.Mech.Techs.Add(t.Id);
        Assert.Equal(1, Research.Era(sim));
        sim.GoodsSold += 25; // tüccar yolu
        Tick(sim);
        Assert.NotEqual("m1_net", Cur(sim).Id);
        Assert.True(sim.MainStory.Era >= 2);
        Assert.Equal(2, Research.Era(sim));
    }

    [Fact]
    public void EveryMainStep_HasANonCombatWay()
    {
        TestData.LoadStory();
        foreach (var step in StoryBook.Main!.Steps)
        {
            if (step.IsChoice) continue;
            Assert.NotNull(step.Alts);
            Assert.Contains(step.Alts!, a => a.Role != "combat");
        }
    }

    [Fact]
    public void SideArcs_AreOncePerSeed_Distinct_AndOpenOnArrival()
    {
        var a = Sim(); var b = Sim();
        var sa = a.MainStory.Arcs.Where(x => x.Id != "main").ToList();
        Assert.True(sa.Count >= 10);
        Assert.Equal(sa.Select(x => x.Anchor), b.MainStory.Arcs.Where(x => x.Id != "main").Select(x => x.Anchor));
        var placed = sa.Where(x => x.Anchor >= 0 && x.Id != Aftermath.TrailId).ToList(); // oyun sonrası zinciri küçük galakside sistem paylaşabilir
        Assert.Equal(placed.Count, placed.Select(x => x.Anchor).Distinct().Count());
        Assert.DoesNotContain(placed, x => x.Anchor == a.Galaxy.StartSystem);
        var open = placed.First(x => (StoryBook.Get(x.Id)!.Where?.MinEra ?? 1) <= 1);
        a.DebugEnterSystem(open.Anchor, Vector2.Zero);
        MainStory.OnEnter(a);
        Assert.True(MainStory.State(a, open.Id)!.Known);
        Assert.Contains(QuestLog.Entries(a), e => e.Kind == "side" && e.Id.StartsWith(open.Id + "|"));
    }

    [Fact]
    public void Save_RoundTrips_Story_And_Web()
    {
        var sim = Sim();
        DoSite(sim);
        sim.Mech.ResearchExtra += 500;
        Assert.Equal(TradeResult.Ok, TechWeb.Learn(sim, "line1"));
        var json = SaveSystem.ToJson(SaveSystem.Capture(sim));
        var back = Round5Tests.NewSim();
        SaveSystem.Restore(back, SaveSystem.FromJson(json), Round5Tests.Cat);
        Assert.Equal("m1_crows", MainStory.CurrentStep(back, MainStory.State(back, "main")!)!.Id);
        Assert.Contains("line1", back.TechWeb);
    }

    [Fact]
    public void OldSave_WithoutStory_StartsStory_WithoutEraLoss()
    {
        var sim = Round5Tests.NewSim();
        sim.Update(1.0 / 60);
        foreach (var t in Research.Techs.Where(t => t.Era <= 2)) sim.Mech.Techs.Add(t.Id);
        int era = Research.RawEra(sim);
        var json = SaveSystem.ToJson(SaveSystem.Capture(sim)).Replace("\"mainStory\"", "\"oldMainStory\"");
        var back = Round5Tests.NewSim();
        SaveSystem.Restore(back, SaveSystem.FromJson(json), Round5Tests.Cat);
        Assert.True(back.MainStory.On);
        Assert.Equal(era, Research.Era(back));
    }

    [Fact]
    public void Branching_GotoAndIfFlag_Work()
    {
        var sim = Sim();
        int table = StoryBook.Main!.Steps.FindIndex(s => s.Id == "m1_table");
        MainArc(sim).Step = table;
        Dock(sim);
        Assert.True(MainStory.Choose(sim, "main", "secret"));
        // gizli yol kendi dalına gider ya da ortak gövdeye; her durumda Kehribar/Mavi'ye özel dal atlanır
        var cur = Cur(sim);
        Assert.True(string.IsNullOrEmpty(cur.IfFlag) || MainStory.FlagMatch(sim, cur.IfFlag));
    }

    [Fact]
    public void AllStoryKeys_HaveBothLanguages()
    {
        var keys = File.ReadAllLines(Path.Combine(TestData.DataDir, "..", "locale", "strings.csv")).Skip(1)
            .Select(l => l.Split(',')[0]).ToHashSet();
        foreach (var arc in StoryBook.Arcs)
            foreach (var step in arc.Steps)
            {
                Assert.Contains($"MS_{step.Id.ToUpperInvariant()}_TITLE", keys);
                foreach (var l in (step.Say ?? new()).Concat(step.Done ?? new()).Concat(step.Choice?.SelectMany(o => o.Then ?? new()) ?? Enumerable.Empty<StoryLine>()))
                    Assert.Contains(l.Key, keys);
            }
        foreach (var n in TechWeb.Nodes) Assert.Contains("TW_" + n.Id.ToUpperInvariant(), keys);
    }

    // ------------------------------------------------------------------ doktrin ağı

    [Fact]
    public void TechWeb_PrereqExclusive_AndCost()
    {
        var sim = Sim();
        sim.Mech.ResearchAll = true; // çağ ve teknoloji kilidi yok, yalnız ağ kuralı
        sim.Mech.ResearchExtra += 5000;
        Assert.Equal("prev", TechWeb.Block(sim, TechWeb.Node("line2")!));
        Assert.Equal(TradeResult.Ok, TechWeb.Learn(sim, "line1"));
        Assert.Equal(TradeResult.Ok, TechWeb.Learn(sim, "line2"));
        Assert.Equal(TradeResult.Ok, TechWeb.Learn(sim, "line3a"));
        Assert.Equal("excl", TechWeb.Block(sim, TechWeb.Node("line3b")!));
        Assert.True(TechWeb.Cost(TechWeb.Node("line5a")!) > TechWeb.Cost(TechWeb.Node("line1")!) * 10);
    }

    [Fact]
    public void TechWeb_EraNodes_WaitForStory()
    {
        var sim = Sim();
        sim.Mech.ResearchExtra += 5000;
        Assert.Equal(TradeResult.Ok, TechWeb.Learn(sim, "esc1"));
        Assert.NotEqual("", TechWeb.Block(sim, TechWeb.Node("esc2")!)); // 2. çağ: hikâye açmadan olmaz
    }

    [Fact]
    public void TechWeb_RoleEffects_OnlyHitThatRole()
    {
        var sim = Sim();
        sim.Mech.ResearchAll = true;
        sim.Mech.ResearchExtra += 5000;
        var p = sim.PlayerShip!;
        string role = TechWeb.RoleOf(p.Design);
        string other = role == "industry" ? "line" : "industry";
        Tick(sim);
        float d0 = p.DamageBonus;
        TechWeb.Learn(sim, other == "line" ? "line1" : "ind1");
        Tick(sim);
        Assert.Equal(d0, p.DamageBonus, 3);
        string first = role switch { "line" => "line1", "escort" => "esc1", "carrier" => "car1", "support" => "sup1", "scout" => "sco1", _ => "ind1" };
        TechWeb.Learn(sim, first);
        TechWeb.Learn(sim, "cmd1");
        TechWeb.Learn(sim, "cmd2"); // tüm filo +%4 hasar
        Tick(sim);
        Assert.True(p.DamageBonus > d0);
    }

    [Fact]
    public void TableChoice_OpensOnlyItsOwnJob_ThenJoinsCommonPath()
    {
        foreach (var (opt, job) in new[] { ("amber", "m1_job_amber"), ("azure", "m1_job_azure"), ("secret", "m1_job_secret") })
        {
            var sim = Sim();
            MainArc(sim).Step = StoryBook.Main!.Steps.FindIndex(s => s.Id == "m1_table");
            Dock(sim);
            Assert.True(MainStory.Choose(sim, "main", opt));
            Assert.Equal(job, Cur(sim).Id);
            // işi bitirince diğer iki iş atlanır, ortak gövdeye (m1_dust) dönülür
            var s = MainArc(sim);
            int i = StoryBook.Main!.Steps.FindIndex(x => x.Id == job);
            Assert.Equal("m1_dust", string.IsNullOrEmpty(StoryBook.Main.Steps[i].Next) ? StoryBook.Main.Steps[i + 1].Id : StoryBook.Main.Steps[i].Next);
        }
    }

    [Fact]
    public void MainArc_IsLong_AndEveryStepHasANonCombatWay()
    {
        var steps = StoryBook.Main!.Steps;
        Assert.True(steps.Count >= 40, "ana hikâye ~20 saat için en az 40 adım");
        foreach (var st in steps.Where(s => !s.IsChoice && s.Alts is { Count: > 0 }))
            Assert.True(st.Alts!.Any(a => a.Role != "combat"), st.Id + " yalnız savaşla bitiyor");
        // her perde var, çağlar sırayla açılır
        var eras = steps.Where(s => s.Reward?.Era > 0).Select(s => s.Reward!.Era).ToList();
        Assert.Equal(new[] { 2, 3, 4, 5 }, eras);
    }

    [Fact]
    public void SilentGateDecision_WaitsForTheLastKeeper()
    {
        var sim = Sim();
        Assert.False(MainStory.FinalReady(sim));
        MainArc(sim).Step = StoryBook.Main!.Steps.FindIndex(s => s.Id == "m4_lastkeeper");
        Assert.False(MainStory.FinalReady(sim));
        MainArc(sim).Step = StoryBook.Main.Steps.FindIndex(s => s.Id == "m4_choice");
        Assert.True(MainStory.FinalReady(sim));
    }

    [Fact]
    public void RoleGearTechs_NeedTheRoleItem()
    {
        var sim = Sim();
        sim.Mech.ResearchExtra = 50000;
        sim.Day = 999;
        foreach (var t in Research.Techs.Where(t => t.Era <= 3)) sim.Mech.Techs.Add(t.Id);
        sim.MainStory.Era = 5;
        var xeno = Research.Techs.First(t => t.Id == "t_xenology");
        Assert.Equal("gear:archaeology", Research.Missing(sim, xeno));
        sim.Mech.Techs.Remove("t_xenology");
        Assert.NotEqual(TradeResult.Ok, Research.Learn(sim, "t_xenology"));
        // her rol eşyası gerçekten bir parçada var ve her kilitli teknoloji bir parça açıyor
        foreach (var t in Research.Techs.Where(t => t.Gear != ""))
        {
            Assert.Contains(Round5Tests.Cat.Parts.Values, p => p.HasTag(t.Gear));
            Assert.NotEmpty(t.Parts);
        }
    }

    [Fact]
    public void AncientChains_AreLongHard_AndGiveUniqueShips()
    {
        var anc = StoryBook.Arcs.Where(a => a.Kind == "ancient").ToList();
        Assert.Equal(5, anc.Count);
        var ships = new HashSet<string>();
        foreach (var a in anc)
        {
            Assert.True(a.Steps.Count >= 7, a.Id);
            Assert.True((a.Where?.MinEra ?? 1) >= 3, a.Id + " erken açılmamalı");
            Assert.False(string.IsNullOrEmpty(a.Where?.House), a.Id + " bir Hane bölgesine bağlı");
            var last = a.Steps[^1];
            Assert.True(last.Spawn is { Boss: true } sp && sp.Power >= 3f, a.Id + " finali güçlü boss");
            Assert.Contains(last.Alts!, x => x.Role != "combat"); // savaşmayan da bitirebilir
            Assert.StartsWith("unique_", last.Reward!.Ship);
            ships.Add(last.Reward.Ship);
            Assert.Contains(a.Steps, st => st.Alts?.Any(x => !string.IsNullOrEmpty(x.Gear)) == true); // rol eşyası kısa yol açar
        }
        Assert.Equal(5, ships.Count);
    }

    [Fact]
    public void StoryReward_UnlocksRaceHistoryCard()
    {
        var sim = Sim();
        var s = MainArc(sim);
        Assert.False(Codex.IsUnlocked(sim, "lore:race_pirates"));
        s.Step = StoryBook.Main!.Steps.FindIndex(x => x.Id == "m1_crows");
        s.Progress.Clear();
        Dock(sim); // kaçış yolu: istasyona yanaş
        Tick(sim, 3);
        Assert.True(Codex.IsUnlocked(sim, "lore:race_pirates"));
    }

    [Fact]
    public void HouseAlt_CountsOnlyTheArcsOwnRegion()
    {
        var sim = Sim();
        var arc = sim.MainStory.Arcs.First(a => a.Id == "anc_forge");
        Assert.True(arc.Anchor >= 0);
        int h = MainStory.HouseOf(sim, arc);
        Assert.Equal("forge", KeeperHouses.Ids[h]);
        var other = sim.Galaxy.Systems.First(x => KeeperHouses.Of(sim.Galaxy, x) != h);
        KeeperHouses.OnRead(sim, other);
        Assert.Equal(0, KeeperHouses.Read(sim, h));
        KeeperHouses.OnRead(sim, sim.Galaxy[arc.Anchor]);
        Assert.Equal(1, KeeperHouses.Read(sim, h));
    }

    [Fact]
    public void AlienChains_HaveAtmosphere_AndAlienWaysToFinish()
    {
        var al = StoryBook.Arcs.Where(a => a.Kind == "alien").ToList();
        Assert.Equal(5, al.Count); // Tuz Korosu, Borç Bekçileri, Yavaş Olan, Taşıyıcılar, Sayıcılar (yapay zekâ)
        foreach (var a in al)
        {
            Assert.False(string.IsNullOrEmpty(a.Mood), a.Id);
            Assert.True(a.Atmos is { Count: >= 3 }, a.Id + " ortam satırları");
            Assert.True(a.Steps.Count >= 6, a.Id);
            Assert.Contains(a.Steps, st => st.Alts?.Any(x => x.Type is "still" or "days") == true); // insan mantığına benzemeyen yol
            Assert.False(string.IsNullOrEmpty(a.Steps[^1].Reward?.Title), a.Id + " unvan ödülü");
        }
        Assert.True(StoryBook.Main!.Steps.Count >= 55, "ana hikâye ~30 saat");
    }

    [Fact]
    public void StillAlt_NeedsStillnessAndSilence()
    {
        var sim = Sim();
        var s = MainArc(sim);
        s.Step = StoryBook.Main!.Steps.FindIndex(x => x.Id == "m1_watcher");
        s.Progress.Clear();
        var p = sim.PlayerShip!;
        p.Velocity = Vector2.Zero;
        for (int i = 0; i < 60 * 10; i++) { p.Velocity = Vector2.Zero; Tick(sim); }
        Assert.Equal("m1_watcher", Cur(sim).Id); // 20 sn dolmadı
        p.Control.Fire = true; p.Velocity = Vector2.Zero; Tick(sim);
        Assert.Equal(0f, s.Progress[0]); // ateş etmek sayacı sıfırlar
        p.Control.Fire = false;
        for (int i = 0; i < 60 * 21 && Cur(sim).Id == "m1_watcher"; i++) { p.Velocity = Vector2.Zero; p.Control.Fire = false; Tick(sim); }
        Assert.NotEqual("m1_watcher", Cur(sim).Id);
    }

    [Fact]
    public void EnteringAlienAnchor_ShowsAtmosphereLine_AndMood()
    {
        var sim = Sim();
        var st = sim.MainStory.Arcs.First(a => a.Id == "al_choir");
        st.Known = true;
        sim.MainStory.Lines.Clear();
        sim.DebugEnterSystem(st.Anchor, Vector2.Zero);
        MainStory.OnEnter(sim);
        Assert.Contains(sim.MainStory.Lines, l => l.Expr == "atmo" && l.Key.StartsWith("ARC_AL_CHOIR_ATMO_"));
        Assert.Equal("alien", MainStory.MoodHere(sim));
    }

    [Fact]
    public void Tales_AreManyDistinct_AndPlacedWithoutRepeats()
    {
        var tales = StoryBook.Arcs.Where(a => a.Kind == "tale").ToList();
        Assert.True(tales.Count >= 20, "en az 20 farklı yol hikâyesi");
        Assert.True(tales.Select(t => t.Family).Distinct().Count() >= 6);
        Assert.True(tales.Select(t => t.Verb).Distinct().Count() >= 6);
        Assert.True(tales.Count(t => t.Where?.AfterMain == true) >= 6, "serbest oyun için ana hikâye sonrası hikâyeler");
        // her adımda savaşsız bir yol (seçim adımı hariç)
        foreach (var t in tales)
            foreach (var st in t.Steps.Where(x => !x.IsChoice && x.Alts is { Count: > 0 }))
                Assert.True(st.Alts!.Any(a => a.Type != "kill"), st.Id + " savaşsız yol");
        var sim = Sim();
        var g = sim.Galaxy;
        var anchors = sim.MainStory.Arcs.Where(a => a.Anchor >= 0 && a.Id != MainStory.MainId && a.Id != Aftermath.TrailId).Select(a => a.Anchor).ToList();
        Assert.Equal(anchors.Count, anchors.Distinct().Count()); // her hikâye ayrı sistemde, bir kez
        foreach (var fam in tales.GroupBy(t => t.Family))
        {
            var list = fam.Select(t => MainStory.State(sim, t.Id)!.Anchor).Where(x => x >= 0).ToList();
            for (int i = 0; i < list.Count; i++)
                for (int j = i + 1; j < list.Count; j++)
                    Assert.True((g.Path(list[i], list[j])?.Count ?? 99) >= 3, fam.Key + " ailesi çok yakın");
        }
    }

    [Fact]
    public void Tales_AfterMain_WaitForEnding_AndOneOpenPerFamily()
    {
        var sim = Sim();
        var late = sim.MainStory.Arcs.First(a => a.Id == "t_famine");
        Assert.False(MainStory.Ready(sim, late));
        MainArc(sim).Done = true;
        Assert.True(MainStory.Ready(sim, late));
        var ghost = sim.MainStory.Arcs.First(a => a.Id == "t_ghost");
        var bait = sim.MainStory.Arcs.First(a => a.Id == "t_bait");
        sim.Mech.ResearchAll = true;
        Assert.True(MainStory.Ready(sim, bait));
        ghost.Known = true; // aynı aile (sinyal) açıkken ikincisi duyulmaz
        Assert.False(MainStory.Ready(sim, bait));
        ghost.Done = true;
        Assert.True(MainStory.Ready(sim, bait));
    }

    [Fact]
    public void Companion_BetraysAtPenultimateStep_AndCanBeReachedOnlyWithBondAndHope()
    {
        var steps = StoryBook.Main!.Steps;
        Assert.Equal("m4_choice", steps[^1].Id);
        Assert.Equal("c4_betrayal", steps[^2].Id); // ihanet sondan bir önceki adımda (kullanıcı 14.12 04:31Z)
        Assert.True(steps.Count(x => x.Id.StartsWith("c")) >= 12);
        var sim = Sim();
        int Idx(string id) => steps.FindIndex(x => x.Id == id);
        void Pick(string step, string opt) { MainArc(sim).Step = Idx(step); Assert.True(MainStory.Choose(sim, MainStory.MainId, opt), step + "/" + opt); }
        MainStory.ApplyFlags(sim, "nehir_met,nehir_aboard");
        var reach = steps[^2].Choice!.First(o => o.Id == "reach");
        Assert.False(MainStory.CanChoose(sim, reach));
        Pick("c1_watch", "ask"); Pick("c2_logbook", "listen"); Pick("c2_grave", "hand");
        Pick("c3_hours", "talk");
        Assert.False(MainStory.CanChoose(sim, reach)); // bağ 3, umut 1: henüz değil
        Pick("c4_half", "here");
        Assert.True(MainStory.CanChoose(sim, reach));
        Pick("c4_betrayal", "reach");
        Assert.True(MainStory.HasFlag(sim, "nehir_reached"));
        Assert.Contains("MS_EPILOGUE_NEHIR_REACHED", MainStory.EpilogueKeys(sim));
    }

    [Fact]
    public void Companion_Lost_FateFollowsGateChoice()
    {
        var sim = Sim();
        var steps = StoryBook.Main!.Steps;
        MainStory.ApplyFlags(sim, "nehir_met,nehir_aboard");
        MainArc(sim).Step = steps.Count - 2;
        Assert.True(MainStory.Choose(sim, MainStory.MainId, "go"));
        Assert.False(MainStory.HasFlag(sim, "nehir_aboard"));
        sim.Ending = "orun";
        Assert.Contains("MS_EPILOGUE_NEHIR_FORGOT", MainStory.EpilogueKeys(sim));
        sim.Ending = "seal";
        Assert.Contains("MS_EPILOGUE_NEHIR_SEALED", MainStory.EpilogueKeys(sim));
        sim.MainStory.Counters["hope"] = 2;
        Assert.Contains("MS_EPILOGUE_NEHIR_SILENT", MainStory.EpilogueKeys(sim));
    }
}
