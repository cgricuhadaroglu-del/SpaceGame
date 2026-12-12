using System.Linq;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

public class OfficerTests
{
    private static readonly GameCatalog Cat = TestData.LoadCatalog();

    private static (Simulation sim, Station st) Start()
    {
        var eco = TestData.LoadEconomy();
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim.SetupGalaxy(GalaxyGenerator.Generate(TestData.LoadGalaxy(), eco, 42), eco);
        sim.EventsEnabled = false; sim.PiratesEnabled = false; sim.TrafficEnabled = false;
        var st = sim.FindStation(eco.StartStation) ?? sim.Stations[0];
        sim.PlayerShipId = sim.Spawn(ShipBuilder.Build(TestData.LoadBlueprint(eco.BasicShip), Cat).Design!, st.Position).Id;
        sim.Update(1.0 / 60);
        sim.Credits = 10000;
        return (sim, st);
    }

    [Fact]
    public void Candidates_AreDeterministic_AndHiringRemovesThem()
    {
        var (sim, st) = Start();
        var a = Officers.Candidates(sim, st);
        Assert.Equal(a, Officers.Candidates(sim, st));
        Assert.NotEmpty(a);
        Assert.Equal(TradeResult.Ok, Officers.Hire(sim, sim.PlayerShip!, st, a[0]));
        Assert.DoesNotContain(a[0], Officers.Candidates(sim, st));
        Assert.Equal(10000 - Officers.HireCost(a[0]), sim.Credits);
    }

    [Fact]
    public void Gunner_RaisesDamage_Pilot_RaisesThrust_OneOfficerPerRole()
    {
        var (sim, st) = Start();
        var p = sim.PlayerShip!;
        Assert.Equal(TradeResult.Ok, Officers.Hire(sim, p, st, new Officer("A B", OfficerRole.Gunner, 2, 0)));
        Assert.Equal(TradeResult.Ok, Officers.Hire(sim, p, st, new Officer("C D", OfficerRole.Pilot, 1, 1)));
        Assert.Equal(TradeResult.Ok, Officers.Hire(sim, p, st, new Officer("E F", OfficerRole.Gunner, 3, 2)));
        Assert.Equal(2, sim.Officers.Count);
        Assert.Equal(1.18f, p.DamageBonus, 3);
        Assert.Equal(1.06f, p.ThrustBonus, 3);
        Assert.Equal(1f, p.ShieldBonus, 3);
    }

    [Fact]
    public void Engineer_DiscountsRepair_AndWagesAreBilled()
    {
        var (sim, st) = Start();
        var p = sim.PlayerShip!;
        p.HullHp = p.HullMax * 0.5f;
        float before = Repair.Cost(sim, p);
        Officers.Hire(sim, p, st, new Officer("E F", OfficerRole.Engineer, 3, 2));
        Assert.True(Repair.Cost(sim, p) < before);
        float credits = sim.Credits;
        sim.CrewDayTimer = Crew.DaySeconds - 0.001f;
        sim.Update(1.0 / 60);
        Assert.Equal(1, sim.Day);
        Assert.True(credits - sim.Credits >= Officers.WagePerLevel * 3);
    }

    [Fact]
    public void Officers_SurviveSaveLoad()
    {
        var (sim, st) = Start();
        Officers.Hire(sim, sim.PlayerShip!, st, new Officer("Ayla Kaya", OfficerRole.Pilot, 2, 5));
        var json = SaveSystem.ToJson(SaveSystem.Capture(sim));
        var (sim2, _) = Start();
        SaveSystem.Restore(sim2, SaveSystem.FromJson(json), Cat);
        Assert.Single(sim2.Officers);
        Assert.Equal("Ayla Kaya", sim2.Officers[0].Name);
        Assert.Equal(OfficerRole.Pilot, sim2.Officers[0].Role);
    }

    [Fact]
    public void Hire_RequiresDock()
    {
        var (sim, st) = Start();
        sim.PlayerShip!.Teleport(st.Position + new System.Numerics.Vector2(500, 0), 0);
        sim.Update(1.0 / 60);
        Assert.Equal(TradeResult.NotDocked, Officers.Hire(sim, sim.PlayerShip!, st, new Officer("X", OfficerRole.Pilot, 1, 0)));
    }
}
