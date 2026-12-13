using System.Linq;
using System.Numerics;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

public class LoreTests
{
    private static readonly GameCatalog Cat = TestData.LoadCatalog();
    private static readonly EconomyDef Eco = TestData.LoadEconomy();

    private static Simulation World(int seed = 42)
    {
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim.SetupGalaxy(GalaxyGenerator.Generate(TestData.LoadGalaxy(), Eco, seed), Eco);
        sim.PiratesEnabled = false; sim.TrafficEnabled = false; sim.EventsEnabled = false;
        sim.BasicDesign = ShipBuilder.Build(TestData.LoadBlueprint(Eco.BasicShip), Cat).Design!;
        var st = sim.FindStation(Eco.StartStation) ?? sim.Stations[0];
        sim.PlayerShipId = sim.Spawn(sim.BasicDesign, st.Position + new Vector2(60, 0)).Id;
        sim.Update(1.0 / 60);
        return sim;
    }

    private static void Hold(Simulation sim, StarSystem sys, Vector2 at, float seconds)
    {
        sim.DebugEnterSystem(sys.Id, at);
        for (int i = 0; i < (int)(seconds * 60); i++)
        {
            sim.PlayerShip!.Velocity = Vector2.Zero;
            sim.Update(1.0 / 60);
        }
    }

    [Fact]
    public void Placement_IsDeterministic_AndHasAllKinds()
    {
        var a = GalaxyGenerator.Generate(TestData.LoadGalaxy(), Eco, 7);
        var b = GalaxyGenerator.Generate(TestData.LoadGalaxy(), Eco, 7);
        Assert.Equal(a.Systems.Select(s => (s.Mega, s.InscribedGate, s.Ruin)), b.Systems.Select(s => (s.Mega, s.InscribedGate, s.Ruin)));
        Assert.Equal(Lore.InscriptionCount, a.Systems.Count(s => s.InscribedGate is not null));
        foreach (var m in Lore.MegaKinds) Assert.Single(a.Systems, s => s.Mega == m);
        var start = a.Systems[a.StartSystem];
        Assert.Null(start.Mega); Assert.Null(start.InscribedGate); Assert.Null(start.Ruin);
        // Sessiz Kapı başlangıca en uzak sistemlerden biri
        int far = a.Systems.Where(s => s.Id != a.StartSystem).Max(s => a.Path(a.StartSystem, s.Id)?.Count ?? 0);
        Assert.Equal(far, a.Path(a.StartSystem, Lore.SilentSystem(a)!.Id)!.Count);
    }

    [Fact]
    public void ReadingInscription_GivesFirstFragment_OnlyWhenSlow()
    {
        var sim = World();
        var sys = sim.Galaxy.Systems.First(s => s.InscribedGate is not null);
        var gate = sys.Gates.First(g => g.Id == sys.InscribedGate);
        sim.DebugEnterSystem(sys.Id, gate.Position + new Vector2(5, 0));
        sim.PlayerShip!.Velocity = new Vector2(20, 0);
        for (int i = 0; i < 30; i++) { sim.PlayerShip.Velocity = new Vector2(20, 0); sim.Update(1.0 / 60); }
        Assert.Equal(0, sim.LoreProgress);
        Hold(sim, sys, gate.Position + new Vector2(5, 0), Lore.ReadTime + 0.5f);
        Assert.Equal(1, Lore.Found(sim));
        Assert.Equal(new LoreReport("inscription", 1, 0), sim.LastLore);
        Assert.Contains("site:inscription", sim.CodexUnlocked);
        Assert.DoesNotContain(Lore.Sites(sim, sys), s => s.Kind == "inscription");
    }

