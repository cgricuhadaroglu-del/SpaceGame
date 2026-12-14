using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;

namespace Uzay.Sim.World;

/// <summary>
/// 21-24. tur (görev 477-576): doktrin çarpanları tek yerde, komuta menzili, savaş ağaları (seçkin nitelik 4),
/// işaretçiler arası atlama, keşif görevi, yıldız etkileri.
/// </summary>
public static class Round21
{
    public const float CommandRange = 150f, CommandBonus = 1.05f;
    public const float WarlordChance = 0.2f, WarlordTough = 1.2f, WarlordThreat = 1.15f;
    public const float BeaconJumpCost = 300f, BeaconJumpCooldown = 120f;
    public const float WhiteStarShield = 0.85f, BlueStarEnergy = 1.1f, RedStarRange = 0.9f;

    // ---- doktrin (görev 477-479): oyun ve denge aracı aynı çarpanları kullanır
    public static void ApplyDoctrine(Ship s, int d)
    {
        switch (d)
        {
            case 1: s.DamageBonus *= 1.1f; s.ShieldBonus *= 0.9f; break;      // saldırı
            case 2: s.ShieldBonus *= 1.25f; break;                             // savunma (görev 482: ölçümde zayıftı, hasar cezası kalktı)
            case 3: s.EvadeBonus += 0.1f; break;                               // çevik
        }
    }

    // ---- komuta menzili (görev 489-491): amiral gemisine yakın filo +%5 hasar
    public static float CommandRadius(Ship flagship) => CommandRange + flagship.Design.Radius;

    public static int OutOfCommand(Simulation sim) =>
        sim.PlayerShip is not { } p ? 0 : Fleet.Members(sim).Count(s => Vector2.Distance(s.Position, p.Position) > CommandRadius(p));

    public static void Apply(Simulation sim)
    {
        if (sim.PlayerShip is not { } p) return;
        float r = CommandRadius(p);
        foreach (var s in Fleet.Members(sim))
            if (Vector2.Distance(s.Position, p.Position) <= r) s.DamageBonus *= CommandBonus;
    }

    // ---- savaş ağası (görev 492-494)
    /// <summary>4. çağdan sonra seçkinlerin beşte biri savaş ağası: hem zırhlı hem keskin, üç kat ödül.</summary>
    public static void MaybeWarlord(Simulation sim, Ship s)
    {
        if (!s.Elite || Research.Era(sim) < 4) return;
        uint h = unchecked((uint)(s.Id * 2246822519u) ^ (uint)sim.Galaxy.Seed * 3266489917u);
        if ((h % 1000) / 1000f >= WarlordChance) return;
        s.EliteTrait = 4;
        s.Toughness *= WarlordTough;
        s.Threat *= WarlordThreat;
    }

    public static void OnEliteKill(Simulation sim, Ship dead)
    {
        if (dead.EliteTrait != 4) return;
        Round15.Bounty(sim); Round15.Bounty(sim); // üç kat ödül
        Career.Add(sim, "warlords");
        sim.Mech.LastWarlord = true;
    }

    // ---- işaretçiler arası atlama (görev 486-488)
    public static TradeResult CanBeaconJump(Simulation sim, int target)
    {
        if (target == sim.CurrentSystem.Id || target < 0 || target >= sim.Galaxy.Systems.Count) return TradeResult.NoMarket;
        if (!sim.Mech.Beacons.Contains(sim.CurrentSystem.Id) || !sim.Mech.Beacons.Contains(target)) return TradeResult.NeedsYard;
        if (sim.Battle is not null) return TradeResult.Busy;
        if (sim.Mech.BeaconJumpCd > 0) return TradeResult.Busy;
        if (sim.Credits < BeaconJumpCost) return TradeResult.NotEnoughCredits;
        if (!sim.Mech.God && Fuel.Have(sim) + 0.001f < Fuel.BeaconCost) return TradeResult.NoFuel; // hafif yakıt (14.12)
        return TradeResult.Ok;
    }

    public static TradeResult BeaconJump(Simulation sim, int target)
    {
        var r = CanBeaconJump(sim, target);
        if (r != TradeResult.Ok) return r;
        sim.Credits -= BeaconJumpCost;
        Fuel.TryPay(sim, Fuel.BeaconCost);
        sim.Mech.BeaconJumpCd = BeaconJumpCooldown;
        sim.WarpTo(target);
        Career.Add(sim, "beacon_jumps");
        return TradeResult.Ok;
    }

