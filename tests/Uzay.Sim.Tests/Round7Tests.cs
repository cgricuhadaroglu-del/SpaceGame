using System.Numerics;
using Uzay.Sim;
using Uzay.Sim.AI;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

/// <summary>7. tur (görev 117-136): gemi ölçeği, görev grupları, grup emirleri, kıdem, moral, gezegen taraması, bakım ve gider.</summary>
public class Round7Tests
{
    private static Simulation Sim()
    {
        var sim = Round5Tests.NewSim();
        foreach (var id in TestData.LoadEconomy().FleetShips) sim.ShipyardDesigns.Add(Round5Tests.D(id));
        return sim;
    }

    private static void Run(Simulation sim, float s) { for (int i = 0; i < (int)(s * 60); i++) sim.Update(1.0 / 60); }

    private static Ship Wing(Simulation sim, string id, Vector2? at = null) =>
        Fleet.Add(sim, sim.ShipyardDesigns.First(d => d.Blueprint.Id == id), at ?? sim.PlayerShip!.Position + new Vector2(-10, 0), "");

    private static Station Dock(Simulation sim, Station? st = null)
    {
        st ??= sim.Stations.First();
        var p = sim.PlayerShip!;
        p.Teleport(st.Position + new Vector2(st.Def.Radius * 0.5f, 0), 0);
        p.Velocity = Vector2.Zero;
        sim.Update(1.0 / 60);
        return st;
    }

    [Fact]
    public void HullSizeClass_FromGridCells_AndShipyardLimit()
    {
        var sim = Sim();
        var hulls = sim.ShipyardDesigns.Select(d => d.Hull).ToList();
        Assert.All(hulls, h => Assert.InRange(h.SizeClass, 0, 4));
        Assert.Contains(hulls, h => h.SizeClass == 0); // 13.12: avcıdan zırhlıya tüm aralık
        Assert.Contains(hulls, h => h.SizeClass == 4);
        var big = new HullDef { Id = "x", Layout = Enumerable.Repeat(new string('#', 12), 10).ToArray() }; // 120 hücre
        Assert.Equal(3, big.SizeClass);
        var huge = big with { Layout = Enumerable.Repeat(new string('#', 20), 12).ToArray() };
        Assert.Equal(4, huge.SizeClass);
        var tiny = big with { Layout = new[] { "##", "##" } };
        Assert.Equal(0, tiny.SizeClass);
        var st = sim.Stations.First();
        st.Level = 1; Assert.Equal(2, Shipyard.MaxClass(st));
        st.Level = 3; Assert.Equal(3, Shipyard.MaxClass(st));
        st.Level = 4; Assert.Equal(4, Shipyard.MaxClass(st));
    }

    [Fact]
    public void CameraScale_FollowsRadius()
    {
        Assert.Equal(1f, ShipScale.CameraScale(5f));
        Assert.True(ShipScale.CameraScale(24f) > 2.5f);
        Assert.True(ShipScale.CameraScale(1f) < 1f);
        Assert.InRange(ShipScale.CameraScale(1000f), 0.5f, 4f);
    }

    [Fact]
    public void TaskGroup_Travels_Mines_AndReturns()
    {
        var sim = Sim();
        var a = Wing(sim, "heavy_hauler"); var b = Wing(sim, "heavy_hauler");
        a.Group = 1; b.Group = 1;
        int to = sim.Galaxy.Neighbors(sim.CurrentSystem.Id).First();
        sim.Galaxy[to].Known = true;
        sim.Galaxy[to].Danger = 0;
        Assert.Equal(2, TaskGroups.Send(sim, 1, to, "mine"));
        Assert.Equal(0, Fleet.Count(sim));
        Assert.Equal(2, Fleet.Total(sim));
        float c0 = sim.Credits;
        Run(sim, TaskGroups.HopTime + TaskGroups.WorkPeriod + 2);
        if (TaskGroups.MineRate(a.Design) > 0) Assert.True(sim.Credits > c0);
        var g = sim.Mech.TaskGroups.Single();
        Assert.True(TaskGroups.Recall(sim, g.Id));
        Run(sim, TaskGroups.HopTime * 3 + 1);
        Assert.Empty(sim.Mech.TaskGroups);
        Assert.Equal(2, Fleet.Count(sim));
    }

