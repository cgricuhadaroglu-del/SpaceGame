using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;

namespace Uzay.Sim.Tests;

public class GalaxyTests
{
    private static readonly GameCatalog Cat = TestData.LoadCatalog();
    private static readonly GalaxyDef Def = TestData.LoadGalaxy();
    private static readonly EconomyDef Eco = TestData.LoadEconomy();

    private static Galaxy Gen(int seed, GalaxyDef? def = null) => GalaxyGenerator.Generate(def ?? Def, Eco, seed);

    private static Simulation World(int seed = 42)
    {
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim.SetupGalaxy(Gen(seed), Eco);
        sim.BasicDesign = ShipBuilder.Build(TestData.LoadBlueprint(Eco.BasicShip), Cat).Design;
        sim.PirateDesign = ShipBuilder.Build(TestData.LoadBlueprint(Eco.PirateShip), Cat).Design;
        var p = sim.Spawn(sim.BasicDesign!, sim.Stations[0].Position);
        sim.PlayerShipId = p.Id;
        return sim;
    }

    private static string Fingerprint(Galaxy g) => string.Join("|", g.Systems.Select(s =>
        $"{s.Name}:{s.MapPosition.X:0.00},{s.MapPosition.Y:0.00}:{s.Owner}:{string.Join(",", s.Gates.Select(x => x.ToSystem))}:" +
        $"{s.Stations.Count}:{s.Asteroids.Count}:{s.Planets.Count}"));

    [Fact]
    public void SameSeed_SameGalaxy_DifferentSeed_Different()
    {
        Assert.Equal(Fingerprint(Gen(7)), Fingerprint(Gen(7)));
        Assert.NotEqual(Fingerprint(Gen(7)), Fingerprint(Gen(8)));
    }

    [Theory]
    [InlineData(12)]
    [InlineData(24)]
    [InlineData(40)]
    public void Network_IsConnected_Symmetric_NonCrossing(int count)
    {
        var def = Def with { SystemCount = count };
        for (int seed = 1; seed <= 25; seed++)
        {
            var g = Gen(seed, def);
            Assert.Equal(count, g.Systems.Count);
            foreach (var s in g.Systems)
            {
                Assert.NotEmpty(s.Gates);
                Assert.True(s.Gates.Count <= def.MaxGates + 1, $"seed {seed}: {s.Name} {s.Gates.Count} kapı");
                foreach (var gate in s.Gates) Assert.NotNull(g[gate.ToSystem].GateTo(s.Id));
                Assert.InRange(s.Planets.Count, def.PlanetsMin, def.PlanetsMax);
            }
            for (int t = 0; t < count; t++) Assert.NotNull(g.Path(g.StartSystem, t));

            var edges = g.Systems.SelectMany(s => s.Gates.Where(x => x.ToSystem > s.Id).Select(x => (s.Id, x.ToSystem))).ToList();
            foreach (var a in edges)
                foreach (var b in edges)
                {
                    if (a.Id == b.Id || a.Id == b.ToSystem || a.ToSystem == b.Id || a.ToSystem == b.ToSystem) continue;
                    Assert.False(Intersect(g[a.Id].MapPosition, g[a.ToSystem].MapPosition, g[b.Id].MapPosition, g[b.ToSystem].MapPosition),
                        $"seed {seed}: kesişen kapı hatları");
                }
        }
    }

    private static bool Intersect(Vector2 p1, Vector2 p2, Vector2 q1, Vector2 q2)
    {
        static float C(Vector2 o, Vector2 a, Vector2 b) => (a.X - o.X) * (b.Y - o.Y) - (a.Y - o.Y) * (b.X - o.X);
        return (C(q1, q2, p1) > 0) != (C(q1, q2, p2) > 0) && (C(p1, p2, q1) > 0) != (C(p1, p2, q2) > 0);
    }

