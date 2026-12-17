using System.Numerics;
using Uzay.Sim.World;

namespace Uzay.Sim.Tests;

public sealed class WatchApproachTests
{
    [Fact]
    public void EvenACrowdedRelayHasRoomForTheEntireApproachRing()
    {
        var sim = Round5Tests.NewSim();
        var system = sim.CurrentSystem;
        var home = system.Stations[0].Position;
        Assert.True(LastWatch.Accept(sim));
        // Cover all 32 candidates and the old unchecked fallback.
        for (int i = 0; i < 32; i++)
        {
            float a = MathF.Tau * i / 32;
            system.Gates.Add(new Gate { Id = $"blocked{i}", Position = home + 64 * new Vector2(MathF.Cos(a),MathF.Sin(a)) });
        }
        system.Gates.Add(new Gate { Id = "far", Position = home + 174 * Vector2.Normalize(home-system.StarPosition) });
        Check(sim);
    }

    static void Check(Simulation sim)
    {
        var target = LastWatch.Target(sim)!.Value;
        Assert.Equal(target, LastWatch.Target(sim));
        var sys = sim.CurrentSystem;
        Assert.True(Vector2.Distance(target,sys.StarPosition) >= 100);
        foreach (var port in sys.Stations)
            Assert.True(Vector2.Distance(target,port.Position) >= port.Def.Radius + LastWatch.Radius, sys.Name+" / "+port.Id);
        foreach (var gate in sys.Gates)
            Assert.True(Vector2.Distance(target,gate.Position) >= sim.Galaxy.Def.GateRadius + LastWatch.Radius, gate.Id);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void SignalPayloadAndRescueDoNotOverlapStationApproaches(bool tow)
    {
        var eco = TestData.LoadEconomy();
        var def = TestData.LoadGalaxy();
        var design = Round5Tests.D(eco.BasicShip);
        int visited = 0;
        for (int seed = 1; seed <= 16; seed++)
        {
            var sim = new Simulation(TestData.LoadFlight(),TestData.LoadCombat());
            sim.SetupGalaxy(GalaxyGenerator.Generate(def,eco,seed),eco);
            sim.PlayerShipId = sim.Spawn(design,Vector2.Zero).Id;
            foreach (var system in sim.Galaxy.Systems.Where(s=>s.Stations.Count>0))
            {
                sim.DebugEnterSystem(system.Id,system.Stations[0].Position);
                system.Visited=true;
                sim.MainStory.Counters.Clear();
                if (!LastWatch.HasPort(sim)) continue;
                Assert.True(LastWatch.Accept(sim));
                Check(sim);
                sim.PlayerShip!.Teleport(LastWatch.Target(sim)!.Value,0);
                Assert.True(LastWatch.Choose(sim,tow));
                Check(sim);
                sim.PlayerShip.Teleport(LastWatch.Target(sim)!.Value,0);
                Assert.True(LastWatch.Recover(sim));
                Assert.True(LastWatch.ToggleDetour(sim));
                Check(sim);
                visited++;
            }
        }
        Assert.True(visited > 16);
    }
}
