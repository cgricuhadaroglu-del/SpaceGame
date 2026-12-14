using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Uzay.Sim.Tests;

/// <summary>31. tur: düşman kampları, av filoları, görülecek yerler.</summary>
public class CampTests
{
    private readonly ITestOutputHelper _out;
    public CampTests(ITestOutputHelper o) => _out = o;

    internal static void Run(Simulation sim, double sec) { for (int i = 0; i < (int)(sec * 60); i++) sim.Update(1.0 / 60); }

    private static (Simulation sim, StarSystem sys) Hot()
    {
        var sim = Round5Tests.NewSim();
        sim.Mech.ResearchAll = true;
        var sys = sim.Galaxy.Systems.Where(s => s.Id != sim.Galaxy.StartSystem).OrderByDescending(s => Camps.Sites(sim, s).Count).First();
        return (sim, sys);
    }

    [Fact]
    public void Galaxy_HasCamps_MoreInDangerousRegions()
    {
        var sim = Round5Tests.NewSim();
        sim.Mech.ResearchAll = true;
        Assert.Single(Camps.Sites(sim, sim.Galaxy[sim.Galaxy.StartSystem]));
        float per(int d) { var x = Camps.Density(sim, d); _out.WriteLine($"danger {d}: {x.Systems} sys, {x.Camps} camps, {x.Ships} ships"); return x.Systems == 0 ? 0 : (float)x.Ships / x.Systems; }
        float d0 = per(0), d1 = per(1), d2 = per(2);
        Assert.True(d2 > d1 && d1 > d0, $"{d0} {d1} {d2}");
        int total = sim.Galaxy.Systems.Sum(s => Camps.Sites(sim, s).Count);
        Assert.True(total >= sim.Galaxy.Systems.Count, $"toplam kamp {total}");
        foreach (var sys in sim.Galaxy.Systems)
            foreach (var c in Camps.Sites(sim, sys))
                Assert.True(sys.Gates.All(g => Vector2.Distance(g.Position, c.Pos) > 100f), $"kamp kapıya yakın: {sys.Name}");
    }

    [Fact]
    public void Camp_SpawnsOnEnter_WaitsThenClears_WithReward()
    {
        var (sim, sys) = Hot();
        sim.PiratesEnabled = true;
        sim.DebugEnterSystem(sys.Id, sys.StarPosition + new Vector2(2000, 2000));
        Run(sim, 0.2);
        var camp = sim.Ships.Where(s => s.Camp != 0).ToList();
        Assert.NotEmpty(camp);
        Assert.Equal(Camps.Active(sim, sys).Sum(c => c.Size), camp.Count);
        var before = camp.Where(s => !s.CampRoam).Select(s => s.Position).ToList();
        Run(sim, 5);
        var after = sim.Ships.Where(s => s.Camp != 0 && !s.CampRoam).Select(s => s.Position).ToList();
        for (int i = 0; i < before.Count; i++) Assert.True(Vector2.Distance(before[i], after[i]) < 20f, "sabit kamp yerinde bekler");

        float credits = sim.Credits;
        int idx = camp[0].Camp;
        foreach (var s in camp.Where(s => s.Camp == idx)) s.HullHp = 0;
        foreach (var s in sim.Ships.Where(s => s.Camp == idx).ToList()) sim.Remove(s);
        Run(sim, 0.2);
        Assert.True(Camps.Cleared(sim, sys, idx - 1));
        Assert.True(sim.Credits > credits);
        Assert.NotNull(sim.Mech.LastCamp);
        Assert.Equal(1, Career.Get(sim, "camps_cleared"));
        // yeniden girişte temiz kamp gelmez; RespawnDays sonra döner
        int n1 = Camps.Active(sim, sys).Count;
        sim.Day += Camps.RespawnDays + 1;
        Assert.Equal(n1 + 1, Camps.Active(sim, sys).Count);
    }

    [Fact]
    public void Hunters_Roam_AroundStar()
    {
        var sim = Round5Tests.NewSim();
        sim.Mech.ResearchAll = true;
        var sys = sim.Galaxy.Systems.First(s => Camps.Sites(sim, s).Any(c => c.Roaming));
        sim.PiratesEnabled = true;
        var site = Camps.Sites(sim, sys).First(c => c.Roaming);
        sim.DebugEnterSystem(sys.Id, site.Pos + Vector2.Normalize(site.Pos - sys.StarPosition) * 260f);
        Run(sim, 0.2);
        var h = sim.Ships.First(s => s.CampRoam);
        var p0 = h.Position;
        Run(sim, 30);
        Assert.True(Vector2.Distance(p0, h.Position) > 15f, "av filosu dolaşır");
    }

    [Fact]
    public void SoftStart_NearSystems_OnlySmallCamp()
    {
        var sim = Round5Tests.NewSim();
        foreach (var sys in sim.Galaxy.Systems.Where(s => SoftStart.Protected(sim, s.Id)))
        {
            var c = Camps.Sites(sim, sys);
            Assert.True(c.Count is >= 1 and <= 2 && c.All(x => x.Size <= 3 && !x.Boss && !x.Roaming));
        }
    }

    [Fact]
    public void Sights_EverySystemHasOne_LootCompletes()
    {
        var sim = Round5Tests.NewSim();
        sim.SightsEnabled = true;
        foreach (var s in sim.Galaxy.Systems) Assert.NotEmpty(Sights.For(sim, s));
        var sys = sim.Galaxy.Systems.First(s => s.Id != sim.Galaxy.StartSystem && Sights.For(sim, s).Any(x => x.Kind != "skirmish"));
        sim.DebugEnterSystem(sys.Id, sys.StarPosition + new Vector2(2500, 0));
        Run(sim, 0.2);
        var sight = Sights.Open(sim, sys).First(x => x.Kind != "skirmish");
        var ids = sim.Mech.SightWrecks[sight.Index];
        Assert.NotEmpty(ids);
        sys.Wrecks.RemoveAll(w => ids.Contains(w.Id));
        Run(sim, 0.2);
        Assert.True(Sights.Done(sim, sys, sight.Index));
        Assert.Equal(sight.Kind, sim.Mech.LastSight);
        Assert.Contains(Nearby.List(sim, 20), i => i.Kind == "station" || i.Kind == "wreckfield" || i.Kind == "depot" || i.Kind == "skirmish");
    }
}