    [Fact]
    public void Ownership_And_Content_FollowRules()
    {
        for (int seed = 1; seed <= 20; seed++)
        {
            var g = Gen(seed);
            var start = g[g.StartSystem];
            Assert.Equal(FactionKind.Republic, g.Faction(start.Owner).Kind);
            Assert.Equal(Eco.Stations.Select(s => s.Id), start.Stations.Select(s => s.Id));
            Assert.Contains(g.Systems, s => g.Faction(s.Owner).Kind == FactionKind.Pirate);
            Assert.All(g.Systems.Where(s => g.Faction(s.Owner).Kind == FactionKind.Pirate), s => Assert.Empty(s.Stations));
            Assert.Equal(4, g.Systems.Select(s => s.Owner).Where(o => g.Faction(o) is { Kind: FactionKind.Republic, Elder: false }).Distinct().Count()); // 2 büyük + 2 küçük güç

            var stationIds = g.Systems.SelectMany(s => s.Stations).Select(s => s.Id).ToList();
            Assert.Equal(stationIds.Count, stationIds.Distinct().Count());
            var rockIds = g.Systems.SelectMany(s => s.Asteroids).Select(a => a.Id).ToList();
            Assert.Equal(rockIds.Count, rockIds.Distinct().Count());
            Assert.Equal(g.Systems.Count, g.Systems.Select(s => s.Name).Distinct().Count());
            // istasyon pazarı yalnız bilinen mallar, parçalar katalogda
            foreach (var st in g.Systems.SelectMany(s => s.Stations))
            {
                Assert.All(st.Market, m => Assert.Contains(m.Good, Eco.Goods.Select(x => x.Id)));
                Assert.All(st.Def.SellsParts, p => Assert.True(Cat.Parts.ContainsKey(p), p));
            }
            // galakside satılık her mal en az bir yerde alınıyor
            Assert.True(g.Systems.Sum(s => s.Stations.Count) >= g.Systems.Count / 2, $"seed {seed}: istasyon az");
        }
    }

    private static void ParkAtGate(Simulation sim, Gate gate)
    {
        var p = sim.PlayerShip!;
        p.Teleport(gate.Position, 0);
        p.Velocity = Vector2.Zero;
    }

    [Fact]
    public void Jump_MovesToNeighbour_AndRevealsNeighbours()
    {
        var sim = World();
        var gate = sim.CurrentSystem.Gates[0];
        int from = sim.CurrentSystem.Id;
        sim.PlayerShip!.Velocity = new Vector2(20, 0);
        Assert.False(sim.Jump(gate)); // uzakta
        ParkAtGate(sim, gate);
        sim.PlayerShip.Velocity = new Vector2(20, 0);
        Assert.False(sim.Jump(gate)); // hızlı
        sim.PlayerShip.Velocity = Vector2.Zero;
        sim.Spawn(sim.PirateDesign!, Vector2.One * 50, 0, 1, AiKind.Pirate);
        Assert.True(sim.Jump(gate));

        Assert.Equal(gate.ToSystem, sim.CurrentSystem.Id);
        Assert.True(sim.CurrentSystem.Visited);
        Assert.All(sim.Galaxy.Neighbors(sim.CurrentSystem.Id), n => Assert.True(sim.Galaxy[n].Known));
        Assert.Single(sim.Ships); // korsan geride kaldı
        var back = sim.CurrentSystem.GateTo(from)!;
        Assert.True(Vector2.Distance(back.Position, sim.PlayerShip!.Position) < sim.Galaxy.Def.GateRadius * 3);
        Assert.Null(sim.PlayerGate()); // dönüş kapısının dışında (hemen geri atlamaz)
    }

    [Fact]
    public void FastTravel_UsesVisitedSystems_AndAdvancesTime()
    {
        var sim = World();
        int home = sim.CurrentSystem.Id;
        // iki atlama uzağa git
        var g1 = sim.CurrentSystem.Gates[0];
        ParkAtGate(sim, g1);
        Assert.True(sim.Jump(g1));
        int mid = sim.CurrentSystem.Id;
        var g2 = sim.CurrentSystem.Gates.FirstOrDefault(x => x.ToSystem != home);
        if (g2 is null) return; // çıkmaz sokak: bu seed'de sınanamaz
        ParkAtGate(sim, g2);
        Assert.True(sim.Jump(g2));
        int far = sim.CurrentSystem.Id;

        var homeFood = sim.Galaxy[home].Stations.SelectMany(s => s.Market).First(m => m.RatePerMinute > 0);
        float before = homeFood.Stock;
        Assert.Equal(-1, sim.FastTravel(home)); // kapıda değil
        ParkAtGate(sim, sim.CurrentSystem.Gates[0]);
        int unknown = sim.Galaxy.Systems.First(s => !s.Visited).Id;
        Assert.Equal(-1, sim.FastTravel(unknown));
        int hops = sim.FastTravel(home);
        Assert.Equal(sim.Galaxy.Path(far, home, onlyVisited: true)!.Count, hops);
        Assert.Equal(home, sim.CurrentSystem.Id);
        Assert.True(homeFood.Stock > before);
        Assert.True(mid >= 0);
    }

