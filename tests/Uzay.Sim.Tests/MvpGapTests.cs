using System.Linq;
using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

/// <summary>MVP eksik raporu (14.12) düzeltmeleri: ölçüm turunda bulunan hatalar ve tamamlanan mekanikler.</summary>
public class MvpGapTests
{
    private static readonly GameCatalog Cat = TestData.LoadCatalog();
    private static readonly EconomyDef Eco = TestData.LoadEconomy();

    private static Simulation World()
    {
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim.SetupGalaxy(GalaxyGenerator.Generate(TestData.LoadGalaxy(), Eco, 42), Eco);
        sim.PiratesEnabled = false; sim.TrafficEnabled = false; sim.EventsEnabled = false;
        sim.BasicDesign = ShipBuilder.Build(TestData.LoadBlueprint(Eco.BasicShip), Cat).Design!;
        return sim;
    }

    [Fact]
    public void EscapePod_AvoidsBesiegedStation()
    {
        var sim = World();
        var besieged = sim.Stations[0];
        for (int i = 0; i < 4; i++) sim.Spawn(sim.BasicDesign!, besieged.Position + new Vector2(20 + i * 5, 10), 0, 1, AiKind.Pirate);
        Assert.False(ShipLoss.Safe(sim, besieged));
        var (sys, st) = ShipLoss.Destination(sim, besieged.Position);
        Assert.NotNull(st);
        Assert.False(sys == sim.CurrentSystem.Id && st!.Id == besieged.Id);
    }

    [Fact]
    public void EscapePod_UsesNearestStation_WhenSafe()
    {
        var sim = World();
        var (sys, st) = ShipLoss.Destination(sim, sim.Stations[0].Position);
        Assert.Equal(sim.CurrentSystem.Id, sys);
        Assert.Equal(sim.Stations[0].Id, st!.Id);
    }
    [Fact]
    public void BigBattle_LateErasReach200PlusShips()
    {
        Assert.True(BigBattle.ArmadaSize(5) >= 200);
        Assert.True(BigBattle.ArmadaSize(4) > BigBattle.ArmadaSize(3));
        Assert.True(BigBattle.FrontScale(5) > BigBattle.FrontScale(1));
    }

    [Fact]
    public void Fuel_SkimmedNearGasGiant_OnlyWhenSlow()
    {
        var sim = World();
        var sys = sim.Galaxy.Systems.First(x => x.Planets.Any(p => p.Type == "gas"));
        sim.PlayerShipId = sim.Spawn(sim.BasicDesign!, Vector2.Zero).Id;
        sim.WarpTo(sys.Id);
        var gas = sys.Planets.First(p => p.Type == "gas");
        var p = sim.PlayerShip!;
        p.Position = Surveys.PlanetPos(sys, gas) + new Vector2(gas.Size + 5, 0);
        p.Velocity = Vector2.Zero;
        for (int i = 0; i < 60 * 8; i++) Fuel.Skim(sim, 1f / 60);
        Assert.True(Fuel.Have(sim) >= 1.9f);
        float had = Fuel.Have(sim);
        p.Velocity = new Vector2(50, 0);
        Assert.Equal(-1, Fuel.Skim(sim, 1f));
        Assert.Equal(had, Fuel.Have(sim));
    }

    [Fact]
    public void Fuel_BeaconJumpNeedsFuel_GodModeFree()
    {
        var sim = World();
        sim.PlayerShipId = sim.Spawn(sim.BasicDesign!, Vector2.Zero).Id;
        int here = sim.CurrentSystem.Id, there = sim.Galaxy.Neighbors(here).First();
        sim.Mech.Beacons.Add(here); sim.Mech.Beacons.Add(there);
        sim.Credits = 5000;
        Assert.Equal(TradeResult.NoFuel, Round21.CanBeaconJump(sim, there));
        sim.PlayerShip!.AddCargo(Fuel.Good, 3);
        Assert.Equal(TradeResult.Ok, Round21.BeaconJump(sim, there));
        Assert.Equal(1f, Fuel.Have(sim), 3);
        Assert.False(Fuel.TryPay(sim, 2));
        sim.Mech.God = true;
        Assert.True(Fuel.TryPay(sim, 2));
    }

