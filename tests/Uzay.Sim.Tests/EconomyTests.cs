using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;

namespace Uzay.Sim.Tests;

public class EconomyTests
{
    private static readonly GameCatalog Cat = TestData.LoadCatalog();
    private static ShipDesign Design(string id) => ShipBuilder.Build(TestData.LoadBlueprint(id), Cat).Design!;

    private static (Simulation sim, Flight.Ship player) World()
    {
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        var eco = TestData.LoadEconomy();
        sim.SetupWorld(eco);
        sim.BasicDesign = Design(eco.BasicShip);
        sim.PirateDesign = Design(eco.PirateShip);
        var st = sim.FindStation(eco.StartStation)!;
        var p = sim.Spawn(sim.BasicDesign, st.Position);
        sim.PlayerShipId = p.Id;
        return (sim, p);
    }

    private static void Run(Simulation sim, double seconds)
    {
        int frames = (int)Math.Round(seconds * 60);
        for (int i = 0; i < frames; i++) sim.Update(SimClock.StepSeconds + 1e-9);
    }

    [Fact]
    public void EconomyData_IsConsistent()
    {
        var eco = TestData.LoadEconomy();
        var goods = eco.Goods.Select(g => g.Id).ToHashSet();
        foreach (var st in eco.Stations)
        {
            Assert.All(st.Market, m => Assert.Contains(m.Good, goods));
            Assert.All(st.SellsParts, p => Assert.True(Cat.Parts.ContainsKey(p), p));
        }
        Assert.All(eco.Fields.SelectMany(f => f.Goods), g => Assert.Contains(g.Good, goods));
        Assert.Contains(eco.BasicShip, TestData.BlueprintIds);
        Assert.Contains(eco.StartStation, eco.Stations.Select(s => s.Id));
        Assert.All(Cat.Parts.Values, p => Assert.True(p.Price > 0, p.Id + " fiyatsız"));
    }

    [Fact]
    public void Price_RisesWhenStockIsLow()
    {
        var g = new GoodDef { Id = "x", BasePrice = 10 };
        float low = Economy.MidPrice(g, new MarketEntry { Good = "x", Stock = 10, Target = 80 });
        float normal = Economy.MidPrice(g, new MarketEntry { Good = "x", Stock = 80, Target = 80 });
        float high = Economy.MidPrice(g, new MarketEntry { Good = "x", Stock = 300, Target = 80 });
        Assert.Equal(10f, normal, 3);
        Assert.True(low > normal && normal > high);
    }

    [Fact]
    public void TradeRoute_IsProfitable()
    {
        // Yemek: karakolda ucuz, dökümhanede pahalı olmalı (dilimin ticaret döngüsü)
        var (sim, _) = World();
        var a = sim.FindStation("station_outpost")!;
        var b = sim.FindStation("station_forge")!;
        Assert.True(Economy.SellPrice(sim, b, "food") > Economy.BuyPrice(sim, a, "food") * 1.3f);
        Assert.True(Economy.SellPrice(sim, b, "iron_ore") > Economy.SellPrice(sim, a, "iron_ore"));
    }

    [Fact]
    public void BuyAndSell_MoveCreditsCargoAndStock()
    {
        var (sim, p) = World();
        var st = sim.FindStation("station_outpost")!;
        float c0 = sim.Credits, s0 = st.Entry("food")!.Stock;
        Assert.Equal(TradeResult.Ok, Economy.Buy(sim, p, st, "food", 5));
        Assert.Equal(5, p.CargoOf("food"), 3);
        Assert.Equal(s0 - 5, st.Entry("food")!.Stock, 3);
        Assert.True(sim.Credits < c0);
        Assert.Equal(TradeResult.Ok, Economy.Sell(sim, p, st, "food", 5));
        Assert.Equal(0, p.CargoOf("food"), 3);
        Assert.True(sim.Credits < c0); // alış-satış farkı kaybettirir
    }

    [Fact]
    public void Trade_RespectsLimits()
    {
        var (sim, p) = World();
        var st = sim.FindStation("station_outpost")!;
        Assert.Equal(TradeResult.NotEnoughSpace, Economy.Buy(sim, p, st, "food", (int)p.CargoCapacity + 1));
        Assert.Equal(TradeResult.NotEnoughCargo, Economy.Sell(sim, p, st, "iron_ore", 1));
        Assert.Equal(TradeResult.NoMarket, Economy.Buy(sim, p, st, "crystal", 1));
        sim.Credits = 1;
        Assert.Equal(TradeResult.NotEnoughCredits, Economy.Buy(sim, p, st, "food", 3));
        p.Velocity = new Vector2(20, 0);
        Assert.Equal(TradeResult.NotDocked, Economy.Buy(sim, p, st, "food", 1));
    }

    [Fact]
    public void BuyPart_GoesToInventory()
    {
        var (sim, p) = World();
        var st = sim.FindStation("station_outpost")!;
        sim.Credits = 1000;
        Assert.Equal(TradeResult.Ok, Economy.BuyPart(sim, p, st, Cat.Parts["cargo_bay"]));
        Assert.Equal(1, sim.Inventory["cargo_bay"]);
        Assert.Equal(800, sim.Credits, 3);
        Assert.Equal(TradeResult.NoMarket, Economy.BuyPart(sim, p, st, Cat.Parts["turret"])); // burada satılmıyor
    }

