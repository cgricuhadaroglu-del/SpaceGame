using System.Linq;
using System.Numerics;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

public class RouteTests
{
    private static readonly GameCatalog Cat = TestData.LoadCatalog();
    private static readonly EconomyDef Eco = TestData.LoadEconomy();

    private static Simulation World()
    {
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim.SetupGalaxy(GalaxyGenerator.Generate(TestData.LoadGalaxy(), Eco, 42), Eco);
        sim.PiratesEnabled = false; sim.TrafficEnabled = false; sim.EventsEnabled = false;
        var p = sim.Spawn(ShipBuilder.Build(TestData.LoadBlueprint(Eco.BasicShip), Cat).Design!, sim.Stations[0].Position);
        sim.PlayerShipId = p.Id;
        return sim;
    }

    private static void JumpVia(Simulation sim, Gate gate)
    {
        var p = sim.PlayerShip!;
        p.Teleport(gate.Position, 0);
        p.Velocity = Vector2.Zero;
        Assert.True(sim.Jump(gate));
        sim.Update(1.0 / 60);
    }

    [Fact]
    public void Route_OnlyThroughVisited_AndGuidesToNextGate_UntilArrival()
    {
        var sim = World();
        var g = sim.Galaxy;
        int home = sim.CurrentSystem.Id;
        // iki atlama ötesi: başta komşunun komşusu bilinmez ya da geçilemez
        int mid = g.Neighbors(home).First();
        int far = g.Neighbors(mid).First(n => n != home && !g.Neighbors(home).Contains(n));
        Assert.Null(Route.Plan(sim, far)); // komşu ziyaret edilmedi: kapıları bilinmiyor
        Assert.True(Route.Set(sim, mid));
        Assert.Equal(mid, Route.NextGate(sim)!.ToSystem);
        Assert.Equal(1, Route.HopsLeft(sim));
        JumpVia(sim, Route.NextGate(sim)!);
        Assert.Null(sim.RouteTarget);
        Assert.True(sim.RouteArrived);
        // eve dön, artık orta sistem ziyaret edildi: uzak hedefe rota çıkar
        JumpVia(sim, sim.CurrentSystem.Gates.First(x => x.ToSystem == home));
        Assert.True(g[far].Known);
        var plan = Route.Plan(sim, far);
        Assert.NotNull(plan);
        Assert.Equal(new[] { mid, far }, plan!.ToArray());
        Assert.True(Route.Set(sim, far));
        var save = SaveSystem.Capture(sim, "t");
        Assert.Equal(far, save.RouteTarget);
    }

    [Fact]
    public void Route_ToHereOrUnknown_IsRejected()
    {
        var sim = World();
        Assert.False(Route.Set(sim, sim.CurrentSystem.Id));
        var unknown = sim.Galaxy.Systems.First(s => !s.Known);
        Assert.False(Route.Set(sim, unknown.Id));
        Assert.Null(sim.RouteTarget);
    }
}
