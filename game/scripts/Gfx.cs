using System.Linq;
using System.Collections.Generic;
using Godot;

namespace Uzay.Game;

/// <summary>
/// Grafik kalitesi (14.12 görsel tur): tek ön ayar (Düşük/Orta/Yüksek = Settings.VfxQuality) her görsel sistemin bütçesini verir.
/// Hedef çizici Forward+ (Vulkan); Vulkan yoksa Godot Compatibility'ye düşer, buradaki her özellik orada da çalışır.
/// </summary>
public static class Gfx
{
    public static int Q => Mathf.Clamp(Settings.VfxQuality, 0, 2);
    /// <summary>Aynı anda yanan dinamik nokta ışığı (patlama, namlu, isabet, motor).</summary>
    public static int MaxLights => Q switch { 0 => 4, 1 => 12, _ => 24 };
    /// <summary>WorldEnvironment glow (bloom). Düşükte kapalı.</summary>
    public static bool Bloom => Settings.Bloom && Q >= 1;
    /// <summary>Ekran efektleri: vignette, renk tonu, distorsiyon (ayarlardan kapatılabilir).</summary>
    public static bool PostFx => Settings.PostFx && Q >= 1;
    /// <summary>Kısa distorsiyon/şok dalgası (hareket hassasiyeti olanlar kapatır).</summary>
    public static bool Distort => PostFx && Settings.Distortion;
    /// <summary>GPU parçacık miktar oranı (GPUParticles2D.AmountRatio).</summary>
    public static float Particles => Q switch { 0 => 0.3f, 1 => 0.6f, _ => 1f };
    /// <summary>Motor ışığı yalnız bu kadar gemide (en yakınlar).</summary>
    public static int EngineLights => Q switch { 0 => 0, 1 => 4, _ => 10 };

    /// <summary>HDR 2D: 1'in üstündeki renk bloom eşiğini geçer. Işıyan çekirdekler (alev, lazer, patlama) bununla çarpılır.</summary>
    public static Color Hot(Color c, float k) => Bloom ? new Color(c.R * k, c.G * k, c.B * k, c.A) : c;

    public static GfxDirector? Director;
}

/// <summary>
/// Sahne başına görsel yönetmen: WorldEnvironment (glow + renk ayarı), dinamik ışık havuzu, yıldız ışığı yönü ve ekran efekti katmanı.
/// Main kurar; dünya CanvasLayer 0 ve altında çizilir, arayüz katmanları (1+) glow'dan etkilenmez.
/// </summary>
public partial class GfxDirector : Node2D
{
    private WorldEnvironment _we = null!;
    private Environment _env = null!;
    public LightPool Lights { get; private set; } = null!;
    public PostFx Post { get; private set; } = null!;
    private int _appliedQ = -1;
    private bool _appliedBloom;

    public override void _Ready()
    {
        Gfx.Director = this;
        _env = new Environment
        {
            BackgroundMode = Environment.BGMode.Canvas,
            BackgroundCanvasMaxLayer = 0, // arayüz (katman 1+) glow almaz
            GlowEnabled = true,
            GlowNormalized = false,
            GlowIntensity = 0.75f,
            GlowStrength = 1.0f,
            GlowBloom = 0.0f,
            GlowBlendMode = Environment.GlowBlendModeEnum.Additive,
            GlowHdrThreshold = 1.0f,
            GlowHdrScale = 2.0f,
            GlowHdrLuminanceCap = 12f,
            AdjustmentEnabled = true,
            AdjustmentBrightness = 1f,
            AdjustmentContrast = 1.04f,
            AdjustmentSaturation = 1.06f,
        };
        _we = new WorldEnvironment { Environment = _env, Name = "Env" };
        AddChild(_we);
        GetViewport().UseHdr2D = !OS.GetCmdlineUserArgs().Contains("--no-hdr");
        Lights = new LightPool { Name = "Lights" };
        AddChild(Lights);
        Post = new PostFx { Name = "PostFx" };
        AddChild(Post);
        ApplyQuality();
    }

    public override void _ExitTree() { if (Gfx.Director == this) Gfx.Director = null; }

    private void ApplyQuality()
    {
        _appliedQ = Gfx.Q; _appliedBloom = Gfx.Bloom;
        _env.GlowEnabled = Gfx.Bloom;
        // seviyeler: yakın (1-2) keskin hale, orta (3-4) yumuşak taşma; yüksek kalitede geniş (5) hafifçe
        for (int i = 0; i < 7; i++) _env.SetGlowLevel(i, 0f);
        _env.SetGlowLevel(1, 0.6f);
        _env.SetGlowLevel(2, 0.8f);
        _env.SetGlowLevel(3, 0.7f);
        _env.SetGlowLevel(4, Gfx.Q >= 2 ? 0.45f : 0.3f);
        if (Gfx.Q >= 2) _env.SetGlowLevel(5, 0.25f);
    }

