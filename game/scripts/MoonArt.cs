using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>
/// Ay dokuları (kullanıcı 14.12: "gezegenlerin ayları olsun, gerçeğe benzesin").
/// Her ay için tohumdan iki doku üretilir: renk (albedo, alfa = siluet) ve yüzey normali (alfa = sıcak nokta ışıması).
/// Işık doku içinde pişirilmez; moon_surface.gdshader yıldız yönüne göre her karede aydınlatır, böylece ay gezegene
/// gelgit kilitli dönerken (hep aynı yüzü gezegene bakar) gece/gündüz çizgisi doğru yerde kalır.
/// Yüzeyler küre üzerinde 3B gürültüyle örneklenir (kenara doğru doğal sıkışma). Türler:
/// crater: gri regolit, koyu ova lekeleri (maria), boyut dağılımı üssel kraterler, genç kraterde parlak ışınlar;
/// ice: mavi-beyaz buz, kırmızı-kahve uzun çatlak çizgileri (Europa), az krater;
/// volcanic: kükürt sarısı-turuncu, koyu kaldera lekeleri ve ışıyan sıcak noktalar (Io);
/// dust: kızıl-kahve, yoğun krater ve oluklar (Phobos). Düzensiz küçük aylar patates biçimlidir.
/// Dokular bellekte tutulur (en çok 96), yalnız bulunulan sistemdeki aylar için üretilir.
/// </summary>
public static class MoonArt
{
    public sealed record Tex(ImageTexture Albedo, ImageTexture Normal, bool Hot);

    private static readonly Dictionary<long, Tex> Cache = new();

    private sealed record Raw(byte[] Albedo, byte[] Normal, bool Hot, int S);
    private static readonly Dictionary<long, Task<Raw>> Pending = new();

    /// <summary>
    /// Doku hazırsa döner; değilse arka planda üretimi başlatır ve null döner (sistem girişinde kare takılması olmaz).
    /// <paramref name="budget"/> bu karede GPU'ya yüklenebilecek doku sayısıdır.
    /// </summary>
    public static Tex? Get(Moon m, int size, ref int budget)
    {
        long key = (long)m.Seed * 4 + (size > 128 ? 2 : size > 64 ? 1 : 0);
        if (Cache.TryGetValue(key, out var t)) return t;
        // Blender diski (14.12): tür başına 3 görünüş; düzensiz (yumru) aylar eski yolda kalır
        if (Settings.NewArt && !m.Irregular)
        {
            string bp = $"res://assets/sprites_bl/moons/moon_{m.Kind}_{Mathf.PosMod(m.Seed, 3)}";
            if (ResourceLoader.Exists(bp + ".png") && ResourceLoader.Exists(bp + "_n.png"))
            {
                if (budget <= 0) return null;
                budget--;
                var ai = GD.Load<Texture2D>(bp + ".png").GetImage(); var ni = GD.Load<Texture2D>(bp + "_n.png").GetImage();
                if (ai.IsCompressed()) ai.Decompress();
                if (ni.IsCompressed()) ni.Decompress();
                ai.Convert(Image.Format.Rgba8); ni.Convert(Image.Format.Rgba8);
                if (ai.GetWidth() != size) { ai.Resize(size, size, Image.Interpolation.Lanczos); ni.Resize(size, size, Image.Interpolation.Lanczos); }
                ai.GenerateMipmaps(); ni.GenerateMipmaps();
                if (Cache.Count > 96) Cache.Clear();
                t = new Tex(ImageTexture.CreateFromImage(ai), ImageTexture.CreateFromImage(ni), m.Kind == "volcanic");
                Cache[key] = t;
                return t;
            }
        }
        if (!Pending.TryGetValue(key, out var task))
        {
            Pending[key] = Task.Run(() => Build(m, size));
            return null;
        }
        if (!task.IsCompleted || budget <= 0) return null;
        budget--;
        Pending.Remove(key);
        if (Cache.Count > 96) Cache.Clear();
        t = Upload(task.Result);
        Cache[key] = t;
        return t;
    }

