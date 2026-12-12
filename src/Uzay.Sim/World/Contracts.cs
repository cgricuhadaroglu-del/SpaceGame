using System.Numerics;
using Uzay.Sim.Flight;

namespace Uzay.Sim.World;

/// <summary>
/// Teslimat sözleşmesi (karar 323 görev şablonlarının ilki). İstasyon, başka sistemdeki bir istasyona
/// mal götürülmesini ister. Kabulde mal ambara konur ve malın değeri kadar teminat alınır; teslimde teminat
/// + ödül ödenir ve hedef istasyonun stoğu artar. Mal satılırsa ya da kaybedilirse teminat yanar.
/// </summary>
public sealed record Contract
{
    public required string Id { get; init; }
    public int FromSystem { get; init; }
    public required string FromStation { get; init; }
    public int ToSystem { get; init; }
    public required string ToStation { get; init; }
    public required string Good { get; init; }
    public int Amount { get; init; }
    public float Deposit { get; init; }
    public float Reward { get; init; }
    public int Jumps { get; init; }
}

public enum ContractResult { Ok, NotDocked, TooMany, NotEnoughSpace, NotEnoughCredits, NotEnoughCargo, WrongStation, Unknown }

public static class Contracts
{
    public const int MaxActive = 3;
    public const int OffersPerStation = 2;
    public const float RewardPerJump = 90f;
    public const float RewardPerUnitValue = 0.35f;
    public const int MaxJumps = 3;

    /// <summary>Bu istasyonun teklifleri; yoksa ekonomiye göre üretir (aynı istasyonda aynı teklif kalır).</summary>
    public static IReadOnlyList<Contract> Offers(Simulation sim, Station st)
    {
        var key = sim.CurrentSystem.Id + "/" + st.Id;
        if (!sim.ContractOffers.TryGetValue(key, out var list))
        {
            list = Generate(sim, sim.CurrentSystem, st);
            sim.ContractOffers[key] = list;
        }
        return list;
    }

    internal static List<Contract> Generate(Simulation sim, StarSystem sys, Station st)
    {
        var g = sim.Galaxy;
        var rng = new Random(unchecked(g.Seed * 131 + sys.Id * 7919 + st.Id.GetStableHash() + sim.ContractSerial * 31));
        var result = new List<Contract>();
        // hedef adaylar: 1..MaxJumps atlama uzaktaki istasyonlu sistemler, malın ihtiyacı olan istasyon
        var candidates = new List<(StarSystem s, Station t, int jumps, MarketEntry m, MarketEntry src)>();
        foreach (var other in g.Systems)
        {
            if (other.Id == sys.Id || other.Stations.Count == 0) continue;
            var path = g.Path(sys.Id, other.Id);
            if (path is null) continue;
            int jumps = path.Count - 1;
            if (jumps < 1 || jumps > MaxJumps) continue;
            foreach (var t in other.Stations)
                foreach (var m in t.Market)
                    if (st.Entry(m.Good) is { } src && src.Stock > 10)
                        candidates.Add((other, t, jumps, m, src));
        }
        if (candidates.Count == 0) return result;
        // ihtiyacı büyük olanlar önce, biraz rastgele
        var ordered = candidates.OrderByDescending(c => (c.m.Target - c.m.Stock) + rng.NextDouble() * 30).ToList();
        foreach (var c in ordered)
        {
            if (result.Count >= OffersPerStation) break;
            if (result.Any(r => r.ToStation == c.t.Id && r.ToSystem == c.s.Id)) continue;
            int amount = Math.Min(10, Math.Max(3, (int)(c.src.Stock / 4)));
            float value = sim.Good(c.m.Good).BasePrice * amount;
            result.Add(new Contract
            {
                Id = $"c{sim.ContractSerial++}",
                FromSystem = sys.Id, FromStation = st.Id,
                ToSystem = c.s.Id, ToStation = c.t.Id,
                Good = c.m.Good, Amount = amount,
                Deposit = MathF.Round(value),
                Reward = MathF.Round(value * RewardPerUnitValue + c.jumps * RewardPerJump),
                Jumps = c.jumps,
            });
        }
        return result;
    }

    public static ContractResult Accept(Simulation sim, Ship ship, Station st, Contract c)
    {
        if (sim.DockedStation(ship) != st || c.FromStation != st.Id || c.FromSystem != sim.CurrentSystem.Id) return ContractResult.NotDocked;
        if (sim.Contracts.Count >= MaxActive) return ContractResult.TooMany;
        if (ship.CargoFree < c.Amount - 0.001f) return ContractResult.NotEnoughSpace;
        if (sim.Credits < c.Deposit) return ContractResult.NotEnoughCredits;
        if (!sim.ContractOffers.TryGetValue(sim.CurrentSystem.Id + "/" + st.Id, out var offers) || !offers.Remove(c)) return ContractResult.Unknown;
        sim.Credits -= c.Deposit;
        if (st.Entry(c.Good) is { } m) m.Stock = MathF.Max(0, m.Stock - c.Amount);
        ship.AddCargo(c.Good, c.Amount);
        sim.Contracts.Add(c);
        return ContractResult.Ok;
    }

    public static bool CanDeliver(Simulation sim, Ship ship, Contract c) =>
        sim.CurrentSystem.Id == c.ToSystem && sim.DockedStation(ship)?.Id == c.ToStation && ship.CargoOf(c.Good) >= c.Amount - 0.001f;

    public static ContractResult Deliver(Simulation sim, Ship ship, Contract c)
    {
        if (!sim.Contracts.Contains(c)) return ContractResult.Unknown;
        if (sim.CurrentSystem.Id != c.ToSystem || sim.DockedStation(ship) is not { } st || st.Id != c.ToStation) return ContractResult.WrongStation;
        if (ship.CargoOf(c.Good) < c.Amount - 0.001f) return ContractResult.NotEnoughCargo;
        ship.AddCargo(c.Good, -c.Amount);
        if (st.Entry(c.Good) is { } m) m.Stock += c.Amount;
        sim.Credits += c.Deposit + c.Reward;
        sim.Contracts.Remove(c);
        sim.ContractsCompleted++;
        if (Reputation.RepublicOf(sim, sim.CurrentSystem) is { } r) Reputation.Add(sim, r, 3 + c.Jumps);
        return ContractResult.Ok;
    }

    /// <summary>Sözleşmeden vazgeç: teminat yanar, mal ambarda kalır.</summary>
    public static void Abandon(Simulation sim, Contract c) => sim.Contracts.Remove(c);

    /// <summary>Kararlı (süreçten bağımsız) metin karması.</summary>
    public static int GetStableHash(this string s)
    {
        unchecked
        {
            int h = 23;
            foreach (var ch in s) h = h * 31 + ch;
            return h;
        }
    }
}
