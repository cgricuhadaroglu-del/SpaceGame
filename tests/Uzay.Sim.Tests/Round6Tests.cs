using System.Numerics;
using Uzay.Sim;
using Uzay.Sim.AI;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

/// <summary>6. tur (görev 93-116): savaş, filo, keşif mekanikleri.</summary>
public class Round6Tests
{
    private static Simulation Sim()
    {
        var sim = Round5Tests.NewSim();
        foreach (var id in TestData.LoadEconomy().FleetShips) sim.ShipyardDesigns.Add(Round5Tests.D(id));
        return sim;
    }

    private static void Run(Simulation sim, float s) { for (int i = 0; i < (int)(s * 60); i++) sim.Update(1.0 / 60); }

    private static Station Dock(Simulation sim, Station? st = null)
    {
        st ??= sim.Stations.First();
        var p = sim.PlayerShip!;
        p.Teleport(st.Position + new Vector2(st.Def.Radius * 0.5f, 0), 0);
        p.Velocity = Vector2.Zero;
        sim.Update(1.0 / 60);
        return st;
    }

    private static StarSystem RepublicWithStations(Simulation sim, int n = 2) =>
        sim.Galaxy.Systems.First(s => sim.Galaxy.Faction(s.Owner).Kind == Uzay.Sim.Data.FactionKind.Republic && s.Stations.Count >= n);

