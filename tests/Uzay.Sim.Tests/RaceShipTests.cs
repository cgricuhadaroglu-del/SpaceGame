using Uzay.Sim;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

/// <summary>v0.57: ırka özel gövde biçimli hazır gemiler (tools/Uzay.ShipGen) ve kadim ırk (Kül, Sayıcılar) sistemleri.</summary>
public class RaceShipTests
{
    private static readonly string[] Races = { "kehribar", "mavi", "korsan", "orun", "kul", "orgu" };
    private static readonly EconomyDef Eco = TestData.LoadEconomy();

    private static Simulation World(int seed = 42, int rev = GalaxyGenerator.CurrentRev)
    {
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim.SetupGalaxy(GalaxyGenerator.Generate(TestData.LoadGalaxy(), Eco, seed, rev), Eco);
        sim.Catalog = Round5Tests.Cat;
        foreach (var id in Eco.FleetShips) sim.ShipyardDesigns.Add(Round5Tests.D(id));
        foreach (var id in TestData.BlueprintIds.OrderBy(x => x, StringComparer.Ordinal))
            if (TestData.LoadBlueprint(id) is { Race: not null }) sim.RaceShips.Add(Round5Tests.D(id));
        return sim;
    }

    [Fact]
    public void EveryRace_HasEveryClass_ValidAndInItsSizeClass()
    {
        foreach (var race in Races)
            for (int k = 0; k < RaceKit.Roles.Length; k++)
            {
                var bp = TestData.LoadBlueprint(race + "_" + RaceKit.Roles[k]);
                Assert.Equal(race, bp.Race);
                Assert.Equal(race, bp.Look);
                Assert.Equal(RaceKit.Roles[k], bp.Role);
                Assert.NotNull(bp.Shape);
                var r = ShipBuilder.Build(bp, Round5Tests.Cat);
                Assert.True(r.IsValid, $"{bp.Id}: {string.Join(",", r.Issues.Select(x => x.Code))}");
                Assert.Equal(k <= 1 ? 1 : k == 2 ? 2 : k == 3 ? 3 : 4, r.Design!.Hull.SizeClass);
                if (k > 0) Assert.Contains(r.Design.Parts, p => p.Def.IsGun);
            }
    }

    /// <summary>Irk dili gövdede: Mavi ve Orun yalnız yuvarlak köşe, Kül yalnız kama/üçgen, Sayıcılar biçimsiz kare, Korsan asimetrik.</summary>
    [Fact]
    public void Silhouettes_FollowRaceLanguage()
    {
        foreach (var race in Races)
            foreach (var role in RaceKit.Roles)
            {
                var shape = TestData.LoadBlueprint(race + "_" + role).Shape!;
                var fams = shape.SelectMany(r => r).Where(CellShapes.IsShaped).Select(CellShapes.Family).Distinct().ToList();
                bool mirrored = shape.Select((r, y) => r.PadRight(CustomHull.Width(shape), '.').Select(c => c == '.').SequenceEqual(
                    shape[shape.Length - 1 - y].PadRight(CustomHull.Width(shape), '.').Select(c => c == '.'))).All(x => x);
                switch (race)
                {
                    case "mavi" or "orun": Assert.Equal(new[] { 3 }, fams); Assert.True(mirrored); break;
                    case "kul": Assert.All(fams, f => Assert.True(f is 0 or 1)); Assert.NotEmpty(fams); break;
                    case "orgu": Assert.Empty(fams); break;
                    case "korsan": Assert.False(mirrored, race + "_" + role); break;
                    case "kehribar": Assert.Contains(2, fams); Assert.True(mirrored); break;
                }
            }
    }

    [Fact]
    public void RaceKit_SwapsToOwnShips_ElderRacesAlways()
    {
        var sim = World();
        var patrol = Round5Tests.D("patrol_corvette");
        var cruiser = Round5Tests.D("heavy_cruiser");
        Assert.Equal("kul_corvette", RaceKit.For(sim, patrol, "kul").Blueprint.Id);
        Assert.Equal("orgu_cruiser", RaceKit.For(sim, cruiser, "orgu").Blueprint.Id);
        Assert.Equal("orun_cruiser", RaceKit.For(sim, cruiser, "orun").Blueprint.Id);
        Assert.Equal("korsan_cruiser", RaceKit.For(sim, cruiser, "korsan", always: true).Blueprint.Id);
        // karo gövdeli v0.56 gemisi cumhuriyetlerde hep ırk gemisine döner
        Assert.Equal("mavi_corvette", RaceKit.For(sim, Round5Tests.D("arrow_corvette"), "mavi").Blueprint.Id);
        Assert.Equal("kehribar_battleship", RaceKit.For(sim, Round5Tests.D("siege_battleship"), "kehribar").Blueprint.Id);
        // üslup yoksa ya da ırk gemisi yüklü değilse tasarım aynı kalır
        Assert.Same(patrol, RaceKit.For(sim, patrol, ""));
        sim.RaceShips.Clear();
        Assert.Equal("patrol_corvette", RaceKit.For(sim, patrol, "kul").Blueprint.Id);
    }

