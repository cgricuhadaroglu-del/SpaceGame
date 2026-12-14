using System.Numerics;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;

namespace Uzay.Sim.World;

public enum TradeResult { Ok, NotDocked, NoMarket, NotEnoughCredits, NotEnoughStock, NotEnoughCargo, NotEnoughSpace, NotSold, NoSpace, WagesOwed, Wanted, NeedsTrust, NeedsResearch, NeedsYard, Busy, NoFuel }

/// <summary>
/// Basit arz-talep fiyatı ve alım-satım (dilim). Fiyat = taban × (hedef stok / stok)^0.6, sınırlı.
/// Stok az → pahalı, çok → ucuz. İstasyonlar dakikada üretir/tüketir.
/// </summary>
public static class Economy
{
    public const float Elasticity = 0.45f;
    public const float MinFactor = 0.6f;
    public const float MaxFactor = 1.9f;

    public static float MidPrice(GoodDef good, MarketEntry m)
    {
        float ratio = m.Target / MathF.Max(m.Stock, 1f);
        return good.BasePrice * Math.Clamp(MathF.Pow(ratio, Elasticity), MinFactor, MaxFactor);
    }

    /// <summary>Oyuncunun ödediği (istasyonun sattığı) birim fiyat.</summary>
    public static float BuyPrice(Simulation sim, Station st, string good) =>
        st.Entry(good) is { } m ? MidPrice(sim.Good(good), m) * (1 + sim.Economy.Spread) * Reputation.BuyFactor(sim) : float.NaN;

    /// <summary>Oyuncunun aldığı (istasyonun ödediği) birim fiyat.</summary>
    public static float SellPrice(Simulation sim, Station st, string good) =>
        st.Entry(good) is { } m ? MidPrice(sim.Good(good), m) * (1 - sim.Economy.Spread) * Reputation.SellFactor(sim) * Captain.SellFactor(sim) * TechWeb.SellFactor(sim) : float.NaN;

    public static TradeResult Buy(Simulation sim, Ship ship, Station st, string good, int amount)
    {
        if (sim.DockedStation(ship) != st) return TradeResult.NotDocked;
        if (Law.Refused(sim)) return TradeResult.Wanted;
        var m = st.Entry(good);
        if (m is null) return TradeResult.NoMarket;
        if (m.Stock < amount) return TradeResult.NotEnoughStock;
        if (ship.CargoFree < amount) return TradeResult.NotEnoughSpace;
        float cost = 0;
        // birim birim: büyük alım fiyatı yükseltir
        for (int i = 0; i < amount; i++)
        {
            cost += MidPrice(sim.Good(good), m) * (1 + sim.Economy.Spread) * Reputation.BuyFactor(sim);
            m.Stock -= 1;
        }
        if (cost > sim.Credits)
        {
            m.Stock += amount;
            return TradeResult.NotEnoughCredits;
        }
        sim.Credits -= cost;
        ship.AddCargo(good, amount);
        Reputation.OnTrade(sim, cost);
        StationGrowth.OnTrade(sim, st, amount);
        return TradeResult.Ok;
    }

    public static TradeResult Sell(Simulation sim, Ship ship, Station st, string good, int amount)
    {
        if (sim.DockedStation(ship) != st) return TradeResult.NotDocked;
        if (Law.Refused(sim)) return TradeResult.Wanted;
        var m = st.Entry(good);
        if (m is null) return TradeResult.NoMarket;
        if (ship.CargoOf(good) < amount - 0.001f) return TradeResult.NotEnoughCargo;
        float income = 0;
        for (int i = 0; i < amount; i++)
        {
            m.Stock += 1;
            income += MidPrice(sim.Good(good), m) * (1 - sim.Economy.Spread) * Reputation.SellFactor(sim) * sim.Difficulty.Income;
        }
        sim.Credits += income;
        sim.GoodsSold += amount;
        Career.Add(sim, "trade_income", income);
        Reputation.OnTrade(sim, income);
        StationGrowth.OnTrade(sim, st, amount);
        ship.AddCargo(good, -amount);
        return TradeResult.Ok;
    }

    public static TradeResult BuyPart(Simulation sim, Ship ship, Station st, PartDef part)
    {
        if (sim.DockedStation(ship) != st) return TradeResult.NotDocked;
        if (!st.Def.SellsParts.Contains(part.Id)) return TradeResult.NoMarket;
        // Orun teknolojisi (görev 83): ya Orun güveni (tür yoluyla teknoloji, GDD) ya da araştırma
        if (part.Tags.Contains("orun")) { if (Research.PartLocked(sim, part.Id) && Reputation.Get(sim, "orun") < Reputation.OrunPartTrust) return TradeResult.NeedsTrust; }
        else if (Research.PartLocked(sim, part.Id)) return TradeResult.NeedsResearch; // kademe kilidi
        if (part.Unique) return TradeResult.NoMarket;
        if (part.Price > sim.Credits) return TradeResult.NotEnoughCredits;
        sim.Credits -= part.Price;
        sim.Inventory[part.Id] = sim.Inventory.GetValueOrDefault(part.Id) + 1;
        return TradeResult.Ok;
    }

