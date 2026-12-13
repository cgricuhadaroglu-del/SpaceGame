using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Flight;

namespace Uzay.Sim.World;

/// <summary>Süren istasyon baskını (görev 62).</summary>
public sealed class Raid
{
    public required string StationId { get; init; }
    public int System { get; init; }
    public float Timer { get; set; }
    public List<int> Raiders { get; } = new();
}

/// <summary>Baskının sonucu (arayüz bildirimi okuyup sıfırlar).</summary>
/// <param name="Repelled">İstasyon kurtuldu.</param>
/// <param name="ByPlayer">Oyuncu (ve kuleler) savundu; yoksa kendiliğinden çözüldü.</param>
public sealed record RaidReport(string StationKey, string? StationArg, bool Repelled, bool ByPlayer, float Reward, float StockLost);

/// <summary>
/// İstasyon savunması (karar 320: oyuncu yakındaysa savunur, değilse kendiliğinden çözülür, ele geçirme yok;
/// karar 369: oyuncunun kurduğu savunma yapıları, garnizon filosu yok).
///
/// Kuleler (görev 63): dost istasyonda (cumhuriyet ya da küçük güç) parayla kurulur, istasyon başına en çok 3.
/// Oyuncu o sisteme girince kuleler istasyonun çevresinde sabit gemi olarak belirir, taretleriyle korsanlara ateş eder.
/// Yok edilen kule kalıcı olarak gider (yeniden kurulmalı).
///
/// Baskın (görev 62): olay kartı. Oyuncu istasyona yakınsa korsanlar istasyonun yanına çıkar; süre dolmadan hepsi
/// yok edilirse ödül + itibar, edilemezse istasyon stoğunun bir kısmı yağmalanır. Oyuncu uzaksa (ya da sistemden
/// ayrılırsa) baskın kendiliğinden çözülür: savunma şansı kule başına artar.
/// </summary>
public static class Defense
{
    public const int MaxTowers = 3;
    public const float TowerBaseCost = 1500f;
    public const float TowerRing = 9f;
    public const float NearRange = 150f;
    public const float RaidTime = 120f;
    public const float RaidSpawn = 40f;
    public const float LootShare = 0.3f;
    public const float BaseDefend = 0.3f;
    public const float DefendPerTower = 0.2f;
    public const float Reward = 400f;
    public const float RepReward = 5f;

    public static int Towers(Simulation sim, string stationId) => sim.Towers.TryGetValue(stationId, out var n) ? n : 0;

    public static float TowerCost(Simulation sim, string stationId) => TowerBaseCost * (Towers(sim, stationId) + 1);

    /// <summary>Kule kurulabilir istasyon: cumhuriyet ya da küçük güç sistemi.</summary>
    public static bool CanHost(Simulation sim, StarSystem sys) => Reputation.RepublicOf(sim, sys) is not null;

    public static TradeResult BuildTower(Simulation sim, Ship player, Station st)
    {
        if (sim.DockedStation(player) != st) return TradeResult.NotDocked;
        if (!CanHost(sim, sim.CurrentSystem)) return TradeResult.NoMarket;
        if (Towers(sim, st.Id) >= MaxTowers) return TradeResult.NoSpace;
        float cost = TowerCost(sim, st.Id);
        if (sim.Credits < cost) return TradeResult.NotEnoughCredits;
        sim.Credits -= cost;
        sim.Towers[st.Id] = Towers(sim, st.Id) + 1;
        SpawnTower(sim, st, Towers(sim, st.Id) - 1);
        Career.Add(sim, "towers_built");
        return TradeResult.Ok;
    }

    private static Vector2 TowerPos(Station st, int i)
    {
        float a = MathF.PI / 4 + i * MathF.Tau / MaxTowers;
        return st.Position + new Vector2(MathF.Cos(a), MathF.Sin(a)) * (st.Def.Radius + TowerRing);
    }

    private static void SpawnTower(Simulation sim, Station st, int i)
    {
        if (sim.TowerDesign is null) return;
        var t = sim.Spawn(sim.TowerDesign, TowerPos(st, i), 0, 0, AiKind.Tower);
        t.TowerOf = st.Id;
        t.Style = sim.Galaxy.Faction(sim.CurrentSystem.Owner).ArtStyle ?? "";
    }

