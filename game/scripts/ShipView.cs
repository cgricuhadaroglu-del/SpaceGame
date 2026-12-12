using Godot;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;

namespace Uzay.Game;

/// <summary>
/// Gemiyi yer tutucu kutularla çizer (adım 3'te sprite'lara geçilecek).
/// Konum/dönüş her karede ara değerli simülasyon durumundan atanır.
/// </summary>
public partial class ShipView : Node2D
{
    private const float U = Units.PixelsPerUnit;

    /// <summary>F3: hız vektörü (yeşil) ve hedef yön (sarı) çizgileri.</summary>
    public static bool ShowDebug;

    public Ship? Ship { get; private set; }
    public bool IsPlayer { get; set; }

    public void Bind(Ship ship)
    {
        Ship = ship;
        QueueRedraw();
    }

    public void Sync(float alpha)
    {
        if (Ship is null) return;
        Position = Units.ToPixels(Ship.InterpolatedPosition(alpha));
        Rotation = Ship.InterpolatedAngle(alpha);
        QueueRedraw(); // motor alevi girdiye göre değişir
    }

    public override void _Draw()
    {
        if (Ship is null) return;
        var design = Ship.Design;
        var hull = design.Hull;

        // Oyuncu halkası (karar 309, yer tutucu)
        if (IsPlayer)
        {
            float r = Mathf.Max(hull.Width, hull.Height) * U * 0.62f;
            DrawArc(Vector2.Zero, r, 0, Mathf.Tau, 64, new Color(0.3f, 0.85f, 1f, 0.35f), 2f, true);
        }

        // Gövde hücreleri
        var hullFill = new Color(0.30f, 0.34f, 0.40f);
        var hullEdge = new Color(0.12f, 0.13f, 0.16f);
        for (int y = 0; y < hull.Height; y++)
            for (int x = 0; x < hull.Width; x++)
                if (hull.IsMountCell(x, y))
                {
                    var rect = CellRect(design, x, y, 1, 1);
                    DrawRect(rect, hullFill);
                    DrawRect(rect, hullEdge, false, 1f);
                }

        // Parçalar
        foreach (var p in design.Parts)
        {
            var rect = CellRect(design, p.X, p.Y, p.W, p.H).Grow(-2f);
            DrawRect(rect, ColorOf(p.Def.Category));
            DrawRect(rect, new Color(0.05f, 0.05f, 0.07f), false, 2f); // kalın kontur (karar 417'nin yer tutucusu)

            if (p.Def.Category == PartCategory.Engine)
                DrawFlame(rect);
        }

        if (ShowDebug) DrawDebug();
    }

    private void DrawDebug()
    {
        if (Ship is null) return;
        // Düğüm döndürülmüş; dünya yönlerini yerel çizime çevir.
        var vel = Units.ToPixels(Ship.Velocity).Rotated(-Rotation);
        DrawLine(Vector2.Zero, vel, new Color(0.3f, 1f, 0.4f), 2f);
        if (Ship.Control.TargetAngle is float t)
            DrawLine(Vector2.Zero, Vector2.FromAngle(t - Rotation) * 90f, new Color(1f, 0.9f, 0.2f, 0.8f), 2f);
        DrawLine(Vector2.Zero, Vector2.Right * 70f, new Color(1f, 1f, 1f, 0.5f), 1f);
    }

    private void DrawFlame(Rect2 engineRect)
    {
        if (Ship is null) return;
        float thrust = Mathf.Clamp(Ship.Control.Thrust, 0f, 1f);
        if (thrust <= 0.01f) return;
        float len = engineRect.Size.Y * (0.8f + 1.6f * thrust) * (0.9f + 0.1f * Mathf.Sin(Time.GetTicksMsec() * 0.05f));
        float x0 = engineRect.Position.X;
        float yTop = engineRect.Position.Y + 2f;
        float yBot = engineRect.End.Y - 2f;
        float yMid = (yTop + yBot) / 2f;
        DrawColoredPolygon(new[] { new Vector2(x0, yTop), new Vector2(x0 - len, yMid), new Vector2(x0, yBot) },
            new Color(1f, 0.65f, 0.25f, 0.85f));
        DrawColoredPolygon(new[] { new Vector2(x0, yMid - 2f), new Vector2(x0 - len * 0.55f, yMid), new Vector2(x0, yMid + 2f) },
            new Color(1f, 0.95f, 0.8f, 0.95f));
    }

    private static Rect2 CellRect(ShipDesign d, int x, int y, int w, int h)
    {
        var topLeft = Units.ToPixels(d.CellToLocal(new System.Numerics.Vector2(x, y)));
        return new Rect2(topLeft, new Vector2(w * U, h * U));
    }

    public static Color ColorOf(PartCategory c) => c switch
    {
        PartCategory.Reactor => new Color(0.75f, 0.85f, 0.3f),
        PartCategory.Engine => new Color(0.95f, 0.55f, 0.2f),
        PartCategory.Weapon => new Color(0.85f, 0.25f, 0.25f),
        PartCategory.Turret => new Color(0.6f, 0.15f, 0.2f),
        PartCategory.Shield => new Color(0.3f, 0.8f, 0.95f),
        PartCategory.Armor => new Color(0.62f, 0.64f, 0.66f),
        PartCategory.Cargo => new Color(0.6f, 0.45f, 0.3f),
        PartCategory.MiningLaser => new Color(0.65f, 0.4f, 0.9f),
        PartCategory.Bridge => new Color(0.35f, 0.55f, 1f),
        _ => Colors.Magenta,
    };
}
