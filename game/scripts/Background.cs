using System.Linq;
using Godot;

namespace Uzay.Game;

/// <summary>
/// Paralaks arka plan (karar 421 yer tutucusu): 3 yıldız katmanı (gezegenler artık sistemin kendisinde çiziliyor).
/// Ekran uzayında çizilir (CanvasLayer içinde); kamera konumuna göre kaydırılır.
/// </summary>
public partial class Background : Node2D
{
    private const float Tile = 2048f;

    private struct Star { public Vector2 Pos; public float Size, Phase; public Color Color; }
    private struct Layer { public float Factor; public Star[] Stars; }
    private struct Cloud { public Vector2 Pos; public float Radius; public Color Color; }

    private Layer[] _layers = System.Array.Empty<Layer>();
    private Cloud[] _clouds = System.Array.Empty<Cloud>();
    private Cloud[] _dust = System.Array.Empty<Cloud>();
    private int _seed = -1;
    private Color _palA, _palB, _palC;
    private Vector2 _bandN = Vector2.Down;
    private float _bandPos, _density = 0.5f;
    private bool ShaderSky => Gfx.Q >= 1 && Settings.VfxScale > 0.3f;
    private struct Smudge { public Vector2 Pos; public float Size, Rot, Flat; public Color Core, Arm; public bool Cluster; }
    private Smudge[] _smudges = System.Array.Empty<Smudge>();
    private float _nebSeed;
    private ShaderMaterial? _nebMat;
    private sealed partial class NebulaLayer : Node2D
    {
        public Vector2 Size;
        public override void _Draw() => DrawRect(new Rect2(Vector2.Zero, Size), Colors.White);
    }
    private NebulaLayer? _neb;

    /// <summary>
    /// 14.12 görsel tur (madde 9/11): akan bulutsu shader'ı (alan bükmeli fbm, paralaks). Eski yumuşak disk bulutlarının yerine;
    /// Düşük kalitede eski diskler kalır.
    /// </summary>
    private void UpdateNebula(Vector2 screen)
    {
        bool on = Gfx.Q >= 1;
        if (_neb is null && on)
        {
            _nebMat = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/deep_space.gdshader") };
            _neb = new NebulaLayer { Material = _nebMat, ShowBehindParent = true, Name = "Nebula" };
            AddChild(_neb);
        }
        if (_neb is null || _nebMat is null) return;
        _neb.Visible = on;
        if (!on) return;
        if (_neb.Size != screen) { _neb.Size = screen; _neb.QueueRedraw(); }
        _nebMat.SetShaderParameter("screen_px", screen);
        _nebMat.SetShaderParameter("cam", CameraPosition);
        _nebMat.SetShaderParameter("col_a", _palA);
        _nebMat.SetShaderParameter("col_b", _palB);
        _nebMat.SetShaderParameter("col_c", _palC);
        _nebMat.SetShaderParameter("star_tint", StarTint.Lerp(Colors.White, 0.85f));
        _nebMat.SetShaderParameter("seed", _nebSeed);
        _nebMat.SetShaderParameter("octaves", Gfx.Q >= 2 ? 5 : 3);
        _nebMat.SetShaderParameter("density", _mood is "machine" ? 0.38f : _density);
        _nebMat.SetShaderParameter("brightness", _mood is "machine" ? 0.5f : 0.85f);
        _nebMat.SetShaderParameter("band_n", _bandN);
        _nebMat.SetShaderParameter("band_pos", _bandPos);
        _nebMat.SetShaderParameter("band_gain", _mood is "machine" ? 0.35f : 1f);
    }

    public Vector2 CameraPosition { get; set; }
    public float CameraZoom { get; set; } = 1f;

    /// <summary>Yıldız rengi tonu: sistemin yıldızından gelir.</summary>
    [Export] public Color StarTint = new(1f, 0.92f, 0.8f);

    /// <summary>Sistem tohumu: her sistemin kendi bulutsu deseni ve rengi olur (sanat turu v0.44).</summary>
    public int SystemSeed { get => _seed; set { if (value != _seed) { _seed = value; Build(); } } }

