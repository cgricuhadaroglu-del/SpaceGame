using Godot;
using Uzay.Sim.Data;
using Uzay.Sim.Combat;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;

namespace Uzay.Game;

/// <summary>
/// Gemiyi çizer. Çizimi olan gövde/parça sprite (normal map + kontur shader) ile, olmayan yer tutucu
/// kutu ile çizilir. Işıklı pencereler ve motor alevi ayrı, ışıktan etkilenmeyen katmanda (EmitView).
/// Konum/dönüş her karede ara değerli simülasyon durumundan atanır.
/// </summary>
public partial class ShipView : Node2D
{
    private const float U = Units.PixelsPerUnit;

    /// <summary>F3: hız vektörü (yeşil) ve hedef yön (sarı) çizgileri.</summary>
    public static bool ShowDebug;

    private static Shader? _outlineShader;
    private ShaderMaterial _material = null!;
    private EmitView? _emit;

    public Ship? Ship { get; private set; }
    public bool IsPlayer { get; set; }
    /// <summary>Filo gemisi: yeşil kesikli halka + görev harfi (karar 312).</summary>
    public bool IsWingman { get; set; }
    /// <summary>Düşman (karar 239): halka rengi + şekil ipucu; renk körü kipinde turuncu, yüksek kontrastta kalın.</summary>
    public bool IsHostile { get; set; }

    public override void _Ready()
    {
        _outlineShader ??= GD.Load<Shader>("res://shaders/ship_outline.gdshader");
        _material = new ShaderMaterial { Shader = _outlineShader };
        Material = _material;

        _emit = new EmitView { Source = this, Name = "Emit" };
        AddChild(_emit);
    }

    public void Bind(Ship ship)
    {
        Ship = ship;
        QueueRedraw();
        _emit?.QueueRedraw();
    }

    /// <summary>Kontur kalınlığını yakınlaştırmaya göre ayarlar (ekranda ~2,5 px kalsın).</summary>
    public void SetZoom(float zoom)
    {
        // @2x doku pikseli → ekran pikseli = zoom × 0.5
        float px = Mathf.Clamp(2.5f / (zoom * 0.5f), 1.5f, 8f);
        _material?.SetShaderParameter("outline_px", px);
    }

    public void Sync(float alpha)
    {
        if (Ship is null) return;
        Position = Units.ToPixels(Ship.InterpolatedPosition(alpha));
        Rotation = Ship.InterpolatedAngle(alpha);
        // etkisiz gemi (karar 408): soluk + yavaş yanıp sönen
        Modulate = Ship.Disabled ? new Color(0.55f, 0.55f, 0.6f, 0.75f + 0.25f * Mathf.Sin(Time.GetTicksMsec() / 250f)) : Colors.White;
        QueueRedraw();
        _emit?.QueueRedraw(); // motor alevi girdiye göre değişir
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

        int mode = Settings.AccessMode;
        float lw = mode == 2 ? 4f : 2f;
        if (IsWingman)
        {
            // dost: kesikli halka (renk körü kipinde mavi)
            float r = Mathf.Max(hull.Width, hull.Height) * U * 0.62f;
            var col = mode == 1 ? new Color(0.25f, 0.6f, 1f, 0.75f) : mode == 2 ? new Color(1, 1, 1, 0.95f) : new Color(0.45f, 0.95f, 0.5f, 0.55f);
            for (int k = 0; k < 16; k += 2) DrawArc(Vector2.Zero, r, k * Mathf.Tau / 16, (k + 1) * Mathf.Tau / 16, 6, col, lw, true);
        }
        if (IsHostile && mode > 0)
        {
            // düşman: dört köşeli işaret (şekil ipucu), renk körü kipinde turuncu, yüksek kontrastta sarı-siyah
            float r = Mathf.Max(hull.Width, hull.Height) * U * 0.66f;
            var col = mode == 1 ? new Color(1f, 0.6f, 0.1f, 0.9f) : new Color(1f, 0.95f, 0.1f, 1f);
            DrawSetTransform(Vector2.Zero, -Rotation, Vector2.One);
            for (int k = 0; k < 4; k++)
            {
                var dir = Vector2.FromAngle(k * Mathf.Pi / 2 + Mathf.Pi / 4);
                var tip = dir * r;
                var a1 = tip + dir.Rotated(2.5f) * 9;
                var a2 = tip + dir.Rotated(-2.5f) * 9;
                if (mode == 2) DrawPolyline(new[] { a1, tip, a2 }, Colors.Black, lw + 3, true);
                DrawPolyline(new[] { a1, tip, a2 }, col, lw, true);
            }
            DrawSetTransform(Vector2.Zero, 0, Vector2.One);
        }

        // Gövde
        var hullArt = ShipArt.Hull(hull.Id, Ship.Style);
        if (hullArt is not null)
        {
            DrawTextureRect(hullArt.Lit, HullRect(design).Grow(ShipArt.PadPx), false);
        }
        else
        {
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
        }

        // Parçalar: yarı canın altında hasarlı sprite (karar 429), yok olunca kararmış ve yarı saydam
        for (int i = 0; i < design.Parts.Count; i++)
        {
            var p = design.Parts[i];
            float hpRatio = p.Def.Hp > 0 ? Ship.PartHp[i] / p.Def.Hp : 1f;
            var art = ShipArt.Part(p.Def.Id, Ship?.Style ?? "");
            if (art is not null)
            {
                Texture2D tex = hpRatio < 0.5f && art.Damaged is not null ? art.Damaged : art.Lit;
                if (hpRatio <= 0f) tex = art.Damaged ?? art.Lit;
                DrawPartTexture(design, p, tex, null, hpRatio <= 0f ? new Color(0.35f, 0.3f, 0.3f, 0.6f) : Colors.White);
            }
            else
            {
                var rect = PartRect(design, p).Grow(-2f);
                var col = ColorOf(p.Def.Category);
                if (hpRatio <= 0f) col = col.Darkened(0.7f);
                DrawRect(rect, col);
                DrawRect(rect, new Color(0.05f, 0.05f, 0.07f), false, 2f);
            }
        }

        // Taret namluları (dünya açısına göre döner)
        for (int i = 0; i < design.Parts.Count; i++)
        {
            var p = design.Parts[i];
            if (p.Def.Category != PartCategory.Turret || !Ship.IsPartAlive(i)) continue;
            var c = PartRect(design, p).GetCenter();
            var dir = Vector2.FromAngle(Ship.TurretAngle[i] - Rotation);
            DrawLine(c, c + dir * p.Def.Width * U * 0.55f, new Color(0.15f, 0.13f, 0.12f), 5f);
            DrawCircle(c, p.Def.Width * U * 0.22f, new Color(0.6f, 0.2f, 0.18f));
        }

        if (ShowDebug) DrawDebug();
    }

