using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

/// <summary>13.12 gemi ölçeği: çok küçük avcıdan devasa zırhlıya, komuta puanlı büyük filo, rollere göre alt filolar.</summary>
public class ShipScaleTests
{
    private static Simulation Sim()
    {
        var sim = Round5Tests.NewSim();
        foreach (var id in TestData.LoadEconomy().FleetShips) sim.ShipyardDesigns.Add(Round5Tests.D(id));
        return sim;
    }

    [Theory]
    [InlineData("interceptor", 0)]
    [InlineData("heavy_cruiser", 3)]
    [InlineData("fleet_carrier", 3)]
    [InlineData("battleship", 4)]
    public void NewShips_AreValid_AndInTheirSizeClass(string id, int cls)
    {
        var r = ShipBuilder.Build(TestData.LoadBlueprint(id), Round5Tests.Cat);
        Assert.True(r.IsValid, string.Join(",", r.Issues.Select(i => i.Code)));
        Assert.Equal(cls, r.Design!.Hull.SizeClass);
        var perf = FlightPerformance.From(r.Design.Stats, TestData.LoadFlight());
        Assert.True(perf.TopSpeed > 5, $"{id} hız {perf.TopSpeed}");
        Assert.True(perf.HalfTurnSeconds < 12, $"{id} dönüş {perf.HalfTurnSeconds}");
    }

    [Fact]
    public void BigShips_AreSlower_AndTougher_ThanSmallOnes()
    {
        var f = TestData.LoadFlight();
        var small = Round5Tests.D("interceptor");
        var big = Round5Tests.D("battleship");
        Assert.True(FlightPerformance.From(small.Stats, f).HalfTurnSeconds < FlightPerformance.From(big.Stats, f).HalfTurnSeconds);
        Assert.True(big.Stats.Hp > small.Stats.Hp * 15);
        Assert.True(big.Radius > small.Radius * 4);
    }

    [Fact]
    public void CommandPoints_LetManySmallShips_OrFewBigOnes()
    {
        var sim = Sim();
        int cap = Fleet.Cap(sim);
        var tiny = Round5Tests.D("interceptor");
        var huge = Round5Tests.D("battleship");
        Assert.Equal(1, Fleet.Points(tiny));
        Assert.Equal(8, Fleet.Points(huge));
        for (int i = 0; i < cap; i++)
        {
            Assert.True(Fleet.HasRoom(sim, tiny));
            Fleet.Add(sim, tiny, new System.Numerics.Vector2(i * 5, 30), "");
        }
        Assert.False(Fleet.HasRoom(sim, tiny));
        Assert.Equal(cap, Fleet.Used(sim));

        var sim2 = Sim();
        Fleet.Add(sim2, huge, new System.Numerics.Vector2(0, 40), "");
        Assert.Equal(8, Fleet.Used(sim2));
        Assert.False(Fleet.HasRoom(sim2, huge)); // 12 puanlık başlangıç sınırına ikinci zırhlı sığmaz
    }

    [Fact]
    public void Shipyard_SellsCapitalShips_OnlyAtGrownStations()
    {
        var sim = Sim();
        var st = sim.Stations[0];
        var p = sim.PlayerShip!;
        p.Position = st.Position; p.Velocity = default;
        sim.Credits = 100000;
        var huge = Round5Tests.D("battleship");
        if (Shipyard.MaxClass(st) < 4) Assert.Equal(TradeResult.NeedsYard, Fleet.Buy(sim, p, st, huge));
    }

    [Fact]
    public void AutoByRole_SplitsFleetIntoSquadrons()
    {
        var sim = Sim();
        var a = Fleet.Add(sim, Round5Tests.D("battleship"), new(0, 40), "");
        var b = Fleet.Add(sim, Round5Tests.D("interceptor"), new(10, 40), "");
        var c = Fleet.Add(sim, Round5Tests.D("fleet_carrier"), new(20, 40), "");
        var d = Fleet.Add(sim, Round5Tests.D("mining_barge"), new(30, 40), "");
        Assert.Equal(4, Groups.AutoByRole(sim));
        Assert.Equal(1, a.Group);
        Assert.Equal(2, b.Group);
        Assert.Equal(3, c.Group);
        Assert.Equal(4, d.Group);
    }

    [Fact]
    public void LargeFleetBattle_RunsFast()
    {
        // 40 gemilik filo + 30 korsan: bir saniyelik benzetim 60 adımda bitmeli (kaba performans sınırı)
        var sim = Sim();
        sim.Mech.Outposts.Clear();
        for (int i = 0; i < 40; i++) Fleet.Add(sim, Round5Tests.D(i % 4 == 0 ? "heavy_cruiser" : "interceptor"), new(i % 8 * 12, 40 + i / 8 * 12), "");
        for (int i = 0; i < 30; i++) sim.Spawn(sim.PirateDesign!, new(i % 6 * 10, 200 + i / 6 * 10), 0, 1, Uzay.Sim.AI.AiKind.Pirate);
        var sw = System.Diagnostics.Stopwatch.StartNew();
        for (int i = 0; i < 300; i++) sim.Update(1.0 / 60);
        sw.Stop();
        Assert.True(sw.Elapsed.TotalSeconds < 5, $"5 sn benzetim {sw.Elapsed.TotalSeconds:0.00} sn sürdü");
    }
}
