using System.Numerics;
using System.Text.Json;
using Uzay.Sim.AI;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

/// <summary>21-24. tur: doktrin, komuta menzili, savaş ağası, işaretçi atlaması, keşif görevi, yıldız etkileri, veri satışı, otomatik tasarım, dretnot.</summary>
public class Round21Tests
{
    private static Simulation Sim()
    {
        var sim = Round5Tests.NewSim();
        sim.PiratesEnabled = false;
        sim.Mech.FrontBand = 0;
        return sim;
    }

    [Fact]
    public void Doctrine_SameMultipliersEverywhere()
    {
        var sim = Sim();
        var s = sim.Spawn(Round5Tests.D("patrol_corvette"), Vector2.Zero, 0, 0, AiKind.Pirate);
        Round21.ApplyDoctrine(s, 1);
        Assert.Equal(1.1f, s.DamageBonus, 3);
        Assert.Equal(0.9f, s.ShieldBonus, 3);
        Round21.ApplyDoctrine(s, 0);
        Assert.Equal(1.1f, s.DamageBonus, 3);
    }

    [Fact]
    public void CommandRange_BuffsNearbyWingmenOnly()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        var near = Fleet.Add(sim, Round5Tests.D("patrol_corvette"), p.Position + new Vector2(20, 0), "");
        var far = Fleet.Add(sim, Round5Tests.D("patrol_corvette"), p.Position + new Vector2(2000, 0), "");
        near.DamageBonus = 1; far.DamageBonus = 1;
        Round21.Apply(sim);
        Assert.Equal(Round21.CommandBonus, near.DamageBonus, 3);
        Assert.Equal(1f, far.DamageBonus);
        Assert.Equal(1, Round21.OutOfCommand(sim));
    }

    [Fact]
    public void Warlord_OnlyFromEraFour_TripleBounty()
    {
        var sim = Sim();
        var e = sim.Spawn(Round5Tests.D("pirate_raider"), new Vector2(300, 0), 0, 1, AiKind.Pirate);
        e.Elite = true;
        Round21.MaybeWarlord(sim, e);
        Assert.NotEqual(4, e.EliteTrait);
        foreach (var t in Research.Techs) sim.Mech.Techs.Add(t.Id);
        int warlords = 0;
        for (int i = 0; i < 60; i++)
        {
            var x = sim.Spawn(Round5Tests.D("pirate_raider"), new Vector2(300 + i, 0), 0, 1, AiKind.Pirate);
            x.Elite = true;
            Round21.MaybeWarlord(sim, x);
            if (x.EliteTrait == 4) { warlords++; Assert.True(x.Toughness > 1.1f); }
        }
        Assert.InRange(warlords, 3, 25);
        var w = sim.Ships.First(s => s.EliteTrait == 4);
        Round21.OnEliteKill(sim, w);
        Assert.Equal(1f, Career.Get(sim, "warlords"));
    }

    [Fact]
    public void BeaconJump_NeedsBeaconsCreditsAndCooldown()
    {
        var sim = Sim();
        int here = sim.CurrentSystem.Id;
        int there = sim.Galaxy.Systems.First(s => s.Id != here).Id;
        Assert.Equal(TradeResult.NeedsYard, Round21.CanBeaconJump(sim, there));
        sim.Mech.Beacons.Add(here); sim.Mech.Beacons.Add(there);
        sim.Credits = 100;
        Assert.Equal(TradeResult.NotEnoughCredits, Round21.CanBeaconJump(sim, there));
        sim.Credits = 1000;
        sim.PlayerShip!.AddCargo(Fuel.Good, 2 * Fuel.BeaconCost); // 14.12: işaretçi atlaması yakıt ister
        Assert.Equal(TradeResult.Ok, Round21.BeaconJump(sim, there));
        Assert.Equal(there, sim.CurrentSystem.Id);
        Assert.Equal(1000 - Round21.BeaconJumpCost, sim.Credits);
        Assert.Equal(TradeResult.Busy, Round21.CanBeaconJump(sim, here));
        Round21.Step(sim, Round21.BeaconJumpCooldown + 1);
        Assert.Equal(TradeResult.Ok, Round21.CanBeaconJump(sim, here));
    }

    [Fact]
    public void Explore_ScansNearestUnscanned()
    {
        var sim = Sim();
        foreach (var s in sim.Galaxy.Systems) s.Scanned = false;
        int from = sim.CurrentSystem.Id;
        Assert.Equal(from, Round21.Explore(sim, from));
        int next = Round21.Explore(sim, from);
        Assert.Contains(next, sim.Galaxy.Neighbors(from));
        Assert.Contains("explore", TaskGroups.Missions);
        foreach (var s in sim.Galaxy.Systems) s.Scanned = true;
        Assert.Equal(-1, Round21.Explore(sim, from));
    }

    [Fact]
    public void StarEffects_ByStarType()
    {
        var sim = Sim();
        var sys = sim.CurrentSystem;
        var energy = new Projectile { Type = DamageType.Energy };
        var kin = new Projectile { Type = DamageType.Kinetic };
        float shield = Round21.StarShield(sim), hit = Round21.StarHit(sim, energy);
        if (sys.StarType == "white") Assert.Equal(Round21.WhiteStarShield, shield); else Assert.Equal(1f, shield);
        if (sys.StarType == "blue") Assert.Equal(Round21.BlueStarEnergy, hit); else Assert.Equal(1f, hit);
        Assert.Equal(1f, Round21.StarHit(sim, kin));
        Assert.Contains(sim.Galaxy.Systems, s => s.StarType is "white" or "blue" or "red");
    }

    [Fact]
    public void ScanData_SoldOnceAtRepublicStation()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        foreach (var s in sim.Galaxy.Systems.Take(4)) s.Scanned = true;
        int n = Round21.UnsoldScans(sim);
        Assert.True(n >= 4);
        p.Position += new Vector2(5000, 0);
        Assert.Equal(TradeResult.NotDocked, Round21.SellScanData(sim, p));
        p.Position = sim.Stations[0].Position; p.Velocity = Vector2.Zero;
        if (sim.DockedStation(p) is null || Reputation.RepublicOf(sim, sim.CurrentSystem) is null) return;
        float cr = sim.Credits;
        Assert.Equal(TradeResult.Ok, Round21.SellScanData(sim, p));
        Assert.True(sim.Credits > cr);
        Assert.Equal(0, Round21.UnsoldScans(sim));
        Assert.Equal(TradeResult.NotSold, Round21.SellScanData(sim, p));
    }

    [Theory]
    [InlineData("hull_frigate", "gunship")]
    [InlineData("hull_cruiser", "carrier")]
    [InlineData("hull_frigate", "supply")]
    [InlineData("hull_destroyer", "tank")]
    [InlineData("hull_dreadnought", "gunship")]
    public void AutoFill_MakesValidDesigns(string hull, string role)
    {
        var bp = new Blueprint { Id = "t", Hull = hull };
        var (parts, added) = DesignTools.AutoFill(bp, Round5Tests.Cat, role, maxParts: 120);
        Assert.NotEmpty(added);
        var r = ShipBuilder.Build(bp with { Parts = parts }, Round5Tests.Cat);
        Assert.True(r.IsValid, hull + "/" + role + ": " + string.Join(",", r.Issues.Select(i => i.Code)));
        var d = r.Design!;
        if (role == "gunship") Assert.Contains(d.Parts, x => x.Def.IsGun);
        if (role == "carrier") Assert.Contains(d.Parts, x => x.Def.Category == PartCategory.Hangar);
        if (role == "supply") Assert.Contains(d.Parts, x => x.Def.HasTag("supply"));
    }

    [Fact]
    public void Dreadnought_LockedBehindTech_AndBiggest()
    {
        var sim = Sim();
        var cat = Round5Tests.Cat;
        Assert.True(Research.HullLocked(sim, "hull_dreadnought"));
        Assert.True(cat.Hulls["hull_dreadnought"].Cells > cat.Hulls["hull_battleship"].Cells);
        var d = Round5Tests.D("dreadnought");
        Assert.Equal(4, d.Hull.SizeClass);
        Assert.True(TaskGroups.Dps(d) > TaskGroups.Dps(Round5Tests.D("battleship_mk2")));
    }

    [Fact]
    public void Save_RoundTripsRound21State()
    {
        var m = new MechState { BeaconJumpCd = 40, SoldScans = 7 };
        var back = JsonSerializer.Deserialize<MechState>(JsonSerializer.Serialize(m))!;
        Assert.Equal(40, back.BeaconJumpCd);
        Assert.Equal(7, back.SoldScans);
        Assert.Equal(0, JsonSerializer.Deserialize<MechState>("{}")!.SoldScans);
    }
}

public class Round21DefenseTests
{
    [Fact]
    public void Evade_And_ShieldBonus_ReduceIncoming()
    {
        var sim = Round5Tests.NewSim();
        var s = sim.Spawn(Round5Tests.D("patrol_corvette"), new Vector2(300, 0), 0, 1, AiKind.Pirate);
        Assert.Equal(1f, Round21.DefenseFactor(s), 3);
        s.EvadeBonus = 0.1f;
        Assert.Equal(0.9f, Round21.DefenseFactor(s), 3);
        s.EvadeBonus = 0; s.ShieldBonus = 1.2f;
        Assert.True(s.Shield > 0);
        Assert.Equal(1f / 1.2f, Round21.DefenseFactor(s), 3);
        s.Shield = 0;
        Assert.Equal(1f, Round21.DefenseFactor(s), 3);
    }
}
