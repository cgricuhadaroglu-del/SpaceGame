using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Combat;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

/// <summary>13-14. tur: yükseltme, araştırma sırası, ilham, tersine mühendislik, korsan ölçeği, seçkinler, yetenekler, silah etkileri, yeni benzersizler.</summary>
public class Round13Tests
{
    private static Simulation Sim()
    {
        var sim = Round5Tests.NewSim();
        foreach (var id in TestData.LoadEconomy().FleetShips) sim.ShipyardDesigns.Add(Round5Tests.D(id));
        sim.PiratesEnabled = false;
        sim.Mech.FrontBand = 0;
        return sim;
    }

    private static void ReachEra(Simulation sim, int era)
    {
        foreach (var t in Research.Techs.Where(t => t.Era < era)) sim.Mech.Techs.Add(t.Id);
    }

    [Fact]
    public void Upgrade_FollowsChain_AndRespectsLocks()
    {
        var sim = Sim();
        var cat = Round5Tests.Cat;
        Assert.Null(Upgrades.Next(sim, cat, cat.Parts["laser"]));
        sim.Mech.Techs.Add("t_optics");
        Assert.Equal("laser_t2", Upgrades.Next(sim, cat, cat.Parts["laser"])!.Id);
        sim.Mech.Techs.Add("t_beams");
        Assert.Equal("laser_t3", Upgrades.Next(sim, cat, cat.Parts["laser"])!.Id);
        // her zincir aynı ayak izinde kalır
        foreach (var chain in Upgrades.Chains)
            foreach (var id in chain.Skip(1))
            {
                var a = cat.Parts[chain[0]]; var b = cat.Parts[id];
                Assert.Equal((a.Width, a.Height, a.Category), (b.Width, b.Height, b.Category));
            }
    }

    [Fact]
    public void UpgradePlan_BuildsValidDesign()
    {
        var sim = Sim();
        sim.Mech.ResearchAll = true;
        var d = Round5Tests.D("heavy_frigate");
        var plan = Upgrades.For(sim, Round5Tests.Cat, d);
        Assert.NotNull(plan);
        Assert.True(plan!.Swaps > 0 && plan.Cost > 0);
        var built = ShipBuilder.Build(plan.Blueprint, Round5Tests.Cat);
        Assert.True(built.IsValid); // güç güvenli (görev 330)
        Assert.True(plan.PowerAfter >= 0);
        Assert.Equal(Upgrades.For(sim, Round5Tests.Cat, d)!.Blueprint.Id, plan.Blueprint.Id); // belirlenimci kimlik
        Assert.True(TaskGroups.Dps(built.Design!) > TaskGroups.Dps(d));
    }

    [Fact]
    public void ResearchQueue_LearnsWhenPointsArrive()
    {
        var sim = Sim();
        ResearchQueue.Toggle(sim, "t_sensors");
        ResearchQueue.Step(sim);
        Assert.False(Research.Has(sim, "t_sensors"));
        sim.Mech.ResearchExtra = 50;
        ResearchQueue.Step(sim);
        Assert.True(Research.Has(sim, "t_sensors"));
        Assert.Equal("t_sensors", sim.Mech.LastTech);
        Assert.Empty(sim.Mech.ResearchQueue);
    }

    [Fact]
    public void Eureka_And_Reverse_Discount()
    {
        var sim = Sim();
        var flak = Research.Techs.First(t => t.Id == "t_flak");
        Assert.Equal(flak.Cost, ResearchQueue.Cost(sim, flak));
        sim.Inventory["flak_cannon"] = 1;
        Assert.Contains("flak_cannon", ResearchQueue.Reversible(sim));
        Assert.Equal(TradeResult.Ok, ResearchQueue.Reverse(sim, "flak_cannon"));
        Assert.False(sim.Inventory.ContainsKey("flak_cannon"));
        Assert.True(ResearchQueue.Cost(sim, flak) < flak.Cost);
        ResearchQueue.Eureka(sim);
        Assert.Single(sim.Mech.Eureka);
        Assert.NotNull(sim.Mech.LastEureka);
    }

