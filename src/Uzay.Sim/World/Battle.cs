using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Flight;

namespace Uzay.Sim.World;

/// <summary>Savaş sonrası kısa özet (karar 390). Arayüz gösterince sim.LastBattle null'lanır.</summary>
public sealed record BattleReport(
    float Duration, int Kills, float DamageDealt, float DamageTaken, int AmmoUsed, float CreditsGained,
    int FleetLost, int PartsLost, bool PlayerLost, bool Left, int Captured, IReadOnlyList<ShipStat>? Ships = null,
    IReadOnlyDictionary<string, float>? ByType = null, int Crits = 0, int Elites = 0, int Bounties = 0, float Research = 0);

/// <summary>Savaşta gemi başına sayaç (görev 134).</summary>
public sealed record ShipStat(string NameKey, bool Player, int Kills, float Damage, int Rank);

/// <summary>Süren savaşın sayaçları.</summary>
public sealed class BattleState
{
    public float Time, Calm, DamageDealt, DamageTaken;
    public int System, Kills0, Ammo0, FleetLost0, Parts0, Captured0;
    public float Credits0, PlayerHp;
    public int PlayerId;
    public readonly Dictionary<int, float> Hostiles = new();
    /// <summary>Gemi kimliği → leş ve verilen hasar (görev 134).</summary>
    public readonly Dictionary<int, int> Kills = new();
    public readonly Dictionary<int, float> DamageBy = new();
    public readonly Dictionary<int, string> Names = new();
    /// <summary>Düşmana verilen hasar, hasar türüne göre (görev 210).</summary>
    public readonly Dictionary<string, float> ByType = new();
    public int Crits0, Elites0, Bounties0;
    public float Research0;
    /// <summary>Savaş içi olay bu savaşta denendi mi (BattleEvents).</summary>
    public bool EventDone;
}

/// <summary>
/// Savaş izleyici. Oyuncunun CombatRange içinde korsan/yuva varsa ya da oyuncu hasar alırsa savaş başlar; düşman
/// CalmTime saniye menzilde görünmezse, oyuncu sistemden çıkarsa ya da gemi düşerse biter. Hiç hasar verilmemiş ve
/// alınmamışsa (yalnız yakından geçen korsan) özet çıkmaz.
/// </summary>
public static class Battle
{
    public const float CombatRange = 90f;
    public const float CalmTime = 5f;

    private static bool Hostile(Ship s) => (s.Ai == AiKind.Pirate || s.Ai == AiKind.Nest) && !s.Destroyed && !s.Disabled;
    private static float Hp(Ship s) => s.HullHp + s.Shield;

    public static void Step(Simulation sim, float dt)
    {
        var b = sim.Battle;
        var p = sim.PlayerShip;
        if (b is null)
        {
            if (p is null) return;
            bool near = sim.Ships.Any(s => Hostile(s) && Vector2.Distance(s.Position, p.Position) < CombatRange);
            if (!near) return;
            b = sim.Battle = new BattleState
            {
                System = sim.CurrentSystem.Id, Kills0 = sim.PiratesKilled + sim.NestsDestroyed, Ammo0 = p.Ammo,
                FleetLost0 = (int)Career.Get(sim, "fleet_lost"), Parts0 = p.PartHp.Count(h => h <= 0), Credits0 = sim.Credits,
                PlayerHp = Hp(p), PlayerId = p.Id, Captured0 = (int)Career.Get(sim, "prizes"), Crits0 = sim.Mech.Crits,
                Elites0 = (int)Career.Get(sim, "elites"), Bounties0 = (int)Career.Get(sim, "bounties"), Research0 = Research.Earned(sim),
            };
            p.Battles++;
            foreach (var f in Fleet.Members(sim)) f.Battles++; // gemi geçmişi (görev 244)
        }
        b.Time += dt;
        if (p is null) { End(sim, playerLost: true, left: false); return; }
        if (sim.CurrentSystem.Id != b.System) { End(sim, false, true); return; }

        float hp = Hp(p);
        if (hp < b.PlayerHp) b.DamageTaken += b.PlayerHp - hp;
        b.PlayerHp = hp;

        var seen = new HashSet<int>();
        foreach (var s in sim.Ships)
        {
            if (s.Ai != AiKind.Pirate && s.Ai != AiKind.Nest) continue;
            seen.Add(s.Id);
            float h = s.Destroyed ? 0 : Hp(s);
            if (b.Hostiles.TryGetValue(s.Id, out var prev) && h < prev) b.DamageDealt += prev - h;
            if (Vector2.Distance(s.Position, p.Position) < CombatRange * 1.5f || b.Hostiles.ContainsKey(s.Id)) b.Hostiles[s.Id] = h;
        }
        // yok olan düşmanların kalan canı da verilen hasardır
        foreach (var id in b.Hostiles.Keys.Where(k => !seen.Contains(k)).ToList())
        {
            b.DamageDealt += b.Hostiles[id];
            b.Hostiles.Remove(id);
        }

        bool active = sim.Ships.Any(s => Hostile(s) && Vector2.Distance(s.Position, p.Position) < CombatRange);
        b.Calm = active ? 0 : b.Calm + dt;
        if (b.Calm >= CalmTime) End(sim, false, false);
    }

