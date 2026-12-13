using Uzay.Sim.Data;
using Uzay.Sim.Flight;

namespace Uzay.Sim.World;

/// <summary>
/// Parça dönüşümü (Cosmoteer C7, görev 669-684): parça pazarı ya da tersanesi olan istasyonda ambardaki temel parçayı
/// bir varyanta çevir. Bedel = fiyat farkı + temel fiyatın %25'i işçilik (en az 100). Kalıntı varyantları dönüştürülemez;
/// yalnız taranan anomalilerden (%30) ve ileride terk edilmiş gemilerden düşer.
/// </summary>
public static class PartRefit
{
    public const float Labor = 0.25f, MinCost = 100f, RelicChance = 0.3f;

    /// <summary>Kalıntı düşebilecek temel parçalar (T1-T3, katalogda "@relic" varyantı olanlar; test doğrular).</summary>
    public static readonly string[] RelicPool =
    {
        "cannon_t2", "cannon_t3", "laser_t2", "laser_t3", "ion_cannon", "flak_t3", "missile_t3", "torpedo_launcher",
        "turret", "turret_heavy", "turret_light_t3", "reactor_small", "shield_t2", "shield_t3", "engine_medium_t3", "engine_large",
    };

    public static bool Service(Station st) => st.Def.SellsParts.Count > 0 || Shipyard.MaxClass(st) > 0;

    public static float Cost(PartDef baseDef, PartDef variant) =>
        MathF.Max(MinCost, variant.Price - baseDef.Price + baseDef.Price * Labor);

    public static TradeResult Convert(Simulation sim, Ship ship, Station st, GameCatalog cat, string baseId, string variant)
    {
        if (sim.DockedStation(ship) != st) return TradeResult.NotDocked;
        if (!Service(st)) return TradeResult.NoMarket;
        string vid = Variants.IdFor(baseId, variant);
        if (!cat.Parts.TryGetValue(baseId, out var b) || !cat.Parts.TryGetValue(vid, out var v)) return TradeResult.NoMarket;
        if (Variants.Defs.TryGetValue(variant, out var vd) && vd.Relic) return TradeResult.NoMarket;
        if (Research.PartLocked(sim, vid)) return TradeResult.NeedsResearch;
        if (sim.Inventory.GetValueOrDefault(baseId) <= 0) return TradeResult.NotEnoughStock;
        float cost = Cost(b, v);
        if (sim.Credits < cost) return TradeResult.NotEnoughCredits;
        sim.Credits -= cost;
        sim.Inventory[baseId]--;
        sim.Inventory[vid] = sim.Inventory.GetValueOrDefault(vid) + 1;
        Career.Add(sim, "refits");
        return TradeResult.Ok;
    }

    /// <summary>Ambardaki parçalar için yapılabilecek dönüşümler (kilitliler de listelenir, arayüz gerekçeyi gösterir).</summary>
    public static IEnumerable<(PartDef Base, PartDef Variant, float Cost, bool Locked)> Options(Simulation sim, GameCatalog cat)
    {
        foreach (var (id, n) in sim.Inventory.OrderBy(k => k.Key))
        {
            if (n <= 0 || Variants.IsVariant(id) || !cat.Parts.TryGetValue(id, out var b)) continue;
            foreach (var vd in Variants.Defs.Values.Where(x => !x.Relic))
                if (cat.Parts.TryGetValue(Variants.IdFor(id, vd.Id), out var v))
                    yield return (b, v, Cost(b, v), Research.PartLocked(sim, v.Id));
        }
    }

    /// <summary>Kalıntı ödülü: tohum ve sisteme bağlı belirlenimci seçim; verilen parça kimliği.</summary>
    public static string GrantRelic(Simulation sim, int salt)
    {
        var rng = new Random(unchecked(sim.Galaxy.Seed * 13 + salt * 7919));
        string id = Variants.IdFor(RelicPool[rng.Next(RelicPool.Length)], "relic");
        sim.Inventory[id] = sim.Inventory.GetValueOrDefault(id) + 1;
        sim.Mech.LastRelic = id;
        Career.Add(sim, "relics");
        return id;
    }

    /// <summary>Anomali tarandığında kalıntı şansı (Anomalies.Complete çağırır).</summary>
    public static void OnAnomaly(Simulation sim, Anomaly a)
    {
        if (new Random(unchecked(sim.Galaxy.Seed * 3 + a.System * 101 + 17)).NextDouble() < RelicChance)
            GrantRelic(sim, a.System);
    }
}
