using System.Numerics;
using System.Text.Json;
using Uzay.Sim.AI;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

/// <summary>17-18. tur: yalpa/servo, doktrin, dron kipi, onarım kalkanı, seçkin takviyesi, devriye ölçeği, haritalama, armada.</summary>
public class Round17Tests
{
    private static Simulation Sim()
    {
        var sim = Round5Tests.NewSim();
        sim.PiratesEnabled = false;
        sim.Mech.FrontBand = 0;
        return sim;
    }

    private static void AllTechs(Simulation sim) { foreach (var t in Research.Techs) sim.Mech.Techs.Add(t.Id); }

    [Fact]
    public void Gimbal_And_Servos_OnlyForPlayerSide()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        var foe = sim.Spawn(Round5Tests.D("patrol_corvette"), p.Position + new Vector2(300, 0), 0, 1, AiKind.Pirate);
        Assert.Equal(12f, Round17.Gimbal(sim, p, 12f));
        Assert.Equal(1f, Round17.TurnRate(sim, p));
        sim.Mech.Techs.Add("t_gimbal"); sim.Mech.Techs.Add("t_servos");
        Assert.Equal(Round17.GimbalTech, Round17.Gimbal(sim, p, 12f));
        Assert.Equal(Round17.ServoFactor, Round17.TurnRate(sim, p));
        Assert.Equal(12f, Round17.Gimbal(sim, foe, 12f));
        Assert.Equal(1f, Round17.TurnRate(sim, foe));
        Assert.Contains(Research.Techs, t => t.Id == "t_gimbal" && t.Era == 2);
    }

    [Fact]
    public void Doctrine_NeedsDock_AndScalesBonuses()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        var st = sim.Stations[0];
        p.Position = st.Position; p.Velocity = Vector2.Zero;
        if (sim.DockedStation(p) is null) return; // limana yanaşamayan başlangıç (olmamalı)
        Assert.Equal(TradeResult.Ok, Round17.SetDoctrine(sim, 2));
        Abilities.ApplyAll(sim);
        Assert.True(p.ShieldBonus > 1.1f);
        sim.Mech.Doctrine = 3;
        p.DamageBonus = 1f; p.ShieldBonus = 1f;
        Abilities.ApplyAll(sim);
        Assert.True(p.EvadeBonus > 0.05f);
        p.Position += new Vector2(5000, 0);
        Assert.Equal(TradeResult.NotDocked, Round17.SetDoctrine(sim, 1));
        Assert.Equal(TradeResult.NoMarket, Round17.SetDoctrine(sim, 9));
    }

    [Fact]
    public void DroneMode_FavorsSizeClass()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        var drone = sim.Spawn(Round5Tests.D("drone_fighter"), p.Position, 0, 0, AiKind.Drone);
        var small = sim.Spawn(Round5Tests.D("interceptor"), p.Position + new Vector2(300, 0), 0, 1, AiKind.Pirate);
        var big = sim.Spawn(Round5Tests.D("battleship"), p.Position + new Vector2(-400, 0), 0, 1, AiKind.Pirate);
        Assert.True(big.Design.Hull.SizeClass >= 2);
        Assert.True(small.Design.Hull.SizeClass < 2);
        var proj = new Projectile { Faction = 0, OwnerId = drone.Id };
        Assert.Equal(Round17.FighterSmall, Round17.DroneFactor(sim, proj, small));
        Assert.Equal(1f, Round17.DroneFactor(sim, proj, big));
        sim.Mech.DroneBomber = true;
        Assert.Equal(Round17.BomberBig, Round17.DroneFactor(sim, proj, big));
        Assert.Equal(Round17.BomberSmall, Round17.DroneFactor(sim, proj, small));
        var notDrone = new Projectile { Faction = 0, OwnerId = p.Id };
        Assert.Equal(1f, Round17.DroneFactor(sim, notDrone, big));
    }

    [Fact]
    public void RepairBeam_RestoresShields()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        var w = sim.Spawn(Round5Tests.D("patrol_corvette"), p.Position + new Vector2(10, 0), 0, 0, AiKind.Wingman);
        Assert.True(w.ShieldMax > 0);
        w.Shield = 0;
        Round17.BeamShield(w, 10f, 1f);
        Assert.Equal(MathF.Min(w.ShieldMax, 10f), w.Shield);
        Round17.BeamShield(w, 1e6f, 1f);
        Assert.Equal(w.ShieldMax, w.Shield);
    }

    [Fact]
    public void Elite_CallsReinforcementsOnce()
    {
        var sim = Sim();
        sim.PiratesEnabled = true;
        var p = sim.PlayerShip!;
        var e = sim.SpawnPirateAt(p.Position + new Vector2(400, 0), 0)!;
        e.Elite = true;
        e.HullHp = e.HullMax * 0.4f;
        int before = sim.Ships.Count(s => s.Faction == 1);
        Round17.Step(sim, 1.1f);
        int after = sim.Ships.Count(s => s.Faction == 1);
        Assert.True(after > before);
        Assert.True(e.Called);
        Round17.Step(sim, 1.1f);
        Assert.Equal(after, sim.Ships.Count(s => s.Faction == 1));
    }

    [Fact]
    public void Patrols_ScaleWithEra()
    {
        var sim = Sim();
        AllTechs(sim);
        var patrol = sim.Spawn(Round5Tests.D("patrol_corvette"), sim.PlayerShip!.Position + new Vector2(200, 0), 0, 0, AiKind.Patrol);
        Round13.Scale(sim, patrol);
        Assert.True(patrol.Toughness > 1.3f);
        Assert.True(patrol.Threat > 1.3f);
        Assert.False(patrol.Elite);
    }

    [Fact]
    public void Mapping_MilestonesAndStarTypes()
    {
        var sim = Sim();
        float before = Research.Earned(sim);
        float cr = sim.Credits;
        foreach (var s in sim.Galaxy.Systems.Take((int)MathF.Ceiling(sim.Galaxy.Systems.Count * 0.5f))) s.Scanned = true;
        Round17.Step(sim, 1.1f);
        Assert.Equal(2, sim.Mech.MapMilestone);
        Assert.True(sim.Credits > cr);
        Assert.True(Research.Earned(sim) >= before + 15 + 25 + Round17.StarTypeResearch);
        int types = sim.Mech.StarTypes.Count;
        Assert.True(types >= 1);
        Round17.Step(sim, 1.1f);
        Assert.Equal(2, sim.Mech.MapMilestone);
        Assert.Equal(types, sim.Mech.StarTypes.Count);
    }

    [Fact]
    public void Armada_WarnsThenRaidsIfIgnored()
    {
        var sim = Sim();
        sim.PiratesEnabled = true;
        Round17.MaybeArmada(sim);
        Assert.Null(sim.Mech.Armada); // çağ 1
        AllTechs(sim);
        Round17.MaybeArmada(sim);
        var a = sim.Mech.Armada;
        Assert.NotNull(a);
        Assert.NotEqual(sim.CurrentSystem.Id, a!.System);
        Assert.StartsWith("warn|", sim.Mech.LastArmada);
        var sys = sim.Galaxy[a.System];
        float stock = sys.Stations.Sum(s => s.Market.Sum(m => m.Stock));
        sim.Mech.Armada = a with { Timer = 0.5f };
        Round17.Step(sim, 1f);
        Assert.Null(sim.Mech.Armada);
        Assert.StartsWith("raided|", sim.Mech.LastArmada);
        Assert.True(sys.Stations.Sum(s => s.Market.Sum(m => m.Stock)) < stock || stock == 0);
        Round17.MaybeArmada(sim);
        Assert.Null(sim.Mech.Armada); // bu çağda bir kez
    }

    [Fact]
    public void Armada_BattleAndReward()
    {
        var sim = Sim();
        sim.PiratesEnabled = true;
        AllTechs(sim);
        sim.Mech.Armada = new ArmadaState(sim.CurrentSystem.Id, 300, 3);
        Round17.OnEnter(sim);
        var a = sim.Mech.Armada!;
        Assert.True(a.Engaged);
        Assert.NotEmpty(a.Ships!);
        Assert.True(sim.FindShip(a.Ships![0])!.Elite);
        float cr = sim.Credits;
        // 14.12: armada dalgalarla gelir (BigBattle); her dalgayı yok et, sonraki dalgayı beklet
        for (int i = 0; i < 20 && sim.Mech.ArmadasWon == 0 && sim.Mech.Armada is { Ships: { } ids }; i++)
        {
            foreach (var id in ids) sim.FindShip(id)!.Destroyed = true;
            Round17.Step(sim, BigBattle.WaveTime + 1);
        }
        Assert.Equal(1, sim.Mech.ArmadasWon); // kazanıldı (büyük adım sonrası yeni armada uyarısı başlayabilir)
        Assert.True(sim.Credits > cr);
        Assert.Equal(1, sim.Mech.ArmadasWon);
    }

    [Fact]
    public void Save_RoundTripsRound17State()
    {
        var m = new MechState { Doctrine = 2, DroneBomber = true, MapMilestone = 3, ArmadaEra = 4, ArmadasWon = 1, Armada = new ArmadaState(5, 120, 4) };
        m.StarTypes.Add("red");
        var back = JsonSerializer.Deserialize<MechState>(JsonSerializer.Serialize(m))!;
        Assert.Equal(2, back.Doctrine);
        Assert.True(back.DroneBomber);
        Assert.Equal(3, back.MapMilestone);
        Assert.Contains("red", back.StarTypes);
        Assert.Equal(5, back.Armada!.System);
        Assert.Equal(120, back.Armada.Timer);
        var old = JsonSerializer.Deserialize<MechState>("{\"PowerMode\":1}")!;
        Assert.Equal(0, old.Doctrine);
        Assert.Null(old.Armada);
        Assert.Empty(old.StarTypes);
    }
}