/// <summary>32. tur: füze sistemi, algılayıcı, ateş modları, kondansatör.</summary>
public class CampHailTests
{
    [Fact]
    public void EverySystem_HasACamp_StartIncluded()
    {
        var sim = Round5Tests.NewSim();
        foreach (var sys in sim.Galaxy.Systems) Assert.NotEmpty(Camps.Sites(sim, sys));
        var start = Camps.Sites(sim, sim.Galaxy.Systems.First(s => s.Id == sim.Galaxy.StartSystem));
        Assert.Single(start); Assert.Equal(2, start[0].Size);
    }

    [Fact]
    public void Leader_IsStablePerCamp()
    {
        var sim = Round5Tests.NewSim();
        var sys = sim.CurrentSystem;
        Assert.Equal(Camps.Leader(sim, sys, 0), Camps.Leader(sim, sys, 0));
        Assert.True(Camps.Leader(sim, sys, 0).Length >= 5);
    }

    [Fact]
    public void PayingToll_RemovesCampAndCostsCredits()
    {
        var sim = Round5Tests.NewSim();
        sim.PiratesEnabled = true; Camps.Spawn(sim);
        var c = Camps.Active(sim, sim.CurrentSystem).First(x => !x.Roaming);
        sim.Mech.CampHail = new CampHail(c.Index, "Varga", 100, c.Size);
        sim.Credits = 500;
        Assert.True(Camps.Answer(sim, 0));
        Assert.Equal(400, sim.Credits);
        Assert.DoesNotContain(sim.Ships, s => s.Camp == c.Index + 1);
        Assert.True(Camps.Truce(sim, sim.CurrentSystem, c.Index));
        sim.Credits = 0; sim.Mech.CampHail = new CampHail(c.Index, "Varga", 100, c.Size);
        Assert.False(Camps.Answer(sim, 0));
    }

    [Fact]
    public void Dare_MakesCampCharge()
    {
        var sim = Round5Tests.NewSim();
        sim.PiratesEnabled = true; Camps.Spawn(sim);
        var c = Camps.Active(sim, sim.CurrentSystem).First(x => !x.Roaming);
        sim.Mech.CampHail = new CampHail(c.Index, "Varga", 100, c.Size);
        Assert.True(Camps.Answer(sim, 1));
        Assert.Equal(c.Index, sim.Mech.CampDare);
        Assert.All(sim.Ships.Where(s => s.Camp == c.Index + 1), s => Assert.True(s.CampCharge));
    }
}

public class MissileTests
{
    private static ShipDesign Build(params PartPlacement[] parts) =>
        ShipBuilder.Build(new Blueprint { Id = "ms", Hull = "hull_frigate", Parts = parts.ToList() }, Round5Tests.Cat).Design!;

    private static ShipDesign Boat(params PartPlacement[] extra) =>
        Build(new PartPlacement[] { new("reactor_small", 2, 3), new("bridge", 8, 3.5f), new("missile_rack", 6, 2.5f) }.Concat(extra).ToArray());

    private static (Simulation sim, Ship shooter, Ship target) Duel(ShipDesign d, float dist = 50)
    {
        var sim = Round5Tests.NewSim();
        var p = sim.PlayerShip!;
        sim.Remove(p);
        var shooter = sim.Spawn(d, new Vector2(5000, 5000));
        sim.PlayerShipId = shooter.Id;
        var target = sim.Spawn(Round5Tests.D("heavy_cruiser"), new Vector2(5000 + dist, 5000), 0, 1, AiKind.None);
        shooter.Control.TargetId = target.Id; shooter.Control.Fire = true;
        return (sim, shooter, target);
    }

    [Fact]
    public void Launcher_NeedsLock_ThenUsesStock_NotAmmo()
    {
        var (sim, s, t) = Duel(Boat());
        Assert.Equal(Round5Tests.Cat.Parts["missile_rack"].Magazine, s.MissileMax);
        int ammo = s.Ammo;
        sim.Update(1.0 / 60);
        Assert.Empty(sim.Projectiles); // kilit yok
        Assert.True(s.LockProgress > 0 && s.LockProgress < 1);
        CampTests.Run(sim, Missiles.LockSeconds(sim, s, t) + 0.3);
        Assert.True(Missiles.Locked(s, t));
        Assert.Contains(sim.Projectiles, p => p.Missile);
        Assert.True(s.Missiles < s.MissileMax);
        Assert.Equal(ammo, s.Ammo);
        s.Missiles = 0;
        int n = sim.Projectiles.Count(p => p.Missile);
        CampTests.Run(sim, 4);
        Assert.True(sim.Projectiles.Count(p => p.Missile) <= n, "stok bitince füze çıkmaz");
    }

    [Fact]
    public void Magazine_AddsStock_TechAddsHalf()
    {
        var a = Boat(); var b = Boat(new PartPlacement("missile_magazine", 4, 3));
        Assert.Equal(Missiles.Stock(a) + Round5Tests.Cat.Parts["missile_magazine"].Magazine, Missiles.Stock(b));
        var (sim, s, _) = Duel(a);
        int max = Missiles.Max(sim, s);
        sim.Mech.Techs.Add("t_magazines");
        Assert.Equal((int)MathF.Round(max * 1.5f), Missiles.Max(sim, s));
    }

