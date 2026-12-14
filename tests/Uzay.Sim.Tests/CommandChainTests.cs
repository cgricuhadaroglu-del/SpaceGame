using System.Linq;
using Uzay.Sim.AI;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

/// <summary>Komuta zinciri (14.12, Q465-Q466) ve büyük filo bakımı ("200 gemiye ulaşmak çok zor olmalı").</summary>
public class CommandChainTests
{
    private static readonly GameCatalog Cat = TestData.LoadCatalog();

    private static (Simulation sim, Station st) Start()
    {
        var eco = TestData.LoadEconomy();
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim.SetupGalaxy(GalaxyGenerator.Generate(TestData.LoadGalaxy(), eco, 42), eco);
        sim.EventsEnabled = false; sim.PiratesEnabled = false; sim.TrafficEnabled = false;
        var st = sim.FindStation(eco.StartStation) ?? sim.Stations[0];
        sim.BasicDesign = ShipBuilder.Build(TestData.LoadBlueprint(eco.BasicShip), Cat).Design!;
        sim.PlayerShipId = sim.Spawn(sim.BasicDesign, st.Position).Id;
        sim.Update(1.0 / 60);
        sim.Credits = 100000;
        return (sim, st);
    }

    [Fact]
    public void SecondCommander_BecomesDeputy_AndAddsPoints()
    {
        var (sim, st) = Start();
        var p = sim.PlayerShip!;
        int cap0 = Fleet.Cap(sim);
        Officers.Hire(sim, p, st, new Officer("A", OfficerRole.Commander, 2, 0));
        int cap1 = Fleet.Cap(sim);
        Assert.Equal(cap0 + Fleet.CommanderPoints(2), cap1);
        Officers.Hire(sim, p, st, new Officer("B", OfficerRole.Commander, 1, 1));
        Assert.Equal("A", Officers.Get(sim, OfficerRole.Commander)!.Name);
        Assert.Single(sim.Mech.Deputies);
        Assert.Equal(cap1 + Command.DeputyPoints(1), Fleet.Cap(sim));
        // daha kıdemli gelen komutan olur, eski komutan yardımcıya iner
        Officers.Hire(sim, p, st, new Officer("C", OfficerRole.Commander, 3, 2));
        Assert.Equal("C", Officers.Get(sim, OfficerRole.Commander)!.Name);
        Assert.Contains(sim.Mech.Deputies, d => d.Name == "A");
        Assert.Equal(2, sim.Mech.Deputies.Count);
    }

    [Fact]
    public void Deputies_AreCapped_WeakestStaysBehind()
    {
        var (sim, st) = Start();
        var p = sim.PlayerShip!;
        Officers.Hire(sim, p, st, new Officer("K", OfficerRole.Commander, 3, 0));
        for (int i = 0; i < Command.MaxDeputies; i++) Officers.Hire(sim, p, st, new Officer("D" + i, OfficerRole.Commander, 2, 0));
        Officers.Hire(sim, p, st, new Officer("Zayıf", OfficerRole.Commander, 1, 0));
        Assert.Equal(Command.MaxDeputies, sim.Mech.Deputies.Count);
        Assert.DoesNotContain(sim.Mech.Deputies, d => d.Name == "Zayıf");
    }

    [Fact]
    public void BackupCommander_TakesOver()
    {
        var (sim, st) = Start();
        var p = sim.PlayerShip!;
        Officers.Hire(sim, p, st, new Officer("K", OfficerRole.Commander, 1, 0));
        Officers.Hire(sim, p, st, new Officer("Y1", OfficerRole.Commander, 1, 0));
        Officers.Hire(sim, p, st, new Officer("Y2", OfficerRole.Commander, 1, 0));
        sim.Officers.RemoveAll(o => o.Role == OfficerRole.Commander); // amiral gemisi düştü, komutan kurtarma işaretinde
        sim.Update(1.0 / 60);
        Assert.NotNull(Officers.Get(sim, OfficerRole.Commander));
        Assert.Single(sim.Mech.Deputies);
    }

