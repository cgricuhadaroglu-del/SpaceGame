using System.Linq;
using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

public class DefenseTests
{
    private static readonly GameCatalog Cat = TestData.LoadCatalog();
    private static readonly EconomyDef Eco = TestData.LoadEconomy();

    private static (Simulation sim, Station st) World()
    {
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim.SetupGalaxy(GalaxyGenerator.Generate(TestData.LoadGalaxy(), Eco, 42), Eco);
        sim.PiratesEnabled = false; sim.TrafficEnabled = false; sim.EventsEnabled = false;
        sim.BasicDesign = ShipBuilder.Build(TestData.LoadBlueprint(Eco.BasicShip), Cat).Design!;
        sim.TowerDesign = ShipBuilder.Build(TestData.LoadBlueprint("defense_tower"), Cat).Design!;
        sim.PirateDesign = ShipBuilder.Build(TestData.LoadBlueprint("pirate_raider"), Cat).Design!;
        var st = sim.FindStation(Eco.StartStation) ?? sim.Stations[0];
        sim.PlayerShipId = sim.Spawn(sim.BasicDesign, st.Position + new Vector2(st.Def.Radius + 2, 0)).Id;
        sim.Update(1.0 / 60);
        return (sim, st);
    }

    private static void Dock(Simulation sim, Station st)
    {
        var p = sim.PlayerShip!;
        p.Teleport(st.Position + new Vector2(st.Def.Radius * 0.9f, 0), 0);
        p.Velocity = Vector2.Zero;
        sim.Update(1.0 / 60);
    }

    private static void Run(Simulation sim, float s) { for (int i = 0; i < (int)(s * 60); i++) sim.Update(1.0 / 60); }

    [Fact]
    public void TowerDesign_IsValid()
    {
        var r = ShipBuilder.Build(TestData.LoadBlueprint("defense_tower"), Cat);
        Assert.True(r.IsValid, string.Join(", ", r.Issues));
        Assert.True(r.Design!.Stats.PowerBalance >= 0);
    }

    [Fact]
    public void BuildTower_CostsCredits_SpawnsFixedTower_UpToThree()
    {
        var (sim, st) = World();
        Assert.True(Defense.CanHost(sim, sim.CurrentSystem));
        Dock(sim, st);
        Assert.Same(st, sim.DockedStation(sim.PlayerShip!));
        sim.Credits = 20000;
        Assert.Equal(TradeResult.Ok, Defense.BuildTower(sim, sim.PlayerShip!, st));
        Assert.Equal(20000 - Defense.TowerBaseCost, sim.Credits, 1);
        var t = Assert.Single(sim.Ships, s => s.Ai == AiKind.Tower);
        Assert.Equal(st.Id, t.TowerOf);
        var pos = t.Position;
        Run(sim, 2);
        Assert.Equal(pos, t.Position);
        Assert.Equal(TradeResult.Ok, Defense.BuildTower(sim, sim.PlayerShip!, st));
        Assert.Equal(TradeResult.Ok, Defense.BuildTower(sim, sim.PlayerShip!, st));
        Assert.Equal(TradeResult.NoSpace, Defense.BuildTower(sim, sim.PlayerShip!, st));
        Assert.Equal(3, sim.Ships.Count(s => s.Ai == AiKind.Tower));
    }

    [Fact]
    public void Towers_ShootPirates_AndRespawnOnReentry_LostTowerIsGone()
    {
        var (sim, st) = World();
        sim.Towers[st.Id] = 2;
        Defense.OnEnterSystem(sim);
        var towers = sim.Ships.Where(s => s.Ai == AiKind.Tower).ToList();
        Assert.Equal(2, towers.Count);
        var pirate = sim.Spawn(sim.PirateDesign!, towers[0].Position + new Vector2(20, 0), 0, 1, AiKind.Pirate);
        float hp = pirate.HullHp + pirate.PartHp.Sum();
        Run(sim, 3);
        Assert.True(pirate.Destroyed || pirate.HullHp + pirate.PartHp.Sum() < hp);
        // kuleyi yok et
        Combat.CombatModel.ApplyHit(sim, towers[1], towers[1].Position, -1, 1e6f, DamageType.Kinetic);
        sim.Update(1.0 / 60);
        Assert.Equal(1, Defense.Towers(sim, st.Id));
        // sistemden çıkıp dön: bir kule
        sim.DebugEnterSystem(sim.CurrentSystem.Id, sim.PlayerShip!.Position);
        Assert.Single(sim.Ships, s => s.Ai == AiKind.Tower);
    }

    [Fact]
    public void Raid_NearStation_DefeatingRaidersPays()
    {
        var (sim, st) = World();
        sim.PiratesEnabled = true;
        var hit = Defense.StartRaid(sim, 2, new System.Random(1));
        Assert.NotNull(sim.Raid);
        Assert.Equal(hit!.Id, sim.Raid!.StationId);
        Assert.True(sim.Raid.Raiders.Count >= 2);
        float cr = sim.Credits;
        foreach (var id in sim.Raid.Raiders.ToList())
        {
            var s = sim.Ships.First(x => x.Id == id);
            Combat.CombatModel.ApplyHit(sim, s, s.Position, -1, 1e6f, DamageType.Kinetic);
        }
        sim.Update(1.0 / 60); sim.Update(1.0 / 60);
        Assert.Null(sim.Raid);
        Assert.True(sim.LastRaid!.Repelled && sim.LastRaid.ByPlayer);
        Assert.True(sim.Credits >= cr + Defense.Reward - 1);
    }

    [Fact]
    public void Raid_TimeoutLootsStock()
    {
        var (sim, st) = World();
        sim.PiratesEnabled = true;
        var hit = Defense.StartRaid(sim, 1, new System.Random(1))!;
        float stock = hit.Market.Sum(m => m.Stock);
        // korsanları uzağa al ki savaş olmasın, süreyi bitir
        sim.Raid!.Timer = 0.01f;
        sim.Update(1.0 / 60);
        Assert.False(sim.LastRaid!.Repelled);
        Assert.True(hit.Market.Sum(m => m.Stock) < stock);
    }

    [Fact]
    public void Raid_FarAway_AutoResolves_TowersHelp()
    {
        var (sim, st) = World();
        sim.PiratesEnabled = true;
        sim.PlayerShip!.Teleport(st.Position + new Vector2(400, 0), 0);
        Defense.StartRaid(sim, 2, new System.Random(3));
        Assert.Null(sim.Raid);
        Assert.NotNull(sim.LastRaid);
        Assert.False(sim.LastRaid!.ByPlayer);
        Assert.Equal(Defense.BaseDefend, Defense.DefendChance(sim, st), 3);
        sim.Towers[st.Id] = 3;
        Assert.Equal(0.9f, Defense.DefendChance(sim, st), 3);
    }

    [Fact]
    public void Towers_SurviveSaveLoad()
    {
        var (sim, st) = World();
        sim.Towers[st.Id] = 2;
        var json = SaveSystem.ToJson(SaveSystem.Capture(sim));
        var (sim2, _) = World();
        sim2.TowerDesign = sim.TowerDesign;
        SaveSystem.Restore(sim2, SaveSystem.FromJson(json)!, Cat);
        Assert.Equal(2, Defense.Towers(sim2, st.Id));
        Assert.Equal(2, sim2.Ships.Count(s => s.Ai == AiKind.Tower));
    }
}
