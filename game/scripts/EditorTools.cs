using System.Collections.Generic;
using System.Linq;
using Godot;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using NVec = System.Numerics.Vector2;

namespace Uzay.Game;

/// <summary>Elde taşınan tek parça: imleç çapasına göre konum, yön ve o anki uygunluk.</summary>
public sealed class CarryItem
{
    public required PartDef Def;
    public NVec Off;
    public int Rot;
    public NVec Pos;
    public BuildIssueCode? Issue;
    /// <summary>Konunca altına açılacak gövde kareleri (parça gövdenin dışına taşıyorsa).</summary>
    public List<(int X, int Y)>? Grow;
    /// <summary>Açılacak karenin biçimi: sıradan parçada '#', biçimli zırhta zırhın biçimi.</summary>
    public char GrowCh = '#';
}

/// <summary>
/// Atölye v2 girdisi (docs/atolye-v2.md): Cosmoteer tarzı araçlar. Parça ya da seçim tutulup sürüklenir, boşluktan sürükleyince
/// alan seçilir, parça elindeyken sürüklemek boyar, sağ sürükleme söker; grup döner, çevrilir, kopyalanır, yapıştırılır.
/// </summary>
public partial class EditorScreen
{
    // fare durumu
    private bool _lmb, _rmb, _mmb;
    private (Vector2 Screen, PartPlacement Part, NVec Cell, bool Ctrl)? _press; // parçaya basıldı, sürükleme bekleniyor
    private bool _dragCarry;      // taşıma sürükleyerek başladı: bırakınca konur
    private NVec? _boxStart;      // alan seçimi
    private bool _boxAdd;
    private bool _stroke;         // boyama/silme sürüklemesi tek geri-al adımı
    private bool _rmbCells;       // sağ sürükleme boş gövde karesinde başladı: kare söker
    private Vector2 _pan;

    private static NVec CellCenter(NVec c) => new(Mathf.Floor(c.X) + 0.5f, Mathf.Floor(c.Y) + 0.5f);

    // ------------------------------------------------------------------ kare döngüsü

    public override void _Process(double delta)
    {
        if (_demo) DemoStep(delta);
        UpdateToast(delta);

        float z = Mathf.Lerp(_camera.Zoom.X, Zooms[_zoomIndex], 1f - Mathf.Exp(-10f * (float)delta));
        _camera.Zoom = new Vector2(z, z);
        _view.SetZoom(z);

        PollMouse();
        if (Holding) UpdateCarry();
        else if (_drawHull) SetHint(Tr("EDITOR_HINT_DRAW"));
        else
        {
            _hover = _boxStart is null ? PartAt(MouseCell) : -1;
            SetHint(_hover >= 0 && Def(_parts[_hover].Part) is { } hd ? HoverLine(hd) + "\n" + Tr("EDITOR_HINT_PART") : Tr("EDITOR_HINT"));
        }
        _overlay.QueueRedraw();
    }

    private string HoverLine(PartDef d)
    {
        var bits = new List<string> { PartNames.Name(d.Id), $"{d.Width}×{d.Height}", $"{d.Mass:0.#} t" };
        if (d.PowerOutput > 0) bits.Add($"{Tr("STAT_POWER")} +{d.PowerOutput:0.#}");
        if (d.PowerDraw > 0) bits.Add($"{Tr("STAT_POWER")} -{d.PowerDraw:0.#}");
        if (d.IsGun) bits.Add($"{Tr("EDITOR_DPS")} {d.Damage * d.FireRate * Mathf.Max(1, d.Pellets):0.#}");
        if (d.Thrust > 0) bits.Add($"{Tr("EDITOR_THRUST")} {d.Thrust:0}");
        if (d.ShieldCapacity > 0) bits.Add($"{Tr("HUD_SHIELD")} {d.ShieldCapacity:0}");
        if (d.Cargo > 0) bits.Add($"{Tr("STAT_CARGO")} {d.Cargo:0}");
        bits.Add($"{PriceOf(d):0} ¢");
        return string.Join("  ·  ", bits);
    }