    [Fact]
    public void Ruin_PaysCredits_AndCountsFragment()
    {
        var sim = World();
        var sys = sim.Galaxy.Systems.First(s => s.Ruin is not null);
        sim.Mech.Discovered.Add(sim.CurrentSystem.Id); sim.Mech.Discovered.Add(sys.Id); // keşif primi karışmasın (görev 150)
        float cr = sim.Credits;
        Hold(sim, sys, sys.Ruin!.Value + new Vector2(4, 0), Lore.ReadTime + 0.5f);
        Assert.Equal(cr + Lore.RuinCredits, sim.Credits, 1);
        Assert.Equal(1, Lore.Found(sim));
        Assert.Equal(1, Career.Get(sim, "ruins"));
    }

    [Fact]
    public void FifthFragment_RevealsSilentGate_EightWakesIt()
    {
        var sim = World();
        var silent = Lore.SilentSystem(sim.Galaxy)!;
        silent.Known = false; silent.Visited = false;
        for (int i = 0; i < 4; i++) sim.Lore.Add("gate:x" + i);
        Lore.Complete(sim, new LoreSite("gate:x4", "inscription", Vector2.Zero));
        Assert.True(silent.Known);
        Hold(sim, silent, silent.MegaPosition + new Vector2(3, 0), Lore.ReadTime + 0.5f);
        Assert.Equal(6, Lore.Found(sim));
        Assert.False(Lore.IsAwake(sim));
        sim.Lore.Add("gate:y1"); sim.Lore.Add("gate:y2");
        Hold(sim, silent, silent.MegaPosition + new Vector2(3, 0), Lore.ReadTime + 0.5f);
        Assert.True(Lore.IsAwake(sim));
        Assert.Equal("awake", sim.LastLore!.Kind);
    }

    [Fact]
    public void Megastructures_ChangeMiningAndShields()
    {
        var sim = World();
        var ring = sim.Galaxy.Systems.First(s => s.Mega == "broken_ring");
        var cage = sim.Galaxy.Systems.First(s => s.Mega == "sun_cage");
        sim.DebugEnterSystem(ring.Id, new Vector2(0, 150));
        Assert.Equal(Lore.RingMineFactor, Lore.MineFactor(sim));
        sim.DebugEnterSystem(cage.Id, new Vector2(0, 150));
        sim.Update(1.0 / 60);
        Assert.Equal(1f, Lore.MineFactor(sim));
        float expected = Nebulae.Inside(cage, sim.PlayerShip!.Position) && cage.Nebula!.Kind == "ion" ? 0f : Lore.CageShieldFactor;
        Assert.Equal(expected, sim.PlayerShip!.ShieldRegenFactor, 3);
    }

    [Fact]
    public void Lore_SurvivesSaveLoad()
    {
        var sim = World();
        sim.Lore.AddRange(new[] { "gate:a", "gate:b", "ruin:3", "gate:c", "gate:d" });
        var json = SaveSystem.ToJson(SaveSystem.Capture(sim));
        var sim2 = World();
        Lore.SilentSystem(sim2.Galaxy)!.Known = false;
        SaveSystem.Restore(sim2, SaveSystem.FromJson(json)!, Cat);
        Assert.Equal(5, Lore.Found(sim2));
        Assert.True(Lore.SilentSystem(sim2.Galaxy)!.Known);
    }
}

public class CodexRound4Tests
{
    [Fact]
    public void SeenHulls_AndOfficers_UnlockCards()
    {
        var eco = TestData.LoadEconomy();
        var cat = TestData.LoadCatalog();
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim.SetupGalaxy(GalaxyGenerator.Generate(TestData.LoadGalaxy(), eco, 42), eco);
        sim.Spawn(ShipBuilder.Build(TestData.LoadBlueprint("heavy_frigate"), cat).Design!, Vector2.Zero, 0, 1);
        sim.Officers.Add(new Officer("A", OfficerRole.Gunner, 1, 0));
        Codex.OnTick(sim);
        Assert.Contains("hull:hull_frigate", sim.CodexUnlocked);
        Assert.Contains("crew:gunner", sim.CodexUnlocked);
        Assert.Contains("hull", Codex.Categories);
    }
}
