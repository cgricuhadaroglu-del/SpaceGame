using System.Numerics;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;

namespace Uzay.Sim.World;

public enum TradeResult { Ok, NotDocked, NoMarket, NotEnoughCredits, NotEnoughStock, NotEnoughCargo, NotEnoughSpace, NotSold, NoSpace, WagesOwed, Wanted, NeedsTrust, NeedsResearch, NeedsYard, Busy, NoFuel }

/// <summary>
/// Basit arz-talep fiyatı ve alım-satım (dilim). Fiyat = taban × (hedef stok / stok)^0.45, sınırlı.
/// Stok az → pahalı, çok → ucuz. İstasyonlar dakikada üretir/tüketir.
/// </summary>
public static class Economy
{
    public const float Elasticity = 0.45f;
    public const float MinFactor = 0.6f;
    public const float MaxFactor = 1.9f;

    public static float MidPrice(GoodDef good, MarketEntry m) => MidPrice(good.BasePrice, m.Target, m.Stock);

    private static float MidPrice(float basePrice, float target, float stock)
    {
        float ratio = target / MathF.Max(stock, 1f);
        return basePrice * Math.Clamp(MathF.Pow(ratio, Elasticity), MinFactor, MaxFactor);
    }

    private static StarSystem MarketSystem(Simulation sim, Station st)
    {
        if (sim.CurrentSystem.Stations.Contains(st)) return sim.CurrentSystem;
        foreach (var sys in sim.Galaxy.Systems)
            if (sys.Stations.Contains(st)) return sys;
        return sim.CurrentSystem;
    }

    // A reputation gain can lower the next asking price, including after a split sale.
    // Bound all stacked sale bonuses by the best possible ask in this market.
    private static float Factor(Simulation sim, StarSystem system, bool buy)
    {
        float bonus = Reputation.PriceBonus(sim, system);
        float ask = 1 + sim.Economy.Spread;
        if (buy) return ask * (1 - bonus);
        float bestAsk = Reputation.RepublicOf(sim, system) is null
            ? ask : ask * (1 - Reputation.Max * Reputation.PricePerPoint);
        float bid = (1 - sim.Economy.Spread) * (1 + bonus) * Captain.SellFactor(sim)
                    * TechWeb.SellFactor(sim) * sim.Difficulty.Income;
        return float.IsFinite(bid) ? MathF.Min(bid, bestAsk) : float.NaN;
    }

    /// <summary>Sonraki birimin fiyatı. Stokta kalmayan mal için de referans alış fiyatı gösterilir.</summary>
    public static float BuyPrice(Simulation sim, Station st, string good) =>
        st.Entry(good) is { } m ? UnitPrice(sim, MarketSystem(sim, st), m, true) : float.NaN;

    public static float SellPrice(Simulation sim, Station st, string good) =>
        st.Entry(good) is { } m ? UnitPrice(sim, MarketSystem(sim, st), m, false) : float.NaN;

    internal static float UnitPrice(Simulation sim, StarSystem system, MarketEntry m, bool buy) =>
        MidPrice(sim.Good(m.Good).BasePrice, m.Target, buy ? m.Stock : m.Stock + 1) * Factor(sim, system, buy);

    /// <summary>Yerel işlem toplamları. Stok değişmez. Geçersiz miktar veya yetersiz stok için NaN döner.</summary>
    public static float QuoteBuy(Simulation sim, Station st, string good, int amount) =>
        st.Entry(good) is { } m ? Quote(sim, st, m, amount, true) : float.NaN;

    public static float QuoteSell(Simulation sim, Station st, string good, int amount) =>
        st.Entry(good) is { } m ? Quote(sim, st, m, amount, false) : float.NaN;

    private static float Quote(Simulation sim, Station st, MarketEntry m, int amount, bool buy)
    {
        return Curve(m.Stock, m.Target, sim.Good(m.Good).BasePrice, Factor(sim, MarketSystem(sim, st), buy), amount, buy);
    }

    // A recorded bid includes the old sale multiplier. Later changes to the
    // remote market, captain or faction standing must not reprice that snapshot.
    internal static MarketDepth Snapshot(Simulation sim, StarSystem system, MarketEntry m) =>
        new(m.Stock, m.Target, sim.Good(m.Good).BasePrice, Factor(sim, system, false));

    internal static float Estimate(MarketDepth depth, int amount) =>
        Curve(depth.Stock, depth.Target, depth.BasePrice, depth.SellFactor, amount, false);