    /// <summary>Elde taşınanların konumunu ve uygunluğunu günceller (tek parça mıknatıslı, grup hücre adımlı).</summary>
    private void UpdateCarry()
    {
        var cell = MouseCell;
        bool magnet = !Input.IsKeyPressed(Key.Alt);
        var placed = PlacedForSnap();
        _socket = null;
        if (_carry.Count == 1)
        {
            var it = _carry[0];
            if (_grid && magnet)
            {
                // kare kare: parça tam karelere oturur
                var (w, h) = PlacedPart.Footprint(it.Def, it.Rot);
                it.Pos = new NVec(Mathf.Round(cell.X - w / 2f) + w / 2f, Mathf.Round(cell.Y - h / 2f) + h / 2f);
            }
            else
            {
                var snap = magnet ? PlacementSnapper.Snap(_hull, placed, it.Def, it.Rot, cell, _data.Build) : new SnapResult(cell, false, null);
                it.Pos = snap.Center;
                _socket = snap.Socket;
            }
            Validate(it, placed);
        }
        else
        {
            var anchor = magnet ? CellCenter(cell) : cell;
            foreach (var it in _carry)
            {
                it.Pos = anchor + it.Off;
                Validate(it, placed);
            }
        }
        int bad = _carry.Count(c => c.Issue is not null);
        if (bad > 0 && _carry.Count == 1 && _carry[0].Issue == BuildIssueCode.Overlap && ShapedClash(_carry[0], placed)) SetHint(Tr("EDITOR_HINT_SHAPE_TAKEN"));   // v0.64: kare başına tek biçim
        else if (bad > 0 && _carry.Count == 1) SetHint(Tr(new BuildIssue(_carry[0].Issue!.Value).TextKey));
        else if (bad > 0) SetHint(string.Format(Tr("EDITOR_HINT_GROUP_BAD"), bad, _carry.Count));
        else SetHint(Tr(_carry.Count == 1 ? "EDITOR_HINT_PLACE" : "EDITOR_HINT_GROUP"));
    }

    /// <summary>Reddin nedeni biçimli kare mi: eldeki ya da altındaki parça biçimli zırh.</summary>
    private static bool ShapedClash(CarryItem it, List<PlacedPart> placed)
    {
        var (w, h) = PlacedPart.Footprint(it.Def, it.Rot);
        var rect = RectF.FromCenter(it.Pos, w, h);
        return placed.Any(o => (it.Def.Shape is not null || o.Def.Shape is not null) && rect.OverlapArea(o.Rect) > 1e-4f);
    }

    /// <summary>
    /// Parçanın uygunluğu. Kare hizasındaki parça gövdenin dışına taşıyorsa hata sayılmaz: konunca altına gövde karesi açılır
    /// (kare kare gemi: gövde, parçanın gittiği yere uzar). Uygunsa sonraki parçalar onunla çakışmasın diye listeye eklenir.
    /// </summary>
    private void Validate(CarryItem it, List<PlacedPart> placed)
    {
        it.Grow = null;
        it.GrowCh = it.Def.Shape is null ? '#' : CellShapes.Char(it.Def.Shape, it.Rot);
        it.Issue = ShipBuilder.CheckPlacement(_hull, placed, it.Def, it.Pos, it.Rot, _data.Build);
        var (w, h) = PlacedPart.Footprint(it.Def, it.Rot);
        var rect = RectF.FromCenter(it.Pos, w, h);
        // biçimli zırh iç kareyi oymaz: yalnız boşluğa, biçimli kareye ya da gövdenin dış kenarındaki tam kareye konur
        bool inner = it.Def.Shape is not null && _hull.CellAt(Mathf.FloorToInt(it.Pos.X), Mathf.FloorToInt(it.Pos.Y)) == '#'
            && CustomHull.OpenEdges(_hull.Layout, Mathf.FloorToInt(it.Pos.X), Mathf.FloorToInt(it.Pos.Y)) == 0;
        if (!inner && it.Issue == BuildIssueCode.OutsideHull && _grid && Mathf.Abs(rect.X - Mathf.Round(rect.X)) < 0.01f && Mathf.Abs(rect.Y - Mathf.Round(rect.Y)) < 0.01f)
        {
            if (placed.Any(o => rect.OverlapArea(o.Rect) > _data.Build.OverlapTolerance)) it.Issue = BuildIssueCode.Overlap;
            else
            {
                it.Issue = null;
                it.Grow = new List<(int X, int Y)>();
                for (int y = 0; y < Mathf.RoundToInt(h); y++)
                    for (int x = 0; x < Mathf.RoundToInt(w); x++)
                    {
                        var c = (Mathf.RoundToInt(rect.X) + x, Mathf.RoundToInt(rect.Y) + y);
                        if (_hull.CellAt(c.Item1, c.Item2) != it.GrowCh) it.Grow.Add(c);
                    }
            }
        }
        if (it.Issue is null) placed.Add(new PlacedPart(it.Def, it.Pos.X, it.Pos.Y, it.Rot, w, h));
    }

