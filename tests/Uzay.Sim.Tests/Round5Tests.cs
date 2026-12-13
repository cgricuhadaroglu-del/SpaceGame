using System.Numerics;
using Uzay.Sim;
using Uzay.Sim.AI;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

/// <summary>5. tur (görev 73-92) için küçük testler.</summary>
public class Round5Tests
{
    internal static readonly Uzay.Sim.Data.GameCatalog Cat = TestData.LoadCatalog();
    internal static ShipDesign D(string id) => ShipBuilder.Build(TestData.LoadBlueprint(id), Cat).Design!;

    internal static Simulation NewSim(bool player = true)
    {
        var eco = TestData.LoadEconomy();
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim.SetupGalaxy(GalaxyGenerator.Generate(TestData.LoadGalaxy(), eco, 42), eco);
        sim.PiratesEnabled = false; sim.TrafficEnabled = false; sim.EventsEnabled = false;
        sim.BasicDesign = D(eco.BasicShip);
        sim.PirateDesign = D(eco.PirateShip);
        foreach (var id in eco.TraderShips) sim.TraderDesigns.Add(D(id));
        if (player)
        {
            var st = sim.Stations.First();
            sim.PlayerShipId = sim.Spawn(sim.BasicDesign, st.Position + new Vector2(30, 0)).Id;
        }
        sim.Update(1.0 / 60);
        return sim;
    }

    [Fact]
    public void OrunTraders_InRareZone()
    {
        var sim = NewSim();
        var rare = sim.Galaxy.Systems.First(s => s.RareZone);
        sim.DebugEnterSystem(rare.Id, Vector2.Zero);
        var t = sim.SpawnTrader(midRoute: true);
        if (t is not null) Assert.Equal(Species.OrunStyle, t.Style);
        var normal = sim.Galaxy.Systems.First(s => !s.RareZone && s.Stations.Count > 1);
        sim.DebugEnterSystem(normal.Id, Vector2.Zero);
        var t2 = sim.SpawnTrader(midRoute: true);
        if (t2 is not null) Assert.NotEqual(Species.OrunStyle, t2.Style);
    }
}

public class StoryTests
{
    private static Simulation Awake()
    {
        var sim = Round5Tests.NewSim();
        sim.AshDesign = Round5Tests.D("ash_shade");
        var ss = Lore.SilentSystem(sim.Galaxy)!;
        for (int i = 0; i < Lore.Fragments; i++) sim.Lore.Add("gate:t" + i);
        Lore.Complete(sim, new LoreSite(Lore.Awake, "awake", ss.MegaPosition));
        return sim;
    }

    private static void Park(Simulation sim, StarSystem sys, Vector2 at)
    {
        sim.DebugEnterSystem(sys.Id, at);
        var p = sim.PlayerShip!;
        p.Teleport(at, 0); p.Velocity = Vector2.Zero;
    }

    [Fact]
    public void Chain_GoesOrunThenTraceThenChoice()
    {
        var sim = Awake();
        Assert.Equal(Story.StageOrun, sim.StoryStage);
        Assert.Equal("stage", sim.LastStory!.Kind);
        var os = Story.OrunStation(sim)!;
        Park(sim, Species.RareSystem(sim)!, os.Position + new Vector2(os.Def.Radius, 0));
        sim.Update(0.1);
        Assert.Equal(Story.StageTrace, sim.StoryStage);
        var ss = Lore.SilentSystem(sim.Galaxy)!;
        Park(sim, ss, Story.TracePosition(sim)!.Value);
        for (int i = 0; i < 60 * 5 && sim.StoryStage == Story.StageTrace; i++) { sim.PlayerShip!.Velocity = Vector2.Zero; sim.Update(1.0 / 60); }
        Assert.Equal(Story.StageChoice, sim.StoryStage);
        Park(sim, ss, ss.MegaPosition + new Vector2(10, 0));
        Assert.True(Story.AtChoice(sim));
        Assert.False(Story.CanChoose(sim, "seal"));
        sim.PlayerShip!.AddCargo(Species.RareGood, Story.SealShards);
        Assert.True(Story.Choose(sim, "seal"));
        Assert.Equal("seal", sim.Ending);
        Assert.Equal(Story.StageDone, sim.StoryStage);
        Assert.Equal(0, sim.PlayerShip.CargoOf(Species.RareGood), 3);
    }