    private static float Curve(float stock, float target, float basePrice, float factor, int amount, bool buy)
    {
        // Above 2^24 a float can no longer account for individual units.
        const int unitLimit = 1 << 24;
        if (amount <= 0 || amount > unitLimit || !float.IsFinite(stock) || stock < 0 ||
            stock > unitLimit || (buy ? stock < amount : (double)stock + amount > unitLimit) ||
            !float.IsFinite(target) || target < 0 || !float.IsFinite(basePrice) || basePrice <= 0 ||
            !float.IsFinite(factor) || factor <= 0) return float.NaN;
        // Both directions visit the same stock levels in the same order. Selling
        // prices each item after its deposit and buying before its withdrawal.
        double first = buy ? (double)stock - amount + 1 : (double)stock + 1;
        double total = 0;
        for (int i = 0; i < amount; i++)
            total += MidPrice(basePrice, target, (float)(first + i)) * factor;
        return total > 0 && total <= float.MaxValue ? (float)total : float.NaN;
    }

    public static TradeResult Buy(Simulation sim, Ship ship, Station st, string good, int amount)
    {
        if (sim.DockedStation(ship) != st) return TradeResult.NotDocked;
        if (Law.Refused(sim)) return TradeResult.Wanted;
        var m = st.Entry(good);
        if (amount <= 0 || m is null) return TradeResult.NoMarket;
        if (m.Stock < amount) return TradeResult.NotEnoughStock;
        if (!(ship.CargoFree >= amount)) return TradeResult.NotEnoughSpace;
        float cost = Quote(sim, st, m, amount, true);
        if (!float.IsFinite(cost)) return TradeResult.NoMarket;
        float balance = sim.Credits - cost;
        if (!float.IsFinite(balance) || balance < 0 || balance >= sim.Credits)
            return TradeResult.NotEnoughCredits;
        sim.Credits = balance;
        m.Stock -= amount;
        ship.AddCargo(good, amount);
        Reputation.OnTrade(sim, cost);
        StationGrowth.OnTrade(sim, st, amount);
        if (ship == sim.PlayerShip) PriceBook.Record(sim, st);
        return TradeResult.Ok;
    }

    public static TradeResult Sell(Simulation sim, Ship ship, Station st, string good, int amount)
    {
        if (sim.DockedStation(ship) != st) return TradeResult.NotDocked;
        if (Law.Refused(sim)) return TradeResult.Wanted;
        var m = st.Entry(good);
        if (amount <= 0 || m is null) return TradeResult.NoMarket;
        float cargo = ship.CargoOf(good);
        if (!float.IsFinite(cargo) || cargo < amount - 0.001f) return TradeResult.NotEnoughCargo;
        float income = Quote(sim, st, m, amount, false);
        float balance = sim.Credits + income;
        if (!float.IsFinite(balance) || balance <= sim.Credits || sim.GoodsSold > int.MaxValue - amount ||
            !float.IsFinite(Career.Get(sim, "trade_income") + income)) return TradeResult.NoMarket;
        m.Stock += amount;
        sim.Credits = balance;
        sim.GoodsSold += amount;
        Career.Add(sim, "trade_income", income);
        Reputation.OnTrade(sim, income);
        StationGrowth.OnTrade(sim, st, amount);
        if (ship == sim.PlayerShip) PriceBook.Record(sim, st);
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
        foreach (var station in stations) StepStation(station, dt);
    }

    internal static void StepStation(Station st, float dt)
    {
        if (!float.IsFinite(dt) || dt <= 0) return;
        float elapsed = dt * StationGrowth.RateFactor(st);
        foreach (var m in st.Market)
            m.Stock = Math.Clamp(m.Stock + m.RatePerMinute * elapsed / 60f, 0, m.Target * 4);
        // Recipe order is significant. Newly refined material is available
        // to downstream processes at this station during the same step.
        foreach (var recipe in st.Def.Recipes) RunRecipe(st, recipe, elapsed);
    }

    public enum Limit { None, Input, Storage, Invalid }
    public readonly record struct Run(float Cycles, Limit Reason, string? Good = null);

    // Plan a fractional run before touching any input. Missing by-product
    // storage must never destroy materials or create a partial transaction.
    public static Run Production(Station st, RecipeDef r, float dt)
    {
        if (!float.IsFinite(dt) || dt <= 0 || !float.IsFinite(r.Seconds) || r.Seconds <= 0 ||
            r.In.Count == 0 || r.Out.Count == 0) return new(0, Limit.Invalid);
        var result = new Run(dt / MathF.Max(.1f, r.Seconds), Limit.None);
        foreach (var (g,n) in r.In)
        {
            var m = st.Entry(g);
            if (m == null || !float.IsFinite(n) || n <= 0 || !float.IsFinite(m.Stock) || m.Stock < 0)
                return new(0, Limit.Invalid, g);
            float available = m.Stock / n;
            if (available < result.Cycles) result = new(available, Limit.Input, g);
        }
        foreach (var (g,n) in r.Out)
        {
            var m = st.Entry(g);
            if (m == null || !float.IsFinite(n) || n <= 0 || !float.IsFinite(m.Stock) || m.Stock < 0 ||
                !float.IsFinite(m.Target * 4) || m.Target < 0)
                return new(0, Limit.Invalid, g);
            float space = MathF.Max(0, m.Target * 4 - m.Stock) / n;
            if (space < result.Cycles) result = new(space, Limit.Storage, g);
        }
        return result;
    }

