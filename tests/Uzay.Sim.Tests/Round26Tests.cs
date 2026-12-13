using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Uzay.Sim.Tests;

/// <summary>26. tur: Cosmoteer kararları (komşuluk, ısı, tasarım analizi).</summary>
public class Round26Tests
{
    private readonly ITestOutputHelper _out;
    public Round26Tests(ITestOutputHelper o) => _out = o;

    private static IEnumerable<string> StockShips()
    {
        var dir = Path.Combine(TestData.DataDir, "ships");
        return Directory.GetFiles(dir, "*.json").Select(Path.GetFileNameWithoutExtension).OfType<string>();
    }

    [Fact]
    public void StockDesigns_FireAtLeast30s_BeforeOverheat()
    {
        var bad = new List<string>();
        foreach (var id in StockShips())
        {
            var r = ShipBuilder.Build(TestData.LoadBlueprint(id), Round5Tests.Cat);
            if (r.Design is not { } d) continue;
            float ratio = Heat.Ratio(d);
            float tto = Heat.TimeToOverheat(d);
            _out.WriteLine($"{id}: gen {Heat.Generation(d):0.0} cool {Heat.Cool(d):0.0} ratio {ratio:0.00} t {tto:0}");
            if (tto < 30f) bad.Add($"{id} {tto:0}s");
        }
        Assert.True(bad.Count == 0, string.Join(", ", bad));
    }

    private static PlacedPart PP(string id, float x, float y)
    {
        var d = Round5Tests.Cat.Parts[id];
        return new PlacedPart(d, x, y, 0, d.Width, d.Height);
    }

    [Fact]
    public void Touches_EdgeNeighbours_NotFar_NotOverlap()
    {
        var a = PP("laser", 1f, 1.5f);                       // 2x1: x 0..2
        Assert.True(Layout.Touches(a, PP("radiator", 2.5f, 1.5f)));
        Assert.False(Layout.Touches(a, PP("radiator", 4.5f, 1.5f)));
        Assert.False(Layout.Touches(a, PP("radiator", 1.5f, 1.5f)));
    }

    [Fact]
    public void ReactorNeighbour_FiresFaster_RadiatorCools()
    {
        var bp = new Blueprint { Id = "adj", Hull = "hull_frigate", Parts = new()
        {
            new PartPlacement("reactor_small", 4, 3), new PartPlacement("laser", 6, 2.5f),
            new PartPlacement("laser", 1, 2.5f), new PartPlacement("radiator", 2.5f, 2.5f), new PartPlacement("bridge", 8, 3.5f),
        } };
        var built = ShipBuilder.Build(bp, Round5Tests.Cat);
        Assert.True(built.Design is not null, string.Join("; ", built.Issues));
        var d = built.Design!;
        var info = Layout.For(d);
        int near = d.Parts.ToList().FindIndex(p => p.Def.Id == "laser" && p.CX > 4);
        int far = d.Parts.ToList().FindIndex(p => p.Def.Id == "laser" && p.CX < 3);
        Assert.Equal(Layout.ReactorFire, info.Fire[near], 3);
        Assert.Equal(1f, info.Fire[far], 3);
        Assert.Equal(Layout.RadiatorHeat, info.Heat[far], 3);
        Assert.Same(info, Layout.For(d));                    // önbellek
        Assert.True(Heat.Cool(d) > Heat.BaseCool + Heat.CoolPerCell * d.Hull.Cells);
    }

    [Fact]
    public void Heat_Overheats_SlowsFire_AndRecovers()
    {
        var sim = Round5Tests.NewSim();
        var s = sim.Spawn(Round5Tests.D("battleship_mk2"), Vector2.Zero, 0, 0, AiKind.Pirate);
        int gun = s.Design.Parts.ToList().FindIndex(p => p.Def.IsGun);
        for (int i = 0; i < 10000 && !s.Overheated; i++) Heat.OnShot(s, gun);
        Assert.True(s.Overheated);
        Assert.Equal(Heat.SlowFire, Heat.FireFactor(s), 3);
        for (int i = 0; i < 600 && s.Overheated; i++) Heat.Cooling(s, 0.1f);
        Assert.False(s.Overheated);
        Assert.True(Heat.Fraction(s) <= Heat.ResumeAt + 0.01f);
    }