    // ------------------------------------------------------------------ fare

    /// <summary>Tuş bırakma ve sürüklemeyi her karede izler (bırakma bir panelin üstünde olsa da kaçmaz).</summary>
    private void PollMouse()
    {
        bool l = Input.IsMouseButtonPressed(MouseButton.Left), r = Input.IsMouseButtonPressed(MouseButton.Right);
        if (_demo) { l = _lmb; r = _rmb; }
        var mouse = ScreenMouse;

        if (_press is { } pr && l && mouse.DistanceTo(pr.Screen) > 6f)
        {
            // sürükleme başladı: seçiliyse bütün seçim, değilse yalnız bu parça; Ctrl = çoğalt
            _press = null;
            var group = _sel.Contains(pr.Part) ? _sel.ToList() : new List<PartPlacement> { pr.Part };
            BeginCarry(group, pr.Cell, move: !pr.Ctrl, repeat: false);
            _dragCarry = true;
        }
        if (_lmb && l && Holding && _carryRepeat && !_dragCarry && !_drawHull) { UpdateCarry(); TryPlace(quiet: true); } // sürükleyerek boya
        if (_rmb && r && !Holding && !_drawHull) { if (_rmbCells) EraseCell(MouseCell); else EraseAt(MouseCell); }

        if (_lmb && !l) PollRelease();
        if (_rmb && !r) { _stroke = false; _rmbCells = false; }
        if (!_demo) { _lmb = l; _rmb = r; }
    }

    private Vector2 ScreenMouse => _demoMouse is { } dm ? CellToWorld(dm) * _camera.Zoom.X : GetViewport().GetMousePosition();

