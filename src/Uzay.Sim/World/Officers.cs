using Uzay.Sim.Flight;

namespace Uzay.Sim.World;

/// <summary>Commander (görev 103): filo komutanı; filo sınırı ve filo gemilerine hasar bonusu.</summary>
public enum OfficerRole { Pilot, Gunner, Engineer, Commander }

/// <summary>Adlı subay. Portrait: portre çizim numarası (Görev 38). Species: "human" ya da "orun".</summary>
public sealed record Officer(string Name, OfficerRole Role, int Level, int Portrait, string Species = "human");

/// <summary>
/// Subaylar (GDD MVP: 3 rol). Her rolden en çok bir subay oyuncu gemisinde görev yapar.
/// Pilot: itki ve dönüş; topçu: oyuncu silah hasarı; mühendis: kalkan yenilenmesi ve onarım indirimi.
/// Etki seviye başına %6 (seviye 1-3). İstasyonlarda her gün 2 aday çıkar (karar 341: havuz istasyona göre).
/// İşe alma ve ayırma yalnız istasyonda (karar 325). Günlük maaş ayrı ödenir (Crew.Step faturasına eklenir).
/// </summary>
public static class Officers
{
    public const float HirePerLevel = 500f;
    public const float WagePerLevel = 12f;
    public const float BonusPerLevel = 0.06f;
    public const int PortraitCount = 12;
    public const int CandidatesPerStation = 2;

    private static readonly string[] First = { "Ayla", "Deniz", "Kerem", "Mira", "Tuna", "Selin", "Baran", "Nehir", "Ozan", "Ece", "Emre", "Lale", "Arda", "Yaz", "Rüzgar", "Eflin" };
    private static readonly string[] Last = { "Karaca", "Demirtaş", "Yıldız", "Öztürk", "Aksoy", "Sarı", "Kaya", "Ergin", "Tekin", "Bulut", "Çelik", "Aydın" };
    private static readonly string[] OrunNames = { "Vel-Oru", "Tash-Iin", "Moru-Ek", "Saal-Vun" };

    public static float Bonus(Officer? o) => o is null ? 0f : BonusPerLevel * Math.Clamp(o.Level, 1, 3);
    public static float HireCost(Officer o) => HirePerLevel * o.Level;
    public static float Wages(Simulation sim) => sim.Officers.Sum(o => WagePerLevel * o.Level) + sim.Mech.Deputies.Sum(o => WagePerLevel * o.Level);
    public static Officer? Get(Simulation sim, OfficerRole role) => sim.Officers.FirstOrDefault(o => o.Role == role);
    public static string RoleKey(OfficerRole r) => "OFFICER_" + r.ToString().ToUpperInvariant();

    /// <summary>Bu istasyonda bugün işe alınabilir adaylar (seed + istasyon + gün ile belirli; alınan çıkar).</summary>
    public static List<Officer> Candidates(Simulation sim, Station st)
    {
        var rng = new Random(unchecked(sim.Galaxy.Seed * 977 + st.Id.GetStableHash() + sim.Day * 7919));
        var sys = sim.Galaxy.Systems.FirstOrDefault(s => s.Stations.Contains(st));
        bool orun = sys is { RareZone: true };
        var list = new List<Officer>();
        for (int i = 0; i < CandidatesPerStation; i++)
        {
            var role = (OfficerRole)rng.Next(4);
            int lvl = rng.NextDouble() < 0.15 ? 3 : rng.NextDouble() < 0.4 ? 2 : 1;
            bool alien = orun && i == 0;
            string name = alien ? OrunNames[rng.Next(OrunNames.Length)] : $"{First[rng.Next(First.Length)]} {Last[rng.Next(Last.Length)]}";
            var o = new Officer(name, role, lvl, rng.Next(PortraitCount), alien ? "orun" : "human");
            if (!sim.OfficersTaken.Contains(Key(st, o)) && sim.Officers.All(x => x.Name != o.Name)) list.Add(o);
        }
        return list;
    }

    private static string Key(Station st, Officer o) => $"{st.Id}|{o.Name}";

    public static TradeResult Hire(Simulation sim, Ship player, Station st, Officer o)
    {
        if (sim.DockedStation(player) != st) return TradeResult.NotDocked;
        if (Law.Refused(sim)) return TradeResult.Wanted;
        if (sim.WagesOwed > 0) return TradeResult.WagesOwed;
        if (sim.Credits < HireCost(o)) return TradeResult.NotEnoughCredits;
        sim.Credits -= HireCost(o);
        if (o.Role == OfficerRole.Commander) Command.HireCommander(sim, o); // komuta zinciri (14.12)
        else
        {
            sim.Officers.RemoveAll(x => x.Role == o.Role); // aynı roldeki eski subay istasyonda kalır
            sim.Officers.Add(o);
        }
        sim.OfficersTaken.Add(Key(st, o));
        Career.Add(sim, "officers_hired");
        Apply(sim);
        return TradeResult.Ok;
    }

    public static TradeResult Dismiss(Simulation sim, Ship player, OfficerRole role)
    {
        if (sim.DockedStation(player) is null) return TradeResult.NotDocked;
        if (sim.Officers.RemoveAll(x => x.Role == role) == 0) return TradeResult.NotEnoughStock;
        Apply(sim);
        return TradeResult.Ok;
    }

    /// <summary>Etkileri oyuncu gemisine yazar (her adım; gemi değişse de doğru kalır).</summary>
    public static void Apply(Simulation sim)
    {
        Command.Step(sim); // yedek komutan (Q466)
        if (sim.PlayerShip is not { } p) return;
        p.ThrustBonus = 1f + Bonus(Get(sim, OfficerRole.Pilot));
        p.DamageBonus = 1f + Bonus(Get(sim, OfficerRole.Gunner));
        p.ShieldBonus = 1f + 2f * Bonus(Get(sim, OfficerRole.Engineer));
        float cmd = (1f + Bonus(Get(sim, OfficerRole.Commander))) * Research.FleetDamage(sim);
        foreach (var s in sim.Ships)
            if (s.Ai == AI.AiKind.Wingman) { s.DamageBonus = cmd; s.ShieldBonus = cmd; }
        Command.Apply(sim);
    }

    /// <summary>Onarım ücreti çarpanı (mühendis: seviye başına %6 indirim).</summary>
    public static float RepairFactor(Simulation sim) => 1f - Bonus(Get(sim, OfficerRole.Engineer));
}