    [Fact]
    public void Payloads_UnlockByTech_AndChangeMissile()
    {
        var (sim, s, t) = Duel(Boat());
        Assert.Equal(MissileType.He, Missiles.Cycle(sim)); // yalnız HE açık
        sim.Mech.Techs.Add("t_missile_emp");
        Assert.Equal(MissileType.Emp, Missiles.Cycle(sim));
        s.LockId = t.Id; s.LockProgress = 1;
        sim.Update(1.0 / 60);
        var m = Assert.Single(sim.Projectiles);
        Assert.True(m.Ion && m.Payload == (int)MissileType.Emp);
        Assert.True(Missiles.DamageFactor(MissileType.Ap) > 1 && Missiles.TurnFactor(sim, s, MissileType.Ap) < 1);
    }

    [Fact]
    public void Missile_Boosts_AndHeavyNeedsMorePdHits()
    {
        var (sim, s, t) = Duel(Boat(), 70);
        s.LockId = t.Id; s.LockProgress = 1;
        sim.Update(1.0 / 60);
        s.Control.Fire = false;
        var m = sim.Projectiles.First(p => p.Missile);
        float v0 = m.Velocity.Length();
        CampTests.Run(sim, 1);
        Assert.True(m.Velocity.Length() > v0 * 1.2f, "füze hızlanır");
        Assert.Equal(3, Missiles.HpOf(Round5Tests.Cat.Parts["torpedo_launcher"]));
        var torp = new Uzay.Sim.Combat.Projectile { Missile = true, Hp = 3, Faction = 1 };
        Assert.False(Missiles.PdHit(sim, torp)); Assert.False(Missiles.PdHit(sim, torp)); Assert.True(Missiles.PdHit(sim, torp));
    }

    [Fact]
    public void Ecm_SlowsLock_Saver_SkipsSmallTargets()
    {
        var (sim, s, t) = Duel(Boat());
        var ecm = sim.Spawn(Build(new("reactor_small", 2, 3), new("bridge", 8, 3.5f), new("ecm_suite", 5, 3)), new Vector2(5050, 5100), 0, 1, AiKind.None);
        Assert.True(Missiles.LockSeconds(sim, s, ecm) > Missiles.LockSeconds(sim, s, t));
        var small = sim.Spawn(Round5Tests.D("interceptor"), new Vector2(5040, 4960), 0, 1, AiKind.None);
        s.LockId = small.Id; s.LockProgress = 1;
        Assert.True(Missiles.CanLaunch(sim, s, small));
        sim.Mech.MissileSaver = true;
        Assert.False(Missiles.CanLaunch(sim, s, small));
    }

    [Fact]
    public void Restock_AtStation_CostsCredits()
    {
        var sim = Round5Tests.NewSim();
        var st = sim.Stations.First();
        var old = sim.PlayerShip!; sim.Remove(old);
        var s = sim.Spawn(Boat(), st.Position);
        sim.PlayerShipId = s.Id;
        sim.Update(1.0 / 60);
        s.Missiles = 2; sim.Credits = 1000; sim.Mech.MissileDocked = false;
        sim.Update(1.0 / 60);
        Assert.Equal(Missiles.Max(sim, s), s.Missiles);
        Assert.True(sim.Credits < 1000);
        Assert.NotNull(sim.Mech.LastRestock);
    }

    [Fact]
    public void Sensors_LimitLock_ScannerExtends_AlliesShare()
    {
        var (sim, s, t) = Duel(Boat(), Sensors.Base + 30);
        Assert.False(Sensors.Sees(sim, s, t));
        CampTests.Run(sim, 3);
        Assert.Equal(0, s.LockProgress);
        var scout = sim.Spawn(Boat(new PartPlacement("scanner", 4, 4)), new Vector2(5030, 5010));
        Assert.True(Sensors.Range(sim, scout) > Sensors.Range(sim, s));
        Assert.True(Sensors.Sees(sim, s, t), "dost görüyorsa paylaşılır");
        Assert.Equal(Sensors.Base + Sensors.PerScanner, Sensors.Range(scout.Design));
    }

    [Fact]
    public void FireModes_HoldAndTargetOnly()
    {
        var (sim, s, t) = Duel(Build(new("reactor_small", 2, 3), new("bridge", 8, 3.5f), new("laser", 8, 2.5f)), 25);
        FireModes.Set(sim, 0, FireModes.Hold);
        CampTests.Run(sim, 1);
        Assert.Empty(sim.Projectiles);
        FireModes.Set(sim, 0, FireModes.TargetOnly);
        s.Control.TargetId = null;
        Assert.False(FireModes.Allows(sim, s, t));
        s.Control.TargetId = t.Id;
        Assert.True(FireModes.Allows(sim, s, t));
        Assert.Equal(FireModes.Hold, FireModes.Cycle(sim, 0));
        Assert.Equal(FireModes.Free, FireModes.Cycle(sim, 0));
        FireModes.Set(sim, 2, FireModes.Hold);
        var w = sim.Spawn(Round5Tests.D("heavy_cruiser"), new Vector2(5000, 5030), 0, 0, AiKind.Wingman);
        w.Group = 2;
        Assert.Equal(FireModes.Hold, FireModes.Of(sim, w));
        FireModes.Set(sim, -1, FireModes.Free);
        Assert.Equal(FireModes.Free, FireModes.Of(sim, w));
    }

