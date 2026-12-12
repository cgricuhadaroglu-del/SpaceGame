using System.Collections.Generic;
using Godot;
using Uzay.Sim;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>
/// Dünya zemini: soluk ızgara, asteroitler (madene göre renk, kazıldıkça küçülür) ve istasyonlar.
/// Yer tutucu çizim (karar 440): gerçek asteroit/istasyon sanatı sonra; veriler Uzay.Sim'den.
/// </summary>
public partial class WorldDecor : Node2D
{
    private const float U = Units.PixelsPerUnit;
    private Simulation? _sim;
    private readonly Dictionary<int, Vector2[]> _shapes = new();
    private readonly Dictionary<string, Color> _goodColors = new();
    private Font _font = null!;

    /// <summary>Oyuncunun kenetlenebileceği istasyon (halkası parlar).</summary>
    public string? HighlightStation { get; set; }

    public override void _Ready() => _font = ThemeDB.FallbackFont;

    public void Sync(Simulation sim)
    {
        _sim = sim;
        QueueRedraw();
    }

    private Color GoodColor(string good)
    {
        if (!_goodColors.TryGetValue(good, out var c))
        {
            c = Color.FromString(_sim!.Good(good).Color, new Color(0.7f, 0.7f, 0.7f));
            _goodColors[good] = c;
        }
        return c;
    }

    private Vector2[] Shape(Asteroid a)
    {
        if (_shapes.TryGetValue(a.Id, out var pts)) return pts;
        // Taş biçimi: kimlikten tohumlanmış düzensiz çokgen (her açılışta aynı)
        var rng = new RandomNumberGenerator { Seed = (ulong)(a.Id * 7919 + 13) };
        int n = 9 + a.Variant % 4;
        pts = new Vector2[n];
        for (int i = 0; i < n; i++)
        {
            float ang = Mathf.Tau * i / n + rng.RandfRange(-0.18f, 0.18f);
            pts[i] = Vector2.FromAngle(ang) * rng.RandfRange(0.72f, 1.08f);
        }
        _shapes[a.Id] = pts;
        return pts;
    }

    public override void _Draw()
    {
        var grid = new Color(1, 1, 1, 0.03f);
        float step = 25 * U, ext = 600 * U;
        for (float v = -ext; v <= ext; v += step)
        {
            DrawLine(new Vector2(v, -ext), new Vector2(v, ext), grid);
            DrawLine(new Vector2(-ext, v), new Vector2(ext, v), grid);
        }
        if (_sim is null) return;

        var outline = new Color(0.08f, 0.07f, 0.08f);
        foreach (var a in _sim.Asteroids)
        {
            if (a.Amount <= 0) continue;
            float k = 0.45f + 0.55f * Mathf.Sqrt(a.Amount / Mathf.Max(a.StartAmount, 0.01f));
            float r = a.Radius * U * k;
            var center = Units.ToPixels(a.Position);
            var unit = Shape(a);
            var poly = new Vector2[unit.Length + 1];
            for (int i = 0; i < unit.Length; i++) poly[i] = center + unit[i] * r;
            poly[^1] = poly[0];

            var ore = GoodColor(a.Good);
            var baseCol = new Color(0.36f, 0.33f, 0.31f).Lerp(ore, 0.25f);
            DrawColoredPolygon(poly[..^1], baseCol);
            // maden damarları: renkli lekeler
            for (int i = 0; i < 3; i++)
                DrawCircle(center + unit[(i * 3 + a.Variant) % unit.Length] * r * 0.45f, r * 0.18f, ore.Darkened(0.1f));
            DrawPolyline(poly, outline, 2.5f, true);
        }

        foreach (var st in _sim.Stations) DrawStation(st);
    }

    private void DrawStation(Station st)
    {
        var c = Units.ToPixels(st.Position);
        float r = st.Def.Radius * U;
        var ink = new Color(0.08f, 0.07f, 0.08f);
        var metal = new Color(0.55f, 0.52f, 0.5f);
        var warm = new Color(0.86f, 0.55f, 0.3f);

        // kenetlenme halkası (kesikli)
        bool hi = HighlightStation == st.Id;
        var ringCol = hi ? new Color(0.5f, 1f, 0.6f, 0.9f) : new Color(1f, 1f, 1f, 0.18f);
        int seg = 48;
        for (int i = 0; i < seg; i += 2)
            DrawArc(c, r, Mathf.Tau * i / seg, Mathf.Tau * (i + 1) / seg, 4, ringCol, hi ? 3f : 2f, true);

        // gövde: dört kol + halka + göbek
        float hub = r * 0.32f;
        for (int k = 0; k < 4; k++)
        {
            var dir = Vector2.FromAngle(Mathf.Pi / 4 + k * Mathf.Pi / 2);
            var side = dir.Orthogonal() * hub * 0.28f;
            var tip = c + dir * r * 0.72f;
            var arm = new[] { c + side, tip + side, tip - side, c - side };
            DrawColoredPolygon(arm, metal.Darkened(0.15f));
            DrawPolyline(new[] { arm[0], arm[1], arm[2], arm[3], arm[0] }, ink, 2f, true);
            DrawCircle(tip, hub * 0.32f, warm);
            DrawArc(tip, hub * 0.32f, 0, Mathf.Tau, 16, ink, 2f, true);
        }
        DrawArc(c, r * 0.55f, 0, Mathf.Tau, 48, ink, hub * 0.32f, true);
        DrawArc(c, r * 0.55f, 0, Mathf.Tau, 48, metal, hub * 0.2f, true);
        DrawCircle(c, hub, metal);
        DrawCircle(c, hub * 0.55f, warm.Lightened(0.2f));
        DrawArc(c, hub, 0, Mathf.Tau, 32, ink, 3f, true);

        string name = Tr(st.Def.NameKey);
        var size = _font.GetStringSize(name, HorizontalAlignment.Left, -1, 22);
        var pos = c + new Vector2(-size.X / 2, -r - 12);
        DrawStringOutline(_font, pos, name, HorizontalAlignment.Left, -1, 22, 6, Colors.Black);
        DrawString(_font, pos, name, HorizontalAlignment.Left, -1, 22, hi ? new Color(0.6f, 1f, 0.7f) : new Color(1f, 0.92f, 0.8f));
    }
}