    private static void End(Simulation sim, bool playerLost, bool left)
    {
        var b = sim.Battle!;
        sim.Battle = null;
        if (b.DamageDealt < 0.5f && b.DamageTaken < 0.5f && !playerLost) return;
        var p = sim.PlayerShip;
        Career.Add(sim, "battles");
        Career.Add(sim, "damage_dealt", b.DamageDealt);
        Career.Add(sim, "damage_taken", b.DamageTaken);
        sim.LastBattle = new BattleReport(
            b.Time - (playerLost || left ? 0 : b.Calm),
            sim.PiratesKilled + sim.NestsDestroyed - b.Kills0,
            MathF.Round(b.DamageDealt), MathF.Round(b.DamageTaken),
            p is null ? 0 : Math.Max(0, b.Ammo0 - p.Ammo),
            MathF.Max(0, sim.Credits - b.Credits0),
            (int)Career.Get(sim, "fleet_lost") - b.FleetLost0,
            p is null ? 0 : Math.Max(0, p.PartHp.Count(h => h <= 0) - b.Parts0),
            playerLost, left, (int)Career.Get(sim, "prizes") - b.Captured0, Stats(sim, b),
            b.ByType.ToDictionary(k => k.Key, v => MathF.Round(v.Value)), sim.Mech.Crits - b.Crits0,
            (int)Career.Get(sim, "elites") - b.Elites0, (int)Career.Get(sim, "bounties") - b.Bounties0, MathF.Round(Research.Earned(sim) - b.Research0));
    }

    private static List<ShipStat> Stats(Simulation sim, BattleState b) =>
        b.DamageBy.Keys.Union(b.Kills.Keys)
            .Select(id => (id, s: sim.FindShip(id)))
            .Select(x => new ShipStat(x.s?.Design.Blueprint.NameKey ?? b.Names.GetValueOrDefault(x.id, ""), x.id == b.PlayerId,
                b.Kills.GetValueOrDefault(x.id), MathF.Round(b.DamageBy.GetValueOrDefault(x.id)), x.s is null ? 0 : Veterans.Rank(x.s.Kills)))
            .OrderByDescending(s => s.Kills * 1000 + s.Damage).ToList();

    /// <summary>Tür sayacı: oyuncu tarafının düşmana verdiği hasar (görev 210).</summary>
    public static void OnHitType(Simulation sim, Ship target, Data.DamageType type, float damage)
    {
        if (sim.Battle is not { } b || target.Faction == 0) return;
        string k = type.ToString().ToLowerInvariant();
        b.ByType[k] = b.ByType.GetValueOrDefault(k) + damage;
    }

    /// <summary>Vuruş sayacı (CombatModel'den): oyuncu ve filo gemilerinin hasarı.</summary>
    public static void OnHit(Simulation sim, Ship owner, float damage)
    {
        if (sim.Battle is not { } b || owner.Faction != 0) return;
        b.DamageBy[owner.Id] = b.DamageBy.GetValueOrDefault(owner.Id) + damage;
        b.Names[owner.Id] = owner.Design.Blueprint.NameKey;
    }
}
