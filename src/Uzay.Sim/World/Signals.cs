using System.Numerics;
using Uzay.Sim.Flight;

namespace Uzay.Sim.World;

/// <summary>
/// Aktif sensör taraması ve gizli sinyaller (görev 107-108; GDD: sis + belirsiz ipuçları, keşif ödülleri).
/// Her sistemde seed'e bağlı 0-3 gizli sinyal vardır. Q (ping) 30 sn bekleme ile 260 birim içindekileri ortaya çıkarır;
/// tarayıcı parçası menzili ikiye katlar. Bulunan sinyalin yanında yavaşlayıp 3 sn beklemek onu çözer:
/// - cache (depo): değerli mal enkazı;
/// - data (veri önbelleği): araştırma +8 ve 2 kapı ötesi haritada belirir;
/// - derelict (terk edilmiş gemi): filoda yer varsa yarı hasarlı bir filo gemisi katılır, yoksa hurdası (kredi);
/// - ambush (pusu): 2 + tehlike korsan çıkar (sinyal yalnızca yakından ayırt edilemez).
/// </summary>
public static class Signals
{
    public const float PingRange = 260f;
    public const float PingCooldown = 30f;
    public const float ResolveRange = 14f;
    public const float ResolveTime = 3f;
    public static readonly string[] Kinds = { "cache", "data", "derelict", "ambush", "stash", "relic", "survivors" };

    /// <summary>Sistemin sinyalleri (ilk kez sorulduğunda belirlenimci üretilir).</summary>
    public static List<Signal> Of(Simulation sim, StarSystem sys)
    {
        if (!sim.Mech.SignalSystems.Contains(sys.Id))
        {
            sim.Mech.SignalSystems.Add(sys.Id);
            var rng = new Random(unchecked(sim.Galaxy.Seed * 389 + sys.Id * 6151 + 5));
            int n = rng.NextDouble() < 0.35 ? 0 : 1 + rng.Next(3);
            // sistem karakteri sayıyı ve öne çıkan türü eğer; başka tek seferlik içeriği olmayan sistemde en az bir sinyal (14.12)
            var trait = SystemTraits.Of(sim.Galaxy, sys);
            n = Math.Clamp(n + trait.SignalDelta, 0, 4);
            if (n == 0 && !HasOtherContent(sim, sys)) n = 1;
            if (sys.Id == sim.Galaxy.StartSystem) n = 1;
            for (int i = 0; i < n; i++)
            {
                double r = rng.NextDouble();
                string kind = r < 0.28 ? "cache" : r < 0.48 ? "data" : r < 0.63 ? "derelict" : r < 0.78 ? "ambush" : r < 0.86 ? "stash" : r < 0.93 ? "relic" : "survivors";
                if (trait.Signal.Length > 0 && (i == 0 || rng.NextDouble() < 0.35)) kind = trait.Signal;
                if (sys.Id == sim.Galaxy.StartSystem) kind = "cache";
                if (kind == "ambush" && sys.Danger == 0) kind = "cache";
                float ang = (float)(rng.NextDouble() * MathF.Tau), dist = 120f + (float)rng.NextDouble() * 200f;
                var pos = sys.StarPosition + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * dist;
                sim.Mech.Signals.Add(new Signal(sys.Id, i, kind, pos.X, pos.Y, false, false));
            }
        }
        return sim.Mech.Signals.Where(s => s.System == sys.Id).ToList();
    }

    /// <summary>Sistemde sinyal dışında tek seferlik içerik var mı: yan hikâye çapası, benzersiz olay, kadim yer.</summary>
    public static bool HasOtherContent(Simulation sim, StarSystem sys) =>
        sys.Ruin is not null || sys.InscribedGate is not null || sys.Mega is not null
        || sim.Mech.Uniques.Any(u => u.System == sys.Id && !u.Done)
        || sim.MainStory.Arcs.Any(a => a.Anchor == sys.Id && !a.Done);

    public static float Range(Ship p) => p.Design.Parts.Any(x => x.Def.Id == "scanner") ? PingRange * 2 : PingRange;

    /// <summary>Ping: menzildeki gizli sinyalleri bulur. Döner: yeni bulunan sayısı, -1 = bekleme sürüyor.</summary>
    public static int Ping(Simulation sim)
    {
        if (sim.PlayerShip is not { } p) return 0;
        if (sim.Mech.PingCooldown > 0) return -1;
        sim.Mech.PingCooldown = PingCooldown * Research.PingCooldown(sim);
        sim.Mech.PingFlash++;
        float range = Range(p) * Research.PingRange(sim);
        int found = 0;
        foreach (var s in Of(sim, sim.CurrentSystem))
        {
            if (s.Found || Vector2.Distance(new Vector2(s.X, s.Y), p.Position) > range) continue;
            Replace(sim, s, s with { Found = true });
            found++;
        }
        Career.Add(sim, "pings");
        return found;
    }

