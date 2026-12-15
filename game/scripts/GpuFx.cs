using System.Collections.Generic;
using Godot;

namespace Uzay.Game;

/// <summary>
/// GPU parçacıkları (madde 10): patlama ateşi, kıvılcım, duman, enkaz parçası, kor. Her tür için havuzlu tek atımlık
/// GPUParticles2D (ParticleProcessMaterial: renk rampası, boy eğrisi, sönümleme). Parçacık hesabı ekran kartında; CPU yalnız
/// yayıcıyı yerine koyup yeniden başlatır. Havuz boyu ve parçacık oranı kaliteye bağlı (<see cref="Gfx.Particles"/>):
/// 200+ gemilik savaşta aynı anda en çok N yayıcı canlı kalır, en eskisi yeniden kullanılır.
/// Forward+ ve Compatibility'de çalışır.
/// </summary>
public partial class GpuFx : Node2D
{
    public enum Kind { Fire, Sparks, Smoke, Debris, Embers, Flash, Ring }

    private sealed class Pool
    {
        public readonly List<GpuParticles2D> Items = new();
        public int Next;
    }

    private readonly Dictionary<Kind, Pool> _pools = new();
    public static GpuFx? Instance;
    public Rect2 Cull = new(-1e6f, -1e6f, 2e6f, 2e6f);

    private static Texture2D? _chunk, _streak, _puff, _flare, _thin;

    /// <summary>İnce şok halkası: dış kenarı keskin, içe doğru kısa kuyruk (basınç cephesi gibi).</summary>
    private static Texture2D Thin
    {
        get
        {
            if (_thin is not null) return _thin;
            const int S = 256;
            var img = Image.CreateEmpty(S, S, false, Image.Format.Rgba8);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float u = (x + 0.5f) / S * 2 - 1, v = (y + 0.5f) / S * 2 - 1;
                    float r = Mathf.Sqrt(u * u + v * v);
                    float a = r > 0.94f ? Mathf.SmoothStep(0.975f, 0.94f, r) : Mathf.Pow(Mathf.SmoothStep(0.74f, 0.94f, r), 3f);
                    img.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            return _thin = ImageTexture.CreateFromImage(img);
        }
    }