    [Fact]
    public void RaceShips_AreFoundById_ForFleetAndTaskGroups()
    {
        var sim = World();
        Assert.NotNull(Fleet.FindDesign(sim, "orun_frigate"));
        Assert.Null(Fleet.FindDesign(sim, "yok_boyle_gemi"));
    }

    [Theory]
    [InlineData(1)] [InlineData(7)] [InlineData(42)] [InlineData(1234)]
    public void Elders_OwnSystemsWithStations_WithoutTouchingTheRest(int seed)
    {
        var def = TestData.LoadGalaxy();
        var old = GalaxyGenerator.Generate(def, Eco, seed, rev: 0);
        var g = GalaxyGenerator.Generate(def, Eco, seed);
        Assert.Equal(GalaxyGenerator.CurrentRev, g.WorldRev);
        var elders = def.Factions.Where(f => f.Elder).ToList();
        Assert.Equal(new[] { "kul", "orgu" }, elders.Select(f => f.ArtStyle));
        Assert.DoesNotContain(old.Systems, s => old.Faction(s.Owner).Elder); // eski kayıtların dünyası aynı
        foreach (var e in elders)
        {
            var own = g.Systems.Where(s => s.Owner == e.Id).ToList();
            Assert.InRange(own.Count, 1, 4);
            Assert.All(own, s => Assert.NotEmpty(s.Stations));
            Assert.All(own, s => Assert.True(!s.RareZone && !s.HasNest && s.Id != g.StartSystem));
        }
        for (int i = 0; i < g.Systems.Count; i++)
        {
            var a = old.Systems[i]; var b = g.Systems[i];
            Assert.Equal(a.Name, b.Name);
            Assert.Equal(a.Gates.Select(x => x.Id), b.Gates.Select(x => x.Id));
            // var olan istasyonlar yerinde; kadim sistemlere yalnız ekleme yapılır
            Assert.Equal(a.Stations.Select(x => x.Id), b.Stations.Select(x => x.Id).Take(a.Stations.Count));
            if (!g.Faction(b.Owner).Elder) { Assert.Equal(a.Owner, b.Owner); Assert.Equal(a.Stations.Count, b.Stations.Count); }
            else Assert.Equal("none", a.Owner);
        }
        var ids = g.Systems.SelectMany(s => s.Stations).Select(s => s.Id).ToList();
        Assert.Equal(ids.Count, ids.Distinct().Count());
    }

    [Fact]
    public void Save_CarriesWorldRev_OldSaveKeepsOldWorld()
    {
        var sim = World();
        sim.PlayerShipId = sim.Spawn(Round5Tests.D("light_scout"), sim.Stations[0].Position).Id;
        var save = SaveSystem.Capture(sim, "t");
        Assert.Equal(GalaxyGenerator.CurrentRev, save.WorldRev);
        // v0.56 kaydı: alan yok = 0; dünya rev 0 ile kurulunca yüklenir, güncel dünyaya uygulanmaz
        var oldSave = save with { WorldRev = 0 };
        var oldWorld = World(rev: 0);
        SaveSystem.Restore(oldWorld, oldSave, Round5Tests.Cat);
        Assert.Throws<SaveException>(() => SaveSystem.Restore(World(), oldSave, Round5Tests.Cat));
    }

    [Fact]
    public void ElderSystem_PatrolsAndTraders_FlyOwnShips()
    {
        var sim = World();
        sim.PlayerShipId = sim.Spawn(Round5Tests.D("light_scout"), sim.Stations[0].Position).Id;
        foreach (var e in sim.Galaxy.Def.Factions.Where(f => f.Elder))
        {
            var sys = sim.Galaxy.Systems.First(s => s.Owner == e.Id);
            sim.DebugEnterSystem(sys.Id, sys.Stations[0].Position + new System.Numerics.Vector2(30, 0));
            int before = sim.Ships.Count;
            Assert.True(Warbands.SpawnPatrol(sim) > 0);
            var patrol = sim.Ships.Skip(before).ToList();
            Assert.All(patrol, s => Assert.Equal(e.ArtStyle, s.Design.Blueprint.Race));
            Assert.All(patrol, s => Assert.Equal(e.ArtStyle, s.Style));
        }
    }
}
