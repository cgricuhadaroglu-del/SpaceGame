using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Uzay.Sim.Tests;

/// <summary>27-30. tur: mürettebat lojistiği (C11), yangın/yırtılma (C12).</summary>
public class Round27Tests
{
    private readonly ITestOutputHelper _out;
    public Round27Tests(ITestOutputHelper o) => _out = o;

    internal static IEnumerable<string> StockShips() =>
        Directory.GetFiles(Path.Combine(TestData.DataDir, "ships"), "*.json").Select(Path.GetFileNameWithoutExtension).OfType<string>();

    [Fact]
    public void StockDesigns_LogisticsFactor_Reasonable()
    {
        var low = new List<string>();
        foreach (var id in StockShips())
        {
            var d = ShipBuilder.Build(TestData.LoadBlueprint(id), Round5Tests.Cat).Design;
            if (d is null) continue;
            var i = Logistics.For(d);
            _out.WriteLine($"{id}: runners {i.Runners:0.0} demand {i.Demand:0.0} factor {i.Factor:0.00}");
            if (i.Factor < 0.6f) low.Add($"{id} {i.Factor:0.00}");
        }
        Assert.True(low.Count == 0, string.Join(", ", low));
    }
}

public class CrewLogisticsTests
{
    private static ShipDesign Build(params PartPlacement[] parts) =>
        ShipBuilder.Build(new Blueprint { Id = "lg", Hull = "hull_frigate", Parts = parts.ToList() }, Round5Tests.Cat).Design!;

    [Fact]
    public void Corridor_ShortensSupplyPath_QuartersAddRunners()
    {
        var bare = Build(new("reactor_small", 2, 3), new("laser", 8, 2.5f), new("bridge", 8, 3.5f));
        var corr = Build(new("reactor_small", 2, 3), new("laser", 8, 2.5f), new("bridge", 8, 3.5f),
            new("corridor", 3.5f, 2.5f), new("corridor", 4.5f, 2.5f), new("corridor", 5.5f, 2.5f), new("corridor", 6.5f, 2.5f));
        int gun(ShipDesign d) => d.Parts.ToList().FindIndex(p => p.Def.Id == "laser");
        Assert.True(Logistics.For(corr).Distance[gun(corr)] < Logistics.For(bare).Distance[gun(bare)]);
        var q = Build(new("reactor_small", 2, 3), new("laser", 8, 2.5f), new("bridge", 8, 3.5f), new("quarters", 5, 3));
        Assert.Equal(Logistics.For(bare).Runners + Logistics.QuartersCrew, Logistics.For(q).Runners, 2);
    }

    [Fact]
    public void Buffer_DrainsOnFire_AndCrewRefills()
    {
        var sim = Round5Tests.NewSim();
        var s = sim.Spawn(Round5Tests.D("heavy_cruiser"), new Vector2(3000, 3000), 0, 1, AiKind.Pirate);
        int g = s.Design.Parts.ToList().FindIndex(p => Logistics.IsSupplied(p.Def));
        var c = Logistics.State(s);
        for (int k = 0; k < Logistics.BufferShots; k++) { Assert.True(Logistics.CanFire(sim, s, g)); Logistics.OnShot(sim, s, g); }
        Assert.False(Logistics.CanFire(sim, s, g));
        Assert.NotEmpty(Logistics.Runners(s, 1.0));
        for (int k = 0; k < 120; k++) Logistics.Supply(s, c, 1f / 60);
        Assert.True(c.Buffer[g] > 0);
    }

