using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Combat;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

/// <summary>11. tur (görev 227-251): diziliş, koru emri, hedef önceliği, ECM, bombacı, sonda, tüccar, solucan deliği, savaş yardımcıları.</summary>
public class Round11Tests
{
    private static Simulation Sim()
    {
        var sim = Round5Tests.NewSim();
        foreach (var id in TestData.LoadEconomy().FleetShips) sim.ShipyardDesigns.Add(Round5Tests.D(id));
        sim.DroneDesign = Round5Tests.D("drone_fighter");
        sim.PiratesEnabled = false;
        sim.Mech.FrontBand = 0;
        return sim;
    }

    private static void Run(Simulation sim, float s) { for (int i = 0; i < (int)(s * 60); i++) sim.Update(1.0 / 60); }

    private static void Dock(Simulation sim)
    {
        var p = sim.PlayerShip!;
        var st = sim.Stations.First();
        p.Position = st.Position; p.Velocity = Vector2.Zero;
    }

    [Fact]
    public void NewFormations_HaveDistinctSpots_AndSpreadCutsSplash()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        for (int i = 0; i < 4; i++) Fleet.Add(sim, Round5Tests.D("patrol_corvette"), p.Position + new Vector2(-10 - i * 5, 0), "");
        var spots = new List<Vector2>();
        for (int f = 0; f < FormationBonus.Count; f++)
        {
            sim.Mech.Formation = f;
            spots.Add(FleetAi.FormationSpot(sim, p, 3));
        }
        Assert.Equal(spots.Count, spots.Distinct().Count());
        // kol: tüm yuvalar oyuncunun arkasında tek çizgide
        sim.Mech.Formation = 3;
        var a = FleetAi.FormationSpot(sim, p, 0) - p.Position;
        var b = FleetAi.FormationSpot(sim, p, 2) - p.Position;
        Assert.True(MathF.Abs(a.X * b.Y - a.Y * b.X) < 1e-2f);

