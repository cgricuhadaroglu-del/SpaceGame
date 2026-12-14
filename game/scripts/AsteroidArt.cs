using System.Collections.Generic;
using System.Threading.Tasks;
using Godot;

namespace Uzay.Game;

/// <summary>
/// Gerçekçi maden asteroitleri (kullanıcı 14.12: "asteroitler çok yapay duruyor").
/// Her asteroit için tohumdan (kimlik → 16 biçim çeşidi × maden türü) iki doku üretilir: renk (alfa = kırık kaya siluеti)
/// ve yüzey normali (alfa = cevher parıltısı). Işık moon_surface.gdshader ile her karede yıldız yönünden gelir, böylece
/// asteroit kendi ekseninde yavaşça dönerken gölgesi doğru kalır.
/// Biçim: yumru yükseklik alanı (çok frekanslı gürültü + bir iki büyük kopma oyuğu), kraterler, kırık çatlaklar.
/// Malzeme maden türüne göre: demir (pas lekeli koyu metal-kaya, metal damar), bakır (yeşil-turuncu damar),
/// kristal (kül grisi kaya, içinden çıkan ışıyan camgöbeği kristal kümeleri), buz (kirli beyaz, mavi çatlaklar),
/// boşluk kırığı (koyu kaya, yeşil-turkuaz ışıyan damar). Bilinmeyen türler koyu karbonlu kaya + renkli damar.
/// Dokular arka planda üretilir (MoonArt ile aynı yol); hazır olana kadar eski çizim görünür.
/// </summary>
public static class AsteroidArt
{
    public sealed record Tex(ImageTexture Albedo, ImageTexture Normal, float Glow);
    private sealed record Raw(byte[] Albedo, byte[] Normal, float Glow, int S);

    private static readonly Dictionary<long, Tex> Cache = new();
    private static readonly Dictionary<long, Task<Raw>> Pending = new();
    public const int Variants = 16;

    public static int VariantOf(int id) => (int)(unchecked((uint)id * 2654435761u) >> 8) % Variants;

    public static Tex? Get(int id, string good, Color ore, int size, ref int budget)
    {
        int v = VariantOf(id);
        long key = ((long)good.GetHashCode() << 12) ^ (v * 4 + (size > 64 ? 1 : 0));
        if (Cache.TryGetValue(key, out var t)) return t;
        // Blender kayası (14.12): 8 gerçek 3B biçim (nötr albedo + normal, A = cevher damarı); maden rengine göre boyanır
        if (Settings.NewArt && good is not ("crystal" or "void_shard"))
        {
            string bp = $"res://assets/sprites_bl/asteroids/asteroid_{v % 8}";
            if (ResourceLoader.Exists(bp + ".png") && ResourceLoader.Exists(bp + "_n.png"))
            {
                if (budget <= 0) return null;
                budget--;
                var bai = GD.Load<Texture2D>(bp + ".png").GetImage(); var bni = GD.Load<Texture2D>(bp + "_n.png").GetImage();
                if (bai.IsCompressed()) bai.Decompress();
                if (bni.IsCompressed()) bni.Decompress();
                bai.Convert(Image.Format.Rgba8); bni.Convert(Image.Format.Rgba8);
                int s2 = size > 64 ? 256 : 128;
                if (bai.GetWidth() != s2) { bai.Resize(s2, s2, Image.Interpolation.Lanczos); bni.Resize(s2, s2, Image.Interpolation.Lanczos); }
                var px = bai.GetData(); var nx = bni.GetData();
                bool icy = good == "ice";
                for (int i = 0; i < px.Length; i += 4)
                {
                    float vein = nx[i + 3] / 255f;
                    float k = icy ? 1.9f : 1.25f;                                  // buz açık, kaya orta ton
                    float tr = Mathf.Lerp(1f, ore.R * 1.5f, icy ? 0.45f : 0.22f), tg = Mathf.Lerp(1f, ore.G * 1.5f, icy ? 0.45f : 0.22f), tb = Mathf.Lerp(1f, ore.B * 1.5f, icy ? 0.45f : 0.22f);
                    px[i] = (byte)Mathf.Clamp(Mathf.Lerp(px[i] * k * tr, ore.R * 255f, vein * 0.75f), 0f, 255f);
                    px[i + 1] = (byte)Mathf.Clamp(Mathf.Lerp(px[i + 1] * k * tg, ore.G * 255f, vein * 0.75f), 0f, 255f);
                    px[i + 2] = (byte)Mathf.Clamp(Mathf.Lerp(px[i + 2] * k * tb, ore.B * 255f, vein * 0.75f), 0f, 255f);
                }
                bai = Image.CreateFromData(s2, s2, false, Image.Format.Rgba8, px);
                bai.GenerateMipmaps(); bni.GenerateMipmaps();
                if (Cache.Count > 200) Cache.Clear();
                t = new Tex(ImageTexture.CreateFromImage(bai), ImageTexture.CreateFromImage(bni), 1f);
                Cache[key] = t;
                return t;
            }
        }
        if (!Pending.TryGetValue(key, out var task))
        {
            float r = ore.R, g = ore.G, b = ore.B;
            Pending[key] = Task.Run(() => Build(v, good, r, g, b, size));
            return null;
        }
        if (!task.IsCompleted || budget <= 0) return null;
        budget--;
        Pending.Remove(key);
        if (Cache.Count > 200) Cache.Clear();
        var raw = task.Result;
        var ai = Image.CreateFromData(raw.S, raw.S, false, Image.Format.Rgba8, raw.Albedo); ai.GenerateMipmaps();
        var ni = Image.CreateFromData(raw.S, raw.S, false, Image.Format.Rgba8, raw.Normal); ni.GenerateMipmaps();
        t = new Tex(ImageTexture.CreateFromImage(ai), ImageTexture.CreateFromImage(ni), raw.Glow);
        Cache[key] = t;
        return t;
    }

