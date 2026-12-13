using System.Numerics;
using Uzay.Sim;
using Uzay.Sim.AI;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

/// <summary>8. tur (görev 137-154): atış kuralları, yeni silahlar, dron, onarım, korsan YZ, keşif, karakol.</summary>
public class Round8Tests
{
    private static Simulation Sim()
    {
        var sim = Round5Tests.NewSim();
        foreach (var id in TestData.LoadEconomy().FleetShips) sim.ShipyardDesigns.Add(Round5Tests.D(id));
        sim.DroneDesign = Round5Tests.D("drone_fighter");
        return sim;
    }

    private static void Run(Simulation sim, float s) { for (int i = 0; i < (int)(s * 60); i++) sim.Update(1.0 / 60); }

    private static PartDef P(string id) => Round5Tests.Cat.Parts[id];

    /// <summary>Verilen parçaları basit gövdeye takılmış tasarım (gövde: muhrip, yer yeterli).</summary>
    private static ShipDesign With(params string[] extra)
    {
        var bp = TestData.LoadBlueprint("patrol_corvette");
        var hull = Round5Tests.Cat.Hulls["hull_destroyer"];
        var parts = new List<PartPlacement>
        {
            new("reactor_small", 3, 2), new("reactor_small", 3, 4), new("engine_small", 1.5f, 1.5f), new("engine_small", 1.5f, 3.5f), new("bridge", 6, 2.5f),
        };
        float x = 8;
        foreach (var e in extra)
        {
            var d = P(e);
            parts.Add(new PartPlacement(e, x + d.Width / 2f - 0.5f + 0.5f, 2.5f, 0));
            x += d.Width;
        }
        var res = ShipBuilder.Build(bp with { Id = "test_" + string.Join("_", extra), Hull = "hull_destroyer", Parts = parts }, Round5Tests.Cat);
        Assert.True(res.Design is not null, string.Join(",", res.Issues.Select(i => i.Code)));
        return res.Design!;
    }

    [Fact]
    public void NewParts_LoadWithSizesAndTags()
    {
        Assert.Equal(0, P("cannon").WeaponSize);
        Assert.Equal(0, P("turret_light").WeaponSize);
        Assert.Equal(1, P("turret").WeaponSize);
        Assert.Equal(2, P("turret_heavy").WeaponSize);
        Assert.Equal(2, P("torpedo_launcher").WeaponSize);
        Assert.Equal(PartCategory.Turret, P("turret_heavy").Category);
        Assert.Equal(PartCategory.Weapon, P("ion_cannon").Category);
        Assert.True(P("point_defense").HasTag("pd"));
        Assert.Equal(PartCategory.Hangar, P("hangar").Category);
        Assert.True(P("repair_beam").RepairRate > 0);
        var drone = Round5Tests.D("drone_fighter");
        Assert.Equal(0, drone.Hull.SizeClass);
        Assert.True(drone.Radius < Round5Tests.D("light_scout").Radius);
    }

    [Fact]
    public void SizeFactor_BigGunsWeakOnSmallTargets()
    {
        var sim = Sim();
        var small = sim.Spawn(Round5Tests.D("light_scout"), new Vector2(0, 500));
        Assert.Equal(0, Gunnery.TargetSize(small));
        Assert.Equal(1f, Gunnery.SizeFactor(0, small));
        Assert.Equal(0.7f, Gunnery.SizeFactor(2, small), 3);
        var big = sim.Spawn(Round5Tests.D("bulk_freighter"), new Vector2(0, 600));
        Assert.Equal(2, Gunnery.TargetSize(big));
        Assert.True(Gunnery.SizeFactor(0, big) < 1f);
        Assert.Equal(1f, Gunnery.SizeFactor(2, big));
    }

    [Fact]
    public void Evasion_GrowsWithSpeed_OnlyForSmallShips()
    {
        var sim = Sim();
        var small = sim.Spawn(Round5Tests.D("light_scout"), new Vector2(0, 500));
        Assert.Equal(0f, Gunnery.EvadeChance(small, 0));
        small.Velocity = new Vector2(30, 0);
        Assert.True(Gunnery.EvadeChance(small, 0) > 0.15f);
        Assert.True(Gunnery.EvadeChance(small, 2) > Gunnery.EvadeChance(small, 0));
        var big = sim.Spawn(Round5Tests.D("bulk_freighter"), new Vector2(0, 600));
        big.Velocity = new Vector2(30, 0);
        Assert.Equal(0f, Gunnery.EvadeChance(big, 0));
    }