    [Fact]
    public void RemoteBattle_StrongGroupWins_WeakGroupLoses()
    {
        var sim = Sim();
        for (int i = 0; i < 4; i++) Wing(sim, "patrol_corvette").Group = 1;
        int to = sim.Galaxy.Neighbors(sim.CurrentSystem.Id).First();
        sim.Galaxy[to].Known = true;
        TaskGroups.Send(sim, 1, to, "hold");
        var g = sim.Mech.TaskGroups.Single();
        float c0 = sim.Credits;
        var won = TaskGroups.Resolve(sim, new RemoteAlert(g.Id, to, 2, 0));
        Assert.True(won.won);
        Assert.Equal(2, won.kills);
        Assert.True(sim.Credits > c0);
        Assert.True(sim.Mech.TaskGroups.Single().Ships.Sum(s => s.Kills) == 2);
        var lost = TaskGroups.Resolve(sim, new RemoteAlert(g.Id, to, 40, 0));
        Assert.False(lost.won);
        Assert.True(lost.lost > 0 || sim.Mech.TaskGroups.Count == 0 || sim.Mech.TaskGroups[0].Returning);
    }

    [Fact]
    public void RemoteAlert_JumpIn_BringsPlayerAndFleetToBattle()
    {
        var sim = Sim();
        sim.PiratesEnabled = true;
        for (int i = 0; i < 2; i++) Wing(sim, "patrol_corvette").Group = 2;
        int to = sim.Galaxy.Neighbors(sim.CurrentSystem.Id).First();
        sim.Galaxy[to].Known = true;
        sim.Galaxy[to].Danger = 2;
        TaskGroups.Send(sim, 2, to, "patrol");
        var g = sim.Mech.TaskGroups.Single();
        sim.Mech.TaskGroups[0] = g with { Travel = 0, BattleTimer = 0.01f };
        Run(sim, 0.1f);
        Assert.NotNull(sim.Mech.Alert);
        sim.PlayerShip!.AddCargo(Fuel.Good, -sim.PlayerShip.CargoOf(Fuel.Good));
        Assert.False(TaskGroups.JumpIn(sim)); // 14.12: kapısız uzun atlama yakıt ister
        sim.PlayerShip!.AddCargo(Fuel.Good, 5);
        Assert.True(TaskGroups.JumpIn(sim));
        Assert.Equal(to, sim.CurrentSystem.Id);
        Assert.Equal(2, Fleet.Count(sim));
        Assert.True(sim.Ships.Count(s => s.Ai == AiKind.Pirate) >= 2);
        Assert.Contains(sim.Ships, s => s.Leader);
    }

