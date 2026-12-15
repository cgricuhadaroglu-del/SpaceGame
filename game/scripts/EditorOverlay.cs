using System.Collections.Generic;
using System.Linq;
using Godot;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using NVec = System.Numerics.Vector2;

namespace Uzay.Game;

/// <summary>
/// Editör üst katmanı: plan kâğıdı ızgarası, elde taşınan parçalar (yeşil/kırmızı), ayna eşleri, soket parıltısı,
/// alan seçimi, seçili/sorunlu parçalar ve katmanlar (tayfa yolları, atış açıları, komşuluk bağları).
/// </summary>
public partial class EditorOverlay : Node2D
{
    private const float U = Units.PixelsPerUnit;
    public EditorScreen Editor = null!;

    public override void _Draw()
    {
        var hull = Editor.Hull;
        if (hull is null) return;

        // Plan kâğıdı ızgarası (karar 426, ikincil) yalnız gövde hücrelerinde
        var gridCol = new Color(0.6f, 0.85f, 1f, Editor.DrawHullOn || Editor.Carry.Count > 0 ? 0.16f : 0.05f); // v0.49: ızgara yalnız kurarken belirgin
        for (int y = 0; y < hull.Height; y++)
            for (int x = 0; x < hull.Width; x++)
                if (hull.IsCell(x, y))
                {
                    var tl = Editor.CellToWorld(new NVec(x, y));
                    DrawRect(new Rect2(tl, new Vector2(U, U)), gridCol, false, 0.5f);
                }

        // Kare kare gemi: gövdenin çevresinde kurulabilir kareler (gövde aracı ya da elde parça varken)
        if (Editor.DrawHullOn || Editor.Carry.Count > 0)
        {
            var faint = new Color(0.6f, 0.78f, 1f, Editor.DrawHullOn ? 0.13f : 0.07f);
            const int gx = 8, gy = 8;
            for (int y = -gy; y < hull.Height + gy; y++)
                for (int x = -gx; x < hull.Width + gx; x++)
                    if (!hull.IsCell(x, y))
                        DrawRect(new Rect2(Editor.CellToWorld(new NVec(x, y)), new Vector2(U, U)), faint, false, 0.5f);
        }
        if (Editor.DrawHullOn)
        {
            var rs = Editor.RectStart;
            foreach (var (hx, hy, hch) in rs is { } r0 ? Editor.BrushShaped(r0.X, r0.Y) : Editor.BrushShaped())
            {
                bool filled = hull.IsCell(hx, hy);
                var hr = new Rect2(Editor.CellToWorld(new NVec(hx, hy)), new Vector2(U, U));
                if (hch != '#')
                {
                    // biçimli fırça: konacak biçimin kendisi (var olan kareyi de bu biçime çevirir)
                    var sp = ShipView.ShapePoly(hch, hr);
                    DrawColoredPolygon(sp, new Color(0.4f, 1f, 0.5f, 0.38f));
                    DrawPolyline(sp.Append(sp[0]).ToArray(), new Color(0.4f, 1f, 0.5f), 1.6f, true);
                    DrawRect(hr, new Color(0.4f, 1f, 0.5f, 0.35f), false, 0.8f);
                    continue;
                }
                DrawRect(hr, filled ? new Color(1f, 0.4f, 0.3f, 0.25f) : new Color(0.4f, 1f, 0.5f, 0.3f));
                DrawRect(hr, filled ? new Color(1f, 0.4f, 0.3f) : new Color(0.4f, 1f, 0.5f), false, 1.5f);
            }
        }

        // Ayna eksenleri (kip 1 borda, 2 baş/kıç, 3 ikisi)
        var axis = new Color(0.3f, 0.75f, 1f, 0.8f);
        if (Editor.MirrorMode is 1 or 3)
            DrawDashedLine(Editor.CellToWorld(new NVec(-1, hull.Height / 2f)), Editor.CellToWorld(new NVec(hull.Width + 1, hull.Height / 2f)), axis, 1f, 4f);
        if (Editor.MirrorMode is 2 or 3)
            DrawDashedLine(Editor.CellToWorld(new NVec(hull.Width / 2f, -1)), Editor.CellToWorld(new NVec(hull.Width / 2f, hull.Height + 1)), axis, 1f, 4f);

        // Atış açıları (görev 222): sabit silah ±gimbal konisi (geminin burnu yönünde), taret tam daire
        if (Editor.ArcsOn)
        {
            foreach (var pl in Editor.Placements)
            {
                var d = Editor.Def(pl.Part);
                if (d is null || !d.IsGun) continue;
                DrawArcOf(d, pl.Rot, WorldRect(d, pl.Rot, new NVec(pl.X, pl.Y)).GetCenter());
            }
        }

        bool holding = Editor.Carry.Count > 0;

        // Komşuluk bağları (C1): reaktöre dokunan silah hızlı dolar (yeşil), radyatöre dokunan az ısınır (mavi), motora dokunan fazla ısınır (kırmızı)
        if (Editor.LinksOn && Editor.Design is { } ld)
        {
            foreach (var g in ld.Parts.Where(p => p.Def.IsGun))
                foreach (var o in ld.Parts)
                {
                    if (ReferenceEquals(o, g) || !Layout.Touches(g, o)) continue;
                    Color? col = o.Def.Category == PartCategory.Reactor ? new Color(0.4f, 1f, 0.45f)
                        : Layout.IsRadiator(o.Def) ? new Color(0.45f, 0.75f, 1f)
                        : o.Def.Category == PartCategory.Engine ? new Color(1f, 0.4f, 0.3f) : null;
                    if (col is not { } lc) continue;
                    var a = Editor.CellToWorld(g.CellCenter); var b = Editor.CellToWorld(o.CellCenter);
                    DrawLine(a, b, new Color(0, 0, 0, 0.5f), 4f);
                    DrawLine(a, b, lc, 2f);
                    DrawCircle(a, 3f, lc);
                    DrawCircle(b, 3f, lc);
                }
        }

        // İç düzen katmanı (Cosmoteer): yaşam odasına yakınlık (yeşil hızlı, kırmızı yavaş müdahale),
        // tayfa yolları (camgöbeği enerji, turuncu mermi; uzun yol kalın ve soluk kırmızı), kapılar, zırhla kesilen silah.
        if (Editor.CrewOn && Editor.Design is { } cdes && !holding && !Editor.DrawHullOn)
        {
            var room = Interior.For(cdes);
            var lg = Logistics.For(cdes);
            for (int i = 0; i < cdes.Parts.Count; i++)
            {
                var pp = cdes.Parts[i];
                if (pp.Def.Category == PartCategory.Armor) continue;
                float r = Mathf.Clamp((room.Response[i] - Interior.ResponseMin) / (Interior.ResponseNear - Interior.ResponseMin), 0f, 1f);
                var col = new Color(1f - r, 0.35f + 0.55f * r, 0.25f, 0.13f);
                var tl = Editor.CellToWorld(new NVec(pp.Rect.X, pp.Rect.Y));
                DrawRect(new Rect2(tl, new Vector2(pp.Rect.W * U, pp.Rect.H * U)), col);
            }
            foreach (var route in room.Routes)
            {
                if (route.Cells.Count < 2) continue;
                float heavy = Mathf.Clamp(route.Cost / 12f, 0f, 1f);
                var baseCol = route.Energy ? new Color(0.35f, 0.9f, 1f) : new Color(1f, 0.68f, 0.25f);
                var col = baseCol.Lerp(new Color(1f, 0.3f, 0.25f), heavy * 0.7f);
                var pts = route.Cells.Select(c => Editor.CellToWorld(c)).ToArray();
                DrawPolyline(pts, new Color(0, 0, 0, 0.45f), 3.2f + heavy * 2f, true);
                DrawPolyline(pts, col, 1.6f + heavy * 1.5f, true);
                // akan noktalar: tayfanın taşıdığı yük
                float tt = Time.GetTicksMsec() / 1000f;
                float len = 0; for (int k = 1; k < pts.Length; k++) len += pts[k].DistanceTo(pts[k - 1]);
                for (float off = (tt * 30f + route.Gun * 7) % 22f; off < len; off += 22f)
                {
                    float acc = 0;
                    for (int k = 1; k < pts.Length; k++)
                    {
                        float seg = pts[k].DistanceTo(pts[k - 1]);
                        if (acc + seg >= off) { DrawCircle(pts[k - 1].Lerp(pts[k], (off - acc) / Mathf.Max(0.01f, seg)), 2.2f, col); break; }
                        acc += seg;
                    }
                }
            }
            foreach (var (da, db) in room.Doors)
            {
                var a = Editor.CellToWorld(da); var b = Editor.CellToWorld(db);
                DrawLine(a, b, new Color(0.1f, 0.08f, 0.05f, 0.9f), 4f);
                DrawLine(a, b, new Color(1f, 0.85f, 0.45f), 2f);
            }
            // zırhla kesilen silahlar: kırmızı çarpı
            for (int i = 0; i < cdes.Parts.Count; i++)
            {
                var pp = cdes.Parts[i];
                if (!Logistics.IsSupplied(pp.Def) || i >= lg.Distance.Length) continue;
                if (!room.Routes.Any(r => r.Gun == i) || lg.Distance[i] >= (cdes.Hull.Width + cdes.Hull.Height) * Logistics.BlockedPenalty - 0.01f)
                {
                    var c = Editor.CellToWorld(new NVec(pp.Rect.X + pp.Rect.W / 2, pp.Rect.Y + pp.Rect.H / 2));
                    float k = U * 0.35f;
                    DrawLine(c - new Vector2(k, k), c + new Vector2(k, k), new Color(1f, 0.25f, 0.2f), 2.5f);
                    DrawLine(c - new Vector2(k, -k), c + new Vector2(k, -k), new Color(1f, 0.25f, 0.2f), 2.5f);
                }
            }
            QueueRedraw(); // akan noktalar için
        }

        // Sorunlu, üzerine gelinen ve seçili parçalar
        for (int i = 0; i < Editor.Placements.Count; i++)
        {
            var pl = Editor.Placements[i];
            var d = Editor.Def(pl.Part);
            if (d is null) continue;
            var rect = WorldRect(d, pl.Rot, new NVec(pl.X, pl.Y));
            if (!Editor.IsPlacementValid(i))
            {
                DrawRect(rect, new Color(1f, 0.2f, 0.2f, 0.35f));
                DrawRect(rect, new Color(1f, 0.25f, 0.25f), false, 1.2f);
            }
            if (i == Editor.Hover && !holding)
                DrawRect(rect.Grow(1f), new Color(1f, 0.9f, 0.4f), false, 1f);
            if (Editor.Selection.Contains(pl)) // seçili: camgöbeği dolgu + kenar
            {
                DrawRect(rect, new Color(0.35f, 0.85f, 1f, 0.22f));
                DrawRect(rect.Grow(1.5f), new Color(0.35f, 0.85f, 1f), false, 1.5f);
            }
        }

        // Alan seçimi
        if (Editor.Box is { } box)
        {
            var a = Editor.CellToWorld(box.A); var b = Editor.CellToWorld(box.B);
            var r = new Rect2(new Vector2(Mathf.Min(a.X, b.X), Mathf.Min(a.Y, b.Y)), (a - b).Abs());
            DrawRect(r, new Color(0.35f, 0.85f, 1f, 0.12f));
            DrawRect(r, new Color(0.35f, 0.85f, 1f, 0.9f), false, 1f);
        }

        // Elde taşınan parçalar
        foreach (var it in Editor.Carry)
        {
            bool ok = it.Issue is null;
            if (it.Grow is { Count: > 0 } grow) // konunca açılacak gövde kareleri
                foreach (var (gx2, gy2) in grow)
                {
                    var gr = new Rect2(Editor.CellToWorld(new NVec(gx2, gy2)), new Vector2(U, U));
                    DrawRect(gr, new Color(0.95f, 0.75f, 0.4f, 0.35f));
                    DrawRect(gr, new Color(1f, 0.85f, 0.5f), false, 1.2f);
                }
            var tint = ok ? new Color(0.45f, 1f, 0.45f, 0.75f) : new Color(1f, 0.35f, 0.35f, 0.75f);
            var grect = WorldRect(it.Def, it.Rot, it.Pos);
            var art = Logistics.IsCorridor(it.Def) || Logistics.IsQuarters(it.Def) ? null : ShipArt.Part(it.Def.Art);
            if (it.Def.Shape is not null) ShipView.DrawShapedArmor(this, grect, CellShapes.Char(it.Def.Shape, it.Rot), "", it.Def.Tier, tint);
            else if (ShipView.CodeMaterial(it.Def) is { } gmat) ShipView.DrawMaterialArmor(this, grect, gmat, tint);
            else if (art is not null)
            {
                var size = new Vector2(it.Def.Width * U, it.Def.Height * U);
                DrawSetTransform(grect.GetCenter(), Mathf.DegToRad(it.Rot), Vector2.One);
                DrawTextureRect(art.Lit.DiffuseTexture, new Rect2(-size / 2f, size).Grow(ShipArt.PadPx), false, tint);
                DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
            }
            else DrawRect(grect, tint);
            DrawRect(grect, ok ? new Color(0.3f, 1f, 0.3f) : new Color(1f, 0.25f, 0.25f), false, 1.2f);
            if (it.Def.IsGun) DrawArcOf(it.Def, it.Rot, grect.GetCenter()); // koymadan önce atış açısı
            if (!Editor.CarryIsMove && ok)
                foreach (var m in DesignTools.Mirrors(new PartPlacement(it.Def.Id, it.Pos.X, it.Pos.Y, it.Rot), hull, Editor.MirrorMode))
                    DrawRect(WorldRect(it.Def, m.Rot, new NVec(m.X, m.Y)), new Color(0.4f, 0.8f, 1f, 0.9f), false, 1f);
        }

        // Soket parıltısı (karar 247)
        if (Editor.Socket is NVec s)
        {
            var p = Editor.CellToWorld(s);
            float pulse = 0.6f + 0.4f * Mathf.Sin(Time.GetTicksMsec() * 0.01f);
            DrawCircle(p, 4.5f, new Color(1f, 0.85f, 0.3f, 0.35f * pulse));
            DrawCircle(p, 2f, new Color(1f, 0.95f, 0.6f, pulse));
        }
    }