    [Fact]
    public void Mining_FillsCargo_AndDepletesAsteroid()
    {
        var (sim, p) = World();
        var rock = sim.Asteroids.First();
        p.Teleport(rock.Position + new Vector2(-rock.Radius - 5, 0), 0);
        float a0 = rock.Amount;
        p.Control.Mine = true;
        Run(sim, 2);
        Assert.True(p.CargoUsed > 0.6f, $"kargo {p.CargoUsed}");
        Assert.True(sim.Asteroids.Sum(a => a.Amount) < sim.Asteroids.Sum(a => a.StartAmount));
        Run(sim, 30);
        Assert.True(p.CargoUsed <= p.CargoCapacity + 0.001f);
    }

    [Fact]
    public void Mining_NeedsALaser()
    {
        var (sim, _) = World();
        var bp = TestData.LoadBlueprint("heavy_hauler"); // madencilik lazeri yok
        var ship = sim.Spawn(ShipBuilder.Build(bp, Cat).Design!, sim.Asteroids[0].Position + new Vector2(6, 0));
        ship.Control.Mine = true;
        Run(sim, 2);
        Assert.Equal(0, ship.CargoUsed);
    }

    [Fact]
    public void StationsProduceAndConsume()
    {
        var (sim, _) = World();
        var b = sim.FindStation("station_forge")!;
        float alloy0 = b.Entry("alloy")!.Stock, food0 = b.Entry("food")!.Stock;
        Run(sim, 60);
        Assert.True(b.Entry("alloy")!.Stock > alloy0);
        Assert.True(b.Entry("food")!.Stock < food0);
    }

    [Fact]
    public void LosingShip_RespawnsAtNearestStation_WithoutCargo()
    {
        var (sim, p) = World();
        p.AddCargo("iron_ore", 5);
        p.Teleport(new Vector2(-150, -100), 0); // dökümhaneye yakın
        float credits = sim.Credits;
        Combat.CombatModel.ApplyHit(sim, p, p.Position, -1, 100_000, Data.DamageType.Kinetic);
        Run(sim, 0.1);
        Assert.Null(sim.PlayerShip);
        Run(sim, sim.Economy.RespawnDelay + 0.2);
        var np = sim.PlayerShip;
        Assert.NotNull(np);
        Assert.Equal(sim.FindStation("station_forge")!.Position, np!.Position);
        Assert.Equal(0, np.CargoUsed);
        Assert.Equal(credits, sim.Credits);
    }

    [Fact]
    public void Pirates_SpawnAwayFromStations_UpToMax()
    {
        var (sim, p) = World();
        Run(sim, 200); // istasyonda: korsan yok
        Assert.DoesNotContain(sim.Ships, s => s.Ai == AiKind.Pirate && s.Camp == 0);
        p.Teleport(new Vector2(110, 35), 0); // asteroit alanı
        // sürekli kalkan/gövde yenile ki oyuncu ölmesin
        for (int i = 0; i < 400; i++)
        {
            Run(sim, 1);
            if (sim.PlayerShip is { } pl) { pl.HullHp = pl.HullMax; pl.Teleport(new Vector2(110, 35), 0); }
            Assert.True(sim.Ships.Count(s => s.Ai == AiKind.Pirate && s.Camp == 0) <= sim.Economy.MaxPirates);
        }
        Assert.True(sim.PiratesKilled + sim.Ships.Count(s => s.Ai == AiKind.Pirate && s.Camp == 0) >= 1); // v0.72: korumalı başlangıç bölgesinde aynı anda tek başıboş korsan
    }

    [Fact]
    public void ReplacePlayerShip_KeepsPositionAndCargo()
    {
        var (sim, p) = World();
        p.AddCargo("food", 4);
        var pos = p.Position;
        var np = sim.ReplacePlayerShip(Design("heavy_hauler"));
        Assert.Equal(pos, np.Position);
        Assert.Equal(4, np.CargoOf("food"), 3);
        Assert.DoesNotContain(p, sim.Ships);
    }

    [Fact]
    public void QuickSupply_FuelIsSoldAtEveryStation_AndArmRefillsAmmo()
    {
        var (sim, p) = World();
        sim.Credits = 5000;
        foreach (var st in sim.Stations)
        {
            p.Teleport(st.Position, 0); p.Velocity = Vector2.Zero;
            Assert.Equal(st, sim.DockedStation(p));
            float fuel = p.CargoOf(Fuel.Good), c0 = sim.Credits;
            if (p.CargoFree < 1) continue;
            Assert.Equal(TradeResult.Ok, Resupply.BuyFuel(sim, p, st));
            Assert.Equal(fuel + 1, p.CargoOf(Fuel.Good), 3);
            Assert.True(sim.Credits < c0);
        }
        if (p.AmmoMax > 0)
        {
            p.Ammo = 0;
            Assert.Equal(TradeResult.Ok, Resupply.Arm(sim, p, sim.DockedStation(p)!));
            Assert.Equal(p.AmmoMax, p.Ammo);
        }
    }
}
