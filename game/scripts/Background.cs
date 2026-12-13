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

    public Vector2 CameraPosition { get; set; }
    public float CameraZoom { get; set; } = 1f;

    /// <summary>Yıldız rengi tonu: sistemin yıldızından gelir.</summary>
    [Export] public Color StarTint = new(1f, 0.92f, 0.8f);

    /// <summary>Sistem tohumu: her sistemin kendi bulutsu deseni ve rengi olur (sanat turu v0.44).</summary>
    public int SystemSeed { get => _seed; set { if (value != _seed) { _seed = value; Build(); } } }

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
        var pal = Palettes[(int)(rng.Randi() % (uint)Palettes.Length)];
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
                clouds.Add(new Cloud { Pos = core + off, Radius = rng.RandfRange(160f, 420f), Color = new Color(col.Lerp(pal.B, rng.Randf() * 0.5f), rng.RandfRange(0.05f, 0.11f)) });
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
    }

    private static Layer MakeLayer(RandomNumberGenerator rng, float factor, int count, float min, float max, float alpha)
    {
        var stars = new Star[count];
        for (int i = 0; i < count; i++)
        {
            float u = rng.Randf();
            var col = Spectrum[(int)(rng.Randi() % (uint)Spectrum.Length)];
            stars[i] = new Star { Pos = new Vector2(rng.RandfRange(0, Tile), rng.RandfRange(0, Tile)), Size = Mathf.Lerp(min, max, u * u * u), Phase = rng.RandfRange(0, Mathf.Tau), Color = new Color(col, alpha * rng.RandfRange(0.55f, 1f)) };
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
            foreach (var d in _dust) Tiled(d.Pos + doff, d.Radius, screen, q => Glow.Disc(this, q, d.Radius, d.Color));
            var coff = -CameraPosition * 0.03f;
            foreach (var c in _clouds) Tiled(c.Pos + coff, c.Radius, screen, q => Glow.Disc(this, q, c.Radius, new Color(c.Color.R, c.Color.G, c.Color.B, c.Color.A)));
        }

        foreach (var layer in _layers)
        {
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
    }
}