    [Fact]
    public void FarShips_InBigBattle_UseAbstractPool()
    {
        var sim = Round5Tests.NewSim();
        for (int i = 0; i < SimLod.FullSimCap + 5; i++) sim.Spawn(Round5Tests.D("pirate_raider"), new Vector2(-5000 - i * 20, 0), 0, 1, AiKind.Pirate);
        var far = sim.Ships.Last();
        Assert.False(Logistics.Physical(sim, far));
        int g = far.Design.Parts.ToList().FindIndex(p => Logistics.IsSupplied(p.Def));
        for (int k = 0; k < 20; k++) { Assert.True(Logistics.CanFire(sim, far, g)); Logistics.OnShot(sim, far, g); }
        Assert.Null(far.CrewLog);
        Assert.InRange(Logistics.FireFactor(sim, far), 0.01f, 1f);
        Assert.True(Logistics.Physical(sim, sim.PlayerShip!));
    }

    [Fact]
    public void Fire_Starts_Burns_AndIsPutOut()
    {
        var sim = Round5Tests.NewSim();
        var s = sim.Spawn(Round5Tests.D("heavy_cruiser"), new Vector2(3000, 3000), 0, 1, AiKind.Pirate);
        int part = s.Design.Parts.ToList().FindIndex(p => p.Def.Category == PartCategory.Reactor);
        var c = Logistics.State(s);
        for (int t = 0; t < 400 && c.Fire[part] <= 0; t++) { sim.Update(1.0 / 60); DamageControl.OnHit(sim, s, part, s.Design.Parts[part].Def.Hp * 0.5f, 0, DamageType.Explosive); s.PartHp[part] = s.Design.Parts[part].Def.Hp; }
        Assert.True(c.Fire[part] > 0);
        float hp = s.PartHp[part];
        DamageControl.Step(sim, s, 0.5f);
        Assert.True(s.PartHp[part] < hp);
        for (int t = 0; t < 40 && c.Fire[part] > 0; t++) DamageControl.Step(sim, s, 0.25f);
        Assert.Equal(0, c.Fire[part]);
        Assert.True(s.FiresOut >= 1);
    }

    [Fact]
    public void Breach_Leaks_ThenCrewPatches()
    {
        var sim = Round5Tests.NewSim();
        var s = sim.Spawn(Round5Tests.D("heavy_cruiser"), new Vector2(3000, 3000), 0, 1, AiKind.Pirate);
        DamageControl.OnHit(sim, s, -1, 0, s.HullMax * 0.1f, DamageType.Kinetic);
        Assert.Equal(1, DamageControl.Breaches(s));
        float hull = s.HullHp;
        DamageControl.Step(sim, s, 1f);
        Assert.True(s.HullHp < hull);
        for (int t = 0; t < 60 && DamageControl.Breaches(s) > 0; t++) DamageControl.Step(sim, s, 0.5f);
        Assert.Equal(0, DamageControl.Breaches(s));
        Assert.True(Logistics.Capacity(s) > 0);
    }

    [Fact]
    public void QuietCrew_RepairsDamagedParts()
    {
        var sim = Round5Tests.NewSim();
        var s = sim.Spawn(Round5Tests.D("heavy_cruiser"), new Vector2(3000, 3000), 0, 1, AiKind.Pirate);
        var c = Logistics.State(s);
        int part = 0;
        s.PartHp[part] = s.Design.Parts[part].Def.Hp * 0.5f;
        c.SinceHit = DamageControl.QuietTime;
        for (int t = 0; t < 10; t++) DamageControl.Step(sim, s, 1f);
        Assert.True(s.PartHp[part] > s.Design.Parts[part].Def.Hp * 0.5f);
    }
}

public class CustomHullTests
{
    private static HullDef T => Round5Tests.Cat.Hulls["hull_frigate"];

    [Fact]
    public void TemplateShape_IsValid_AndSameStats()
    {
        var shape = CustomHull.FromTemplate(T);
        Assert.Null(CustomHull.Check(T, shape));
        var h = CustomHull.Make(T, shape);
        Assert.True(h.Custom);
        Assert.Equal(T.Cells, h.Cells);
        Assert.Equal(T.Hp, h.Hp, 2);
        Assert.Equal(T.Price * CustomHull.Premium, h.Price, 1);
    }

