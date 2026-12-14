using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;

namespace Uzay.Game;

/// <summary>
/// Gerçekçi gezegen yüzeyi (kullanıcı 14.12 "gerçeğe benzesin"; aylarla aynı görsel dil).
/// Her gezegen için tohumdan bir renk dokusu üretilir (+X yıldıza bakar; ışık yönüne göre hafif kabartma pişirilir),
/// üstüne mevcut bulut/hava katmanları ve WorldDecor.PlanetNight küre gölgesi gelir. Lav dünyalarında ayrı ışıma dokusu.
/// Türler: rock (Merkür: gri-kahve, ovalar, kraterler), desert (Mars: pas rengi, koyu bölgeler, kanyon, kutup başlığı),
/// ice (beyaz-mavi, çatlak çizgileri, kutuplar), lava (koyu bazalt kabuk, ışıyan çatlak ağı), ocean (okyanus, kıtalar,
/// kıyı sığlığı, kutup buzu), gas (enlem bantları, türbülans, fırtına ovalleri). Bilinmeyen tür null döner (eski çizim kalır).
/// </summary>
public static class PlanetArt
{
    public sealed record Tex(ImageTexture Albedo, ImageTexture? Emit);

    private static readonly Dictionary<long, Tex> Cache = new();
    private static readonly HashSet<string> Known = new() { "rock", "desert", "ice", "lava", "ocean", "gas" };

    private sealed record Raw(byte[] Px, byte[]? Em, int S);
    private static readonly Dictionary<long, Task<Raw>> Pending = new();

    /// <summary>Doku hazırsa döner; değilse arka planda üretir (yaklaşık 0,1-0,3 sn), o arada eski çizim görünür.</summary>
    public static Tex? Get(string type, int seed, int size, ref int budget)
    {
        if (!Known.Contains(type)) return null;
        long key = (long)seed * 8 + (size > 256 ? 1 : 0);
        if (Cache.TryGetValue(key, out var t)) return t;
        if (!Pending.TryGetValue(key, out var task))
        {
            Pending[key] = Task.Run(() => Build(type, seed, size));
            return null;
        }
        if (!task.IsCompleted || budget <= 0) return null;
        budget--;
        Pending.Remove(key);
        if (Cache.Count > 40) Cache.Clear();
        var r = task.Result;
        var ai = Image.CreateFromData(r.S, r.S, false, Image.Format.Rgba8, r.Px);
        ai.GenerateMipmaps();
        ImageTexture? et = null;
        if (r.Em is not null) { var ei = Image.CreateFromData(r.S, r.S, false, Image.Format.Rgba8, r.Em); ei.GenerateMipmaps(); et = ImageTexture.CreateFromImage(ei); }
        t = new Tex(ImageTexture.CreateFromImage(ai), et);
        Cache[key] = t;
        return t;
    }