    /// <summary>
    /// 14.12 kalite turu: ateş ve duman için dokulu "pof" (kabarık bulut). Düz yumuşak disk yerine topaklı, kenarı düzensiz
    /// alfa; her parçacık rastgele açıyla döndüğü için patlama tek bir bulanık top gibi değil, katmanlı alev gibi okunur.
    /// </summary>
    private static Texture2D Puff
    {
        get
        {
            if (_puff is not null) return _puff;
            const int S = 96;
            var img = Image.CreateEmpty(S, S, false, Image.Format.Rgba8);
            float H(int x, int y) { uint h = (uint)(x * 374761393 + y * 668265263); h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xffff) / 65535f; }
            float N(float x, float y)
            {
                int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y); float fx = x - xi, fy = y - yi;
                fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
                return Mathf.Lerp(Mathf.Lerp(H(xi, yi), H(xi + 1, yi), fx), Mathf.Lerp(H(xi, yi + 1), H(xi + 1, yi + 1), fx), fy);
            }
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float u = (x + 0.5f) / S * 2 - 1, v = (y + 0.5f) / S * 2 - 1;
                    float n = 0.55f * N(u * 2.2f + 5, v * 2.2f + 9) + 0.3f * N(u * 4.7f + 31, v * 4.7f + 17) + 0.15f * N(u * 9.5f + 3, v * 9.5f + 41);
                    float r = Mathf.Sqrt(u * u + v * v) + (n - 0.5f) * 0.55f;        // kenar gürültüyle girintili
                    float a = Mathf.SmoothStep(0.92f, 0.25f, r) * (0.45f + 0.75f * n);
                    float l = 0.7f + 0.3f * n;
                    img.SetPixel(x, y, new Color(l, l, l, Mathf.Clamp(a, 0, 1)));
                }
            return _puff = ImageTexture.CreateFromImage(img);
        }
    }

    /// <summary>İlk karenin parlaması: sıkı çekirdek + yatay anamorfik çizgi + kısa dikey ve çapraz ışınlar.</summary>
    private static Texture2D Flare
    {
        get
        {
            if (_flare is not null) return _flare;
            const int S = 128;
            var img = Image.CreateEmpty(S, S, false, Image.Format.Rgba8);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    float u = (x + 0.5f) / S * 2 - 1, v = (y + 0.5f) / S * 2 - 1;
                    float r = Mathf.Sqrt(u * u + v * v);
                    float core = Mathf.Exp(-r * r * 60f);
                    float hz = Mathf.Exp(-Mathf.Abs(v) * 34f) * Mathf.Exp(-Mathf.Abs(u) * 2.6f);
                    float vt = Mathf.Exp(-Mathf.Abs(u) * 40f) * Mathf.Exp(-Mathf.Abs(v) * 5.5f) * 0.7f;
                    float d1 = Mathf.Exp(-Mathf.Abs(u - v) * 30f) * Mathf.Exp(-r * 6f) * 0.45f, d2 = Mathf.Exp(-Mathf.Abs(u + v) * 30f) * Mathf.Exp(-r * 6f) * 0.45f;
                    float a = Mathf.Clamp(core + hz + vt + d1 + d2, 0, 1) * Mathf.SmoothStep(1f, 0.8f, r);
                    img.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            return _flare = ImageTexture.CreateFromImage(img);
        }
    }

    /// <summary>Kırık levha parçası: koyu metal, bir kenarı ışık almış düzensiz dörtgen.</summary>
    private static Texture2D Chunk
    {
        get
        {
            if (_chunk is not null) return _chunk;
            var img = Image.CreateEmpty(16, 16, false, Image.Format.Rgba8);
            var pts = new[] { new Vector2(2, 4), new Vector2(11, 1), new Vector2(14, 9), new Vector2(6, 14) };
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                {
                    var p = new Vector2(x + 0.5f, y + 0.5f);
                    if (!Geometry2D.IsPointInPolygon(p, pts)) continue;
                    float lit = x + y < 12 ? 1f : 0.55f;
                    img.SetPixel(x, y, new Color(0.62f * lit, 0.6f * lit, 0.58f * lit, 1f));
                }
            return _chunk = ImageTexture.CreateFromImage(img);
        }
    }

    /// <summary>Kıvılcım çizgisi: hıza göre hizalanıp uzar.</summary>
    private static Texture2D Streak => _streak ??= new GradientTexture2D
    {
        Gradient = new Gradient { Offsets = new[] { 0f, 0.5f, 1f }, Colors = new[] { new Color(1, 1, 1, 0), new Color(1, 1, 1, 1), new Color(1, 1, 1, 0) } },
        Width = 6, Height = 32, Fill = GradientTexture2D.FillEnum.Linear, FillFrom = new Vector2(0.5f, 0f), FillTo = new Vector2(0.5f, 1f),
    };

    public override void _Ready()
    {
        Instance = this;
        ZIndex = 11; // savaş efektinin (10) hemen üstü, ekran efektinin (15) altı
    }

    public override void _ExitTree() { if (Instance == this) Instance = null; }

    private static int PoolSize(Kind k) => (k is Kind.Fire or Kind.Sparks ? 28 : 18) * Gfx.Q switch { 0 => 1, 1 => 2, _ => 3 } / 3 + 4;

    private static Gradient Ramp(params (float, Color)[] stops)
    {
        var g = new Gradient();
        g.Offsets = System.Array.ConvertAll(stops, s => s.Item1);
        g.Colors = System.Array.ConvertAll(stops, s => s.Item2);
        return g;
    }

    private static CurveTexture Curve(params (float, float)[] pts)
    {
        var c = new Curve();
        foreach (var (x, y) in pts) c.AddPoint(new Vector2(x, y));
        return new CurveTexture { Curve = c };
    }

    private GpuParticles2D Make(Kind k)
    {
        var m = new ParticleProcessMaterial
        {
            Gravity = Vector3.Zero,
            ParticleFlagDisableZ = true,
            Direction = new Vector3(1, 0, 0),
            Spread = 180f,
        };
        var add = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add, LightMode = CanvasItemMaterial.LightModeEnum.Unshaded };
        var p = new GpuParticles2D { OneShot = true, Emitting = false, LocalCoords = false, Explosiveness = 1f, FixedFps = 0, Interpolate = false };
        switch (k)
        {
            case Kind.Fire: // ateş: dışa fırlar, hızla frenlenir (vuruş hissi), beyaz-sıcak → sarı → turuncu → koyu kor
                p.Amount = 16; p.Lifetime = 0.8f; p.Texture = Puff; p.Material = add; p.Randomness = 0.5f;
                m.InitialVelocityMin = 70; m.InitialVelocityMax = 260; m.DampingMin = 420; m.DampingMax = 620;
                m.ScaleMin = 0.42f; m.ScaleMax = 0.9f;
                m.ScaleCurve = Curve((0f, 0.3f), (0.14f, 0.95f), (1f, 1.25f));
                m.ColorRamp = new GradientTexture1D { Gradient = Ramp((0f, new Color(1.35f, 1.2f, 0.95f, 0.6f)), (0.1f, new Color(1.2f, 0.8f, 0.28f, 0.6f)), (0.35f, new Color(0.95f, 0.36f, 0.09f, 0.6f)), (0.7f, new Color(0.45f, 0.1f, 0.04f, 0.45f)), (1f, new Color(0.12f, 0.03f, 0.02f, 0f))) };
                m.EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Sphere; m.EmissionSphereRadius = 4f;
                m.AngleMin = 0; m.AngleMax = 360; m.AngularVelocityMin = -50; m.AngularVelocityMax = 50;
                break;
            case Kind.Sparks: // kıvılcım: az ama uzun, hıza hizalı; hız dağılımı geniş (birkaçı çok uzağa gider)
                p.Amount = 26; p.Lifetime = 0.95f; p.Texture = Streak; p.Material = add; p.Randomness = 0.7f;
                m.ParticleFlagAlignY = true;
                m.InitialVelocityMin = 140; m.InitialVelocityMax = 680; m.DampingMin = 240; m.DampingMax = 460;
                m.ScaleMin = 0.3f; m.ScaleMax = 1f;
                m.ScaleCurve = Curve((0f, 1f), (0.5f, 0.6f), (1f, 0f));
                m.ColorRamp = new GradientTexture1D { Gradient = Ramp((0f, new Color(2.6f, 2.3f, 1.7f, 1f)), (0.3f, new Color(2.1f, 1.1f, 0.35f, 1f)), (1f, new Color(0.9f, 0.25f, 0.05f, 0f))) };
                break;
            case Kind.Embers: // kor: patlamadan sonra kalan, yavaş süzülüp sönen noktalar (devam hissi)
                p.Amount = 14; p.Lifetime = 2.6f; p.Texture = Glow.Hot; p.Material = add; p.Randomness = 0.7f;
                m.InitialVelocityMin = 14; m.InitialVelocityMax = 110; m.DampingMin = 22; m.DampingMax = 50;
                m.ScaleMin = 0.025f; m.ScaleMax = 0.06f;
                m.ColorRamp = new GradientTexture1D { Gradient = Ramp((0f, new Color(2f, 1.3f, 0.5f, 1f)), (0.5f, new Color(1.2f, 0.4f, 0.1f, 0.85f)), (1f, new Color(0.4f, 0.1f, 0.05f, 0f))) };
                m.TurbulenceEnabled = Gfx.Q >= 2; m.TurbulenceNoiseStrength = 2f; m.TurbulenceNoiseScale = 4f; m.TurbulenceInfluenceMin = 0.05f; m.TurbulenceInfluenceMax = 0.15f;
                break;
            case Kind.Smoke: // duman: ateşin ardından doğar (ilk anda saydam), alttan kor rengi alır, soğuyup dağılır; ışıkla aydınlanır
                p.Amount = 10; p.Lifetime = 3.4f; p.Texture = Puff; p.Randomness = 0.5f; p.Explosiveness = 0.85f;
                p.Material = new CanvasItemMaterial { LightMode = CanvasItemMaterial.LightModeEnum.Unshaded };   // ışıksız: patlama ışığı dumanı beyaza boğmasın
                m.InitialVelocityMin = 25; m.InitialVelocityMax = 120; m.DampingMin = 70; m.DampingMax = 120;
                m.ScaleMin = 0.55f; m.ScaleMax = 1f;
                m.ScaleCurve = Curve((0f, 0.35f), (0.2f, 0.85f), (1f, 1.7f));
                m.ColorRamp = new GradientTexture1D { Gradient = Ramp((0f, new Color(0.5f, 0.3f, 0.16f, 0f)), (0.1f, new Color(0.42f, 0.27f, 0.17f, 0.55f)), (0.35f, new Color(0.17f, 0.16f, 0.16f, 0.5f)), (1f, new Color(0.08f, 0.08f, 0.09f, 0f))) };
                m.AngleMin = 0; m.AngleMax = 360; m.AngularVelocityMin = -18; m.AngularVelocityMax = 18;
                m.EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Sphere; m.EmissionSphereRadius = 8f;
                m.TurbulenceEnabled = Gfx.Q >= 2; m.TurbulenceNoiseStrength = 1.5f; m.TurbulenceNoiseScale = 3f; m.TurbulenceInfluenceMin = 0.02f; m.TurbulenceInfluenceMax = 0.08f;
                break;
            case Kind.Debris: // enkaz: dönerek savrulan levha parçaları; ilk anda kızgın, sonra soğuk metal, ışıktan etkilenir
                p.Amount = 10; p.Lifetime = 3.6f; p.Texture = Chunk; p.Randomness = 0.6f;
                m.InitialVelocityMin = 40; m.InitialVelocityMax = 210; m.DampingMin = 10; m.DampingMax = 30;
                m.ScaleMin = 0.4f; m.ScaleMax = 1.2f;
                m.AngleMin = 0; m.AngleMax = 360; m.AngularVelocityMin = -300; m.AngularVelocityMax = 300;
                m.ColorRamp = new GradientTexture1D { Gradient = Ramp((0f, new Color(2.2f, 1.3f, 0.6f, 1f)), (0.18f, new Color(1.1f, 0.75f, 0.6f, 1f)), (0.4f, new Color(0.7f, 0.68f, 0.66f, 1f)), (0.85f, new Color(0.6f, 0.58f, 0.56f, 1f)), (1f, new Color(0.6f, 0.58f, 0.56f, 0f))) };
                break;
            case Kind.Flash: // ilk kare: yıldız parlaması, 3-4 karede biter (göz kamaşması, top değil)
                p.Amount = 1; p.Lifetime = 0.11f; p.Texture = Flare; p.Material = add;
                m.InitialVelocityMin = 0; m.InitialVelocityMax = 0; m.Spread = 0;
                m.ScaleMin = 1.6f; m.ScaleMax = 1.6f;
                m.ScaleCurve = Curve((0f, 0.55f), (0.25f, 1f), (1f, 0.7f));
                m.ColorRamp = new GradientTexture1D { Gradient = Ramp((0f, new Color(1.15f, 1.1f, 1f, 0.85f)), (0.5f, new Color(1.05f, 0.85f, 0.55f, 0.5f)), (1f, new Color(2f, 1f, 0.4f, 0f))) };
                break;
            case Kind.Ring: // şok halkası: ince, keskin; hızlı açılıp yavaşlar (ease-out), incelerek söner
                p.Amount = 1; p.Lifetime = 0.42f; p.Texture = Thin; p.Material = add;
                m.InitialVelocityMin = 0; m.InitialVelocityMax = 0; m.Spread = 0;
                m.ScaleMin = 0.62f; m.ScaleMax = 0.62f;
                m.ScaleCurve = Curve((0f, 0.08f), (0.25f, 0.68f), (0.6f, 0.9f), (1f, 1f));
                m.ColorRamp = new GradientTexture1D { Gradient = Ramp((0f, new Color(1.8f, 1.6f, 1.3f, 0.8f)), (0.4f, new Color(1.3f, 0.8f, 0.4f, 0.35f)), (1f, new Color(1f, 0.4f, 0.1f, 0f))) };
                break;
        }
        p.ProcessMaterial = m;
        p.VisibilityRect = new Rect2(-600, -600, 1200, 1200);
        AddChild(p);
        return p;
    }

    /// <summary>Bir yayıcıyı konumuna koyup patlatır. <paramref name="scale"/> boyu ve hızı birlikte büyütür.</summary>
    public void Burst(Kind k, Vector2 pos, float scale = 1f, Color? tint = null, Vector2? dir = null, float spread = 180f)
    {
        if (!Cull.HasPoint(pos)) return;
        if (k == Kind.Smoke) { SmokeFx.Blast(pos, 31f * scale); return; }   // v0.64: duman tek yerden (SmokeFx); eski kahverengi parçacık bulutu kalktı
        if (!_pools.TryGetValue(k, out var pool)) _pools[k] = pool = new Pool();
        int size = PoolSize(k);
        GpuParticles2D p;
        if (pool.Items.Count < size) { p = Make(k); pool.Items.Add(p); }
        else { p = pool.Items[pool.Next % pool.Items.Count]; pool.Next++; }
        p.GlobalPosition = pos;
        p.Scale = new Vector2(scale, scale);
        p.Rotation = dir is { } d ? d.Angle() : 0f;
        ((ParticleProcessMaterial)p.ProcessMaterial).Spread = spread;
        p.Modulate = tint ?? Colors.White;
        p.AmountRatio = Gfx.Particles;
        p.Restart();
        p.Emitting = true;
    }

    private readonly List<(double At, System.Action Run)> _later = new();
    private double _clock; private int _impacts;

    public override void _Process(double delta)
    {
        _clock += delta; _impacts = 0;
        for (int i = _later.Count - 1; i >= 0; i--)
            if (_later[i].At <= _clock) { var r = _later[i].Run; _later.RemoveAt(i); r(); }
    }

    private void After(double sec, System.Action run) { if (_later.Count < 96) _later.Add((_clock + sec, run)); }

    /// <summary>
    /// Patlama (14.12 kalite turu). Az katman, her biri bir iş görür ve sırayla gelir:
    /// kare 0 yıldız parlaması + keskin şok halkası (okunur vuruş) → ateş dışa fırlayıp frenlenir → kıvılcım ve kızgın levhalar savrulur →
    /// 60 ms sonra duman ateşin içinden doğar → kor taneleri birkaç saniye süzülür (devam hissi).
    /// Büyük gemide tek dev top yerine gövde boyunca gecikmeli ikincil patlamalar (zincirleme yıkım).
    /// </summary>
    public void Explosion(Vector2 pos, float radiusPx, int sizeClass)
    {
        float s = Mathf.Clamp(radiusPx / 34f, 0.8f, 7f);
        float q = Mathf.Sqrt(s);
        Burst(Kind.Flash, pos, s * 0.65f);
        Burst(Kind.Ring, pos, s * 1.5f);
        Burst(Kind.Fire, pos, s);
        Burst(Kind.Sparks, pos, q * 1.15f);
        Burst(Kind.Debris, pos, q);
        After(0.06, () => { Burst(Kind.Smoke, pos, s * 0.95f); Burst(Kind.Embers, pos, q * 1.3f); });
        int pops = sizeClass >= 3 ? 4 : sizeClass == 2 ? 2 : 0;
        for (int i = 0; i < pops; i++)
        {
            var off = Vector2.FromAngle(i * 2.4f + pos.X * 0.01f) * radiusPx * (0.35f + 0.18f * i);
            float sc = s * (0.5f - 0.05f * i);
            After(0.11 + 0.13 * i, () => { Burst(Kind.Flash, pos + off, sc * 0.7f); Burst(Kind.Fire, pos + off, sc); Burst(Kind.Sparks, pos + off, Mathf.Sqrt(sc)); });
        }
    }

    public void PartBlast(Vector2 pos)
    {
        Burst(Kind.Flash, pos, 0.36f);
        Burst(Kind.Ring, pos, 0.75f);
        Burst(Kind.Fire, pos, 0.7f);
        Burst(Kind.Sparks, pos, 0.85f);
        Burst(Kind.Debris, pos, 0.7f);
        After(0.06, () => Burst(Kind.Smoke, pos, 0.7f));
    }

    /// <summary>İsabet: yüzeyden geri seken kıvılcım konisi + tek karelik küçük parlama; ağır isabette ince halka ve kısa alev.</summary>
    public void Impact(Vector2 pos, Vector2 normal, Color col, bool heavy)
    {
        if (++_impacts > (heavy ? 8 : 5)) return;   // aynı karede yağan isabetler kıvılcım çeşmesine dönmesin
        var c = col.Lerp(Colors.White, 0.3f);
        Burst(Kind.Sparks, pos, heavy ? 0.8f : 0.45f, c, normal, heavy ? 60f : 42f);
        Burst(Kind.Flash, pos, heavy ? 0.24f : 0.14f, c);
        if (heavy) { Burst(Kind.Ring, pos, 0.5f, c); Burst(Kind.Fire, pos + normal * 4f, 0.32f); After(0.05, () => Burst(Kind.Smoke, pos, 0.32f)); }
    }
}