    // ---- keşif görevi (görev 502-505): uzak grup komşu sistemleri tarar
    /// <summary>Çalışma periyodunda bir kez: grubun sistemine en yakın taranmamış sistemi tarar. Dönen: taranan sistem ya da -1.</summary>
    public static int Explore(Simulation sim, int fromSystem)
    {
        var seen = new HashSet<int> { fromSystem };
        var queue = new Queue<int>(); queue.Enqueue(fromSystem);
        while (queue.Count > 0)
        {
            int c = queue.Dequeue();
            var sys = sim.Galaxy[c];
            if (!sys.Scanned)
            {
                sys.Scanned = true; sys.Known = true;
                foreach (var n in sim.Galaxy.Neighbors(c)) sim.Galaxy[n].Known = true;
                Career.Add(sim, "scans");
                Career.Add(sim, "group_scans");
                sim.Mech.LastGroupScan = sys.Name;
                return c;
            }
            foreach (var n in sim.Galaxy.Neighbors(c)) if (seen.Add(n)) queue.Enqueue(n);
        }
        return -1;
    }

    // ---- savunma çarpanları gerçekten işlesin (görev 480-481): sıyırma ve kalkan gücü
    /// <summary>
    /// Hedefin sıyırma payı gelen hasarı azaltır (kaçınma manevrası, Çevik doktrin); kalkan ayaktayken kalkan çarpanı
    /// (Savunma doktrin, kalkan duvarı, mühendis) gelen hasarı böler. Önceden EvadeBonus hiçbir yerde okunmuyordu.
    /// </summary>
    public static float DefenseFactor(Ship target)
    {
        float k = 1f - Math.Clamp(target.EvadeBonus, 0f, 0.5f);
        if (target.Shield > 0) k /= Math.Clamp(target.ShieldBonus, 0.8f, 1.5f);
        return k;
    }

    // ---- yıldız etkileri (görev 506-510)
    public static float StarShield(Simulation sim) => sim.CurrentSystem.StarType == "white" ? WhiteStarShield : 1f;

    public static float StarHit(Simulation sim, Projectile p) =>
        sim.CurrentSystem.StarType == "blue" && p.Type == DamageType.Energy ? BlueStarEnergy : 1f;

    /// <summary>Kırmızı cüce: sönük ışık, algılayıcı menzili %10 kısa (hedef bulma).</summary>
    public static float StarSensor(Simulation sim) => sim.CurrentSystem.StarType == "red" ? RedStarRange : 1f;

    public static string? StarEffectKey(Simulation sim) => sim.CurrentSystem.StarType switch
    {
        "white" => "STAR_FX_WHITE",
        "blue" => "STAR_FX_BLUE",
        "red" => "STAR_FX_RED",
        _ => null,
    };

    // ---- tarama verisi satışı (görev 551-553): keşif kazanca dönüşür
    public const float ScanDataPrice = 120f;

    public static int UnsoldScans(Simulation sim) => Math.Max(0, sim.Galaxy.Systems.Count(s => s.Scanned) - sim.Mech.SoldScans);

    public static float ScanDataValue(Simulation sim) => MathF.Round(UnsoldScans(sim) * ScanDataPrice * sim.Difficulty.Income);

    public static TradeResult SellScanData(Simulation sim, Ship player)
    {
        if (sim.DockedStation(player) is null) return TradeResult.NotDocked;
        if (Reputation.RepublicOf(sim, sim.CurrentSystem) is not { } rep) return TradeResult.NoMarket;
        int n = UnsoldScans(sim);
        if (n == 0) return TradeResult.NotSold;
        sim.Credits += ScanDataValue(sim);
        sim.Mech.SoldScans += n;
        Reputation.Add(sim, rep, MathF.Min(5, n * 0.5f));
        Career.Add(sim, "charts_sold", n);
        return TradeResult.Ok;
    }

    public static void Step(Simulation sim, float dt)
    {
        if (sim.Mech.BeaconJumpCd > 0) sim.Mech.BeaconJumpCd = MathF.Max(0, sim.Mech.BeaconJumpCd - dt);
    }
}