    private static Raw Build(string type, int seed, int S)
    {
        var rng = new ArtRng(seed + 31337);
        float ofs = rng.RandfRange(0, 100);
        float hue = rng.RandfRange(-1f, 1f);
        var craters = new List<(Vector3 C, float R)>();
        int nCr = type switch { "rock" => 40, "desert" => 18, "ice" => 6, _ => 0 };
        for (int i = 0; i < nCr; i++)
        {
            var c = new Vector3(rng.RandfRange(-1, 1), rng.RandfRange(-1, 1), rng.RandfRange(-1, 1));
            if (c.LengthSquared() < 0.01f) c = Vector3.Up;
            craters.Add((c.Normalized(), 0.03f + 0.22f * Mathf.Pow(rng.Randf(), 3f)));
        }
        var storms = new List<(float Lat, float Lon, float W, float H, Color C)>();
        if (type == "gas")
            for (int i = 0; i < 3; i++)
                storms.Add((rng.RandfRange(-0.6f, 0.6f), rng.RandfRange(0, Mathf.Tau), rng.RandfRange(0.12f, 0.28f), rng.RandfRange(0.05f, 0.1f),
                    i == 0 ? new Color(0.78f, 0.42f, 0.28f) : new Color(0.95f, 0.92f, 0.85f)));
        // gaz devi paleti: krem, toprak, kahve; tohuma göre biraz kayar (sıcak/soğuk dev)
        var gasA = new Color(0.93f, 0.86f, 0.72f); var gasB = new Color(0.78f, 0.58f, 0.4f); var gasC = new Color(0.55f, 0.38f, 0.28f);
        if (hue > 0.4f) { gasA = new Color(0.86f, 0.9f, 0.93f); gasB = new Color(0.62f, 0.74f, 0.84f); gasC = new Color(0.42f, 0.52f, 0.66f); }   // buz devi tonu
        float axis = type == "gas" ? rng.RandfRange(-0.15f, 0.15f) : rng.RandfRange(-0.6f, 0.6f);   // dönme ekseni: yıldız yönünden bağımsız
        float axS = Mathf.Sin(axis), axC = Mathf.Cos(axis);
        float seaLevel = rng.RandfRange(0.48f, 0.56f);

        var px = new byte[S * S * 4];
        bool cities = type == "ocean" && rng.Randf() < 0.6f;   // yerleşik dünyaların gece yüzünde şehir ışıkları
        byte[]? em = type == "lava" || cities ? new byte[S * S * 4] : null;
        var L = new Vector3(1f, 0f, 0.28f).Normalized();
        for (int j = 0; j < S; j++)
            for (int i = 0; i < S; i++)
            {
                float x = (i + 0.5f) / S * 2f - 1f, y = (j + 0.5f) / S * 2f - 1f;
                float rr = Mathf.Sqrt(x * x + y * y);
                float mask = Mathf.Clamp((1f - rr) * S * 0.5f + 0.5f, 0f, 1f);
                if (mask <= 0f) continue;
                float u = Mathf.Min(rr, 0.999f);
                var n = new Vector3(x, y, Mathf.Sqrt(1f - u * u));
                var p = n + Vector3.One * ofs;
                float lat = n.Y * axC + n.X * axS;
                Color c; float relief = 0f; float glow = 0f, cityGlow = 0f;
                switch (type)
                {
                    case "gas":
                    {
                        float warp = Fbm(p * 3f, 4) - 0.5f;
                        float band = Mathf.Sin((lat + warp * 0.12f) * 16f + Fbm(p * 1.2f, 2) * 3f);
                        float band2 = Mathf.Sin((lat + warp * 0.05f) * 57f);
                        c = gasA.Lerp(gasB, 0.45f + 0.3f * band);
                        c = c.Lerp(gasC, Mathf.Clamp(-band2, 0f, 1f) * 0.12f + Mathf.Clamp(Mathf.Abs(lat) - 0.72f, 0f, 1f) * 1.4f);
                        float turb = Fbm(p * 8f + new Vector3(warp * 4f, 0, 0), 4);
                        c = c.Lightened((turb - 0.5f) * 0.18f);
                        float lon = Mathf.Atan2(n.X, n.Z);
                        foreach (var s in storms)
                        {
                            float dl = Mathf.Wrap(lon - s.Lon, -Mathf.Pi, Mathf.Pi);
                            float e = dl * dl / (s.W * s.W) + (lat - s.Lat) * (lat - s.Lat) / (s.H * s.H);
                            if (e < 1.6f) c = c.Lerp(s.C, (1f - Mathf.SmoothStep(0.6f, 1.6f, e)) * 0.85f);
                            if (e > 0.9f && e < 1.4f) c = c.Lightened(0.08f);
                        }
                        break;
                    }
                    case "ocean":
                    {
                        float h = Fbm(p * 1.6f, 6);
                        float polar = Mathf.SmoothStep(0.78f, 0.86f, Mathf.Abs(lat) + (Fbm(p * 4f, 3) - 0.5f) * 0.15f);
                        if (h < seaLevel)
                        {
                            float depth = (seaLevel - h) / seaLevel;
                            c = new Color(0.1f, 0.3f, 0.55f).Lerp(new Color(0.03f, 0.1f, 0.28f), Mathf.Clamp(depth * 4f, 0f, 1f));
                            c = c.Lerp(new Color(0.2f, 0.55f, 0.65f), 1f - Mathf.SmoothStep(0f, 0.025f, seaLevel - h));   // kıyı sığlığı
                        }
                        else
                        {
                            float hl = (h - seaLevel) / (1f - seaLevel);
                            float dry = Fbm(p * 3f + new Vector3(4, 4, 4), 3) + Mathf.Abs(lat) * -0.3f;
                            c = new Color(0.22f, 0.38f, 0.16f).Lerp(new Color(0.62f, 0.52f, 0.34f), Mathf.SmoothStep(0.45f, 0.65f, dry));
                            c = c.Lerp(new Color(0.5f, 0.45f, 0.4f), Mathf.SmoothStep(0.25f, 0.5f, hl));
                            relief = (Fbm(p * 7f, 3) - 0.5f) * 0.6f * hl;
                            if (cities)
                            {
                                // kıyıya yakın, kümeli şehirler: ince ağ + parlak düğümler
                                float coast = 1f - Mathf.SmoothStep(0f, 0.12f, h - seaLevel);
                                float cl = Fbm(p * 9f + new Vector3(3, 1, 7), 3) * (0.6f + 0.6f * coast);
                                float dot = Fbm(p * 30f, 2);
                                float city = Mathf.SmoothStep(0.62f, 0.75f, cl) * Mathf.SmoothStep(0.5f, 0.7f, dot) * (1f - polar);
                                if (city > 0.02f) cityGlow = city;
                            }
                        }
                        c = c.Lerp(new Color(0.92f, 0.95f, 0.98f), polar);
                        // bulut katmanı: girdaplı, enleme göre bantlı
                        var wq = p * 2.2f + new Vector3(Fbm(p * 1.5f, 3), Fbm(p * 1.5f + Vector3.One * 5f, 3), 0f) * 1.8f;
                        float cloud = Mathf.SmoothStep(0.55f, 0.72f, Fbm(wq, 5) + 0.08f * Mathf.Sin(lat * 14f));
                        c = c.Lerp(new Color(0.96f, 0.97f, 1f), cloud * 0.85f);
                        cityGlow *= 1f - cloud;
                        break;
                    }
                    case "desert":
                    {
                        float f = Fbm(p * 2.2f, 6);
                        c = new Color(0.78f, 0.45f, 0.26f).Lerp(new Color(0.6f, 0.32f, 0.2f), Mathf.SmoothStep(0.4f, 0.65f, f));
                        float dark = Mathf.SmoothStep(0.55f, 0.65f, Fbm(p * 1.1f + new Vector3(9, 1, 3), 4));
                        c = c.Lerp(new Color(0.36f, 0.24f, 0.18f), dark * 0.6f);
                        float canyon = Mathf.Abs(Fbm(p * 2.6f + new Vector3(2, 7, 1), 4) - 0.5f);
                        float cy = 1f - Mathf.SmoothStep(0.005f, 0.02f, canyon);
                        cy *= Mathf.SmoothStep(0.5f, 0.6f, Fbm(p * 0.8f + new Vector3(1, 6, 3), 3));   // kanyonlar yalnız bazı bölgelerde
                        c = c.Lerp(new Color(0.42f, 0.24f, 0.16f), cy * 0.45f);
                        relief = (f - 0.5f) * 0.6f - cy * 0.4f;
                        c = c.Lerp(new Color(0.95f, 0.93f, 0.9f), Mathf.SmoothStep(0.86f, 0.9f, Mathf.Abs(lat) + (Fbm(p * 5f, 3) - 0.5f) * 0.1f));
                        break;
                    }
                    case "ice":
                    {
                        float f = Fbm(p * 2f, 5);
                        c = new Color(0.82f, 0.88f, 0.94f).Lerp(new Color(0.5f, 0.63f, 0.78f), Mathf.SmoothStep(0.35f, 0.7f, f));
                        c = c.Lerp(new Color(0.62f, 0.66f, 0.72f), Mathf.SmoothStep(0.56f, 0.66f, Fbm(p * 1.2f + new Vector3(6, 2, 2), 4)) * 0.5f);
                        for (int k = 0; k < 2; k++)
                        {
                            float v = Fbm(p * (1.4f + k) + new Vector3(k * 3, 1, 0), 4) - 0.5f;
                            float line = 1f - Mathf.SmoothStep(0.003f, 0.015f, Mathf.Abs(v));
                            c = c.Lerp(new Color(0.42f, 0.52f, 0.68f), line * 0.75f);
                            relief += line * 0.3f;
                        }
                        relief += (f - 0.5f) * 0.4f;
                        break;
                    }
                    case "lava":
                    {
                        float f = Fbm(p * 2.5f, 6);
                        c = new Color(0.16f, 0.12f, 0.11f).Lerp(new Color(0.3f, 0.22f, 0.18f), Mathf.SmoothStep(0.4f, 0.7f, f));
                        float crack = Mathf.Abs(Fbm(p * 2f + new Vector3(5, 5, 5), 5) - 0.5f);
                        float hot = 1f - Mathf.SmoothStep(0.004f, 0.02f, crack);
                        float pool = Mathf.SmoothStep(0.7f, 0.74f, Fbm(p * 1.3f + new Vector3(1, 8, 2), 4));
                        glow = Mathf.Max(hot, pool);
                        c = c.Lerp(new Color(0.75f, 0.22f, 0.06f), glow * 0.7f);
                        relief = (f - 0.5f) * 0.8f - hot * 0.3f;
                        break;
                    }
                    default:   // rock
                    {
                        float f = Fbm(p * 2.4f, 6);
                        float w = hue * 0.04f;
                        c = new Color(0.55f + w, 0.5f, 0.46f - w).Lerp(new Color(0.36f + w, 0.33f, 0.31f - w), Mathf.SmoothStep(0.4f, 0.65f, f));
                        float mare = Mathf.SmoothStep(0.55f, 0.62f, Fbm(p * 0.9f + new Vector3(3, 3, 7), 4));
                        c = c.Lerp(new Color(0.28f, 0.26f, 0.25f), mare * 0.6f);
                        relief = (f - 0.5f) * 0.5f;
                        break;
                    }
                }
                float bright = 1f;
                foreach (var (cc, cr) in craters)
                {
                    float d = Mathf.Acos(Mathf.Clamp(n.Dot(cc), -1f, 1f)) / cr;
                    if (d > 2f) continue;
                    if (d < 1f) { relief -= 0.9f * (1f - d * d) * cr * 4f; bright *= 0.93f; }
                    relief += 0.5f * Mathf.Exp(-Mathf.Pow((d - 1f) / 0.18f, 2f)) * cr * 4f;
                    if (d > 1f && d < 1.8f) bright *= 1f + 0.08f * (1.8f - d);
                }
                // kabartma: eğimin ışığa (+X) bakan yanı açık, ters yanı koyu (doku yıldıza döndürülerek çizilir)
                float sh = 1f;
                if (relief != 0f)
                {
                    float dx = Fbm(p * 7f + Vector3.Right * 0.02f, 2) - Fbm(p * 7f - Vector3.Right * 0.02f, 2);
                    sh = 1f + relief * 0.25f + dx * 1.2f * Mathf.Abs(relief);
                }
                c = new Color(c.R * bright * sh, c.G * bright * sh, c.B * bright * sh);
                int k2 = (j * S + i) * 4;
                px[k2] = (byte)(Mathf.Clamp(c.R, 0f, 1f) * 255);
                px[k2 + 1] = (byte)(Mathf.Clamp(c.G, 0f, 1f) * 255);
                px[k2 + 2] = (byte)(Mathf.Clamp(c.B, 0f, 1f) * 255);
                px[k2 + 3] = (byte)(mask * 255);
                // doku yıldıza (+X) döndürülerek çizildiği için gece yüzü dokuda sabit: ışıklar yalnız orada (lav gündüz soluk)
                float night = 1f - Mathf.SmoothStep(-0.12f, 0.25f, n.Dot(L));
                cityGlow *= night; glow *= 0.3f + 0.7f * night;
                if (em is not null && cityGlow > 0f)
                {
                    em[k2] = 255; em[k2 + 1] = 210; em[k2 + 2] = 130; em[k2 + 3] = (byte)(Mathf.Min(1f, cityGlow * 1.4f) * mask * 255);
                }
                if (em is not null && glow > 0.02f)
                {
                    em[k2] = 255; em[k2 + 1] = (byte)(70 + 90 * glow * glow); em[k2 + 2] = 25; em[k2 + 3] = (byte)(glow * mask * 200);
                }
            }
        return new Raw(px, em, S);
    }