    [Fact]
    public void Ion_StripsShield_AndSlowsEngines()
    {
        var sim = Sim();
        var s = sim.Spawn(Round5Tests.D("patrol_corvette"), new Vector2(0, 500));
        s.Shield = 20;
        Gunnery.IonHit(s, 8);
        Assert.Equal(12, s.Shield, 3);
        Assert.True(s.IonTimer > 0);
        Run(sim, 1.5f);
        Assert.Equal(0, s.IonTimer);
    }

    [Fact]
    public void PointDefense_ShootsDownMissiles()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        var ship = sim.Spawn(With("point_defense"), p.Position + new Vector2(0, 200), 0, 0, AiKind.None);
        sim.AddProjectile(new Projectile { OwnerId = 999, Faction = 1, Damage = 30, Type = DamageType.Explosive, Position = ship.Position + new Vector2(20, 0), PrevPosition = ship.Position + new Vector2(20, 0), Velocity = new Vector2(-1, 0), Life = 10, Homing = 2 });
        sim.AddProjectile(new Projectile { OwnerId = 999, Faction = 1, Damage = 30, Position = ship.Position + new Vector2(20, 5), PrevPosition = ship.Position + new Vector2(20, 5), Velocity = new Vector2(0, 0.01f), Life = 10 });
        Run(sim, 0.1f);
        Assert.DoesNotContain(sim.ProjectileList, x => x.Homing > 0);
        Assert.Contains(sim.ProjectileList, x => x.Homing == 0); // güdümsüz mermiye karışmaz
    }

    [Fact]
    public void RepairBeam_HealsDamagedAlly()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        var medic = sim.Spawn(With("repair_beam"), p.Position + new Vector2(0, 200), 0, 0, AiKind.None);
        var hurt = sim.Spawn(Round5Tests.D("patrol_corvette"), medic.Position + new Vector2(15, 0), 0, 0, AiKind.None);
        hurt.HullHp = hurt.HullMax * 0.5f;
        float before = hurt.HullHp;
        Run(sim, 2);
        Assert.True(hurt.HullHp > before + 5);
    }

    [Fact]
    public void Hangar_LaunchesDrones_InCombat_AndRecallsWhenCalm()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        var carrier = sim.Spawn(With("hangar"), p.Position + new Vector2(0, 300), 0, 0, AiKind.None);
        Run(sim, 0.5f);
        Assert.DoesNotContain(sim.Ships, s => s.Ai == AiKind.Drone);
        var pirate = sim.SpawnPirateAt(carrier.Position + new Vector2(50, 0), MathF.PI)!;
        Run(sim, Systems8.DroneRelaunch + 1);
        Assert.Equal(2, sim.Ships.Count(s => s.Ai == AiKind.Drone && s.DroneOwner == carrier.Id));
        sim.Remove(pirate);
        foreach (var d in sim.Ships.Where(s => s.Ai == AiKind.Drone)) d.Teleport(carrier.Position, 0);
        Run(sim, Systems8.DroneIdle + 1);
        Assert.DoesNotContain(sim.Ships, s => s.Ai == AiKind.Drone && !s.Destroyed && Vector2.Distance(s.Position, carrier.Position) < 10);
    }

    [Fact]
    public void Subsystem_AimedFireHitsChosenParts()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        var t = sim.SpawnPirateAt(p.Position + new Vector2(30, 0), 0)!;
        p.Control.TargetId = t.Id;
        sim.Mech.Subsystem = 2;
        int engines = 0, n = 200;
        for (int i = 0; i < n; i++)
        {
            int part = Gunnery.AimedPart(sim, t, new Projectile { OwnerId = p.Id, Faction = 0 }, -1, t.Position);
            if (part >= 0 && t.Design.Parts[part].Def.Category == PartCategory.Engine) engines++;
        }
        Assert.InRange(engines, n / 4, n * 3 / 4);
        sim.Mech.Subsystem = 0;
        Assert.Equal(-1, Gunnery.AimedPart(sim, t, new Projectile { OwnerId = p.Id }, -1, t.Position));
    }

    [Fact]
    public void Warband_GrowsWithFleet_AndNemesisLeadsFirst()
    {
        var sim = Sim();
        sim.PiratesEnabled = true;
        var sys = sim.CurrentSystem;
        int baseSize = Warbands.Size(sim, sys);
        for (int i = 0; i < 4; i++) Fleet.Add(sim, sim.ShipyardDesigns.First(), sim.PlayerShip!.Position + new Vector2(-10, i * 5), "");
        Assert.Equal(Math.Min(14, baseSize + 2), Warbands.Size(sim, sys));
        Warbands.Launch(sim, 4);
        Assert.NotNull(sim.Mech.Nemesis);
        var boss = sim.Ships.Single(s => s.Nemesis);
        Assert.True(boss.Leader);
        sim.Update(1.0 / 60);
        Assert.True(boss.DamageBonus >= 1.25f);
        boss.HullHp = boss.HullMax * 0.2f;
        sim.Update(1.0 / 60);
        Assert.DoesNotContain(sim.Ships, s => s.Nemesis);
        Assert.Equal(1, sim.Mech.Nemesis!.Level);
        Assert.Equal(1, sim.Mech.Nemesis.Escapes);
    }

    [Fact]
    public void Nemesis_DiesAfterTwoEscapes_AndPaysBounty()
    {
        var sim = Sim();
        sim.Mech.Nemesis = new NemesisInfo("X", 2, Nemesis.MaxEscapes, true, false);
        var s = sim.SpawnPirateAt(sim.PlayerShip!.Position + new Vector2(60, 0), 0)!;
        s.Nemesis = true;
        s.HullHp = s.HullMax * 0.2f;
        sim.Update(1.0 / 60);
        Assert.Contains(sim.Ships, x => x.Nemesis); // artık kaçmaz
        float c0 = sim.Credits;
        s.HullHp = 0; s.Destroyed = true;
        sim.Update(1.0 / 60);
        Assert.True(sim.Mech.Nemesis!.Dead);
        Assert.True(sim.Credits >= c0 + Nemesis.Bounty * sim.Difficulty.Income - 1);
    }

    [Fact]
    public void Pirates_Regroup_InsteadOfFleeingForever()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        var hurt = sim.SpawnPirateAt(p.Position + new Vector2(40, 0), 0)!;
        var mate = sim.SpawnPirateAt(p.Position + new Vector2(100, 0), 0)!;
        hurt.HullHp = hurt.HullMax * 0.05f;
        Run(sim, 8);
        Assert.True(hurt.Regrouped || hurt.Destroyed || Vector2.Distance(hurt.Position, mate.Position) < 60);
    }

    [Fact]
    public void Anomaly_ScansForReward()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        sim.Mech.Anomalies.Clear();
        sim.Mech.Anomalies.Add(new Anomaly(sim.CurrentSystem.Id, p.Position.X + 5, p.Position.Y, "gravity", 600, false));
        float r0 = sim.Mech.ResearchBonus;
        p.Control.Scan = true;
        Run(sim, Anomalies.ScanTime + 0.5f);
        p.Control.Scan = false;
        Assert.True(sim.Mech.Anomalies.Single().Scanned);
        Assert.Equal(r0 + 3, sim.Mech.ResearchBonus); // 19:27Z: anomali puanı yarıya
        Assert.NotNull(sim.Mech.LastAnomaly);
    }

    [Fact]
    public void GravityAnomaly_PullsShips()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        var c = p.Position + new Vector2(30, 0);
        sim.Mech.Anomalies.Clear();
        sim.Mech.Anomalies.Add(new Anomaly(sim.CurrentSystem.Id, c.X, c.Y, "gravity", 600, true));
        Run(sim, 1);
        Assert.True(p.Velocity.X > 0);
    }

    [Fact]
    public void Discovery_PaysForNewSystems_NotStart()
    {
        var sim = Sim();
        Run(sim, 0.1f);
        Assert.Single(sim.Mech.Discovered);
        float c0 = sim.Credits;
        int to = sim.Galaxy.Neighbors(sim.CurrentSystem.Id).First();
        sim.DebugEnterSystem(to, Vector2.Zero);
        sim.Galaxy[to].Visited = true;
        Run(sim, 0.1f);
        Assert.Equal(2, sim.Mech.Discovered.Count);
        Assert.True(sim.Credits >= c0 + Discovery.Bonus(sim.Galaxy[to]) * sim.Difficulty.Income - 1);
        Assert.InRange(Discovery.Percent(sim), 0.1f, 100f);
    }

    [Fact]
    public void AutoScout_ChainsThroughUnvisitedSystems()
    {
        var sim = Sim();
        var w = Fleet.Add(sim, sim.ShipyardDesigns.First(d => d.Blueprint.Id == "light_scout"), sim.PlayerShip!.Position, "");
        Assert.True(Scouting.Send(sim, w, auto: true));
        Assert.True(w.ScoutAuto);
        var gate = sim.CurrentSystem.Gates.First(g => g.Id == w.ScoutGate);
        Scouting.Depart(sim, w, gate);
        Assert.True(sim.Mech.Scouts.Single().Auto);
        int visited0 = sim.Galaxy.Systems.Count(s => s.Visited);
        for (int i = 0; i < 6 && sim.Mech.Scouts.Count > 0; i++)
            Run(sim, sim.Mech.Scouts.Max(s => s.Timer) + 0.5f);
        Assert.True(sim.Galaxy.Systems.Count(s => s.Visited) >= visited0 + 2);
    }

    [Fact]
    public void Outpost_BuildOnSurveyedPlanet_PaysDaily()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        var sys = sim.CurrentSystem;
        int idx = Enumerable.Range(0, sys.Planets.Count).FirstOrDefault(i => Surveys.Deposit(sim, sys.Id, i).richness >= 1, -1);
        if (idx < 0) return;
        Surveys.Complete(sim, idx);
        p.Teleport(Surveys.PlanetPos(sys, sys.Planets[idx]) + new Vector2(sys.Planets[idx].Size + 5, 0), 0);
        Assert.Equal(idx, Outposts.Buildable(sim, p));
        sim.Credits = 100;
        Assert.Equal(TradeResult.NotEnoughCredits, Outposts.Build(sim, p));
        sim.Credits = 10000;
        Assert.Equal(TradeResult.Ok, Outposts.Build(sim, p));
        Assert.Equal(-1, Outposts.Buildable(sim, p));
        float income = Outposts.Daily(sim);
        Assert.True(income >= Outposts.Income(1));
        sim.Update(1.0 / 60);
        float c0 = sim.Credits;
        sim.Day++;
        sim.Update(1.0 / 60);
        Assert.True(sim.Credits >= c0 + income * sim.Difficulty.Income - 1 || sim.Mech.Outposts[0].DamagedUntil >= sim.Day);
    }

    [Fact]
    public void BattlePower_ShareReflectsForces()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        Assert.Equal(1f, BattlePower.Share(sim));
        for (int i = 0; i < 4; i++) sim.SpawnPirateAt(p.Position + new Vector2(60, i * 8), 0);
        float weak = BattlePower.Share(sim);
        Assert.True(weak < 0.5f);
        for (int i = 0; i < 6; i++) Fleet.Add(sim, sim.ShipyardDesigns.First(d => d.Blueprint.Id == "strike_destroyer"), p.Position + new Vector2(-20, i * 8), "");
        Assert.True(BattlePower.Share(sim) > weak);
    }

    [Fact]
    public void TargetPicker_HeavyGunsPreferBigTargets()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        var heavy = sim.Spawn(With("turret_heavy"), p.Position + new Vector2(0, 300), 0, 0, AiKind.None);
        var small = sim.Spawn(Round5Tests.D("light_scout"), heavy.Position + new Vector2(30, 0), 0, 1, AiKind.None);
        var big = sim.Spawn(Round5Tests.D("bulk_freighter"), heavy.Position + new Vector2(40, 0), 0, 1, AiKind.None);
        sim.Update(1.0 / 60);
        Assert.Equal(2, TargetPicker.MainWeaponSize(heavy));
        Assert.Equal(big.Id, TargetPicker.Pick(heavy, sim, 200)!.Id);
    }

    [Fact]
    public void SalvageOrder_CollectsWreckCargo()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        var w = Fleet.Add(sim, sim.ShipyardDesigns.First(d => d.Blueprint.Id == "heavy_hauler"), p.Position + new Vector2(0, 40), "");
        sim.CurrentSystem.Wrecks.Add(new Wreck { Id = 999, Position = w.Position + new Vector2(30, 0), Cargo = new Dictionary<string, float> { ["alloy"] = 5 }, Life = 600 });
        w.Order = FleetOrder.Salvage;
        Run(sim, 15);
        Assert.True(w.CargoOf("alloy") > 4 || sim.Credits > 0 && !sim.CurrentSystem.Wrecks.Any(x => x.Id == 999));
    }
}