    [Fact]
    public void Grow_ScalesStats_AndLimitsApply()
    {
        var canvas = CustomHull.Padded(CustomHull.FromTemplate(T));
        // sağa (buruna) 2 sütun ekle
        int y0 = CustomHull.Pad, x0 = CustomHull.Pad + T.Width;
        for (int y = y0; y < y0 + T.Height; y++) for (int x = x0; x < x0 + 2; x++) canvas = CustomHull.Set(canvas, x, y, true);
        var (shape, _) = CustomHull.Normalize(canvas, Array.Empty<PartPlacement>());
        Assert.Null(CustomHull.Check(T, shape));
        var h = CustomHull.Make(T, shape);
        Assert.True(h.Hp > T.Hp && h.Mass > T.Mass && h.MassLimit > T.MassLimit);
        // tek kopuk hücre → bölünmüş
        var split = CustomHull.Set(canvas, 0, 0, true);
        Assert.Equal("SHAPE_ERR_SPLIT", CustomHull.Check(T, split));
        // aşırı büyük → sınır
        var big = CustomHull.Padded(Enumerable.Repeat(new string('#', CustomHull.MaxWidth(T)), CustomHull.MaxHeight(T)).ToArray());
        Assert.Equal("SHAPE_ERR_BIG", CustomHull.Check(T, big));
        Assert.Equal("SHAPE_ERR_SMALL", CustomHull.Check(T, new[] { "##" }));
    }

    [Fact]
    public void Blueprint_WithShape_BuildsCustomHull_PartsShiftOnNormalize()
    {
        var bp = TestData.LoadBlueprint("heavy_frigate");
        var canvas = CustomHull.Padded(CustomHull.FromTemplate(T));
        var parts = bp.Parts.Select(p => p with { X = p.X + CustomHull.Pad, Y = p.Y + CustomHull.Pad }).ToList();
        // burnun önüne bir sütun ekle
        for (int y = CustomHull.Pad; y < CustomHull.Pad + T.Height; y++) canvas = CustomHull.Set(canvas, CustomHull.Pad + T.Width, y, true);
        var (shape, back) = CustomHull.Normalize(canvas, parts);
        Assert.Equal(bp.Parts[0].X, back[0].X, 3);
        var r = ShipBuilder.Build(bp with { Shape = shape, Parts = back }, Round5Tests.Cat);
        Assert.NotNull(r.Design);
        Assert.True(r.Design!.Hull.Custom);
        Assert.Equal(T.Width + 1, r.Design.Hull.Width);
        Assert.DoesNotContain(r.Issues, i => i.Code == BuildIssueCode.BadShape);
        var bad = ShipBuilder.Build(bp with { Shape = new[] { "#" } }, Round5Tests.Cat);
        Assert.Contains(bad.Issues, i => i.Code == BuildIssueCode.BadShape);
    }

    [Fact]
    public void Shape_SurvivesJsonRoundTrip()
    {
        var bp = new Blueprint { Id = "x", Hull = "hull_frigate", Shape = new[] { "##", "##" } };
        var json = System.Text.Json.JsonSerializer.Serialize(bp);
        var back = System.Text.Json.JsonSerializer.Deserialize<Blueprint>(json)!;
        Assert.Equal(bp.Shape, back.Shape);
    }
}

public class PartVariantTests
{
    private static GameCatalog Cat => Round5Tests.Cat;

    [Fact]
    public void Variants_GeneratedFromData_WithExpectedMods()
    {
        var b = Cat.Parts["laser"];
        var h = Cat.Parts["laser@hardened"];
        Assert.Equal(b.Hp * 1.6f, h.Hp, 2);
        Assert.Equal(b.Art, h.Art);
        Assert.True(h.HasTag("variant"));
        var o = Cat.Parts["laser@overcharged"];
        Assert.True(o.Damage > b.Damage && o.PowerDraw > b.PowerDraw);
        Assert.False(Cat.Parts.ContainsKey("corridor@hardened"));
        Assert.DoesNotContain(Cat.Parts.Values, p => p.Unique && Variants.IsVariant(p.Id));
        foreach (var id in PartRefit.RelicPool) Assert.True(Cat.Parts.ContainsKey(id + "@relic"), id);
    }

