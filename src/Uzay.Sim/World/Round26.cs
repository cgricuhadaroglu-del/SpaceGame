using System.Numerics;
using System.Runtime.CompilerServices;
using Uzay.Sim.AI;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;

namespace Uzay.Sim.World;

/// <summary>
/// Yerleşim etkisi (Cosmoteer kararı C1): parçaların komşuluğu savaşta görünür sonuç doğurur.
/// Reaktöre dokunan silah %10 hızlı dolar; radyatöre dokunan silah %30 az ısınır; motor egzozuna dokunan silah %20 fazla ısınır.
/// Tasarım başına bir kez hesaplanır.
/// </summary>
public static class Layout
{
    public const float ReactorFire = 1.10f, RadiatorHeat = 0.7f, EngineHeat = 1.2f;

    public sealed record Info(float[] Fire, float[] Heat, int ReactorLinked, int RadiatorLinked, int EngineHot);

    private static readonly ConditionalWeakTable<ShipDesign, Info> Cache = new();

    public static bool Touches(PlacedPart a, PlacedPart b)
    {
        var r = a.Rect; var o = b.Rect;
        const float e = 0.51f;
        bool xs = r.X - e < o.Right && o.X - e < r.Right;
        bool ys = r.Y - e < o.Bottom && o.Y - e < r.Bottom;
        return xs && ys && !(r.X < o.Right && o.X < r.Right && r.Y < o.Bottom && o.Y < r.Bottom);
    }

    public static bool IsGun(PartDef d) => d.IsGun;
    public static bool IsRadiator(PartDef d) => d.HasTag("radiator");

    public static Info For(ShipDesign d) => Cache.GetValue(d, Compute);

    private static Info Compute(ShipDesign d)
    {
        int n = d.Parts.Count;
        var fire = new float[n]; var heat = new float[n];
        int rl = 0, radl = 0, eh = 0;
        for (int i = 0; i < n; i++)
        {
            fire[i] = 1f; heat[i] = 1f;
            var p = d.Parts[i];
            if (!IsGun(p.Def)) continue;
            bool reactor = false, radiator = false, engine = false;
            for (int j = 0; j < n; j++)
            {
                if (j == i || !Touches(p, d.Parts[j])) continue;
                var q = d.Parts[j].Def;
                if (q.Category == PartCategory.Reactor) reactor = true;
                else if (IsRadiator(q)) radiator = true;
                else if (q.Category == PartCategory.Engine) engine = true;
            }
            if (reactor) { fire[i] = ReactorFire; rl++; }
            if (radiator) { heat[i] *= RadiatorHeat; radl++; }
            if (engine) { heat[i] *= EngineHeat; eh++; }
        }
        return new Info(fire, heat, rl, radl, eh);
    }

    public static float FireFactor(Ship s, int part) => For(s.Design).Fire[part];
}

/// <summary>
/// Isı (Cosmoteer kararı C4): gemi başına basit ısı barı. Atış ısıtır, gövde ve radyatör soğutur.
/// Isı tavana değerse silahlar yarı hızda ateşler, yarıya inene kadar. Aşırı yük modu: %25 hızlı atış, %80 fazla ısı.
/// Tasarım: ısı üretimi = silah hasarı × ısı katsayısı; soğutma gövde büyüklüğüyle büyür, radyatör parçası ekler.
/// </summary>
public static class Heat
{
    public const float PerDamage = 0.03f, BaseCap = 100f, CapPerCell = 3f, CoolPerCell = 0.15f, BaseCool = 4f;
    public const float RadiatorCool = 12f, RadiatorCap = 40f, OverloadFire = 1.25f, OverloadHeat = 1.8f, ResumeAt = 0.5f, SlowFire = 0.5f;

