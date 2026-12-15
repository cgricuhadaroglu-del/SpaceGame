using System.Collections.Generic;
using Godot;

namespace Uzay.Game;

/// <summary>
/// Duman (v0.64; kullanıcı 15.12: "duman efekti gerçekten güzel değil, gerçek bir duman gibi olması lazım; ama kullanıcı
/// dumana boğulmasın"). Oyundaki BÜTÜN duman buradan geçer: namlu dumanı, mekanizma buharı, hasar dumanı, patlama dumanı,
/// füze izi. Eski hâlinde beş ayrı yerde düz disk/çember çiziliyordu (CombatFx topakları, ShipFx çemberi, ShipView namlu
/// diskleri, GpuFx kahverengi bulut); hepsi kaldırıldı.
///  - Görünüm: dokulu topak (8 çeşit, karnabahar gibi kümeli), yıldıza göre açık/koyu yüz, kenarından aşınarak dağılır
///    (shaders/smoke.gdshader). Topak önce hızla çıkar, sürtünmeyle durur, sonra yavaşça genişleyip incelir.
///  - Karakter: namlu = açık gri, ince, kısa ömürlü, namlu yönünde püskürür; buhar = beyazımsı, yana; hasar = koyu isli,
///    gemiden sürekli tüten ince sütun; patlama = önce alttan kor rengi, sonra koyu gri, iri ve uzun ömürlü; iz = soluk ince.
///  - SINIR (boğmasın): toplam topak sayısı kaliteye göre tavanlı; namlu/iz dumanı tavanın %60'ında, hasar %80'inde kesilir;
///    aynı yere üst üste yığılmaz (yerel yoğunluk sınırı); kare başına üretim sınırı; uzak zumda (0,6 altı) namlu/iz/buhar yok,
///    0,3 altında yalnız patlama; düşük kalitede namlu dumanı yok. Tepe saydamlığı düşük (en çok 0,5): altındaki gemi okunur.
/// </summary>
public partial class SmokeFx : Node2D
{
    public enum Kind { Muzzle, Vent, Damage, Blast, Trail }

    private struct P
    {
        public Vector2 Pos, Vel, Drift;
        public float Age, Life, Size, Grow, Drag, Rot, Spin, Alpha;
        public Color C0, C1;
        public byte Var;
        public Kind Kind;
    }

    public static SmokeFx? Instance;
    public Rect2 Cull = new(-1e6f, -1e6f, 2e6f, 2e6f);
    public float Zoom = 1f;
    /// <summary>Ekranda ışığa (yıldıza) doğru birim yön.</summary>
    public Vector2 LightDir = new(-0.6f, -0.8f);
    public int Count => _ps.Count;

    private readonly List<P> _ps = new();
    private readonly RandomNumberGenerator _rng = new() { Seed = 90210 };
    private ShaderMaterial _mat = null!;
    private static Texture2D? _atlas;
    private int _frameEmits;
    private const float U = Units.PixelsPerUnit;

    private static int Cap => Gfx.Q switch { 0 => 50, 1 => 100, _ => 160 };

    public override void _Ready()
    {
        Instance = this;
        ZIndex = 9; // gemilerin üstü, ateş ve kıvılcımın (10-11) altı
        _mat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/smoke.gdshader") };
        Material = _mat;
        TextureFilter = TextureFilterEnum.Linear;
    }

    public override void _ExitTree() { if (Instance == this) Instance = null; }

