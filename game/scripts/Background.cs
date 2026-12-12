using Godot;

namespace Uzay.Game;

/// <summary>
/// Paralaks arka plan (karar 421 yer tutucusu): 3 yıldız katmanı + uzak bir gezegen.
/// Ekran uzayında çizilir (CanvasLayer içinde); kamera konumuna göre kaydırılır.
/// </summary>
public partial class Background : Node2D
{
    private const float Tile = 2048f;

    private struct Layer
    {
        public float Factor;
        public Vector2[] Stars;
        public float Size;
        public Color Color;
    }

    private Layer[] _layers = System.Array.Empty<Layer>();

    public Vector2 CameraPosition { get; set; }
    public float CameraZoom { get; set; } = 1f;

    /// <summary>Yıldız rengi tonu; adım 3+ sistemde yıldızın renginden gelecek.</summary>
    [Export] public Color StarTint = new(1f, 0.92f, 0.8f);

    public override void _Ready()
    {
        var rng = new RandomNumberGenerator { Seed = 12345 };
        _layers = new[]
        {
            MakeLayer(rng, 0.03f, 260, 1.0f, new Color(0.55f, 0.6f, 0.8f, 0.6f)),
            MakeLayer(rng, 0.10f, 140, 1.6f, new Color(0.8f, 0.82f, 0.95f, 0.8f)),
            MakeLayer(rng, 0.25f, 60, 2.2f, new Color(1f, 0.95f, 0.85f, 0.95f)),
        };
        RenderingServer.SetDefaultClearColor(new Color(0.035f, 0.04f, 0.07f));
    }

    private static Layer MakeLayer(RandomNumberGenerator rng, float factor, int count, float size, Color color)
    {
        var stars = new Vector2[count];
        for (int i = 0; i < count; i++)
            stars[i] = new Vector2(rng.RandfRange(0, Tile), rng.RandfRange(0, Tile));
        return new Layer { Factor = factor, Stars = stars, Size = size, Color = color };
    }

    public override void _Process(double delta) => QueueRedraw();

    public override void _Draw()
    {
        var screen = GetViewportRect().Size;

        // Uzak gezegen (en yavaş katman)
        var planetPos = screen * 0.75f - CameraPosition * 0.02f;
        DrawCircle(planetPos, 180f, new Color(0.16f, 0.2f, 0.32f));
        DrawCircle(planetPos + new Vector2(-30, -30), 150f, new Color(0.22f, 0.3f, 0.45f));
        DrawArc(planetPos, 186f, 0, Mathf.Tau, 96, new Color(0.5f, 0.7f, 1f, 0.25f), 6f, true);

        foreach (var layer in _layers)
        {
            // Yakınlaştırma katmanları da biraz etkilesin (derinlik hissi)
            float scale = 1f + (CameraZoom - 1f) * layer.Factor;
            var offset = -CameraPosition * layer.Factor;
            var c = layer.Color * StarTint;
            foreach (var s in layer.Stars)
            {
                var p = (s + offset) * scale;
                p = new Vector2(Mathf.PosMod(p.X, Tile), Mathf.PosMod(p.Y, Tile));
                for (float x = p.X; x < screen.X; x += Tile)
                    for (float y = p.Y; y < screen.Y; y += Tile)
                        DrawRect(new Rect2(x, y, layer.Size, layer.Size), c);
            }
        }
    }
}