    // Thermal values belong to the built design, not to individual damage or heat states.
    // A rebuilt workshop design obtains its own values, and discarded designs can be collected.
    private sealed record Limits(float Capacity, float Cooling);
    private static readonly ConditionalWeakTable<ShipDesign, Limits> Thermal = new();
    private static Limits Calculate(ShipDesign d)
    {
        int cells = d.Hull.Cells;
        int radiators = d.Parts.Count(p => Layout.IsRadiator(p.Def));
        return new(BaseCap + CapPerCell * cells + RadiatorCap * radiators,
                   BaseCool + CoolPerCell * cells + RadiatorCool * radiators);
    }

    public static float Cap(ShipDesign d) => Thermal.GetValue(d, Calculate).Capacity;
    public static float Cool(ShipDesign d) => Thermal.GetValue(d, Calculate).Cooling;

    /// <summary>Bir atışın ısısı (komşuluk çarpanıyla).</summary>
    public static float ShotHeat(ShipDesign d, int part)
    {
        var def = d.Parts[part].Def;
        return def.Damage * Math.Max(1, def.Pellets) * PerDamage * Layout.For(d).Heat[part];
    }

    /// <summary>Tasarımın tam ateşte saniyelik ısı üretimi (aşırı yük yok).</summary>
    public static float Generation(ShipDesign d)
    {
        float g = 0;
        for (int i = 0; i < d.Parts.Count; i++)
        {
            var def = d.Parts[i].Def;
            if (!def.IsGun || def.FireRate <= 0) continue;
            g += ShotHeat(d, i) * def.SustainedRate * Layout.For(d).Fire[i];
        }
        return g + RoleGear.EngineHeat(d);
    }

    /// <summary>Üretim / soğutma: 1'in altı sürekli ateşte ısınmaz.</summary>
    public static float Ratio(ShipDesign d) => Generation(d) / MathF.Max(0.1f, Cool(d));

    /// <summary>Saniye cinsinden tam ateşte ısınma süresi; ısınmazsa sonsuz.</summary>
    public static float TimeToOverheat(ShipDesign d, bool overload = false)
    {
        float g = Generation(d) * (overload ? OverloadHeat * OverloadFire : 1f) - Cool(d);
        return g <= 0 ? float.PositiveInfinity : Cap(d) / g;
    }

    public static float FireFactor(Ship s) => (s.Overheated ? SlowFire : 1f) * (s.Overload ? OverloadFire : 1f) * (Capacitors.Feeding(s) ? Capacitors.OverloadFire : 1f);

    public static void OnShot(Ship s, int part)
    {
        s.Heat += ShotHeat(s.Design, part) * (s.Overload ? OverloadHeat : 1f) * (Capacitors.Feeding(s) ? Capacitors.OverloadHeat : 1f);
        if (s.Heat >= Cap(s.Design)) { s.Heat = Cap(s.Design); s.Overheated = true; }
    }

    public static void Cooling(Ship s, float dt)
    {
        if (s.Heat <= 0) return;
        s.Heat = MathF.Max(0, s.Heat - Cool(s.Design) * dt);
        if (s.Overheated && s.Heat <= Cap(s.Design) * ResumeAt) s.Overheated = false;
    }

    public static float Fraction(Ship s) => s.Heat / MathF.Max(1f, Cap(s.Design));

    /// <summary>Oyuncu ve filosu için aşırı yük aç/kapa (Ctrl+Y).</summary>
    public static bool ToggleOverload(Simulation sim)
    {
        if (sim.PlayerShip is not { } p) return false;
        bool on = !p.Overload;
        p.Overload = on;
        foreach (var s in Fleet.Members(sim)) s.Overload = on;
        sim.Mech.Overload = on;
        return on;
    }
}

/// <summary>Tasarım analizinin tek bulgusu: anahtar (çeviri), önem 0 bilgi / 1 uyarı / 2 ciddi, sayısal değer.</summary>
public readonly record struct DesignFinding(string Key, int Severity, float Value = 0);