    private static Raw Build(int variant, string good, float oreR, float oreG, float oreB, int S)
    {
        var rng = new ArtRng(variant * 7919 + 101);
        var ore = new Color(oreR, oreG, oreB);
        float ofs = rng.RandfRange(0, 100);
        // ana biçim: uzunlamasına yumru (ölçek + yön), kenar dalgası, bir iki kopma oyuğu
        float elong = rng.RandfRange(0.62f, 0.95f), rotA = rng.RandfRange(0, Mathf.Tau);
        float ca = Mathf.Cos(rotA), sa = Mathf.Sin(rotA);
        var bites = new List<(Vector2 C, float R)>();
        int nb = rng.RandiRange(1, 3);
        for (int i = 0; i < nb; i++)
        {
            float a = rng.RandfRange(0, Mathf.Tau);
            bites.Add((new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * rng.RandfRange(0.75f, 1.0f), rng.RandfRange(0.16f, 0.32f)));
        }
        var craters = new List<(Vector2 C, float R)>();
        for (int i = 0; i < 14; i++)
            craters.Add((new Vector2(rng.RandfRange(-0.8f, 0.8f), rng.RandfRange(-0.8f, 0.8f)), 0.04f + 0.16f * Mathf.Pow(rng.Randf(), 2.5f)));
        var crystals = new List<(Vector2 C, float R, float A)>();
        bool cryst = good is "crystal" or "void_shard";
        if (cryst)
            for (int i = 0; i < 4; i++)
                {
                    // küme: aynı kökten farklı yönlere çıkan 2-3 uzun sivri kristal
                    var root = new Vector2(rng.RandfRange(-0.4f, 0.4f), rng.RandfRange(-0.4f, 0.4f)); float a0 = rng.RandfRange(0, Mathf.Tau);
                    for (int q = 0; q < 3; q++) crystals.Add((root, rng.RandfRange(0.08f, 0.15f), a0 + (q - 1) * 0.6f));
                }

        Color rockA, rockB; float veinAmt; Color vein = ore;
        switch (good)
        {
            case "iron_ore": rockA = new Color(0.4f, 0.37f, 0.35f); rockB = new Color(0.24f, 0.22f, 0.21f); veinAmt = 0.45f; vein = new Color(0.68f, 0.64f, 0.6f); break;   // metalik damar
            case "copper_ore": rockA = new Color(0.4f, 0.35f, 0.3f); rockB = new Color(0.24f, 0.21f, 0.19f); veinAmt = 0.65f; break;
            case "crystal": rockA = new Color(0.38f, 0.38f, 0.4f); rockB = new Color(0.2f, 0.2f, 0.22f); veinAmt = 0.25f; break;
            case "ice": rockA = new Color(0.78f, 0.8f, 0.82f); rockB = new Color(0.5f, 0.52f, 0.55f); veinAmt = 0.5f; vein = new Color(0.45f, 0.7f, 0.9f); break;
            case "void_shard": rockA = new Color(0.22f, 0.22f, 0.25f); rockB = new Color(0.12f, 0.12f, 0.14f); veinAmt = 0.7f; break;
            default: rockA = new Color(0.36f, 0.33f, 0.31f); rockB = new Color(0.2f, 0.19f, 0.18f); veinAmt = 0.5f; break;
        }

        int N = S * S;
        var height = new float[N];
        var mask = new float[N];
        var albedo = new byte[N * 4];
        var glow = new float[N];
        float px = 2f / S;
        for (int j = 0; j < S; j++)
            for (int i = 0; i < S; i++)
            {
                int idx = j * S + i;
                float x = (i + 0.5f) / S * 2f - 1f, y = (j + 0.5f) / S * 2f - 1f;
                // döndürülmüş, basık uzay: yumru biçim
                float lx = (x * ca + y * sa), ly = (-x * sa + y * ca) / elong;
                float rr = Mathf.Sqrt(lx * lx + ly * ly);
                float ang = Mathf.Atan2(ly, lx);
                var dirv = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0f);
                float edge = 0.86f + 0.16f * (AFbm(dirv * 1.3f + Vector3.One * ofs, 3) - 0.5f) * 2f + 0.05f * (AFbm(dirv * 4f + Vector3.One * ofs, 2) - 0.5f) * 2f;
                float inside = edge - rr;
                foreach (var (bc, br) in bites)
                {
                    float bd = new Vector2(x, y).DistanceTo(bc) - br + (AFbm(new Vector3(x, y, 0f) * 5f + Vector3.One * ofs, 3) - 0.5f) * 0.12f;
                    inside = Mathf.Min(inside, bd);          // oyuk: siluetten çıkar (kenarı pürüzlü kırık)
                }
                float m = Mathf.Clamp(inside / px + 0.5f, 0f, 1f);
                mask[idx] = m;
                if (inside < -px) continue;
                float u = Mathf.Clamp(rr / edge, 0f, 0.999f);
                var p = new Vector3(x, y, 0f) * 2f + Vector3.One * ofs;
                float bump = AFbm(p * 1.6f, 5);
                float h = Mathf.Sqrt(1f - u * u) * (0.75f + 0.5f * bump);
                // kopma oyuklarının içi çukur ve düz kırık yüzey
                foreach (var (bc, br) in bites)
                {
                    float bd = new Vector2(x, y).DistanceTo(bc) / (br + 0.12f);
                    if (bd < 1f) h -= (1f - bd) * 0.18f;
                }
                foreach (var (cc, cr) in craters)
                {
                    float d = new Vector2(x, y).DistanceTo(cc) / cr;
                    if (d > 1.6f) continue;
                    if (d < 1f) h -= cr * 0.6f * (1f - d * d);
                    h += cr * 0.25f * Mathf.Exp(-Mathf.Pow((d - 1f) / 0.2f, 2f));
                }
                // çatlaklar
                float crack = Mathf.Abs(AFbm(p * 2.2f + new Vector3(3, 1, 4), 4) - 0.5f);
                float cl = 1f - Mathf.SmoothStep(0.006f, 0.022f, crack);
                h -= cl * 0.04f;
                height[idx] = h;

                float f = AFbm(p * 3f + new Vector3(9, 2, 5), 4);
                var c = rockA.Lerp(rockB, Mathf.SmoothStep(0.35f, 0.7f, f));
                c = c.Darkened(cl * 0.45f);
                // cevher damarları: katmanlı gürültünün sıfır geçişi boyunca, bölgesel yoğunluk
                float vz = Mathf.Abs(AFbm(p * 1.4f + new Vector3(1, 7, 3), 5) - 0.5f);
                float vr = (1f - Mathf.SmoothStep(0.01f, 0.045f, vz)) * Mathf.SmoothStep(0.4f, 0.6f, AFbm(p * 0.9f + new Vector3(4, 4, 1), 3));
                c = c.Lerp(vein, vr * veinAmt);
                float g = vr * (good is "copper_ore" or "void_shard" ? 0.6f : good == "iron_ore" ? 0.25f : 0.4f);
                if (good == "iron_ore") c = c.Lerp(new Color(0.55f, 0.3f, 0.18f), Mathf.SmoothStep(0.62f, 0.76f, AFbm(p * 2f + new Vector3(2, 2, 9), 3)) * 0.3f);   // pas
                if (good == "copper_ore") c = c.Lerp(new Color(0.3f, 0.55f, 0.45f), Mathf.SmoothStep(0.62f, 0.75f, AFbm(p * 2.4f + new Vector3(8, 1, 1), 3)) * 0.45f);   // bakır yeşili
                // kristal kümeleri: köşeli parlak yüzeyler, kaya üstünde yükselir
                foreach (var (kc, kr, ka) in crystals)
                {
                    // sivri prizma: kökten dışa doğru uzanır, ucu daralır; iki yüzü farklı tonda
                    var dv = (new Vector2(x, y) - kc).Rotated(-ka);
                    if (dv.X < -kr * 0.2f || dv.X > kr * 2.2f) continue;
                    float halfW = kr * 0.45f * (1f - Mathf.Clamp(dv.X / (kr * 2.2f), 0f, 1f));
                    float k = 1f - Mathf.SmoothStep(halfW * 0.8f, halfW + 0.004f, Mathf.Abs(dv.Y));
                    if (k <= 0f) continue;
                    float shade = dv.Y > 0 ? 1f : 0.62f;
                    c = c.Lerp(ore.Lightened(0.25f) * shade, k);
                    height[idx] += k * kr * 0.8f;
                    g = Mathf.Max(g, k * 0.85f);
                }
                glow[idx] = g;
                albedo[idx * 4] = (byte)(Mathf.Clamp(c.R, 0f, 1f) * 255);
                albedo[idx * 4 + 1] = (byte)(Mathf.Clamp(c.G, 0f, 1f) * 255);
                albedo[idx * 4 + 2] = (byte)(Mathf.Clamp(c.B, 0f, 1f) * 255);
            }
        // normal: yükseklik alanının eğiminden (yumru gölgeler); kenarda dışa bakan yan yüz
        var nbuf = new byte[N * 4];
        float k2 = S * 0.22f;
        float glowSum = 0f;
        for (int j = 0; j < S; j++)
            for (int i = 0; i < S; i++)
            {
                int idx = j * S + i;
                albedo[idx * 4 + 3] = (byte)(mask[idx] * 255);
                if (mask[idx] <= 0f) { nbuf[idx * 4 + 2] = 255; continue; }
                float hl = i > 0 && mask[idx - 1] > 0 ? height[idx - 1] : height[idx] - 0.12f;
                float hr = i < S - 1 && mask[idx + 1] > 0 ? height[idx + 1] : height[idx] - 0.12f;
                float hu = j > 0 && mask[idx - S] > 0 ? height[idx - S] : height[idx] - 0.12f;
                float hd = j < S - 1 && mask[idx + S] > 0 ? height[idx + S] : height[idx] - 0.12f;
                var n = new Vector3(-(hr - hl) * k2, -(hd - hu) * k2, 1f).Normalized();
                nbuf[idx * 4] = (byte)((n.X * 0.5f + 0.5f) * 255);
                nbuf[idx * 4 + 1] = (byte)((n.Y * 0.5f + 0.5f) * 255);
                nbuf[idx * 4 + 2] = (byte)((n.Z * 0.5f + 0.5f) * 255);
                nbuf[idx * 4 + 3] = (byte)(Mathf.Clamp(glow[idx], 0f, 1f) * 255);
                glowSum += glow[idx];
            }
        return new Raw(albedo, nbuf, glowSum > 0 ? 1f : 0f, S);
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
        float Lp(float a, float b, float t) => a + (b - a) * t;
        return Lp(Lp(Lp(Hash(x, y, z), Hash(x + 1, y, z), fx), Lp(Hash(x, y + 1, z), Hash(x + 1, y + 1, z), fx), fy),
                  Lp(Lp(Hash(x, y, z + 1), Hash(x + 1, y, z + 1), fx), Lp(Hash(x, y + 1, z + 1), Hash(x + 1, y + 1, z + 1), fx), fy), fz);
    }

    private static float AFbm(Vector3 p, int oct)
    {
        float s = 0, a = 0.5f, tot = 0;
        for (int i = 0; i < oct; i++) { s += Noise(p) * a; tot += a; p *= 2.03f; a *= 0.5f; }
        return s / tot;
    }
}