    /// <summary>Bölge tonu (madde 8): ortam rengine göre doygunluk/kontrast; Sayıcı bölgesi soğuk ve sert, Orun kuşağı yumuşak.</summary>
    public bool Grey;
    public void SetMood(string mood)
    {
        (float con, float sat) = mood switch
        {
            "machine" or "orgu" => (1.1f, 0.85f),
            "orun" => (1.0f, 1.15f),
            "kul" => (1.06f, 0.9f),
            "korsan" => (1.08f, 1.02f),
            _ => (1.04f, 1.06f),
        };
        // ihanet sahnesi (ana hikâye "c4_betrayal"): renk çekilir, kontrast düşer
        if (Grey) { sat = 0.1f; con = 0.96f; }
        _env.AdjustmentContrast = Mathf.Lerp(_env.AdjustmentContrast, con, 0.05f);
        _env.AdjustmentSaturation = Mathf.Lerp(_env.AdjustmentSaturation, sat, Grey ? 0.02f : 0.05f);
    }

    public override void _Process(double delta)
    {
        if (_appliedQ != Gfx.Q || _appliedBloom != Gfx.Bloom) ApplyQuality();
    }
}

/// <summary>
/// Havuzlu PointLight2D (madde 7): patlama, isabet, namlu ateşi ve motorlar çevreyi (normal map'li gemi ve parçaları) aydınlatır.
/// Istekler kısa ömürlü kayıtlardır; her kare en güçlü <see cref="Gfx.MaxLights"/> tanesi gerçek ışığa atanır, gerisi düşer.
/// </summary>
public partial class LightPool : Node2D
{
    private struct Req { public Vector2 Pos; public Color Col; public float Energy, Radius, Age, Life; public bool Steady; }
    private readonly List<Req> _reqs = new();
    private readonly List<PointLight2D> _nodes = new();
    private static Texture2D? _tex;
    public Rect2 Cull = new(-1e6f, -1e6f, 2e6f, 2e6f);

    private static Texture2D Tex => _tex ??= new GradientTexture2D
    {
        Gradient = new Gradient { Offsets = new[] { 0f, 0.15f, 0.5f, 1f }, Colors = new[] { new Color(1, 1, 1, 0.6f), new Color(1, 1, 1, 0.5f), new Color(1, 1, 1, 0.16f), new Color(1, 1, 1, 0) } },
        Width = 256, Height = 256, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new Vector2(0.5f, 0.5f), FillTo = new Vector2(1f, 0.5f),
    };

    /// <summary>Sönen ışık patlaması: ömür boyunca hızla yükselip yumuşakça söner.</summary>
    public void Flash(Vector2 pos, Color col, float energy, float radius, float life)
    {
        if (Gfx.MaxLights <= 0 || !Cull.HasPoint(pos)) return;
        if (_reqs.Count > 256) _reqs.RemoveAt(0);
        _reqs.Add(new Req { Pos = pos, Col = col, Energy = energy, Radius = radius, Life = life });
    }

    /// <summary>Tek kare süren sabit ışık (motor ağzı gibi); her kare yeniden istenir.</summary>
    public void Steady(Vector2 pos, Color col, float energy, float radius)
    {
        if (Gfx.MaxLights <= 0 || !Cull.HasPoint(pos)) return;
        _reqs.Add(new Req { Pos = pos, Col = col, Energy = energy, Radius = radius, Life = 0f, Steady = true });
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        int max = Gfx.MaxLights;
        while (_nodes.Count < max)
        {
            var l = new PointLight2D { Texture = Tex, Enabled = false, BlendMode = Light2D.BlendModeEnum.Add, ShadowEnabled = false };
            AddChild(l);
            _nodes.Add(l);
        }
        // en güçlü istekleri seç (enerji × kalan ömür × yarıçap)
        float Strength(Req r) => r.Steady ? r.Energy * r.Radius * 0.6f : r.Energy * r.Radius * Envelope(r);
        _reqs.Sort((a, b) => Strength(b).CompareTo(Strength(a)));
        int n = 0, shadows = 0;
        for (int i = 0; i < _reqs.Count && n < max; i++)
        {
            var r = _reqs[i];
            float k = r.Steady ? 1f : Envelope(r);
            if (k <= 0.01f) continue;
            var l = _nodes[n++];
            l.Enabled = true;
            l.Position = r.Pos;
            l.Color = r.Col;
            l.Energy = r.Energy * k * 0.55f;   // 14.12 kalite turu 2: ışık gemileri parlatsın, sahneye beyaz disk basmasın
            l.TextureScale = r.Radius / 128f;
            l.Height = r.Radius * 0.35f;
            // 14.12 kalite turu 2: yalnız en güçlü birkaç büyük ışık (patlama, atlama) gölge düşürür; gemiler ışığı keser
            bool sh = Gfx.Q >= 2 && !r.Steady && r.Radius >= 160f && shadows < 3;
            if (sh) shadows++;
            if (l.ShadowEnabled != sh) { l.ShadowEnabled = sh; l.ShadowFilter = Light2D.ShadowFilterEnum.Pcf5; l.ShadowFilterSmooth = 2.5f; l.ShadowColor = new Color(0, 0, 0, 0.55f); } // normal map'te yandan gelen ışık: alçak ışık kabartmayı öne çıkarır
        }
        for (int i = n; i < _nodes.Count; i++) _nodes[i].Enabled = false;
        // ömür ilerlet, bitenleri ve sabitleri at
        for (int i = _reqs.Count - 1; i >= 0; i--)
        {
            var r = _reqs[i];
            if (r.Steady) { _reqs.RemoveAt(i); continue; }
            r.Age += dt;
            if (r.Age >= r.Life) _reqs.RemoveAt(i); else _reqs[i] = r;
        }
    }