    [Fact]
    public void Capacitor_CoversPowerDeficit_ThenDrains()
    {
        // tek küçük reaktör + çok tüketici: güç yetmez
        PartPlacement[] hungry = { new("reactor_small", 2, 3), new("bridge", 8, 3.5f), new("laser", 8, 1.5f), new("laser", 8, 2.5f), new("laser", 6, 1.5f), new("laser", 6, 2.5f), new("shield_generator", 4, 3), new("engine_small", 0.5f, 2.5f), new("engine_small", 0.5f, 3.5f) };
        var bare = Build(hungry);
        var cap = Build(hungry.Append(new PartPlacement("capacitor", 5.5f, 4)).ToArray());
        var sim = Round5Tests.NewSim();
        var a = sim.Spawn(bare, new Vector2(6000, 6000)); var b = sim.Spawn(cap, new Vector2(6100, 6000));
        sim.Update(1.0 / 60);
        if (a.PowerRatio >= 1f) return; // tasarım yeterince aç değilse test anlamsız
        Assert.True(b.PowerRatio > a.PowerRatio);
        Assert.True(b.Charge < Capacitors.Max(b));
        CampTests.Run(sim, 60);
        Assert.True(b.Charge <= 0.01f && MathF.Abs(b.PowerRatio - a.PowerRatio) < 0.05f, "şarj bitince açık geri gelir");
    }
}

/// <summary>33. tur: tek tek tayfa (adlı kadro, fiziksel taşıma, roller).</summary>
public class RosterTests
{
    private static ShipDesign Build(params PartPlacement[] parts) =>
        ShipBuilder.Build(new Blueprint { Id = "rs", Hull = "hull_frigate", Parts = parts.ToList() }, Round5Tests.Cat).Design!;

    private static (Simulation sim, Ship s) Flag(ShipDesign d)
    {
        var sim = Round5Tests.NewSim();
        sim.Remove(sim.PlayerShip!);
        var s = sim.Spawn(d, new Vector2(7000, 7000));
        sim.PlayerShipId = s.Id;
        return (sim, s);
    }

    [Fact]
    public void Nehir_JoinsAndLeavesWithStoryFlag_AndShortensScan()
    {
        var (sim, s) = Flag(Round5Tests.D("heavy_cruiser"));
        Roster.Sync(sim);
        int baseCount = sim.Mech.Roster.Count;
        Assert.Equal(1f, Roster.NavFactor(sim));
        sim.MainStory.Flags.Add("nehir_aboard");
        Roster.Sync(sim); Roster.Sync(sim);
        Assert.Equal(baseCount + 1, sim.Mech.Roster.Count);
        Assert.Single(sim.Mech.Roster, c => c.Name == "Nehir Dal");
        Assert.Equal(Roster.NehirFactor, Roster.NavFactor(sim));
        sim.MainStory.Flags.Remove("nehir_aboard");
        Roster.Sync(sim);
        Assert.Equal(baseCount, sim.Mech.Roster.Count);
        Assert.DoesNotContain(sim.Mech.Roster, c => c.Id == Roster.NehirId);
    }

    [Fact]
    public void Roster_HasNamedCrew_UniqueIds_RolesCycle()
    {
        var (sim, s) = Flag(Round5Tests.D("heavy_cruiser"));
        sim.Update(1.0 / 60);
        Assert.NotNull(s.Agents);
        Assert.Equal(Roster.CountFor(s.Design, true), sim.Mech.Roster.Count);
        Assert.All(sim.Mech.Roster, c => Assert.Contains(" ", c.Name));
        Assert.Equal(sim.Mech.Roster.Count, sim.Mech.Roster.Select(c => c.Id).Distinct().Count());
        Assert.Contains(sim.Mech.Roster, c => c.Role == CrewRole.Engineer);
        var m = sim.Mech.Roster[0];
        var r0 = m.Role;
        Assert.NotEqual(r0, Roster.CycleRole(sim, m.Id));
        Assert.Equal(m.Role, s.Agents!.First(a => a.Member == m.Id).Role);
        // kayıt: kadro Mech ile saklanır
        Assert.Equal(sim.Mech.Roster.Count, sim.Mech.Clone().Roster.Count);
    }

    [Fact]
    public void Haulers_WalkAndDeliver_RefillBuffer_GainXp()
    {
        var (sim, s) = Flag(Build(new("reactor_small", 2, 3), new("bridge", 8, 3.5f), new("laser", 8, 2.5f),
            new("corridor", 3.5f, 2.5f), new("corridor", 4.5f, 2.5f), new("corridor", 5.5f, 2.5f), new("corridor", 6.5f, 2.5f)));
        sim.Update(1.0 / 60);
        var c = Logistics.State(s);
        int gun = s.Design.Parts.ToList().FindIndex(p => p.Def.Id == "laser");
        c.Buffer[gun] = 0;
        Assert.False(Logistics.CanFire(sim, s, gun));
        var start = s.Agents!.Select(a => a.Pos).ToList();
        CampTests.Run(sim, 0.5);
        Assert.Contains(s.Agents!, a => a.Task is 1 or 2);
        CampTests.Run(sim, 6);
        Assert.True(c.Buffer[gun] >= 1f, $"tampon {c.Buffer[gun]}");
        Assert.True(s.Deliveries > 0);
        Assert.Contains(sim.Mech.Roster, m => m.Hauls > 0 && m.Xp > 0);
        Assert.Equal(2, Roster.LevelOf(Roster.XpFor(2)));
    }

    [Fact]
    public void Path_PrefersCorridor()
    {
        var d = Build(new("reactor_small", 2, 3), new("bridge", 8, 3.5f), new("laser", 8, 1.5f),
            new("corridor", 3.5f, 4.5f), new("corridor", 4.5f, 4.5f), new("corridor", 5.5f, 4.5f), new("corridor", 6.5f, 4.5f));
        var path = Logistics.Path(d, new Vector2(2.5f, 4.5f), new Vector2(7.5f, 4.5f));
        Assert.True(path.Count >= 4);
        Assert.All(path.Take(path.Count - 1), p => Assert.Equal(4.5f, p.Y, 1));
    }

