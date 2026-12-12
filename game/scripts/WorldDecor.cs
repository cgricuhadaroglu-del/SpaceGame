using Godot;

namespace Uzay.Game;

/// <summary>Hareket hissi için yer tutucu asteroitler ve soluk ızgara (adım 6'da gerçek asteroit kuşağı gelir).</summary>
public partial class WorldDecor : Node2D
{
    private const float U = Units.PixelsPerUnit;
    private (Vector2 pos, float r, Color c)[] _rocks = System.Array.Empty<(Vector2, float, Color)>();

    public override void _Ready()
    {
        var rng = new RandomNumberGenerator { Seed = 777 };
        _rocks = new (Vector2, float, Color)[120];
        for (int i = 0; i < _rocks.Length; i++)
        {
            float ang = rng.RandfRange(0, Mathf.Tau);
            float dist = rng.RandfRange(40, 500) * U;
            float g = rng.RandfRange(0.28f, 0.42f);
            _rocks[i] = (Vector2.FromAngle(ang) * dist, rng.RandfRange(0.8f, 4f) * U, new Color(g, g * 0.95f, g * 0.9f));
        }
    }

    public override void _Draw()
    {
        // 25 birimlik soluk ızgara, merkez çevresi
        var grid = new Color(1, 1, 1, 0.035f);
        float step = 25 * U, ext = 600 * U;
        for (float v = -ext; v <= ext; v += step)
        {
            DrawLine(new Vector2(v, -ext), new Vector2(v, ext), grid);
            DrawLine(new Vector2(-ext, v), new Vector2(ext, v), grid);
        }
        foreach (var (pos, r, c) in _rocks)
        {
            DrawCircle(pos, r, c);
            DrawArc(pos, r, 0, Mathf.Tau, 24, new Color(0.08f, 0.08f, 0.1f), 2f, true);
        }
    }
}