    [Fact]
    public void VariantLock_FollowsTech_AndBase()
    {
        var sim = Round5Tests.NewSim();
        Assert.True(Research.PartLocked(sim, "laser@hardened"));
        sim.Mech.Techs.Add("t_variants");
        Assert.False(Research.PartLocked(sim, "laser@hardened"));
        Assert.True(Research.PartLocked(sim, "laser@overcharged"));
        Assert.False(Research.PartLocked(sim, "laser@relic"));
        Assert.True(Research.PartLocked(sim, "laser_t3@hardened")); // temel kilitli
    }

    [Fact]
    public void Refit_ConvertsStock_ForFee()
    {
        var sim = Round5Tests.NewSim();
        sim.Mech.Techs.Add("t_variants");
        var p = sim.PlayerShip!;
        var st = sim.Stations.First(s => PartRefit.Service(s));
        p.Position = st.Position; p.Velocity = Vector2.Zero;
        Assert.Equal(TradeResult.NotEnoughStock, PartRefit.Convert(sim, p, st, Cat, "laser", "hardened"));
        sim.Inventory["laser"] = 1;
        sim.Credits = 10000;
        Assert.Contains(PartRefit.Options(sim, Cat), o => o.Variant.Id == "laser@hardened" && !o.Locked);
        Assert.Equal(TradeResult.NoMarket, PartRefit.Convert(sim, p, st, Cat, "laser", "relic"));
        Assert.Equal(TradeResult.Ok, PartRefit.Convert(sim, p, st, Cat, "laser", "hardened"));
        Assert.Equal(0, sim.Inventory["laser"]);
        Assert.Equal(1, sim.Inventory["laser@hardened"]);
        Assert.True(sim.Credits < 10000);
    }

    [Fact]
    public void Relic_FromAnomaly_IsDeterministic()
    {
        var a = Round5Tests.NewSim();
        var b = Round5Tests.NewSim();
        Assert.Equal(PartRefit.GrantRelic(a, 5), PartRefit.GrantRelic(b, 5));
        Assert.EndsWith("@relic", a.Mech.LastRelic);
        var design = ShipBuilder.Build(new Blueprint { Id = "r", Hull = "hull_frigate", Parts = new() { new(a.Mech.LastRelic!, 6, 3) } }, Cat);
        Assert.NotNull(design.Design);
    }
}

public class ChangelogTests
{
    [Fact]
    public void Changelog_Parses_NewestFirst_BothLanguages()
    {
        var f = ChangelogFile.Parse(File.ReadAllText(Path.Combine(TestData.DataDir, "changelog.json")));
        Assert.Contains(f.Channel, ChangelogFile.Channels);
        Assert.NotEmpty(f.Entries);
        var versions = f.Entries.Select(e => new Version(e.Version)).ToList();
        Assert.Equal(versions.OrderByDescending(v => v), versions);
        foreach (var e in f.Entries) { Assert.NotEmpty(e.Tr); Assert.Equal(e.Tr.Count, e.En.Count); }
        Assert.True(f.IsNewerThan("0.1"));
        Assert.False(f.IsNewerThan(f.Latest!.Version));
        Assert.Same(f.Latest!.En, ChangelogFile.Lines(f.Latest, "en"));
        Assert.Same(f.Latest!.Tr, ChangelogFile.Lines(f.Latest, "tr_TR"));
    }
}