    [Fact]
    public void PowerModes_ChangePlayerBonuses()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        sim.Update(1.0 / 60);
        float dmg = p.DamageBonus, sh = p.ShieldBonus, th = p.ThrustBonus;
        sim.Mech.PowerMode = 1; sim.Update(1.0 / 60);
        Assert.True(p.DamageBonus > dmg && p.ShieldBonus < sh);
        sim.Mech.PowerMode = 2; sim.Update(1.0 / 60);
        Assert.True(p.ShieldBonus > sh && p.DamageBonus < dmg);
        sim.Mech.PowerMode = 3; sim.Update(1.0 / 60);
        Assert.True(p.ThrustBonus > th);
        Power.Cycle(sim);
        Assert.Equal(0, sim.Mech.PowerMode);
    }

    [Fact]
    public void Pirates_CanSurrender_AndPayRansom_AndGivePrisoners()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        Ship? surrendered = null;
        for (int i = 0; i < 30 && surrendered is null; i++)
        {
            var pirate = sim.Spawn(sim.PirateDesign!, p.Position + new Vector2(6, 0), 0, 1, AiKind.Pirate);
            pirate.HullHp = pirate.HullMax * 0.4f;
            Prize.CheckSurrender(sim, pirate);
            if (pirate.Surrendered) surrendered = pirate; else sim.Remove(pirate);
        }
        Assert.NotNull(surrendered);
        Assert.True(surrendered!.Disabled);
        float before = sim.Credits;
        Assert.Equal(TradeResult.Ok, Prize.TakeRansom(sim, p, surrendered));
        Assert.True(sim.Credits > before);
        // ganimet: esir
        var other = sim.Spawn(sim.PirateDesign!, p.Position + new Vector2(6, 0), 0, 1, AiKind.Pirate);
        other.HullHp = other.HullMax * 0.2f; other.SurrenderRolled = true;
        Prize.CheckDisable(sim, other);
        Assert.Equal(TradeResult.Ok, Prize.Scrap(sim, p, other));
        Assert.True(sim.Mech.Prisoners > 0);
        var st = RepublicWithStations(sim, 1);
        sim.DebugEnterSystem(st.Id, Vector2.Zero);
        Dock(sim, sim.Stations.First());
        before = sim.Credits;
        Assert.Equal(TradeResult.Ok, Prize.TurnInPrisoners(sim, sim.PlayerShip!));
        Assert.True(sim.Credits > before);
        Assert.Equal(0, sim.Mech.Prisoners);
    }

    [Fact]
    public void Brawler_NeverSurrenders()
    {
        var sim = Sim();
        var brute = sim.Spawn(Round5Tests.D("pirate_brute"), sim.PlayerShip!.Position + new Vector2(50, 0), 0, 1, AiKind.Pirate);
        brute.HullHp = brute.HullMax * 0.3f;
        Prize.CheckSurrender(sim, brute);
        Assert.False(brute.Surrendered);
    }

    [Fact]
    public void RepairKit_HealsAndRestoresPart()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        p.AddCargo(FieldRepair.Good, 1);
        p.HullHp = p.HullMax * 0.4f;
        p.DestroyPart(p.PartHp.Length - 1);
        Assert.Equal(TradeResult.Ok, FieldRepair.Use(sim));
        Assert.Equal(0, p.CargoOf(FieldRepair.Good));
        Run(sim, FieldRepair.Duration + 0.5f);
        Assert.True(p.HullHp >= p.HullMax * 0.69f);
        Assert.All(p.PartHp, h => Assert.True(h > 0));
        Assert.Equal(TradeResult.NotEnoughCargo, FieldRepair.Use(sim));
    }

    [Fact]
    public void Warband_LaunchesManyPirates_AndRepublicPatrolJoins()
    {
        var sim = Sim();
        var sys = RepublicWithStations(sim, 1);
        sys.Danger = Math.Max(1, sys.Danger);
        sim.DebugEnterSystem(sys.Id, sys.Stations[0].Position + new Vector2(60, 0));
        int n = Warbands.Launch(sim);
        Assert.Equal(Warbands.Size(sys), n);
        Assert.True(n >= 6);
        Run(sim, Warbands.PatrolDelay + 0.5f);
        Assert.True(sim.Ships.Count(s => s.Ai == AiKind.Patrol) >= 3);
        Assert.All(sim.Ships.Where(s => s.Ai == AiKind.Patrol), s => Assert.Equal(0, s.Faction));
    }

    [Fact]
    public void CaptainLevel_FromCareer_AndGivesFleetBonus()
    {
        var sim = Sim();
        Assert.Equal(1, Captain.Level(sim));
        int cap = Fleet.Cap(sim);
        Career.Add(sim, "scans", 20); // 400 xp
        Assert.Equal(3, Captain.Level(sim));
        Assert.Equal(cap + Fleet.LevelPoints, Fleet.Cap(sim));
        sim.Update(1.0 / 60);
        Assert.Equal(3, sim.Mech.NewCaptainLevel);
    }

    [Fact]
    public void Officer_PromotesWithExperience_Commander_RaisesFleetCap()
    {
        var sim = Sim();
        sim.Officers.Add(new Officer("Ece Kaya", OfficerRole.Gunner, 1, 0));
        for (int i = 0; i < 210; i++) OfficerXp.OnPlayerHit(sim);
        Assert.Equal(2, Officers.Get(sim, OfficerRole.Gunner)!.Level);
        int cap = Fleet.Cap(sim);
        sim.Officers.Add(new Officer("Tuna Sarı", OfficerRole.Commander, 2, 1));
        Assert.Equal(cap + Fleet.CommanderPoints(2), Fleet.Cap(sim));
    }

    [Fact]
    public void Formations_GiveDifferentSpots()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        var spots = new List<Vector2>();
        for (int f = 0; f < 3; f++) { sim.Mech.Formation = f; spots.Add(FleetAi.FormationSpot(sim, p, 2)); }
        Assert.Equal(3, spots.Distinct().Count());
    }

    [Fact]
    public void FocusFire_WingmenAttackPlayersTarget()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        var w = Fleet.Add(sim, sim.ShipyardDesigns.First(d => d.Blueprint.Id == "patrol_corvette"), p.Position + new Vector2(-10, 0), "");
        var pirate = sim.Spawn(sim.PirateDesign!, p.Position + new Vector2(300, 0), 0, 1, AiKind.Pirate);
        p.Control.TargetId = pirate.Id;
        sim.Mech.FocusFire = true;
        sim.Update(1.0 / 60);
        Assert.Equal(pirate.Id, w.Control.TargetId);
    }

    [Fact]
    public void FleetTrade_FindsRoute_AndEarns()
    {
        var sim = Sim();
        var sys = RepublicWithStations(sim, 2);
        sim.DebugEnterSystem(sys.Id, sys.Stations[0].Position);
        // fiyat farkı yarat
        var a = sim.Stations[0]; var b = sim.Stations[1];
        var good = a.Market.First(m => b.Entry(m.Good) is not null).Good;
        a.Entry(good)!.Stock = a.Entry(good)!.Target * 3.5f;
        b.Entry(good)!.Stock = 0;
        sim.Credits = 5000;
        var w = Fleet.Add(sim, sim.ShipyardDesigns.First(d => d.Blueprint.Id == "heavy_hauler"), a.Position, "");
        Assert.NotNull(FleetAi.BestRoute(sim, w));
        w.Order = FleetOrder.Trade;
        Run(sim, 240);
        Assert.True(Career.Get(sim, "fleet_trades") >= 1);
    }

    [Fact]
    public void Guard_StaysNearStation()
    {
        var sim = Sim();
        var st = sim.Stations.First();
        var w = Fleet.Add(sim, sim.ShipyardDesigns.First(d => d.Blueprint.Id == "patrol_corvette"), st.Position + new Vector2(150, 0), "");
        w.Order = FleetOrder.Guard;
        w.GuardStation = st.Id;
        Run(sim, 40);
        Assert.True(Vector2.Distance(w.Position, st.Position) < st.Def.Radius + 25f);
    }

    [Fact]
    public void Scout_LeavesThroughGate_AndReportsBack()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        var w = Fleet.Add(sim, sim.ShipyardDesigns.First(d => d.Blueprint.Id == "light_scout"), p.Position, "");
        var gate = Scouting.SuggestGate(sim);
        Assert.NotNull(gate);
        Assert.True(Scouting.Send(sim, w));
        w.Teleport(gate!.Position, 0); w.Velocity = Vector2.Zero;
        sim.Update(1.0 / 60);
        Assert.Single(sim.Mech.Scouts);
        Assert.DoesNotContain(w, sim.Ships);
        Run(sim, Scouting.BaseTime + Scouting.PerDanger * sim.Galaxy[gate.ToSystem].Danger + 1);
        Assert.Empty(sim.Mech.Scouts);
        Assert.True(sim.Galaxy[gate.ToSystem].Visited);
        Assert.NotNull(sim.Mech.LastScoutReport);
    }

    [Fact]
    public void Flagship_Swap_AtStation()
    {
        var sim = Sim();
        var st = Dock(sim);
        var old = sim.PlayerShip!.Design.Blueprint.Id;
        var w = Fleet.Add(sim, sim.ShipyardDesigns.First(d => d.Blueprint.Id == "patrol_corvette"), st.Position, "");
        Assert.Equal(TradeResult.Ok, Fleet.SwapFlagship(sim, w));
        Assert.Equal("patrol_corvette", sim.PlayerShip!.Design.Blueprint.Id);
        Assert.Contains(Fleet.Members(sim), s => s.Design.Blueprint.Id == old);
        // kayıt: özel tasarım olsa da filoda kalır
        var json = SaveSystem.ToJson(SaveSystem.Capture(sim));
        var sim2 = Round5Tests.NewSim(player: false);
        foreach (var id in TestData.LoadEconomy().FleetShips) sim2.ShipyardDesigns.Add(Round5Tests.D(id));
        SaveSystem.Restore(sim2, SaveSystem.FromJson(json), Round5Tests.Cat);
        Assert.Contains(Fleet.Members(sim2), s => s.Design.Blueprint.Id == old);
    }

    [Fact]
    public void Ping_FindsSignals_AndResolvingGivesReward()
    {
        var sim = Sim();
        var sys = sim.Galaxy.Systems.First(s => Signals.Of(sim, s).Any(x => x.Kind is "cache" or "data"));
        var sig = Signals.Of(sim, sys).First(x => x.Kind is "cache" or "data");
        sim.DebugEnterSystem(sys.Id, new Vector2(sig.X + 50, sig.Y));
        Assert.True(Signals.Ping(sim) >= 1);
        Assert.Equal(-1, Signals.Ping(sim));
        sim.PlayerShip!.Teleport(new Vector2(sig.X, sig.Y), 0); sim.PlayerShip.Velocity = Vector2.Zero;
        float rp = Research.Points(sim);
        Run(sim, Signals.ResolveTime + 0.5f);
        Assert.Equal(1, Career.Get(sim, "signals"));
        Assert.True(Research.Points(sim) > rp);
    }

    [Fact]
    public void Charts_And_Rumors()
    {
        var sim = Sim();
        var sys = RepublicWithStations(sim, 1);
        sim.DebugEnterSystem(sys.Id, Vector2.Zero);
        Dock(sim, sim.Stations[0]);
        sim.Credits = 2000;
        int visited = sim.Galaxy.Systems.Count(s => s.Visited);
        Assert.Equal(TradeResult.Ok, Charts.BuyChart(sim, sim.PlayerShip!));
        Assert.True(sim.Galaxy.Systems.Count(s => s.Visited) >= visited);
        Assert.Equal(TradeResult.NoMarket, Charts.BuyChart(sim, sim.PlayerShip!));
        var (r, id) = Charts.BuyRumor(sim, sim.PlayerShip!);
        if (r == TradeResult.Ok) Assert.Contains(id!.Value, sim.Mech.Rumors);
        Assert.Equal(TradeResult.NoMarket, Charts.BuyRumor(sim, sim.PlayerShip!).Item1);
    }

    [Fact]
    public void Research_UnlocksEra2_AndParts()
    {
        var sim = Sim();
        Assert.True(Research.PartLocked(sim, "missile_rack"));
        Assert.Equal(TradeResult.NotEnoughCredits, Research.Learn(sim, "t_sensors"));
        sim.Mech.ResearchBonus = 200;
        Assert.Equal(TradeResult.NoMarket, Research.Learn(sim, "t_missiles")); // 2. çağ kapalı
        Assert.Equal(TradeResult.Ok, Research.Learn(sim, "t_sensors"));
        Assert.Equal(TradeResult.Ok, Research.Learn(sim, "t_kits"));
        Assert.Equal(TradeResult.Ok, Research.Learn(sim, "t_logistics"));
        Assert.Equal(2, Research.Era(sim));
        sim.Day = Research.EraMinDay[2]; // 2. çağ takvimi (19:42Z)
        Assert.Equal(TradeResult.Ok, Research.Learn(sim, "t_missiles"));
        Assert.False(Research.PartLocked(sim, "missile_rack"));
        Assert.Equal(200 - 10 - 10 - 15 - 25, Research.Points(sim));
    }

    [Fact]
    public void EscortContract_PaysWhenConvoyArrives()
    {
        var sim = Sim();
        var sys = sim.Galaxy.Systems.First(s => sim.Galaxy.Faction(s.Owner).Kind == Uzay.Sim.Data.FactionKind.Republic && s.Stations.Count >= 2);
        sim.DebugEnterSystem(sys.Id, Vector2.Zero);
        var st = Dock(sim, sim.Stations[0]);
        Contract? c = null;
        for (int i = 0; i < 40 && c is null; i++)
        {
            sim.ContractOffers.Clear(); sim.ContractSerial += 3;
            c = Contracts.Offers(sim, st).FirstOrDefault(x => x.IsEscort);
        }
        Assert.NotNull(c);
        Assert.Equal(ContractResult.Ok, Contracts.Accept(sim, sim.PlayerShip!, st, c!));
        var active = sim.Contracts.Single(x => x.IsEscort);
        var convoy = sim.FindShip(active.EscortShip)!;
        foreach (var pr in sim.Ships.Where(s => s.Ai == AiKind.Pirate).ToList()) sim.Remove(pr); // pusuyu temizle
        float before = sim.Credits;
        Run(sim, 200);
        Assert.DoesNotContain(sim.Contracts, x => x.IsEscort);
        Assert.True(sim.Credits > before, "konvoy vardı, ödül ödendi");
        Assert.True(convoy.Trade is null);
    }

    [Fact]
    public void LostFleetShip_LeavesMarker()
    {
        var sim = Sim();
        var w = Fleet.Add(sim, sim.ShipyardDesigns.First(), sim.PlayerShip!.Position + new Vector2(80, 0), "");
        w.HullHp = 0; w.Destroyed = true;
        sim.Update(1.0 / 60);
        Assert.Single(sim.Mech.LostMarkers);
    }

    [Fact]
    public void MechState_SurvivesSave()
    {
        var sim = Sim();
        sim.Mech.PowerMode = 2; sim.Mech.Prisoners = 4; sim.Mech.Formation = 1; sim.Mech.Techs.Add("t_kits");
        sim.Mech.FocusFire = true;
        var json = SaveSystem.ToJson(SaveSystem.Capture(sim));
        var sim2 = Round5Tests.NewSim(player: false);
        SaveSystem.Restore(sim2, SaveSystem.FromJson(json), Round5Tests.Cat);
        Assert.Equal(2, sim2.Mech.PowerMode);
        Assert.Equal(4, sim2.Mech.Prisoners);
        Assert.Equal(1, sim2.Mech.Formation);
        Assert.True(sim2.Mech.FocusFire);
        Assert.Contains("t_kits", sim2.Mech.Techs);
    }
}