    [Fact]
    public void Deputy_BoostsOnlyItsGroup()
    {
        var (sim, st) = Start();
        var p = sim.PlayerShip!;
        Officers.Hire(sim, p, st, new Officer("K", OfficerRole.Commander, 1, 0));
        Officers.Hire(sim, p, st, new Officer("Y", OfficerRole.Commander, 3, 0)); // K < Y: Y komutan, K grup 1
        var a = Fleet.Add(sim, sim.BasicDesign!, st.Position, "");
        var b = Fleet.Add(sim, sim.BasicDesign!, st.Position, "");
        a.Group = 1; b.Group = 2;
        sim.Update(1.0 / 60);
        Assert.True(a.DamageBonus > b.DamageBonus);
    }

    [Fact]
    public void Upkeep_GrowsFasterThanFleet()
    {
        Assert.Equal(1f, Command.UpkeepScale(30));
        Assert.True(Command.UpkeepScale(90) >= 2f);
        Assert.True(Command.UpkeepScale(200) > 3.5f);
        Assert.Equal(200, Fleet.HardCap);
    }

    [Fact]
    public void Training_OncePerDay_PromotesOverTime()
    {
        var (sim, st) = Start();
        var p = sim.PlayerShip!;
        p.Position = st.Position; p.Velocity = System.Numerics.Vector2.Zero;
        sim.Update(1.0 / 60);
        Officers.Hire(sim, p, st, new Officer("K", OfficerRole.Commander, 1, 0));
        Assert.Equal(TradeResult.Ok, Training.Train(sim, p, "K"));
        Assert.Equal(TradeResult.Busy, Training.Train(sim, p, "K"));
        for (int d = 0; d < 3; d++) { sim.Day++; Training.Train(sim, p, "K"); }
        Assert.Equal(2, Officers.Get(sim, OfficerRole.Commander)!.Level); // 4 × 150 = 600 ≥ 400
    }

    [Fact]
    public void FleetKills_TrainCommanderAndDeputies()
    {
        var (sim, st) = Start();
        var p = sim.PlayerShip!;
        Officers.Hire(sim, p, st, new Officer("K", OfficerRole.Commander, 1, 0));
        Officers.Hire(sim, p, st, new Officer("Y", OfficerRole.Commander, 1, 0));
        var w = Fleet.Add(sim, sim.BasicDesign!, st.Position, "");
        Training.Step(sim);
        w.Kills += 5;
        Training.Step(sim);
        Assert.Equal(5 * Training.KillXp, sim.Mech.OfficerXp["K"], 2);
        Assert.Equal(5 * Training.DeputyKillXp, sim.Mech.OfficerXp["Y"], 2);
    }

    [Fact]
    public void AutoRules_RepairSellAndKeepReserve()
    {
        var (sim, st) = Start();
        var p = sim.PlayerShip!;
        p.Position = st.Position; p.Velocity = System.Numerics.Vector2.Zero;
        sim.Update(1.0 / 60);
        Assert.Same(st, sim.DockedStation(p));
        p.HullHp = p.HullMax * 0.5f;
        sim.Mech.Rules = new AutoRuleSet(RepairBelow: 75, Reserve: 0);
        AutoRules.Step(sim);
        Assert.Equal(p.HullMax, p.HullHp, 1);
        // kasa payı: onarım kasayı payın altına indirmez
        p.HullHp = p.HullMax * 0.5f;
        sim.Credits = 10;
        sim.Mech.Rules = new AutoRuleSet(RepairBelow: 75, Reserve: 0);
        AutoRules.Step(sim);
        Assert.True(p.HullHp < p.HullMax);
        // satış: fiyat tabanın %110'u üstündeyse
        var m = st.Market[0];
        m.Stock = 1; // kıtlık: fiyat yüksek
        p.AddCargo(m.Good, 3);
        sim.Mech.Rules = new AutoRuleSet(SellAbove: 110);
        AutoRules.Step(sim);
        Assert.True(p.CargoOf(m.Good) < 1f);
    }
}