public class QuestLogTests
{
    [Fact]
    public void QuestLog_ListsContracts_Uniques_AndAlert()
    {
        var sim = Round5Tests.NewSim();
        Assert.DoesNotContain(QuestLog.Entries(sim), e => e.Kind == "delivery");
        int far = sim.Galaxy.Systems.First(s => s.Id != sim.CurrentSystem.Id).Id;
        sim.Contracts.Add(new Contract { Id = "c1", FromStation = "x", ToStation = "y", ToSystem = far, Good = "food", Amount = 5, Reward = 900 });
        sim.Contracts.Add(new Contract { Id = "c2", Kind = Contracts.Bounty, FromSystem = sim.CurrentSystem.Id, FromStation = "x", ToStation = "y", ToSystem = far, Good = "", Kills = 3, Progress = 3, Reward = 500 });
        var e = QuestLog.Entries(sim);
        var d = Assert.Single(e, x => x.Id == "c1");
        Assert.Equal("delivery", d.Kind);
        Assert.Equal(5, d.Need);
        Assert.True(d.Jumps >= 1);
        var b = Assert.Single(e, x => x.Id == "c2");
        Assert.Equal("bounty_return", b.Kind);
        Assert.Equal(0, b.Jumps);
        if (sim.Mech.Uniques.Count > 0)
        {
            sim.Mech.Uniques[0] = sim.Mech.Uniques[0] with { Known = true };
            Assert.Contains(QuestLog.Entries(sim), x => x.Kind == "unique" && x.Id == sim.Mech.Uniques[0].Id);
        }
        sim.Mech.SiteAlert = new SiteAlert("raid", 0, far, 3, 100);
        Assert.Equal("alert", QuestLog.Entries(sim)[0].Kind);
    }
}

public class CheatTests
{
    [Fact]
    public void Cheats_Work_AndDisableAchievements()
    {
        var sim = Round5Tests.NewSim();
        float c0 = sim.Credits;
        Assert.False(Cheats.Run(sim, "nonsense").Ok);
        Assert.False(sim.Mech.Cheated);
        Assert.True(Cheats.Run(sim, "kredi 5000").Ok);
        Assert.Equal(c0 + 5000, sim.Credits, 1);
        Assert.True(sim.Mech.Cheated);
        Assert.Empty(Achievements.Check(sim));
        Assert.True(Cheats.Run(sim, "teknoloji 2").Ok);
        Assert.Contains("t_variants", sim.Mech.Techs);
        Assert.DoesNotContain("t_overcharge", sim.Mech.Techs);
        if (!sim.ShipyardDesigns.Any(d => d.Blueprint.Id == "heavy_cruiser")) sim.ShipyardDesigns.Add(Round5Tests.D("heavy_cruiser"));
        int before = Fleet.Members(sim).Count();
        Assert.True(Cheats.Run(sim, "filo heavy_cruiser 2").Ok);
        Assert.Equal(before + 2, Fleet.Members(sim).Count());
        Assert.True(Cheats.Run(sim, "harita").Ok);
        Assert.All(sim.Galaxy.Systems, s => Assert.True(s.Known));
        Assert.True(Cheats.Run(sim, "parca laser@hardened 2", Round5Tests.Cat).Ok);
        Assert.Equal(2, sim.Inventory["laser@hardened"]);
        Assert.False(Cheats.Run(sim, "parca nope", Round5Tests.Cat).Ok);
        Assert.True(Cheats.Run(sim, "tanri").Ok);
        var p = sim.PlayerShip!;
        float hp = p.HullHp;
        Uzay.Sim.Combat.CombatModel.ApplyHit(sim, p, p.Position, -1, 1000, DamageType.Kinetic);
        Assert.Equal(hp, p.HullHp);
        Assert.True(Cheats.Run(sim, "savas 3").Ok);
        // kayıttan geçer
        Assert.True(sim.Mech.Clone().Cheated);
    }
}

