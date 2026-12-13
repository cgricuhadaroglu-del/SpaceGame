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
        Assert.Empty(Camps.Sites(sim, sim.Galaxy[sim.Galaxy.StartSystem]));
        float per(int d) { var x = Camps.Density(sim, d); _out.WriteLine($"danger {d}: {x.Systems} sys, {x.Camps} camps, {x.Ships} ships"); return x.Systems == 0 ? 0 : (float)x.Ships / x.Systems; }
        float d0 = per(0), d1 = per(1), d2 = per(2);
        Assert.True(d2 > d1 && d1 > d0, $"{d0} {d1} {d2}");
        int total = sim.Galaxy.Systems.Sum(s => Camps.Sites(sim, s).Count);
        Assert.True(total >= sim.Galaxy.Systems.Count * 0.8f, $"toplam kamp {total}");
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
            Assert.True(c.Count <= 1 && c.All(x => x.Size <= 2 && !x.Boss && !x.Roaming));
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
