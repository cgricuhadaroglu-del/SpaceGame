using System.Numerics;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;

namespace Uzay.Sim.World;

/// <summary>Uzay öğesi: tür, yer, yarıçap (türe göre anlamı değişir).</summary>
public sealed record Celestial(string Kind, Vector2 Pos, float Radius);

/// <summary>
/// Uzay öğeleri (tur 35, kullanıcı 19:15Z: "tüm uzay öğelerini ekle, kara delik vb."). Tohumdan türer, kayıt gerektirmez.
/// Kara delik: çeker, olay ufkunda gövdeyi ezer. Pulsar: aralıklı darbe kalkanı düşürür ve sistemleri bozar.
/// Kuyruklu yıldız: sistemde dolaşır, yanına varınca buz ve kristal verir. Çift yıldız: parlama algılayıcıyı kısar.
/// Asteroit kuşağı: içindeki gemi zor görülür (pusu ve saklanma). Her biri ilk yaklaşmada araştırma puanı verir.
/// Galaksi başına en az bir kara delik ve bir pulsar vardır.
/// </summary>
public static class Celestials
{
    public static readonly string[] Kinds = { "blackhole", "pulsar", "comet", "binary", "belt" };
    public const float Chance = 0.45f;
    public const float PullRange = 240f, Horizon = 12f, PullForce = 16f, HorizonDamage = 0.1f;
    public const float PulsePeriod = 18f, PulseWarn = 3f, PulseRange = 300f, PulseShield = 0.4f, PulseIon = 2f;
    public const float BinaryGlare = 0.8f, BeltWidth = 26f, BeltDetect = 0.55f;
    public const float ScanReach = 110f, ScanTime = 4f, CometReach = 22f;

    private static int Special(Simulation sim, int salt)
    {
        int n = sim.Galaxy.Systems.Count;
        if (n <= 2) return -1;
        var rng = new Random(unchecked(sim.Galaxy.Seed * 6151 + salt));
        for (int t = 0; t < 20; t++)
        {
            int id = rng.Next(n);
            if (id != sim.Galaxy.StartSystem && !SoftStart.Protected(sim, id)) return id;
        }
        return -1;
    }

    public static int BlackHoleSystem(Simulation sim) => Special(sim, 1);
    public static int PulsarSystem(Simulation sim) { int p = Special(sim, 2); return p == BlackHoleSystem(sim) ? Special(sim, 3) : p; }

    public static List<Celestial> For(Simulation sim, StarSystem sys)
    {
        var list = new List<Celestial>();
        if (sys.Id == sim.Galaxy.StartSystem) return list;
        var rng = new Random(unchecked(sim.Galaxy.Seed * 2203 + sys.Id * 499));
        string? kind = null;
        if (sys.Id == BlackHoleSystem(sim)) kind = "blackhole";
        else if (sys.Id == PulsarSystem(sim)) kind = "pulsar";
        else if (rng.NextDouble() < Chance)
        {
            double r = rng.NextDouble();
            kind = r < 0.08 ? "blackhole" : r < 0.2 ? "pulsar" : r < 0.5 ? "comet" : r < 0.72 ? "binary" : "belt";
        }
        if (kind is null) return list;
        float a = (float)(rng.NextDouble() * MathF.Tau);
        var dir = new Vector2(MathF.Cos(a), MathF.Sin(a));
        switch (kind)
        {
            case "blackhole":
            case "pulsar":
            {
                // kapı ve istasyonlardan uzak bir yer
                Vector2 pos = default;
                for (int t = 0; t < 16; t++)
                {
                    float aa = (float)(rng.NextDouble() * MathF.Tau), rr = 330f + (float)rng.NextDouble() * 160f;
                    pos = sys.StarPosition + new Vector2(MathF.Cos(aa), MathF.Sin(aa)) * rr;
                    float clear = kind == "blackhole" ? PullRange * 0.6f : 120f;
                    if (sys.Gates.All(g => Vector2.Distance(g.Position, pos) > clear) && sys.Stations.All(s => Vector2.Distance(s.Position, pos) > clear + 40f)) break;
                }
                list.Add(new Celestial(kind, pos, kind == "blackhole" ? Horizon : 9f));
                break;
            }
            case "comet": list.Add(new Celestial(kind, sys.StarPosition + dir * 300f, 7f)); break;
            case "binary": list.Add(new Celestial(kind, sys.StarPosition + dir * 85f, 22f)); break;
            case "belt": list.Add(new Celestial(kind, sys.StarPosition, 190f + (float)rng.NextDouble() * 120f)); break;
        }
        return list;
    }