    [Fact]
    public void Pirates_ScaleWithEra_AndElitesExist()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        var weak = sim.Spawn(sim.PirateDesign!, p.Position + new Vector2(300, 0), 0, 1, AiKind.Pirate);
        Round13.Scale(sim, weak);
        Assert.True(weak.Threat >= 1f);
        ReachEra(sim, 4);
        Assert.Equal(3, Round13.ThreatLevel(sim));
        var strong = sim.Spawn(sim.PirateDesign!, p.Position + new Vector2(320, 0), 0, 1, AiKind.Pirate);
        Round13.Scale(sim, strong);
        Assert.True(strong.Toughness > 1.3f && strong.Threat > 1.2f);
        // seçkin ganimeti: kademe parçası envantere
        strong.Elite = true;
        Round13.OnKill(sim, strong);
        Assert.NotNull(sim.Mech.LastEliteLoot);
        Assert.True(sim.Inventory.GetValueOrDefault(sim.Mech.LastEliteLoot!) > 0);
        Assert.True(sim.Mech.ResearchExtra > 0);
    }

    [Fact]
    public void Abilities_NeedTech_AndCooldown()
    {
        var sim = Sim();
        Assert.Equal(TradeResult.NeedsResearch, Abilities.Use(sim, "evasive"));
        sim.Mech.Techs.Add("t_command");
        Assert.Equal(TradeResult.Ok, Abilities.Use(sim, "evasive"));
        Abilities.Apply(sim);
        Assert.Equal(Abilities.EvadeBonus, sim.PlayerShip!.EvadeBonus);
        Assert.Equal(TradeResult.Busy, Abilities.Use(sim, "evasive"));
        Abilities.Step(sim, 10);
        Abilities.Apply(sim);
        Assert.Equal(0f, sim.PlayerShip!.EvadeBonus);
        Assert.True(Abilities.CooldownOf(sim, "evasive") > 0);
    }

    [Fact]
    public void WeaponEffects_RearHit_Plasma_Nova()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        var foe = sim.Spawn(sim.PirateDesign!, p.Position + new Vector2(300, 0), 0, 1, AiKind.Pirate);
        foe.Angle = 0;
        var fromBehind = new Projectile { Faction = 0, Velocity = new Vector2(50, 0), Plasma = true };
        var fromFront = new Projectile { Faction = 0, Velocity = new Vector2(-50, 0) };
        Assert.True(Round13.HitFactor(sim, fromBehind, foe, -1) > Round13.HitFactor(sim, fromFront, foe, -1));
        Round13.AfterHit(sim, fromBehind, foe, foe.Position, 20);
        Assert.True(foe.BurnTimer > 0 && foe.BurnDps > 0 && foe.Suppression > 0);
        var other = sim.Spawn(sim.PirateDesign!, foe.Position + new Vector2(10, 0), 0, 1, AiKind.Pirate);
        float hp0 = other.HullHp + other.Shield;
        Round13.AfterHit(sim, new Projectile { Faction = 0, Velocity = new Vector2(-50, 0), Nova = true, OwnerId = p.Id }, foe, foe.Position, 40);
        Assert.True(other.HullHp + other.Shield < hp0);
        Assert.True(Round13.CooldownFactor(foe) > 1f);
    }

    [Fact]
    public void NewUniques_AddedToOldSaves_WithoutMovingOld()
    {
        var sim = Sim();
        Assert.Equal(30, Uniques.Defs.Length);
        Uniques.Ensure(sim);
        int n = sim.Mech.Uniques.Count;
        Assert.True(n >= 10);
        var first = sim.Mech.Uniques.Take(10).ToList();
        sim.Mech.Uniques.RemoveRange(10, n - 10); // eski kayıt
        Uniques.Ensure(sim);
        Assert.Equal(n, sim.Mech.Uniques.Count);
        Assert.Equal(first, sim.Mech.Uniques.Take(10).ToList());
        Assert.Equal(sim.Mech.Uniques.Count, sim.Mech.Uniques.Select(u => u.System).Distinct().Count());
        foreach (var d in Uniques.Defs.Where(d => d.Part is not null))
            Assert.True(Round5Tests.Cat.Parts[d.Part!].Unique);
    }

    [Fact]
    public void Career_ShowsNewCounters()
    {
        var sim = Sim();
        var keys = Career.Lines(sim).Select(l => l.Key).ToList();
        Assert.Contains("CAREER_TECHS", keys);
        Assert.Contains("CAREER_UNIQUES", keys);
        Assert.Contains("CAREER_ELITES", keys);
    }

    [Fact]
    public void HighTiers_OutDamageLowTiers()
    {
        var cat = Round5Tests.Cat;
        float Dps(string id) { var d = cat.Parts[id]; return d.Damage * d.FireRate * Math.Max(1, d.Pellets); }
        Assert.True(Dps("plasma_t4") > Dps("cannon_t3"));
        Assert.True(Dps("void_lance") > Dps("plasma_t4"));
        Assert.True(Dps("turret_nova") > Dps("turret_plasma") && Dps("turret_plasma") > Dps("turret_heavy"));
    }
}