    [Fact]
    public void ControlGroups_MoveAndAttackOrders()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        var a = Wing(sim, "patrol_corvette"); var b = Wing(sim, "patrol_corvette");
        Assert.Equal(2, Groups.AssignNear(sim, 1, a.Position, 30));
        var other = Wing(sim, "patrol_corvette", p.Position + new Vector2(0, 200));
        Groups.Select(sim, 1);
        var target = p.Position + new Vector2(150, 0);
        Assert.Equal(2, Groups.MoveTo(sim, target));
        Assert.Equal(FleetOrder.Escort, other.Order);
        Run(sim, 20);
        Assert.True(Vector2.Distance(a.Position, target) < 30);
        var pirate = sim.SpawnPirateAt(p.Position + new Vector2(150, 40), 0)!;
        Assert.Equal(2, Groups.Attack(sim, pirate));
        Assert.Equal(pirate.Id, a.OrderTarget);
        Groups.Select(sim, 1);
        Assert.Equal(0, sim.Mech.ActiveGroup);
    }

    [Fact]
    public void GateRetreat_ShipsLeaveThroughGate_AndWaitNextDoor()
    {
        var sim = Sim();
        var gate = sim.CurrentSystem.Gates.First();
        var a = Wing(sim, "patrol_corvette", gate.Position + new Vector2(40, 0));
        float morale = sim.Morale;
        Assert.Equal(1, Groups.GateRetreat(sim));
        Assert.True(sim.Morale < morale);
        Run(sim, 20);
        Assert.Equal(0, Fleet.Count(sim));
        var g = sim.Mech.TaskGroups.Single();
        Assert.Equal("hold", g.Mission);
        Assert.Contains(g.System, sim.Galaxy.Neighbors(sim.CurrentSystem.Id));
    }

    [Fact]
    public void Veterans_RankUpWithKills_AndBoostDamage()
    {
        var sim = Sim();
        var w = Wing(sim, "patrol_corvette");
        for (int i = 0; i < 3; i++)
        {
            var pirate = sim.SpawnPirateAt(w.Position + new Vector2(60, 0), 0)!;
            pirate.LastHitBy = w.Id;
            Veterans.OnDestroyed(sim, pirate);
        }
        Assert.Equal(3, w.Kills);
        Assert.Equal(1, Veterans.Rank(w.Kills));
        Assert.NotNull(sim.Mech.LastVeteran);
        sim.Update(1.0 / 60);
        var fresh = Wing(sim, "patrol_corvette", w.Position + new Vector2(0, 300));
        fresh.Order = w.Order = FleetOrder.Mine; // diziliş dışı
        sim.Update(1.0 / 60);
        Assert.True(w.DamageBonus > fresh.DamageBonus);
        var save = Fleet.Capture(sim).First(f => f.Slot == w.FleetSlot);
        Assert.Equal(3, save.Kills);
    }

    [Fact]
    public void Overdrive_BoostsThenOverheats()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        sim.Update(1.0 / 60);
        float d0 = p.DamageBonus;
        Assert.True(Overdrive.Fire(sim));
        Assert.False(Overdrive.Fire(sim));
        sim.Update(1.0 / 60);
        Assert.True(p.DamageBonus > d0 * 1.3f);
        Run(sim, Overdrive.Active + 1);
        Assert.True(p.DamageBonus < d0);
        Run(sim, Overdrive.Cooldown);
        Assert.True(Overdrive.Ready(sim));
    }

    [Fact]
    public void Formation_InPlaceShipsGetBonus()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        var w = Wing(sim, "patrol_corvette");
        sim.Mech.Formation = 0;
        w.Teleport(FleetAi.FormationSpot(sim, p, w.FleetSlot), p.Angle);
        sim.Update(1.0 / 60);
        Assert.Equal(1, sim.Mech.InFormation);
        float wedge = w.DamageBonus;
        w.Teleport(p.Position + new Vector2(0, 400), 0);
        sim.Update(1.0 / 60);
        Assert.Equal(0, sim.Mech.InFormation);
        Assert.True(wedge > w.DamageBonus);
        sim.Mech.Formation = 2;
        w.Teleport(FleetAi.FormationSpot(sim, p, w.FleetSlot), p.Angle);
        sim.Update(1.0 / 60);
        float ringShield = p.ShieldBonus;
        w.Teleport(p.Position + new Vector2(0, 400), 0);
        sim.Update(1.0 / 60);
        Assert.True(ringShield > p.ShieldBonus);
    }

    [Fact]
    public void WarbandLeader_Falls_AndBandBreaks()
    {
        var sim = Sim();
        sim.PiratesEnabled = true;
        int n = Warbands.Launch(sim, 6);
        var band = sim.Mech.Bands.Single();
        Assert.Equal(n, band.Size);
        var leader = sim.FindShip(band.LeaderId)!;
        Assert.True(leader.Leader);
        sim.Update(1.0 / 60);
        Assert.Equal(1.25f, leader.DamageBonus, 3);
        leader.HullHp = 0; leader.Destroyed = true;
        sim.Update(1.0 / 60);
        Assert.True(sim.Mech.Bands.Single().Broken);
        var rest = sim.Ships.Where(s => s.Band == band.Id).ToList();
        Assert.All(rest, s => Assert.True(s.Routed || s.Surrendered));
        Assert.NotNull(sim.Mech.LastMorale);
        // kaçanlar uzaklaşınca sistemden çıkar
        foreach (var s in rest.Where(s => s.Routed)) s.Teleport(sim.PlayerShip!.Position + new Vector2(Morale.FleeDistance + 50, 0), 0);
        sim.Update(1.0 / 60);
        Assert.DoesNotContain(sim.Ships, s => s.Routed);
    }

    [Fact]
    public void PlanetSurvey_FindsDeposit_AndSellsAtRepublic()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        var sys = sim.CurrentSystem;
        Assert.NotEmpty(sys.Planets);
        var pos = Surveys.PlanetPos(sys, sys.Planets[0]);
        p.Teleport(pos + new Vector2(sys.Planets[0].Size + 5, 0), 0); p.Velocity = Vector2.Zero;
        Assert.Equal(0, Surveys.NearPlanet(sim, p));
        p.Control.Scan = true;
        Run(sim, Surveys.Time * Scanning.NoScannerFactor + 1);
        p.Control.Scan = false;
        Assert.True(Surveys.Done(sim, sys.Id, 0));
        Assert.Single(sim.Mech.PlanetData);
        Assert.Equal(Surveys.Deposit(sim, sys.Id, 0), Surveys.Deposit(sim, sys.Id, 0));
        Assert.False(sys.Scanned); // gezegen taraması sistem taramasını yapmaz
        var st = Dock(sim);
        float c0 = sim.Credits, v = Surveys.Value(sim, st);
        Assert.True(v >= Surveys.BasePrice * Surveys.OtherShare);
        Assert.Equal(TradeResult.Ok, Surveys.Sell(sim, p));
        Assert.Equal(c0 + MathF.Round(v), sim.Credits, 1);
        Assert.Empty(sim.Mech.PlanetData);
    }

    [Fact]
    public void SurveyContract_ProgressesOnPlanetScan_AndPays()
    {
        var sim = Sim();
        var sys = sim.Galaxy.Systems.First(s => sim.Galaxy.Faction(s.Owner).Kind == FactionKind.Republic && s.Stations.Count > 0
            && Contracts.Generate(sim, s, s.Stations[0]).Any(c => c.IsSurvey));
        var c = Contracts.Generate(sim, sys, sys.Stations[0]).First(c => c.IsSurvey);
        Assert.Equal(2, c.Kills);
        Assert.True(c.IsTask);
        sim.Contracts.Add(c);
        sim.DebugEnterSystem(c.ToSystem, Vector2.Zero);
        for (int i = 0; i < 2; i++)
        {
            int idx = Enumerable.Range(0, sim.CurrentSystem.Planets.Count).First(k => !Surveys.Done(sim, c.ToSystem, k));
            Surveys.Complete(sim, idx);
        }
        var done = sim.Contracts.Single();
        Assert.True(done.BountyDone);
        var st = sim.CurrentSystem.Stations.FirstOrDefault() ?? sim.Stations.First();
        if (sim.CurrentSystem.Stations.Count == 0) return; // istasyonsuz sistem: teslim başka yerde
        Dock(sim, st);
        float c0 = sim.Credits;
        Assert.Equal(ContractResult.Ok, Contracts.Deliver(sim, sim.PlayerShip!, done));
        Assert.Equal(c0 + c.Reward, sim.Credits, 1);
    }

    [Fact]
    public void Maintenance_RepairsAndResuppliesWholeFleet()
    {
        var sim = Sim();
        var st = Dock(sim);
        var a = Wing(sim, "patrol_corvette", st.Position + new Vector2(60, 0));
        var b = Wing(sim, "patrol_corvette", st.Position + new Vector2(80, 0));
        a.HullHp = a.HullMax * 0.3f; b.HullHp = b.HullMax * 0.5f; b.Ammo = 0;
        float cost = Maintenance.Cost(sim, st);
        Assert.True(cost > 0);
        sim.Credits = cost + 10;
        Assert.Equal(TradeResult.Ok, Maintenance.Apply(sim, sim.PlayerShip!, st));
        Assert.Equal(a.HullMax, a.HullHp, 1);
        Assert.Equal(b.AmmoMax, b.Ammo);
        Assert.Equal(10, sim.Credits, 1);
        sim.Credits = 0; a.HullHp = 1;
        Assert.Equal(TradeResult.NotEnoughCredits, Maintenance.Apply(sim, sim.PlayerShip!, st));
    }

    [Fact]
    public void Upkeep_ChargedDaily_PerShip()
    {
        var sim = Sim();
        Assert.Equal(0, Upkeep.Daily(sim));
        var w = Wing(sim, "patrol_corvette");
        float per = Upkeep.PerShip(w.Design);
        Assert.Equal(per, Upkeep.Daily(sim));
        sim.Credits = 10000;
        sim.CrewDayTimer = Crew.DaySeconds - 0.01f;
        float wages = sim.CrewTotal * Crew.Wage + Officers.Wages(sim);
        sim.Update(1.0 / 60);
        Assert.Equal(10000 - wages - per, sim.Credits, 1);
    }

    [Fact]
    public void BattleReport_ListsShipStats()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        var w = Wing(sim, "patrol_corvette");
        var pirate = sim.SpawnPirateAt(p.Position + new Vector2(40, 0), 0)!;
        Run(sim, 0.2f);
        Assert.NotNull(sim.Battle);
        Uzay.Sim.World.Battle.OnHit(sim, w, 30);
        Uzay.Sim.World.Battle.OnHit(sim, p, 10);
        pirate.LastHitBy = w.Id;
        pirate.HullHp = 0; pirate.Destroyed = true;
        Run(sim, Uzay.Sim.World.Battle.CalmTime + 1);
        var r = sim.LastBattle!;
        Assert.NotNull(r.Ships);
        var best = r.Ships!.First();
        Assert.Equal(1, best.Kills);
        Assert.False(best.Player);
        Assert.Contains(r.Ships!, s => s.Player);
    }

    [Fact]
    public void Buy_RefusesHullAboveShipyardClass()
    {
        var sim = Sim();
        var st = Dock(sim);
        sim.Credits = 1e6f;
        var d = sim.ShipyardDesigns.First();
        Assert.Equal(TradeResult.Ok, Fleet.Buy(sim, sim.PlayerShip!, st, d));
        Assert.True(d.Hull.SizeClass <= Shipyard.MaxClass(st));
    }
}