    private void DrawArcOf(PartDef d, int rot, Vector2 c)
    {
        float len = Mathf.Clamp(d.Range * 0.12f, 3f, 9f) * U;
        if (d.Category == PartCategory.Turret)
        {
            DrawArc(c, len * 0.6f, 0, Mathf.Tau, 40, new Color(0.45f, 0.85f, 1f, 0.55f), 1.2f);
            DrawCircle(c, len * 0.6f, new Color(0.45f, 0.85f, 1f, 0.06f));
            return;
        }
        float ang = Mathf.DegToRad(rot), gim = Mathf.DegToRad(Editor.Gimbal);
        var pts = new List<Vector2> { c };
        for (int k = 0; k <= 8; k++) pts.Add(c + Vector2.FromAngle(ang - gim + 2 * gim * k / 8f) * len);
        DrawColoredPolygon(pts.ToArray(), new Color(1f, 0.6f, 0.3f, 0.18f));
        DrawLine(c, c + Vector2.FromAngle(ang - gim) * len, new Color(1f, 0.6f, 0.3f, 0.8f), 1.2f);
        DrawLine(c, c + Vector2.FromAngle(ang + gim) * len, new Color(1f, 0.6f, 0.3f, 0.8f), 1.2f);
    }

    private Rect2 WorldRect(PartDef d, int rot, NVec center)
    {
        var (w, h) = PlacedPart.Footprint(d, rot);
        var tl = Editor.CellToWorld(center - new NVec(w / 2f, h / 2f));
        return new Rect2(tl, new Vector2(w * U, h * U));
    }
}