    /// <summary>Bölge havası (v0.44): "" olağan, "mavi", "kehribar", "korsan", "orun" (kristal zerreler), "kul" (kor kıvılcımları),
    /// "machine" (Sayıcılar: renksiz gök, kırmızı tarama çizgisi, sayım noktaları). Palet ve ortam katmanını değiştirir.</summary>
    public string Mood { get => _mood; set { if (value != _mood) { _mood = value; Build(); } } }
    private string _mood = "";
    private struct Mote { public Vector2 Pos; public float Size, Phase; }
    private Mote[] _motes = System.Array.Empty<Mote>();
    private static (Color A, Color B)? MoodPalette(string mood) => mood switch
    {
        "mavi" => (new Color(0.15f, 0.3f, 0.6f), new Color(0.2f, 0.45f, 0.65f)),
        "kehribar" => (new Color(0.6f, 0.36f, 0.12f), new Color(0.5f, 0.22f, 0.12f)),
        "korsan" => (new Color(0.5f, 0.14f, 0.1f), new Color(0.3f, 0.1f, 0.12f)),
        "orun" => (new Color(0.08f, 0.5f, 0.46f), new Color(0.4f, 0.22f, 0.65f)),
        "kul" => (new Color(0.3f, 0.26f, 0.28f), new Color(0.45f, 0.2f, 0.3f)),
        "machine" => (new Color(0.3f, 0.3f, 0.32f), new Color(0.42f, 0.42f, 0.45f)),
        _ => null,
    };

    // yıldız tayfı: mavi-beyaz, beyaz, sarı, turuncu, kırmızı
    private static readonly Color[] Spectrum =
    {
        new(0.7f, 0.8f, 1f), new(0.92f, 0.95f, 1f), new(1f, 0.97f, 0.85f), new(1f, 0.85f, 0.6f), new(1f, 0.65f, 0.5f),
    };
    // bulutsu paletleri (ikişer renk): mor-mavi, camgöbeği-yeşil, kehribar-kızıl, pembe-mor, soğuk mavi
    private static readonly (Color A, Color B)[] Palettes =
    {
        (new(0.35f, 0.2f, 0.6f), new(0.15f, 0.3f, 0.65f)), (new(0.1f, 0.45f, 0.5f), new(0.15f, 0.5f, 0.3f)),
        (new(0.6f, 0.32f, 0.12f), new(0.55f, 0.15f, 0.15f)), (new(0.6f, 0.2f, 0.45f), new(0.3f, 0.15f, 0.55f)),
        (new(0.15f, 0.3f, 0.6f), new(0.2f, 0.45f, 0.65f)),
    };

    // bulutsunun sıcak/karşıt vurgu rengi (düğümler ve lif kenarları), paletle aynı sırada
    private static readonly Color[] Accents =
    {
        new(1f, 0.55f, 0.5f), new(1f, 0.85f, 0.5f), new(1f, 0.9f, 0.6f), new(0.5f, 0.9f, 1f), new(1f, 0.6f, 0.8f),
    };

    /// <summary>Yıldız tayfı ağırlıklı: çoğu soluk turuncu/kırmızı cüce, azı beyaz, pek azı parlak mavi dev (v0.69).</summary>
    private static (Color Col, float Boost) PickStar(RandomNumberGenerator rng)
    {
        float u = rng.Randf();
        if (u < 0.08f) return (Spectrum[0], 1.5f);
        if (u < 0.3f) return (Spectrum[1], 1.15f);
        if (u < 0.55f) return (Spectrum[2], 1f);
        if (u < 0.8f) return (Spectrum[3], 0.85f);
        return (Spectrum[4], 0.7f);
    }