    public static List<Celestial> Here(Simulation sim)
    {
        var m = sim.Mech;
        if (m.CelestialSystem != sim.CurrentSystem.Id || m.CelestialCache is null) { m.CelestialCache = For(sim, sim.CurrentSystem); m.CelestialSystem = sim.CurrentSystem.Id; m.CelestialScan = 0; }
        return m.CelestialCache;
    }

    /// <summary>Kuyruklu yıldızın şu anki yeri: yıldız çevresinde basık yörünge.</summary>
    public static Vector2 CometPos(Simulation sim, Celestial c)
    {
        var star = sim.CurrentSystem.StarPosition;
        var rel = c.Pos - star;
        float baseA = MathF.Atan2(rel.Y, rel.X);
        float t = (float)sim.Clock.SimSeconds * 0.02f + sim.CurrentSystem.Id;
        var p = new Vector2(MathF.Cos(t) * 360f + 120f, MathF.Sin(t) * 150f);
        return star + new Vector2(p.X * MathF.Cos(baseA) - p.Y * MathF.Sin(baseA), p.X * MathF.Sin(baseA) + p.Y * MathF.Cos(baseA));
    }

    /// <summary>Kuyruğun yönü: yıldızdan dışarı.</summary>
    public static Vector2 CometTail(Simulation sim, Celestial c)
    {
        var d = CometPos(sim, c) - sim.CurrentSystem.StarPosition;
        return d.LengthSquared() < 0.01f ? Vector2.UnitX : Vector2.Normalize(d);
    }

    public static Vector2 PosOf(Simulation sim, Celestial c) => c.Kind == "comet" ? CometPos(sim, c) : c.Pos;

    public static bool InBelt(Simulation sim, Vector2 pos)
    {
        foreach (var c in Here(sim))
            if (c.Kind == "belt" && MathF.Abs(Vector2.Distance(pos, c.Pos) - c.Radius) < BeltWidth) return true;
        return false;
    }

    /// <summary>Görülme çarpanı (kuşakta saklanma).</summary>
    public static float DetectFactor(Simulation sim, Ship target) => InBelt(sim, target.Position) ? BeltDetect : 1f;

    /// <summary>Algılayıcı çarpanı (çift yıldız parlaması).</summary>
    public static float SensorFactor(Simulation sim) => Here(sim).Any(c => c.Kind == "binary") ? BinaryGlare : 1f;

    /// <summary>Pulsar darbesine kalan süre (yoksa -1).</summary>
    public static float PulseIn(Simulation sim) => Here(sim).Any(c => c.Kind == "pulsar") ? PulsePeriod - sim.Mech.PulseTimer : -1f;