    public static TradeResult SellPart(Simulation sim, Ship ship, Station st, PartDef part)
    {
        if (sim.DockedStation(ship) != st) return TradeResult.NotDocked;
        if (sim.Inventory.GetValueOrDefault(part.Id) <= 0) return TradeResult.NotSold;
        sim.Inventory[part.Id]--;
        sim.Credits += part.Price * sim.Economy.PartResale;
        return TradeResult.Ok;
    }

    /// <summary>İstasyon üretimi/tüketimi (her adım).</summary>
    public static void StepStations(Simulation sim, float dt) => StepStations(sim.Stations, dt);

    public static void StepStations(IEnumerable<Station> stations, float dt)
    {
        foreach (var st in stations)
        {
            foreach (var m in st.Market)
            {
                m.Stock += m.RatePerMinute * StationGrowth.RateFactor(st) * dt / 60f;
                // stok sonsuza gitmesin: hedefin 0..4 katı
                m.Stock = Math.Clamp(m.Stock, 0, m.Target * 4);
            }
            foreach (var r in st.Def.Recipes) RunRecipe(st, r, dt * StationGrowth.RateFactor(st));
        }
    }

    /// <summary>Tarifi dt kadar çalıştır: girdiye ve çıktı deposuna göre kesirli tur.</summary>
    public static float RunRecipe(Station st, RecipeDef r, float dt)
    {
        float cycles = dt / MathF.Max(0.1f, r.Seconds);
        foreach (var (g, n) in r.In)
        {
            var m = st.Entry(g);
            if (m is null || n <= 0) return 0;
            cycles = MathF.Min(cycles, m.Stock / n);
        }
        foreach (var (g, n) in r.Out)
        {
            var m = st.Entry(g);
            if (m is null || n <= 0) continue;
            cycles = MathF.Min(cycles, MathF.Max(0, m.Target * 4 - m.Stock) / n);
        }
        if (cycles <= 0) return 0;
        foreach (var (g, n) in r.In) st.Entry(g)!.Stock -= n * cycles;
        foreach (var (g, n) in r.Out) if (st.Entry(g) is { } m) m.Stock += n * cycles;
        return cycles;
    }
}

/// <summary>Madencilik lazeri (karar 365'in dilim hali): yakındaki asteroide kilitlenir, kargoya aktarır.</summary>
/// <summary>
/// İstasyonda onarım (karar 318'in basit hali): gövde ve hasarlı/kopmuş parçalar kredi karşılığı
/// tek seferde onarılır. Modül seçerek, malzeme ve süreyle onarım sonra.
/// </summary>
public static class Repair
{
    /// <summary>Gövde puanı başına ücret.</summary>
    public const float PerHullPoint = 2f;
    /// <summary>Kopmuş parçanın fiyatının bu oranı; hasarlı parça kaybettiği can oranıyla.</summary>
    public const float PartFactor = 0.3f;

    public static float Cost(Ship ship)
    {
        float cost = (ship.HullMax - ship.HullHp) * PerHullPoint;
        for (int i = 0; i < ship.Design.Parts.Count; i++)
        {
            var def = ship.Design.Parts[i].Def;
            float lost = def.Hp > 0 ? 1f - Math.Clamp(ship.PartHp[i] / def.Hp, 0f, 1f) : 0f;
            cost += lost * def.Price * PartFactor * (1f + 0.1f * (def.Tier - 1)); // üst kademe onarımı pahalı (görev 318)
        }
        return MathF.Ceiling(cost);
    }

    /// <summary>Mühendis subay indirimiyle ücret.</summary>
    public static float Cost(Simulation sim, Ship ship) => MathF.Ceiling(Cost(ship) * Officers.RepairFactor(sim) * Captain.RepairFactor(sim));

    public static TradeResult Apply(Simulation sim, Ship ship, Station st)
    {
        if (sim.DockedStation(ship) != st) return TradeResult.NotDocked;
        if (Law.Refused(sim)) return TradeResult.Wanted;
        float cost = Cost(sim, ship);
        if (cost <= 0) return TradeResult.Ok;
        if (cost > sim.Credits) return TradeResult.NotEnoughCredits;
        sim.Credits -= cost;
        ship.RepairAll();
        return TradeResult.Ok;
    }
}

public static class Mining
{
    public const float Yield = 0.4f;