    // --- 3B değer gürültüsü (MoonArt ile aynı) ---
    private static float Hash(int x, int y, int z)
    {
        uint h = unchecked((uint)(x * 374761393 + y * 668265263 + z * 1274126177));
        h = (h ^ (h >> 13)) * 1274126177u;
        return ((h ^ (h >> 16)) & 0xffffff) / (float)0xffffff;
    }

    private static float Noise(Vector3 p)
    {
        int x = Mathf.FloorToInt(p.X), y = Mathf.FloorToInt(p.Y), z = Mathf.FloorToInt(p.Z);
        float fx = p.X - x, fy = p.Y - y, fz = p.Z - z;
        fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy); fz = fz * fz * (3 - 2 * fz);
        float Lp(float a, float b, float t) => a + (b - a) * t;
        return Lp(Lp(Lp(Hash(x, y, z), Hash(x + 1, y, z), fx), Lp(Hash(x, y + 1, z), Hash(x + 1, y + 1, z), fx), fy),
                  Lp(Lp(Hash(x, y, z + 1), Hash(x + 1, y, z + 1), fx), Lp(Hash(x, y + 1, z + 1), Hash(x + 1, y + 1, z + 1), fx), fy), fz);
    }

    private static float Fbm(Vector3 p, int oct)
    {
        float s = 0, a = 0.5f, tot = 0;
        for (int i = 0; i < oct; i++) { s += Noise(p) * a; tot += a; p *= 2.03f; a *= 0.5f; }
        return s / tot;
    }
}

/// <summary>Arka plan iş parçacığında güvenli tohumlu rastgele sayı (Godot nesnesi değil).</summary>
internal sealed class ArtRng
{
    private readonly System.Random _r;
    public ArtRng(int seed) { _r = new System.Random(seed); }
    public float Randf() => (float)_r.NextDouble();
    public float RandfRange(float a, float b) => a + (b - a) * Randf();
    public int RandiRange(int a, int b) => _r.Next(a, b + 1);
}
