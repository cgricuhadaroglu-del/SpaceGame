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
    public enum Kind { Fire, Sparks, Smoke, Debris, Embers, Flash }

    private sealed class Pool
    {
        public readonly List<GpuParticles2D> Items = new();
        public int Next;
    }

    private readonly Dictionary<Kind, Pool> _pools = new();
    public static GpuFx? Instance;
    public Rect2 Cull = new(-1e6f, -1e6f, 2e6f, 2e6f);

    private static Texture2D? _chunk, _streak;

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
            case Kind.Fire: // ateş topu: beyaz-sıcak çekirdek → turuncu → koyu kırmızı → is
                p.Amount = 40; p.Lifetime = 0.9f; p.Texture = Glow.Soft; p.Material = add; p.Randomness = 0.4f;
                m.InitialVelocityMin = 10; m.InitialVelocityMax = 90; m.DampingMin = 60; m.DampingMax = 110;
                m.ScaleMin = 0.25f; m.ScaleMax = 0.55f;
                m.ScaleCurve = Curve((0f, 0.5f), (0.25f, 1f), (1f, 1.3f));
                m.ColorRamp = new GradientTexture1D { Gradient = Ramp((0f, new Color(2.2f, 2.0f, 1.6f, 1f)), (0.18f, new Color(2f, 1.1f, 0.35f, 1f)), (0.5f, new Color(1f, 0.35f, 0.08f, 0.8f)), (0.8f, new Color(0.35f, 0.08f, 0.03f, 0.4f)), (1f, new Color(0.1f, 0.03f, 0.02f, 0f))) };
                m.EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Sphere; m.EmissionSphereRadius = 6f;
                m.AngleMin = 0; m.AngleMax = 360;
                break;
            case Kind.Sparks: // kıvılcım: hızlı, hıza hizalı ince çizgi, sönerek yavaşlar
                p.Amount = 48; p.Lifetime = 0.6f; p.Texture = Streak; p.Material = add; p.Randomness = 0.5f;
                m.ParticleFlagAlignY = true; // çizgi hız yönüne hizalanır
                m.InitialVelocityMin = 120; m.InitialVelocityMax = 420; m.DampingMin = 180; m.DampingMax = 320;
                m.ScaleMin = 0.35f; m.ScaleMax = 0.8f;
                m.ScaleCurve = Curve((0f, 1f), (1f, 0.2f));
                m.ColorRamp = new GradientTexture1D { Gradient = Ramp((0f, new Color(2.5f, 2.2f, 1.6f, 1f)), (0.4f, new Color(2f, 1f, 0.3f, 1f)), (1f, new Color(1f, 0.3f, 0.05f, 0f))) };
                break;
            case Kind.Embers: // kor: yavaş süzülen, sönen sıcak noktalar
                p.Amount = 24; p.Lifetime = 2.2f; p.Texture = Glow.Hot; p.Material = add; p.Randomness = 0.6f;
                m.InitialVelocityMin = 10; m.InitialVelocityMax = 70; m.DampingMin = 10; m.DampingMax = 30;
                m.ScaleMin = 0.03f; m.ScaleMax = 0.07f;
                m.ColorRamp = new GradientTexture1D { Gradient = Ramp((0f, new Color(2f, 1.3f, 0.5f, 1f)), (0.6f, new Color(1.2f, 0.4f, 0.1f, 0.8f)), (1f, new Color(0.4f, 0.1f, 0.05f, 0f))) };
                m.TurbulenceEnabled = Gfx.Q >= 2; m.TurbulenceNoiseStrength = 2f; m.TurbulenceNoiseScale = 4f; m.TurbulenceInfluenceMin = 0.05f; m.TurbulenceInfluenceMax = 0.15f;
                break;
            case Kind.Smoke: // duman: yavaş genişleyen koyu bulut, ışıkla aydınlanır (normal karışım)
                p.Amount = 16; p.Lifetime = 2.6f; p.Texture = Glow.Soft; p.Randomness = 0.5f;
                p.Material = new CanvasItemMaterial { LightMode = CanvasItemMaterial.LightModeEnum.Normal };
                m.InitialVelocityMin = 6; m.InitialVelocityMax = 40; m.DampingMin = 8; m.DampingMax = 20;
                m.ScaleMin = 0.35f; m.ScaleMax = 0.7f;
                m.ScaleCurve = Curve((0f, 0.4f), (1f, 1.6f));
                m.ColorRamp = new GradientTexture1D { Gradient = Ramp((0f, new Color(0.3f, 0.26f, 0.24f, 0f)), (0.12f, new Color(0.24f, 0.21f, 0.2f, 0.55f)), (1f, new Color(0.1f, 0.1f, 0.11f, 0f))) };
                m.AngleMin = 0; m.AngleMax = 360; m.AngularVelocityMin = -20; m.AngularVelocityMax = 20;
                m.EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Sphere; m.EmissionSphereRadius = 10f;
                m.TurbulenceEnabled = Gfx.Q >= 2; m.TurbulenceNoiseStrength = 1.5f; m.TurbulenceNoiseScale = 3f; m.TurbulenceInfluenceMin = 0.02f; m.TurbulenceInfluenceMax = 0.08f;
                break;
            case Kind.Debris: // enkaz: dönerek savrulan levha parçaları, ışıktan etkilenir
                p.Amount = 14; p.Lifetime = 3.2f; p.Texture = Chunk; p.Randomness = 0.5f;
                m.InitialVelocityMin = 30; m.InitialVelocityMax = 160; m.DampingMin = 6; m.DampingMax = 18;
                m.ScaleMin = 0.4f; m.ScaleMax = 1.1f;
                m.AngleMin = 0; m.AngleMax = 360; m.AngularVelocityMin = -260; m.AngularVelocityMax = 260;
                m.ColorRamp = new GradientTexture1D { Gradient = Ramp((0f, new Color(1.6f, 0.9f, 0.5f, 1f)), (0.12f, new Color(0.9f, 0.85f, 0.8f, 1f)), (0.8f, new Color(0.7f, 0.68f, 0.66f, 1f)), (1f, new Color(0.7f, 0.68f, 0.66f, 0f))) };
                break;
            case Kind.Flash: // ilk anın parlaması: tek büyük disk
                p.Amount = 2; p.Lifetime = 0.25f; p.Texture = Glow.Hot; p.Material = add;
                m.InitialVelocityMin = 0; m.InitialVelocityMax = 0; m.Spread = 0;
                m.ScaleMin = 1.2f; m.ScaleMax = 1.4f;
                m.ScaleCurve = Curve((0f, 0.6f), (0.3f, 1f), (1f, 1.2f));
                m.ColorRamp = new GradientTexture1D { Gradient = Ramp((0f, new Color(3f, 2.8f, 2.4f, 1f)), (1f, new Color(2f, 1f, 0.4f, 0f))) };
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

    /// <summary>Hazır bileşik efektler (CombatFx olaylarından çağrılır).</summary>
    public void Explosion(Vector2 pos, float radiusPx, int sizeClass)
    {
        float s = Mathf.Clamp(radiusPx / 30f, 0.8f, 9f);
        Burst(Kind.Flash, pos, s * 0.9f);
        Burst(Kind.Fire, pos, s);
        if (sizeClass >= 2) Burst(Kind.Fire, pos + new Vector2(radiusPx * 0.3f, -radiusPx * 0.2f), s * 0.7f);
        Burst(Kind.Sparks, pos, Mathf.Sqrt(s) * 1.2f);
        Burst(Kind.Debris, pos, Mathf.Sqrt(s));
        Burst(Kind.Embers, pos, Mathf.Sqrt(s) * 1.4f);
        Burst(Kind.Smoke, pos, s * 0.9f);
    }

    public void PartBlast(Vector2 pos)
    {
        Burst(Kind.Fire, pos, 0.9f);
        Burst(Kind.Sparks, pos, 1f);
        Burst(Kind.Debris, pos, 0.8f);
        Burst(Kind.Smoke, pos, 0.8f);
    }

    public void Impact(Vector2 pos, Vector2 normal, Color col, bool heavy)
    {
        Burst(Kind.Sparks, pos, heavy ? 0.9f : 0.5f, col.Lerp(Colors.White, 0.3f), normal, 70f);
        if (heavy) { Burst(Kind.Fire, pos, 0.45f); Burst(Kind.Smoke, pos, 0.4f); }
    }
}