        sim.Mech.Formation = 4;
        var w = Fleet.Members(sim).First();
        w.Position = FleetAi.FormationSpot(sim, p, w.FleetSlot);
        w.Velocity = Vector2.Zero;
        FormationBonus.Apply(sim);
        Assert.Equal(FormationBonus.SpreadSplash, w.SplashTaken);
        sim.Mech.Formation = 0;
        FormationBonus.Apply(sim);
        Assert.Equal(1f, w.SplashTaken);
    }

    [Fact]
    public void ProtectOrder_StaysNearWard_AndEngagesThreat()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        var carrier = Fleet.Add(sim, Round5Tests.D("fleet_carrier"), p.Position + new Vector2(0, 40), "");
        var guard = Fleet.Add(sim, Round5Tests.D("patrol_corvette"), p.Position + new Vector2(-60, 0), "");
        Assert.False(Protect.Set(sim, guard, guard));
        Assert.True(Protect.Set(sim, guard, carrier));
        Run(sim, 6f);
        Assert.True(Vector2.Distance(guard.Position, carrier.Position) < 60f);
        var foe = sim.Spawn(sim.PirateDesign!, carrier.Position + new Vector2(50, 0), MathF.PI, 1, AiKind.Pirate);
        foe.Control = default;
        sim.Update(1.0 / 60);
        Assert.Equal(foe.Id, guard.Control.TargetId);
    }

    [Fact]
    public void TargetPriority_Biggest_PicksLargerHull()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        var w = Fleet.Add(sim, Round5Tests.D("patrol_corvette"), p.Position + new Vector2(10, 0), "");
        w.Group = 1;
        TargetPriority.Cycle(sim, 1);
        Assert.Equal(1, TargetPriority.Of(sim, 1));
        var small = sim.Spawn(Round5Tests.D("pirate_raider"), w.Position + new Vector2(30, 0), 0, 1, AiKind.Pirate);
        var big = sim.Spawn(Round5Tests.D("pirate_brute"), w.Position + new Vector2(80, 0), 0, 1, AiKind.Pirate);
        small.Control = default; big.Control = default;
        FleetAi.Fight(w, small);
        TargetPriority.Apply(sim);
        Assert.Equal(big.Id, w.Control.TargetId);
        TargetPriority.Cycle(sim, 1); TargetPriority.Cycle(sim, 1);
        Assert.Equal(0, TargetPriority.Of(sim, 1));
    }

    [Fact]
    public void Ecm_AddsEvade_EvenForLargeShips()
    {
        var sim = Sim();
        var bs = sim.Spawn(Round5Tests.D("battleship"), new Vector2(500, 0));
        Assert.Equal(0f, Gunnery.EvadeChance(bs, 1));
        Assert.True(Round5Tests.Cat.Parts["ecm_suite"].HasTag("ecm"));
        var bp = TestData.LoadBlueprint("patrol_corvette");
        var r = ShipBuilder.Build(bp, Round5Tests.Cat);
        Assert.True(r.IsValid);
        var plain = sim.Spawn(r.Design!, new Vector2(600, 0));
        float e0 = Gunnery.EvadeChance(plain, 1);
        // ECM'li tasarım: bir zırhın yerine ecm koy
        var parts = bp.Parts.ToList();
        int idx = parts.FindIndex(x => x.Part.StartsWith("armor"));
        if (idx < 0) idx = parts.FindIndex(x => x.Part == "scanner");
        Assert.True(idx >= 0);
        parts[idx] = parts[idx] with { Part = "ecm_suite" };
        var r2 = ShipBuilder.Build(bp with { Parts = parts }, Round5Tests.Cat);
        Assert.NotNull(r2.Design);
        var jam = sim.Spawn(r2.Design!, new Vector2(700, 0));
        Assert.True(Gunnery.EvadeChance(jam, 1) >= e0 + Ecm.PerPart - 1e-4f);
    }

    [Fact]
    public void PirateBomber_IsValid_AndCarriesTorpedoes()
    {
        var r = ShipBuilder.Build(TestData.LoadBlueprint("pirate_bomber"), Round5Tests.Cat);
        Assert.True(r.IsValid, string.Join(", ", r.Issues.Select(i => i.Code)));
        Assert.Equal(2, r.Design!.Parts.Count(x => x.Def.HasTag("torpedo")));
        Assert.Contains("pirate_bomber", TestData.LoadEconomy().PirateVariants);
    }

    [Fact]
    public void Probe_RevealsAdjacentSystem()
    {
        var sim = Sim();
        sim.Credits = 5000;
        Assert.Equal(TradeResult.NotDocked, Probes.Buy(sim, sim.PlayerShip!));
        Dock(sim);
        Assert.Equal(TradeResult.Ok, Probes.Buy(sim, sim.PlayerShip!));
        Assert.Equal(1, sim.Mech.Probes);
        int target = sim.Galaxy.Neighbors(sim.CurrentSystem.Id).First(n => !sim.Galaxy[n].Visited);
        Assert.True(Probes.CanTarget(sim, target));
        Assert.True(Probes.Launch(sim, target));
        Assert.True(sim.Galaxy[target].Visited);
        Assert.Equal(0, sim.Mech.Probes);
        Assert.False(Probes.Launch(sim, target));
    }

    [Fact]
    public void Merchant_SellsRarePart_WhenNear()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        sim.Mech.Merchant = new Merchant(sim.CurrentSystem.Id, p.Position.X + 200, p.Position.Y, "ion_cannon", 0);
        Assert.Null(Merchants.Near(sim, p));
        p.Position += new Vector2(195, 0);
        Assert.NotNull(Merchants.Near(sim, p));
        sim.Credits = 100;
        Assert.Equal(TradeResult.NotEnoughCredits, Merchants.Buy(sim, p, 1000));
        sim.Credits = 5000;
        Assert.Equal(TradeResult.Ok, Merchants.Buy(sim, p, 1000));
        Assert.Equal(1, sim.Inventory["ion_cannon"]);
        Assert.Equal(5000 - 1600, sim.Credits);
    }

    [Fact]
    public void Wormhole_WarpsPlayerAndFleet()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        var w = Fleet.Add(sim, Round5Tests.D("patrol_corvette"), p.Position + new Vector2(10, 0), "");
        int from = sim.CurrentSystem.Id;
        var a = new Anomaly(from, p.Position.X, p.Position.Y, "wormhole", 100, false);
        sim.Mech.Anomalies.Add(a);
        Anomalies.Complete(sim, a);
        Assert.NotNull(sim.Mech.PendingWormhole);
        int to = sim.Mech.PendingWormhole!.Value;
        sim.Update(1.0 / 60);
        Assert.Equal(to, sim.CurrentSystem.Id);
        Assert.Contains(w, sim.Ships);
        Assert.Null(sim.Mech.PendingWormhole);
        Assert.Contains(sim.Mech.Journal, j => j.Contains("|wormhole|"));
        // seçim rastgele akışı bozmaz: yalnız gravity dönüşür
        Assert.Equal("ion_storm", Wormholes.Maybe("ion_storm", new Random(1)));
    }

    [Fact]
    public void AutoRetreat_TriggersOnceWhenFlagshipLow()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        var w = Fleet.Add(sim, Round5Tests.D("patrol_corvette"), p.Position + new Vector2(10, 0), "");
        var foe = sim.Spawn(sim.PirateDesign!, p.Position + new Vector2(40, 0), MathF.PI, 1, AiKind.Pirate);
        foe.Control = default;
        sim.Update(1.0 / 60);
        Assert.NotNull(sim.Battle);
        p.HullHp = p.HullMax * 0.2f;
        sim.Update(1.0 / 60);
        Assert.True(sim.Mech.AutoRetreatDone);
        Assert.Equal(FleetState.Retreating, w.FleetState);
    }

    [Fact]
    public void DamageControl_RegrowsDamagedParts_OutOfBattle()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        int i = 0;
        float max = p.Design.Parts[i].Def.Hp;
        p.PartHp[i] = max * 0.5f;
        Run(sim, 3.1f);
        Assert.True(p.PartHp[i] > max * 0.55f);
        // yok olmuş parça kendiliğinden gelmez
        p.PartHp[i] = 0;
        Run(sim, 2f);
        Assert.Equal(0, p.PartHp[i]);
    }

    [Fact]
    public void AutoResupply_RefillsAmmoAtStation()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        var w = Fleet.Add(sim, Round5Tests.D("strike_destroyer"), p.Position, "");
        if (w.AmmoMax == 0) return;
        w.Ammo = 0;
        Dock(sim);
        w.Position = p.Position; w.Velocity = Vector2.Zero;
        sim.Credits = 10000;
        Combat11.AutoResupply(sim);
        Assert.Equal(w.AmmoMax, w.Ammo);
        Assert.True(sim.Credits < 10000);
    }

    [Fact]
    public void Reinforcement_ArrivesOncePerBand()
    {
        var sim = Sim();
        sim.CurrentSystem.Danger = 2;
        var p = sim.PlayerShip!;
        int made = Warbands.LaunchAt(sim, p.Position + new Vector2(200, 0), 8);
        var band = sim.Mech.Bands.Last();
        var members = sim.Ships.Where(s => s.Band == band.Id).ToList();
        foreach (var s in members.Take(made - made / 2 + 1)) s.Destroyed = true;
        int before = sim.Mech.Bands.Count;
        Combat11.Reinforce(sim);
        Assert.Equal(before + 1, sim.Mech.Bands.Count);
        Assert.True(sim.Mech.LastReinforce > 0);
        Combat11.Reinforce(sim);
        Assert.Equal(before + 1, sim.Mech.Bands.Count);
    }

    [Fact]
    public void Journal_AndStars()
    {
        var sim = Sim();
        Assert.True(Journal.Stars(sim, sim.CurrentSystem) >= 1);
        var far = sim.Galaxy.Systems.First(s => !s.Visited);
        Assert.Equal(0, Journal.Stars(sim, far));
        for (int i = 0; i < Journal.Max + 10; i++) Journal.Add(sim, "probe", "x" + i);
        Assert.Equal(Journal.Max, sim.Mech.Journal.Count);
        Journal.Add(sim, "probe", "x" + (Journal.Max + 9));
        Assert.Equal(Journal.Max, sim.Mech.Journal.Count);
    }

    [Fact]
    public void ShipName_And_Battles_SurviveSave()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        var w = Fleet.Add(sim, Round5Tests.D("patrol_corvette"), p.Position + new Vector2(10, 0), "");
        w.CustomName = "Demir Kuğu";
        var foe = sim.Spawn(sim.PirateDesign!, p.Position + new Vector2(40, 0), MathF.PI, 1, AiKind.Pirate);
        foe.Control = default;
        sim.Update(1.0 / 60);
        Assert.Equal(1, w.Battles);
        sim.Mech.Probes = 2;
        var json = SaveSystem.ToJson(SaveSystem.Capture(sim));
        var sim2 = Sim();
        SaveSystem.Restore(sim2, SaveSystem.FromJson(json)!, Round5Tests.Cat);
        var w2 = Fleet.Members(sim2).Single();
        Assert.Equal("Demir Kuğu", w2.CustomName);
        Assert.Equal(1, w2.Battles);
        Assert.Equal(2, sim2.Mech.Probes);
    }
}
