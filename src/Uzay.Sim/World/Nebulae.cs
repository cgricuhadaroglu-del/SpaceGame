using System.Numerics;
using Uzay.Sim.Flight;

namespace Uzay.Sim.World;

/// <summary>Sistemdeki bulutsu: tür, merkez ve yarıçap (birim).</summary>
public sealed record Nebula(string Kind, Vector2 Center, float Radius);

/// <summary>
/// Bulutsular (karar 458: görsel + hafif oyun etkisi). Sistemlerin yaklaşık üçte birinde bir bulutsu olur
/// (başlangıç sistemi hariç). İki tür: "ion" (mavi): içindeki gemilerin kalkanı dolmaz; "dust" (kehribar): en yüksek
/// hız %25 düşer ve korsanlar içindeki gemiyi yarı menzilden fark eder (saklanma yeri). Etki tüm gemilere aynı uygulanır.
/// Yerleşim ayrı rastgele akışla yapılır, aynı seed'in galaksisi değişmez.
/// </summary>
public static class Nebulae
{
    public const float Chance = 0.33f;
    public const float DustSpeed = 0.75f;
    public const float DustDetect = 0.5f;

    public static void Place(Galaxy galaxy, int seed)
    {
        foreach (var sys in galaxy.Systems)
        {
            if (sys.Id == galaxy.StartSystem) continue;
            var rng = new Random(unchecked(seed * 53 + sys.Id * 7717 + 11));
            if (rng.NextDouble() >= Chance) continue;
            float ang = (float)(rng.NextDouble() * MathF.Tau);
            float dist = 70f + (float)rng.NextDouble() * 120f;
            float r = 55f + (float)rng.NextDouble() * 55f;
            sys.Nebula = new Nebula(rng.NextDouble() < 0.5 ? "ion" : "dust", new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * dist, r);
        }
    }

    public static bool Inside(StarSystem sys, Vector2 p) =>
        sys.Nebula is { } n && Vector2.Distance(p, n.Center) <= n.Radius;

    public static string? KindAt(StarSystem sys, Vector2 p) => Inside(sys, p) ? sys.Nebula!.Kind : null;

    /// <summary>Her adım: bulunulan sistemdeki gemilere bulutsu etkisini yazar.</summary>
    public static void Apply(Simulation sim)
    {
        var sys = sim.CurrentSystem;
        foreach (var s in sim.Ships)
        {
            var k = KindAt(sys, s.Position);
            s.SpeedFactor = k == "dust" ? DustSpeed : 1f;
            s.ShieldRegenFactor = k == "ion" ? 0f : 1f;
        }
    }

    /// <summary>Korsanın bu gemiyi fark etme menzili çarpanı.</summary>
    public static float DetectFactor(Simulation sim, Ship target) => KindAt(sim.CurrentSystem, target.Position) == "dust" ? DustDetect : 1f;
}
