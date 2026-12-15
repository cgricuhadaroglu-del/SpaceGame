using Godot;
using Uzay.Sim.Combat;

namespace Uzay.Game;

/// <summary>
/// Gemiden kopan gövde parçaları (kare kare hasar, 15.12): kendi başına süzülüp dönen, kararmış enkaz.
/// Geminin kendi gövde resmi ve parça çizimleri kullanılır; ömrünün sonunda solar.
/// </summary>
public partial class HullPieceLayer : Node2D
{
    public Main Main = null!;
    private const float U = Units.PixelsPerUnit;
    private bool _had;

    public override void _Process(double delta)
    {
        bool any = Main.Sim31 is { } sim && sim.Chunks.Count > 0;
        if (any || _had) QueueRedraw();
        _had = any;
    }

    public override void _Draw()
    {
        if (Main.Sim31 is not { } sim) return;
        float alpha = (float)sim.Clock.Alpha;
        float t = Time.GetTicksMsec() / 1000f;
        foreach (var c in sim.Chunks)
        {
            var d = c.Design;
            int w = d.Hull.Width;
            var pos = Units.ToPixels(System.Numerics.Vector2.Lerp(c.PrevPosition, c.Position, alpha));
            float ang = Mathf.LerpAngle(c.PrevAngle, c.Angle, alpha);
            float fade = Mathf.Clamp(c.Life / 6f, 0f, 1f);
            float heat = Mathf.Clamp(1f - (c.MaxLife - c.Life) / 8f, 0f, 1f); // ilk saniyelerde kopma hattı kor gibi
            // çizim merkezi parçanın ağırlık merkezi: kare (x,y) → (x - pivot) × U
            var off = new Vector2(-c.Pivot.X, -c.Pivot.Y) * U;
            DrawSetTransform(pos, ang, Vector2.One);
            var mod = new Color(0.5f, 0.47f, 0.46f, fade);
            var art = d.Hull.Custom ? null : ShipArt.Hull(d.Hull.Id, c.Style);
            var set = new System.Collections.Generic.HashSet<int>(c.Cells);
            if (art is not null)
            {
                var full = new Rect2(off, new Vector2(w * U, d.Hull.Height * U)).Grow(ShipArt.PadPx);
                var scale = art.Lit.GetSize() / full.Size;
                foreach (int i in c.Cells)
                {
                    var r = new Rect2(off + new Vector2(i % w, i / w) * U, new Vector2(U, U));
                    DrawTextureRectRegion(art.Lit, r, new Rect2((r.Position - full.Position) * scale, r.Size * scale), mod);
                }
            }
            else
            {
                var pal = ShipView.TilePalette(d.Blueprint.Look ?? c.Style);
                foreach (int i in c.Cells)
                {
                    int x = i % w, y = i / w;
                    var r = new Rect2(off + new Vector2(x, y) * U, new Vector2(U, U));
                    char sc = d.Hull.CellAt(x, y);
                    if (Uzay.Sim.Ships.CellShapes.IsShaped(sc)) { DrawColoredPolygon(ShipView.ShapePoly(sc, r), new Color((((x + y) & 1) == 0 ? pal.Fill : pal.Plate).Darkened(0.45f), fade)); continue; }
                    DrawRect(r, new Color((((x + y) & 1) == 0 ? pal.Fill : pal.Plate).Darkened(0.45f), fade));
                    DrawRect(r.Grow(-0.5f), new Color(0f, 0f, 0f, 0.3f * fade), false, 1f);
                }
            }
            // parçalar: kararmış
            foreach (int pi in c.Parts)
            {
                var p = d.Parts[pi];
                if (p.Def.Shape is not null)
                {
                    ShipView.DrawShapedArmor(this, new Rect2(off + new Vector2(p.CX - 0.5f, p.CY - 0.5f) * U, new Vector2(U, U)), p.ShapeChar, d.Blueprint.Look ?? c.Style, p.Def.Tier, new Color(0.4f, 0.36f, 0.36f, fade));
                    continue;
                }
                var pa = ShipArt.Part(p.Def.Art, c.Style);
                var center = off + new Vector2(p.CX, p.CY) * U;
                var size = new Vector2(p.Def.Width * U, p.Def.Height * U);
                if (pa is not null)
                {
                    DrawSetTransform(pos + center.Rotated(ang), ang + Mathf.DegToRad(p.Rot), Vector2.One);
                    DrawTextureRect(pa.Damaged ?? pa.Lit, new Rect2(-size / 2f, size).Grow(ShipArt.PadPx), false, new Color(0.4f, 0.36f, 0.36f, fade));
                    DrawSetTransform(pos, ang, Vector2.One);
                }
                else DrawRect(new Rect2(center - new Vector2(p.W, p.H) * U / 2f, new Vector2(p.W, p.H) * U).Grow(-2f), new Color(0.2f, 0.2f, 0.22f, fade));
            }
            // dış kenar: koyu kırık çizgi, ilk saniyelerde kor
            foreach (int i in c.Cells)
            {
                int x = i % w, y = i / w;
                var p0 = off + new Vector2(x, y) * U;
                for (int s = 0; s < 4; s++)
                {
                    int nx = x + (s == 1 ? 1 : s == 3 ? -1 : 0), ny = y + (s == 2 ? 1 : s == 0 ? -1 : 0);
                    if (nx >= 0 && nx < w && ny >= 0 && set.Contains(ny * w + nx)) continue;
                    Vector2 a = s switch { 0 => p0, 1 => p0 + new Vector2(U, 0), 2 => p0 + new Vector2(U, U), _ => p0 + new Vector2(0, U) };
                    Vector2 b = s switch { 0 => p0 + new Vector2(U, 0), 1 => p0 + new Vector2(U, U), 2 => p0 + new Vector2(0, U), _ => p0 };
                    var mid = (a + b) / 2f + (a - b).Orthogonal().Normalized() * (((i * 31 + s * 7) % 5) - 2) * 0.8f;
                    DrawPolyline(new[] { a, mid, b }, new Color(0.05f, 0.04f, 0.04f, fade), 1.6f, true);
                    if (heat > 0.02f && ((i + s) & 1) == 0)
                        DrawPolyline(new[] { a, mid, b }, new Color(1f, 0.5f, 0.15f, heat * (0.5f + 0.3f * Mathf.Sin(t * 7f + i))), 1f, true);
                }
            }
        }
        DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
    }
}