    private static Tex Upload(Raw r)
    {
        var ai = Image.CreateFromData(r.S, r.S, false, Image.Format.Rgba8, r.Albedo);
        ai.GenerateMipmaps();
        var ni = Image.CreateFromData(r.S, r.S, false, Image.Format.Rgba8, r.Normal);
        ni.GenerateMipmaps();
        return new Tex(ImageTexture.CreateFromImage(ai), ImageTexture.CreateFromImage(ni), r.Hot);
    }

    private struct Crater { public Vector3 C; public float R, Fresh; public Vector3 T1, T2; public int Rays; }

    private static Raw Build(Moon m, int S)
    {
        var rng = new ArtRng(m.Seed + 977);
        float ofs = rng.RandfRange(0, 100);
        var craters = new List<Crater>();
        int nCr = m.Kind switch { "ice" => 7, "volcanic" => 0, "dust" => 55, _ => 45 };
        for (int i = 0; i < nCr; i++)
        {
            var c = new Vector3(rng.RandfRange(-1, 1), rng.RandfRange(-1, 1), rng.RandfRange(-1, 1));
            if (c.LengthSquared() < 0.01f) c = Vector3.Up;
            c = c.Normalized();
            // üssel boyut dağılımı: çok sayıda küçük, az sayıda büyük krater
            float r = 0.04f + 0.34f * Mathf.Pow(rng.Randf(), 3.2f);
            if (m.Kind == "ice") r *= 0.6f;
            var up = Mathf.Abs(c.Y) < 0.9f ? Vector3.Up : Vector3.Right;
            var t1 = c.Cross(up).Normalized();
            craters.Add(new Crater { C = c, R = r, Fresh = rng.Randf(), T1 = t1, T2 = c.Cross(t1), Rays = i < 2 && m.Kind == "crater" && rng.Randf() < 0.6f ? 9 + rng.RandiRange(0, 8) : 0 });
        }
        var calderas = new List<(Vector3 C, float R, bool Hot)>();
        if (m.Kind == "volcanic")
            for (int i = 0; i < 14; i++)
            {
                var c = new Vector3(rng.RandfRange(-1, 1), rng.RandfRange(-1, 1), rng.RandfRange(-1, 1)).Normalized();
                calderas.Add((c, rng.RandfRange(0.05f, 0.14f), i < 6));
            }
        // düzensiz siluet: kenar yarıçapı açıya göre dalgalanır
        float[] edge = new float[64];
        for (int i = 0; i < 64; i++)
        {
            float a = i / 64f * Mathf.Tau;
            edge[i] = m.Irregular ? 0.78f + 0.12f * Fbm(new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * 1.4f + Vector3.One * ofs, 3) * 2f - 0.12f + 0.07f * Mathf.Cos(2 * a + ofs) : 0.97f;
        }

        var albedo = new byte[S * S * 4];
        var height = new float[S * S];
        var emit = new float[S * S];
        var mask = new float[S * S];
        var nrm = new Vector3[S * S];
        Color baseA, baseB;
        switch (m.Kind)
        {
            case "ice": baseA = new Color(0.86f, 0.9f, 0.95f); baseB = new Color(0.72f, 0.78f, 0.86f); break;
            case "volcanic": baseA = new Color(0.92f, 0.82f, 0.42f); baseB = new Color(0.86f, 0.55f, 0.24f); break;
            case "dust": baseA = new Color(0.52f, 0.4f, 0.32f); baseB = new Color(0.36f, 0.28f, 0.23f); break;
            default:
                float g = rng.RandfRange(0.5f, 0.62f), w = rng.RandfRange(-0.03f, 0.03f);
                baseA = new Color(g + w, g, g - w); baseB = new Color(g * 0.55f + w, g * 0.55f, g * 0.57f - w); break;
        }

        for (int j = 0; j < S; j++)
            for (int i = 0; i < S; i++)
            {
                int idx = j * S + i;
                float x = (i + 0.5f) / S * 2f - 1f, y = (j + 0.5f) / S * 2f - 1f;
                float rr = Mathf.Sqrt(x * x + y * y);
                float ang = Mathf.PosMod(Mathf.Atan2(y, x), Mathf.Tau) / Mathf.Tau * 64f;
                int e0 = (int)ang % 64; float ef = ang - (int)ang;
                float e = Mathf.Lerp(edge[e0], edge[(e0 + 1) % 64], ef);
                float px = 1f / S * 2f;
                mask[idx] = Mathf.Clamp((e - rr) / px + 0.5f, 0f, 1f);
                if (rr >= e + px) continue;
                float u = Mathf.Min(rr / e, 0.999f);
                var n = new Vector3(x / e, y / e, Mathf.Sqrt(1f - u * u));
                if (rr > 0.0001f && u > 0.999f) n = new Vector3(x / rr, y / rr, 0.02f);
                n = n.Normalized();
                nrm[idx] = n;
                var p = n + Vector3.One * ofs;

                float f = Fbm(p * 2.2f, 5);
                float col = Mathf.Clamp((f - 0.5f) * 1.6f + 0.5f, 0f, 1f);
                float h = (f - 0.5f) * 0.05f;
                Color c = baseA.Lerp(baseB, 1f - col);
                float bright = 1f;

                if (m.Kind == "crater" || m.Kind == "dust")
                {
                    // koyu ovalar (maria): düşük frekanslı, yumuşak kenarlı lekeler
                    float mare = Fbm(p * 0.9f + new Vector3(7, 3, 1), 4);
                    float mk = Mathf.SmoothStep(0.52f, 0.6f, mare);
                    if (m.Kind == "crater") { c = c.Lerp(baseB.Darkened(0.25f), mk * 0.75f); h -= mk * 0.02f; }
                    if (m.Kind == "dust")
                    {
                        float groove = Mathf.Abs(Mathf.Sin((n.Y * 9f + Fbm(p * 1.5f, 2) * 3f) * Mathf.Pi));
                        bright *= 0.92f + 0.08f * Mathf.SmoothStep(0f, 0.3f, groove);
                        h -= (1f - Mathf.SmoothStep(0f, 0.25f, groove)) * 0.01f;
                    }
                }
                if (m.Kind == "ice")
                {
                    // uzun çatlak çizgileri (lineae): katmanlı gürültünün sıfır geçişleri
                    for (int k = 0; k < 2; k++)
                    {
                        float v = Fbm(p * (1.6f + k * 1.3f) + new Vector3(k * 5, 0, k * 2), 4) - 0.5f;
                        float line = 1f - Mathf.SmoothStep(0.004f, 0.02f - k * 0.006f, Mathf.Abs(v));
                        c = c.Lerp(new Color(0.62f, 0.42f, 0.32f), line * (0.75f - k * 0.25f));
                        h += line * 0.01f;
                    }
                    float spot = Mathf.SmoothStep(0.58f, 0.68f, Fbm(p * 1.1f + new Vector3(2, 9, 4), 3));
                    c = c.Lerp(new Color(0.7f, 0.6f, 0.52f), spot * 0.45f);
                }
                if (m.Kind == "volcanic")
                {
                    float sul = Fbm(p * 3.5f + new Vector3(1, 1, 8), 4);
                    c = c.Lerp(new Color(0.96f, 0.95f, 0.8f), Mathf.SmoothStep(0.6f, 0.72f, sul) * 0.7f);
                    c = c.Lerp(new Color(0.55f, 0.3f, 0.12f), Mathf.SmoothStep(0.42f, 0.3f, sul) * 0.6f);
                    foreach (var (cc, cr, hot) in calderas)
                    {
                        float d = Mathf.Acos(Mathf.Clamp(n.Dot(cc), -1f, 1f)) / cr;
                        if (d > 2.6f) continue;
                        // koyu kaldera, etrafında kızıl-turuncu çökelti halkası
                        c = c.Lerp(new Color(0.1f, 0.07f, 0.06f), (1f - Mathf.SmoothStep(0.25f, 0.45f, d)) * 0.9f);
                        c = c.Lerp(new Color(0.75f, 0.28f, 0.12f), Mathf.Clamp(1f - Mathf.Abs(d - 1.5f), 0f, 1f) * 0.55f);
                        if (hot) emit[idx] = Mathf.Max(emit[idx], 1f - Mathf.SmoothStep(0.05f, 0.35f, d));
                        h -= (1f - Mathf.SmoothStep(0.2f, 0.5f, d)) * 0.02f;
                    }
                }
                foreach (var cr in craters)
                {
                    float cd = n.Dot(cr.C);
                    float d = Mathf.Acos(Mathf.Clamp(cd, -1f, 1f)) / cr.R;
                    float reach = cr.Rays > 0 ? 6f : 2.2f;
                    if (d > reach) continue;
                    float depth = cr.R * 0.35f;
                    // kase, yükselen kenar, dış eğim; büyük kraterlerde merkez tepesi
                    if (d < 1f) h -= depth * (1f - d * d);
                    h += depth * 0.45f * Mathf.Exp(-Mathf.Pow((d - 1f) / 0.18f, 2f));
                    if (cr.R > 0.16f) h += depth * 0.35f * Mathf.Exp(-Mathf.Pow(d / 0.15f, 2f));
                    float fresh = 0.4f + 0.6f * cr.Fresh;
                    if (d < 0.9f) bright *= 1f - 0.08f * fresh;
                    else if (d < 1.15f) bright *= 1f + 0.18f * fresh;
                    else if (d < 2f) bright *= 1f + 0.1f * fresh * (2f - d);
                    if (cr.Rays > 0 && d > 1f)
                    {
                        var wv = n - cr.C * cd;
                        float a = Mathf.Atan2(wv.Dot(cr.T2), wv.Dot(cr.T1));
                        float ray = Mathf.Pow(Mathf.Abs(Mathf.Sin(a * cr.Rays * 0.5f + Fbm(p * 4f, 2) * 2f)), 14f);
                        bright *= 1f + 0.45f * ray * Mathf.Clamp(1f - (d - 1f) / (reach - 1f), 0f, 1f);
                    }
                }
                c = new Color(c.R * bright, c.G * bright, c.B * bright);
                height[idx] = h;
                albedo[idx * 4] = (byte)(Mathf.Clamp(c.R, 0f, 1f) * 255);
                albedo[idx * 4 + 1] = (byte)(Mathf.Clamp(c.G, 0f, 1f) * 255);
                albedo[idx * 4 + 2] = (byte)(Mathf.Clamp(c.B, 0f, 1f) * 255);
            }

        // normal: küre normali + yükseklik eğiminden kabartma; alfa = sıcak nokta ışıması
        var nb = new byte[S * S * 4];
        float k2 = S * 0.5f * 3.2f;
        for (int j = 0; j < S; j++)
            for (int i = 0; i < S; i++)
            {
                int idx = j * S + i;
                albedo[idx * 4 + 3] = (byte)(mask[idx] * 255);
                var n = nrm[idx];
                if (n == Vector3.Zero) { nb[idx * 4 + 2] = 255; continue; }
                float hx = height[j * S + Math.Min(i + 1, S - 1)] - height[j * S + Math.Max(i - 1, 0)];
                float hy = height[Math.Min(j + 1, S - 1) * S + i] - height[Math.Max(j - 1, 0) * S + i];
                if (mask[idx] < 1f) { hx = 0; hy = 0; }
                n = (n - new Vector3(hx, hy, 0) * k2 * 0.35f).Normalized();
                nb[idx * 4] = (byte)((n.X * 0.5f + 0.5f) * 255);
                nb[idx * 4 + 1] = (byte)((n.Y * 0.5f + 0.5f) * 255);
                nb[idx * 4 + 2] = (byte)((n.Z * 0.5f + 0.5f) * 255);
                nb[idx * 4 + 3] = (byte)(Mathf.Clamp(emit[idx], 0f, 1f) * 255);
            }
        return new Raw(albedo, nb, calderas.Count > 0, S);
    }

    // --- 3B değer gürültüsü ---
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
        float L(float a, float b, float t) => a + (b - a) * t;
        return L(L(L(Hash(x, y, z), Hash(x + 1, y, z), fx), L(Hash(x, y + 1, z), Hash(x + 1, y + 1, z), fx), fy),
                 L(L(Hash(x, y, z + 1), Hash(x + 1, y, z + 1), fx), L(Hash(x, y + 1, z + 1), Hash(x + 1, y + 1, z + 1), fx), fy), fz);
    }

    private static float Fbm(Vector3 p, int oct)
    {
        float s = 0, a = 0.5f, tot = 0;
        for (int i = 0; i < oct; i++) { s += Noise(p) * a; tot += a; p *= 2.03f; a *= 0.5f; }
        return s / tot;
    }
}
