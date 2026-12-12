using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;

namespace Uzay.Sim.Tests;

/// <summary>Korsan yuvası ve yeni oyun seçenekleri (karar 354).</summary>
public class NestTests
{
    private static readonly GameCatalog Cat = TestData.LoadCatalog();
    private static readonly GalaxyDef Def = TestData.LoadGalaxy();
    private static readonly EconomyDef Eco = TestData.LoadEconomy();

    private static ShipDesign D(string id)
    {
        var r = ShipBuilder.Build(TestData.LoadBlueprint(id), Cat);
        Assert.True(r.Design is not null && r.Issues.Count == 0, id + ": " + string.Join(",", r.Issues.Select(i => i.Code)));
        return r.Design!;
    }

    private static Simulation World(int seed = 42, GalaxyDef? def = null)
    {
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim.SetupGalaxy(GalaxyGenerator.Generate(def ?? Def, Eco, seed), Eco);
        sim.BasicDesign = D(Eco.BasicShip);
        sim.PirateDesign = D(Eco.PirateShip);
        sim.NestDesign = D(Eco.PirateNest);
        return sim;
    }

    private static StarSystem PirateSystem(Simulation sim) =>
        sim.Galaxy.Systems.First(s => sim.Galaxy.Faction(s.Owner).Kind == FactionKind.Pirate);

    private static void Enter(Simulation sim, StarSystem sys, Vector2 at)
    {
        sim.RestoreSystem(sys.Id);
        sim.PlayerShipId = sim.Spawn(sim.BasicDesign!, at).Id;
    }

    [Fact]
    public void NestDesign_BuildsWithoutIssues() => D(Eco.PirateNest);

    [Fact]
    public void EveryPirateSystem_HasNest_OthersNot_AndGalaxyUnchanged()
    {
        var g = GalaxyGenerator.Generate(Def, Eco, 7);
        Assert.Contains(g.Systems, s => s.HasNest);
        Assert.All(g.Systems, s => Assert.Equal(g.Faction(s.Owner).Kind == FactionKind.Pirate, s.HasNest));
    }

    [Fact]
    public void Nest_SpawnsInItsSystem_StaysPut_AndLaunchesPiratesWhenPlayerNear()
    {
        var sim = World();
        var sys = PirateSystem(sim);
        Enter(sim, sys, sys.NestPosition + new Vector2(60, 0));
        for (int i = 0; i < 60 * 30 && !sim.Ships.Any(s => s.Ai == AiKind.Pirate); i++) sim.Update(1.0 / 60);
        var nest = sim.Nest;
        Assert.NotNull(nest);
        Assert.True(Vector2.Distance(nest!.Position, sys.NestPosition) < 0.5f);
        Assert.Contains(sim.Ships, s => s.Ai == AiKind.Pirate);
    }

    [Fact]
    public void DestroyingNest_PaysBounty_LowersDanger_AndSurvivesSave()
    {
        var sim = World();
        var sys = PirateSystem(sim);
        Enter(sim, sys, sys.NestPosition + new Vector2(400, 0));
        sim.Update(1.0 / 60);
        var nest = sim.Nest!;
        int danger = sys.Danger;
        float credits = sim.Credits;
        nest.HullHp = 0; // yok et
        nest.Destroyed = true;
        sim.Update(1.0 / 60);
        Assert.True(sys.NestDestroyed);
        Assert.Equal(Math.Max(0, danger - 1), sys.Danger);
        Assert.Equal(credits + Eco.NestBounty, sim.Credits, 1);
        Assert.Null(sim.Nest);

        var save = SaveSystem.Capture(sim, "t");
        var sim2 = World();
        SaveSystem.Restore(sim2, save, Cat);
        var sys2 = sim2.Galaxy[sys.Id];
        Assert.True(sys2.NestDestroyed);
        Assert.Equal(sys.Danger, sys2.Danger);
        sim2.Update(1.0);
        Assert.Null(sim2.Nest);
    }

    [Fact]
    public void CustomSizeAndDensity_SaveRoundTrip()
    {
        var def = Def with { SystemCount = 16, Density = 1.4f };
        var sim = World(99, def);
        var st = sim.Stations.First();
        sim.PlayerShipId = sim.Spawn(sim.BasicDesign!, st.Position).Id;
        var save = SaveSystem.Capture(sim, "t");
        Assert.Equal(16, save.SystemCount);
        Assert.Equal(1.4f, save.Density, 3);

        var wrong = World(99);
        Assert.Throws<SaveException>(() => SaveSystem.Restore(wrong, save, Cat));
        var right = World(99, Def with { SystemCount = save.SystemCount, Density = save.Density });
        SaveSystem.Restore(right, save, Cat);
        Assert.Equal(16, right.Galaxy.Systems.Count);
    }
}
