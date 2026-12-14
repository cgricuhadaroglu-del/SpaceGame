namespace Uzay.Sim.World;

public enum SpyKind { Info, Sabotage, Tech }

/// <summary>Süren casus görevi.</summary>
public sealed record SpyMission(string Target, SpyKind Kind, float Remaining, int Seed);

/// <summary>Biten casus görevinin sonucu (arayüz bildirimi okuyup sıfırlar).</summary>
public sealed record SpyReport(string Target, SpyKind Kind, bool Caught, int Systems, string? StationKey, string? StationArg, string? Good);

/// <summary>
/// Casusluk (karar 358: bilgi + sabotaj, sızma ağı yok; 359: yakalanan ajan kaybolur + ilişki düşer, savaş çıkmaz).
/// Dost istasyonda (cumhuriyet ya da küçük güç) başka bir güce ajan gönderilir; görev bir oyun günü sürer.
/// - Bilgi: hedef gücün bütün sistemleri haritada açılır, istasyon fiyatları fiyat defterine yazılır.
/// - Sabotaj: hedef gücün rastgele bir istasyonunda bir malın stoğu çöker (kıtlık, yüksek fiyat: ticaret fırsatı).
/// Yakalanırsa ajan ve para gider, hedef güçle itibar düşer. Aynı anda en çok 2 görev.
/// </summary>
public static class Espionage
{
    public const int MaxActive = 2;
    public const float InfoCost = 600f;
    public const float SabotageCost = 1200f;
    public const float InfoCatch = 0.15f;
    public const float SabotageCatch = 0.35f;
    public const float CaughtRep = 15f;
    public const float SabotageShare = 0.1f;
    /// <summary>Teknoloji çalma (kullanıcı kararı 14.12 02:58Z: tersine mühendislik kalır + casuslukla teknoloji çalma eklenir; yakalanırsa ilişki düşer).
    /// Başarılı ajan, açılabilir en ucuz teknolojinin bedelinin <see cref="TechShare"/> kadarını araştırma puanı olarak getirir:
    /// çağ ve süre kilitlerini aşmaz (uzun teknoloji eğrisi korunur). Yakalanırsa itibar kaybı iki katıdır.</summary>
    public const float TechCost = 2000f, TechCatch = 0.45f, TechShare = 0.5f, TechFallback = 20f;

    public static float Cost(SpyKind k) => k switch { SpyKind.Info => InfoCost, SpyKind.Sabotage => SabotageCost, _ => TechCost };
    public static float CatchChance(SpyKind k) => k switch { SpyKind.Info => InfoCatch, SpyKind.Sabotage => SabotageCatch, _ => TechCatch };
    public static float CaughtLoss(SpyKind k) => k == SpyKind.Tech ? CaughtRep * 2 : CaughtRep;

    /// <summary>Bu istasyondan ajan gönderilebilecek güçler: istasyonun sahibi dışındaki cumhuriyetler ve küçük güçler.</summary>
    public static IEnumerable<string> Targets(Simulation sim)
    {
        var here = Reputation.RepublicOf(sim, sim.CurrentSystem);
        if (here is null) return Enumerable.Empty<string>();
        return Reputation.Republics(sim).Where(f => f != here);
    }

    public static TradeResult Send(Simulation sim, Flight.Ship player, Station st, string target, SpyKind kind)
    {
        if (sim.DockedStation(player) != st) return TradeResult.NotDocked;
        if (!Targets(sim).Contains(target)) return TradeResult.NoMarket;
        if (sim.Spies.Count >= MaxActive) return TradeResult.NoSpace;
        float cost = Cost(kind);
        if (sim.Credits < cost) return TradeResult.NotEnoughCredits;
        sim.Credits -= cost;
        int seed = unchecked(sim.Galaxy.Seed * 17 + (int)Career.Get(sim, "spy_missions") * 131 + target.GetHashCode());
        sim.Spies.Add(new SpyMission(target, kind, Crew.DaySeconds, seed));
        Career.Add(sim, "spy_missions");
        return TradeResult.Ok;
    }

    public static void Step(Simulation sim, float dt)
    {
        for (int i = sim.Spies.Count - 1; i >= 0; i--)
        {
            var m = sim.Spies[i];
            float left = m.Remaining - dt;
            if (left > 0) { sim.Spies[i] = m with { Remaining = left }; continue; }
            sim.Spies.RemoveAt(i);
            sim.LastSpy = Resolve(sim, m);
        }
    }

    public static SpyReport Resolve(Simulation sim, SpyMission m)
    {
        var rng = new Random(m.Seed);
        if (rng.NextDouble() < CatchChance(m.Kind))
        {
            Reputation.Add(sim, m.Target, -CaughtLoss(m.Kind));
            Career.Add(sim, "spies_caught");
            return new SpyReport(m.Target, m.Kind, true, 0, null, null, null);
        }
        if (m.Kind == SpyKind.Tech) return Steal(sim, m);
        var systems = sim.Galaxy.Systems.Where(s => s.Owner == m.Target).ToList();
        if (m.Kind == SpyKind.Info)
        {
            foreach (var s in systems)
            {
                s.Known = true;
                foreach (var st in s.Stations) PriceBook.Record(sim, st, s.Id);
            }
            return new SpyReport(m.Target, m.Kind, false, systems.Count, null, null, null);
        }
        var stations = systems.SelectMany(s => s.Stations).Where(st => st.Market.Count > 0).ToList();
        if (stations.Count == 0) return new SpyReport(m.Target, m.Kind, false, 0, null, null, null);
        var hit = stations[rng.Next(stations.Count)];
        var entry = hit.Market[rng.Next(hit.Market.Count)];
        entry.Stock *= SabotageShare;
        Career.Add(sim, "sabotages");
        return new SpyReport(m.Target, m.Kind, false, 0, hit.Def.NameKey, hit.Def.NameArg, entry.Good);
    }

    /// <summary>Teknoloji çalma sonucu: Good = teknoloji id (yoksa null), Systems = kazanılan araştırma puanı.</summary>
    private static SpyReport Steal(Simulation sim, SpyMission m)
    {
        var t = Research.Techs.Where(x => Research.Available(sim, x)).OrderBy(x => ResearchQueue.Cost(sim, x)).FirstOrDefault();
        float pts = t is null ? TechFallback : MathF.Round(ResearchQueue.Cost(sim, t) * TechShare);
        sim.Mech.ResearchExtra += pts;
        Career.Add(sim, "tech_stolen");
        return new SpyReport(m.Target, m.Kind, false, (int)pts, null, null, t?.Id);
    }
}
