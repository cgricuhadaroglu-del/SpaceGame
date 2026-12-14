using System.Numerics;
using System.Text.Json;
using Uzay.Sim.AI;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

/// <summary>19-20. tur: taret dengesi, dron kanadı, ikmal, çekici ışın, hızlı onarım, ivme, armada ikinci dalga ve armağan, işaretçi.</summary>
public class Round19Tests
{
    private static Simulation Sim()
    {
        var sim = Round5Tests.NewSim();
        sim.PiratesEnabled = false;
        sim.Mech.FrontBand = 0;
        return sim;
    }

    private static float Dps(string id) { var d = Round5Tests.Cat.Parts[id]; return d.Damage * d.FireRate * Math.Max(1, d.Pellets) / (d.Width * d.Height); }

    [Fact]
    public void Turrets_NotFarBehindFixedPerCell()
    {
        Assert.True(Dps("turret_t4") / Dps("plasma_t4") > 0.45f);
        Assert.True(Dps("turret_nova") / Dps("void_lance") > 0.45f);
        Assert.True(Dps("turret") / Dps("cannon_t2") > 0.4f);
    }

    [Fact]
    public void Techs_HangarAndRepairAndTractor()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        Assert.Equal(0, Round19.HangarBonus(sim, p, 2));
        Assert.Equal(1f, Round19.RepairFactor(sim, p));
        sim.Mech.Techs.Add("t_drone_wings"); sim.Mech.Techs.Add("t_rapid_repair");
        Assert.Equal(2, Round19.HangarBonus(sim, p, 2));
        Assert.Equal(Round19.RapidRepair, Round19.RepairFactor(sim, p));
        Assert.Equal(Salvage.PickupRange, Round19.PickupRange(p));
        Assert.True(Round5Tests.Cat.Parts["tractor_beam"].HasTag("tractor"));
        Assert.True(Research.PartLocked(Sim(), "tractor_beam"));
    }

    private static ShipDesign WithPart(string part)
    {
        var bp = new Blueprint { Id = "t", Hull = "hull_frigate" };
        var (parts, _) = DesignTools.Complete(bp, Round5Tests.Cat);
        var bp2 = bp with { Parts = parts };
        var hull = Round5Tests.Cat.Hulls["hull_frigate"];
        var spot = DesignTools.FindSpot(hull, parts.Select(x => { var d = Round5Tests.Cat.Parts[x.Part]; var (w, h) = PlacedPart.Footprint(d, x.Rot); return new PlacedPart(d, x.X, x.Y, x.Rot, w, h); }).ToList(), Round5Tests.Cat.Parts[part], 0, BuildSettings.Default);
        Assert.NotNull(spot);
        return ShipBuilder.Build(bp2 with { Parts = parts.Append(new PartPlacement(part, spot!.Value.X, spot.Value.Y, 0)).ToList() }, Round5Tests.Cat).Design!;
    }

    [Fact]
    public void SupplyBay_RefillsAllies()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        var sup = sim.Spawn(WithPart("supply_bay"), p.Position + new Vector2(10, 0), 0, 0, AiKind.Wingman);
        var gunner = sim.Spawn(Round5Tests.D("heavy_frigate"), p.Position + new Vector2(20, 0), 0, 0, AiKind.Wingman);
        Assert.True(gunner.AmmoMax > 0);
        gunner.Ammo = 0;
        Round19.Step(sim, Round19.SupplyTick + 0.1f);
        Assert.Equal(Round19.SupplyAmmo, gunner.Ammo);
        Assert.True(Round19.HasAlive(sup, "supply"));
    }

    [Fact]
    public void TractorBeam_ExtendsPickup()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        var t = sim.Spawn(WithPart("tractor_beam"), p.Position, 0, 0, AiKind.Wingman);
        Assert.Equal(Round19.TractorRange, Round19.PickupRange(t));
    }

    [Fact]
    public void Momentum_StacksAndDecays()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        sim.Battle = new BattleState();
        for (int i = 0; i < 7; i++)
        {
            var foe = sim.Spawn(Round5Tests.D("pirate_raider"), p.Position + new Vector2(300, 0), 0, 1, AiKind.Pirate);
            foe.LastHitBy = p.Id;
            Round19.OnKill(sim, foe);
        }
        Assert.Equal(Round19.MomentumMax, sim.Mech.Momentum);
        p.DamageBonus = 1f;
        Round19.Apply(sim);
        Assert.Equal(Round19.MomentumFactor(sim), p.DamageBonus, 3);
        Round19.Step(sim, Round19.MomentumDecay + 1);
        Assert.Equal(0, sim.Mech.Momentum);
    }

    [Fact]
    public void Armada_SecondWaveAndGift()
    {
        var sim = Sim();
        sim.PiratesEnabled = true;
        foreach (var t in Research.Techs) sim.Mech.Techs.Add(t.Id);
        sim.Mech.Armada = new ArmadaState(sim.CurrentSystem.Id, 300, 3);
        Round17.OnEnter(sim);
        var first = sim.Mech.Armada!.Ships!.ToList();
        // 14.12: ikinci dalga artık BigBattle dalgalarıyla gelir (Round19.ArmadaWave büyük savaşta devre dışı)
        foreach (var id in first) sim.FindShip(id)!.Destroyed = true;
        Round17.Step(sim, BigBattle.WaveTime + 1);
        var a = sim.Mech.Armada!;
        Assert.True(a.Ships!.Count > first.Count);
        Assert.StartsWith("wave2|", sim.Mech.LastArmada);
        int inv = sim.Inventory.Values.Sum();
        for (int i = 0; i < 20 && sim.Mech.ArmadasWon == 0 && sim.Mech.Armada is { Ships: { } ids }; i++)
        {
            foreach (var id in ids) sim.FindShip(id)!.Destroyed = true;
            Round17.Step(sim, BigBattle.WaveTime + 1);
        }
        Assert.Equal(1, sim.Mech.ArmadasWon);
        Assert.NotNull(sim.Mech.LastGift);
        Assert.True(sim.Inventory.Values.Sum() > inv);
    }

    [Fact]
    public void Beacon_NeedsScanAndCredits_RevealsNeighbors()
    {
        var sim = Sim();
        sim.CurrentSystem.Scanned = false;
        Assert.Equal(TradeResult.NeedsResearch, Round19.CanBeacon(sim));
        sim.CurrentSystem.Scanned = true;
        sim.Credits = 100;
        Assert.Equal(TradeResult.NotEnoughCredits, Round19.CanBeacon(sim));
        sim.Credits = 5000;
        foreach (var s in sim.Galaxy.Systems) s.Known = false;
        Assert.Equal(TradeResult.Ok, Round19.Beacon(sim));
        Assert.Equal(5000 - Round19.BeaconCost, sim.Credits);
        Assert.All(sim.Galaxy.Neighbors(sim.CurrentSystem.Id), n => Assert.True(sim.Galaxy[n].Known));
        Assert.Equal(TradeResult.Busy, Round19.CanBeacon(sim));
        Assert.Equal(1.5f, Round19.WarbandDelay(sim));
        float r = Research.Earned(sim);
        Round19.Step(sim, 60f);
        Assert.True(Research.Earned(sim) > r);
    }

    [Fact]
    public void Save_RoundTripsRound19State()
    {
        var m = new MechState { Armada = new ArmadaState(2, 10, 3, true, new List<int> { 4 }, true) };
        m.Beacons.Add(7);
        var back = JsonSerializer.Deserialize<MechState>(JsonSerializer.Serialize(m))!;
        Assert.Contains(7, back.Beacons);
        Assert.True(back.Armada!.Wave2);
        Assert.Empty(JsonSerializer.Deserialize<MechState>("{}")!.Beacons);
    }
}