    public static void Step(Simulation sim, Ship ship, float dt)
    {
        ship.MiningTargetId = null;
        if (!ship.Control.Mine || !ship.PowerOk) return;

        float rate = 0, range = 0;
        Vector2 laserLocal = Vector2.Zero;
        var parts = ship.Design.Parts;
        for (int i = 0; i < parts.Count; i++)
        {
            if (parts[i].Def.Category != PartCategory.MiningLaser || !ship.IsPartAlive(i)) continue;
            rate += parts[i].Def.MineRate;
            if (parts[i].Def.Range > range) { range = parts[i].Def.Range; laserLocal = ship.Design.PartCenterLocal(i); }
        }
        if (rate <= 0) return;
        rate *= Lore.MineFactor(sim) * SystemTraits.MineFactor(sim) * Yield * TechWeb.MineFactor(sim, ship); // sıkı ekonomi (oynama notu 13.12 19:27Z: para kolay) // Kırık Halka (görev 60)

        var origin = ship.Position + FlightModel.Rotate(laserLocal, ship.Angle);
        Asteroid? best = null;
        float bestD = float.MaxValue;
        foreach (var a in sim.Asteroids)
        {
            if (a.Amount <= 0) continue;
            float d = Vector2.Distance(origin, a.Position) - a.Radius;
            if (d <= range && d < bestD) { bestD = d; best = a; }
        }
        if (best is null) return;

        ship.MiningTargetId = best.Id;
        rate += RoleGear.DrillBonus(ship, best) * Yield;
        float take = MathF.Min(MathF.Min(rate * ship.CrewFactor * dt, best.Amount), ship.CargoFree);
        if (take <= 0) return; // ambar dolu
        best.Amount -= take;
        ship.AddCargo(best.Good, take);
        if (ship.Id == sim.PlayerShipId) Career.Add(sim, "mined", take);
        if (ship.Id == sim.PlayerShipId) Fragments(sim, ship, best, take);
    }

    /// <summary>Her FragmentEvery birim kazıda bir zengin parça kopar (karar 365: kazı + parçacık + ambar kararı).
    /// Parça kayanın yan tarafına savrulur; toplamak için yanından geçmek ve ambarda yer gerekir.</summary>
    public const float FragmentEvery = 5f;
    public const float FragmentAmount = 2f;
    public const float FragmentLife = 45f;
    public const float FragmentBonusChance = 0.3f;

    private static void Fragments(Simulation sim, Ship ship, Asteroid rock, float take)
    {
        sim.MinedSinceFragment += take;
        if (sim.MinedSinceFragment < FragmentEvery) return;
        sim.MinedSinceFragment -= FragmentEvery;
        var rng = sim.FragmentRng;
        var toShip = ship.Position - rock.Position;
        var dir = toShip.LengthSquared() > 0.01f ? Vector2.Normalize(toShip) : Vector2.UnitX;
        // kayanın yan tarafına savrulur: toplamak için kısa bir manevra gerekir
        float ang = MathF.Atan2(dir.Y, dir.X) + (rng.NextDouble() < 0.5 ? -1 : 1) * (1.3f + (float)rng.NextDouble() * 0.8f);
        var pos = rock.Position + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * (rock.Radius + 4f);
        // cevherden kopan parça bazen kristal damarı taşır
        string good = rock.Good == "iron_ore" && sim.Economy.Goods.Any(g => g.Id == "crystal") && rng.NextDouble() < FragmentBonusChance ? "crystal" : rock.Good;
        sim.CurrentSystem.Wrecks.Add(new Wreck
        {
            Id = sim.NextWreckId++, Position = pos, Cargo = new Dictionary<string, float> { [good] = FragmentAmount },
            Life = FragmentLife, Fragment = true,
        });
        sim.FragmentsSpawned++;
    }
}

/// <summary>İstasyonda mermi ikmali (GDD MVP lojistik). Mermi başı sabit fiyat.</summary>
public static class Resupply
{
    public const float PricePerRound = 1.5f;

    public static float Cost(Ship ship) => MathF.Ceiling((ship.AmmoMax - ship.Ammo) * PricePerRound);

    public static TradeResult Apply(Simulation sim, Ship ship, Station st)
    {
        if (sim.DockedStation(ship) != st) return TradeResult.NotDocked;
        if (Law.Refused(sim)) return TradeResult.Wanted;
        int need = ship.AmmoMax - ship.Ammo;
        if (need <= 0) return TradeResult.Ok;
        int afford = (int)MathF.Min(need, MathF.Floor(sim.Credits / PricePerRound));
        if (afford <= 0) return TradeResult.NotEnoughCredits;
        sim.Credits -= MathF.Ceiling(afford * PricePerRound);
        ship.Ammo += afford;
        return TradeResult.Ok;
    }
}