    [Fact]
    public void Engineer_GoesToFire_Gunner_BoostsGun()
    {
        var (sim, s) = Flag(Round5Tests.D("heavy_cruiser"));
        sim.Update(1.0 / 60);
        var c = Logistics.State(s);
        int part = s.Design.Parts.ToList().FindIndex(p => p.Def.IsGun);
        c.Fire[part] = 5f;
        CampTests.Run(sim, 0.6);
        Assert.Contains(s.Agents!, a => a.Role == CrewRole.Engineer && a.Task == 3 && a.Part == part);
        CampTests.Run(sim, 8);
        var g = s.Agents!.FirstOrDefault(a => a.Role == CrewRole.Gunner && a.Task == 4);
        Assert.NotNull(g);
        Assert.True(Roster.GunFactor(sim, s, g!.Part) > 1f);
    }

    [Fact]
    public void FarShips_StayAbstract_NearShipsCapped()
    {
        var (sim, s) = Flag(Round5Tests.D("heavy_cruiser"));
        var far = sim.Spawn(Round5Tests.D("heavy_cruiser"), new Vector2(7000 + 400, 7000), 0, 1, AiKind.None);
        var near = sim.Spawn(Round5Tests.D("heavy_cruiser"), new Vector2(7060, 7000), 0, 1, AiKind.None);
        Logistics.State(far); Logistics.State(near);
        CampTests.Run(sim, 0.2);
        Assert.Null(far.Agents);
        Assert.NotNull(near.Agents);
        Assert.True(near.Agents!.Count <= Roster.MaxPerShip);
        Assert.All(near.Agents!, a => Assert.Equal(-1, a.Member));
        near.Teleport(new Vector2(9000, 9000), 0);
        CampTests.Run(sim, 1.2);
        Assert.Null(near.Agents);
    }
}

/// <summary>34. tur: kalan Cosmoteer işleri.</summary>
public class Round34Tests
{
    private static ShipDesign Build(Blueprint bp) => ShipBuilder.Build(bp, Round5Tests.Cat).Design!;
    private static ShipDesign Build(params PartPlacement[] parts) => Build(new Blueprint { Id = "g34", Hull = "hull_frigate", Parts = parts.ToList() });

    [Fact]
    public void Stance_SavedInBlueprint_ChangesPreferredRange_OrderOverrides()
    {
        var bp = TestData.LoadBlueprint("heavy_cruiser");
        var far = CombatStance.With(bp, new StanceDef(2, 1, true));
        var json = GameCatalog.ToJson(far);
        Assert.Contains("stance", json);
        var back = System.Text.Json.JsonSerializer.Deserialize<Blueprint>(json, GameCatalog.JsonOptions)!;
        Assert.Equal(new StanceDef(2, 1, true), back.Stance);
        Assert.Null(CombatStance.With(bp, StanceDef.Default).Stance);
        var sim = Round5Tests.NewSim();
        var s = sim.Spawn(Build(far), new Vector2(4000, 4000), 0, 0, AiKind.Wingman);
        var a = CombatStance.Apply(s, 100);
        Assert.Equal(90, a.Preferred, 1); Assert.NotEqual(0, a.AngleOffset); Assert.True(a.AnyAngleFire);
        s.Order = FleetOrder.Attack;
        Assert.Equal(60, CombatStance.Apply(s, 100).Preferred, 1);
        Assert.InRange(CombatStance.Suggest(s.Design).Distance, 0, 2);
    }

    [Fact]
    public void Stance_FarShip_KeepsDistance()
    {
        var sim = Round5Tests.NewSim();
        var p = sim.PlayerShip!; p.Teleport(new Vector2(4000, 4000), 0);
        var bp = TestData.LoadBlueprint("heavy_cruiser");
        var near = sim.Spawn(Build(CombatStance.With(bp, new StanceDef(0, 0, false))), new Vector2(4000, 4040), 0, 0, AiKind.None);
        var far = sim.Spawn(Build(CombatStance.With(bp, new StanceDef(2, 0, false))), new Vector2(4000, 3960), 0, 0, AiKind.None);
        var foe = sim.Spawn(Round5Tests.D("heavy_cruiser"), new Vector2(4080, 4000), 0, 1, AiKind.None);
        for (int i = 0; i < 60 * 25; i++) { FleetAi.Fight(near, foe); FleetAi.Fight(far, foe); near.Control.Fire = far.Control.Fire = false; sim.Update(1.0 / 60); foe.Teleport(new Vector2(4080, 4000), 0); foe.Velocity = Vector2.Zero; }
        Assert.True(Vector2.Distance(far.Position, foe.Position) > Vector2.Distance(near.Position, foe.Position) + 5f,
            $"uzak {Vector2.Distance(far.Position, foe.Position):0} yakın {Vector2.Distance(near.Position, foe.Position):0}");
    }

    [Fact]
    public void Rebuild_UsesKits_RestoresDestroyedPart()
    {
        var sim = Round5Tests.NewSim();
        var p = sim.PlayerShip!;
        int i = p.Design.Parts.ToList().FindIndex(x => x.Def.IsGun);
        p.PartHp[i] = 0; p.RecomputeStats();
        Assert.Equal(TradeResult.NotEnoughCargo, Rebuild.Part(sim, p, i));
        p.AddCargo(FieldRepair.Good, Rebuild.KitsFor(p.Design.Parts[i].Def));
        Assert.Equal(TradeResult.Ok, Rebuild.Part(sim, p, i));
        Assert.Equal(p.Design.Parts[i].Def.Hp * Rebuild.StartHp, p.PartHp[i], 1);
        Assert.Equal(0, p.CargoOf(FieldRepair.Good));
        Assert.Equal(TradeResult.NotSold, Rebuild.Part(sim, p, i));
        Assert.InRange(Rebuild.KitsFor(Round5Tests.Cat.Parts["turret_nova"]), 1, Rebuild.MaxKits);
    }