    public static void Step(Simulation sim, float dt)
    {
        var list = Here(sim);
        if (list.Count == 0) return;
        var m = sim.Mech;
        foreach (var c in list)
        {
            switch (c.Kind)
            {
                case "blackhole":
                    foreach (var s in sim.Ships)
                    {
                        if (s.Destroyed || s.Ai is AI.AiKind.Nest or AI.AiKind.Tower) continue;
                        var to = c.Pos - s.Position;
                        float d = to.Length();
                        if (d > PullRange || d < 0.5f) continue;
                        float k = 1f - d / PullRange;
                        s.Velocity += to / d * PullForce * k * k * dt;
                        if (d < c.Radius && !(s.Id == sim.PlayerShipId && m.God))
                        {
                            s.HullHp -= s.HullMax * HorizonDamage * dt;
                            if (s.HullHp <= 0) { s.HullHp = 0; CombatModel.ApplyHit(sim, s, s.Position, -1, 1f, DamageType.Explosive, "blackhole"); }
                            if (s.Id == sim.PlayerShipId) m.HorizonWarn = true;
                        }
                    }
                    break;
                case "pulsar":
                    m.PulseTimer += dt;
                    if (m.PulseTimer >= PulsePeriod)
                    {
                        m.PulseTimer = 0; m.LastPulse = true;
                        foreach (var s in sim.Ships)
                        {
                            if (s.Destroyed || Vector2.DistanceSquared(s.Position, c.Pos) > PulseRange * PulseRange) continue;
                            if (s.Id == sim.PlayerShipId && m.God) continue;
                            s.Shield *= PulseShield;
                            s.IonTimer = MathF.Max(s.IonTimer, PulseIon);
                        }
                    }
                    break;
                case "comet":
                    if (sim.PlayerShip is { } p)
                    {
                        string key = $"c:{sim.CurrentSystem.Id}:{sim.Day / 3}";
                        var pos = CometPos(sim, c);
                        if (!m.SightsDone.Contains(key) && Vector2.Distance(p.Position, pos) < CometReach)
                        {
                            m.SightsDone.Add(key);
                            var cargo = new Dictionary<string, float>();
                            if (sim.Economy.Goods.Any(g => g.Id == "ice")) cargo["ice"] = 6;
                            if (sim.Economy.Goods.Any(g => g.Id == "crystal")) cargo["crystal"] = 3;
                            if (cargo.Count > 0) sim.CurrentSystem.Wrecks.Add(new Wreck { Id = sim.NextWreckId++, Position = pos + CometTail(sim, c) * 6f, Cargo = cargo, Life = 120f, Fragment = true });
                            m.LastCelestial = "comet_harvest";
                            Career.Add(sim, "comets");
                        }
                    }
                    break;
            }
        }
        // ilk yaklaşma: gözlem verisi (araştırma puanı)
        if (sim.PlayerShip is { } pl)
        {
            foreach (var c in list)
            {
                string key = $"{sim.CurrentSystem.Id}:{c.Kind}";
                if (m.CelestialSeen.Contains(key)) continue;
                float d = c.Kind == "belt" ? MathF.Abs(Vector2.Distance(pl.Position, c.Pos) - c.Radius) : Vector2.Distance(pl.Position, PosOf(sim, c));
                if (d > (c.Kind == "belt" ? BeltWidth : ScanReach)) continue;
                m.CelestialScan += dt;
                if (m.CelestialScan < ScanTime) continue;
                m.CelestialScan = 0;
                m.CelestialSeen.Add(key);
                float pts = Points(c.Kind);
                m.ResearchExtra += pts;
                m.LastCelestial = $"{c.Kind}|{pts:0}";
                Career.Add(sim, "celestials");
            }
        }
    }

    public static float Points(string kind) => kind switch { "blackhole" => 8, "pulsar" => 6, "binary" => 4, _ => 3 };

    /// <summary>Gezegen görünümü (tur 35): halka ve ay sayısı tohumdan; gaz devleri çoğunlukla halkalı.</summary>
    public static (bool Ring, int Moons) PlanetLook(int seed, int system, int planet, string type)
    {
        uint h = unchecked((uint)(seed * 9176 + system * 131 + planet * 31));
        h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
        bool ring = type == "gas" ? h % 100 < 60 : type == "ice" ? h % 100 < 25 : h % 100 < 8;
        int moons = (int)((h >> 8) % (type == "gas" ? 4u : 3u));
        return (ring, moons);
    }
}
