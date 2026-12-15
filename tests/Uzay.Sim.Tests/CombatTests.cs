using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;

namespace Uzay.Sim.Tests;

public class CombatTests
{
    private static readonly GameCatalog Cat = TestData.LoadCatalog();

    private static ShipDesign Design(string id) => ShipBuilder.Build(TestData.LoadBlueprint(id), Cat).Design!;

    private static Simulation NewSim() => new(TestData.LoadFlight(), TestData.LoadCombat());

    private static int PartIndex(Ship s, string partId) =>
        s.Design.Parts.Select((p, i) => (p, i)).First(t => t.p.Def.Id == partId).i;

    private static void Run(Simulation sim, double seconds)
    {
        int frames = (int)Math.Round(seconds * 60);
        for (int i = 0; i < frames; i++) sim.Update(SimClock.StepSeconds + 1e-9);
    }

    [Fact]
    public void Kinetic_IsHalvedByShield()
    {
        var sim = NewSim();
        var t = sim.Spawn(Design("heavy_hauler"), Vector2.Zero, 0, faction: 1);
        float hp0 = t.PartHp[0];
        CombatModel.ApplyHit(sim, t, Vector2.Zero, 0, 10, DamageType.Kinetic);
        Assert.Equal(60 - 5, t.Shield, 3);
        Assert.Equal(hp0, t.PartHp[0]);
    }

    [Fact]
    public void Energy_IsStrongVsShield()
    {
        var sim = NewSim();
        var t = sim.Spawn(Design("heavy_hauler"), Vector2.Zero, 0, faction: 1);
        CombatModel.ApplyHit(sim, t, Vector2.Zero, 0, 10, DamageType.Energy);
        Assert.Equal(60 - 15, t.Shield, 3);
    }

    [Fact]
    public void ShieldOverflow_ReachesPart()
    {
        var sim = NewSim();
        var t = sim.Spawn(Design("heavy_hauler"), Vector2.Zero, 0, faction: 1);
        t.Shield = 3;
        int cargo = PartIndex(t, "cargo_bay");
        float hp0 = t.PartHp[cargo];
        CombatModel.ApplyHit(sim, t, Vector2.Zero, cargo, 10, DamageType.Kinetic);
        // etkin 5, kalkan 3 emer, kalan (5-3)/0.5 = 4 ham hasar parçaya
        Assert.Equal(0, t.Shield, 3);
        Assert.Equal(hp0 - 4, t.PartHp[cargo], 3);
    }

    [Fact]
    public void Armor_ResistsEnergy()
    {
        var sim = NewSim();
        var t = sim.Spawn(Design("heavy_hauler"), Vector2.Zero, 0, faction: 1);
        t.Shield = 0;
        int armor = PartIndex(t, "armor_plate");
        CombatModel.ApplyHit(sim, t, Vector2.Zero, armor, 10, DamageType.Energy);
        Assert.Equal(40 - 6, t.PartHp[armor], 3);
        Assert.Equal(t.HullMax, t.HullHp); // gövdeye geçmedi
    }

    [Fact]
    public void LosingAnEngine_ReducesThrust()
    {
        var sim = NewSim();
        var s = sim.Spawn(Design("light_scout"), Vector2.Zero);
        float accel0 = s.Performance.ForwardAccel;
        int engine = PartIndex(s, "engine_small");
        CombatModel.ApplyHit(sim, s, Vector2.Zero, engine, s.PartHp[engine] * 1.05f, DamageType.Kinetic);
        Assert.False(s.IsPartAlive(engine));
        Assert.True(s.Performance.ForwardAccel < accel0 * 0.6f);
        Assert.Contains(sim.Events, e => e.Kind == CombatEventKind.PartDestroyed);
    }

    [Fact]
    public void LosingReactor_StopsWeapons()
    {
        var sim = NewSim();
        var s = sim.Spawn(Design("light_scout"), Vector2.Zero);
        sim.Spawn(Design("heavy_hauler"), new Vector2(15, 0), 0, faction: 1);
        CombatModel.ApplyHit(sim, s, Vector2.Zero, PartIndex(s, "reactor_small"), s.PartHp[PartIndex(s, "reactor_small")] * 1.05f, DamageType.Kinetic);
        Assert.False(s.PowerOk);
        s.Control.Fire = true;
        Run(sim, 1);
        Assert.Empty(sim.Projectiles);
    }