/// <summary>
/// Tasarım analizi (Cosmoteer kararı C10): editörde yeni oyuncu için anlaşılır uyarılar.
/// Güç, itki, ısı, zırh, kalkan, silah açısı, komşuluk ve mermi durumunu tek listede verir.
/// </summary>
public static class DesignAnalysis
{
    public static List<DesignFinding> Analyze(ShipDesign d)
    {
        var f = new List<DesignFinding>();
        var guns = d.Parts.Where(p => p.Def.IsGun).ToList();
        float power = d.Parts.Sum(p => p.Def.PowerOutput), draw = d.Parts.Sum(p => p.Def.PowerDraw);
        float mass = d.Hull.Mass + d.Parts.Sum(p => p.Def.Mass), thrust = d.Parts.Sum(p => p.Def.Thrust);
        if (guns.Count == 0 && d.Parts.All(p => p.Def.Drones == 0)) f.Add(new("ANALYSIS_NO_WEAPONS", 1));
        if (draw > power) f.Add(new("ANALYSIS_POWER_SHORT", 2, draw - power));
        else if (power > 0 && draw / power > 0.9f) f.Add(new("ANALYSIS_POWER_TIGHT", 0, draw / power * 100));
        float tw = thrust / MathF.Max(1f, mass);
        if (thrust <= 0) f.Add(new("ANALYSIS_NO_ENGINE", 2));
        else if (tw < 3f) f.Add(new("ANALYSIS_SLOW", 1, tw));
        if (!d.Parts.Any(p => p.Def.Category == PartCategory.Armor)) f.Add(new("ANALYSIS_NO_ARMOR", 1));
        if (!d.Parts.Any(p => p.Def.ShieldCapacity > 0)) f.Add(new("ANALYSIS_NO_SHIELD", 0));
        float ratio = Heat.Ratio(d);
        if (ratio > 1.5f) f.Add(new("ANALYSIS_HEAT_HIGH", 2, Heat.TimeToOverheat(d)));
        else if (ratio > 1f) f.Add(new("ANALYSIS_HEAT", 1, Heat.TimeToOverheat(d)));
        var lay = Layout.For(d);
        if (guns.Count > 0 && lay.ReactorLinked == 0 && d.Parts.Any(p => p.Def.Category == PartCategory.Reactor)) f.Add(new("ANALYSIS_NO_REACTOR_LINK", 0));
        if (lay.EngineHot > 0) f.Add(new("ANALYSIS_ENGINE_HOT", 0, lay.EngineHot));
        if (guns.Any(p => p.Def.Magazine > 0) && d.Parts.Sum(p => p.Def.Magazine) < 20) f.Add(new("ANALYSIS_LOW_AMMO", 0));
        if (guns.Any(p => Logistics.IsSupplied(p.Def)))
        {
            var lg = Logistics.For(d);
            if (lg.Factor < 0.7f) f.Add(new("ANALYSIS_CREW_SLOW", 1, lg.Factor * 100));
            else if (lg.Factor < 0.95f) f.Add(new("ANALYSIS_CREW_TIGHT", 0, lg.Factor * 100));
            if (lg.Blocked > 0) f.Add(new("ANALYSIS_CREW_BLOCKED", 2, lg.Blocked));
        }
        // iç düzen (Cosmoteer): yaşam odası uzaklığı müdahale hızını belirler
        var room = Interior.For(d);
        if (d.Hull.Cells >= 40 && room.Homes > 0 && !d.Parts.Any(p => Logistics.IsQuarters(p.Def))) f.Add(new("ANALYSIS_NO_QUARTERS", 0));
        if (room.AvgResponse < 0.8f) f.Add(new("ANALYSIS_QUARTERS_FAR", 1, room.AvgResponse * 100));
        if (f.Count == 0 || f.All(x => x.Severity == 0)) f.Insert(0, new("ANALYSIS_GOOD", 0));
        return f;
    }

    /// <summary>En kötü bulgunun önemi (editör rozeti).</summary>
    public static int Worst(ShipDesign d) => Analyze(d).Max(x => x.Severity);
}

