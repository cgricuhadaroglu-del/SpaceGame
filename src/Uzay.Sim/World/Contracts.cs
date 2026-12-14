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
    /// <summary>"delivery" (teslimat) ya da "bounty" (korsan avı). Eski kayıtlarda boş = teslimat.</summary>
    public string Kind { get; init; } = "";
    /// <summary>Korsan avı: hedef sistemde gereken korsan sayısı ve şu ana kadarki.</summary>
    public int Kills { get; init; }
    public int Progress { get; init; }
    /// <summary>Hızlı teslim primi bu güne kadar (Calendar); -1 yok.</summary>
    public int BonusDay { get; init; } = -1;

    /// <summary>Konvoy koruma (görev 112): korunan tüccarın kimliği (kabulde atanır; 0 = henüz yok).</summary>
    public int EscortShip { get; init; }

    public bool IsBounty => Kind == Contracts.Bounty;
    public bool IsEscort => Kind == Contracts.Escort;
    /// <summary>Keşif sözleşmesi (görev 129): ToSystem'de Kills kadar gezegen tara.</summary>
    public bool IsSurvey => Kind == Contracts.Survey;
    /// <summary>İlerlemeli iş (av ya da keşif): kabulde mal yok, bitince herhangi bir istasyonda ödenir.</summary>
    public bool IsTask => IsBounty || IsSurvey || Contracts.FieldKinds.Contains(Kind);
    /// <summary>Tedarik (14.12): bu istasyona Amount kadar Good getir. Kabulde mal ve teminat yok.</summary>
    public bool IsSupply => Kind == Contracts.Supply;
    /// <summary>Saha işi (14.12): baskın, sinyal, haritalama, kurtarma. Av gibi ilerlemeli, herhangi bir istasyonda ödenir.</summary>
    public bool IsField => Contracts.FieldKinds.Contains(Kind);
    public bool BountyDone => IsTask && Progress >= Kills;
}

public enum ContractResult { Ok, NotDocked, TooMany, NotEnoughSpace, NotEnoughCredits, NotEnoughCargo, WrongStation, NotFinished, Unknown }

public static class Contracts
{
    public const int MaxActive = 3;
    public const int OffersPerStation = 2;
    /// <summary>Oyun ilerledikçe her yer görevle dolar (oynama notu 13.12 19:27Z): çağ ve itibarla teklif ve eşzamanlı iş sayısı artar.</summary>
    public static int OfferCount(Simulation sim) => OffersPerStation + Math.Min(3, Research.Era(sim) - 1) + (sim.Reputation.Values.DefaultIfEmpty(0f).Max() >= 20 ? 1 : 0);
    public static int ActiveLimit(Simulation sim) => MaxActive + Math.Min(3, Research.Era(sim) - 1);
    public const float RewardPerJump = 90f;
    public const float RewardPerUnitValue = 0.34f;
    public const int MaxJumps = 3;
    public const string Bounty = "bounty";
    public const string Escort = "escort";
    public const string Survey = "survey";
    public const float SurveyReward = 230f;
    public const float SurveyPerJump = 80f;
    public const float EscortReward = 360f;
    public const float EscortPerDanger = 100f;
    public const float BountyRewardPerKill = 130f;
    public const float BountyRewardPerJump = 80f;
    public const int BountyMaxJumps = 2;

    // ---- 14.12 çeşitlilik: sistem karakterine bağlı saha işleri + tedarik (ölçüm: sözleşme gelirin ~%2'siydi, hep aynı üç iş)
    public const string Raid = "raid", SignalJob = "signal", Chart = "chart", Salvage = "salvage", Supply = "supply";
    public static readonly string[] FieldKinds = { Raid, SignalJob, Chart, Salvage };
    public const int FieldMaxJumps = 2;
    public const float RaidReward = 220f, RaidPerShip = 55f;
    public const float SignalReward = 260f, ChartReward = 170f, SalvageReward = 270f, FieldPerJump = 80f;
    /// <summary>İşin yapılacağı sistemin karakteri işe uyuyorsa (ör. av sahasında baskın) ödül primi: iş o sistemin "kendi işi".</summary>
    public const float LocalBonus = 0.2f;
    public const float SupplyPremium = 0.6f;