    public override void _Ready()
    {
        Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add, LightMode = CanvasItemMaterial.LightModeEnum.Unshaded };
        RenderingServer.SetDefaultClearColor(new Color(0.02f, 0.024f, 0.045f));
        if (_seed < 0) SystemSeed = 0;
    }

    private void Build()
    {
        var rng = new RandomNumberGenerator { Seed = (ulong)(12345 + _seed * 7919) };
        _layers = new[] { MakeLayer(rng, 0.02f, 420, 0.7f, 1.3f, 0.55f), MakeLayer(rng, 0.07f, 200, 1.0f, 2.0f, 0.8f), MakeLayer(rng, 0.18f, 70, 1.6f, 3.2f, 1f) };
        int pi = (int)(rng.Randi() % (uint)Palettes.Length);
        var pal = Palettes[pi];
        _palC = Accents[pi];
        if (MoodPalette(_mood) is { } mp)
        {
            pal = mp;
            _palC = _mood switch { "mavi" => new Color(0.7f, 0.9f, 1f), "kehribar" => new Color(1f, 0.85f, 0.55f), "korsan" => new Color(1f, 0.5f, 0.3f), "orun" => new Color(0.7f, 1f, 0.85f), "kul" => new Color(1f, 0.5f, 0.35f), _ => new Color(0.8f, 0.8f, 0.85f) };
        }
        _palA = pal.A; _palB = pal.B; _nebSeed = rng.Randf() * 50f;
        _motes = new Mote[_mood is "orun" or "kul" or "machine" ? 46 : 22];
        for (int i = 0; i < _motes.Length; i++) _motes[i] = new Mote { Pos = new Vector2(rng.RandfRange(0, Tile), rng.RandfRange(0, Tile)), Size = rng.RandfRange(1.2f, 3.2f), Phase = rng.RandfRange(0, Mathf.Tau) };
        // bulutsu: 3-4 çekirdek etrafında kümelenen yumuşak bulutlar (çok düşük alfa, üst üste binince derinleşir)
        var clouds = new System.Collections.Generic.List<Cloud>();
        int cores = 3 + (int)(rng.Randi() % 2);
        for (int c = 0; c < cores; c++)
        {
            var core = new Vector2(rng.RandfRange(0, Tile), rng.RandfRange(0, Tile));
            var col = pal.A.Lerp(pal.B, rng.Randf());
            float dir = rng.RandfRange(0, Mathf.Tau);
            for (int k = 0; k < 14; k++)
            {
                var off = Vector2.FromAngle(dir + rng.RandfRange(-0.5f, 0.5f)) * rng.RandfRange(-420f, 420f) + new Vector2(rng.RandfRange(-140, 140), rng.RandfRange(-140, 140));
                clouds.Add(new Cloud { Pos = core + off, Radius = rng.RandfRange(160f, 420f), Color = new Color(col.Lerp(pal.B, rng.Randf() * 0.5f), rng.RandfRange(0.07f, 0.15f)) });
            }
            // sanat turu 6: bulutsunun içinde parlak düğümler (değer aralığı genişlesin, düz sis gibi durmasın)
            for (int k = 0; k < 6; k++)
            {
                var off = Vector2.FromAngle(dir + rng.RandfRange(-0.4f, 0.4f)) * rng.RandfRange(-300f, 300f) + new Vector2(rng.RandfRange(-90, 90), rng.RandfRange(-90, 90));
                clouds.Add(new Cloud { Pos = core + off, Radius = rng.RandfRange(50f, 130f), Color = new Color(col.Lerp(Colors.White, 0.35f), rng.RandfRange(0.1f, 0.2f)) });
            }
        }
        _clouds = clouds.ToArray();
        // samanyolu tozu: çapraz bir şerit boyunca soluk ışık
        var dust = new System.Collections.Generic.List<Cloud>();
        float slope = rng.RandfRange(-0.5f, 0.5f), y0 = rng.RandfRange(0.3f, 0.7f) * Tile;
        for (int k = 0; k < 26; k++)
        {
            float x = k / 26f * Tile;
            dust.Add(new Cloud { Pos = new Vector2(x, y0 + (x - Tile / 2) * slope + rng.RandfRange(-60, 60)), Radius = rng.RandfRange(140f, 300f), Color = new Color(0.55f, 0.6f, 0.8f, rng.RandfRange(0.025f, 0.05f)) });
        }
        _dust = dust.ToArray();
        // samanyolu şeridinde yıldız kalabalığı: en uzak katmana şerit boyunca sık, soluk yıldızlar
        var band = new Star[520];
        for (int i = 0; i < band.Length; i++)
        {
            float x = rng.RandfRange(0, Tile);
            float spread = rng.Randfn(0f, 110f);
            var bc = Spectrum[(int)(rng.Randi() % (uint)Spectrum.Length)];
            band[i] = new Star { Pos = new Vector2(x, y0 + (x - Tile / 2) * slope + spread), Size = rng.RandfRange(0.6f, 1.3f), Phase = rng.RandfRange(0, Mathf.Tau), Color = new Color(bc, rng.RandfRange(0.25f, 0.6f)) };
        }
        _layers = _layers.Prepend(new Layer { Factor = 0.008f, Stars = band }).ToArray();
        // v0.69 derin uzay shader'ı için: şerit yönü, yoğunluk; uzak gökadalar ve yıldız kümeleri (sistem başına 2-4 leke)
        _bandN = new Vector2(-slope, 1f).Normalized();
        _bandPos = (y0 / Tile - 0.5f) * 0.7f;
        _density = rng.RandfRange(0.42f, 0.6f);
        _smudges = new Smudge[2 + (int)(rng.Randi() % 3)];
        for (int i = 0; i < _smudges.Length; i++)
        {
            bool cluster = rng.Randf() < 0.3f;
            var (sc, _) = PickStar(rng);
            _smudges[i] = new Smudge
            {
                Pos = new Vector2(rng.RandfRange(0, Tile), rng.RandfRange(0, Tile)), Size = cluster ? rng.RandfRange(26f, 46f) : rng.RandfRange(16f, 44f),
                Rot = rng.RandfRange(0, Mathf.Pi), Flat = cluster ? 1f : rng.RandfRange(0.22f, 0.7f), Cluster = cluster,
                Core = cluster ? sc : new Color(1f, 0.93f, 0.8f), Arm = cluster ? sc : pal.B.Lerp(new Color(0.7f, 0.8f, 1f), 0.6f),
            };
        }
    }

    private static Layer MakeLayer(RandomNumberGenerator rng, float factor, int count, float min, float max, float alpha)
    {
        var stars = new Star[count];
        for (int i = 0; i < count; i++)
        {
            float u = rng.Randf();
            var (col, boost) = PickStar(rng);
            stars[i] = new Star { Pos = new Vector2(rng.RandfRange(0, Tile), rng.RandfRange(0, Tile)), Size = Mathf.Lerp(min, max, u * u * u) * Mathf.Lerp(1f, boost, 0.6f), Phase = rng.RandfRange(0, Mathf.Tau), Color = new Color(col, Mathf.Min(1f, alpha * boost * rng.RandfRange(0.5f, 1f))) };
        }
        return new Layer { Factor = factor, Stars = stars };
    }

    public override void _Process(double delta) => QueueRedraw();

    private void Tiled(Vector2 p, float pad, Vector2 screen, System.Action<Vector2> draw)
    {
        p = new Vector2(Mathf.PosMod(p.X + pad, Tile) - pad, Mathf.PosMod(p.Y + pad, Tile) - pad);
        for (float x = p.X; x < screen.X + pad; x += Tile)
            for (float y = p.Y; y < screen.Y + pad; y += Tile)
                draw(new Vector2(x, y));
    }

    public override void _Draw()
    {
        var screen = GetViewportRect().Size;
        float time = Time.GetTicksMsec() * 0.001f;
        bool rich = Settings.VfxScale > 0.3f;

        if (rich)
        {
            var doff = -CameraPosition * 0.008f;
            if (!ShaderSky) foreach (var d in _dust) Tiled(d.Pos + doff, d.Radius, screen, q => Glow.Disc(this, q, d.Radius, d.Color));
            UpdateNebula(screen);
            DrawSmudges(screen, time);
            var coff = -CameraPosition * 0.03f;
            if (Gfx.Q < 1)
            // bulutsu nefes alır ve ağır ağır akar (her bulut kendi fazında)
            for (int i = 0; i < _clouds.Length; i++)
            {
                var c = _clouds[i];
                float ph = i * 1.7f;
                var drift = new Vector2(Mathf.Sin(time * 0.05f + ph), Mathf.Cos(time * 0.04f + ph * 0.7f)) * 26f;
                float rad = c.Radius * (1f + 0.06f * Mathf.Sin(time * 0.11f + ph));
                float al = c.Color.A * (0.85f + 0.15f * Mathf.Sin(time * 0.17f + ph * 1.3f));
                Tiled(c.Pos + coff + drift, rad, screen, q => Glow.Disc(this, q, rad, new Color(c.Color.R, c.Color.G, c.Color.B, al)));
            }
        }

        foreach (var layer in _layers)
        {
            if (layer.Factor < 0.01f && rich && ShaderSky) continue; // şerit yıldızlarını shader çizer (toz yolları örtebilsin)
            float scale = 1f + (CameraZoom - 1f) * layer.Factor;
            var offset = -CameraPosition * layer.Factor;
            foreach (var s in layer.Stars)
            {
                var c = s.Color * StarTint.Lerp(Colors.White, 0.6f);
                float tw = 0.8f + 0.2f * Mathf.Sin(time * (0.8f + s.Phase * 0.3f) + s.Phase);
                c.A = s.Color.A * tw;
                float size = s.Size;
                Tiled((s.Pos + offset) * scale, 12f, screen, q =>
                {
                    if (size < 1.5f) { DrawRect(new Rect2(q.X, q.Y, size, size), c); return; }
                    DrawCircle(q, size * 0.5f, c);
                    if (!rich) return;
                    Glow.Disc(this, q, size * 2.6f, new Color(c, c.A * 0.45f));
                    if (size > 2.2f) Glow.Disc(this, q, size * 7f, new Color(c, c.A * 0.12f)); // parlak yıldızın geniş, soluk halesi
                    if (size > 2.6f)
                    {
                        // parlak yıldız: ince haç parlaması
                        float L = size * 4.5f * tw;
                        Glow.Streak(this, q + Vector2.Right * L, Vector2.Right, L * 2f, 1.6f, new Color(c, c.A * 0.6f), Glow.Hot);
                        Glow.Streak(this, q + Vector2.Down * L, Vector2.Down, L * 2f, 1.6f, new Color(c, c.A * 0.6f), Glow.Hot);
                    }
                });
            }
        }
        if (rich) DrawAmbient(screen, time);
    }

    /// <summary>Uzak gökadalar (eğik disk + parlak çekirdek) ve küresel yıldız kümeleri (v0.69): gökyüzüne yer işareti olur,
    /// en yavaş katmanda durur. Kodla çizilir, doku yok.</summary>
    private void DrawSmudges(Vector2 screen, float time)
    {
        var off = -CameraPosition * 0.006f;
        foreach (var g in _smudges)
        {
            Tiled(g.Pos + off, g.Size * 3f, screen, q =>
            {
                if (g.Cluster)
                {
                    Glow.Disc(this, q, g.Size, new Color(g.Core, 0.1f));
                    var rng = new RandomNumberGenerator { Seed = (ulong)(g.Size * 1000f) + 5 };
                    for (int k = 0; k < 34; k++)
                    {
                        float rr = g.Size * 0.7f * Mathf.Pow(rng.Randf(), 1.8f);
                        var p = q + Vector2.FromAngle(rng.RandfRange(0, Mathf.Tau)) * rr;
                        float a = rng.RandfRange(0.25f, 0.8f) * (0.85f + 0.15f * Mathf.Sin(time * 1.1f + k));
                        DrawRect(new Rect2(p, new Vector2(1.2f, 1.2f)), new Color(g.Core.Lerp(Colors.White, rng.Randf() * 0.6f), a));
                    }
                    return;
                }
                DrawSetTransform(q, g.Rot, new Vector2(1f, g.Flat));
                Glow.Disc(this, Vector2.Zero, g.Size * 1.5f, new Color(g.Arm, 0.1f));
                Glow.Disc(this, Vector2.Zero, g.Size, new Color(g.Arm.Lerp(g.Core, 0.4f), 0.16f));
                Glow.Disc(this, Vector2.Zero, g.Size * 0.4f, new Color(g.Core, 0.34f), Glow.Hot);
                DrawSetTransform(Vector2.Zero, 0, Vector2.One);
                Glow.Disc(this, q, g.Size * 0.14f, new Color(1f, 0.97f, 0.9f, 0.55f), Glow.Hot);
            });
        }
    }

    /// <summary>Ortam katmanı: yakın toz zerreleri (hız hissi verir), kayan yıldız ve bölgeye özgü etkiler.</summary>
    private void DrawAmbient(Vector2 screen, float time)
    {
        var off = -CameraPosition * 0.45f;
        foreach (var m in _motes)
        {
            float tw = 0.5f + 0.5f * Mathf.Sin(time * 1.3f + m.Phase);
            var basePos = m.Pos + off;
            switch (_mood)
            {
                case "orun": // kristal zerre: yavaş dönen, ara sıra parlayan eşkenar dörtgen
                {
                    var col = new Color(0.5f, 1f, 0.88f, 0.16f + 0.3f * tw * tw);
                    float sz = m.Size * 2.2f;
                    Tiled(basePos + new Vector2(0, Mathf.Sin(time * 0.2f + m.Phase) * 12f), 16f, screen, q =>
                    {
                        DrawColoredPolygon(new[] { q + new Vector2(0, -sz), q + new Vector2(sz * 0.55f, 0), q + new Vector2(0, sz), q + new Vector2(-sz * 0.55f, 0) }, col);
                        if (tw > 0.92f) Glow.Disc(this, q, sz * 4f, new Color(0.6f, 1f, 0.9f, 0.35f), Glow.Hot);
                    });
                    break;
                }
                case "kul": // kor kıvılcımı: yukarı süzülür, söner
                {
                    float rise = Mathf.PosMod(time * (8f + m.Size * 3f) + m.Phase * 90f, Tile);
                    var col = new Color(1f, 0.5f, 0.35f, 0.12f + 0.28f * tw);
                    Tiled(basePos + new Vector2(Mathf.Sin(time * 0.6f + m.Phase) * 10f, -rise), 12f, screen, q => Glow.Disc(this, q, m.Size * 2.4f, col, Glow.Hot));
                    break;
                }
                case "machine": // sayım noktaları: ızgaraya oturmuş, sırayla yanıp sönen beyaz kareler
                {
                    var g = new Vector2(Mathf.Snapped(m.Pos.X, 64f), Mathf.Snapped(m.Pos.Y, 64f)) + off;
                    bool on = Mathf.PosMod(time * 0.8f + m.Phase, Mathf.Tau) < 1.1f;
                    var col = new Color(0.9f, 0.9f, 0.92f, on ? 0.4f : 0.1f);
                    Tiled(g, 8f, screen, q => DrawRect(new Rect2(q - new Vector2(2, 2), new Vector2(4, 4)), col));
                    break;
                }
                default:
                {
                    var col = new Color(0.75f, 0.82f, 1f, 0.08f + 0.1f * tw);
                    Tiled(basePos, 8f, screen, q => Glow.Disc(this, q, m.Size * 1.6f, col));
                    break;
                }
            }
        }
        if (_mood == "machine")
        {
            // tarama çizgisi: ekranı yukarıdan aşağı ağır ağır geçen ince kırmızı çizgi
            float y = Mathf.PosMod(time * 46f, screen.Y + 400f) - 200f;
            DrawRect(new Rect2(0, y, screen.X, 1.5f), new Color(1f, 0.2f, 0.15f, 0.22f));
            DrawRect(new Rect2(0, y - 26f, screen.X, 26f), new Color(1f, 0.2f, 0.15f, 0.025f));
        }
        // kayan yıldız: 9 saniyede bir, yarım saniyelik ince iz
        float cycle = 9f; float tt = Mathf.PosMod(time, cycle); int idx = (int)(time / cycle);
        if (tt < 0.55f)
        {
            var rng = new RandomNumberGenerator { Seed = (ulong)(idx * 7919 + _seed + 17) };
            var from = new Vector2(rng.RandfRange(0.1f, 0.9f) * screen.X, rng.RandfRange(0.05f, 0.6f) * screen.Y);
            var dir = Vector2.FromAngle(rng.RandfRange(0.3f, 1.1f) * (rng.Randf() < 0.5f ? 1f : -1f) + (rng.Randf() < 0.5f ? 0f : Mathf.Pi));
            float k = tt / 0.55f;
            var head = from + dir * k * 420f;
            Glow.Streak(this, head, dir, 120f * Mathf.Sin(k * Mathf.Pi), 2.2f, new Color(0.9f, 0.95f, 1f, 0.75f * Mathf.Sin(k * Mathf.Pi)), Glow.Hot);
        }
    }
}
