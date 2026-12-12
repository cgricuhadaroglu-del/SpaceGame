using Uzay.Sim.Data;

namespace Uzay.Sim.World;

/// <summary>
/// Yasa ve diplomasi (karar 410/412 MVP hali):
/// - Kaçak mal: cumhuriyet sisteminde uçarken devriye taraması (ScanInterval'de bir, ScanChance olasılık).
///   Yakalanınca mala el konur, değerin 2 katı ceza (kredi yettiği kadar), aranma +40, itibar -10.
/// - Aranma 50 ve üstü: o cumhuriyetin istasyonları alım-satım, onarım, ikmal yapmaz. Cezayı ödeyince sıfırlanır.
///   Kendiliğinden dakikada 2 azalır. Savaş başlatmaz (karar 410).
/// - Cumhuriyetler arası ilişki galaxy.json'dan gelir; birine yardım düşmanında itibar kaybettirir (Reputation.Help).
/// </summary>
public static class Law
{
    public const float ScanInterval = 30f;
    public const float ScanChance = 0.3f;
    public const float FineFactor = 2f;
    public const float WantedPerCatch = 40f;
    public const float RefuseAt = 50f;
    public const float DecayPerMinute = 2f;
    public const float FinePerPoint = 15f;
    /// <summary>Yardım yayılımı: ilişki -100'de kazancın yarısı kadar düşman itibarı düşer.</summary>
    public const float Spill = 0.5f;

    private static string Key(string a, string b) => string.CompareOrdinal(a, b) < 0 ? a + "|" + b : b + "|" + a;

    public static void InitRelations(Simulation sim)
    {
        sim.Relations.Clear();
        foreach (var r in sim.Galaxy.Def.Relations) sim.Relations[Key(r.A, r.B)] = r.Value;
    }

    public static float Relation(Simulation sim, string a, string b) =>
        a == b ? 100f : sim.Relations.TryGetValue(Key(a, b), out var v) ? v : 0f;

    public static float WantedOf(Simulation sim, string faction) =>
        sim.Wanted.TryGetValue(faction, out var v) ? v : 0f;

    /// <summary>Şu anki sistemin cumhuriyeti seni arıyorsa istasyonları iş yapmaz.</summary>
    public static bool Refused(Simulation sim) =>
        Reputation.RepublicOf(sim, sim.CurrentSystem) is { } r && WantedOf(sim, r) >= RefuseAt;

    public static float Fine(Simulation sim, string faction) => MathF.Ceiling(WantedOf(sim, faction) * FinePerPoint);

    public static float ContrabandAmount(Simulation sim, Flight.Ship ship) =>
        sim.Economy.Goods.Where(g => g.Contraband).Sum(g => ship.CargoOf(g.Id));

    public static void AddWanted(Simulation sim, string faction, float amount) =>
        sim.Wanted[faction] = Math.Clamp(WantedOf(sim, faction) + amount, 0, 100);

    public static void Step(Simulation sim, float dt)
    {
        sim.CrackdownTimer = MathF.Max(0, sim.CrackdownTimer - dt);
        foreach (var k in sim.Wanted.Keys.ToList())
        {
            sim.Wanted[k] = MathF.Max(0, sim.Wanted[k] - DecayPerMinute * dt / 60f);
            if (sim.Wanted[k] <= 0) sim.Wanted.Remove(k);
        }
        if (sim.PlayerShip is not { } p || Reputation.RepublicOf(sim, sim.CurrentSystem) is not { } rep) { sim.ScanTimer = 0; return; }
        if (ContrabandAmount(sim, p) <= 0) { sim.ScanTimer = 0; return; }
        sim.ScanTimer += dt;
        if (sim.ScanTimer < ScanInterval) return;
        sim.ScanTimer = 0;
        if (sim.LawRng.NextDouble() < ScanChance * (sim.CrackdownTimer > 0 ? 2f : 1f)) Catch(sim, p, rep);
    }

    /// <summary>Tarama yakaladı: el koy, ceza kes, aranma ve itibar.</summary>
    public static void Catch(Simulation sim, Flight.Ship p, string faction)
    {
        float seized = 0, value = 0;
        foreach (var g in sim.Economy.Goods.Where(g => g.Contraband))
        {
            float n = p.CargoOf(g.Id);
            if (n <= 0) continue;
            seized += n; value += n * g.BasePrice;
            p.AddCargo(g.Id, -n);
        }
        float fine = MathF.Min(sim.Credits, MathF.Ceiling(value * FineFactor));
        sim.Credits -= fine;
        AddWanted(sim, faction, WantedPerCatch);
        Reputation.Add(sim, faction, -10);
        sim.LastScan = (seized, fine, faction);
    }

    /// <summary>Aranmayı cezayla kapat (o cumhuriyetin herhangi bir istasyonunda, aranırken de olur).</summary>
    public static TradeResult PayFine(Simulation sim, Flight.Ship player, string faction)
    {
        if (sim.DockedStation(player) is null) return TradeResult.NotDocked;
        if (Reputation.RepublicOf(sim, sim.CurrentSystem) != faction) return TradeResult.NoMarket;
        float fine = Fine(sim, faction);
        if (fine <= 0) return TradeResult.Ok;
        if (sim.Credits < fine) return TradeResult.NotEnoughCredits;
        sim.Credits -= fine;
        sim.Wanted.Remove(faction);
        return TradeResult.Ok;
    }
}