    /// <summary>Saha işinin uyduğu karakter kümesi (SystemTraits.Group).</summary>
    public static string GroupOf(string kind) => kind switch
    {
        Raid or Bounty => "danger", SignalJob => "signal", Chart => "ancient", Salvage => "wreck", Supply => "riches", _ => "calm",
    };

    /// <summary>Çağ ve itibarla artan saha işi teklifi (istasyon başına; türler birbirinden farklı).</summary>
    public static int FieldCount(Simulation sim) => 2 + Math.Min(1, Research.Era(sim) / 3);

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
        if (MakeBounty(sim, sys, st, rng) is { } bounty) result.Add(bounty);
        if (MakeEscort(sim, sys, st, rng) is { } escort) result.Add(escort);
        if (candidates.Count == 0) { AddVariety(sim, sys, st, result); return result; }
        // ihtiyacı büyük olanlar önce, biraz rastgele
        var ordered = candidates.OrderByDescending(c => (c.m.Target - c.m.Stock) + rng.NextDouble() * 30).ToList();
        foreach (var c in ordered)
        {
            if (result.Count(r => !r.IsBounty) >= OfferCount(sim)) break;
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
                Reward = MathF.Round((value * RewardPerUnitValue + c.jumps * RewardPerJump) * Aftermath.ContractScale(sim)),
                Jumps = c.jumps,
            });
        }
        if (MakeSurvey(sim, sys, st) is { } survey) result.Add(survey);
        AddVariety(sim, sys, st, result);
        return result;
    }

    /// <summary>
    /// 14.12 çeşitlilik: yakındaki (0-2 atlama) sistemlerde gerçekten var olan işlerden saha sözleşmesi çıkarır.
    /// Aday = (tür, hedef sistem); hedefin ya da bu sistemin karakteri türe uyuyorsa ağırlığı artar, böylece
    /// av sahasının çevresinde baskın, dinleme noktasının çevresinde sinyal işi, hurdalıkta kurtarma öne çıkar.
    /// Aynı istasyonda aynı türden iki iş çıkmaz; elde aynı tür+hedef varsa yeniden teklif edilmez (tekrar hissi).
    /// Pirate/sahipsiz istasyonlar da verir (oralarda eskiden yalnız teslimat vardı). Ayrı rastgele akış.
    /// </summary>
    private static void AddVariety(Simulation sim, StarSystem sys, Station st, List<Contract> result)
    {
        var g = sim.Galaxy;
        var rng = new Random(unchecked(g.Seed * 577 + sys.Id * 3301 + st.Id.GetStableHash() * 3 + sim.ContractSerial * 13));
        string here = SystemTraits.Group(SystemTraits.Of(g, sys).Id);
        var pool = new List<(string kind, StarSystem t, int jumps, int need, float pay, double w)>();
        foreach (var other in g.Systems)
        {
            int jumps = other.Id == sys.Id ? 0 : (g.Path(sys.Id, other.Id)?.Count ?? 99);
            if (jumps > FieldMaxJumps) continue;
            if (SoftStart.Protected(sim, other.Id) && other.Id != sys.Id) continue;
            string there = SystemTraits.Group(SystemTraits.Of(g, other).Id);
            void Add(string kind, int need, float pay)
            {
                if (sim.Contracts.Any(c => c.Kind == kind && c.ToSystem == other.Id)) return;
                bool local = GroupOf(kind) == there;
                double w = (local ? 6.0 : 1.0) * (GroupOf(kind) == here ? 1.6 : 1.0) * (jumps == 0 ? 0.8 : 1.0);
                pool.Add((kind, other, jumps, need, (pay + jumps * FieldPerJump) * (local ? 1f + LocalBonus : 1f), w));
            }
            var camps = Camps.Active(sim, other);
            if (camps.Count > 0 && other.Id != g.StartSystem)
            {
                var camp = camps[rng.Next(camps.Count)];
                Add(Raid, 1, RaidReward + RaidPerShip * camp.Size);
            }
            int open = Signals.Of(sim, other).Count(x => !x.Done);
            if (open > 0) Add(SignalJob, 1, SignalReward);
            int marks = SystemTraits.Unseen(sim, other).Count;
            if (marks > 0) Add(Chart, marks, ChartReward * marks);
            if (sim.SightsEnabled && Sights.Open(sim, other).Count > 0) Add(Salvage, 1, SalvageReward);
        }
        var taken = new HashSet<string>();
        int want = FieldCount(sim);
        while (want > 0 && pool.Count > 0)
        {
            double total = pool.Sum(x => x.w), roll = rng.NextDouble() * total;
            int pick = 0;
            for (; pick < pool.Count - 1; pick++) { roll -= pool[pick].w; if (roll <= 0) break; }
            var c = pool[pick];
            pool.RemoveAll(x => x.kind == c.kind);
            if (!taken.Add(c.kind)) continue;
            want--;
            result.Add(new Contract
            {
                Id = $"c{sim.ContractSerial++}", Kind = c.kind,
                FromSystem = sys.Id, FromStation = st.Id, ToSystem = c.t.Id, ToStation = "",
                Good = "", Kills = c.need, Jumps = c.jumps,
                Reward = MathF.Round(c.pay * Aftermath.ContractScale(sim) * sim.Difficulty.Income),
            });
        }
        if (MakeSupply(sim, sys, st, rng) is { } supply) result.Add(supply);
    }

    /// <summary>
    /// Tedarik: istasyon, stoğu hedefin altındaki bir malı ister (önce bu sistemin kayalarından çıkan cevher: madenciye yerinde iş).
    /// Teminat yok, mal oyuncudan; teslimde mal değeri + prim ödenir (normal satıştan belirgin iyi).
    /// </summary>
    private static Contract? MakeSupply(Simulation sim, StarSystem sys, Station st, Random rng)
    {
        if (sim.Contracts.Any(c => c.IsSupply && c.ToStation == st.Id && c.ToSystem == sys.Id)) return null;
        var ores = sys.Asteroids.Where(a => a.Amount > 0).Select(a => a.Good).ToHashSet();
        var wants = st.Market.Where(m => m.Stock < m.Target * 0.8f && sim.Economy.Goods.Any(x => x.Id == m.Good)).ToList();
        if (wants.Count == 0) return null;
        var local = wants.Where(m => ores.Contains(m.Good)).ToList();
        var pick = local.Count > 0 ? local[rng.Next(local.Count)] : wants[rng.Next(wants.Count)];
        if (local.Count == 0 && rng.NextDouble() < 0.5) return null; // dışarıdan mal isteyen tedarik her girişte çıkmaz
        int amount = Math.Clamp((int)((pick.Target - pick.Stock) / 3f), 6, 16);
        float value = sim.Good(pick.Good).BasePrice * amount;
        bool rich = SystemTraits.Group(SystemTraits.Of(sim.Galaxy, sys).Id) == "riches";
        return new Contract
        {
            Id = $"c{sim.ContractSerial++}", Kind = Supply,
            FromSystem = sys.Id, FromStation = st.Id, ToSystem = sys.Id, ToStation = st.Id,
            Good = pick.Good, Amount = amount, Jumps = 0,
            Reward = MathF.Round((value + value * (SupplyPremium + (rich ? LocalBonus : 0f)) * Aftermath.ContractScale(sim) + 60f) * sim.Difficulty.Income),
        };
    }

    /// <summary>Saha işi ilerlemesi: kamp temizlendi (raid), sinyal çözüldü (signal), adlı yer görüldü (chart), görülecek yer bitti (salvage).</summary>
    public static void Advance(Simulation sim, string kind, int system, int count = 1)
    {
        for (int i = 0; i < sim.Contracts.Count; i++)
        {
            var c = sim.Contracts[i];
            if (c.Kind == kind && c.ToSystem == system && !c.BountyDone)
                sim.Contracts[i] = c with { Progress = Math.Min(c.Kills, c.Progress + count) };
        }
    }

    /// <summary>
    /// Keşif sözleşmesi (görev 129): cumhuriyet istasyonu 1-2 atlama ötede, en az 2 taranmamış gezegeni olan bir sistemde
    /// 2 gezegen taratır. Ayrı rastgele akış: eski teklifler değişmez.
    /// </summary>
    private static Contract? MakeSurvey(Simulation sim, StarSystem sys, Station st)
    {
        var g = sim.Galaxy;
        if (g.Faction(sys.Owner).Kind != Data.FactionKind.Republic) return null;
        var rng = new Random(unchecked(g.Seed * 211 + sys.Id * 1013 + st.Id.GetStableHash() + sim.ContractSerial * 7));
        var targets = new List<(StarSystem s, int jumps)>();
        foreach (var other in g.Systems)
        {
            if (other.Planets.Count - Surveys.CountDone(sim, other.Id) < 2) continue;
            var path = g.Path(sys.Id, other.Id);
            if (path is null || path.Count - 1 < 1 || path.Count - 1 > 2) continue;
            targets.Add((other, path.Count - 1));
        }
        if (targets.Count == 0) return null;
        var (t, j) = targets[rng.Next(targets.Count)];
        return new Contract
        {
            Id = $"c{sim.ContractSerial++}", Kind = Survey,
            FromSystem = sys.Id, FromStation = st.Id, ToSystem = t.Id, ToStation = "",
            Good = "", Kills = 2, Jumps = j, Reward = MathF.Round((SurveyReward + j * SurveyPerJump) * Aftermath.ContractScale(sim)),
        };
    }

    /// <summary>
    /// Korsan avı (karar 323 ikinci şablon): yakındaki (0..2 atlama) tehlikeli bir sistemde N korsan düşür.
    /// Cumhuriyet istasyonları verir; korsan sistemi ya da tehlike ≥ 1 olan sistem hedef olur.
    /// </summary>
    private static Contract? MakeBounty(Simulation sim, StarSystem sys, Station st, Random rng)
    {
        var g = sim.Galaxy;
        if (g.Faction(sys.Owner).Kind != Data.FactionKind.Republic) return null;
        var targets = new List<(StarSystem s, int jumps)>();
        foreach (var other in g.Systems)
        {
            if (Camps.Sites(sim, other).Count == 0) continue; // artık her sistemde kamp var: av işi ilk limandan itibaren çıkar
            var path = g.Path(sys.Id, other.Id);
            if (path is null || path.Count - 1 > BountyMaxJumps) continue;
            targets.Add((other, path.Count - 1));
        }
        if (targets.Count == 0) return null;
        var (t, j) = targets[rng.Next(targets.Count)];
        int kills = Math.Clamp(1 + t.Danger, 2, 4);
        return new Contract
        {
            Id = $"c{sim.ContractSerial++}", Kind = Bounty,
            FromSystem = sys.Id, FromStation = st.Id,
            ToSystem = t.Id, ToStation = "",
            Good = "", Kills = kills, Jumps = j,
            Reward = MathF.Round((kills * BountyRewardPerKill + j * BountyRewardPerJump) * Aftermath.ContractScale(sim)),
        };
    }

    /// <summary>
    /// Konvoy koruma (görev 112; GDD: konvoy eskort görevleri). Aynı sistemdeki başka bir istasyona giden yük gemisine eşlik et.
    /// Kabulde konvoy bu istasyondan çıkar; yolun ortasında 2 + tehlike korsan pusu kurar. Konvoy varınca ödül hemen ödenir
    /// (teminat yok); konvoy düşerse ya da sistemden çıkarsan sözleşme düşer, itibar -3.
    /// </summary>
    private static Contract? MakeEscort(Simulation sim, StarSystem sys, Station st, Random rng)
    {
        if (sim.Galaxy.Faction(sys.Owner).Kind != Data.FactionKind.Republic || sys.Stations.Count < 2 || sim.TraderDesigns.Count == 0) return null;
        if (rng.NextDouble() < 0.4) return null;
        var others = sys.Stations.Where(x => x != st).ToList();
        var to = others[rng.Next(others.Count)];
        return new Contract
        {
            Id = $"c{sim.ContractSerial++}", Kind = Escort,
            FromSystem = sys.Id, FromStation = st.Id, ToSystem = sys.Id, ToStation = to.Id,
            Good = "", Kills = 2 + sys.Danger,
            Reward = MathF.Round((EscortReward + EscortPerDanger * sys.Danger) * Aftermath.ContractScale(sim)),
        };
    }

    public static ContractResult AcceptEscort(Simulation sim, Ship ship, Station st, Contract c)
    {
        if (sim.DockedStation(ship) != st || c.FromStation != st.Id || c.FromSystem != sim.CurrentSystem.Id) return ContractResult.NotDocked;
        if (sim.Contracts.Count >= ActiveLimit(sim)) return ContractResult.TooMany;
        var to = sim.FindStation(c.ToStation);
        if (to is null || sim.TraderDesigns.Count == 0) return ContractResult.Unknown;
        if (!sim.ContractOffers.TryGetValue(sim.CurrentSystem.Id + "/" + st.Id, out var offers) || !offers.Remove(c)) return ContractResult.Unknown;
        var dir = Vector2.Normalize(to.Position - st.Position + new Vector2(0.01f, 0));
        var convoy = sim.Spawn(sim.TraderDesigns[0], st.Position + dir * (st.Def.Radius + 6f), MathF.Atan2(dir.Y, dir.X), 0, AI.AiKind.Trader);
        convoy.Trade = new AI.TradeRun { Destination = to.Position, Station = to.Id, Good = null, Amount = 0 };
        convoy.Style = ship.Style;
        // pusu: yolun ortasında, rotanın yanında
        var mid = Vector2.Lerp(st.Position, to.Position, 0.55f) + new Vector2(-dir.Y, dir.X) * 60f;
        for (int i = 0; i < c.Kills; i++) sim.SpawnPirateNear(mid, 8f);
        sim.Contracts.Add(c with { EscortShip = convoy.Id });
        return ContractResult.Ok;
    }

    /// <summary>Konvoyların varışı ve kaybı (her adım).</summary>
    public static void StepEscorts(Simulation sim)
    {
        foreach (var c in sim.Contracts.Where(c => c.IsEscort).ToList())
        {
            var convoy = sim.FindShip(c.EscortShip);
            if (convoy is { Destroyed: false, Trade: not null } && sim.CurrentSystem.Id == c.ToSystem) continue;
            sim.Contracts.Remove(c);
            var issuer = sim.Galaxy[c.FromSystem].Owner;
            bool arrived = convoy is not null && !convoy.Destroyed && sim.CurrentSystem.Id == c.ToSystem && convoy.Trade is null
                || (convoy is null && sim.CurrentSystem.Id == c.ToSystem && sim.LastEscortArrived == c.EscortShip);
            if (arrived)
            {
                sim.Credits += c.Reward;
                sim.ContractsCompleted++; Career.Add(sim, "contracts_done");
                Reputation.Help(sim, issuer, 4 + c.Kills);
                Career.Add(sim, "escorts");
                sim.LastEscortResult = (c.Reward, true);
            }
            else
            {
                Reputation.Add(sim, issuer, -3);
                sim.LastEscortResult = (0, false);
            }
        }
    }

    /// <summary>Korsan düşünce: hedefi bu sistem olan avlara ilerleme (yuva = 2).</summary>
    public static void OnPirateKilled(Simulation sim, int count = 1)
    {
        for (int i = 0; i < sim.Contracts.Count; i++)
        {
            var c = sim.Contracts[i];
            if (c.IsBounty && c.ToSystem == sim.CurrentSystem.Id && !c.BountyDone)
                sim.Contracts[i] = c with { Progress = Math.Min(c.Kills, c.Progress + count) };
        }
    }

    public static ContractResult Accept(Simulation sim, Ship ship, Station st, Contract c)
    {
        if (c.IsEscort) return AcceptEscort(sim, ship, st, c);
        if (c.IsTask)
        {
            if (sim.DockedStation(ship) != st || c.FromStation != st.Id || c.FromSystem != sim.CurrentSystem.Id) return ContractResult.NotDocked;
            if (sim.Contracts.Count >= ActiveLimit(sim)) return ContractResult.TooMany;
            if (!sim.ContractOffers.TryGetValue(sim.CurrentSystem.Id + "/" + st.Id, out var bo) || !bo.Remove(c)) return ContractResult.Unknown;
            sim.Contracts.Add(c);
            return ContractResult.Ok;
        }
        if (sim.DockedStation(ship) != st || c.FromStation != st.Id || c.FromSystem != sim.CurrentSystem.Id) return ContractResult.NotDocked;
        if (sim.Contracts.Count >= ActiveLimit(sim)) return ContractResult.TooMany;
        if (c.IsSupply)
        {
            if (!sim.ContractOffers.TryGetValue(sim.CurrentSystem.Id + "/" + st.Id, out var so) || !so.Remove(c)) return ContractResult.Unknown;
            sim.Contracts.Add(c);
            return ContractResult.Ok;
        }
        if (ship.CargoFree < c.Amount - 0.001f) return ContractResult.NotEnoughSpace;
        if (sim.Credits < c.Deposit) return ContractResult.NotEnoughCredits;
        if (!sim.ContractOffers.TryGetValue(sim.CurrentSystem.Id + "/" + st.Id, out var offers) || !offers.Remove(c)) return ContractResult.Unknown;
        sim.Credits -= c.Deposit;
        if (st.Entry(c.Good) is { } m) m.Stock = MathF.Max(0, m.Stock - c.Amount);
        ship.AddCargo(c.Good, c.Amount);
        sim.Contracts.Add(Calendar.Stamp(sim, c));
        return ContractResult.Ok;
    }

    public static bool CanDeliver(Simulation sim, Ship ship, Contract c) => c.IsEscort ? false : c.IsTask
        ? c.BountyDone && sim.DockedStation(ship) is not null
        : sim.CurrentSystem.Id == c.ToSystem && sim.DockedStation(ship)?.Id == c.ToStation && ship.CargoOf(c.Good) >= c.Amount - 0.001f;

    public static ContractResult Deliver(Simulation sim, Ship ship, Contract c)
    {
        if (!sim.Contracts.Contains(c)) return ContractResult.Unknown;
        if (c.IsTask)
        {
            // av bitince herhangi bir istasyonda ödenir; itibar avı veren cumhuriyete
            if (!c.BountyDone) return ContractResult.NotFinished;
            if (sim.DockedStation(ship) is null) return ContractResult.NotDocked;
            sim.Credits += c.Reward;
            sim.Contracts.Remove(c);
            sim.ContractsCompleted++; Career.Add(sim, "contracts_done");
            var issuer = sim.Galaxy[c.FromSystem].Owner;
            if (sim.Galaxy.Faction(issuer).Kind == Data.FactionKind.Republic) Reputation.Help(sim, issuer, 2 + c.Kills);
            if (c.IsSurvey) Career.Add(sim, "survey_contracts");
            if (c.IsField) Career.Add(sim, "field_contracts");
            return ContractResult.Ok;
        }
        if (sim.CurrentSystem.Id != c.ToSystem || sim.DockedStation(ship) is not { } st || st.Id != c.ToStation) return ContractResult.WrongStation;
        if (ship.CargoOf(c.Good) < c.Amount - 0.001f) return ContractResult.NotEnoughCargo;
        ship.AddCargo(c.Good, -c.Amount);
        if (st.Entry(c.Good) is { } m) m.Stock += c.Amount;
        float rush = Calendar.RushBonus(sim, c);
        sim.Credits += c.Deposit + c.Reward + rush;
        sim.LastRushBonus = rush;
        if (rush > 0) Career.Add(sim, "rush_deliveries");
        sim.Contracts.Remove(c);
        sim.ContractsCompleted++; Career.Add(sim, "contracts_done");
        if (Reputation.RepublicOf(sim, sim.CurrentSystem) is { } r) Reputation.Help(sim, r, 3 + c.Jumps);
        if (c.IsSupply) Career.Add(sim, "supply_contracts");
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