    [Fact]
    public void Deposits_RegrowDaily_NeverAboveStart()
    {
        var sim = World();
        var a = sim.Galaxy.Systems.SelectMany(x => x.Asteroids).First();
        a.Amount = 0;
        Deposits.OnNewDay(sim);
        Assert.Equal(a.StartAmount * Deposits.DailyShare, a.Amount, 3);
        for (int d = 0; d < 40; d++) Deposits.OnNewDay(sim);
        Assert.Equal(a.StartAmount, a.Amount, 3);
    }

    [Fact]
    public void RemoteReport_WaitsForGateOrStation()
    {
        var sim = World();
        var st = sim.Stations[0];
        sim.PlayerShipId = sim.Spawn(sim.BasicDesign!, st.Position + new Vector2(800, 800)).Id;
        Assert.False(RemoteNews.InNetwork(sim));
        sim.Mech.LastRemote = "won|X|3|0";
        RemoteNews.Step(sim);
        Assert.Null(sim.Mech.LastRemote);
        Assert.Single(sim.Mech.PendingReports);
        sim.Mech.LastRemote = "alert|X|4"; // yardım çağrısı anında gelir
        RemoteNews.Step(sim);
        Assert.Equal("alert|X|4", sim.Mech.LastRemote);
        sim.Mech.LastRemote = null;
        var p = sim.PlayerShip!;
        p.Position = st.Position + new Vector2(st.Def.Radius * 0.9f, 0); p.Velocity = Vector2.Zero;
        sim.Update(1.0 / 60);
        Assert.True(RemoteNews.InNetwork(sim));
        RemoteNews.Step(sim);
        Assert.Equal("won|X|3|0", sim.Mech.LastRemote);
        Assert.Empty(sim.Mech.PendingReports);
    }

    [Fact]
    public void EventFrequency_IsPartOfDifficulty()
    {
        var d = Difficulty.Clamp(new DifficultyData(EventFrequency: 10f));
        Assert.Equal(3f, d.EventFrequency);
        Assert.Equal(1f, Difficulty.Normal.EventFrequency);
    }

    [Fact]
    public void BattleEvent_FiresAtMostOncePerBattle()
    {
        int fired = 0;
        for (int seed = 0; seed < 12; seed++)
        {
            var sim = World();
            sim.PlayerShipId = sim.Spawn(sim.BasicDesign!, Vector2.Zero).Id;
            var p = sim.PlayerShip!;
            for (int i = 0; i < 4; i++) sim.Spawn(sim.BasicDesign!, p.Position + new Vector2(40 + i * 6, 0), 0, 1, AiKind.Pirate);
            sim.Battle = new BattleState { System = sim.CurrentSystem.Id, Time = BattleEvents.At + 1, Kills0 = seed };
            int before = sim.Ships.Count;
            BattleEvents.Step(sim);
            Assert.True(sim.Battle.EventDone);
            if (sim.Ships.Count > before) { fired++; Assert.NotNull(sim.Mech.LastBattleEvent); }
            int after = sim.Ships.Count;
            BattleEvents.Step(sim);
            Assert.Equal(after, sim.Ships.Count);
        }
        Assert.InRange(fired, 1, 11);
    }

    [Fact]
    public void PriceTrend_RecordsDailyNearbyPrices_Capped()
    {
        var sim = World();
        var st = sim.Stations[0];
        var g = st.Market[0].Good;
        for (int d = 0; d < PriceTrend.Days + 5; d++) PriceTrend.OnNewDay(sim);
        var l = PriceTrend.Of(sim, st.Id, g);
        Assert.Equal(PriceTrend.Days, l.Count);
        st.Market[0].Stock = 1; // kıtlık: fiyat yükselir
        PriceTrend.OnNewDay(sim);
        Assert.True(PriceTrend.Change(PriceTrend.Of(sim, st.Id, g)) > 0.05f);
        Assert.True(sim.Mech.Trend.Count <= PriceTrend.MaxKeys);
    }
}