    [Fact]
    public void Overload_FasterAndHotter_ForPlayerAndFleet()
    {
        var sim = Round5Tests.NewSim();
        var w = Fleet.Add(sim, Round5Tests.D("patrol_corvette"), sim.PlayerShip!.Position + new Vector2(20, 0), "");
        Assert.True(Heat.ToggleOverload(sim));
        Assert.True(w.Overload && sim.PlayerShip!.Overload && sim.Mech.Overload);
        Assert.Equal(Heat.OverloadFire, Heat.FireFactor(w), 3);
        float before = w.Heat;
        int gun = w.Design.Parts.ToList().FindIndex(p => p.Def.IsGun);
        Heat.OnShot(w, gun);
        float hot = w.Heat - before;
        w.Overload = false; w.Heat = 0;
        Heat.OnShot(w, gun);
        Assert.Equal(Heat.OverloadHeat, hot / w.Heat, 2);
        Assert.False(Heat.ToggleOverload(sim));
    }

    [Fact]
    public void Analysis_FlagsBadDesigns_PraisesGood()
    {
        var empty = ShipBuilder.Build(new Blueprint { Id = "e", Hull = "hull_frigate", Parts = new() { new PartPlacement("bridge", 5, 3) } }, Round5Tests.Cat).Design!;
        var f = DesignAnalysis.Analyze(empty).Select(x => x.Key).ToList();
        Assert.Contains("ANALYSIS_NO_WEAPONS", f);
        Assert.Contains("ANALYSIS_NO_ENGINE", f);
        Assert.Equal(2, DesignAnalysis.Worst(empty));
        var hot = DesignAnalysis.Analyze(Round5Tests.D("battleship_mk2")).Select(x => x.Key);
        Assert.Contains(hot, k => k.StartsWith("ANALYSIS_HEAT"));
        Assert.True(DesignAnalysis.Worst(Round5Tests.D("patrol_corvette")) <= 1);
    }

    [Fact]
    public void Radiators_RequireTech_SmallIsFree()
    {
        var sim = Round5Tests.NewSim();
        Assert.False(Research.PartLocked(sim, "radiator"));
        Assert.True(Research.PartLocked(sim, "radiator_large"));
    }

    private static Simulation EraSim(int era)
    {
        var sim = Round5Tests.NewSim();
        foreach (var t in Research.Techs.Where(t => t.Era < era)) sim.Mech.Techs.Add(t.Id);
        return sim;
    }

    private static void DockAtRepublic(Simulation sim)
    {
        var sys = sim.Galaxy.Systems.First(s => Reputation.RepublicOf(sim, s) is not null && s.Stations.Count > 0);
        sim.DebugEnterSystem(sys.Id, sys.Stations[0].Position);
        sim.PlayerShip!.Position = sim.Stations.First().Position;
        sim.PlayerShip!.Velocity = Vector2.Zero;
    }

    [Fact]
    public void DesignOrder_OnlyLateGame_AtRepublic()
    {
        var sim = EraSim(2);
        DockAtRepublic(sim);
        Assert.Null(DesignOrders.Offer(sim));
        sim = EraSim(3);
        DockAtRepublic(sim);
        var o = DesignOrders.Offer(sim);
        Assert.NotNull(o);
        Assert.Equal(o, DesignOrders.Offer(sim)); // belirlenimci
    }

    [Fact]
    public void DesignOrder_Deliver_PaysAndLicenses_Once()
    {
        var sim = EraSim(5);
        DockAtRepublic(sim);
        Assert.NotNull(sim.DockedStation(sim.PlayerShip!));
        var o = DesignOrders.Offer(sim)!;
        var d = new[] { "battleship_mk2", "heavy_cruiser_mk2", "dreadnought", "interceptor_mk2", "strike_destroyer_mk2", "battleship" }
            .Select(Round5Tests.D).FirstOrDefault(x => DesignOrders.Misses(o, x).Count == 0);
        if (d is null) { Assert.NotEmpty(DesignOrders.Misses(o, Round5Tests.D("light_scout"))); return; }
        float before = sim.Credits;
        Assert.Equal(TradeResult.NotSold, DesignOrders.Deliver(sim, Round5Tests.D("mining_barge")));
        Assert.Equal(TradeResult.Ok, DesignOrders.Deliver(sim, d));
        Assert.True(sim.Credits > before);
        Assert.Single(sim.Mech.Licenses);
        Assert.Null(DesignOrders.Offer(sim));
        Assert.Equal(TradeResult.NoMarket, DesignOrders.Deliver(sim, d));
    }

    [Fact]
    public void Royalty_Capped_PerLicense_AndDaily_AndExpires()
    {
        var sim = EraSim(3);
        for (int i = 0; i < 5; i++) sim.Mech.Licenses.Add(new DesignLicense("republic_a", "x" + i, 999, 10));
        Assert.Equal(DesignOrders.DailyCap, DesignOrders.DailyRoyalty(sim), 1);
        sim.Mech.Licenses.Clear();
        sim.Mech.Licenses.Add(new DesignLicense("republic_a", "x", 999, 10));
        Assert.Equal(DesignOrders.PerLicenseCap, DesignOrders.DailyRoyalty(sim), 1);
        sim.Day = 11;
        Assert.Equal(0, DesignOrders.DailyRoyalty(sim));
        DesignOrders.OnNewDay(sim);
        Assert.Empty(sim.Mech.Licenses);
        Assert.True(DesignOrders.Royalty(Round5Tests.D("dreadnought")) <= DesignOrders.PerLicenseCap);
    }