/// <summary>Tasarım siparişi (Cosmoteer C6): bir cumhuriyet belirli koşullarda gemi tasarımı ister.</summary>
public sealed record DesignOrder(string Faction, string Role, float MinDps, float MinAccel, float MinHp, float MaxPrice, float Reward, int Day);

/// <summary>Tasarım lisansı: teslim edilen tasarımdan gün başı telif; tavanlı ve süreli.</summary>
public sealed record DesignLicense(string Faction, string Design, float PerDay, int UntilDay);

/// <summary>
/// Geç oyun tasarımcılığı (Cosmoteer C6, görev 616-619): 3. çağdan itibaren cumhuriyet istasyonlarında tasarım siparişi.
/// Koşulları karşılayan tasarımı teslim et: ödül + lisans. Lisans telifi ekonomiyi bozmasın diye tavanlı:
/// lisans başına günlük en çok 150, toplam günde en çok 400, aynı anda en çok 3 lisans, 20 gün.
/// </summary>
public static class DesignOrders
{
    public const int MinEra = 3, MaxLicenses = 3, LicenseDays = 20, OfferEveryDays = 4;
    public const float RoyaltyShare = 0.02f, PerLicenseCap = 150f, DailyCap = 400f;
    public static readonly string[] Roles = { "gunship", "interceptor", "tank" };

    /// <summary>İstasyondaki güncel sipariş (gün ve sisteme göre belirlenimci); yoksa null.</summary>
    public static DesignOrder? Offer(Simulation sim)
    {
        if (Research.Era(sim) < MinEra) return null;
        if (Reputation.RepublicOf(sim, sim.CurrentSystem) is not { } f) return null;
        int slot = sim.Day / OfferEveryDays;
        if (sim.Mech.OrdersDone.Contains($"{sim.CurrentSystem.Id}/{slot}")) return null;
        var rng = new Random(unchecked(sim.Galaxy.Seed * 7 + sim.CurrentSystem.Id * 131 + slot * 17));
        string role = Roles[rng.Next(Roles.Length)];
        int era = Research.Era(sim);
        float k = 1f + 0.5f * (era - MinEra);
        return role switch
        {
            "interceptor" => new DesignOrder(f, role, 30 * k, 9f, 0, 9000 * k, 4000 * era, slot),
            "tank" => new DesignOrder(f, role, 20 * k, 0, 1500 * k, 30000 * k, 5000 * era, slot),
            _ => new DesignOrder(f, role, 120 * k, 3f, 600 * k, 25000 * k, 5000 * era, slot),
        };
    }

    public static float Accel(ShipDesign d) => d.Stats.MainThrust / MathF.Max(1f, d.Stats.Mass);

    /// <summary>Tasarım siparişin hangi koşulunu karşılamıyor (çeviri anahtarları); boşsa uygun.</summary>
    public static List<string> Misses(DesignOrder o, ShipDesign d)
    {
        var m = new List<string>();
        if (d.Stats.Dps < o.MinDps) m.Add("ORDER_MISS_DPS");
        if (Accel(d) < o.MinAccel) m.Add("ORDER_MISS_SPEED");
        if (d.Stats.Hp < o.MinHp) m.Add("ORDER_MISS_HP");
        if (Fleet.Price(d) > o.MaxPrice) m.Add("ORDER_MISS_PRICE");
        if (d.Stats.PowerBalance < 0) m.Add("ORDER_MISS_POWER");
        return m;
    }

    public static float Royalty(ShipDesign d) => MathF.Min(PerLicenseCap, MathF.Round(Fleet.Price(d) * RoyaltyShare));

