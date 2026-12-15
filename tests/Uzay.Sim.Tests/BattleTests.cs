using System.Linq;
using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

public class BattleTests
{
    private static readonly GameCatalog Cat = TestData.LoadCatalog();
    private static readonly EconomyDef Eco = TestData.LoadEconomy();

    private static (Simulation sim, Ship p) World()
    {
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim.SetupGalaxy(GalaxyGenerator.Generate(TestData.LoadGalaxy(), Eco, 42), Eco);
        sim.PiratesEnabled = false; sim.TrafficEnabled = false; sim.EventsEnabled = false;
        sim.BasicDesign = ShipBuilder.Build(TestData.LoadBlueprint(Eco.BasicShip), Cat).Design!;
        sim.PirateDesign = ShipBuilder.Build(TestData.LoadBlueprint("pirate_raider"), Cat).Design!;
        var p = sim.Spawn(sim.BasicDesign, new Vector2(300, 300));
        sim.PlayerShipId = p.Id;
        return (sim, p);
    }

    private static void Run(Simulation sim, float seconds)
    {
        for (int i = 0; i < (int)(seconds * 60); i++) sim.Update(1.0 / 60);
    }

    [Fact]
    public void KillingPirate_ProducesReport_AfterCalm()
    {
        var (sim, p) = World();
        var pr = sim.Spawn(sim.PirateDesign!, p.Position + new Vector2(40, 0), 0, 1, AiKind.Pirate);
        sim.Update(1.0 / 60);
        Assert.NotNull(sim.Battle);
        CombatModel.ApplyHit(sim, p, p.Position, -1, 10, DamageType.Kinetic);
        pr.Shield = 0;
        CombatModel.ApplyHit(sim, pr, pr.Position, -1, 1e6f, DamageType.Kinetic);
        sim.Update(1.0 / 60);
        Assert.Null(sim.LastBattle); // sakinleşme bekleniyor
        Run(sim, Battle.CalmTime + 0.5f);
        var r = sim.LastBattle;
        Assert.NotNull(r);
        Assert.Equal(1, r!.Kills);
        Assert.True(r.DamageDealt > 0);
        Assert.True(r.DamageTaken >= 10 / HullDamage.Toughness - 0.01f); // gövdeye işleyen hasar yapı dayanımına bölünür (v0.52)
        Assert.True(r.CreditsGained >= Eco.PirateBounty);
        Assert.False(r.PlayerLost);
        Assert.Equal(1, Career.Get(sim, "battles"));
    }

    [Fact]
    public void PassingPirate_WithoutDamage_GivesNoReport()
    {
        var (sim, p) = World();
        var pr = sim.Spawn(sim.PirateDesign!, p.Position + new Vector2(60, 0), 0, 1, AiKind.Pirate);
        sim.Update(1.0 / 60);
        Assert.NotNull(sim.Battle);
        sim.Remove(pr);
        // kaybolan düşmanın canı "verilen hasar" sayılmasın diye listeden düşür: hiç izlenmemiş say
        sim.Battle!.Hostiles.Clear();
        Run(sim, Battle.CalmTime + 0.5f);
        Assert.Null(sim.Battle);
        Assert.Null(sim.LastBattle);
    }

    [Fact]
    public void PlayerDeath_EndsBattle_AsLost_AndCareerSurvivesSave()
    {
        var (sim, p) = World();
        sim.Spawn(sim.PirateDesign!, p.Position + new Vector2(40, 0), 0, 1, AiKind.Pirate);
        sim.Update(1.0 / 60);
        CombatModel.ApplyHit(sim, p, p.Position, -1, 1e6f, DamageType.Kinetic);
        Run(sim, 0.2f);
        Assert.NotNull(sim.LastBattle);
        Assert.True(sim.LastBattle!.PlayerLost);
        Assert.Equal(1, sim.ShipsLost);
        var save = SaveSystem.Capture(sim, "t");
        var (sim2, _) = World();
        SaveSystem.Restore(sim2, save, Cat);
        Assert.Equal(1, Career.Get(sim2, "ships_lost"));
        Assert.True(Career.Get(sim2, "play_time") > 0);
    }
}