    /// <summary>Sol tuş bırakıldı: tık seçimi, sürükle-bırak, alan seçimi.</summary>
    private void PollRelease()
    {
        {
            if (_press is { } click)
            {
                // sürüklemeden bırakıldı: seç
                if (Input.IsKeyPressed(Key.Shift)) { if (!_sel.Remove(click.Part)) _sel.Add(click.Part); }
                else { _sel.Clear(); _sel.Add(click.Part); }
                _status.Text = string.Format(Tr("EDITOR_SELECTED"), _sel.Count);
                _press = null;
            }
            if (_dragCarry) { _dragCarry = false; if (Holding) { UpdateCarry(); TryPlace(quiet: false); } }
            if (_boxStart is { } bs) { FinishBox(bs, MouseCell); _boxStart = null; }
            _stroke = false;
        }
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (_drawHull && e is InputEventMouseButton { Pressed: false })
        {
            if (_rectStart is { } rs) { PaintBrush(_rectOn, rs.X, rs.Y); _rectStart = null; _overlay.QueueRedraw(); }
            _paint = -1;
        }
        if (_drawHull && _paint >= 0 && e is InputEventMouseMotion) PaintCell(_paint == 1);
        if (e is InputEventMouseMotion mm && _mmb)
        {
            _camera.Position -= mm.Relative / _camera.Zoom.X; // orta tuşla kaydır
            return;
        }
        if (e is InputEventMouseButton { ButtonIndex: MouseButton.Middle } mid)
        {
            // orta tık: damlalık; basılı sürükle: kaydır
            if (mid.Pressed) { _mmb = true; _pan = mid.Position; }
            else { _mmb = false; if (mid.Position.DistanceTo(_pan) < 5f) Eyedrop(); }
            return;
        }
        if (e is InputEventMouseButton { Pressed: true } mb)
        {
            switch (mb.ButtonIndex)
            {
                // parça elindeyken tekerlek döndürür (görev 266); Ctrl+tekerlek her zaman yakınlaştırır
                case MouseButton.WheelUp when Holding && !mb.CtrlPressed: RotateCarry(-1); break;
                case MouseButton.WheelDown when Holding && !mb.CtrlPressed: RotateCarry(1); break;
                case MouseButton.WheelUp: _zoomIndex = Mathf.Max(0, _zoomIndex - 1); break;
                case MouseButton.WheelDown: _zoomIndex = Mathf.Min(Zooms.Length - 1, _zoomIndex + 1); break;
                case MouseButton.Left or MouseButton.Right when _drawHull && mb.ShiftPressed:
                    _rectStart = (Mathf.FloorToInt(MouseCell.X), Mathf.FloorToInt(MouseCell.Y)); _rectOn = mb.ButtonIndex == MouseButton.Left; break;
                case MouseButton.Left when _drawHull: _paint = 1; PaintCell(true); break;
                case MouseButton.Right when _drawHull: _paint = 0; PaintCell(false); break;
                case MouseButton.Left when mb.AltPressed && !Holding: Eyedrop(); break;
                case MouseButton.Left: _lmb = true; LeftPress(mb.ShiftPressed, mb.CtrlPressed); break;
                case MouseButton.Right: _rmb = true; RightPress(); break;
            }
            return;
        }
        if (e is InputEventKey { Pressed: true, Echo: false } k)
        {
            if (GetViewport().GuiGetFocusOwner() is LineEdit) return;
            if (k.CtrlPressed)
            {
                if (k.Keycode == Key.A) { _sel.Clear(); _sel.AddRange(_parts); _status.Text = string.Format(Tr("EDITOR_SELECTED"), _sel.Count); }
                else if (k.Keycode == Key.C) CopySelection();
                else if (k.Keycode == Key.X) CutSelection();
                else if (k.Keycode == Key.V) Paste();
                else if (k.Keycode == Key.D) Duplicate();
                else if (k.Keycode == Key.Z && !k.ShiftPressed) Undo();
                else if (k.Keycode == Key.Y || (k.Keycode == Key.Z && k.ShiftPressed)) Redo();
                return;
            }
            if (k.Keycode >= Key.Key1 && k.Keycode <= Key.Key9) { SelectCategory((int)(k.Keycode - Key.Key1) + 1); return; }
            switch (k.Keycode)
            {
                case Key.Key0: SelectCategory(0); break;
                case Key.H: _drawBtn.ButtonPressed = !_drawBtn.ButtonPressed; break;
                case Key.T: { int f = _brushShape == '#' ? 0 : 1 + CellShapes.Family(_brushShape); f = (f + 1) % 5; SetBrushShape(f == 0 ? '#' : CellShapes.Char(f - 1, _brushShape == '#' ? 0 : CellShapes.Orient(_brushShape))); if (!_drawHull) _drawBtn.ButtonPressed = true; break; }
                case Key.K: PickCorridor(); break;
                case Key.M: SetMirror((_mirrorMode + 1) % 4); break;
                case Key.G: _gridBtn.ButtonPressed = !_gridBtn.ButtonPressed; break;
                case Key.F1: ShowGuide(!(_guide?.Visible ?? false)); break;
                case Key.Q: Rotate(-1); break;
                case Key.E or Key.R: Rotate(1); break;
                case Key.F: Flip(); break;
                case Key.Home: _camera.Position = Vector2.Zero; _fitFor = new Vector2I(-1, -1); FitZoom(); break;
                case Key.Escape: CancelGhost(); _sel.Clear(); break;
                case Key.Delete or Key.Backspace when _sel.Count > 0: DeleteSelection(); break;
                case Key.Delete or Key.Backspace when _hover >= 0: StrokeRemember(); _stroke = false; RemoveAt(_hover); break;
                case Key.U when _sel.Count > 0 || _hover >= 0: UpgradeParts(); break;
                case Key.F5: FlyTest(); break;
                case Key.F6: TestFight(); break;
            }
        }
    }

