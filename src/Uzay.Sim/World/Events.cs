using System.Numerics;
using Uzay.Sim.Data;

namespace Uzay.Sim.World;

/// <summary>Olmuş bir olay: kart metni için gereken bağlam (mal, istasyon, sistem, miktar).</summary>
public sealed record EventRecord(string Id, string Kind, string System, string? Good = null, string? StationKey = null, string? StationArg = null, float Amount = 0);

/// <summary>
/// Olay kartları (karar 360/391): takvim 4-7 dakikada bir, bulunulan sisteme uyan bir olay seçer.
/// Etki hemen uygulanır (stok, korsan, enkaz, moral, vergi, asteroit, denetim, işçi havuzu); süre sayacı yalnız denetimde var.
/// Oyunu durdurmaz; arayüz kartı köşede gösterir.
/// </summary>
public static class Events
{
    public static void Step(Simulation sim, float dt)
    {
        if (!sim.EventsEnabled || sim.Economy.Events.Count == 0 || sim.PlayerShip is null) return;
        if (sim.EventTimer < 0) sim.EventTimer = NextInterval(sim);
        sim.EventTimer -= dt;
        if (sim.EventTimer > 0) return;
        sim.EventTimer = NextInterval(sim);
        Fire(sim);
    }

    /// <summary>Olay aralığı; zorluk ayarındaki olay sıklığına bölünür (karar Q55, 14.12).</summary>
    private static float NextInterval(Simulation sim) =>
        (sim.Economy.EventIntervalMin + (float)sim.EventRng.NextDouble() * (sim.Economy.EventIntervalMax - sim.Economy.EventIntervalMin)) / MathF.Max(sim.Difficulty.EventFrequency, 0.05f);

    /// <summary>Bu sistemde anlamlı olayları ağırlıkla seç ve uygula. Uyan yoksa null.</summary>
    public static EventRecord? Fire(Simulation sim, string? forceId = null)
    {
        var options = sim.Economy.Events.Where(e => (forceId is null || e.Id == forceId) && Fits(sim, e)).ToList();
        if (options.Count == 0) return null;
        float total = options.Sum(e => e.Weight), roll = (float)sim.EventRng.NextDouble() * total;
        var pick = options[^1];
        foreach (var e in options) { roll -= e.Weight; if (roll <= 0) { pick = e; break; } }
        var rec = Apply(sim, pick);
        if (rec is null) return null;
        sim.EventLog.Add(rec);
        if (sim.EventLog.Count > 10) sim.EventLog.RemoveAt(0);
        sim.NewEvent = rec;
        LastWatch.Intercept(sim,rec);
        return rec;
    }

    private static bool Republic(Simulation sim) => Reputation.RepublicOf(sim, sim.CurrentSystem) is not null;

    public static bool Fits(Simulation sim, EventDef e) => e.Kind switch
    {
        "Shortage" or "Glut" => sim.Stations.Any(s => s.Market.Count > 0),
        "PirateRaid" => sim.PiratesEnabled && sim.PirateDesign is not null,
        "Convoy" => sim.TrafficEnabled && Republic(sim) && sim.Stations.Count >= 2,
        "Tax" => Republic(sim) && sim.Credits > 200,
        "Crackdown" => Republic(sim),
        "RichVein" => sim.Asteroids.Any(a => a.Amount > 0),
        "CrewOffer" => sim.Stations.Count > 0 && !Elders.ClosedHere(sim),
        "Morale" or "Distress" => true,
        "GateClosure" => GateClosure.Fits(sim),
        "StationRaid" => Defense.RaidFits(sim),
        _ => false,
    };