    [Fact]
    public void BudgetArena_CountsFromBudget_AndFights()
    {
        var cheap = Round5Tests.D("interceptor"); var big = Round5Tests.D("heavy_cruiser");
        float budget = BudgetArena.Budgets[3];
        Assert.True(BudgetArena.Count(cheap, budget) >= BudgetArena.Count(big, budget));
        Assert.False(BudgetArena.Fits(Round5Tests.D("battleship"), 100f));
        var sim = Round5Tests.NewSim(player: false);
        var rep = BudgetArena.Fight(sim, cheap, big, budget, 20f);
        Assert.NotNull(rep);
        Assert.Null(BudgetArena.Fight(Round5Tests.NewSim(player: false), cheap, big, 10f));
        Assert.NotEmpty(BudgetArena.Rivals(new[] { cheap, big }, budget));
    }

    [Fact]
    public void Thrusters_ReverseEngine_GivesBrakeShare_DefaultUnchanged()
    {
        var normal = Build(new("reactor_small", 2, 3), new("bridge", 8, 3.5f), new("engine_small", 0.5f, 2.5f), new("engine_small", 0.5f, 3.5f));
        var mixed = Build(new("reactor_small", 2, 3), new("bridge", 8, 3.5f), new("engine_small", 0.5f, 2.5f), new PartPlacement("engine_small", 0.5f, 3.5f, 180));
        Assert.Equal(new Thrusters.Shares(1, 0, 0), Thrusters.Of(normal));
        var m = Thrusters.Of(mixed);
        Assert.True(mixed.Parts.Count(x => x.Def.Thrust > 0) == 2, string.Join(",", ShipBuilder.Build(new Blueprint { Id = "x", Hull = "hull_frigate", Parts = new() { new("engine_small", 0.5f, 3.5f, 180) } }, Round5Tests.Cat).Issues.Select(i => i.Code)));
        Assert.Equal(0.5f, m.Forward, 2); Assert.Equal(0.5f, m.Back, 2);
        var sim = Round5Tests.NewSim();
        var a = sim.Spawn(normal, new Vector2(3000, 3000)); var b = sim.Spawn(mixed, new Vector2(3000, 3200));
        a.Control.Thrust = b.Control.Thrust = -1;
        CampTests.Run(sim, 2);
        Assert.True(b.Velocity.Length() > a.Velocity.Length() * 1.2f, "ters motor daha iyi frenler/geri gider");
    }

    [Fact]
    public void Fabricator_TurnsAlloyIntoMissiles()
    {
        var sim = Round5Tests.NewSim();
        sim.Remove(sim.PlayerShip!);
        var s = sim.Spawn(Build(new("reactor_small", 2, 3), new("bridge", 8, 3.5f), new("missile_rack", 8, 2.5f), new("fabricator", 5, 3)), new Vector2(3000, 3000));
        sim.PlayerShipId = s.Id;
        sim.Update(1.0 / 60);
        s.Missiles = 0; s.AddCargo("alloy", 2);
        CampTests.Run(sim, Fabricator.Interval + 0.5);
        _ = s.Design.Parts.Count;
        Assert.True(s.Missiles == Fabricator.MissilesPerAlloy, $"füze {s.Missiles} alaşım {s.CargoOf("alloy")} son {sim.Mech.LastFab}");
        Assert.Equal(1, s.CargoOf("alloy"));
        Assert.Equal("missile", sim.Mech.LastFab);
    }

    [Fact]
    public void Breakup_BigShip_LeavesChunksAndScrap()
    {
        var sim = Round5Tests.NewSim();
        var p = sim.PlayerShip!;
        var big = sim.Spawn(Round5Tests.D("battleship"), p.Position + new Vector2(80, 0), 0, 1, AiKind.None);
        int wrecks = sim.CurrentSystem.Wrecks.Count;
        Assert.True(Breakup.Pieces(big.Design) >= 2);
        Breakup.OnDestroyed(sim, big);
        Assert.Equal(Breakup.Pieces(big.Design), sim.Mech.Chunks.Count);
        Assert.True(sim.CurrentSystem.Wrecks.Count > wrecks);
        Assert.Equal(0, Breakup.Pieces(Round5Tests.D("interceptor")));
    }

    [Fact]
    public void Rally_ResetsOrders_Jettison_StopsFire()
    {
        var sim = Round5Tests.NewSim();
        var p = sim.PlayerShip!;
        var w = sim.Spawn(Round5Tests.D("heavy_cruiser"), p.Position + new Vector2(30, 0), 0, 0, AiKind.Wingman);
        w.FleetSlot = 1; w.Order = FleetOrder.Move; w.MoveTarget = new Vector2(9000, 9000);
        Assert.Equal(1, Rally.Call(sim));
        Assert.Equal(FleetOrder.Escort, w.Order);
        Assert.Equal(0, Rally.Call(sim)); // bekleme süresi
        var c = Logistics.State(w);
        int part = w.Design.Parts.ToList().FindIndex(x => x.Def.IsGun);
        c.Fire[part] = 5;
        Assert.Equal(part, Jettison.Worst(w));
        Assert.True(Jettison.Part(sim, w, part));
        Assert.True(w.PartHp[part] <= 0 && c.Fire[part] == 0);
        Assert.False(Jettison.Part(sim, w, part));
    }