    [Fact]
    public void Open_RequiresHoldingTheGate_AndFailsIfYouLeave()
    {
        var sim = Awake();
        sim.StoryStage = Story.StageChoice;
        var ss = Lore.SilentSystem(sim.Galaxy)!;
        Park(sim, ss, ss.MegaPosition + new Vector2(10, 0));
        Assert.True(Story.Choose(sim, "open"));
        Assert.NotNull(sim.GateHold);
        sim.PlayerShip!.Teleport(ss.MegaPosition + new Vector2(Story.HoldRange + 50, 0), 0);
        sim.Update(0.1);
        Assert.Null(sim.GateHold);
        Assert.Null(sim.Ending);
        Park(sim, ss, ss.MegaPosition + new Vector2(10, 0));
        Assert.True(Story.Choose(sim, "open"));
        sim.PlayerShip!.HullHp = 1e9f; // test: dalgalara dayanır
        sim.GateHold = 0.05f;
        sim.Update(0.1);
        Assert.Equal("open", sim.Ending);
        Assert.Equal(1, Career.Get(sim, "ending_open"));
    }

    [Fact]
    public void AshRaids_NearSilentGate_UntilEnding_AndSaved()
    {
        var sim = Awake();
        var ss = Lore.SilentSystem(sim.Galaxy)!;
        Park(sim, ss, ss.MegaPosition + new Vector2(200, 0));
        sim.AshTimer = 0.01f;
        sim.Update(0.1);
        Assert.Contains(sim.Ships, s => s.Faction == Story.AshFaction);
        var json = SaveSystem.ToJson(SaveSystem.Capture(sim));
        var back = SaveSystem.FromJson(json)!;
        Assert.Equal(sim.StoryStage, back.StoryStage);
        sim.Ending = "orun"; sim.StoryStage = Story.StageDone;
        int before = sim.Ships.Count(s => s.Faction == Story.AshFaction);
        sim.AshTimer = 0.01f;
        sim.Update(0.1);
        Assert.True(sim.Ships.Count(s => s.Faction == Story.AshFaction) <= before);
        Assert.False(Story.NearSilent(sim) && Story.Active(sim));
    }
}

public class OrunPartTests
{
    [Fact]
    public void VoidLance_NeedsOrunTrust_EarnedByTradingThere()
    {
        var sim = Round5Tests.NewSim();
        var rare = sim.Galaxy.Systems.First(s => s.RareZone);
        var os = Story.OrunStation(sim)!;
        sim.DebugEnterSystem(rare.Id, os.Position);
        var p = sim.PlayerShip!; p.Teleport(os.Position, 0); p.Velocity = Vector2.Zero;
        sim.Update(1.0 / 60);
        sim.Credits = 100000;
        var lance = Round5Tests.Cat.Parts["void_lance"]; // Orun güveni araştırma kilidini aşar
        Assert.Equal(TradeResult.NeedsTrust, Economy.BuyPart(sim, p, os, lance));
        for (int i = 0; i < 6; i++) Reputation.OnTrade(sim, 1200);
        Assert.True(Reputation.Get(sim, "orun") >= Reputation.OrunPartTrust);
        Assert.Equal(TradeResult.Ok, Economy.BuyPart(sim, p, os, lance));
    }
}

public class SaveCompatTests
{
    /// <summary>v0.13 kaydı: 4. ve 5. turda eklenen alanlar yok. Yükleme bozulmamalı, alanlar varsayılana dönmeli.</summary>
    [Fact]
    public void OldSave_WithoutNewFields_Loads()
    {
        var sim = Round5Tests.NewSim();
        sim.Credits = 1234;
        var node = System.Text.Json.Nodes.JsonNode.Parse(SaveSystem.ToJson(SaveSystem.Capture(sim)))!.AsObject();
        foreach (var k in new[] { "lore", "towers", "spies", "careerId", "legacy", "stationTrade", "storyStage", "ending", "ashTimer" })
            node.Remove(k);
        var old = SaveSystem.FromJson(node.ToJsonString())!;
        var sim2 = Round5Tests.NewSim(player: false);
        SaveSystem.Restore(sim2, old, Round5Tests.Cat);
        Assert.Equal(1234, sim2.Credits, 1);
        Assert.Equal(0, sim2.StoryStage);
        Assert.Null(sim2.Ending);
        Assert.Empty(sim2.Lore);
        Assert.NotNull(sim2.PlayerShip);
    }

    /// <summary>Karar 376: demo kaydı tam sürümde devam eder, demo sınırları kalkar.</summary>
    [Fact]
    public void DemoSave_ContinuesInFullVersion()
    {
        var demo = Round5Tests.NewSim();
        DemoMode.Apply(demo);
        Assert.True(demo.DemoMode);
        var save = SaveSystem.FromJson(SaveSystem.ToJson(SaveSystem.Capture(demo)))!;
        Assert.True(save.Demo);
        var full = Round5Tests.NewSim(player: false);
        SaveSystem.Restore(full, save, Round5Tests.Cat);
        Assert.False(full.DemoMode);
        Assert.True(DemoMode.AllowsHull(full, "hull_destroyer"));
    }
}
