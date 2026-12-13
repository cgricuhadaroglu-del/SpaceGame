using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Combat;
using Uzay.Sim.Flight;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

/// <summary>10. tur (görev 197-226): ara nokta, grup ayarı, tersane siparişi, donatım, kritik/reaktör, keşif zinciri.</summary>
public class Round10Tests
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
    public void Waypoints_AreVisitedInOrder()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        var w = Fleet.Add(sim, Round5Tests.D("patrol_corvette"), p.Position + new Vector2(10, 0), "");
        var a = p.Position + new Vector2(60, 0);
        var b = p.Position + new Vector2(60, 60);
        Waypoints.Queue(sim, a);
        Assert.Equal(FleetOrder.Move, w.Order);
        Waypoints.Queue(sim, b);
        Assert.Single(Waypoints.Of(sim, w.Id));
        w.Position = w.MoveTarget; // vardı
        Waypoints.Step(sim);
        Assert.Empty(Waypoints.Of(sim, w.Id));
        Assert.True(Vector2.Distance(w.MoveTarget, b) < 20f);
        // normal "git" sırayı siler
        Waypoints.Queue(sim, a);
        Groups.MoveTo(sim, b);
        Assert.Empty(Waypoints.Of(sim, w.Id));
    }

    [Fact]
    public void GroupRetreat_And_DroneRecall()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        var w1 = Fleet.Add(sim, Round5Tests.D("patrol_corvette"), p.Position + new Vector2(10, 0), "");
        var w2 = Fleet.Add(sim, Round5Tests.D("interceptor"), p.Position + new Vector2(-10, 0), "");
        w1.Group = w2.Group = 3;
        float r = GroupTools.CycleRetreat(sim, 3);
        Assert.Equal(r, w1.RetreatAt);
        Assert.Equal(r, w2.RetreatAt);

        var carrier = Fleet.Add(sim, Round5Tests.D("fleet_carrier"), p.Position + new Vector2(0, 30), "");
        Assert.True(GroupTools.ToggleDrones(sim));
        var foe = sim.Spawn(sim.PirateDesign!, carrier.Position + new Vector2(40, 0), MathF.PI, 1, AiKind.Pirate);
        foe.Control = default;
        Run(sim, 3f);
        Assert.Equal(0, GroupTools.DronesOut(sim));
        GroupTools.ToggleDrones(sim);
        Run(sim, 3f);
        Assert.True(GroupTools.DronesOut(sim) > 0);
    }

    [Fact]
    public void YardOrder_DeliversCapitalShipLater()
    {
        var sim = Sim();
        sim.Mech.LastSystem = sim.CurrentSystem.Id;
        var st = sim.Stations.First();
        sim.Mech.YardOrders.Add(new YardOrder(st.Id, sim.CurrentSystem.Id, "battleship", 2f));
        Run(sim, 1f);
        Assert.DoesNotContain(Fleet.Members(sim), s => s.Design.Blueprint.Id == "battleship");
        Run(sim, 1.5f);
        Assert.Contains(Fleet.Members(sim), s => s.Design.Blueprint.Id == "battleship");
        Assert.Empty(sim.Mech.YardOrders);
        Assert.Equal(0f, YardOrders.BuildTime(Round5Tests.D("interceptor")));
        Assert.True(YardOrders.BuildTime(Round5Tests.D("battleship")) > YardOrders.BuildTime(Round5Tests.D("fleet_carrier")));
    }

    [Fact]
    public void Refit_ReplacesShip_KeepsGroupAndKills()
    {
        var sim = Sim();
        Dock(sim);
        var st = sim.Stations.First();
        var w = Fleet.Add(sim, Round5Tests.D("patrol_corvette"), st.Position + new Vector2(5, 0), "");
        w.Group = 2; w.Kills = 7;
        sim.Credits = 100000;
        var to = Round5Tests.D("strike_destroyer");
        float cost = Refit.Cost(w, to);
        Assert.Equal(TradeResult.Ok, Refit.Apply(sim, w, to));
        var n = Assert.Single(Fleet.Members(sim));
        Assert.Equal("strike_destroyer", n.Design.Blueprint.Id);
        Assert.Equal(2, n.Group);
        Assert.Equal(7, n.Kills);
        Assert.Equal(100000 - cost, sim.Credits, 1);
    }

    [Fact]
    public void ReactorBlast_DamagesNeighbors()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        var a = sim.Spawn(Round5Tests.D("heavy_cruiser"), p.Position + new Vector2(0, 80), 0, 1, AiKind.None);
        var b = sim.Spawn(Round5Tests.D("patrol_corvette"), a.Position + new Vector2(a.Design.Radius + 3, 0), 0, 1, AiKind.None);
        float before = b.HullHp + b.Shield + b.PartHp.Sum();
        int r = Enumerable.Range(0, a.Design.Parts.Count).First(i => a.Design.Parts[i].Def.Category == Data.PartCategory.Reactor);
        CombatModel.ApplyHit(sim, a, a.Position, r, 100000f, Data.DamageType.Kinetic);
        Assert.True(b.HullHp + b.Shield + b.PartHp.Sum() < before);
    }

    [Fact]
    public void EchoChain_And_Cartographer_Reward()
    {
        var sim = Sim();
        sim.Inventory.Clear();
        float c0 = sim.Credits;
        Exploration10.OnEcho(sim); Exploration10.OnEcho(sim);
        Assert.Null(sim.Mech.LastTreasure);
        Exploration10.OnEcho(sim);
        Assert.StartsWith("echo|", sim.Mech.LastTreasure);
        Assert.Equal(1, sim.Inventory.Values.Sum());
        Assert.True(sim.Credits > c0);

        foreach (var s in sim.Galaxy.Systems.Take(sim.Galaxy.Systems.Count / 4 + 1)) s.Visited = true;
        Exploration10.StepCarto(sim);
        Exploration10.StepCarto(sim);
        Exploration10.StepCarto(sim);
        Assert.True(sim.Mech.CartoRank >= 2);
        Assert.NotNull(sim.Mech.LastCarto);
    }

    [Fact]
    public void Castaway_Rescue_GivesCrewAndMorale()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        sim.Mech.Anomalies.Clear();
        sim.Mech.Derelicts.Clear();
        sim.Mech.Castaways.Add(new Castaway(sim.CurrentSystem.Id, p.Position.X + 5, p.Position.Y, false));
        int crew = sim.CrewTotal;
        sim.Morale = 50;
        p.Control.Scan = true;
        Run(sim, Exploration10.CastawayTime + 0.5f);
        Assert.True(sim.Mech.Castaways.Single().Done);
        Assert.Equal(crew + 2, sim.CrewTotal);
        Assert.True(sim.Morale > 50);
        Assert.StartsWith("rescue|", sim.Mech.LastTreasure);
    }

    [Fact]
    public void AncientGate_FirstPassage_GivesCache_Once()
    {
        var sim = Sim();
        int from = sim.CurrentSystem.Id;
        int to = AncientGates.Open(sim, 5);
        sim.Inventory.Clear();
        sim.Mech.AncientCaches.Remove(from);
        // hedeften geri gelmiş gibi: önceki sistem = to, şimdiki = from
        Exploration10.OnEnter(sim, to);
        Assert.StartsWith("ancient|", sim.Mech.LastTreasure);
        int n = sim.Inventory.Values.Sum();
        sim.Mech.LastTreasure = null;
        Exploration10.OnEnter(sim, to);
        Assert.Null(sim.Mech.LastTreasure);
        Assert.Equal(n, sim.Inventory.Values.Sum());
    }

    [Fact]
    public void CriticalHull_WarnsOnce()
    {
        var sim = Sim();
        var w = Fleet.Add(sim, Round5Tests.D("patrol_corvette"), sim.PlayerShip!.Position + new Vector2(10, 0), "");
        w.HullHp = w.HullMax * 0.2f;
        Run(sim, 1.2f);
        Assert.Equal(w.Design.Blueprint.NameKey, sim.Mech.LastCritical);
        sim.Mech.LastCritical = null;
        Run(sim, 1.2f);
        Assert.Null(sim.Mech.LastCritical);
    }

    [Fact]
    public void ScoutReport_RollsDerelicts_SameAsPlayerEntry()
    {
        var sim = Sim();
        var sys = sim.Galaxy.Systems.First(s => s.Danger >= 1);
        Exploration10.OnScout(sim, sys);
        int n = sim.Mech.Derelicts.Count(d => d.System == sys.Id);
        Derelicts.Generate(sim, sys);
        Assert.Equal(n, sim.Mech.Derelicts.Count(d => d.System == sys.Id));
        Assert.Contains(sys.Id, sim.Mech.DerelictChecked);
    }
}