    private static Simulation ArenaSim()
    {
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        var eco = TestData.LoadEconomy();
        sim.SetupGalaxy(GalaxyGenerator.Generate(TestData.LoadGalaxy() with { SystemCount = 1 }, eco, 7), eco);
        return sim;
    }

    [Fact]
    public void Arena_StrongerSideWins_Deterministic()
    {
        var a = Round5Tests.D("heavy_cruiser");
        var b = Round5Tests.D("pirate_raider");
        var r1 = Arena.Fight(ArenaSim(), a, 1, b, 2);
        var r2 = Arena.Fight(ArenaSim(), a, 1, b, 2);
        _out.WriteLine(r1.ToString());
        Assert.Equal(1, r1.Winner);
        Assert.Equal(2, r1.LostB);
        Assert.True(r1.DamageA > r1.DamageB);
        Assert.Equal(r1, r2);
    }

    [Fact]
    public void Duel_LoadsBlueprintFile_RejectsBadOnes()
    {
        var json = File.ReadAllText(Path.Combine(TestData.DataDir, "ships", "patrol_corvette.json"));
        var (d, err) = Arena.LoadDuel(json, Round5Tests.Cat);
        Assert.NotNull(d);
        Assert.Equal("", err);
        Assert.Equal("DUEL_ERR_JSON", Arena.LoadDuel("{bozuk", Round5Tests.Cat).Error);
        Assert.Equal("DUEL_ERR_HULL", Arena.LoadDuel("{\"id\":\"x\",\"hull\":\"yok\"}", Round5Tests.Cat).Error);
        Assert.Equal("DUEL_ERR_PART", Arena.LoadDuel("{\"id\":\"x\",\"hull\":\"hull_frigate\",\"parts\":[{\"part\":\"yok\",\"x\":1,\"y\":1}]}", Round5Tests.Cat).Error);
    }

    [Fact]
    public void SoftStart_ProtectsStartAndNeighbours_InFirstEra()
    {
        var sim = Round5Tests.NewSim();
        int start = sim.Galaxy.StartSystem;
        Assert.True(SoftStart.Protected(sim, start));
        var far = sim.Galaxy.Systems.FirstOrDefault(s => sim.Galaxy.Path(start, s.Id) is { Count: > SoftStart.Jumps });
        if (far is not null) Assert.False(SoftStart.Protected(sim, far.Id));
        foreach (var t in Research.Techs.Where(t => t.Era == 1)) sim.Mech.Techs.Add(t.Id);
        Assert.False(SoftStart.Protected(sim, start));
    }

    [Fact]
    public void SimLod_OnlyFarShips_WhenCrowded()
    {
        var sim = Round5Tests.NewSim();
        var near = sim.Spawn(Round5Tests.D("pirate_raider"), sim.PlayerShip!.Position + new Vector2(50, 0), 0, 1, AiKind.Pirate);
        var far = sim.Spawn(Round5Tests.D("pirate_raider"), sim.PlayerShip!.Position + new Vector2(2000, 0), 0, 1, AiKind.Pirate);
        var focus = sim.PlayerShip!.Position;
        Assert.False(SimLod.SkipThink(sim, far, 1, 50, focus));
        Assert.False(SimLod.SkipThink(sim, near, 1, 500, focus));
        int skipped = Enumerable.Range(0, 30).Count(t => SimLod.SkipThink(sim, far, t, 500, focus));
        Assert.Equal(20, skipped);
    }

    [Fact]
    public void SimLod_TwoHundredShips_StepsFast()
    {
        var sim = Round5Tests.NewSim();
        var p = sim.PlayerShip!.Position;
        for (int i = 0; i < 220; i++)
            sim.Spawn(Round5Tests.D(i % 2 == 0 ? "pirate_raider" : "patrol_corvette"), p + new Vector2(300 + (i % 20) * 30, (i / 20) * 30 - 150), 0, i % 2, AiKind.Pirate);
        var sw = System.Diagnostics.Stopwatch.StartNew();
        for (int i = 0; i < 120; i++) sim.Update(1.0 / 60);
        _out.WriteLine($"220 gemi, 120 adım: {sw.ElapsedMilliseconds} ms");
        Assert.True(sw.ElapsedMilliseconds < 4000);
    }
}