    /// <summary>Sisteme girişte: bu sistemdeki istasyonların kuleleri.</summary>
    public static void OnEnterSystem(Simulation sim)
    {
        foreach (var st in sim.Stations)
            for (int i = 0; i < Towers(sim, st.Id); i++) SpawnTower(sim, st, i);
    }

    public static void OnTowerLost(Simulation sim, Ship tower)
    {
        if (tower.TowerOf is not { } id) return;
        int n = Towers(sim, id) - 1;
        if (n <= 0) sim.Towers.Remove(id); else sim.Towers[id] = n;
    }

    // ------------------------------------------------------------------ baskın

    public static bool RaidFits(Simulation sim) =>
        sim.PiratesEnabled && sim.PirateDesign is not null && sim.Raid is null && sim.Stations.Any(st => st.Market.Count > 0) && CanHost(sim, sim.CurrentSystem);

    /// <summary>Olaydan: istasyon seç, oyuncu yakınsa korsanları çıkar, değilse hemen çöz.</summary>
    public static Station? StartRaid(Simulation sim, int raiders, Random rng)
    {
        var options = sim.Stations.Where(st => st.Market.Count > 0).ToList();
        if (options.Count == 0 || sim.PlayerShip is not { } p) return null;
        var st = options[rng.Next(options.Count)];
        if (Vector2.Distance(p.Position, st.Position) > NearRange)
        {
            AutoResolve(sim, st, rng);
            return st;
        }
        var raid = new Raid { StationId = st.Id, System = sim.CurrentSystem.Id, Timer = RaidTime };
        int n = raiders + (sim.CurrentSystem.Danger >= 2 ? 1 : 0);
        for (int i = 0; i < n; i++)
            if (sim.SpawnPirateNear(st.Position, st.Def.Radius + RaidSpawn) is { } s) raid.Raiders.Add(s.Id);
        sim.Raid = raid;
        return st;
    }

    public static float DefendChance(Simulation sim, Station st) => MathF.Min(0.9f, BaseDefend + DefendPerTower * Towers(sim, st.Id));

    private static void AutoResolve(Simulation sim, Station st, Random rng)
    {
        bool ok = rng.NextDouble() < DefendChance(sim, st);
        float lost = ok ? 0 : Loot(st);
        sim.LastRaid = new RaidReport(st.Def.NameKey, st.Def.NameArg, ok, false, 0, lost);
    }

    private static float Loot(Station st)
    {
        float lost = 0;
        foreach (var m in st.Market) { float l = m.Stock * LootShare; m.Stock -= l; lost += l; }
        return lost;
    }

    public static void Step(Simulation sim, float dt)
    {
        if (sim.Raid is not { } raid) return;
        var st = sim.Galaxy[raid.System].Stations.FirstOrDefault(s => s.Id == raid.StationId);
        if (st is null) { sim.Raid = null; return; }
        if (sim.CurrentSystem.Id != raid.System)
        {
            // oyuncu ayrıldı: kalan baskın kendiliğinden çözülür
            AutoResolve(sim, st, new Random(raid.StationId.GetHashCode() ^ (int)raid.Timer));
            sim.Raid = null;
            return;
        }
        int alive = raid.Raiders.Count(id => sim.Ships.Any(s => s.Id == id && !s.Destroyed && !s.Disabled));
        if (alive == 0)
        {
            float reward = Reward * sim.Difficulty.Income;
            sim.Credits += reward;
            if (Reputation.RepublicOf(sim, sim.CurrentSystem) is { } f) Reputation.Add(sim, f, RepReward);
            Career.Add(sim, "raids_repelled");
            sim.LastRaid = new RaidReport(st.Def.NameKey, st.Def.NameArg, true, true, reward, 0);
            sim.Raid = null;
            return;
        }
        raid.Timer -= dt;
        if (raid.Timer > 0) return;
        sim.LastRaid = new RaidReport(st.Def.NameKey, st.Def.NameArg, false, true, 0, Loot(st));
        sim.Raid = null; // korsanlar kalır, dövüş sürer
    }

    public static int RaidersAlive(Simulation sim) =>
        sim.Raid is { } r ? r.Raiders.Count(id => sim.Ships.Any(s => s.Id == id && !s.Destroyed && !s.Disabled)) : 0;
}