    private static EventRecord? Apply(Simulation sim, EventDef e)
    {
        var rng = sim.EventRng;
        string sys = sim.CurrentSystem.Name;
        var p = sim.PlayerShip!;
        switch (e.Kind)
        {
            case "Shortage":
            case "Glut":
            {
                var st = sim.Stations.Where(s => s.Market.Count > 0).ElementAt(rng.Next(sim.Stations.Count(s => s.Market.Count > 0)));
                var m = st.Market[rng.Next(st.Market.Count)];
                m.Stock = e.Kind == "Shortage" ? m.Stock * e.Amount : MathF.Max(m.Stock, m.Target) * e.Amount;
                return new EventRecord(e.Id, e.Kind, sys, m.Good, st.Def.NameKey, st.Def.NameArg);
            }
            case "PirateRaid":
            {
                int n = Math.Max(1, (int)e.Amount);
                for (int i = 0; i < n; i++) sim.SpawnPirateNear(p.Position, 90f);
                return new EventRecord(e.Id, e.Kind, sys, Amount: n);
            }
            case "Distress":
            {
                string[] goods = { "medicine", "electronics", "alloy", "machinery" };
                var have = goods.Where(g => sim.Economy.Goods.Any(x => x.Id == g)).ToArray();
                if (have.Length == 0) return null;
                string good = have[rng.Next(have.Length)];
                float ang = (float)(rng.NextDouble() * MathF.Tau);
                var pos = p.Position + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * 110f;
                sim.CurrentSystem.Wrecks.Add(new Wreck
                {
                    Id = sim.NextWreckId++, Position = pos, Life = Salvage.LootLife * 2,
                    Cargo = new Dictionary<string, float> { [good] = e.Amount },
                });
                return new EventRecord(e.Id, e.Kind, sys, good, Amount: e.Amount);
            }
            case "Convoy":
            {
                int n = 0;
                for (int i = 0; i < (int)e.Amount; i++) if (sim.SpawnTrader(midRoute: true) is not null) n++;
                return n == 0 ? null : new EventRecord(e.Id, e.Kind, sys, Amount: n);
            }
            case "Morale":
                sim.Morale = MathF.Min(100, sim.Morale + e.Amount);
                return new EventRecord(e.Id, e.Kind, sys, Amount: e.Amount);
            case "Tax":
            {
                float tax = MathF.Min(300, MathF.Ceiling(sim.Credits * e.Amount));
                sim.Credits -= tax;
                return new EventRecord(e.Id, e.Kind, sys, StationKey: sim.Galaxy.Faction(sim.CurrentSystem.Owner).NameKey, Amount: tax);
            }
            case "RichVein":
                foreach (var a in sim.Asteroids.Where(a => a.Amount > 0)) a.Amount *= 1 + e.Amount;
                return new EventRecord(e.Id, e.Kind, sys, Amount: e.Amount * 100);
            case "Crackdown":
                sim.CrackdownTimer = e.Amount;
                return new EventRecord(e.Id, e.Kind, sys, StationKey: sim.Galaxy.Faction(sim.CurrentSystem.Owner).NameKey, Amount: e.Amount / 60f);
            case "GateClosure":
            {
                var g = GateClosure.Close(sim, e.Amount, rng);
                if (g is null) return null;
                return new EventRecord(e.Id, e.Kind, sys, StationKey: sim.Galaxy.Faction(sim.CurrentSystem.Owner).NameKey, StationArg: sim.Galaxy[g.ToSystem].Name, Amount: e.Amount / 60f);
            }
            case "StationRaid":
            {
                var st = Defense.StartRaid(sim, Math.Max(1, (int)e.Amount), rng);
                if (st is null) return null;
                return new EventRecord(e.Id, e.Kind, sys, StationKey: st.Def.NameKey, StationArg: st.Def.NameArg, Amount: sim.Raid is null ? 0 : sim.Raid.Raiders.Count);
            }
            case "CrewOffer":
            {
                var st = sim.Stations[rng.Next(sim.Stations.Count)];
                sim.CrewPools[st.Id] = Crew.PoolMax;
                return new EventRecord(e.Id, e.Kind, sys, StationKey: st.Def.NameKey, StationArg: st.Def.NameArg, Amount: Crew.PoolMax);
            }
        }
        return null;
    }
}