public class TechCurveTests
{
    [Fact]
    public void LateEras_AreTimeLocked_EvenWithPoints()
    {
        var sim = Round5Tests.NewSim();
        sim.Mech.ResearchExtra = 1_000_000;
        foreach (var t in Research.Techs.Where(t => t.Era == 1)) Assert.Equal(TradeResult.Ok, Research.Learn(sim, t.Id));
        Assert.Equal(TradeResult.NoMarket, Research.Learn(sim, "t_missiles")); // 2. çağ da takvimli (19:42Z, 20 saat eğrisi)
        sim.Day = Research.EraMinDay[2];
        foreach (var t in Research.Techs.Where(t => t.Era == 2)) Assert.Equal(TradeResult.Ok, Research.Learn(sim, t.Id));
        Assert.Equal(3, Research.Era(sim));
        // 3. çağ teknolojileri 20. günden önce açılmaz
        Assert.Equal(TradeResult.NoMarket, Research.Learn(sim, "t_rail"));
        sim.Day = Research.EraMinDay[3];
        Assert.Equal(TradeResult.Ok, Research.Learn(sim, "t_rail"));
        foreach (var t in Research.Techs.Where(t => t.Era == 3)) Research.Learn(sim, t.Id);
        Assert.Equal(4, Research.Era(sim));
        Assert.Equal(TradeResult.NoMarket, Research.Learn(sim, "t_plasma"));
        sim.Day = Research.EraMinDay[4];
        foreach (var t in Research.Techs.Where(t => t.Era == 4)) Research.Learn(sim, t.Id);
        Assert.Equal(5, Research.Era(sim));
        Assert.Equal(TradeResult.NoMarket, Research.Learn(sim, "t_void"));
        Assert.True(Research.PartLocked(sim, "void_lance"));
        sim.Day = Research.EraMinDay[5];
        Assert.Equal(TradeResult.Ok, Research.Learn(sim, "t_void"));
    }

    [Fact]
    public void Costs_RiseByEra_AndT5PathIsLong()
    {
        var sim = Round5Tests.NewSim();
        var t5 = Research.Techs.First(t => t.Id == "t_void");
        Assert.True(ResearchQueue.Cost(sim, t5) >= 4 * t5.Cost - 1);
        // en ucuz yol: her çağda gereken en ucuz teknolojiler + ilk T5 silahı
        float path = 0;
        for (int e = 1; e < Research.MaxEra; e++)
            path += Research.Techs.Where(t => t.Era == e).Select(t => ResearchQueue.Cost(sim, t)).OrderBy(c => c).Take(Research.Needs(e)).Sum();
        path += ResearchQueue.Cost(sim, t5);
        Assert.True(path > 1500, $"T5 yolu {path} puan");
        Assert.True(Research.EraMinDay[5] * 300 / 3600f >= 10, "T5 en erken 10 saatten sonra");
    }

    [Fact]
    public void Invest_IsCapped_PerDay()
    {
        var sim = Round5Tests.NewSim();
        var p = sim.PlayerShip!;
        var st = sim.Stations.First();
        p.Position = st.Position; p.Velocity = Vector2.Zero;
        sim.Credits = 1_000_000;
        for (int i = 0; i < Research.InvestPerDay; i++) Assert.Equal(TradeResult.Ok, Research.Invest(sim, p));
        Assert.Equal(TradeResult.Busy, Research.Invest(sim, p));
        sim.Day++;
        Assert.Equal(TradeResult.Ok, Research.Invest(sim, p));
    }
}

public class Mk3DesignTests
{
    [Theory]
    [InlineData("heavy_cruiser_mk3", "heavy_cruiser_mk2")]
    [InlineData("battleship_mk3", "battleship_mk2")]
    [InlineData("dreadnought_mk3", "dreadnought")]
    public void Mk3_IsValid_CoolerAndBetterSupplied(string mk3, string baseId)
    {
        var r = ShipBuilder.Build(TestData.LoadBlueprint(mk3), Round5Tests.Cat);
        Assert.True(r.IsValid, string.Join(",", r.Issues.Select(i => i.Code)));
        var b = Round5Tests.D(baseId);
        Assert.True(Heat.Ratio(r.Design!) < Heat.Ratio(b));
        Assert.True(Logistics.For(r.Design!).Factor >= Logistics.For(b).Factor);
        Assert.Contains(r.Design!.Parts, p => p.Def.Id == "quarters");
    }
}
