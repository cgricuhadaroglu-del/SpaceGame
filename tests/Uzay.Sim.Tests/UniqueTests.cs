using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

/// <summary>Benzersiz olaylar (kullanıcı 13.12 11:42Z): tohum başına bir kez, ayrı sistemlerde, zincirli adımlar, tek örnek ödül.</summary>
public class UniqueTests
{
    private static Simulation Sim()
    {
        var sim = Round5Tests.NewSim();
        foreach (var id in TestData.LoadEconomy().FleetShips) sim.ShipyardDesigns.Add(Round5Tests.D(id));
        sim.PiratesEnabled = false;
        sim.Mech.FrontBand = 0;
        sim.Update(1.0 / 60);
        Uniques.Ensure(sim);
        return sim;
    }

    private static void Goto(Simulation sim, UniqueState u)
    {
        var site = new Vector2(u.X, u.Y);
        sim.DebugEnterSystem(u.System, site);
        sim.Update(1.0 / 60);
        var p = sim.PlayerShip!;
        p.Teleport(site, 0); p.Velocity = Vector2.Zero;
    }

    private static UniqueState Get(Simulation sim, string id) => sim.Mech.Uniques.First(x => x.Id == id);

    [Fact]
    public void Placement_IsSeeded_Distinct_AndNotAtStart()
    {
        var a = Sim(); var b = Sim();
        Assert.True(a.Mech.Uniques.Count >= 8);
        Assert.Equal(a.Mech.Uniques.Select(u => u.System), b.Mech.Uniques.Select(u => u.System));
        Assert.Equal(a.Mech.Uniques.Count, a.Mech.Uniques.Select(u => u.System).Distinct().Count());
        Assert.DoesNotContain(a.Mech.Uniques, u => u.Done);
        // ödül parçaları benzersiz ve dükkânda satılmaz
        foreach (var d in Uniques.Defs.Where(d => d.Part is not null))
            Assert.True(Round5Tests.Cat.Parts[d.Part!].Unique, d.Part);
    }

    [Fact]
    public void ScanOnlyUnique_CompletesOnce_AndGivesReward()
    {
        var sim = Sim();
        Goto(sim, Get(sim, "crystal_comet"));
        Assert.True(Get(sim, "crystal_comet").Known);
        var p = sim.PlayerShip!;
        float c0 = sim.Credits;
        for (int i = 0; i < 60 * 11; i++) { p.Control = p.Control with { Scan = true }; p.Velocity = Vector2.Zero; sim.Update(1.0 / 60); }
        var u = Get(sim, "crystal_comet");
        Assert.True(u.Done);
        Assert.Equal(1, sim.Inventory.GetValueOrDefault("comet_armor"));
        Assert.True(sim.Credits > c0);
        Assert.Contains("unique:crystal_comet", sim.CodexUnlocked);
        // ikinci kez olmaz
        for (int i = 0; i < 60 * 11; i++) { p.Control = p.Control with { Scan = true }; sim.Update(1.0 / 60); }
        Assert.Equal(1, sim.Inventory.GetValueOrDefault("comet_armor"));
    }

    [Fact]
    public void DeliverStep_TakesCargo_AndGrantsTitle()
    {
        var sim = Sim();
        var u = Get(sim, "clock_station");
        sim.Mech.Uniques[sim.Mech.Uniques.IndexOf(u)] = u with { Step = 1 };
        Goto(sim, Get(sim, "clock_station"));
        var p = sim.PlayerShip!;
        p.AddCargo("crystal", 6);
        sim.Update(1.0 / 60);
        Assert.True(Get(sim, "clock_station").Done);
        Assert.Equal(0, p.CargoOf("crystal"), 3);
        Assert.Contains("time_keeper", sim.Mech.Titles);
    }

    [Fact]
    public void FightStep_SpawnsGuards_AdvancesWhenBeaten()
    {
        var sim = Sim();
        Goto(sim, Get(sim, "gate_warden"));
        sim.Update(1.0 / 60);
        Assert.True(sim.Mech.UniqueGuards.Count >= 3);
        foreach (var id in sim.Mech.UniqueGuards.ToList()) sim.FindShip(id)!.Destroyed = true;
        sim.Update(1.0 / 60);
        Assert.Equal(1, Get(sim, "gate_warden").Step);
    }

    [Fact]
    public void TravelStep_MovesTrail_AndCompletesOnArrival()
    {
        var sim = Sim();
        var u = Get(sim, "lost_admiral");
        int start = u.System;
        Goto(sim, u);
        var p = sim.PlayerShip!;
        for (int i = 0; i < 60 * 6; i++) { p.Control = p.Control with { Scan = true }; p.Velocity = Vector2.Zero; sim.Update(1.0 / 60); }
        u = Get(sim, "lost_admiral");
        Assert.Equal(1, u.Step);
        Assert.NotEqual(start, u.System);
        Goto(sim, u);
        Assert.Equal(2, Get(sim, "lost_admiral").Step);
    }

    [Fact]
    public void Uniques_SurviveSave()
    {
        var sim = Sim();
        sim.Mech.Titles.Add("whale_friend");
        var json = SaveSystem.ToJson(SaveSystem.Capture(sim));
        var sim2 = Round5Tests.NewSim();
        SaveSystem.Restore(sim2, SaveSystem.FromJson(json)!, Round5Tests.Cat);
        Assert.Equal(sim.Mech.Uniques.Count, sim2.Mech.Uniques.Count);
        Assert.Contains("whale_friend", sim2.Mech.Titles);
    }
}
