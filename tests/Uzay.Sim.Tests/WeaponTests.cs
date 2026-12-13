using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Xunit;

namespace Uzay.Sim.Tests;

public class WeaponTests
{
    private static readonly GameCatalog Cat = TestData.LoadCatalog();

    /// <summary>Hafif kaşifin lazerini verilen silahla değiştir.</summary>
    private static ShipDesign Armed(string weapon)
    {
        var bp = TestData.LoadBlueprint("light_scout");
        bp = bp with { Id = "t_" + weapon, Parts = bp.Parts.Select(p => p.Part == "laser" ? p with { Part = weapon } : p).ToList() };
        var r = ShipBuilder.Build(bp, Cat);
        Assert.True(r.Design is not null, string.Join(", ", r.Issues));
        return r.Design!;
    }

    private static Simulation Sim()
    {
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim.SetupWorld(TestData.LoadEconomy());
        sim.PiratesEnabled = false; sim.TrafficEnabled = false; sim.EventsEnabled = false;
        return sim;
    }

    [Fact]
    public void NewParts_LoadWithStats()
    {
        Assert.Equal(DamageType.Explosive, Cat.Parts["missile_rack"].DamageType);
        Assert.True(Cat.Parts["missile_rack"].Homing > 0);
        Assert.True(Cat.Parts["flak_cannon"].Pellets > 1);
        Assert.True(Cat.Parts["armor_reactive"].ExplosiveResist < 1);
        var cs = TestData.LoadCombat();
        Assert.True(cs.Multiplier(DamageType.Explosive, DamageLayer.Shield) < 1);
        Assert.True(cs.Multiplier(DamageType.Explosive, DamageLayer.Armor) > 1);
    }

    [Fact]
    public void Flak_FiresPelletsInACone_UsingOneRound()
    {
        var sim = Sim();
        var s = sim.Spawn(Armed("flak_cannon"), new Vector2(0, -400));
        s.Control.Fire = true;
        s.Control.AimPoint = new Vector2(100, -400);
        int ammo = s.Ammo;
        sim.Update(1.0 / 60);
        var shots = sim.Projectiles.Where(p => p.OwnerId == s.Id).ToList();
        Assert.Equal(Cat.Parts["flak_cannon"].Pellets, shots.Count);
        Assert.Equal(ammo - 1, s.Ammo);
        var angles = shots.Select(p => MathF.Atan2(p.Velocity.Y, p.Velocity.X)).ToList();
        Assert.True(angles.Max() - angles.Min() > 0.2f);
    }

    [Fact]
    public void Missile_SteersOntoAMovingTarget()
    {
        var sim = Sim();
        var shooter = sim.Spawn(Armed("missile_rack"), new Vector2(0, -400));
        var target = sim.Spawn(Armed("laser"), new Vector2(50, -400), 0, 1, AiKind.None);
        target.Shield = 0; target.ShieldMax.ToString();
        shooter.Control.TargetId = target.Id;
        shooter.LockId = target.Id; shooter.LockProgress = 1f; // kilit hazır (tur 32)
        shooter.Control.Fire = true;
        sim.Update(1.0 / 60);
        shooter.Control.Fire = false;
        Assert.Single(sim.Projectiles);
        // hedef yana kayar; güdümsüz mermi ıskalardı
        float hull0 = target.HullHp + target.PartHp.Sum();
        for (int i = 0; i < 240 && sim.Projectiles.Count > 0; i++)
        {
            target.Teleport(target.Position + new Vector2(0, 0.12f), target.Angle);
            sim.Update(1.0 / 60);
        }
        Assert.Empty(sim.Projectiles);
        Assert.True(target.HullHp + target.PartHp.Sum() < hull0, "füze isabet etmedi");
    }

    [Fact]
    public void ReactiveArmor_TakesLessExplosiveDamage()
    {
        var sim = Sim();
        var bp = TestData.LoadBlueprint("light_scout");
        var plain = sim.Spawn(ShipBuilder.Build(bp with { Id = "a", Parts = bp.Parts.Append(new PartPlacement("armor_plate", 3, 0.5f)).ToList() }, Cat).Design!, new Vector2(0, 0));
        var reactive = sim.Spawn(ShipBuilder.Build(bp with { Id = "b", Parts = bp.Parts.Append(new PartPlacement("armor_reactive", 3, 0.5f)).ToList() }, Cat).Design!, new Vector2(100, 0));
        int ia = plain.Design.Parts.ToList().FindIndex(p => p.Def.Id == "armor_plate");
        int ib = reactive.Design.Parts.ToList().FindIndex(p => p.Def.Id == "armor_reactive");
        Assert.True(ia >= 0 && ib >= 0);
        plain.Shield = 0; reactive.Shield = 0;
        float a0 = plain.PartHp[ia], b0 = reactive.PartHp[ib];
        CombatModel.ApplyHit(sim, plain, plain.Position, ia, 10, DamageType.Explosive);
        CombatModel.ApplyHit(sim, reactive, reactive.Position, ib, 10, DamageType.Explosive);
        Assert.True(b0 - reactive.PartHp[ib] < (a0 - plain.PartHp[ia]) * 0.5f);
    }
}