    private void LeftPress(bool shift, bool ctrl)
    {
        if (Holding)
        {
            if (_carryRepeat) _stroke = false; // her basış ayrı geri-al adımı; sürükleme aynı adım
            TryPlace(quiet: false);
            return;
        }
        var cell = MouseCell;
        int i = PartAt(cell);
        if (i >= 0) _press = (ScreenMouse, _parts[i], cell, ctrl);
        else { _boxStart = cell; _boxAdd = shift; }
    }

    private void RightPress()
    {
        if (Holding) { CancelGhost(); _rmb = false; return; }
        _stroke = false;
        // boş gövde karesinde başlayan sağ sürükleme kare söker; parçada başlayan parça söker
        var c = MouseCell;
        _rmbCells = PartAt(c) < 0 && _hull.IsCell(Mathf.FloorToInt(c.X), Mathf.FloorToInt(c.Y));
        if (_rmbCells) EraseCell(c); else EraseAt(c);
    }

    /// <summary>Üstünde parça olmayan gövde karesini söker (tek geri-al adımı sürükleme boyunca).</summary>
    private void EraseCell(NVec cell)
    {
        int x = Mathf.FloorToInt(cell.X), y = Mathf.FloorToInt(cell.Y);
        if (!_hull.IsCell(x, y)) return;
        var one = new RectF(x, y, 1, 1);
        foreach (var p in _parts)
        {
            if (Def(p.Part) is not { } d) continue;
            var (w, h) = PlacedPart.Footprint(d, p.Rot);
            if (RectF.FromCenter(new NVec(p.X, p.Y), w, h).OverlapArea(one) > 0.02f) return;
        }
        bool first = !_stroke;
        if (PaintCells(MirrorCells(new List<(int X, int Y)> { (x, y) }), false, remember: first)) _stroke = true;
    }

    /// <summary>Eski tek tık davranışı (demo ve testler): eldekini koy.</summary>
    private void LeftClick() { if (Holding) { UpdateCarry(); TryPlace(false); } }

    private void FinishBox(NVec a, NVec b)
    {
        float x0 = Mathf.Min(a.X, b.X), x1 = Mathf.Max(a.X, b.X), y0 = Mathf.Min(a.Y, b.Y), y1 = Mathf.Max(a.Y, b.Y);
        if (!_boxAdd) _sel.Clear();
        if (x1 - x0 < 0.2f && y1 - y0 < 0.2f) return; // boşluğa tık: seçimi bırak
        var box = new RectF(x0, y0, x1 - x0, y1 - y0);
        foreach (var p in _parts)
        {
            if (Def(p.Part) is not { } d || _sel.Contains(p)) continue;
            var (w, h) = PlacedPart.Footprint(d, p.Rot);
            if (RectF.FromCenter(new NVec(p.X, p.Y), w, h).OverlapArea(box) > 0.02f) _sel.Add(p);
        }
        _status.Text = string.Format(Tr("EDITOR_SELECTED"), _sel.Count);
    }

    // ------------------------------------------------------------------ taşıma / koyma

    private void StrokeRemember()
    {
        if (_stroke) return;
        Remember();
        _stroke = true;
    }

    /// <summary>Verilen yerleşimleri ele alır. move: gemiden kaldırılır (iptalde geri döner); değilse kopya.</summary>
    private void BeginCarry(List<PartPlacement> group, NVec grab, bool move, bool repeat)
    {
        DropCarry();
        group = group.Where(p => Def(p.Part) is not null).ToList();
        if (group.Count == 0) return;
        if (move)
        {
            Remember();
            foreach (var p in group) _parts.Remove(p);
            _carryOrigin = group;
        }
        var anchor = group.Count == 1 ? new NVec(group[0].X, group[0].Y) : CellCenter(grab);
        foreach (var p in group)
            _carry.Add(new CarryItem { Def = Def(p.Part)!, Off = new NVec(p.X, p.Y) - anchor, Rot = p.Rot });
        _carryRepeat = repeat;
        _sel.Clear();
        Rebuild();
    }