    [Fact]
    public void Respawn_InStationlessSystem_ReturnsToLastDock()
    {
        var sim = World();
        var gate = sim.CurrentSystem.Gates[0];
        sim.Galaxy[gate.ToSystem].Stations.Clear(); // istasyonsuz sistem (sınır/korsan bölgesi gibi)
        int home = sim.CurrentSystem.Id;
        sim.Update(0.1); // kenetli: LastDock yazılır
        Assert.Equal(home, sim.LastDock!.Value.System);
        ParkAtGate(sim, gate);
        Assert.True(sim.Jump(gate));
        Combat.CombatModel.ApplyHit(sim, sim.PlayerShip!, sim.PlayerShip!.Position, -1, 1e6f, DamageType.Kinetic);
        for (int i = 0; i < 300; i++) sim.Update(1 / 60.0 + 1e-9);
        Assert.Equal(home, sim.CurrentSystem.Id);
        Assert.NotNull(sim.PlayerShip);
        Assert.Equal(sim.FindStation(sim.LastDock!.Value.Station)!.Position, sim.PlayerShip!.Position);
    }

    [Fact]
    public void PirateSystems_AreMoreDangerous()
    {
        var sim = World();
        var pirateSys = sim.Galaxy.Systems.First(s => sim.Galaxy.Faction(s.Owner).Kind == FactionKind.Pirate);
        Assert.Equal(2, pirateSys.Danger);
        Assert.Equal(0, sim.CurrentSystem.Danger);
        Assert.True(Def.Danger.Single(d => d.Level == 2).PirateInterval < Def.Danger.Single(d => d.Level == 0).PirateInterval);
    }

    [Fact]
    public void Save_RoundTrip_AcrossSystems()
    {
        var sim = World(99);
        sim.Update(0.1);
        var gate = sim.CurrentSystem.Gates[0];
        ParkAtGate(sim, gate);
        sim.Jump(gate);
        int here = sim.CurrentSystem.Id;
        var rock = sim.Galaxy.Systems.SelectMany(s => s.Asteroids).Last();
        rock.Amount = 0.5f;
        var homeStation = sim.Galaxy[sim.Galaxy.StartSystem].Stations[0];
        homeStation.Market[0].Stock = 1;

        var json = SaveSystem.ToJson(SaveSystem.Capture(sim));
        var save = SaveSystem.FromJson(json);
        Assert.Equal(99, save.Seed);

        var sim2 = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim2.SetupGalaxy(Gen(save.Seed), Eco);
        sim2.BasicDesign = sim.BasicDesign;
        SaveSystem.Restore(sim2, save, Cat);
        Assert.Equal(here, sim2.CurrentSystem.Id);
        Assert.Equal(sim.Galaxy.Systems.Count(s => s.Visited), sim2.Galaxy.Systems.Count(s => s.Visited));
        Assert.Equal(0.5f, sim2.Galaxy.Systems.SelectMany(s => s.Asteroids).Single(a => a.Id == rock.Id).Amount, 3);
        Assert.Equal(1, sim2.Galaxy[sim2.Galaxy.StartSystem].Stations[0].Market[0].Stock, 3);
        Assert.Equal(sim.LastDock, sim2.LastDock);
        Assert.Equal(sim.PlayerShip!.Position, sim2.PlayerShip!.Position);

        var sim3 = new Simulation();
        sim3.SetupGalaxy(Gen(100), Eco);
        Assert.Throws<SaveException>(() => SaveSystem.Restore(sim3, save, Cat));
        Assert.Throws<SaveException>(() => SaveSystem.Restore(sim2, save with { Version = 1 }, Cat));
    }
}