    /// <summary>8 topak çeşidi, 4×2 atlas, hücre 128 px. Yalnız alfa (yoğunluk) kullanılır.</summary>
    private static Texture2D Atlas
    {
        get
        {
            if (_atlas is not null) return _atlas;
            const int S = 128;
            var img = Image.CreateEmpty(S * 4, S * 2, false, Image.Format.Rgba8);
            static float H(int x, int y, int s) { uint h = (uint)(x * 374761393 + y * 668265263 + s * 2147483647); h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xffff) / 65535f; }
            static float N(float x, float y, int s)
            {
                int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y); float fx = x - xi, fy = y - yi;
                fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
                return Mathf.Lerp(Mathf.Lerp(H(xi, yi, s), H(xi + 1, yi, s), fx), Mathf.Lerp(H(xi, yi + 1, s), H(xi + 1, yi + 1, s), fx), fy);
            }
            static float Fbm(float x, float y, int s) => 0.5f * N(x, y, s) + 0.27f * N(x * 2.1f + 7, y * 2.1f + 3, s) + 0.15f * N(x * 4.3f + 1, y * 4.3f + 9, s) + 0.08f * N(x * 8.7f, y * 8.7f, s);
            for (int v = 0; v < 8; v++)
            {
                // kümeli gövde: 6-8 yumuşak top; biri ortada iri, ötekiler çevresinde
                var rng = new RandomNumberGenerator { Seed = (ulong)(1337 + v * 77) };
                int nb = 6 + v % 3;
                var bc = new Vector2[nb]; var br = new float[nb];
                for (int k = 0; k < nb; k++)
                {
                    float ang = rng.RandfRange(0, Mathf.Tau), rad = k == 0 ? 0f : rng.RandfRange(0.18f, 0.46f);
                    bc[k] = Vector2.FromAngle(ang) * rad;
                    br[k] = k == 0 ? rng.RandfRange(0.42f, 0.5f) : rng.RandfRange(0.2f, 0.34f);
                }
                int ox = (v % 4) * S, oy = (v / 4) * S;
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                    {
                        float u = (x + 0.5f) / S * 2 - 1, w = (y + 0.5f) / S * 2 - 1;
                        // alan bükme: kenarlar kıvrımlı
                        float wx = u + 0.16f * (Fbm(u * 2.2f + 11, w * 2.2f + 5, v) - 0.5f), wy = w + 0.16f * (Fbm(u * 2.2f + 3, w * 2.2f + 17, v) - 0.5f);
                        float body = 0f;
                        for (int k = 0; k < nb; k++)
                        {
                            float q = new Vector2(wx - bc[k].X, wy - bc[k].Y).Length() / br[k];
                            body += Mathf.Exp(-q * q * 1.9f);   // yumuşak toplar: kenar keskin değil, pus gibi erir
                        }
                        body = Mathf.SmoothStep(0.22f, 1.15f, body);
                        float n = Fbm(u * 3.1f + 20, w * 3.1f + 40, v + 50);
                        float d = body * (0.42f + 0.85f * n);
                        d *= Mathf.SmoothStep(0.98f, 0.8f, Mathf.Sqrt(u * u + w * w));    // hücre kenarında kesin sıfır
                        img.SetPixel(ox + x, oy + y, new Color(1, 1, 1, Mathf.Clamp(d, 0f, 1f)));
                    }
            }
            return _atlas = ImageTexture.CreateFromImage(img);
        }
    }

    // ------------------------------------------------------------------ üretim

    private bool Allow(Kind k, Vector2 pos, float size)
    {
        if (!Cull.HasPoint(pos)) return false;
        bool minor = k is Kind.Muzzle or Kind.Vent or Kind.Trail;
        if (minor && (Zoom < 0.6f || Gfx.Q == 0 || Settings.VfxScale < 0.5f)) return false;
        if (k == Kind.Damage && Zoom < 0.3f) return false;
        if (_frameEmits >= 24) return false;
        int cap = Cap, n = _ps.Count;
        if (minor && n > cap * 0.6f) return false;
        if (k == Kind.Damage && n > cap * 0.8f) return false;
        // yerel yoğunluk: aynı yerde üst üste bulut birikmesin
        float r2 = Mathf.Pow(Mathf.Max(size * 2.2f, 10f), 2f);
        int near = 0, limit = k == Kind.Blast ? 7 : minor ? 3 : 4;
        for (int i = 0; i < n; i++)
            if (_ps[i].Pos.DistanceSquaredTo(pos) < r2 && _ps[i].Age < _ps[i].Life * 0.6f && ++near >= limit) return false;
        if (n >= cap)
        {
            if (k != Kind.Blast) return false;
            // patlama her zaman yer bulur: ömrünün sonuna en yakın topağın yerine geçer
            int oldest = 0; float best = -1f;
            for (int i = 0; i < n; i++) { float t = _ps[i].Age / _ps[i].Life; if (t > best) { best = t; oldest = i; } }
            _ps.RemoveAt(oldest);
        }
        _frameEmits++;
        return true;
    }

    private void Add(Kind k, Vector2 pos, Vector2 vel, float size, float grow, float life, float drag, float alpha, Color c0, Color c1)
    {
        _ps.Add(new P
        {
            Kind = k, Pos = pos, Vel = vel, Size = size, Grow = grow, Life = life, Drag = drag, Alpha = alpha, C0 = c0, C1 = c1,
            Var = (byte)_rng.RandiRange(0, 7), Rot = _rng.RandfRange(0, Mathf.Tau), Spin = _rng.RandfRange(-0.35f, 0.35f),
            // durduktan sonra da yavaşça süzülür (boyuyla orantılı): bulut donup kalmasın
            Drift = Vector2.FromAngle(_rng.RandfRange(0, Mathf.Tau)) * (_rng.RandfRange(1.5f, 4f) + size * _rng.RandfRange(0.08f, 0.2f)),
        });
    }

    private Vector2 Jit(float r) => Vector2.FromAngle(_rng.RandfRange(0, Mathf.Tau)) * _rng.RandfRange(0, r);

    /// <summary>Namlu dumanı (kinetik): namlu yönünde püsküren, hemen yavaşlayan açık gri ince topaklar. weight 0 küçük top … 1 ağır top.</summary>
    public static void Muzzle(Vector2 pos, Vector2 dir, Vector2 shipVel, float weight)
    {
        if (Instance is not { } s) return;
        float size = U * Mathf.Lerp(0.2f, 0.44f, weight);
        int n = weight > 0.6f ? 4 : 3;
        var side = dir.Orthogonal();
        for (int i = 0; i < n; i++)
        {
            if (!s.Allow(Kind.Muzzle, pos, size)) return;
            float sp = Mathf.Lerp(80f, 200f, weight) * (0.3f + 0.7f * i / Mathf.Max(1, n - 1)) * s._rng.RandfRange(0.8f, 1.15f);
            s.Add(Kind.Muzzle, pos + dir * size * 0.4f + s.Jit(size * 0.25f), shipVel * 0.35f + dir * sp + side * s._rng.RandfRange(-14f, 14f),
                size * s._rng.RandfRange(0.8f, 1.1f), 2.6f, Mathf.Lerp(0.6f, 1.1f, weight) * s._rng.RandfRange(0.85f, 1.2f), 4.2f,
                Mathf.Lerp(0.22f, 0.34f, weight), new Color(0.86f, 0.82f, 0.74f), new Color(0.58f, 0.58f, 0.6f));
        }
    }

    /// <summary>Mekanizma buharı / geri püskürme: tek yöne kısa beyazımsı püskürme.</summary>
    public static void Vent(Vector2 pos, Vector2 dir, Vector2 shipVel, float size, Color? tint = null)
    {
        if (Instance is not { } s || !s.Allow(Kind.Vent, pos, size)) return;
        var c = tint ?? new Color(0.88f, 0.89f, 0.9f);
        s.Add(Kind.Vent, pos + s.Jit(size * 0.2f), shipVel * 0.6f + dir * s._rng.RandfRange(35f, 60f), size, 2.2f, s._rng.RandfRange(0.45f, 0.7f), 5f, 0.3f, c, c.Darkened(0.25f));
    }

    /// <summary>Hasar dumanı: yaralı gemiden tüten koyu isli ince sütun. Gemi hızının bir kısmını taşır, geride iz bırakır.</summary>
    public static void Damage(Vector2 pos, Vector2 shipVel, float size, bool hot = false)
    {
        if (Instance is not { } s || !s.Allow(Kind.Damage, pos, size)) return;
        s.Add(Kind.Damage, pos + s.Jit(size * 0.3f), shipVel * 0.45f + s.Jit(9f), size * s._rng.RandfRange(0.75f, 1.1f), 2.6f, s._rng.RandfRange(1.9f, 2.9f), 1.1f,
            0.46f, hot ? new Color(0.45f, 0.25f, 0.14f) : new Color(0.17f, 0.17f, 0.18f), new Color(0.44f, 0.44f, 0.46f));
    }

    /// <summary>Patlama dumanı: ateşin içinden doğar (alttan kor rengi), koyulaşır, iri kümeler hâlinde yavaşça açılır. radius px.</summary>
    public static void Blast(Vector2 pos, float radius, Vector2? push = null)
    {
        if (Instance is not { } s) return;
        float zf = s.Zoom < 0.3f ? 0.5f : 1f;
        int n = Mathf.Clamp(Mathf.RoundToInt((2.5f + radius / 22f) * zf * Mathf.Lerp(0.6f, 1f, Settings.VfxScale)), 1, 9);
        for (int i = 0; i < n; i++)
        {
            float size = Mathf.Clamp(radius * s._rng.RandfRange(0.34f, 0.6f), 5f, 120f);
            var off = s.Jit(radius * 0.45f);
            if (!s.Allow(Kind.Blast, pos + off, size)) continue;
            var v = (off.LengthSquared() > 0.01f ? off.Normalized() : Vector2.Right) * s._rng.RandfRange(0.5f, 1.5f) * radius + (push ?? Vector2.Zero);
            float life = Mathf.Clamp(1.5f + radius / 34f, 1.5f, 4.6f) * s._rng.RandfRange(0.75f, 1.15f);
            s.Add(Kind.Blast, pos + off, v, size, 2.3f, life, 3.2f, 0.5f, new Color(0.62f, 0.34f, 0.15f), new Color(0.5f, 0.49f, 0.5f));
        }
    }

    /// <summary>Füze izi / motor isi: soluk, ince, kısa ömürlü.</summary>
    public static void Trail(Vector2 pos, Vector2 vel, float size, bool soot = false)
    {
        if (Instance is not { } s || !s.Allow(Kind.Trail, pos, size)) return;
        var c = soot ? new Color(0.2f, 0.19f, 0.18f) : new Color(0.72f, 0.72f, 0.74f);
        s.Add(Kind.Trail, pos, vel + s.Jit(5f), size, 2.4f, s._rng.RandfRange(0.7f, 1.1f), 2f, soot ? 0.3f : 0.22f, c, c);
    }

    // ------------------------------------------------------------------ adım ve çizim

    public void Step(float dt)
    {
        _frameEmits = 0;
        if (dt > 0f)
            for (int i = _ps.Count - 1; i >= 0; i--)
            {
                var p = _ps[i];
                p.Age += dt;
                if (p.Age >= p.Life) { _ps.RemoveAt(i); continue; }
                p.Vel *= Mathf.Exp(-p.Drag * dt);
                p.Pos += (p.Vel + p.Drift) * dt;
                p.Rot += p.Spin * dt;
                _ps[i] = p;
            }
        _mat.SetShaderParameter("light_dir", LightDir);
        QueueRedraw();
    }

    private readonly Vector2[] _pts = new Vector2[4], _uvs = new Vector2[4];
    private readonly Color[] _cols = new Color[4];

    public override void _Draw()
    {
        if (_ps.Count == 0) return;
        var tex = Atlas;
        foreach (var p in _ps)
        {
            float t = p.Age / p.Life;
            // boy: ilk anda hızla kabarır, sonra yavaş genişler
            float r = p.Size * (1f + (p.Grow - 1f) * (1f - Mathf.Pow(1f - t, 2.2f)));
            if (!Cull.Grow(r).HasPoint(p.Pos)) continue;
            // renk: C0 → (patlamada önce koyu is) → C1
            Color c;
            if (p.Kind == Kind.Blast) { var dark = new Color(0.21f, 0.2f, 0.2f); c = t < 0.16f ? p.C0.Lerp(dark, t / 0.16f) : dark.Lerp(p.C1, (t - 0.16f) / 0.84f); }
            else c = p.C0.Lerp(p.C1, t);
            c.A = p.Alpha;
            float rq = Mathf.PosMod(p.Rot, Mathf.Tau) / Mathf.Tau * 32f;
            int a = p.Var + 8 * (Mathf.FloorToInt(rq) & 31);
            float u0 = 2f * a, v0 = 2f * Mathf.FloorToInt(Mathf.Clamp(t, 0f, 1f) * 127f);
            var ex = Vector2.FromAngle(p.Rot) * r; var ey = new Vector2(-ex.Y, ex.X);   // geometri sürekli döner, ışık 32 adımda
            _pts[0] = p.Pos - ex - ey; _pts[1] = p.Pos + ex - ey; _pts[2] = p.Pos + ex + ey; _pts[3] = p.Pos - ex + ey;
            _uvs[0] = new Vector2(u0, v0); _uvs[1] = new Vector2(u0 + 0.9999f, v0); _uvs[2] = new Vector2(u0 + 0.9999f, v0 + 0.9999f); _uvs[3] = new Vector2(u0, v0 + 0.9999f);
            _cols[0] = _cols[1] = _cols[2] = _cols[3] = c;
            DrawPrimitive(_pts, _cols, _uvs, tex);
        }
    }
}