    /// <summary>Eldekileri gemiye koyar. Taşımada hepsi sığmalı; palet/yapıştırmada sığanlar konur.</summary>
    private bool TryPlace(bool quiet)
    {
        if (!Holding) return false;
        bool move = _carryOrigin is not null;
        // gövdenin dışına taşan parçaların altına kare aç (ayna açıksa karşı tarafa da)
        var need = _carry.Where(c => c.Issue is null && c.Grow is { Count: > 0 }).SelectMany(c => c.Grow!.Select(g => (g.X, g.Y, C: c.GrowCh)))
            .GroupBy(g => (g.X, g.Y)).Select(g => g.First()).ToList();
        if (need.Count > 0 && (!move || _carry.All(c => c.Issue is null)))
        {
            if (!move) { need = MirrorShaped(need); StrokeRemember(); }
            if (!PaintShaped(need, remember: false)) { if (!quiet) AudioDirector.Ui("ui_error"); return false; }
            var placedNow = PlacedForSnap();
            foreach (var c in _carry) { c.Pos += _lastShift; Validate(c, placedNow); }
            if (_carry.Any(c => c.Grow is { Count: > 0 })) return false;
        }
        var ok = _carry.Where(c => c.Issue is null).ToList();
        if (ok.Count == 0 || (move && ok.Count < _carry.Count))
        {
            if (!quiet) { _status.Text = Tr(move ? "EDITOR_MOVE_BLOCKED" : "EDITOR_PLACE_BLOCKED"); AudioDirector.Ui("ui_error"); }
            return false;
        }
        if (!move) StrokeRemember();
        var added = new List<PartPlacement>();
        int skipped = 0;
        foreach (var c in ok)
        {
            if (!move && Available(c.Def.Id) <= 0) { skipped++; continue; }
            var pl = new PartPlacement(c.Def.Id, Round(c.Pos.X), Round(c.Pos.Y), c.Rot);
            _parts.Add(pl); added.Add(pl);
            if (move) continue;
            foreach (var m in DesignTools.Mirrors(pl, _hull, _mirrorMode))
            {
                if (Available(c.Def.Id) <= 0) break;
                if (ShipBuilder.CheckPlacement(_hull, PlacedForSnap(), c.Def, new NVec(m.X, m.Y), m.Rot, _data.Build) is null) { _parts.Add(m); added.Add(m); }
            }
        }
        if (added.Count == 0) { if (!quiet) _status.Text = Tr("EDITOR_NO_STOCK"); return false; }
        if (!quiet) AudioDirector.Ui("ui_click");
        if (move || !_carryRepeat)
        {
            DropCarry();
            _sel.Clear(); _sel.AddRange(added);
        }
        else if (_carry.Count == 1 && Available(_carry[0].Def.Id) <= 0) DropCarry(); // eldeki bitti
        if (skipped > 0) _status.Text = string.Format(Tr("EDITOR_PASTED"), added.Count, added.Count + skipped);
        Rebuild();
        return true;
    }

    /// <summary>Eli boşaltır (geri koymadan).</summary>
    private void DropCarry()
    {
        _carry.Clear();
        _carryOrigin = null;
        _carryRepeat = false;
        _dragCarry = false;
        _socket = null;
        DeselectPalette();
    }

    /// <summary>Esc / sağ tık: taşınan parçalar eski yerine döner, paletten alınan bırakılır.</summary>
    private void CancelGhost()
    {
        bool had = Holding;
        if (_carryOrigin is not null) _parts.AddRange(_carryOrigin);
        DropCarry();
        _press = null; _boxStart = null;
        if (had && _build is not null) Rebuild();
    }

    private void PickPart(PartDef def)
    {
        CancelGhost();
        if (Available(def.Id) <= 0)
        {
            _status.Text = Tr(_career && Session.Sim is { } s && Uzay.Sim.World.Research.PartLocked(s, def.Id) ? "EDITOR_PART_LOCKED" : "EDITOR_NO_STOCK");
            AudioDirector.Ui("ui_error");
            return;
        }
        _carry.Add(new CarryItem { Def = def, Rot = 0 });
        _carryRepeat = true;
        _sel.Clear();
        MarkPalette(def);
    }

    /// <summary>Damlalık: imlecin altındaki parçanın aynısını aynı yönle ele al.</summary>
    private void Eyedrop()
    {
        int i = PartAt(MouseCell);
        if (i < 0 || Def(_parts[i].Part) is not { } d) return;
        int rot = _parts[i].Rot;
        PickPart(d);
        if (Holding) _carry[0].Rot = rot;
    }

