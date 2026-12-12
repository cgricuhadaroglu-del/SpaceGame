using System.Linq;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

public class GateClosureTests
{
    private static readonly GameCatalog Cat = TestData.LoadCatalog();
    private static readonly EconomyDef Eco = TestData.LoadEconomy();

    /// <summary>En az 2 kapılı bir cumhuriyet sisteminde, ilk kapının ortasında duran oyuncu.</summary>
    private static (Simulation sim, Gate gate) World()
    {
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim.SetupGalaxy(GalaxyGenerator.Generate(TestData.LoadGalaxy(), Eco, 42), Eco);
        sim.PiratesEnabled = false; sim.TrafficEnabled = false; sim.EventsEnabled = false;
        sim.BasicDesign = ShipBuilder.Build(TestData.LoadBlueprint(Eco.BasicShip), Cat).Design!;
        var st = sim.FindStation(Eco.StartStation) ?? sim.Stations[0];
        sim.PlayerShipId = sim.Spawn(sim.BasicDesign, st.Position).Id;
        sim.Update(1.0 / 60);
        Assert.True(GateClosure.Fits(sim), "başlangıç sistemi uygun olmalı");
        var g = GateClosure.Close(sim, 300, new System.Random(1))!;
        sim.PlayerShip!.Teleport(g.Position, 0);
        sim.PlayerShip.Velocity = System.Numerics.Vector2.Zero;
        return (sim, g);
    }

    [Fact]
    public void ClosedGate_BlocksJump_UntilTimerEnds()
    {
        var (sim, g) = World();
        Assert.True(GateClosure.IsClosed(sim, g));
        Assert.False(sim.Jump(g));
        Assert.False(GateClosure.Fits(sim)); // ikinci kapı kapanmaz
        sim.ClosedGates[g.Id] = 0.01f;
        sim.Update(1.0 / 60);
        Assert.False(GateClosure.IsClosed(sim, g));
        Assert.True(sim.Jump(g));
    }

    [Fact]
    public void Reputation_GrantsPass_AndReturnGateIsClosedToo()
    {
        var (sim, g) = World();
        var back = sim.Galaxy[g.ToSystem].Gates.First(x => x.ToSystem == g.System);
        Assert.True(GateClosure.IsClosed(sim, back));
        Reputation.Add(sim, sim.CurrentSystem.Owner, GateClosure.PassRep);
        Assert.False(GateClosure.Blocks(sim, g));
        Assert.True(sim.Jump(g));
    }

    [Fact]
    public void GateClosureEvent_FiresAndSaves()
    {
        var (sim, g) = World();
        sim.ClosedGates.Clear();
        var rec = Events.Fire(sim, "gate_closure");
        Assert.NotNull(rec);
        Assert.Equal(5, rec!.Amount, 1);
        var json = SaveSystem.ToJson(SaveSystem.Capture(sim));
        var (sim2, _) = World();
        SaveSystem.Restore(sim2, SaveSystem.FromJson(json), Cat);
        Assert.Equal(sim.ClosedGates.Keys.OrderBy(k => k), sim2.ClosedGates.Keys.OrderBy(k => k));
    }

    [Fact]
    public void AllianceChain_HelpingRepublicA_PleasesItsFriend_AngersRival()
    {
        var (sim, _) = World();
        foreach (var f in Reputation.Republics(sim).ToList()) sim.Reputation[f] = 0;
        Reputation.Help(sim, "republic_a", 20);
        Assert.True(Reputation.Get(sim, "minor_league") > 0);   // +30 ilişki
        Assert.True(Reputation.Get(sim, "republic_b") < 0);     // -40 ilişki
        Assert.Equal(0, Reputation.Get(sim, "minor_guild"), 2); // 0 ilişki
    }
}
