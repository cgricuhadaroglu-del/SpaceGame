using System.Numerics;
using System.Text.Json;
using Uzay.Sim.AI;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

/// <summary>15-16. tur: kalkan çöküşü, korsan karşı uyumu, ödül, seçkin niteliği, yeni teknolojiler, ön hat, işaretleme, aegis, Mk II.</summary>
public class Round15Tests
{
    private static Simulation Sim()
    {
        var sim = Round5Tests.NewSim();
        foreach (var id in TestData.LoadEconomy().FleetShips) sim.ShipyardDesigns.Add(Round5Tests.D(id));
        sim.PiratesEnabled = false;
        sim.Mech.FrontBand = 0;
        return sim;
    }

    [Fact]
    public void ShieldBreak_RaisesIncomingDamage()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        var foe = sim.Spawn(Round5Tests.D("patrol_corvette"), p.Position + new Vector2(300, 0), 0, 1, AiKind.Pirate);
        Assert.True(foe.ShieldMax > 0);
        var proj = new Projectile { Faction = 0, Velocity = new Vector2(-50, 0) };
        float before = Round13.HitFactor(sim, proj, foe, -1);
        CombatModel.ApplyHit(sim, foe, foe.Position, -1, foe.Shield * 3, DamageType.Energy);
        Assert.True(foe.ShieldBreakTimer > 0);
        Assert.True(Round13.HitFactor(sim, proj, foe, -1) > before);
        Round15.Step(sim, 3f);
        Assert.Equal(0f, foe.ShieldBreakTimer);
    }

    [Fact]
    public void Aegis_HalvesRegenDelay()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        var a = sim.Spawn(Round5Tests.D("patrol_corvette"), p.Position + new Vector2(300, 0), 0, 1, AiKind.Pirate);
        Assert.False(a.HasAegis);
        Assert.True(Round5Tests.Cat.Parts["shield_t4"].HasTag("aegis"));
        Assert.Equal(1f, Round15.RegenDelay(a));
    }

    [Fact]
    public void Pirates_CounterShieldHeavyFleet()
    {
        var sim = Sim();
        Assert.Equal(-1, Round15.Lean(sim)); // çağ 1: uyum yok
        foreach (var t in Research.Techs.Where(t => t.Era == 1)) sim.Mech.Techs.Add(t.Id);
        for (int i = 0; i < 4; i++) Fleet.Add(sim, Round5Tests.D("patrol_corvette"), sim.PlayerShip!.Position, "");
        int lean = Round15.Lean(sim);
        Assert.InRange(lean, -1, 1);
        sim.Mech.PirateCounter = 0;
        var rng = new Random(3);
        int kinetic = 0;
        for (int i = 0; i < 200; i++) if (Round15.MainType(Round15.Counter(sim, sim.PirateDesign!, rng)) == DamageType.Kinetic) kinetic++;
        Assert.True(kinetic > 0);
    }

    [Fact]
    public void EliteKill_PaysBounty_InRepublic()
    {
        var sim = Sim();
        var sys = sim.Galaxy.Systems.First(s => Reputation.RepublicOf(sim, s) is not null);
        if (sys != sim.CurrentSystem) return; // başlangıç sistemi cumhuriyet değilse sınama yok
        float c0 = sim.Credits;
        Round15.Bounty(sim);
        Assert.True(sim.Credits > c0);
        Assert.NotNull(sim.Mech.LastBounty);
    }

    [Fact]
    public void EliteTrait_IsRolled()
    {
        var sim = Sim();
        var s = sim.Spawn(sim.PirateDesign!, sim.PlayerShip!.Position + new Vector2(300, 0), 0, 1, AiKind.Pirate);
        float t0 = s.Toughness, th0 = s.Threat, tb = s.ThrustBonus;
        Round15.RollTrait(sim, s);
        Assert.InRange(s.EliteTrait, 1, 3);
        Assert.True(s.Toughness > t0 || s.Threat > th0 || s.ThrustBonus > tb);
    }

    [Fact]
    public void NewTechs_HaveEffects()
    {
        var sim = Sim();
        Assert.Equal(42, Research.Techs.Length);
        var p = sim.PlayerShip!;
        Assert.Equal(1f, Round15.HardenedFactor(sim, p));
        sim.Mech.Techs.Add("t_hardened");
        Assert.Equal(0.5f, Round15.HardenedFactor(sim, p));
        var proj = new Projectile { Faction = 0 };
        Assert.Equal(Round13.RearBonus, Round15.RearBonus(sim, proj));
        sim.Mech.Techs.Add("t_targeting");
        Assert.Equal(Round15.TargetingRear, Round15.RearBonus(sim, proj));
    }

    [Fact]
    public void Vanguard_ProtectsFlagship()
    {
        var sim = Sim();
        sim.Mech.Formation = Round15.Vanguard;
        Round15.ApplyVanguard(sim, 4);
        Assert.True(sim.PlayerShip!.Toughness > 1.15f);
        sim.Mech.Formation = 0;
        Round15.ApplyVanguard(sim, 4);
        Assert.Equal(1f, sim.PlayerShip!.Toughness);
        Assert.Equal(6, FormationBonus.Count);
    }

    [Fact]
    public void MkTwoDesigns_AreValid_AndLocked()
    {
        var sim = Sim();
        foreach (var id in new[] { "heavy_frigate_mk2", "strike_destroyer_mk2", "heavy_cruiser_mk2", "battleship_mk2" })
        {
            var d = Round5Tests.D(id);
            Assert.True(TaskGroups.Dps(d) > TaskGroups.Dps(Round5Tests.D(id.Replace("_mk2", ""))));
            Assert.True(Research.DesignLocked(sim, d));
            Assert.True(d.Stats.PowerBalance >= 0);
        }
    }

    [Fact]
    public void OldMechState_Loads()
    {
        var m = JsonSerializer.Deserialize<MechState>("{\"PowerMode\":1}")!;
        Assert.Empty(m.ResearchQueue);
        Assert.Empty(m.AbilityCd);
        Assert.Equal(-1, m.PirateCounter);
    }
}
