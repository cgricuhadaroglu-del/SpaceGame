using Uzay.Sim.Data;
using Uzay.Sim.World;

namespace Uzay.Sim.Ships;

/// <summary>
/// Atölye = tersane (docs/atolye-v2.md). Kariyerde yanaşıkken araştırması açık her parça atölyede doğrudan konur;
/// önce eldeki (depo + gemideki) parçalar kullanılır, eksik kalan "Uygula"da satın alınır. Sökülen parça depoya döner.
/// İstasyonun kendi sattığı parça liste fiyatı, diğerleri sipariş (+%20).
/// </summary>
public static class Workbench
{
    public const float OrderMarkup = 1.2f;

    /// <param name="Cost">Satın alınacak parçaların toplam bedeli.</param>
    /// <param name="Buy">Satın alınacak parça → adet.</param>
    /// <param name="Missing">Satın alınamayan ve elde yetmeyen parça → eksik adet (tasarım uygulanamaz).</param>
    public sealed record Quote(float Cost, IReadOnlyDictionary<string, int> Buy, IReadOnlyDictionary<string, int> Missing);

    /// <summary>Bu istasyonun tersanesi bu parçayı satar mı (kilit, benzersizlik, Orun güveni).</summary>
    public static bool CanBuy(Simulation sim, Station? st, PartDef part)
    {
        if (st is null || part.Unique) return false;
        if (part.Tags.Contains("orun"))
            return !Research.PartLocked(sim, part.Id) || Reputation.Get(sim, "orun") >= Reputation.OrunPartTrust;
        return !Research.PartLocked(sim, part.Id);
    }

    /// <summary>Atölyede birim fiyat: yerel mal liste fiyatı, sipariş %20 pahalı.</summary>
    public static float UnitPrice(Station st, PartDef part) =>
        st.Def.SellsParts.Contains(part.Id) ? part.Price : MathF.Round(part.Price * OrderMarkup);

    /// <param name="owned">Eldeki parçalar: depo + şu anki gemideki parçalar.</param>
    /// <param name="parts">Yeni tasarımın parça kimlikleri.</param>
    public static Quote For(Simulation sim, Station? st, GameCatalog cat, IReadOnlyDictionary<string, int> owned, IEnumerable<string> parts)
    {
        var buy = new Dictionary<string, int>();
        var missing = new Dictionary<string, int>();
        float cost = 0;
        foreach (var g in parts.GroupBy(p => p))
        {
            int need = g.Count() - owned.GetValueOrDefault(g.Key);
            if (need <= 0) continue;
            if (cat.Parts.TryGetValue(g.Key, out var def) && CanBuy(sim, st, def))
            {
                buy[g.Key] = need;
                cost += need * UnitPrice(st!, def);
            }
            else missing[g.Key] = need;
        }
        return new Quote(cost, buy, missing);
    }

    /// <summary>
    /// Teklifi uygular: bedeli (parçalar + <paramref name="extraCost"/>, ör. gövde farkı) düşer, depo = eldekiler + alınanlar − kullanılanlar.
    /// Para yetmiyorsa ya da eksik parça varsa hiçbir şey değişmez.
    /// </summary>
    public static TradeResult Apply(Simulation sim, Quote q, IReadOnlyDictionary<string, int> owned, IEnumerable<string> parts, float extraCost = 0)
    {
        if (q.Missing.Count > 0) return TradeResult.NoMarket;
        float total = q.Cost + extraCost;
        if (total > sim.Credits) return TradeResult.NotEnoughCredits;
        sim.Credits -= total;
        var used = parts.GroupBy(p => p).ToDictionary(g => g.Key, g => g.Count());
        sim.Inventory.Clear();
        foreach (var id in owned.Keys.Union(q.Buy.Keys))
        {
            int left = owned.GetValueOrDefault(id) + q.Buy.GetValueOrDefault(id) - used.GetValueOrDefault(id);
            if (left > 0) sim.Inventory[id] = left;
        }
        return TradeResult.Ok;
    }

    /// <summary>Gövde bedeli: başka gövdeye geçiş = yeni fiyat − eskinin geri satışı; aynı gövdeyi büyütme = fiyat farkı (küçültme iade etmez).</summary>
    public static float HullCost(HullDef? old, HullDef now, float resale)
    {
        if (old is null) return 0;
        if (old.Id == now.Id) return MathF.Max(0, MathF.Round(now.Price - old.Price));
        return now.Price - old.Price * resale;
    }
}