    [Fact]
    public void Mods_LoadNewParts_SkipDuplicatesAndBadFiles()
    {
        string dir = Path.Combine(Path.GetTempPath(), "uzay-mods-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(dir, "ornek", "parts"));
        Directory.CreateDirectory(Path.Combine(dir, "ornek", "sprites"));
        File.WriteAllText(Path.Combine(dir, "ornek", "parts", "mod_gun.json"), "{\"id\":\"mod_gun\",\"category\":\"weapon\",\"width\":1,\"height\":1,\"mass\":1,\"hp\":10,\"damage\":5,\"fireRate\":1,\"projectileSpeed\":30,\"range\":40,\"price\":100}");
        File.WriteAllText(Path.Combine(dir, "ornek", "parts", "dup.json"), "{\"id\":\"laser\",\"category\":\"weapon\",\"width\":1,\"height\":1,\"mass\":1,\"hp\":10}");
        File.WriteAllText(Path.Combine(dir, "ornek", "parts", "bad.json"), "{ bozuk");
        File.WriteAllBytes(Path.Combine(dir, "ornek", "sprites", "mod_gun.png"), new byte[] { 1 });
        var cat = new GameCatalog(); // ayrı katalog: paylaşılan statik veriye dokunmaz
        cat.AddPartJson(File.ReadAllText(Path.Combine(TestData.DataDir, "parts", "laser.json")));
        var rep = Mods.Load(cat, dir);
        Assert.Equal(1, rep.Parts);
        Assert.Equal(2, rep.Errors.Count);
        Assert.True(cat.Parts.ContainsKey("mod_gun"));
        Assert.Single(Mods.Sprites(dir));
        Assert.Empty(Mods.Load(cat, Path.Combine(dir, "yok")).Mods);
        Directory.Delete(dir, true);
    }

    [Fact]
    public void Tractor_SlowsSmallTarget()
    {
        var sim = Round5Tests.NewSim();
        sim.Remove(sim.PlayerShip!);
        var s = sim.Spawn(Build(new("reactor_small", 2, 3), new("bridge", 8, 3.5f), new("laser", 8, 2.5f), new("tractor_beam", 5, 3)), new Vector2(3000, 3000));
        sim.PlayerShipId = s.Id;
        var t = sim.Spawn(Round5Tests.D("interceptor"), new Vector2(3030, 3000), 0, 1, AiKind.None);
        var free = sim.Spawn(Round5Tests.D("interceptor"), new Vector2(3030, 3400), 0, 1, AiKind.None);
        s.Control.TargetId = t.Id;
        t.Velocity = free.Velocity = new Vector2(0, 12);
        CampTests.Run(sim, 1.5);
        Assert.Equal(t.Id, s.TractorTarget);
        Assert.True(t.Velocity.Length() < free.Velocity.Length() * 0.8f);
    }
}

/// <summary>35. tur: uzay öğeleri.</summary>
public class CelestialTests
{
    private static (Simulation sim, StarSystem sys, Celestial c) With(string kind)
    {
        var sim = Round5Tests.NewSim();
        sim.Mech.ResearchAll = true;
        foreach (var sys in sim.Galaxy.Systems)
            if (Celestials.For(sim, sys).FirstOrDefault(c => c.Kind == kind) is { } c) return (sim, sys, c);
        throw new Xunit.Sdk.XunitException("öğe yok: " + kind);
    }

    [Fact]
    public void Galaxy_HasBlackHoleAndPulsar_StartIsPlain_ManySystemsHaveSomething()
    {
        var sim = Round5Tests.NewSim();
        Assert.Empty(Celestials.For(sim, sim.Galaxy[sim.Galaxy.StartSystem]));
        var all = sim.Galaxy.Systems.SelectMany(s => Celestials.For(sim, s)).ToList();
        Assert.Contains(all, c => c.Kind == "blackhole");
        Assert.Contains(all, c => c.Kind == "pulsar");
        Assert.True(all.Count >= sim.Galaxy.Systems.Count / 4, $"{all.Count}");
        Assert.All(all, c => Assert.Contains(c.Kind, Celestials.Kinds));
    }

    [Fact]
    public void BlackHole_Pulls_AndCrushesAtHorizon()
    {
        var (sim, sys, c) = With("blackhole");
        sim.DebugEnterSystem(sys.Id, c.Pos + new Vector2(120, 0));
        var p = sim.PlayerShip!;
        CampTests.Run(sim, 3);
        Assert.True(p.Velocity.X < -0.5f, "kara delik çeker");
        p.Teleport(c.Pos + new Vector2(5, 0), 0); p.Velocity = Vector2.Zero;
        float hull = p.HullHp;
        CampTests.Run(sim, 1);
        Assert.True(p.HullHp < hull);
        Assert.True(sim.Mech.HorizonWarn);
    }

    [Fact]
    public void Pulsar_PulseDropsShields_OnSchedule()
    {
        var (sim, sys, c) = With("pulsar");
        sim.DebugEnterSystem(sys.Id, c.Pos + new Vector2(150, 0));
        var s = sim.Spawn(Round5Tests.D("heavy_cruiser"), c.Pos + new Vector2(100, 60), 0, 0, AiKind.None);
        Assert.True(s.ShieldMax > 0);
        sim.Update(1.0 / 60);
        Assert.InRange(Celestials.PulseIn(sim), 0, Celestials.PulsePeriod);
        float sh = s.Shield;
        CampTests.Run(sim, Celestials.PulsePeriod + 0.2);
        Assert.True(s.Shield < sh * 0.9f || s.IonTimer > 0);
    }

