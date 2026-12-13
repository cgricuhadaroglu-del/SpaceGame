using System.Numerics;
using Uzay.Sim;
using Uzay.Sim.AI;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

public class PirateRoleTests
{
    private static readonly Uzay.Sim.Data.GameCatalog Cat = TestData.LoadCatalog();
    private static ShipDesign D(string id) => ShipBuilder.Build(TestData.LoadBlueprint(id), Cat).Design!;

    private static Simulation NewSim()
    {
        var eco = TestData.LoadEconomy();
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim.SetupGalaxy(GalaxyGenerator.Generate(TestData.LoadGalaxy(), eco, 42), eco);
        sim.PiratesEnabled = false; sim.TrafficEnabled = false; sim.EventsEnabled = false;
        sim.PirateDesign = D(eco.PirateShip);
        foreach (var v in eco.PirateVariants) sim.PirateVariants.Add(D(v));
        return sim;
    }

    [Fact]
    public void Roles_ComeFromDesign()
    {
        var sim = NewSim();
        Assert.Equal(PirateRole.Flanker, PirateAi.RoleOf(sim.Spawn(D("pirate_raider"), Vector2.Zero, 0, 1, AiKind.Pirate)));
        Assert.Equal(PirateRole.Brawler, PirateAi.RoleOf(sim.Spawn(D("pirate_brute"), new Vector2(50, 0), 0, 1, AiKind.Pirate)));
        Assert.Equal(PirateRole.Sniper, PirateAi.RoleOf(sim.Spawn(D("pirate_sniper"), new Vector2(100, 0), 0, 1, AiKind.Pirate)));
    }

    [Fact]
    public void FocusFire_PicksMostDamagedInRange()
    {
        var sim = NewSim();
        var p = sim.Spawn(D("pirate_raider"), Vector2.Zero, 0, 1, AiKind.Pirate);
        var near = sim.Spawn(D("light_scout"), new Vector2(10, 0), 0, 0);
        var hurt = sim.Spawn(D("light_scout"), new Vector2(40, 0), 0, 0);
        hurt.HullHp = hurt.HullMax * 0.3f;
        sim.Update(1.0 / 60);
        Assert.Equal(hurt.Id, p.Control.TargetId);
    }

    [Fact]
    public void Sniper_BacksOffWhenClose()
    {
        var sim = NewSim();
        var s = sim.Spawn(D("pirate_sniper"), Vector2.Zero, 0, 1, AiKind.Pirate);
        sim.Spawn(D("light_scout"), new Vector2(15, 0), MathF.PI, 0);
        PirateAi.Think(s, sim);
        Assert.Equal(-1f, s.Control.Thrust);
    }

    [Fact]
    public void Variants_OnlyInDangerousSystems()
    {
        var sim = NewSim();
        var rng = new Random(5);
        sim.CurrentSystem.Danger = 1;
        Assert.All(Enumerable.Range(0, 50), _ => Assert.Same(sim.PirateDesign, sim.PickPirate(rng)));
        sim.CurrentSystem.Danger = 3;
        int variants = Enumerable.Range(0, 400).Count(_ => sim.PickPirate(rng) != sim.PirateDesign);
        Assert.InRange(variants, 140, 220);
    }
}