    public static TradeResult Deliver(Simulation sim, ShipDesign d)
    {
        if (sim.PlayerShip is not { } p || sim.DockedStation(p) is null) return TradeResult.NotDocked;
        if (Offer(sim) is not { } o) return TradeResult.NoMarket;
        if (Misses(o, d).Count > 0) return TradeResult.NotSold;
        sim.Credits += MathF.Round(o.Reward * sim.Difficulty.Income);
        sim.Mech.OrdersDone.Add($"{sim.CurrentSystem.Id}/{o.Day}");
        sim.Mech.Licenses.RemoveAll(l => l.UntilDay < sim.Day);
        if (sim.Mech.Licenses.Count >= MaxLicenses) sim.Mech.Licenses.RemoveAt(0); // en eskisi yerini yenisine bırakır
        sim.Mech.Licenses.Add(new DesignLicense(o.Faction, d.Blueprint.Id, Royalty(d), sim.Day + LicenseDays));
        Reputation.Add(sim, o.Faction, 3);
        Career.Add(sim, "design_orders");
        return TradeResult.Ok;
    }

    /// <summary>Günlük telif: süresi dolanlar düşer, toplam tavanlı.</summary>
    public static float DailyRoyalty(Simulation sim) =>
        MathF.Min(DailyCap, sim.Mech.Licenses.Where(l => l.UntilDay >= sim.Day).Sum(l => MathF.Min(PerLicenseCap, l.PerDay)));

    public static void OnNewDay(Simulation sim)
    {
        float r = DailyRoyalty(sim);
        sim.Mech.Licenses.RemoveAll(l => l.UntilDay < sim.Day);
        if (r <= 0) return;
        sim.Credits += MathF.Round(r * sim.Difficulty.Income);
        Career.Add(sim, "royalties", r);
    }
}

/// <summary>Arena raporu: kazanan (1 = A, 2 = B, 0 = berabere), süre, iki tarafın verdiği hasar, kayıp ve aşırı ısınma.</summary>
public sealed record ArenaReport(int Winner, float Time, float DamageA, float DamageB, int LostA, int LostB, int CountA, int CountB, float OverheatA, float OverheatB);

/// <summary>
/// Test arenası ve tasarım düellosu (Cosmoteer C2 + C9): kaynak harcamadan, başsız ve belirlenimci dövüş.
/// Çağıran tek sistemlik geçici bir dünya kurar; arena iki tarafı karşılıklı dizer ve sonuna kadar oynatır.
/// Düello: dosyadan içe aktarılan rakip tasarım B tarafına konur.
/// </summary>
public static class Arena
{
    public const float MaxSeconds = 180f, Gap = 70f;

    public static ArenaReport Fight(Simulation sim, ShipDesign a, int countA, ShipDesign b, int countB, float maxSeconds = MaxSeconds)
    {
        sim.PiratesEnabled = false; sim.TrafficEnabled = false; sim.EventsEnabled = false;
        sim.Mech.ResearchAll = true;
        var origin = new Vector2(500, 500);
        var sa = new List<Ship>(); var sb = new List<Ship>();
        for (int i = 0; i < countA; i++)
        {
            var s = sim.Spawn(a, origin + new Vector2(-Gap / 2 - (i / 4) * (a.Radius * 2.5f + 6), ((i % 4) - 1.5f) * (a.Radius * 2.5f + 6)), 0, 0, AiKind.Pirate);
            s.AiRole = PirateRole.Flanker; s.SurrenderRolled = true; sa.Add(s); // arenada teslim olma zarı yok (14.12: düellolar 5 sn'de bitiyordu)
        }
        for (int i = 0; i < countB; i++)
        {
            var s = sim.Spawn(b, origin + new Vector2(Gap / 2 + (i / 4) * (b.Radius * 2.5f + 6), ((i % 4) - 1.5f) * (b.Radius * 2.5f + 6)), MathF.PI, 1, AiKind.Pirate);
            s.AiRole = PirateRole.Flanker; s.SurrenderRolled = true; sb.Add(s);
        }
        float hpA0 = sa.Sum(Hp), hpB0 = sb.Sum(Hp), t = 0, ohA = 0, ohB = 0;
        const float dt = 1f / 60f;
        while (t < maxSeconds)
        {
            sim.Update(dt);
            t += dt;
            ohA += dt * sa.Count(s => !s.Destroyed && s.Overheated) / MathF.Max(1, countA);
            ohB += dt * sb.Count(s => !s.Destroyed && s.Overheated) / MathF.Max(1, countB);
            bool aDead = sa.All(Out), bDead = sb.All(Out);
            if (aDead || bDead) break;
        }
        int lostA = sa.Count(Out), lostB = sb.Count(Out);
        float dmgA = hpB0 - sb.Sum(Hp), dmgB = hpA0 - sa.Sum(Hp);
        int winner = lostB == countB && lostA < countA ? 1 : lostA == countA && lostB < countB ? 2
            : dmgA > dmgB * 1.05f ? 1 : dmgB > dmgA * 1.05f ? 2 : 0;
        return new ArenaReport(winner, t, dmgA, dmgB, lostA, lostB, countA, countB, ohA, ohB);
    }