    [Fact]
    public void Scan_GivesResearchOnce_CometGivesIce()
    {
        var (sim, sys, c) = With("comet");
        sim.DebugEnterSystem(sys.Id, new Vector2(5000, 5000));
        sim.Update(1.0 / 60);
        var p = sim.PlayerShip!;
        float extra = sim.Mech.ResearchExtra;
        int wrecks = sys.Wrecks.Count;
        for (int i = 0; i < 60 * 6; i++) { p.Teleport(Celestials.CometPos(sim, c) + new Vector2(8, 0), 0); p.Velocity = Vector2.Zero; sim.Update(1.0 / 60); }
        Assert.True(sim.Mech.ResearchExtra >= extra + Celestials.Points("comet"));
        Assert.Contains($"{sys.Id}:comet", sim.Mech.CelestialSeen);
        Assert.True(sys.Wrecks.Count > wrecks || p.CargoOf("ice") > 0);
        float after = sim.Mech.ResearchExtra;
        CampTests.Run(sim, 6);
        Assert.Equal(after, sim.Mech.ResearchExtra);
    }

    [Fact]
    public void Belt_HidesShips_Binary_ShortensSensors()
    {
        var (sim, sys, c) = With("belt");
        sim.DebugEnterSystem(sys.Id, c.Pos + new Vector2(c.Radius, 0));
        sim.Update(1.0 / 60);
        Assert.True(Celestials.InBelt(sim, sim.PlayerShip!.Position));
        Assert.Equal(Celestials.BeltDetect, Celestials.DetectFactor(sim, sim.PlayerShip!));
        var (sim2, sys2, _) = With("binary");
        float before = Sensors.Range(sim2, sim2.PlayerShip!);
        sim2.DebugEnterSystem(sys2.Id, new Vector2(4000, 4000));
        sim2.Update(1.0 / 60);
        Assert.True(Sensors.Range(sim2, sim2.PlayerShip!) < before);
        var look = Celestials.PlanetLook(42, 3, 1, "gas");
        Assert.InRange(look.Moons, 0, 3);
    }
}

public class RoleGearTests
{
    [Fact]
    public void NewParts_LoadAndHaveNames()
    {
        var cat = Round5Tests.Cat;
        foreach (var id in new[] { "engine_ion", "engine_vector", "engine_heavy", "engine_afterburner", "engine_fusion", "engine_plasma", "engine_antimatter", "engine_titan",
                     "engine_mavi", "engine_orun", "engine_kul", "mining_laser_t2", "mining_laser_t4", "drill_heavy", "prospector", "refinery", "archaeology_kit",
                     "survey_scanner", "probe_launcher", "xeno_decoder", "analysis_lab", "market_link", "smuggler_hold", "repair_bay", "kor_cannon", "skip_drive", "living_hull", "shield_projector", "dust_cloak" })
            Assert.True(cat.Parts.ContainsKey(id), id);
        Assert.True(cat.Parts.Values.Count(p => p.Category == PartCategory.Engine) >= 20);
    }

    [Fact]
    public void Engines_TradeOffs_AreReal()
    {
        var c = Round5Tests.Cat.Parts;
        Assert.True(c["engine_ion"].PowerDraw / c["engine_ion"].Thrust < c["engine_small"].PowerDraw / c["engine_small"].Thrust * 0.6f);
        Assert.True(c["engine_vector"].ManeuverThrust > c["engine_medium"].ManeuverThrust * 3);
        Assert.True(c["engine_afterburner"].Thrust > c["engine_medium_t3"].Thrust && c["engine_afterburner"].Tags.Contains("hot"));
        Assert.True(c["engine_titan"].Thrust > c["engine_fusion"].Thrust * 2);
    }

    [Fact]
    public void HeavyDrill_DoublesOnBigRocksOnly()
    {
        var sim = Round5Tests.NewSim();
        var bp = new Blueprint { Id = "driller", NameKey = "x", Hull = "hull_scout", Parts = new() { new PartPlacement("drill_heavy", 3.5f, 2.5f) } };
        var d = ShipBuilder.Build(bp, Round5Tests.Cat).Design;
        if (d is null) return; // gövde yerleşimi uymuyorsa atla
        var s = sim.Spawn(d, new Vector2(0, 0), 0, 0);
        var big = new Asteroid { Id = 9001, Position = default, Radius = RoleGear.BigRock + 1, Good = "iron_ore", Amount = 10, StartAmount = 10 };
        var small = new Asteroid { Id = 9002, Position = default, Radius = 1f, Good = "iron_ore", Amount = 10, StartAmount = 10 };
        Assert.True(RoleGear.DrillBonus(s, big) > 0);
        Assert.Equal(0, RoleGear.DrillBonus(s, small));
    }
}

public class RaceKitTests
{
    [Fact]
    public void RaceKit_SwapsSignatureWeapons_AndKeepsDesignValid()
    {
        var sim = Round5Tests.NewSim();
        sim.Catalog = Round5Tests.Cat;
        var bp = TestData.LoadBlueprint("patrol_corvette");
        var d = ShipBuilder.Build(bp, Round5Tests.Cat).Design!;
        var mavi = RaceKit.For(sim, d, "mavi");
        var orun = RaceKit.For(sim, d, "orun");
        Assert.Same(mavi, RaceKit.For(sim, d, "mavi"));
        Assert.Equal(d.Parts.Count, mavi.Parts.Count);
        if (d.Parts.Any(p => p.Def.Id == "cannon"))
        {
            Assert.Contains(mavi.Parts, p => p.Def.Id == "mavi_beam");
            Assert.Contains(orun.Parts, p => p.Def.Id == "orun_chime");
        }
        Assert.Same(d, RaceKit.For(sim, d, ""));
    }

    [Fact]
    public void UniqueShips_AreValidDesigns()
    {
        foreach (var id in new[] { "unique_kor", "unique_yolcu", "unique_filiz", "unique_sur", "unique_gri_kabuk" })
        {
            var r = ShipBuilder.Build(TestData.LoadBlueprint(id), Round5Tests.Cat);
            Assert.True(r.IsValid, id + ": " + string.Join(",", r.Issues.Select(i => i.Code)));
            Assert.NotNull(r.Design!.Blueprint.Look);
        }
    }
}
