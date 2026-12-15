using System.Numerics;
using Uzay.Sim;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

/// <summary>v0.61: silah karakteri (dönen namlu, darbe, menzil hasarı, katman çarpanı), zırh malzemesi, motor toparlanması.</summary>
public class ArsenalTests
{
    private static readonly GameCatalog Cat = TestData.LoadCatalog();
    private static ShipDesign Design(string id) => ShipBuilder.Build(TestData.LoadBlueprint(id), Cat).Design!;
    private static Simulation NewSim() => new(TestData.LoadFlight(), TestData.LoadCombat());
    private static PartDef P(string id) => Cat.Parts[id];

    [Fact]
    public void Gatling_SpinsUp_AndDown()
    {
        var sim = NewSim();
        var s = sim.Spawn(Design("light_scout"), Vector2.Zero);
        var g = P("gatling");
        Assert.Equal(Arsenal.SpinFloor, Arsenal.SpinFactor(g, 0f), 3);
        for (int i = 0; i < 60; i++) Arsenal.StepSpin(s, 0, g, true, 1f / 60f);
        Assert.Equal(1f / g.SpinUp, s.Spin[0], 2);
        for (int i = 0; i < 600; i++) Arsenal.StepSpin(s, 0, g, true, 1f / 60f);
        Assert.Equal(1f, s.Spin[0], 3);
        Assert.Equal(1f, Arsenal.SpinFactor(g, s.Spin[0]), 3);
        for (int i = 0; i < 30; i++) Arsenal.StepSpin(s, 0, g, false, 1f / 60f);
        Assert.True(s.Spin[0] < 0.8f);
        Assert.Equal(1f, Arsenal.SpinFactor(P("cannon"), 0f)); // dönmeyen silah hep tam hız
    }

    [Fact]
    public void Burst_PausesAfterNShots_AndSustainedRateCountsThePause()
    {
        var sim = NewSim();
        var s = sim.Spawn(Design("light_scout"), Vector2.Zero);
        var d = P("pulse_laser");
        for (int k = 0; k < d.Burst - 1; k++) Assert.Equal(1f / d.FireRate, Arsenal.BaseCooldown(s, 0, d), 4);
        Assert.Equal(d.BurstPause, Arsenal.BaseCooldown(s, 0, d), 4);
        Assert.Equal(1f / d.FireRate, Arsenal.BaseCooldown(s, 0, d), 4); // yeni darbe
        Assert.True(d.SustainedRate < d.FireRate * 0.5f);
        Assert.Equal(P("cannon").FireRate, P("cannon").SustainedRate);
    }

    [Fact]
    public void RangeDamage_ShotgunFades_SniperGrows()
    {
        Projectile Shot(string id, float used) { var d = P(id); return new Projectile { Life0 = 1f, Life = 1f - used, RangeDamage = d.RangeDamage }; }
        Assert.Equal(1f, Arsenal.RangeFactor(Shot("scatter_cannon", 0f)), 3);
        Assert.Equal(P("scatter_cannon").RangeDamage, Arsenal.RangeFactor(Shot("scatter_cannon", 1f)), 3);
        Assert.True(Arsenal.RangeFactor(Shot("sniper_cannon", 1f)) > 1.4f);
        Assert.Equal(1f, Arsenal.RangeFactor(Shot("cannon", 0.7f)), 3);
    }

    [Fact]
    public void Jitter_IsDeterministic_AndBounded()
    {
        var g = P("gatling");
        float half = g.Jitter * MathF.PI / 180f / 2f;
        bool differs = false;
        for (int t = 0; t < 200; t++)
        {
            float a = Arsenal.JitterAngle(g, 3, 1, t);
            Assert.InRange(a, -half - 1e-4f, half + 1e-4f);
            Assert.Equal(a, Arsenal.JitterAngle(g, 3, 1, t));
            if (MathF.Abs(a - Arsenal.JitterAngle(g, 3, 1, t + 1)) > 1e-5f) differs = true;
        }
        Assert.True(differs);
        Assert.Equal(0f, Arsenal.JitterAngle(P("cannon"), 3, 1, 5));
    }