    private static void Replace(Simulation sim, Signal old, Signal now)
    {
        int i = sim.Mech.Signals.IndexOf(old);
        if (i >= 0) sim.Mech.Signals[i] = now;
    }

    public static IEnumerable<Signal> Visible(Simulation sim) =>
        sim.Mech.Signals.Where(s => s.System == sim.CurrentSystem.Id && s.Found && !s.Done);

    public static void Step(Simulation sim, float dt)
    {
        sim.Mech.PingCooldown = MathF.Max(0, sim.Mech.PingCooldown - dt);
        sim.Mech.Resolving = null;
        if (sim.PlayerShip is not { } p) { sim.Mech.SignalProgress = 0; return; }
        var near = Visible(sim).FirstOrDefault(s => Vector2.Distance(new Vector2(s.X, s.Y), p.Position) < ResolveRange);
        if (near is null || p.Velocity.Length() > 4f) { sim.Mech.SignalProgress = 0; return; }
        sim.Mech.Resolving = near;
        sim.Mech.SignalProgress += dt / ResolveTime;
        if (sim.Mech.SignalProgress < 1f) return;
        sim.Mech.SignalProgress = 0;
        Resolve(sim, near);
    }

    public static string Resolve(Simulation sim, Signal s)
    {
        Replace(sim, s, s with { Done = true, Found = true });
        Contracts.Advance(sim, Contracts.SignalJob, s.System);
        var p = sim.PlayerShip;
        var pos = new Vector2(s.X, s.Y);
        var rng = new Random(unchecked(sim.Galaxy.Seed * 71 + s.System * 977 + s.Index));
        string detail = "";
        switch (s.Kind)
        {
            case "cache":
            {
                string[] goods = { "electronics", "machinery", "medicine", "crystal", "repair_kit" };
                var have = goods.Where(g => sim.Economy.Goods.Any(x => x.Id == g)).ToArray();
                string good = have.Length > 0 ? have[rng.Next(have.Length)] : "iron_ore";
                int n = 3 + rng.Next(6);
                sim.CurrentSystem.Wrecks.Add(new Wreck { Id = sim.NextWreckId++, Position = pos + new Vector2(4, 0), Cargo = new Dictionary<string, float> { [good] = n }, Life = 1800 });
                detail = good;
                break;
            }
            case "data":
            {
                sim.Mech.ResearchBonus += 8;
                foreach (var n in sim.Galaxy.Neighbors(s.System))
                    foreach (var m in sim.Galaxy.Neighbors(n).Append(n)) sim.Galaxy[m].Known = true;
                break;
            }
            case "derelict":
            {
                var designs = sim.ShipyardDesigns.Where(x => x.Hull.SizeClass <= 1).ToList(); // terk edilmiş gemi küçük/orta olur
                if (designs.Count == 0 || p is null) { sim.Credits += 400; detail = "scrap"; break; }
                var d = designs[rng.Next(designs.Count)];
                if (Fleet.HasRoom(sim, d))
                {
                    var ship = Fleet.Add(sim, d, pos, p.Style);
                    ship.HullHp = ship.HullMax * 0.5f;
                    detail = d.Blueprint.NameKey;
                }
                else { sim.Credits += MathF.Round(Fleet.Price(d) * 0.2f); detail = "scrap"; }
                break;
            }
            case "stash": // zula: düz kredi, çağla büyür
            {
                float pay = MathF.Round((220 + rng.Next(8) * 30) * (1f + 0.5f * Math.Max(0, Research.Era(sim) - 1)) * sim.Difficulty.Income);
                sim.Credits += pay;
                detail = pay.ToString("0", System.Globalization.CultureInfo.InvariantCulture);
                break;
            }
            case "relic": // kadim kırıntı: araştırma
            {
                sim.Mech.ResearchBonus += 15;
                Career.Add(sim, "relics");
                break;
            }
            case "survivors": // kazazedeler: sistemin sahibiyle (yoksa ilk cumhuriyetle) itibar, moral
            {
                string who = Reputation.RepublicOf(sim, sim.Galaxy[s.System]) ?? Reputation.Republics(sim).FirstOrDefault() ?? "";
                if (who.Length > 0) Reputation.Add(sim, who, 4);
                sim.Morale = Math.Clamp(sim.Morale + 5, 0, 100);
                detail = who;
                break;
            }
            case "ambush":
            {
                int n = 2 + sim.CurrentSystem.Danger;
                for (int i = 0; i < n; i++) sim.SpawnPirateNear(pos, 70f);
                break;
            }
        }
        Career.Add(sim, "signals");
        sim.Mech.LastSignal = s.Kind + "|" + detail;
        return s.Kind;
    }
}