    public static float RunRecipe(Station st, RecipeDef r, float dt)
    {
        float cycles = Production(st, r, dt).Cycles;
        if (cycles <= 0) return 0;
        foreach (var (g,n) in r.In)
        {
            var m = st.Entry(g)!;
            m.Stock = MathF.Max(0, m.Stock - n * cycles);
        }
        foreach (var (g,n) in r.Out)
        {
            var m = st.Entry(g)!;
            m.Stock = MathF.Min(m.Target * 4, m.Stock + n * cycles);
        }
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
        var previous = best.Amount;
        var before = AsteroidGrid.Remaining(best);
        best.Amount -= take;
        ship.AddCargo(best.Good, take);
        sim.Extraction.Mined(best, ship.Id, before, previous);
        if (ship.Id == sim.PlayerShipId) Career.Add(sim, "mined", take);
        if (ship.Id == sim.PlayerShipId) Fragments(sim, ship, best, take, AsteroidGrid.Contact(best, before));
    }

    /// <summary>Her FragmentEvery birim kazıda bir zengin parça kopar (karar 365: kazı + parçacık + ambar kararı).
    /// Parça kayanın yan tarafına savrulur; toplamak için yanından geçmek ve ambarda yer gerekir.</summary>
    public const float FragmentEvery = 5f;
    public const float FragmentAmount = 2f;
    public const float FragmentLife = 45f;
    public const float FragmentBonusChance = 0.3f;

    private static void Fragments(Simulation sim, Ship ship, Asteroid rock, float take, Vector2 contact)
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
        sim.Extraction.Record(ExtractionKind.Release, ship.Id, sim.CurrentSystem.Wrecks[^1].Id,
            good, contact, pos, FragmentAmount);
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

    // ---- hızlı ikmal şeridi (15.12, kullanıcı: "hiçbir başlangıçta mermi ve enerjiyi bulamadım")
    /// <summary>Pazarında yakıt olmayan istasyonun hizmet fiyatı çarpanı.</summary>
    public const float FuelServiceMarkup = 1.25f;

    /// <summary>Filodaki eksik füzelerin tutarı (liman ikmali).</summary>
    public static float MissileCost(Simulation sim)
    {
        float c = 0;
        foreach (var s in sim.Ships)
            if (!s.Destroyed && (s.Id == sim.PlayerShipId || s.Ai == AI.AiKind.Wingman)) c += MathF.Max(0, Missiles.Max(sim, s) - s.Missiles) * Missiles.RestockPrice(s);
        return c;
    }

    /// <summary>Mermi ve füzeyi birlikte doldurur (paranın yettiği kadar).</summary>
    public static TradeResult Arm(Simulation sim, Ship ship, Station st)
    {
        if (sim.DockedStation(ship) != st) return TradeResult.NotDocked;
        if (Law.Refused(sim)) return TradeResult.Wanted;
        float before = sim.Credits; int ammo = ship.Ammo;
        var r = Apply(sim, ship, st);
        var (n, _) = Missiles.Restock(sim);
        return ship.Ammo > ammo || n > 0 || sim.Credits < before ? TradeResult.Ok : r == TradeResult.Ok && Cost(ship) + MissileCost(sim) <= 0 ? TradeResult.Ok : TradeResult.NotEnoughCredits;
    }

    /// <summary>Bir birim yakıtın bu istasyondaki fiyatı: pazarda varsa pazar fiyatı, yoksa hizmet fiyatı (her istasyon yakıt verir).</summary>
    public static float FuelPrice(Simulation sim, Station st) =>
        st.Entry(Fuel.Good) is { Stock: >= 1 } ? Economy.BuyPrice(sim, st, Fuel.Good) : MathF.Ceiling(sim.Good(Fuel.Good).BasePrice * FuelServiceMarkup * Reputation.BuyFactor(sim));

    public static TradeResult BuyFuel(Simulation sim, Ship ship, Station st, int amount = 1)
    {
        if (sim.DockedStation(ship) != st) return TradeResult.NotDocked;
        if (Law.Refused(sim)) return TradeResult.Wanted;
        if (st.Entry(Fuel.Good) is { } m && m.Stock >= amount) return Economy.Buy(sim, ship, st, Fuel.Good, amount);
        if (ship.CargoFree < amount) return TradeResult.NotEnoughSpace;
        float cost = FuelPrice(sim, st) * amount;
        if (cost > sim.Credits) return TradeResult.NotEnoughCredits;
        sim.Credits -= cost;
        ship.AddCargo(Fuel.Good, amount);
        return TradeResult.Ok;
    }
}