    private static bool Out(Ship s) => s.Destroyed || s.Disabled;
    private static float Hp(Ship s) => s.Destroyed ? 0 : MathF.Max(0, s.HullHp) + s.PartHp.Sum(h => MathF.Max(0, h)) + MathF.Max(0, s.Shield);

    /// <summary>Düello dosyasından tasarım (JSON blueprint). Geçersizse null ve nedenleri.</summary>
    public static (ShipDesign? Design, string Error) LoadDuel(string json, GameCatalog cat)
    {
        try
        {
            var bp = System.Text.Json.JsonSerializer.Deserialize<Blueprint>(json, GameCatalog.JsonOptions);
            if (bp is null) return (null, "DUEL_ERR_EMPTY");
            if (!cat.Hulls.ContainsKey(bp.Hull)) return (null, "DUEL_ERR_HULL");
            if (bp.Parts.Any(p => !cat.Parts.ContainsKey(p.Part))) return (null, "DUEL_ERR_PART");
            var r = ShipBuilder.Build(bp, cat);
            return r.Design is null ? (null, "DUEL_ERR_INVALID") : (r.Design, "");
        }
        catch (System.Text.Json.JsonException) { return (null, "DUEL_ERR_JSON"); }
    }
}

/// <summary>
/// Yumuşak başlangıç bölgesi (Cosmoteer C10): ilk çağda başlangıç sistemi ve komşularına akın filosu gelmez,
/// korsan baskın aralığı uzar. Yeni oyuncu ilk gemisini rahat kurar.
/// </summary>
public static class SoftStart
{
    public const int Jumps = 1;
    public const float PirateDelay = 1.5f;
    /// <summary>Korumalı bölgede aynı anda dolaşan başıboş korsan (v0.72; önce tehlike 0 değeri olan 2, bir fazlasına da izin vardı).</summary>
    public const int MaxPirates = 1;

    public static bool Active(Simulation sim) => Research.Era(sim) < 2 && !sim.Mech.ResearchAll;

    public static bool Protected(Simulation sim, int system)
    {
        if (!Active(sim)) return false;
        int start = sim.Galaxy.StartSystem;
        return system == start || (sim.Galaxy.Path(start, system) is { } p && p.Count <= Jumps);
    }
}

/// <summary>
/// Büyük savaş ölçeği (karar 463-464, Cosmoteer C5): sahnede tam simülasyon tavanı.
/// Gemi sayısı tavanı aşınca oyuncudan uzak gemilerin yapay zekâsı her karede değil, kademeli düşünür
/// (son emri sürdürür); uçuş ve savaş adımı tam kalır. Yakındaki gemiler her zaman tam.
/// </summary>
public static class SimLod
{
    public const int FullSimCap = 120;
    public const float NearRange = 450f;
    public const int FarThinkEvery = 3;

    public static bool SkipThink(Simulation sim, Ship s, long tick, int count, Vector2 focus)
    {
        if (count <= FullSimCap || s.Ai == AiKind.Wingman && s.Group == 0) return false;
        if (Vector2.DistanceSquared(s.Position, focus) < NearRange * NearRange) return false;
        return (tick + s.Id) % FarThinkEvery != 0;
    }
}