    [Fact]
    public void Disruptor_StripsShield_ThermalLance_MeltsArmor()
    {
        var sim = NewSim();
        var t = sim.Spawn(Design("heavy_hauler"), Vector2.Zero, 0, faction: 1);
        // kalkan: enerji 1,5 × bozucu 2 = 3
        CombatModel.ApplyHit(sim, t, Vector2.Zero, 0, 10, DamageType.Energy, "disruptor", P("disruptor"));
        Assert.Equal(60 - 30, t.Shield, 3);
        t.Shield = 0;
        int armor = t.Design.Parts.ToList().FindIndex(p => p.Def.Id == "armor_plate");
        // zırh: enerji 0,6 × ısıl mızrak 2,5 = 1,5
        CombatModel.ApplyHit(sim, t, Vector2.Zero, armor, 10, DamageType.Energy, "thermal_lance", P("thermal_lance"));
        Assert.Equal(40 - 15, t.PartHp[armor], 3);
        // bozucu zırhta zayıf: 0,6 × 0,5 = 0,3
        CombatModel.ApplyHit(sim, t, Vector2.Zero, armor, 10, DamageType.Energy, "disruptor", P("disruptor"));
        Assert.Equal(40 - 15 - 3, t.PartHp[armor], 3);
    }

    [Fact]
    public void ArmorMaterials_HaveDistinctProfiles()
    {
        var steel = P("armor_plate");
        Assert.True(P("armor_composite").Mass < steel.Mass * 0.65f);
        Assert.True(Arsenal.Resist(P("armor_ceramic"), DamageType.Energy) < 0.6f && Arsenal.Resist(P("armor_ceramic"), DamageType.Kinetic) > 1f);
        Assert.True(Arsenal.Resist(P("armor_dense"), DamageType.Kinetic) < 0.75f && P("armor_dense").Mass > steel.Mass * 1.5f);
        Assert.True(Arsenal.Resist(P("armor_crystal"), DamageType.Energy) < Arsenal.Resist(P("armor_ceramic"), DamageType.Energy));
        Assert.True(Arsenal.Resist(P("armor_reactive"), DamageType.Explosive) < 0.5f);
        Assert.True(P("armor_bio").HasTag("selfrepair"));
        foreach (var id in new[] { "armor_composite", "armor_ceramic", "armor_dense", "armor_crystal", "armor_bio", "armor_reactive", "armor_nanite" })
            Assert.NotEqual("steel", Arsenal.ArmorMaterial(P(id)));
        Assert.Equal("steel", Arsenal.ArmorMaterial(steel));
    }

    [Fact]
    public void EngineSpool_DelaysThrust_ButReachesFull()
    {
        var sim = NewSim();
        var a = sim.Spawn(Design("light_scout"), Vector2.Zero);
        var b = sim.Spawn(Design("light_scout"), new Vector2(0, 500));
        Assert.Equal(0f, a.SpoolTime);
        b.SpoolTime = 2f;
        a.Control.Thrust = 1; b.Control.Thrust = 1;
        for (int i = 0; i < 60; i++) { FlightModel.Step(a, sim.Flight, 1f / 60f); FlightModel.Step(b, sim.Flight, 1f / 60f); }
        Assert.True(b.Velocity.Length() < a.Velocity.Length() * 0.5f);
        Assert.Equal(0.5f, b.Throttle, 2);
        for (int i = 0; i < 120; i++) FlightModel.Step(b, sim.Flight, 1f / 60f);
        Assert.Equal(1f, b.Throttle, 3);
        Assert.True(Arsenal.SpoolTime(ShipBuilder.Build(TestData.LoadBlueprint("mavi_corvette"), Cat).Design!) > 0f); // iyon motorlu
    }

    [Fact]
    public void EngineTechs_AreDistinct()
    {
        Assert.Equal("chemical", Arsenal.EngineTech(P("engine_medium")));
        var seen = new HashSet<string>();
        foreach (var id in new[] { "engine_pulse", "engine_nuclear", "engine_ion_array", "engine_torch", "engine_grav", "engine_fusion", "engine_antimatter", "engine_plasma" })
            Assert.True(seen.Add(Arsenal.EngineTech(P(id))) || id == "engine_ion_array" && false, id);
        Assert.Equal("ion", Arsenal.EngineTech(P("engine_ion")));
        // çekim sürücüsü her yöne aynı itki
        Assert.Equal(P("engine_grav").Thrust, P("engine_grav").ManeuverThrust);
    }
}