    // ------------------------------------------------------------------ döndür / çevir

    private void RotateGhost(int deg) => RotateCarry(deg / 90);

    private void RotateCarry(int steps)
    {
        steps = ((steps % 4) + 4) % 4;
        foreach (var c in _carry)
        {
            for (int k = 0; k < steps; k++) c.Off = new NVec(-c.Off.Y, c.Off.X);
            c.Rot = (c.Rot + 90 * steps) % 360;
        }
    }

    /// <summary>R/Q/E: eldeki grubu döndür; el boşsa seçili (ya da imlecin altındaki) parçaları yerinde döndür.</summary>
    private void Rotate(int steps)
    {
        if (_drawHull) { SetBrushShape(CellShapes.Rotate(_brushShape, steps)); return; } // gövde fırçasının biçimini döndür
        if (Holding) { RotateCarry(steps); return; }
        TransformInPlace(g => DesignTools.RotateGroup(g, Pivot(g), steps));
    }

    /// <summary>F: borda aynası (üst ↔ alt).</summary>
    private void Flip()
    {
        if (_drawHull) { SetBrushShape(CellShapes.FlipY(_brushShape)); return; }
        if (Holding)
        {
            foreach (var c in _carry) { c.Off = new NVec(c.Off.X, -c.Off.Y); c.Rot = DesignTools.FlipRot(c.Def.Id, c.Rot, vertical: true); }
            return;
        }
        TransformInPlace(g => DesignTools.FlipGroup(g, Pivot(g)));
    }

    private static NVec Pivot(List<PartPlacement> g) =>
        g.Count == 1 ? new NVec(g[0].X, g[0].Y) : CellCenter(new NVec(g.Average(p => p.X), g.Average(p => p.Y)));

    private void TransformInPlace(System.Func<List<PartPlacement>, List<PartPlacement>> f)
    {
        var src = _sel.Count > 0 ? _sel.ToList() : _hover >= 0 ? new List<PartPlacement> { _parts[_hover] } : new();
        if (src.Count == 0) return;
        var moved = f(src).Select(p => p with { X = Round(p.X), Y = Round(p.Y) }).ToList();
        var rest = _parts.Where(p => !src.Contains(p)).ToList();
        var placed = new List<PlacedPart>();
        foreach (var p in rest.Concat(moved))
        {
            var d = Def(p.Part);
            if (d is null) continue;
            bool isNew = moved.Contains(p) && !rest.Contains(p);
            if (isNew && ShipBuilder.CheckPlacement(_hull, placed, d, new NVec(p.X, p.Y), p.Rot, _data.Build) is not null)
            {
                // yerinde sığmıyor: grubu ele ver, oyuncu yer bulsun
                BeginCarry(src, Pivot(src), move: true, repeat: false);
                foreach (var (c, m) in _carry.Zip(moved)) { c.Rot = m.Rot; c.Off = new NVec(m.X, m.Y) - Pivot(src); }
                _status.Text = Tr("EDITOR_ROTATE_CARRY");
                return;
            }
            var (w, h) = PlacedPart.Footprint(d, p.Rot);
            placed.Add(new PlacedPart(d, p.X, p.Y, p.Rot, w, h));
        }
        Remember();
        _parts.Clear();
        _parts.AddRange(rest);
        _parts.AddRange(moved);
        _sel.Clear(); _sel.AddRange(moved);
        Rebuild();
    }

    // ------------------------------------------------------------------ seçim / pano / silme

    private List<PartPlacement> Targets() =>
        _sel.Count > 0 ? _sel.ToList() : _hover >= 0 && _hover < _parts.Count ? new List<PartPlacement> { _parts[_hover] } : new();

    private void CopySelection()
    {
        var src = Targets();
        if (src.Count == 0) { _status.Text = Tr("EDITOR_COPY_NONE"); return; }
        _clip = src;
        _status.Text = string.Format(Tr("EDITOR_COPIED"), _clip.Count);
    }

    private void CutSelection()
    {
        var src = Targets();
        if (src.Count == 0) { _status.Text = Tr("EDITOR_COPY_NONE"); return; }
        _clip = src;
        _sel.Clear(); _sel.AddRange(src);
        DeleteSelection();
    }