    [Fact]
    public void HullDestroyed_RemovesShip()
    {
        var sim = NewSim();
        var s = sim.Spawn(Design("light_scout"), Vector2.Zero, 0, faction: 1);
        CombatModel.ApplyHit(sim, s, Vector2.Zero, -1, 10_000, DamageType.Kinetic);
        Assert.True(s.Destroyed);
        Run(sim, 0.1);
        Assert.DoesNotContain(s, sim.Ships);
    }

    [Fact]
    public void EmptyHullCorner_IsNotACell()
    {
        var d = Design("light_scout");
        // hull_scout (0,0) '.' hücresinin merkezi
        var local = d.CellToLocal(new Vector2(0.5f, 0.5f));
        Assert.False(d.TryHit(local, out _));
        Assert.True(d.TryHit(d.CellToLocal(new Vector2(3.5f, 2.5f)), out _));
    }

    [Fact]
    public void Firing_HitsEnemy_NotSelf()
    {
        var sim = NewSim();
        var me = sim.Spawn(Design("light_scout"), Vector2.Zero);
        var enemy = sim.Spawn(Design("heavy_hauler"), new Vector2(20, 0), 0, faction: 1);
        me.Control.Fire = true;
        Run(sim, 2);
        Assert.True(enemy.Shield < enemy.ShieldMax, "düşman kalkanı düşmeli");
        Assert.Equal(me.HullMax, me.HullHp);
        Assert.All(me.PartHp.Select((hp, i) => (hp, i)), t => Assert.Equal(me.Design.Parts[t.i].Def.Hp, t.hp));
    }

    [Fact]
    public void FireRate_IsRespected()
    {
        var sim = NewSim();
        var me = sim.Spawn(Design("light_scout"), Vector2.Zero);
        me.Control.Fire = true;
        int fired = 0;
        for (int i = 0; i < 60; i++)
        {
            sim.Update(SimClock.StepSeconds + 1e-9);
            fired += sim.Events.Count(e => e.Kind == CombatEventKind.Fired);
        }
        Assert.InRange(fired, 5, 6); // lazer 5 atış/sn
    }

    [Fact]
    public void AutoTarget_PicksNearest_ManualOverrides()
    {
        var sim = NewSim();
        var me = sim.Spawn(Design("light_scout"), Vector2.Zero);
        var far = sim.Spawn(Design("light_scout"), new Vector2(30, 0), 0, faction: 1);
        var near = sim.Spawn(Design("light_scout"), new Vector2(0, 15), 0, faction: 1);
        Run(sim, 0.05);
        Assert.Equal(near.Id, me.CurrentTargetId);
        me.Control.TargetId = far.Id;
        Run(sim, 0.05);
        Assert.Equal(far.Id, me.CurrentTargetId);
    }

    [Fact]
    public void Pirate_AttacksIdlePlayer()
    {
        var sim = NewSim();
        var player = sim.Spawn(Design("heavy_hauler"), Vector2.Zero);
        sim.Spawn(Design("light_scout"), new Vector2(50, 20), MathF.PI, faction: 1, ai: AiKind.Pirate);
        Run(sim, 20);
        Assert.True(player.Shield < player.ShieldMax || player.HullHp < player.HullMax);
    }

    [Fact]
    public void Battle_IsDeterministic()
    {
        (float, float) Fight()
        {
            var sim = NewSim();
            var a = sim.Spawn(Design("heavy_hauler"), Vector2.Zero, 0, faction: 1, ai: AiKind.Pirate);
            var b = sim.Spawn(Design("light_scout"), new Vector2(40, 10), 2, faction: 2, ai: AiKind.Pirate);
            for (int i = 0; i < 900; i++) sim.Update(1.0 / 50);
            return (a.HullHp + a.Shield + a.PartHp.Sum(), b.HullHp + b.Shield + b.PartHp.Sum());
        }
        Assert.Equal(Fight(), Fight());
    }
}