    private static float Envelope(Req r)
    {
        float u = r.Life > 0 ? r.Age / r.Life : 1f;
        if (u < 0.08f) return u / 0.08f;
        float d = 1f - (u - 0.08f) / 0.92f;
        return d * d;
    }
}

/// <summary>
/// Ekran efekti katmanı (madde 8): dünya çiziminin üstünde (ZIndex 15, savaş göstergeleri 20 onun üstünde), ekranı kaplayan tek dikdörtgen.
/// Ekran dokusunu okuyan shader: vignette, bölge tonu, hasar renk ayrışması, hız bulanıklığı, ısı dalgası halkaları.
/// </summary>
public partial class PostFx : Node2D
{
    private ShaderMaterial _mat = null!;
    private struct Wave { public Vector2 World; public float Age, Life, MaxR, Power; }
    private readonly List<Wave> _waves = new();
    private float _aberr, _radial;
    private Color _tint = new(1, 1, 1, 0), _tintTarget = new(1, 1, 1, 0);
    private Rect2 _rect;
    private readonly Vector4[] _buf = new Vector4[8];

    public override void _Ready()
    {
        ZIndex = 15;
        _mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/postfx.gdshader") };
        Material = _mat;
    }

    /// <summary>Isı dalgası (kalkan isabeti, patlama): dünya pikselinde merkez, en büyük yarıçap (dünya px), güç 0..1.</summary>
    public void Shock(Vector2 world, float maxRadius, float power, float life = 0.45f)
    {
        if (!Gfx.Distort) return;
        if (_waves.Count >= 8) _waves.RemoveAt(0);
        _waves.Add(new Wave { World = world, MaxR = maxRadius, Power = power, Life = life });
    }

    /// <summary>Hasar darbesi: kısa renk ayrışması (0..1).</summary>
    public void Hurt(float k) { if (Gfx.Distort) _aberr = Mathf.Max(_aberr, k); }
    /// <summary>Hız/atlama: ışınsal bulanıklık hedefi (her kare verilir, yumuşakça izlenir).</summary>
    public float Speed { get; set; }
    public void SetTint(Color c) => _tintTarget = c;

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        Visible = Gfx.PostFx;
        if (!Visible) return;
        var vp = GetViewport();
        var size = vp.GetVisibleRect().Size;
        var xf = vp.GetCanvasTransform();
        var inv = xf.AffineInverse();
        _rect = new Rect2(inv * Vector2.Zero, Vector2.Zero).Expand(inv * size).Expand(inv * new Vector2(size.X, 0)).Expand(inv * new Vector2(0, size.Y));
        float zoom = xf.X.Length();
        int n = 0;
        for (int i = _waves.Count - 1; i >= 0; i--)
        {
            var w = _waves[i];
            w.Age += dt;
            if (w.Age >= w.Life) { _waves.RemoveAt(i); continue; }
            _waves[i] = w;
            float u = w.Age / w.Life;
            var sp = xf * w.World;
            float r = w.MaxR * zoom * (0.15f + 0.85f * Mathf.Sqrt(u));
            _buf[n++] = new Vector4(sp.X, sp.Y, r, w.Power * (1f - u) * Mathf.Clamp(zoom * 1.5f, 0.3f, 1f));
            if (n >= 8) break;
        }
        for (int i = n; i < 8; i++) _buf[i] = Vector4.Zero;
        _aberr = Mathf.MoveToward(_aberr, 0f, dt * 2.5f);
        _radial = Mathf.Lerp(_radial, Gfx.Distort ? Mathf.Clamp(Speed, 0f, 1f) : 0f, 1f - Mathf.Exp(-dt * 6f));
        _tint = _tint.Lerp(_tintTarget, 1f - Mathf.Exp(-dt * 1.5f));
        _mat.SetShaderParameter("screen_px", size);
        _mat.SetShaderParameter("wave_count", n);
        _mat.SetShaderParameter("waves", _buf);
        _mat.SetShaderParameter("aberration", _aberr);
        _mat.SetShaderParameter("radial", _radial);
        _mat.SetShaderParameter("tint", _tint);
        _mat.SetShaderParameter("vignette", Gfx.Q >= 2 ? 0.38f : 0.3f);
        QueueRedraw();
    }

    public override void _Draw() => DrawRect(_rect.Grow(4f), Colors.White);
}