    /// <summary>Parça dokusunu döndürmesiyle birlikte çizer (doku döndürülmemiş haliyle çizilmiştir).</summary>
    internal void DrawPartTexture(ShipDesign design, PlacedPart p, Texture2D tex, CanvasItem? target = null, Color? modulate = null)
    {
        target ??= this;
        var placed = PartRect(design, p);
        var size = new Vector2(p.Def.Width * U, p.Def.Height * U);
        target.DrawSetTransform(placed.GetCenter(), Mathf.DegToRad(p.Rot), Vector2.One);
        target.DrawTextureRect(tex, new Rect2(-size / 2f, size).Grow(ShipArt.PadPx), false, modulate);
        target.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
    }

    internal static Rect2 CellRect(ShipDesign d, float x, float y, float w, float h)
    {
        var topLeft = Units.ToPixels(d.CellToLocal(new System.Numerics.Vector2(x, y)));
        return new Rect2(topLeft, new Vector2(w * U, h * U));
    }

    internal static Rect2 PartRect(ShipDesign d, PlacedPart p)
    {
        var r = p.Rect;
        return CellRect(d, r.X, r.Y, r.W, r.H);
    }

    internal static Rect2 HullRect(ShipDesign d) => CellRect(d, 0, 0, d.Hull.Width, d.Hull.Height);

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
        PartCategory.Scanner => new Color(0.35f, 0.85f, 0.72f),
        _ => Colors.Magenta,
    };
}

/// <summary>
/// Işıktan etkilenmeyen, toplamalı (additive) katman: emisyon maskeleri (karar 453) ve motor alevi.
/// </summary>
public partial class EmitView : Node2D
{
    public ShipView Source = null!;

    public override void _Ready()
    {
        Material = new CanvasItemMaterial
        {
            BlendMode = CanvasItemMaterial.BlendModeEnum.Add,
            LightMode = CanvasItemMaterial.LightModeEnum.Unshaded,
        };
    }

    public override void _Draw()
    {
        var ship = Source.Ship;
        if (ship is null) return;
        var design = ship.Design;

        var hullArt = ShipArt.Hull(design.Hull.Id, ship.Style);
        if (hullArt?.Emit is { } he)
            DrawTextureRect(he, ShipView.HullRect(design).Grow(ShipArt.PadPx), false);

        // Kalkan balonu: hasar alınca parlar, yavaşça söner
        if (ship.ShieldMax > 0 && ship.Shield > 0)
        {
            float recent = Mathf.Clamp(ship.ShieldRegenTimer / 3f, 0f, 1f);
            float fill = ship.Shield / ship.ShieldMax;
            float r = design.Radius * Units.PixelsPerUnit + 6f;
            DrawArc(Vector2.Zero, r, 0, Mathf.Tau, 64, new Color(0.4f, 0.85f, 1f, 0.08f + 0.35f * recent * fill), 3f, true);
        }

        float thrust = Mathf.Clamp(ship.Control.Thrust, 0f, 1f);
        for (int i = 0; i < design.Parts.Count; i++)
        {
            var p = design.Parts[i];
            if (!ship.IsPartAlive(i)) continue;
            if (ShipArt.Part(p.Def.Id, ship.Style)?.Emit is { } pe)
                Source.DrawPartTexture(design, p, pe, this);
            if (p.Def.Category == PartCategory.Engine && thrust > 0.01f)
                DrawFlame(ShipView.PartRect(design, p), thrust);
        }
    }

    private void DrawFlame(Rect2 engineRect, float thrust)
    {
        float flicker = 0.9f + 0.1f * Mathf.Sin(Time.GetTicksMsec() * 0.05f);
        float len = engineRect.Size.Y * (0.8f + 1.6f * thrust) * flicker;
        float x0 = engineRect.Position.X + 1f;
        float yTop = engineRect.Position.Y + engineRect.Size.Y * 0.22f;
        float yBot = engineRect.End.Y - engineRect.Size.Y * 0.22f;
        float yMid = (yTop + yBot) / 2f;
        DrawColoredPolygon(new[] { new Vector2(x0, yTop), new Vector2(x0 - len, yMid), new Vector2(x0, yBot) },
            new Color(1f, 0.55f, 0.2f, 0.8f));
        DrawColoredPolygon(new[] { new Vector2(x0, yMid - 2f), new Vector2(x0 - len * 0.55f, yMid), new Vector2(x0, yMid + 2f) },
            new Color(1f, 0.9f, 0.7f, 0.9f));
    }
}