    /// <summary>Panodaki grup ele gelir ve imleçle gezer; tıkladıkça damga gibi basılır (Esc bırakır).</summary>
    private void Paste()
    {
        if (_clip.Count == 0) { _status.Text = Tr("EDITOR_PASTE_EMPTY"); return; }
        CancelGhost();
        BeginCarry(_clip.ToList(), new NVec(_clip.Average(p => p.X), _clip.Average(p => p.Y)), move: false, repeat: true);
        _status.Text = string.Format(Tr("EDITOR_PASTE_CARRY"), _clip.Count);
    }

    private void Duplicate()
    {
        var src = Targets();
        if (src.Count == 0) { _status.Text = Tr("EDITOR_COPY_NONE"); return; }
        _clip = src;
        Paste();
    }

    private void DeleteSelection()
    {
        if (_sel.Count == 0) return;
        Remember();
        foreach (var x in _sel) _parts.Remove(x);
        _status.Text = string.Format(Tr("EDITOR_DELETED"), _sel.Count);
        _sel.Clear();
        _hover = -1;
        Rebuild();
    }

    private static float Round(float v) => Mathf.Round(v * 1000f) / 1000f;

    /// <summary>Sağ tık / sağ sürükleme: imlecin altındaki parçayı (ve ayna eşlerini) söker. Sürükleme tek geri-al adımı.</summary>
    private void EraseAt(NVec cell)
    {
        int i = PartAt(cell);
        if (i < 0) return;
        StrokeRemember();
        RemoveAt(i);
    }

    private void RemoveAt(int i)
    {
        var removed = _parts[i];
        _parts.RemoveAt(i);
        _sel.Remove(removed);
        foreach (var m in DesignTools.Mirrors(removed, _hull, _mirrorMode))
        {
            int j = _parts.FindIndex(p => p.Part == m.Part && Mathf.Abs(p.X - m.X) < 0.05f && Mathf.Abs(p.Y - m.Y) < 0.05f);
            if (j >= 0) _parts.RemoveAt(j);
        }
        _hover = -1;
        Rebuild();
    }

    /// <summary>Atölyede parça yükseltme (görev 371): U ile seçili ya da fare altındaki parçalar bir üst açık kademeye.</summary>
    private void UpgradeParts()
    {
        var targets = Targets();
        var sim = Session.Sim ?? new Uzay.Sim.Simulation(_data.Flight, _data.Combat) { };
        if (Session.Sim is null) sim.Mech.ResearchAll = true;
        int n = 0; float cost = 0;
        Remember();
        foreach (var t in targets)
        {
            int i = _parts.IndexOf(t);
            if (i < 0 || !_data.Catalog.Parts.TryGetValue(t.Part, out var def) || Uzay.Sim.World.Upgrades.Next(sim, _data.Catalog, def) is not { } next) continue;
            if (Available(next.Id) <= 0) continue;
            _parts[i] = t with { Part = next.Id };
            cost += PriceOf(next) - def.Price;
            n++;
        }
        _sel.Clear();
        _status.Text = n > 0 ? string.Format(Tr("EDITOR_UPGRADED"), n, cost) : Tr("EDITOR_UPGRADE_NONE");
        AudioDirector.Ui(n > 0 ? "ui_confirm" : "ui_error");
        Rebuild();
    }

    private void SetMirror(int mode)
    {
        _mirrorMode = mode;
        if (_mirrorPick is not null && _mirrorPick.Selected != mode) _mirrorPick.Select(mode);
        _status.Text = Tr("EDITOR_MIRROR_" + mode);
        _overlay.QueueRedraw();
    }

    /// <summary>"--editor-group": alan seçimi ve grup taşımayı gösterir (bulutta görsel kontrol).</summary>
    private void DemoGroup()
    {
        var pick = _parts.OrderBy(p => p.X).Take(4).ToList();
        _sel.AddRange(pick);
        BeginCarry(pick, new NVec(pick.Average(p => p.X), pick.Average(p => p.Y)), move: false, repeat: true);
        _demoMouse = new NVec(_hull.Width * 0.62f, _hull.Height * 0.5f);
        _demoStill = true;
    }
}
