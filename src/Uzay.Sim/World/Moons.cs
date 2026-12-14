namespace Uzay.Sim.World;

/// <summary>
/// Bir ay (kullanıcı 14.12: "gezegenlerin ayları olsun, gerçeğe benzesin").
/// Birimler dünya birimidir. <see cref="Orbit"/> yörünge yarı büyük ekseni, <see cref="Period"/> saniye cinsinden tur süresi,
/// <see cref="Dir"/> +1 ileri, -1 geri (yakalanmış düzensiz aylar). <see cref="Tilt"/> yörünge düzleminin gezegen ekvatoruna sapması.
/// </summary>
public sealed record Moon(string Kind, float Radius, float Orbit, float Period, float Phase, int Dir, bool Irregular, float Tilt, int Seed);

/// <summary>
/// Aylar galaksi tohumundan türer, kayda yazılmaz (eski kayıtlar etkilenmez).
/// Sayı ve tür gezegen türüne, boyutuna ve yıldıza uzaklığa bağlıdır: gaz devlerinin çok sayıda küçük ayı olur (iç ay bazen volkanik),
/// kayalık gezegenlerde 0-2 iri ay, lav dünyalarında çoğunlukla yok. Dış yörüngede buzlu aylar artar.
/// Boyut gezegene oranla gerçekçi: gaz devinde gezegen yarıçapının %10-%20'si (gerçekte %3-4, ekranda okunsun diye büyütüldü), kayalıkta %14-%28'i (Ay/Dünya ≈ %27).
/// Tur süresi Kepler'e göre yörüngenin 1,5. kuvvetiyle artar; yörüngeler komşu gezegen yörüngelerine taşmaz.
/// </summary>
public static class Moons
{
    public static readonly string[] Kinds = { "crater", "ice", "volcanic", "dust" };
    /// <summary>10 birimlik yörüngede tur süresi (sn).</summary>
    public const float BasePeriod = 100f;
    public const float MinRadius = 0.55f;

    public static List<Moon> For(int seed, StarSystem sys, int planet)
    {
        var list = new List<Moon>();
        if (planet < 0 || planet >= sys.Planets.Count) return list;
        var p = sys.Planets[planet];
        var rng = new Random(unchecked(seed * 7349 + sys.Id * 9973 + planet * 613 + 17));
        float size01 = Math.Clamp((p.Size - 4f) / 10f, 0f, 1f);
        float far01 = sys.Planets.Count <= 1 ? 0.5f : planet / (float)(sys.Planets.Count - 1);

        int count = p.Type switch
        {
            "gas" => 2 + (int)(rng.NextDouble() * (2.5 + 2 * size01)),           // 2-5
            "ice" => rng.Next(4) == 0 ? 0 : 1 + (int)(rng.NextDouble() * (1.5 + size01)),
            "lava" => rng.Next(10) < 6 ? 0 : 1,
            _ => rng.Next(10) < 3 ? 0 : 1 + (int)(rng.NextDouble() * (0.8 + size01)),
        };

        // yörünge sınırları: halka varsa onun dışından başla, komşu gezegen yörüngesinin yarısını geçme
        var look = Celestials.PlanetLook(seed, sys.Id, planet, p.Type);
        float inner = p.Size * (look.Ring ? 2.25f : 1.7f);
        float gap = 40f;
        if (planet > 0) gap = Math.Min(gap, p.Orbit - sys.Planets[planet - 1].Orbit);
        if (planet + 1 < sys.Planets.Count) gap = Math.Min(gap, sys.Planets[planet + 1].Orbit - p.Orbit);
        bool gas = p.Type == "gas";
        float outer = Math.Min(Math.Max(gap * 0.6f, inner * (gas ? 2f : 1.55f)), p.Size * 5f);
        float a = inner;
        for (int m = 0; m < count; m++)
        {
            bool irregular = !gas && rng.Next(4) == 0 || gas && m == count - 1 && rng.Next(2) == 0;
            float rel = gas ? 0.1f + (float)rng.NextDouble() * 0.1f : 0.14f + (float)rng.NextDouble() * 0.14f;
            if (irregular) rel = gas ? 0.06f : 0.07f + (float)rng.NextDouble() * 0.04f;
            float r = Math.Max(MinRadius, p.Size * rel);
            if (m > 0) a += p.Size * (gas ? 0.3f : 0.25f) * (1f + (float)rng.NextDouble() * 0.6f);   // iç aylar sık, aralık biraz rastgele
            float orbit = a + r;
            if (orbit + r > outer) break;                                        // sığmayan ay eklenmez
            a = orbit + r;

            string kind;
            if (gas && m == 0 && rng.Next(100) < 40) kind = "volcanic";          // gelgit ısınması (Io)
            else if (p.Type == "lava") kind = rng.Next(3) == 0 ? "volcanic" : "crater";
            else if (p.Type == "ice" || far01 > 0.6f && rng.Next(100) < 70 || gas && rng.Next(100) < 45) kind = "ice";
            else if (irregular || p.Type == "desert" && rng.Next(2) == 0) kind = rng.Next(3) == 0 ? "crater" : "dust";
            else kind = rng.Next(5) == 0 ? "dust" : "crater";

            float period = BasePeriod * MathF.Pow(orbit / 10f, 1.5f);
            int dir = irregular && rng.Next(3) == 0 ? -1 : 1;
            float tilt = ((float)rng.NextDouble() - 0.5f) * (irregular ? 0.5f : 0.12f);
            list.Add(new Moon(kind, r, orbit, period, (float)(rng.NextDouble() * MathF.Tau), dir, irregular, tilt, rng.Next()));
        }
        return list;
    }

    /// <summary>Ayın yörüngedeki açısı (radyan); <paramref name="time"/> saniye.</summary>
    public static float Angle(Moon m, double time) => m.Phase + m.Dir * (float)(time / m.Period * Math.Tau % Math.Tau);
}
