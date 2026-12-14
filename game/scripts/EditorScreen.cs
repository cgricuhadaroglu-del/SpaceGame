using System.Collections.Generic;
using System.Linq;
using Godot;
using Uzay.Sim;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using NVec = System.Numerics.Vector2;

namespace Uzay.Game;

/// <summary>
/// Gemi editörü (dikey dilim adım 4): atölye masası, tamamen serbest yerleşim + soket/mıknatıs,
/// yeşil/kırmızı gösterge, canlı istatistik, JSON şablon kaydı, test uçuşu.
/// Kurallar Uzay.Sim içinde (ShipBuilder, PlacementSnapper); burası girdi ve çizim.
/// </summary>
public partial class EditorScreen : Node2D
{
    private const float U = Units.PixelsPerUnit;
    private static readonly float[] Zooms = { 4.5f, 3.4f, 2.6f, 1.9f, 1.4f, 1.0f, 0.7f };

    private GameData _data = null!;
    private HullDef _hull = null!;
    private readonly List<PartPlacement> _parts = new();
    private string _name = "";
    private BuildResult _build = null!;

    // yerleştirilmek üzere tutulan parça
    private PartDef? _ghost;
    private int _ghostRot;
    private PartPlacement? _moving;        // taşınan parçanın eski hali (iptalde geri konur)
    private SnapResult _snap;
    private BuildIssueCode? _ghostIssue;
    private int _hover = -1;
    // çoklu seçim ve pano (görev 184): Shift+tık seç, Ctrl+A hepsi, Ctrl+C kopyala, Ctrl+V imlece yapıştır, Delete sil
    private readonly List<PartPlacement> _sel = new();
    private List<PartPlacement> _clip = new();

    private Camera2D _camera = null!;
    private ShipView _view = null!;
    private EditorOverlay _overlay = null!;
    private int _zoomIndex = 1;

    // arayüz
    private ItemList _partList = null!;
    private OptionButton _categoryFilter = null!;
    private LineEdit _search = null!; // parça arama (görev 220)
    private OptionButton _tierFilter = null!; // kademe süzgeci (görev 301)
    private OptionButton _variantFilter = null!; // varyant süzgeci (C7): 0 temel, 1 tümü, 2+ tek varyant
    private readonly List<string> _variantIds = new();
    private CheckBox _onlyUsable = null!; // yalnız kullanılabilir (görev 316)
    private CheckButton _arcsBtn = null!; // atış açıları (görev 222)
    private CheckButton _crewBtn = null!; // tayfa yolları + kapılar + müdahale (iç düzen, Cosmoteer)
    private bool _crewLayer = true;
    private StanceDef _stance = StanceDef.Default; // savaş duruşu tasarımla kaydedilir (GAP 2)
    private OptionButton _stanceDist = null!, _stanceFace = null!;
    private CheckBox _stanceOrbit = null!;
    private bool _arcs;
    private ShipStats? _origStats; // mevcut gemiyle kıyas (görev 221)
    private OptionButton _hullPicker = null!;
    private OptionButton _loadPicker = null!;
    private LineEdit _nameEdit = null!;
    private Label _statsLabel = null!;
    private ProgressBar _massBar = null!;
    private ProgressBar _powerBar = null!;
    private RichTextLabel _issues = null!;
    private Label _hint = null!;
    private Label _status = null!;
    private readonly List<PartDef> _listedParts = new();

    // kariyer: parçalar envanterden gelir (Session.Sim); kum havuzunda sınırsız
    private bool _career;
    private readonly Dictionary<string, int> _stock = new();
    private HullDef? _origHull;
    private Label _careerLabel = null!;

    // 8. tur kolaylıkları (görev 155-161)
    private readonly EditHistory<(HullDef Hull, List<PartPlacement> Parts)> _history = new();
    private bool _mirror;
    private bool _grid = true;
    private Button _undoBtn = null!, _redoBtn = null!, _flyBtn = null!;
    private CheckButton _mirrorBtn = null!, _gridBtn = null!, _drawBtn = null!;
    private bool _drawHull;
    private int _paint = -1; // sürükleyerek çizim: 1 ekle, 0 sil
    private int _brush = 1; // fırça boyu (1-3)
    private (int X, int Y)? _rectStart; // Shift+sürükle: dikdörtgen
    private bool _rectOn;
    private PanelContainer? _guide;
    private const string GuideSeenFile = "user://editor_guide_seen";

    private bool _demo;
    private double _demoTime;
    private NVec? _demoMouse;

    public override void _Ready()
    {
        _data = GameData.Load();
        Session.Data = _data;
        SetupCareer();
        _demo = OS.GetCmdlineUserArgs().Contains("--editor-demo");
        if (OS.GetCmdlineUserArgs().Contains("--card-demo")) Callable.From(() => { _ = Export(); }).CallDeferred(); // bulutta görsel kontrol

        var bgLayer = new CanvasLayer { Layer = -1 };
        AddChild(bgLayer);
        bgLayer.AddChild(new WorkshopTable());

        _camera = new Camera2D { Zoom = Vector2.One * Zooms[_zoomIndex], Offset = new Vector2(-30, 0) };
        AddChild(_camera);

        AddChild(new DirectionalLight2D { Rotation = 0.785f, Color = new Color(1f, 0.92f, 0.8f), Energy = 0.55f, Height = 0.35f });
        AddChild(new CanvasModulate { Color = new Color(0.85f, 0.83f, 0.8f) });

        _view = new ShipView { Name = "Preview" };
        AddChild(_view);
        _overlay = new EditorOverlay { Editor = this, ZIndex = 5 };
        AddChild(_overlay);

        BuildUi();

        var start = Session.EditBlueprint ?? _data.Blueprints.FirstOrDefault();
        Session.EditBlueprint = null;
        if (start is not null) LoadBlueprint(start);
        else NewDesign(PlayerHulls.First());
        _history.Clear();
        UpdateUndoButtons();
        if (!_demo && !FileAccess.FileExists(GuideSeenFile)) ShowGuide(true);
    }

    // ------------------------------------------------------------------ geri al / yinele (görev 155)

    private (HullDef, List<PartPlacement>) Snapshot() => (_hull, _parts.ToList());

    /// <summary>Değişiklikten hemen önce çağrılır.</summary>
    private void Remember()
    {
        if (_hull is null) return;
        _history.Push(Snapshot());
        UpdateUndoButtons();
    }

    private void Restore((HullDef Hull, List<PartPlacement> Parts) st)
    {
        _moving = null;
        _ghost = null;
        _partList.DeselectAll();
        _hull = st.Hull;
        _parts.Clear();
        _parts.AddRange(st.Parts);
        SelectHullInPicker();
        Rebuild();
        UpdateUndoButtons();
    }

    private void Undo()
    {
        if (_moving is not null) CancelGhost();
        if (!_history.CanUndo) { _status.Text = Tr("EDITOR_NOTHING_UNDO"); return; }
        Restore(_history.Undo(Snapshot()));
    }

    private void Redo()
    {
        if (!_history.CanRedo) return;
        Restore(_history.Redo(Snapshot()));
    }

    private void UpdateUndoButtons()
    {
        if (_undoBtn is null) return;
        _undoBtn.Disabled = !_history.CanUndo;
        _redoBtn.Disabled = !_history.CanRedo;
    }

    // ------------------------------------------------------------------ eksikleri tamamla (görev 161)

    private void CompleteMissing()
    {
        CancelGhost();
        var (parts, added) = DesignTools.Complete(CurrentBlueprint(), _data.Catalog, _data.Build,
            id => Available(id) > 0);
        if (added.Count == 0) { _status.Text = Tr("EDITOR_COMPLETE_NONE"); return; }
        Remember();
        _parts.Clear();
        _parts.AddRange(parts);
        Rebuild();
        _status.Text = string.Format(Tr("EDITOR_COMPLETED"),
            string.Join(", ", added.Select(id => PartNames.Name(id))));
    }

    private void AutoFillRole(string role)
    {
        CancelGhost();
        var (parts, added) = DesignTools.AutoFill(CurrentBlueprint(), _data.Catalog, role, _data.Build, id => Available(id) > 0);
        if (added.Count == 0) { _status.Text = Tr("EDITOR_AUTOFILL_NONE"); AudioDirector.Ui("ui_error"); return; }
        parts = Uzay.Sim.World.Interior.OpenDoors(CurrentBlueprint() with { Parts = parts }, _data.Catalog, _data.Build).Parts; // otomatik doldurma zırh duvarı örmesin
        Remember();
        _parts.Clear();
        _parts.AddRange(parts);
        Rebuild();
        _status.Text = string.Format(Tr("EDITOR_AUTOFILLED"), added.Count, Tr("AUTO_ROLE_" + role.ToUpperInvariant()));
        AudioDirector.Ui("ui_confirm");
    }

    /// <summary>Kapı aç (iç düzen): zırhın kestiği silahlara en kısa geçidi açar; zırh hücreleri Zırh Kapısı olur.</summary>
    private void OpenDoors()
    {
        var (parts, n) = Uzay.Sim.World.Interior.OpenDoors(CurrentBlueprint(), _data.Catalog, _data.Build);
        if (n == 0) { _status.Text = Tr("EDITOR_DOORS_NONE"); return; }
        Remember();
        _parts.Clear();
        _parts.AddRange(parts);
        Rebuild();
        _status.Text = string.Format(Tr("EDITOR_DOORS_OPENED"), n);
        AudioDirector.Ui("ui_confirm");
    }

    /// <summary>Gücü dengele (görev 404): reaktörleri zincirde yükselt, yetmezse boş yere reaktör ekle.</summary>
    private void BalancePower()
    {
        CancelGhost();
        if (_build.Design is not { } d0 || d0.Stats.PowerBalance >= 0) { _status.Text = Tr("EDITOR_POWER_OK"); return; }
        var sim = Session.Sim ?? new Uzay.Sim.Simulation(_data.Flight, _data.Combat);
        if (Session.Sim is null) sim.Mech.ResearchAll = true;
        Remember();
        int up = 0;
        for (int i = 0; i < _parts.Count; i++)
        {
            if (!_data.Catalog.Parts.TryGetValue(_parts[i].Part, out var def) || def.Category != PartCategory.Reactor) continue;
            var cur = def;
            while (Uzay.Sim.World.Upgrades.Next(sim, _data.Catalog, cur) is { } next && next.PowerOutput > cur.PowerOutput && Available(next.Id) > 0) cur = next;
            if (cur != def) { _parts[i] = _parts[i] with { Part = cur.Id }; up++; }
        }
        Rebuild();
        var added = new List<string>();
        if (_build.Design is { } d1 && d1.Stats.PowerBalance < 0)
        {
            var (parts, add) = DesignTools.Complete(CurrentBlueprint(), _data.Catalog, _data.Build, id => Available(id) > 0);
            if (add.Count > 0) { _parts.Clear(); _parts.AddRange(parts); added = add; Rebuild(); }
        }
        bool ok = _build.Design is { } d2 && d2.Stats.PowerBalance >= 0;
        _status.Text = string.Format(Tr(ok ? "EDITOR_POWER_BALANCED" : "EDITOR_POWER_STILL_SHORT"), up, added.Count);
        AudioDirector.Ui(ok ? "ui_confirm" : "ui_error");
    }

    // ------------------------------------------------------------------ rehber (görev 160)

    private void ShowGuide(bool show)
    {
        if (_guide is not null) _guide.Visible = show;
        if (!show)
        {
            using var f = FileAccess.Open(GuideSeenFile, FileAccess.ModeFlags.Write);
            f?.StoreString("1");
        }
    }

    // ------------------------------------------------------------------ kariyer envanteri

    /// <summary>
    /// Kariyerde kullanılabilir parça = envanter + şu anki gemideki parçalar. Gövde değişimi:
    /// yeni gövde fiyatı − eski gövdenin geri satış değeri (varsayım; gövde pazarı sonra).
    /// </summary>
    private void SetupCareer()
    {
        var sim = Session.Sim;
        _career = sim is not null && !Session.Sandbox;
        _stock.Clear();
        if (!_career || sim is null) return;
        foreach (var (id, n) in sim.Inventory) _stock[id] = n;
        if (sim.PlayerShip is { } ship)
        {
            foreach (var pp in ship.Design.Blueprint.Parts)
                _stock[pp.Part] = _stock.GetValueOrDefault(pp.Part) + 1;
            _origHull = ship.Design.Hull;
            _origStats = ship.Design.Stats;
        }
    }

    private int Used(string id) => _parts.Count(p => p.Part == id) + (_moving?.Part == id ? 1 : 0);
    private int Available(string id) => _career ? _stock.GetValueOrDefault(id) - Used(id) : int.MaxValue;

    /// <summary>Atölyede seçilebilen gövdeler (NPC gövdeleri hariç).</summary>
    private System.Collections.Generic.List<HullDef> PlayerHulls => _data.Catalog.Hulls.Values
        .Where(h => !h.NpcOnly && (!Session.Demo || Uzay.Sim.World.DemoMode.Hulls.Contains(h.Id))).ToList();

    private float HullCost =>
        !_career || _origHull is null || _origHull.Id == _hull.Id
            ? 0
            : _hull.Price - _origHull.Price * (Session.Sim?.Economy.PartResale ?? 0.5f);

    private List<string> Shortages() => !_career
        ? new List<string>()
        : _parts.Select(p => p.Part).Distinct().Where(id => Available(id) < 0).ToList();

    // ------------------------------------------------------------------ şablon

    private void NewDesign(HullDef hull)
    {
        Remember();
        _hull = hull;
        _parts.Clear();
        _name = Tr("EDITOR_NEW_NAME");
        _nameEdit.Text = _name;
        _look = null;
        SetStance(StanceDef.Default);
        SelectHullInPicker();
        CancelGhost();
        Rebuild();
    }

    private void LoadBlueprint(Blueprint bp)
    {
        if (!_data.Catalog.Hulls.TryGetValue(bp.Hull, out var hull)) return;
        Remember();
        _hull = bp.Shape is { Length: > 0 } sh ? CustomHull.Make(hull, sh) : hull;
        _parts.Clear();
        _parts.AddRange(bp.Parts);
        _name = string.IsNullOrEmpty(bp.NameKey) ? bp.Id : Tr(bp.NameKey);
        _nameEdit.Text = _name;
        _look = bp.Look;
        SetStance(bp.Stance ?? StanceDef.Default);
        SelectHullInPicker();
        CancelGhost();
        Rebuild();
    }

    private Blueprint CurrentBlueprint()
    {
        string id = MakeId(_name);
        return new Blueprint { Id = id, NameKey = _name, Hull = _hull.Id, Parts = _parts.ToList(), Shape = _hull.Custom ? _hull.Layout : null,
            Stance = _stance.Equals(StanceDef.Default) ? null : _stance, Look = _look };
    }

    private string? _look;

    /// <summary>Duruş denetimlerini tasarımın duruşuna getirir.</summary>
    private void SetStance(StanceDef st)
    {
        _stance = st;
        if (_stanceDist is null) return;
        _stanceDist.Select(System.Math.Clamp(st.Distance, 0, 2));
        _stanceFace.Select(System.Math.Clamp(st.Facing, 0, 2));
        _stanceOrbit.SetPressedNoSignal(st.Orbit);
    }

    private static string MakeId(string name)
    {
        var map = new Dictionary<char, char> { ['ç'] = 'c', ['ğ'] = 'g', ['ı'] = 'i', ['ö'] = 'o', ['ş'] = 's', ['ü'] = 'u' };
        var chars = name.ToLowerInvariant().Select(c => map.TryGetValue(c, out var r) ? r : c)
            .Select(c => (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') ? c : '_').ToArray();
        var id = new string(chars).Trim('_');
        return string.IsNullOrEmpty(id) ? "ship" : "user_" + id;
    }

    private Vector2I _fitFor = new(-1, -1);

    /// <summary>Gövde iki panel arasındaki boşluğa sığacak en yakın zum (oynama notu: büyük gemi panel altında kalmasın).</summary>
    private void FitZoom()
    {
        var dims = new Vector2I(_hull.Width, _hull.Height);
        if (dims == _fitFor) return;
        _fitFor = dims;
        var vp = GetViewport().GetVisibleRect().Size;
        float freeW = vp.X - 316 - Mathf.Clamp(vp.X * 0.25f, 300f, 360f) - 48, freeH = vp.Y - 120;
        float u = Units.PixelsPerUnit;
        for (int i = 1; i < Zooms.Length; i++)
            if (_hull.Width * u * Zooms[i] <= freeW * 0.8f && _hull.Height * u * Zooms[i] <= freeH * 0.85f) { _zoomIndex = i; return; }
        _zoomIndex = Zooms.Length - 1;
    }

    private void Rebuild()
    {
        FitZoom();
        _sel.RemoveAll(x => !_parts.Contains(x));
        _build = ShipBuilder.Build(CurrentBlueprint(), _data.Catalog, _data.Build);
        if (_build.Design is not null)
        {
            var ship = new Ship(0, _build.Design, _data.Flight);
            _view.Bind(ship);
            // Gövde ekranda sabit kalsın: kütle merkezi kaymasını telafi et
            _view.Position = Units.ToPixels(_build.Design.Stats.CenterOfMass);
        }
        UpdatePanel();
        _overlay.QueueRedraw();
    }

    /// <summary>Şablondaki sıra → tasarımdaki parça (geçersizler tasarıma girmez).</summary>
    internal bool IsPlacementValid(int index) => !_build.Issues.Any(i => i.PartIndex == index);

    // ------------------------------------------------------------------ koordinat

    internal NVec HullHalf => new(_hull.Width / 2f, _hull.Height / 2f);
    internal Vector2 CellToWorld(NVec c) => Units.ToPixels(c - HullHalf);
    internal NVec WorldToCell(Vector2 w) => Units.ToWorld(w) + HullHalf;
    internal NVec MouseCell => _demoMouse ?? WorldToCell(GetGlobalMousePosition());

    internal HullDef Hull => _hull;
    internal IReadOnlyList<PartPlacement> Placements => _parts;
    internal PartDef? Ghost => _ghost;
    internal int GhostRot => _ghostRot;
    internal SnapResult Snap => _snap;
    internal BuildIssueCode? GhostIssue => _ghostIssue;
    internal int Hover => _hover;
    internal IReadOnlyList<PartPlacement> Selection => _sel;
    internal bool MirrorOn => _mirror;
    internal bool ArcsOn => _arcs;
    internal bool CrewOn => _crewLayer;
    internal Uzay.Sim.Ships.ShipDesign? Design => _build?.Design;
    internal float Gimbal => _data.Combat.GimbalDegrees;
    internal PartDef? Def(string id) => _data.Catalog.Parts.TryGetValue(id, out var d) ? d : null;

    private List<PlacedPart> PlacedForSnap()
    {
        var list = new List<PlacedPart>();
        for (int i = 0; i < _parts.Count; i++)
        {
            var d = Def(_parts[i].Part);
            if (d is null) continue;
            var (w, h) = PlacedPart.Footprint(d, _parts[i].Rot);
            list.Add(new PlacedPart(d, _parts[i].X, _parts[i].Y, _parts[i].Rot, w, h));
        }
        return list;
    }

    private int PartAt(NVec cell)
    {
        for (int i = _parts.Count - 1; i >= 0; i--)
        {
            var d = Def(_parts[i].Part);
            if (d is null) continue;
            var (w, h) = PlacedPart.Footprint(d, _parts[i].Rot);
            if (RectF.FromCenter(new NVec(_parts[i].X, _parts[i].Y), w, h).Contains(cell)) return i;
        }
        return -1;
    }

    // ------------------------------------------------------------------ kare döngüsü

    public override void _Process(double delta)
    {
        if (_demo) DemoStep(delta);

        float z = Mathf.Lerp(_camera.Zoom.X, Zooms[_zoomIndex], 1f - Mathf.Exp(-10f * (float)delta));
        _camera.Zoom = new Vector2(z, z);
        _view.SetZoom(z);

        var cell = MouseCell;
        if (_ghost is not null)
        {
            bool magnet = !Input.IsKeyPressed(Key.Alt);
            if (_grid && magnet) cell = new NVec(Mathf.Round(cell.X * 2f) / 2f, Mathf.Round(cell.Y * 2f) / 2f);
            var placed = PlacedForSnap();
            _snap = magnet
                ? PlacementSnapper.Snap(_hull, placed, _ghost, _ghostRot, cell, _data.Build)
                : new SnapResult(cell, false, null);
            _ghostIssue = ShipBuilder.CheckPlacement(_hull, placed, _ghost, _snap.Center, _ghostRot, _data.Build);
            _hint.Text = _ghostIssue is { } code ? Tr(new BuildIssue(code).TextKey) : Tr("EDITOR_HINT_PLACE");
        }
        else if (_drawHull) _hint.Text = Tr("EDITOR_HINT_DRAW");
        else
        {
            _hover = PartAt(cell);
            _hint.Text = Tr("EDITOR_HINT");
        }
        _overlay.QueueRedraw();
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (_drawHull && e is InputEventMouseButton { Pressed: false })
        {
            if (_rectStart is { } rs) { PaintCells(BrushCells(rs.X, rs.Y), _rectOn); _rectStart = null; _overlay.QueueRedraw(); }
            _paint = -1;
        }
        if (_drawHull && _paint >= 0 && e is InputEventMouseMotion) PaintCell(_paint == 1);
        if (e is InputEventMouseButton { Pressed: true } mb)
        {
            switch (mb.ButtonIndex)
            {
                // parça elindeyken tekerlek döndürür (görev 266); Ctrl+tekerlek her zaman yakınlaştırır
                case MouseButton.WheelUp when _ghost is not null && !mb.CtrlPressed: RotateGhost(-90); break;
                case MouseButton.WheelDown when _ghost is not null && !mb.CtrlPressed: RotateGhost(90); break;
                case MouseButton.WheelUp: _zoomIndex = Mathf.Max(0, _zoomIndex - 1); break;
                case MouseButton.WheelDown: _zoomIndex = Mathf.Min(Zooms.Length - 1, _zoomIndex + 1); break;
                case MouseButton.Left or MouseButton.Right when _drawHull && mb.ShiftPressed:
                    _rectStart = (Mathf.FloorToInt(MouseCell.X), Mathf.FloorToInt(MouseCell.Y)); _rectOn = mb.ButtonIndex == MouseButton.Left; break;
                case MouseButton.Left when _drawHull: _paint = 1; PaintCell(true); break;
                case MouseButton.Right when _drawHull: _paint = 0; PaintCell(false); break;
                case MouseButton.Left when mb.ShiftPressed && _ghost is null: ToggleSelect(); break;
                case MouseButton.Left: LeftClick(); break;
                case MouseButton.Right: RightClick(); break;
            }
            return;
        }
        if (e is InputEventKey { Pressed: true, Echo: false } k)
        {
            if (_nameEdit.HasFocus()) return;
            if (k.CtrlPressed)
            {
                if (k.Keycode == Key.A) { _sel.Clear(); _sel.AddRange(_parts); _status.Text = string.Format(Tr("EDITOR_SELECTED"), _sel.Count); _overlay.QueueRedraw(); }
                else if (k.Keycode == Key.C) CopySelection();
                else if (k.Keycode == Key.V) Paste();
                else if (k.Keycode == Key.Z && !k.ShiftPressed) Undo();
                else if (k.Keycode == Key.Y || (k.Keycode == Key.Z && k.ShiftPressed)) Redo();
                return;
            }
            switch (k.Keycode)
            {
                case Key.H: _drawBtn.ButtonPressed = !_drawBtn.ButtonPressed; break;
                case Key.M: _mirrorBtn.ButtonPressed = !_mirrorBtn.ButtonPressed; break;
                case Key.G: _gridBtn.ButtonPressed = !_gridBtn.ButtonPressed; break;
                case Key.F1: ShowGuide(!(_guide?.Visible ?? false)); break;
                case Key.Q: RotateGhost(-90); break;
                case Key.E: RotateGhost(90); break;
                case Key.Escape: CancelGhost(); _sel.Clear(); _overlay.QueueRedraw(); break;
                case Key.Delete when _sel.Count > 0: DeleteSelection(); break;
                case Key.Delete when _hover >= 0: RemoveAt(_hover); break;
                case Key.U when _sel.Count > 0 || _hover >= 0: UpgradeParts(); break;
                case Key.F5: FlyTest(); break;
                case Key.F6: TestFight(); break;
            }
        }
    }

    private void LeftClick()
    {
        if (_ghost is not null)
        {
            if (_ghostIssue is not null) return; // kırmızıyken konmaz (karar 456)
            if (_moving is null) Remember(); // taşımada kayıt parça alınırken yapıldı
            var placed = new PartPlacement(_ghost.Id, Round(_snap.Center.X), Round(_snap.Center.Y), _ghostRot);
            _parts.Add(placed);
            if (_mirror && _moving is null && !DesignTools.OnAxis(placed, _hull) && Available(_ghost.Id) > 0)
            {
                var m = DesignTools.Mirror(placed, _hull);
                if (ShipBuilder.CheckPlacement(_hull, PlacedForSnap(), _ghost, new NVec(m.X, m.Y), m.Rot, _data.Build) is null)
                    _parts.Add(m);
            }
            if (_moving is not null)
            {
                _moving = null;
                _ghost = null; // taşıma bitti
            }
            // listeden seçilen parça elde kalır: art arda koymak için (envanter bitene dek)
            else if (Available(_ghost.Id) <= 0)
            {
                _ghost = null;
                _partList.DeselectAll();
            }
            Rebuild();
            return;
        }
        int i = PartAt(MouseCell);
        if (i >= 0)
        {
            // parçayı al ve taşı
            Remember();
            _moving = _parts[i];
            _ghost = Def(_moving.Part);
            _ghostRot = _moving.Rot;
            _parts.RemoveAt(i);
            Rebuild();
        }
    }

    private void ToggleSelect()
    {
        int i = PartAt(MouseCell);
        if (i < 0) { _sel.Clear(); }
        else if (!_sel.Remove(_parts[i])) _sel.Add(_parts[i]);
        _status.Text = string.Format(Tr("EDITOR_SELECTED"), _sel.Count);
        _overlay.QueueRedraw();
    }

    private void CopySelection()
    {
        var src = _sel.Count > 0 ? _sel.ToList() : _hover >= 0 ? new List<PartPlacement> { _parts[_hover] } : new();
        if (src.Count == 0) { _status.Text = Tr("EDITOR_COPY_NONE"); return; }
        _clip = src;
        _status.Text = string.Format(Tr("EDITOR_COPIED"), _clip.Count);
    }

    /// <summary>Panodaki parçaları imlece taşı: hücre hizası korunur, sığmayan ya da envanterde olmayan atlanır.</summary>
    private void Paste()
    {
        if (_clip.Count == 0) { _status.Text = Tr("EDITOR_PASTE_EMPTY"); return; }
        if (_moving is not null) CancelGhost();
        float cx = _clip.Average(p => p.X), cy = _clip.Average(p => p.Y);
        var m = MouseCell;
        float dx = Mathf.Round(m.X - cx), dy = Mathf.Round(m.Y - cy);
        Remember();
        int ok = 0;
        var added = new List<PartPlacement>();
        foreach (var c in _clip)
        {
            var def = Def(c.Part);
            if (def is null || Available(c.Part) <= 0) continue;
            var np = c with { X = Round(c.X + dx), Y = Round(c.Y + dy) };
            if (ShipBuilder.CheckPlacement(_hull, PlacedForSnap(), def, new NVec(np.X, np.Y), np.Rot, _data.Build) is not null) continue;
            _parts.Add(np); added.Add(np); ok++;
        }
        _sel.Clear(); _sel.AddRange(added);
        _status.Text = string.Format(Tr("EDITOR_PASTED"), ok, _clip.Count);
        Rebuild();
    }

    private void DeleteSelection()
    {
        Remember();
        foreach (var x in _sel) _parts.Remove(x);
        _status.Text = string.Format(Tr("EDITOR_DELETED"), _sel.Count);
        _sel.Clear();
        _hover = -1;
        Rebuild();
    }

    private static float Round(float v) => Mathf.Round(v * 1000f) / 1000f;

    private void RightClick()
    {
        if (_ghost is not null) { CancelGhost(); return; }
        int i = PartAt(MouseCell);
        if (i >= 0) RemoveAt(i);
    }

    /// <summary>Atölyede parça yükseltme (görev 371): U ile seçili ya da fare altındaki parçalar bir üst açık kademeye.</summary>
    private void UpgradeParts()
    {
        var targets = _sel.Count > 0 ? _sel.ToList() : new List<PartPlacement> { _parts[_hover] };
        var sim = Session.Sim ?? new Uzay.Sim.Simulation(_data.Flight, _data.Combat) { };
        if (Session.Sim is null) sim.Mech.ResearchAll = true;
        int n = 0; float cost = 0;
        Remember();
        foreach (var t in targets)
        {
            int i = _parts.IndexOf(t);
            if (i < 0 || !_data.Catalog.Parts.TryGetValue(t.Part, out var def) || Uzay.Sim.World.Upgrades.Next(sim, _data.Catalog, def) is not { } next) continue;
            _parts[i] = t with { Part = next.Id };
            cost += next.Price - def.Price;
            n++;
        }
        _sel.Clear();
        _status.Text = n > 0 ? string.Format(Tr("EDITOR_UPGRADED"), n, cost) : Tr("EDITOR_UPGRADE_NONE");
        AudioDirector.Ui(n > 0 ? "ui_confirm" : "ui_error");
        Rebuild();
    }

    private void RemoveAt(int i)
    {
        Remember();
        var removed = _parts[i];
        _parts.RemoveAt(i);
        if (_mirror && !DesignTools.OnAxis(removed, _hull))
        {
            // aynadaki eşini de kaldır
            var m = DesignTools.Mirror(removed, _hull);
            int j = _parts.FindIndex(p => p.Part == m.Part && Mathf.Abs(p.X - m.X) < 0.05f && Mathf.Abs(p.Y - m.Y) < 0.05f && p.Rot == m.Rot);
            if (j >= 0) _parts.RemoveAt(j);
        }
        _hover = -1;
        Rebuild();
    }

    private void RotateGhost(int deg)
    {
        if (_ghost is null) return;
        _ghostRot = ((_ghostRot + deg) % 360 + 360) % 360;
    }

    private void CancelGhost()
    {
        if (_moving is not null) _parts.Add(_moving); // taşımayı iptal: yerine koy
        _moving = null;
        _ghost = null;
        _partList?.DeselectAll();
        if (_build is not null) Rebuild();
    }

    private void PickPart(PartDef def)
    {
        if (_moving is not null) { _parts.Add(_moving); _moving = null; }
        if (Available(def.Id) <= 0)
        {
            _status.Text = Tr("EDITOR_NO_STOCK");
            _ghost = null;
            _partList.DeselectAll();
            Rebuild();
            return;
        }
        _ghost = def;
        _ghostRot = 0;
        Rebuild();
    }

    // ------------------------------------------------------------------ kaydet / uç

    private void Save()
    {
        var bp = CurrentBlueprint();
        GameData.SaveUserBlueprint(bp);
        _status.Text = string.Format(Tr("EDITOR_SAVED"), bp.Id);
        _data = GameData.Load();
        FillLoadPicker();
    }

    // ------------------------------------------------------------------ paylaşım (karar 338/396)

    public const string ExportDir = "user://exports";

    private string StatsText()
    {
        if (_build.Design is null) return "";
        var s = _build.Design.Stats;
        var perf = FlightPerformance.From(s, _data.Flight);
        return $"{Tr("STAT_MASS")}: {s.Mass:0.#}\n" +
               $"{Tr("STAT_POWER")}: {s.PowerOutput:0.#} / {s.PowerDraw:0.#}\n" +
               $"{Tr("STAT_TOP_SPEED")}: {perf.TopSpeed:0.0}\n" +
               $"{Tr("STAT_HALF_TURN")}: {perf.HalfTurnSeconds:0.0} s\n" +
               $"{Tr("HUD_SHIELD")}: {s.ShieldCapacity:0}\n{Tr("STAT_HP")}: {s.Hp:0}\n" +
               $"{Tr("EDITOR_DPS")}: {s.Dps:0.#}\n{Tr("STAT_CARGO")}: {s.Cargo:0}\n" +
               $"{Tr("EDITOR_PARTS")}: {_parts.Count}";
    }

    /// <summary>Planı user://exports altına .uzay-ship.json olarak yaz, yanına gemi kartı PNG'si çiz.</summary>
    private async System.Threading.Tasks.Task Export()
    {
        var bp = CurrentBlueprint();
        if (_build.Design is null) { _status.Text = Tr("EDITOR_EXPORT_FAIL"); return; }
        DirAccess.MakeDirRecursiveAbsolute(ExportDir);
        string json = $"{ExportDir}/{bp.Id}{Uzay.Sim.Ships.BlueprintShare.Extension}";
        using (var f = FileAccess.Open(json, FileAccess.ModeFlags.Write))
        {
            if (f is null) { _status.Text = Tr("EDITOR_EXPORT_FAIL"); return; }
            f.StoreString(Uzay.Sim.Ships.BlueprintShare.Export(bp));
        }
        string png = $"{ExportDir}/{bp.Id}-kart.png";
        await ShipCard.Render(this, _build.Design, _data.Flight, _name, Tr("HULL_" + _hull.Id.ToUpperInvariant()), StatsText(), png);
        _status.Text = string.Format(Tr("EDITOR_EXPORTED"), ProjectSettings.GlobalizePath(ExportDir));
    }

    private FileDialog? _importDialog;

    private void OpenImport()
    {
        if (_importDialog is null)
        {
            _importDialog = new FileDialog
            {
                FileMode = FileDialog.FileModeEnum.OpenFile, Access = FileDialog.AccessEnum.Filesystem, UseNativeDialog = true,
                Filters = new[] { "*.json ; Uzay" }, Title = Tr("EDITOR_IMPORT"),
            };
            _importDialog.FileSelected += ImportFile;
            AddChild(_importDialog);
        }
        _importDialog.CurrentDir = ProjectSettings.GlobalizePath(ExportDir);
        _importDialog.PopupCentered(new Vector2I(900, 600));
    }

    private void ImportFile(string path)
    {
        var text = FileAccess.GetFileAsString(path);
        var r = Uzay.Sim.Ships.BlueprintShare.Import(text ?? "", _data.Catalog, _data.Blueprints.Select(b => b.Id));
        if (r.Blueprint is null)
        {
            _status.Text = string.Format(Tr(r.ErrorKey ?? "SHARE_ERR_PARSE"), r.Detail ?? "");
            return;
        }
        GameData.SaveUserBlueprint(r.Blueprint);
        _data = GameData.Load();
        FillLoadPicker();
        LoadBlueprint(r.Blueprint);
        _status.Text = string.Format(Tr("EDITOR_IMPORTED"), r.Blueprint.NameKey);
    }

    private void FlyTest()
    {
        var bp = CurrentBlueprint();
        if (_build.Design is null) return;
        if (_career && Session.Sim is { } sim)
        {
            if (!_build.IsValid || Shortages().Count > 0) { _status.Text = Tr("EDITOR_CANT_APPLY"); return; }
            // büyük gövde (XL/XXL) yalnız büyümüş istasyonun tersanesinde (docs/gemi-olcegi.md)
            if (_origHull?.Id != _hull.Id && sim.PlayerShip is { } ps && sim.DockedStation(ps) is { } yard && _hull.SizeClass > Shipyard.MaxClass(yard))
            { _status.Text = Tr("EDITOR_YARD_TOO_SMALL"); return; }
            float cost = HullCost;
            if (cost > sim.Credits) { _status.Text = Tr("TRADE_ERR_NOTENOUGHCREDITS"); return; }
            if (_moving is not null) { _parts.Add(_moving); _moving = null; }
            sim.Credits -= cost;
            sim.Inventory.Clear();
            foreach (var (id, n) in _stock)
            {
                int left = n - _parts.Count(p => p.Part == id);
                if (left > 0) sim.Inventory[id] = left;
            }
        }
        Session.FlyBlueprint = bp;
        GetTree().ChangeSceneToFile("res://scenes/Main.tscn");
    }

    /// <summary>Test savaşı (görev 185): envanter ve kredi harcanmaz, oyun kaydı değişmez.</summary>
    private void TestFight()
    {
        if (_build.Design is null || !_build.IsValid) { _status.Text = Tr("EDITOR_TEST_FIGHT_INVALID"); return; }
        if (_moving is not null) { _parts.Add(_moving); _moving = null; }
        Session.TestFight = CurrentBlueprint();
        GetTree().ChangeSceneToFile("res://scenes/Main.tscn");
    }

    /// <summary>Değişiklik yapmadan uçuşa dön (kariyerde envanter ve gemi aynı kalır).</summary>
    private void Back()
    {
        if (Session.Sim is null) { FlyTest(); return; }
        GetTree().ChangeSceneToFile("res://scenes/Main.tscn");
    }

    // ------------------------------------------------------------------ analiz + arena (Cosmoteer C2, C9, C10)

    private MenuButton _arena = null!;
    private readonly List<(string Label, Uzay.Sim.Ships.ShipDesign Design, int Count)> _arenaFoes = new();
    public const string DuelDir = "user://duels";

    /// <summary>Tasarım analizi satırları: renk önemden, değer biçimli.</summary>
    private string AnalysisText(Uzay.Sim.Ships.ShipDesign d)
    {
        var sb = new System.Text.StringBuilder();
        sb.Append($"\n[b]{Tr("ANALYSIS_HEAD")}[/b]");
        foreach (var f in Uzay.Sim.World.DesignAnalysis.Analyze(d))
        {
            string col = f.Severity == 2 ? "#b03030" : f.Severity == 1 ? "#b07020" : "#2f6a7a";
            sb.Append($"\n[color={col}]● {string.Format(Tr(f.Key), f.Value)}[/color]");
        }
        float tto = Uzay.Sim.World.Heat.TimeToOverheat(d), tov = Uzay.Sim.World.Heat.TimeToOverheat(d, true);
        sb.Append($"\n[color=#6a5640]{string.Format(Tr("ANALYSIS_HEAT_LINE"), Uzay.Sim.World.Heat.Generation(d), Uzay.Sim.World.Heat.Cool(d),
            float.IsInfinity(tto) ? Tr("ANALYSIS_NEVER") : $"{tto:0}", float.IsInfinity(tov) ? Tr("ANALYSIS_NEVER") : $"{tov:0}")}[/color]");
        var lay = Uzay.Sim.World.Layout.For(d);
        if (lay.ReactorLinked + lay.RadiatorLinked > 0)
            sb.Append($"\n[color=#2f7a2f]● {string.Format(Tr("ANALYSIS_LAYOUT"), lay.ReactorLinked, lay.RadiatorLinked)}[/color]");
        return sb.ToString();
    }

    private Uzay.Sim.Ships.ShipDesign? Stock(string id)
    {
        var bp = _data.Blueprints.FirstOrDefault(b => b.Id == id);
        return bp is null ? null : ShipBuilder.Build(bp, _data.Catalog, _data.Build).Design;
    }

    private void FillArenaMenu()
    {
        var pop = _arena.GetPopup();
        pop.Clear();
        _arenaFoes.Clear();
        void Add(string label, Uzay.Sim.Ships.ShipDesign? d, int n) { if (d is not null) _arenaFoes.Add((label, d, n)); }
        Add(string.Format(Tr("ARENA_FOE"), Tr("SHIP_PIRATE_RAIDER"), 3), Stock("pirate_raider"), 3);
        Add(string.Format(Tr("ARENA_FOE"), Tr("SHIP_PIRATE_BRUTE"), 2), Stock("pirate_brute"), 2);
        Add(string.Format(Tr("ARENA_FOE"), Tr("SHIP_HEAVY_FRIGATE"), 2), Stock("heavy_frigate"), 2);
        Add(string.Format(Tr("ARENA_FOE"), Tr("SHIP_HEAVY_CRUISER"), 1), Stock("heavy_cruiser"), 1);
        Add(string.Format(Tr("ARENA_FOE"), Tr("SHIP_BATTLESHIP"), 1), Stock("battleship"), 1);
        if (_build.Design is { } me) Add(Tr("ARENA_MIRROR"), me, 1);
        // dosyadan rakipler (düello): user://duels/*.json
        if (DirAccess.DirExistsAbsolute(DuelDir))
            foreach (var f in DirAccess.GetFilesAt(DuelDir).Where(f => f.EndsWith(".json")))
            {
                using var fa = FileAccess.Open($"{DuelDir}/{f}", FileAccess.ModeFlags.Read);
                var (d, err) = Uzay.Sim.World.Arena.LoadDuel(fa.GetAsText(), _data.Catalog);
                if (d is not null) Add(string.Format(Tr("ARENA_DUEL"), f.TrimSuffix(".json")), d, 1);
                else { pop.AddItem(string.Format(Tr("ARENA_DUEL_BAD"), f, Tr(err)), 1000 + pop.ItemCount); pop.SetItemDisabled(pop.ItemCount - 1, true); }
            }
        for (int i = 0; i < _arenaFoes.Count; i++) pop.AddItem(_arenaFoes[i].Label, i);
        // bütçeli düello (Cosmoteer GAP 13): iki taraf aynı bütçe; gemi sayısı bütçe / gemi fiyatı
        pop.AddSeparator(Tr("ARENA_BUDGET_HEAD"));
        if (_build.Design is not { } md0) return;
        _budgets = Uzay.Sim.World.BudgetArena.Tiers(md0);
        for (int k = 0; k < _budgets.Length; k++)
        {
            float b = _budgets[k];
            int mine = Uzay.Sim.World.BudgetArena.Count(md0, b);
            pop.AddItem(string.Format(Tr("ARENA_BUDGET_ITEM"), b, mine), BudgetBase + k);
            if (mine < 1) pop.SetItemDisabled(pop.ItemCount - 1, true);
        }
    }

    private const int BudgetBase = 500;
    private float[] _budgets = System.Array.Empty<float>();

    private List<Uzay.Sim.Ships.ShipDesign> StockDesigns() =>
        _data.Blueprints.Where(b => !b.Id.StartsWith("user_"))
            .Select(b => ShipBuilder.Build(b, _data.Catalog, _data.Build).Design).Where(d => d is not null).Select(d => d!).ToList();

    private void RunBudgetArena(int k)
    {
        if (_build.Design is not { } me || !_build.IsValid) { _status.Text = Tr("EDITOR_TEST_FIGHT_INVALID"); return; }
        if (k < 0 || k >= _budgets.Length) return;
        float budget = _budgets[k];
        var rivals = Uzay.Sim.World.BudgetArena.Rivals(StockDesigns(), budget);
        if (rivals.Count == 0) { _status.Text = Tr("ARENA_BUDGET_NONE"); return; }
        // en pahalı üç rakip tasarımla ayrı ayrı dövüş; rapor hepsini yan yana verir
        var sb = new System.Text.StringBuilder();
        sb.Append(string.Format(Tr("ARENA_BUDGET_TITLE"), budget, Uzay.Sim.World.BudgetArena.Count(me, budget), Uzay.Sim.World.Fleet.Price(me)));
        int wins = 0, n = 0;
        foreach (var rival in rivals.Take(3))
        {
            var sim = new Simulation(_data.Flight, _data.Combat);
            sim.SetupGalaxy(GalaxyGenerator.Generate(_data.Galaxy with { SystemCount = 1 }, _data.Economy, 4242 + n), _data.Economy);
            var r = Uzay.Sim.World.BudgetArena.Fight(sim, me, rival, budget);
            if (r is null) continue;
            n++; if (r.Winner == 1) wins++;
            string verdict = Tr(r.Winner == 1 ? "ARENA_WIN" : r.Winner == 2 ? "ARENA_LOSS" : "ARENA_DRAW");
            sb.Append("\n\n").Append(string.Format(Tr("ARENA_BUDGET_ROW"), Tr(rival.Blueprint.NameKey is { Length: > 0 } nk ? nk : rival.Blueprint.Id), r.CountB, verdict, r.Time, r.DamageA, r.DamageB, r.LostA, r.CountA, r.LostB, r.CountB));
        }
        sb.Append("\n\n").Append(string.Format(Tr("ARENA_BUDGET_SCORE"), wins, n));
        AudioDirector.Ui(wins * 2 >= n ? "ui_confirm" : "ui_error");
        var dlg = new AcceptDialog { Title = Tr("ARENA_TITLE"), DialogText = sb.ToString(), OkButtonText = Tr("ARENA_OK") };
        AddChild(dlg);
        dlg.Confirmed += dlg.QueueFree;
        dlg.Canceled += dlg.QueueFree;
        dlg.PopupCentered();
    }

    private void RunArena(int id)
    {
        if (id >= BudgetBase && id < BudgetBase + _budgets.Length) { RunBudgetArena(id - BudgetBase); return; }
        if (id < 0 || id >= _arenaFoes.Count) return;
        if (_build.Design is not { } me || !_build.IsValid) { _status.Text = Tr("EDITOR_TEST_FIGHT_INVALID"); return; }
        var foe = _arenaFoes[id];
        var sim = new Simulation(_data.Flight, _data.Combat);
        sim.SetupGalaxy(GalaxyGenerator.Generate(_data.Galaxy with { SystemCount = 1 }, _data.Economy, 4242), _data.Economy);
        var r = Uzay.Sim.World.Arena.Fight(sim, me, 1, foe.Design, foe.Count);
        string verdict = Tr(r.Winner == 1 ? "ARENA_WIN" : r.Winner == 2 ? "ARENA_LOSS" : "ARENA_DRAW");
        var text = string.Format(Tr("ARENA_REPORT"), foe.Label, verdict, r.Time, r.DamageA, r.DamageB, r.LostA, r.CountA, r.LostB, r.CountB, r.OverheatA);
        AudioDirector.Ui(r.Winner == 1 ? "ui_confirm" : "ui_error");
        var dlg = new AcceptDialog { Title = Tr("ARENA_TITLE"), DialogText = text, OkButtonText = Tr("ARENA_OK") };
        AddChild(dlg);
        dlg.Confirmed += dlg.QueueFree;
        dlg.Canceled += dlg.QueueFree;
        dlg.PopupCentered();
    }

    private void OpenDuelFolder()
    {
        DirAccess.MakeDirRecursiveAbsolute(DuelDir);
        OS.ShellOpen(ProjectSettings.GlobalizePath(DuelDir));
        _status.Text = Tr("EDITOR_DUEL_FOLDER_HINT");
    }

    // ------------------------------------------------------------------ arayüz

    private void BuildUi()
    {
        var ui = new CanvasLayer { Layer = 5 };
        AddChild(ui);

        // Sol: parça çekmecesi
        var left = Panel(ui, new Vector2(16, 16), new Vector2(300, 0), anchorBottom: true);
        var lbox = new VBoxContainer();
        left.AddChild(lbox);
        lbox.AddChild(Title(Tr("EDITOR_PARTS")));
        _categoryFilter = new OptionButton { FitToLongestItem = false, ClipText = true };
        _categoryFilter.AddItem(Tr("CAT_ALL"));
        foreach (var c in System.Enum.GetValues<PartCategory>()) _categoryFilter.AddItem(Tr("CAT_" + c.ToString().ToUpperInvariant()));
        _categoryFilter.ItemSelected += _ => FillPartList();
        lbox.AddChild(_categoryFilter);
        _search = new LineEdit { PlaceholderText = Tr("EDITOR_SEARCH"), ClearButtonEnabled = true, TooltipText = Tr("EDITOR_SEARCH_TIP") };
        _search.TextChanged += _ => FillPartList();
        lbox.AddChild(_search);
        var trow = new HBoxContainer();
        _tierFilter = new OptionButton { TooltipText = Tr("EDITOR_TIER_FILTER_TIP") };
        _tierFilter.AddItem(Tr("EDITOR_TIER_ALL"));
        for (int t = 1; t <= 5; t++) _tierFilter.AddItem(ResearchPanel.TierBadge(t));
        _tierFilter.ItemSelected += _ => FillPartList();
        trow.AddChild(_tierFilter);
        _onlyUsable = new CheckBox { Text = Tr("EDITOR_ONLY_USABLE"), TooltipText = Tr("EDITOR_ONLY_USABLE_TIP") };
        _onlyUsable.Toggled += _ => FillPartList();
        trow.AddChild(_onlyUsable);
        lbox.AddChild(trow);
        _variantFilter = new OptionButton { TooltipText = Tr("EDITOR_VARIANT_FILTER_TIP"), FitToLongestItem = false, ClipText = true };
        _variantFilter.AddItem(Tr("EDITOR_VARIANT_BASE"));
        _variantFilter.AddItem(Tr("EDITOR_VARIANT_ALL"));
        foreach (var v in Variants.Defs.Keys.OrderBy(k => k)) { _variantIds.Add(v); _variantFilter.AddItem(Tr("VARIANT_" + v.ToUpperInvariant())); }
        _variantFilter.ItemSelected += _ => FillPartList();
        lbox.AddChild(_variantFilter);
        _partList = new ItemList { SizeFlagsVertical = Control.SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 400) };
        _partList.ItemSelected += idx => PickPart(_listedParts[(int)idx]);
        lbox.AddChild(_partList);
        FillPartList();

        // Sağ: şablon + istatistik
        // ekrana sığsın (oynama notu 13.12): genişlik ekrana göre, içerik dikey kaydırılır, satırlar sığmazsa alta kayar
        float rw = Mathf.Clamp(GetViewport().GetVisibleRect().Size.X * 0.25f, 300f, 360f);
        var right = Panel(ui, new Vector2(-rw - 16, 16), new Vector2(rw, 0), anchorRight: true, anchorBottom: true);
        var rscroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        right.AddChild(rscroll);
        var rbox = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        rscroll.AddChild(rbox);
        rbox.AddChild(Title(Tr("EDITOR_DESIGN")));
        _nameEdit = new LineEdit { PlaceholderText = Tr("EDITOR_NAME") };
        _nameEdit.TextChanged += t => { _name = t; };
        rbox.AddChild(_nameEdit);

        var hullRow = new HBoxContainer();
        hullRow.AddChild(new Label { Text = Tr("EDITOR_HULL") });
        _hullPicker = new OptionButton { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, FitToLongestItem = false, ClipText = true };
        foreach (var h in PlayerHulls)
        {
            // kademe ve kilit (kariyerde araştırılmamış gövde seçilemez)
            bool hl = _career && Session.Sim is { } hs && Research.HullLocked(hs, h.Id);
            _hullPicker.AddItem($"{ResearchPanel.TierBadge(h.Tier)} {Tr("HULL_" + h.Id.ToUpperInvariant())}" + (hl ? "  " + Tr("TIER_LOCKED_MARK") : ""));
            if (hl) _hullPicker.SetItemDisabled(_hullPicker.ItemCount - 1, true);
        }
        _hullPicker.ItemSelected += idx =>
        {
            var h = PlayerHulls.ElementAt((int)idx);
            if (h != _hull) { Remember(); _hull = h; Rebuild(); }
        };
        hullRow.AddChild(_hullPicker);
        rbox.AddChild(hullRow);

        var loadRow = new HBoxContainer();
        loadRow.AddChild(new Label { Text = Tr("EDITOR_TEMPLATE") });
        _loadPicker = new OptionButton { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, TooltipText = Tr("EDITOR_TEMPLATE_TIP"), FitToLongestItem = false, ClipText = true };
        _loadPicker.ItemSelected += idx => { if (idx > 0) LoadBlueprint(_data.Blueprints[(int)idx - 1]); };
        loadRow.AddChild(_loadPicker);
        rbox.AddChild(loadRow);
        FillLoadPicker();

        // araç satırı: geri al / yinele / ayna / ızgara
        var tools = new HFlowContainer();
        _undoBtn = Button("↶ " + Tr("EDITOR_UNDO"), Undo, Tr("EDITOR_UNDO_TIP"));
        _redoBtn = Button("↷ " + Tr("EDITOR_REDO"), Redo, Tr("EDITOR_REDO_TIP"));
        tools.AddChild(_undoBtn);
        tools.AddChild(_redoBtn);
        rbox.AddChild(tools);
        var toggles = new HFlowContainer();
        _mirrorBtn = new CheckButton { Text = Tr("EDITOR_MIRROR"), TooltipText = Tr("EDITOR_MIRROR_TIP"), ButtonPressed = _mirror, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _mirrorBtn.Toggled += on => { _mirror = on; _overlay.QueueRedraw(); };
        _gridBtn = new CheckButton { Text = Tr("EDITOR_GRID"), TooltipText = Tr("EDITOR_GRID_TIP"), ButtonPressed = _grid, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _gridBtn.Toggled += on => _grid = on;
        toggles.AddChild(_mirrorBtn);
        toggles.AddChild(_gridBtn);
        _arcsBtn = new CheckButton { Text = Tr("EDITOR_ARCS"), TooltipText = Tr("EDITOR_ARCS_TIP"), ButtonPressed = _arcs, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _arcsBtn.Toggled += on => { _arcs = on; _overlay.QueueRedraw(); };
        toggles.AddChild(_arcsBtn);
        _crewBtn = new CheckButton { Text = Tr("EDITOR_CREW_LAYER"), TooltipText = Tr("EDITOR_CREW_LAYER_TIP"), ButtonPressed = _crewLayer, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _crewBtn.Toggled += on => { _crewLayer = on; _overlay.QueueRedraw(); };
        toggles.AddChild(_crewBtn);
        rbox.AddChild(toggles);
        // savaş duruşu (Cosmoteer GAP 2): tasarımla kaydedilir, filodaki gemi böyle savaşır
        var stanceRow = new HFlowContainer { TooltipText = Tr("STANCE_TIP") };
        stanceRow.AddChild(new Label { Text = Tr("STANCE_TITLE") + ":", TooltipText = Tr("STANCE_TIP"), MouseFilter = Control.MouseFilterEnum.Pass });
        _stanceDist = new OptionButton { TooltipText = Tr("STANCE_TIP") };
        foreach (var k in Uzay.Sim.World.CombatStance.DistanceKeys) _stanceDist.AddItem(Tr(k));
        _stanceDist.Select(_stance.Distance);
        _stanceDist.ItemSelected += i => { _stance = _stance with { Distance = (int)i }; UpdatePanel(); };
        _stanceFace = new OptionButton { TooltipText = Tr("STANCE_TIP") };
        foreach (var k in Uzay.Sim.World.CombatStance.FacingKeys) _stanceFace.AddItem(Tr(k));
        _stanceFace.Select(_stance.Facing);
        _stanceFace.ItemSelected += i => { _stance = _stance with { Facing = (int)i }; UpdatePanel(); };
        _stanceOrbit = new CheckBox { Text = Tr("STANCE_ORBIT"), ButtonPressed = _stance.Orbit, TooltipText = Tr("STANCE_TIP") };
        _stanceOrbit.Toggled += on => { _stance = _stance with { Orbit = on }; UpdatePanel(); };
        stanceRow.AddChild(_stanceDist);
        stanceRow.AddChild(_stanceFace);
        stanceRow.AddChild(_stanceOrbit);
        stanceRow.AddChild(Button(Tr("STANCE_SUGGEST"), () =>
        {
            if (_build.Design is not { } sd) return;
            SetStance(Uzay.Sim.World.CombatStance.Suggest(sd));
            _status.Text = string.Format(Tr("EDITOR_STANCE_SUGGESTED"), Tr(Uzay.Sim.World.CombatStance.DistanceKeys[_stance.Distance]), Tr(Uzay.Sim.World.CombatStance.FacingKeys[_stance.Facing]));
            UpdatePanel();
        }, Tr("EDITOR_STANCE_SUGGEST_TIP")));
        rbox.AddChild(stanceRow);
        // serbest gövde çizimi (Cosmoteer C13): sol tık/sürükle ekle, sağ tık sil
        var shapeRow = new HFlowContainer();
        _drawBtn = new CheckButton { Text = Tr("EDITOR_DRAW_HULL"), TooltipText = Tr("EDITOR_DRAW_HULL_TIP"), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _drawBtn.Toggled += on => { _drawHull = on; if (on) CancelGhost(); _paint = -1; UpdatePanel(); _overlay.QueueRedraw(); };
        shapeRow.AddChild(_drawBtn);
        var brush = new OptionButton { TooltipText = Tr("EDITOR_BRUSH_TIP") };
        for (int bi = 1; bi <= 3; bi++) brush.AddItem(string.Format(Tr("EDITOR_BRUSH"), bi, bi));
        brush.ItemSelected += i => { _brush = (int)i + 1; _overlay.QueueRedraw(); };
        shapeRow.AddChild(brush);
        shapeRow.AddChild(Button(Tr("EDITOR_BLANK"), BlankHull, Tr("EDITOR_BLANK_TIP")));
        shapeRow.AddChild(Button(Tr("EDITOR_RESET_SHAPE"), ResetShape, Tr("EDITOR_RESET_SHAPE_TIP")));
        rbox.AddChild(shapeRow);
        var helpers = new HFlowContainer();
        helpers.AddChild(Button(Tr("EDITOR_COMPLETE"), CompleteMissing, Tr("EDITOR_COMPLETE_TIP")));
        helpers.AddChild(Button(Tr("EDITOR_BALANCE_POWER"), BalancePower, Tr("EDITOR_BALANCE_POWER_TIP")));
        helpers.AddChild(Button(Tr("EDITOR_OPEN_DOORS"), OpenDoors, Tr("EDITOR_OPEN_DOORS_TIP")));
        // otomatik doldur (görev 522): rol seç, boş yerler dolsun
        var auto = new MenuButton { Text = Tr("EDITOR_AUTOFILL"), TooltipText = Tr("EDITOR_AUTOFILL_TIP"), Flat = false };
        for (int ri = 0; ri < DesignTools.AutoRoles.Length; ri++) auto.GetPopup().AddItem(Tr("AUTO_ROLE_" + DesignTools.AutoRoles[ri].ToUpperInvariant()), ri);
        auto.GetPopup().IdPressed += id => AutoFillRole(DesignTools.AutoRoles[(int)id]);
        helpers.AddChild(auto);
        helpers.AddChild(Button("? " + Tr("EDITOR_GUIDE"), () => ShowGuide(!(_guide?.Visible ?? false)), Tr("EDITOR_GUIDE_TIP")));
        helpers.AddChild(Button(Tr("EDITOR_TEST_FIGHT"), TestFight, Tr("EDITOR_TEST_FIGHT_TIP")));
        rbox.AddChild(helpers);
        // test arenası + dosyayla düello (Cosmoteer C2/C9): kaynak harcamadan anında rapor
        var arenaRow = new HFlowContainer();
        _arena = new MenuButton { Text = Tr("EDITOR_ARENA"), TooltipText = Tr("EDITOR_ARENA_TIP"), Flat = false };
        _arena.AboutToPopup += FillArenaMenu;
        _arena.GetPopup().IdPressed += id => RunArena((int)id);
        arenaRow.AddChild(_arena);
        arenaRow.AddChild(Button(Tr("EDITOR_DUEL_FOLDER"), OpenDuelFolder, Tr("EDITOR_DUEL_FOLDER_TIP")));
        rbox.AddChild(arenaRow);

        rbox.AddChild(new HSeparator());
        rbox.AddChild(new Label { Text = Tr("STAT_MASS") });
        _massBar = Bar(rbox);
        rbox.AddChild(new Label { Text = Tr("EDITOR_POWER_USE") });
        _powerBar = Bar(rbox);
        _statsLabel = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart };
        rbox.AddChild(_statsLabel);
        rbox.AddChild(new HSeparator());
        _issues = new RichTextLabel { BbcodeEnabled = true, FitContent = true, CustomMinimumSize = new Vector2(0, 90), ScrollActive = false };
        rbox.AddChild(_issues);

        var buttons = new HFlowContainer();
        buttons.AddChild(Button(Tr("EDITOR_NEW"), () => NewDesign(_hull), Tr("EDITOR_NEW_TIP")));
        buttons.AddChild(Button(Tr("EDITOR_SAVE"), Save, Tr("EDITOR_SAVE_TIP")));
        _flyBtn = Button(Tr(_career ? "EDITOR_APPLY" : "EDITOR_FLY"), FlyTest, Tr("EDITOR_FLY_TIP"));
        buttons.AddChild(_flyBtn);
        rbox.AddChild(buttons);
        var share = new HFlowContainer();
        share.AddChild(Button(Tr("EDITOR_EXPORT"), () => _ = Export(), Tr("EDITOR_EXPORT_TIP")));
        share.AddChild(Button(Tr("EDITOR_IMPORT"), OpenImport, Tr("EDITOR_IMPORT_TIP")));
        rbox.AddChild(share);
        rbox.AddChild(Button(Tr("EDITOR_BACK"), Back, Tr("EDITOR_BACK_TIP")));
        _careerLabel = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart };
        rbox.AddChild(_careerLabel);
        _status = new Label { Modulate = new Color(0.7f, 1f, 0.7f), AutowrapMode = TextServer.AutowrapMode.WordSmart };
        rbox.AddChild(_status);

        // Alt: ipucu
        _hint = new Label
        {
            AnchorTop = 1, AnchorBottom = 1, AnchorLeft = 0.5f, AnchorRight = 0.5f,
            OffsetTop = -60, OffsetBottom = -16, OffsetLeft = -340, OffsetRight = 340,
            HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart,
            VerticalAlignment = VerticalAlignment.Bottom,
        };
        _hint.AddThemeColorOverride("font_outline_color", Colors.Black);
        _hint.AddThemeConstantOverride("outline_size", 6);
        _hint.AddThemeFontSizeOverride("font_size", 18);
        ui.AddChild(_hint);

        BuildGuide(ui);
    }

    /// <summary>Yeni oyuncu rehberi (görev 160): ilk açılışta kendiliğinden, sonra F1 / Rehber.</summary>
    private void BuildGuide(CanvasLayer ui)
    {
        _guide = Panel(ui, new Vector2(0, 0), new Vector2(560, 0));
        _guide.AnchorLeft = 0.5f; _guide.AnchorRight = 0.5f; _guide.AnchorTop = 0.5f; _guide.AnchorBottom = 0.5f;
        _guide.OffsetLeft = -290; _guide.OffsetRight = 290; _guide.OffsetTop = -230; _guide.OffsetBottom = 230;
        var box = new VBoxContainer();
        box.AddThemeConstantOverride("separation", 10);
        _guide.AddChild(box);
        box.AddChild(Title(Tr("EDITOR_GUIDE_TITLE")));
        for (int i = 1; i <= 7; i++)
            box.AddChild(new Label { Text = Tr("EDITOR_GUIDE_" + i), AutowrapMode = TextServer.AutowrapMode.WordSmart, CustomMinimumSize = new Vector2(530, 0) });
        box.AddChild(Button(Tr("EDITOR_GUIDE_CLOSE"), () => ShowGuide(false)));
        _guide.Visible = false;
    }

    private static PanelContainer Panel(CanvasLayer ui, Vector2 pos, Vector2 size, bool anchorRight = false, bool anchorBottom = false)
    {
        var p = new PanelContainer();
        if (anchorRight) { p.AnchorLeft = 1; p.AnchorRight = 1; }
        if (anchorBottom) p.AnchorBottom = 1;
        p.OffsetLeft = pos.X;
        p.OffsetTop = pos.Y;
        p.OffsetRight = pos.X + size.X;
        p.OffsetBottom = anchorBottom ? -16 : pos.Y + size.Y;
        Paper.ApplyWorkshop(p); // sanat turu v0.44: atölye panelleri oyunun ortak kâğıt temasında (ceviz düğmeler, rozetler)
        ui.AddChild(p);
        return p;
    }

    private static Label Title(string text)
    {
        var l = new Label { Text = text };
        l.AddThemeFontSizeOverride("font_size", 22);
        return l;
    }

    private static ProgressBar Bar(Container parent)
    {
        var b = new ProgressBar { MinValue = 0, MaxValue = 100, CustomMinimumSize = new Vector2(0, 18), ShowPercentage = false };
        parent.AddChild(b);
        return b;
    }

    private static Button Button(string text, System.Action onPress, string tip = "")
    {
        var b = new Button { Text = text, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, TooltipText = tip };
        b.Pressed += onPress;
        return b;
    }

    private void FillPartList()
    {
        _partList.Clear();
        _listedParts.Clear();
        int sel = _categoryFilter.Selected;
        foreach (var p in _data.Catalog.Parts.Values.OrderBy(p => p.Category).ThenBy(p => p.Id))
        {
            if (sel > 0 && (int)p.Category != sel - 1) continue;
            if (_tierFilter is { Selected: > 0 } && p.Tier != _tierFilter.Selected) continue;
            if (Variants.VariantOf(p.Id) is { } vr)
            {
                int vf = _variantFilter?.Selected ?? 0;
                bool owned = _career && Available(p.Id) > 0;
                if (vf == 0 && !owned) continue;
                if (vf >= 2 && _variantIds[vf - 2] != vr) continue;
            }
            else if (_variantFilter is { Selected: >= 2 }) continue;
            if (_onlyUsable is { ButtonPressed: true } && (Session.Sim is { } us && Research.PartLocked(us, p.Id) || _career && Available(p.Id) <= 0)) continue;
            if (_search is { Text.Length: > 0 } && !PartNames.Name(p.Id).Contains(_search.Text, System.StringComparison.CurrentCultureIgnoreCase)
                && !p.Id.Contains(_search.Text, System.StringComparison.OrdinalIgnoreCase)) continue;
            _listedParts.Add(p);
            var icon = Uzay.Sim.World.Logistics.IsCorridor(p) || Uzay.Sim.World.Logistics.IsQuarters(p) ? null : ShipArt.Part(p.Art)?.Lit.DiffuseTexture;
            int idx = _partList.AddItem(PartLabel(p), icon);
            _partList.SetItemTooltip(idx, PartTooltip(p));
        }
        _partList.FixedIconSize = new Vector2I(48, 32);
        if (_career) RefreshPartCounts();
    }

    private string PartLabel(PartDef p) =>
        $"{ResearchPanel.TierBadge(p.Tier)} {PartNames.Name(p.Id)}{(_career ? $"  ×{Mathf.Max(Available(p.Id), 0)}" : "")}  ({p.Width}×{p.Height}, {p.Mass:0.#} t)";

    /// <summary>Kariyerde parça sayılarını günceller (liste yeniden kurulmaz, seçim korunur).</summary>
    private void RefreshPartCounts()
    {
        for (int i = 0; i < _listedParts.Count; i++)
        {
            _partList.SetItemText(i, PartLabel(_listedParts[i]));
            _partList.SetItemCustomFgColor(i, Available(_listedParts[i].Id) > 0 ? new Color(0.95f, 0.95f, 0.95f) : new Color(0.5f, 0.5f, 0.5f, 0.7f));
        }
    }

    private string PartTooltip(PartDef p)
    {
        var lines = new List<string> { $"{PartNames.Name(p.Id)}  ({ResearchPanel.TierBadge(p.Tier)})", Tr("PART_DESC_" + p.Category.ToString().ToUpperInvariant()) };
        if (Tr("PART_DESC_" + p.Id.ToUpperInvariant()) is var own && own != "PART_DESC_" + p.Id.ToUpperInvariant()) lines.Add(own);
        if (Session.Sim is { } rs && Research.PartLocked(rs, p.Id) && Research.UnlockerOf(p.Id) is { } ut)
            lines.Add(string.Format(Tr("TIER_NEEDS_TECH"), Tr("TECH_" + ut.Id.ToUpperInvariant()), ut.Era));
        if (p.Unique) lines.Add(Tr("PART_UNIQUE"));
        if (Variants.VariantOf(p.Id) is { } vr)
        {
            lines.Add(Tr("VARIANT_DESC_" + vr.ToUpperInvariant()));
            if (Session.Sim is { } vs && Research.PartLocked(vs, p.Id) && Variants.Defs.TryGetValue(vr, out var vd) && vd.Tech is { } vt)
                lines.Add(string.Format(Tr("TIER_NEEDS_TECH"), Tr("TECH_" + vt.ToUpperInvariant()), Research.Techs.First(t => t.Id == vt).Era));
        }
        // sabit / taret ayrımı (kullanıcı 13.12: önemli)
        if (p.Category == PartCategory.Weapon) lines.Add(Tr("PART_FIXED"));
        if (p.Category == PartCategory.Turret) lines.Add(string.Format(Tr("PART_TURRET_INFO"), Mathf.RadToDeg(p.TurnRate).ToString("0")));
        if (p.IsGun && !p.HasTag("pd")) lines.Add(Tr("PART_SIZE_" + p.WeaponSize));
        if (p.HasTag("pd")) lines.Add(Tr("PART_TIP_PD"));
        if (p.HasTag("ion")) lines.Add(Tr("PART_TIP_ION"));
        if (p.Homing > 0) lines.Add(Tr("PART_TIP_HOMING"));
        if (p.Magazine > 0) lines.Add(string.Format(Tr("PART_TIP_MAG"), p.Magazine));
        if (p.RepairRate > 0) lines.Add(string.Format(Tr("PART_TIP_REPAIR"), p.RepairRate.ToString("0.#")));
        if (p.Drones > 0) lines.Add(string.Format(Tr("PART_TIP_DRONES"), p.Drones));
        if (p.MineRate > 0) lines.Add(string.Format(Tr("PART_TIP_MINE"), p.MineRate.ToString("0.#")));
        lines.Add("");
        lines.Add(string.Format(Tr("PART_TIP_SIZE"), p.Width, p.Height));
        lines.Add($"{Tr("STAT_MASS")}: {p.Mass:0.#}");
        if (p.PowerOutput > 0) lines.Add($"{Tr("STAT_POWER")}: +{p.PowerOutput:0.#}");
        if (p.PowerDraw > 0) lines.Add($"{Tr("STAT_POWER")}: -{p.PowerDraw:0.#}");
        if (p.Thrust > 0) lines.Add($"{Tr("EDITOR_THRUST")}: {p.Thrust:0}");
        if (p.IsGun) lines.Add($"{Tr("EDITOR_DPS")}: {p.Damage * p.FireRate:0.#}  ({Tr("EDITOR_RANGE")} {p.Range:0})");
        if (p.ShieldCapacity > 0) lines.Add($"{Tr("HUD_SHIELD")}: {p.ShieldCapacity:0}");
        if (p.Cargo > 0) lines.Add($"{Tr("STAT_CARGO")}: {p.Cargo:0}");
        lines.Add($"{Tr("STAT_HP")}: {p.Hp:0}");
        return string.Join("\n", lines);
    }

    private void FillLoadPicker()
    {
        _loadPicker.Clear();
        _loadPicker.AddItem("—");
        // hazır şablonlar rol etiketiyle (görev 157)
        foreach (var bp in _data.Blueprints)
        {
            var d = ShipBuilder.Build(bp, _data.Catalog, _data.Build).Design;
            string role = d is null ? "" : $"[{Tr("DESIGN_ROLE_" + DesignTools.Role(d))}] ";
            _loadPicker.AddItem(role + (string.IsNullOrEmpty(bp.NameKey) ? bp.Id : Tr(bp.NameKey)));
        }
    }

    private void SelectHullInPicker()
    {
        int i = PlayerHulls.Select(x => x.Id).ToList().IndexOf(_hull.Id);
        if (i >= 0) _hullPicker.Select(i);
    }

    private void UpdatePanel()
    {
        var d = _build.Design;
        if (d is null) return;
        var s = d.Stats;
        var perf = FlightPerformance.From(s, _data.Flight);

        _massBar.MaxValue = s.MassLimit;
        _massBar.Value = Mathf.Min(s.Mass, s.MassLimit);
        _massBar.Modulate = s.Mass > s.MassLimit ? new Color(1, 0.4f, 0.4f) : Colors.White;
        _powerBar.MaxValue = Mathf.Max(s.PowerOutput, 0.01f);
        _powerBar.Value = Mathf.Min(s.PowerDraw, s.PowerOutput);
        _powerBar.Modulate = s.PowerBalance < 0 ? new Color(1, 0.4f, 0.4f) : Colors.White;

        _statsLabel.Text =
            $"{Tr("STAT_MASS")}: {s.Mass:0.#} / {s.MassLimit:0.#}\n" +
            $"{Tr("STAT_POWER")}: {s.PowerOutput:0.#} / {s.PowerDraw:0.#}\n" +
            $"{Tr("STAT_ACCEL")}: {perf.ForwardAccel:0.0}  (±{perf.ManeuverAccel:0.0})\n" +
            $"{Tr("STAT_TOP_SPEED")}: {perf.TopSpeed:0.0}\n" +
            $"{Tr("STAT_HALF_TURN")}: {perf.HalfTurnSeconds:0.0} s\n" +
            $"{Tr("HUD_SHIELD")}: {s.ShieldCapacity:0}   {Tr("EDITOR_DPS")}: {s.Dps:0.#}\n" +
            $"{Tr("STAT_CARGO")}: {s.Cargo:0}   {Tr("STAT_HP")}: {s.Hp:0}";
        if (s.PowerBalance < 0) _statsLabel.Text += "\n" + string.Format(Tr("EDITOR_POWER_SHORT"), -s.PowerBalance, 100f * s.PowerOutput / Mathf.Max(0.01f, s.PowerDraw)); // güç açığı açıklaması (görev 332)
        // sabit/taret özeti (görev 403): kaç sabit, kaç taret ve her birinin ham DPS'i
        if (_build.Design is { } wd && wd.Parts.Any(p => p.Def.IsGun))
        {
            var guns = wd.Parts.Where(p => p.Def.IsGun).ToList();
            float Dps(IEnumerable<Uzay.Sim.Ships.PlacedPart> l) => l.Sum(p => p.Def.Damage * p.Def.FireRate * Mathf.Max(1, p.Def.Pellets));
            var fixedG = guns.Where(p => p.Def.Category != PartCategory.Turret).ToList();
            var turrets = guns.Where(p => p.Def.Category == PartCategory.Turret).ToList();
            _statsLabel.Text += "\n" + string.Format(Tr("EDITOR_GUN_SUMMARY"), fixedG.Count, Dps(fixedG), turrets.Count, Dps(turrets));
            // atış açısı kapsaması (görev 457): 10°'lik dilimlerden kaçına en az bir silah dönebiliyor
            float gim = Session.Sim is { } gs && Uzay.Sim.World.Research.Has(gs, "t_gimbal") ? Uzay.Sim.World.Round17.GimbalTech : _data.Combat.GimbalDegrees;
            int covered = 0;
            for (int b = 0; b < 36; b++)
            {
                float dir = b * 10f + 5f;
                if (turrets.Count > 0 || fixedG.Any(g => Mathf.Abs(Mathf.Wrap(dir - g.Rot, -180f, 180f)) <= gim + 5f)) covered++;
            }
            _statsLabel.Text += "\n" + string.Format(Tr("EDITOR_ARC_COVERAGE"), covered * 100 / 36, turrets.Count > 0 ? Tr("EDITOR_ARC_TURRET") : Tr("EDITOR_ARC_FIXED"));
        }
        // iç düzen (Cosmoteer): tayfa, ikmal, müdahale, kapı
        if (_build.Design is { } cd)
        {
            var lg = Uzay.Sim.World.Logistics.For(cd);
            var room = Uzay.Sim.World.Interior.For(cd);
            _statsLabel.Text += "\n" + string.Format(Tr("EDITOR_CREW_LINE"), lg.Runners, lg.Factor * 100f, room.AvgResponse * 100f, room.Doors.Count, lg.Corridors, lg.Quarters);
        }
        // maliyet dökümü (görev 268): gövde + kategoriye göre parçalar, en yüksek kademe
        if (_build.Design is { } bd)
        {
            var byCat = bd.Parts.GroupBy(p => p.Def.Category).Select(g => (cat: g.Key, sum: g.Sum(p => p.Def.Price))).OrderByDescending(x => x.sum).Take(4);
            _statsLabel.Text += "\n" + string.Format(Tr("EDITOR_COST_LINE"), bd.Hull.Price + bd.Parts.Sum(p => p.Def.Price), bd.Hull.Price,
                string.Join(", ", byCat.Select(x => $"{Tr("CAT_" + x.cat.ToString().ToUpperInvariant())} {x.sum:0}")), ResearchPanel.TierBadge(TradePanel.DesignTier(bd)));
        }
        if (_origStats is { } o)
        {
            // mevcut gemiyle fark (görev 221): + iyi, - kötü
            var op = FlightPerformance.From(o, _data.Flight);
            string D(float v, string f = "0") => v > 0.05f ? "+" + v.ToString(f) : v < -0.05f ? v.ToString(f) : "=";
            _statsLabel.Text += "\n" + string.Format(Tr("EDITOR_COMPARE"), D(perf.TopSpeed - op.TopSpeed, "0.0"), D(s.Dps - o.Dps, "0.#"), D(s.ShieldCapacity - o.ShieldCapacity), D(s.Hp - o.Hp), D(s.Cargo - o.Cargo));
        }

        if (_build.IsValid)
            _issues.Text = $"[color=#2f7a2f]● {Tr("BUILD_VALID")}[/color]";
        else
        {
            // her sorun + nasıl düzeltilir (görev 158); aynı tür sorunun ipucu bir kez
            var seen = new HashSet<BuildIssueCode>();
            _issues.Text = string.Join("\n", _build.Issues.Select(i =>
                $"[color=#b03030]● {Tr(i.TextKey)}{(i.PartIndex >= 0 && i.PartIndex < _parts.Count ? " — " + PartNames.Name(_parts[i.PartIndex].Part) : "")}[/color]" +
                (seen.Add(i.Code) ? $"\n   [color=#6a5640][i]→ {Tr(DesignTools.FixKey(i))}[/i][/color]" : "")));
        }
        if (_flyBtn is not null)
        {
            bool blocked = _career && (!_build.IsValid || Shortages().Count > 0);
            _flyBtn.TooltipText = blocked ? Tr("EDITOR_FLY_BLOCKED") : Tr("EDITOR_FLY_TIP");
            _flyBtn.Modulate = blocked ? new Color(1, 1, 1, 0.6f) : Colors.White;
        }
        if (_build.Design is { } ad) _issues.Text += AnalysisText(ad);
        if (ShapeInfo() is { Length: > 0 } si) _issues.Text += $"\n[color=#2f5f8f]◈ {si.Replace("\n", "\n   ")}[/color]";
        foreach (var id in Shortages())
            _issues.Text += $"\n[color=#b03030]● {Tr("EDITOR_MISSING")}: {PartNames.Name(id)} ×{-Available(id)}[/color]";

        if (_careerLabel is not null)
        {
            var sim = Session.Sim;
            _careerLabel.Text = _career && sim is not null
                ? $"{Tr("HUD_CREDITS")}: {sim.Credits:0} ¢" + (HullCost != 0 ? $"\n{Tr("EDITOR_HULL_COST")}: {HullCost:0} ¢" : "")
                : Tr("HUD_SANDBOX");
        }
        if (_career) RefreshPartCounts();
    }

    // ------------------------------------------------------------------ gövde çizimi (C13)

    internal bool DrawHullOn => _drawHull;
    internal HullDef Template => _data.Catalog.Hulls.TryGetValue(_hull.Id, out var t) ? t : _hull;

    internal int Brush => _brush;
    internal (int X, int Y)? RectStart => _rectStart;

    /// <summary>Fırça altındaki hücreler (fırça boyu N×N; ayna açıksa karşı yarıda da).</summary>
    internal List<(int X, int Y)> BrushCells(int? fromX = null, int? fromY = null)
    {
        var c = MouseCell;
        int mx = Mathf.FloorToInt(c.X), my = Mathf.FloorToInt(c.Y);
        var list = new List<(int, int)>();
        if (fromX is { } fx && fromY is { } fy)
        {
            for (int y = Mathf.Min(fy, my); y <= Mathf.Max(fy, my); y++)
                for (int x = Mathf.Min(fx, mx); x <= Mathf.Max(fx, mx); x++) list.Add((x, y));
        }
        else
        {
            int o = (_brush - 1) / 2;
            for (int y = 0; y < _brush; y++) for (int x = 0; x < _brush; x++) list.Add((mx - o + x, my - o + y));
        }
        if (_mirror)
        {
            int h = _hull.Height;
            foreach (var (x, y) in list.ToList()) { var m = (x, h - 1 - y); if (!list.Contains(m)) list.Add(m); }
        }
        return list;
    }

    /// <summary>Kare kare gövde: fırça altındaki hücreleri ekler/siler; sınır dışına eklemek tuvali büyütür, parçalar kaymaz.</summary>
    private void PaintCell(bool on) => PaintCells(BrushCells(), on);

    private void PaintCells(List<(int X, int Y)> cells, bool on)
    {
        var shape = _hull.Custom ? _hull.Layout : CustomHull.FromTemplate(Template);
        cells = cells.Where(c => CustomHull.Filled(shape, c.X, c.Y) != on).ToList();
        if (cells.Count == 0) return;
        if (!on && CustomHull.Cells(shape) - cells.Count < 1) return;
        var t = Template;
        int dx = Mathf.Max(0, -cells.Min(c => c.X)), dy = Mathf.Max(0, -cells.Min(c => c.Y));
        var rows = shape.Select(r => new string('.', dx) + r).ToList();
        for (int k = 0; k < dy; k++) rows.Insert(0, "");
        while (cells.Max(c => c.Y) + dy >= rows.Count) rows.Add("");
        var canvas = rows.ToArray();
        foreach (var (x, y) in cells) canvas = CustomHull.Set(canvas, x + dx, y + dy, on);
        var (trimmed, tx, ty) = CustomHull.Trim(canvas);
        // sert sınırlar: tıklama reddedilir ve nedeni gösterilir
        if (on && CustomHull.Cells(trimmed) > CustomHull.MaxCells(t)) { ShapeRefused(string.Format(Tr("SHAPE_ERR_BIG"), CustomHull.MaxCells(t))); return; }
        if (on && (CustomHull.Width(trimmed) > CustomHull.MaxWidth(t) || trimmed.Length > CustomHull.MaxHeight(t)))
        { ShapeRefused(string.Format(Tr("SHAPE_ERR_SPAN"), CustomHull.MaxWidth(t), CustomHull.MaxHeight(t))); return; }
        Remember();
        int sx = dx - tx, sy = dy - ty;
        if (sx != 0 || sy != 0)
            for (int i = 0; i < _parts.Count; i++) _parts[i] = _parts[i] with { X = _parts[i].X + sx, Y = _parts[i].Y + sy };
        bool same = trimmed.Length == t.Height && trimmed.SequenceEqual(CustomHull.FromTemplate(t));
        _hull = same ? t : CustomHull.Make(t, trimmed);
        AudioDirector.Ui("ui_click");
        Rebuild();
    }

    /// <summary>Sıfırdan çiz: gövde küçük bir çekirdeğe iner, parçalar kalkar, çizim modu açılır (geri al ile dönülür).</summary>
    private void BlankHull()
    {
        Remember();
        var t = Template;
        int w = Mathf.Max(2, Mathf.CeilToInt(Mathf.Sqrt(CustomHull.MinCells(t)))), h = Mathf.CeilToInt(CustomHull.MinCells(t) / (float)w);
        _parts.Clear();
        _hull = CustomHull.Make(t, Enumerable.Repeat(new string('#', w), h).ToArray());
        _drawBtn.ButtonPressed = true;
        Rebuild();
        _status.Text = Tr("EDITOR_BLANK_DONE");
    }

    private void ShapeRefused(string why)
    {
        _status.Text = why;
        if (_paint >= 0) AudioDirector.Ui("ui_error");
        _paint = -1;
    }

    private void ResetShape()
    {
        if (!_hull.Custom) return;
        Remember();
        var t = Template;
        // parçalar yerinde kalır; şablon gövdenin dışında kalanlar kırmızı görünür (geri al ile dönülebilir)
        _hull = t;
        Rebuild();
        _status.Text = Tr("EDITOR_SHAPE_RESET");
    }

    private string ShapeInfo()
    {
        var t = Template;
        if (!_hull.Custom) return _drawHull ? string.Format(Tr("EDITOR_SHAPE_INFO"), t.Cells, CustomHull.MinCells(t), CustomHull.MaxCells(t), CustomHull.MaxWidth(t), CustomHull.MaxHeight(t)) : "";
        string? err = CustomHull.Check(t, _hull.Layout);
        string line = string.Format(Tr("EDITOR_SHAPE_INFO"), _hull.Cells, CustomHull.MinCells(t), CustomHull.MaxCells(t), CustomHull.MaxWidth(t), CustomHull.MaxHeight(t))
            + "\n" + string.Format(Tr("EDITOR_SHAPE_STATS"), _hull.Hp, _hull.MassLimit, _hull.Price);
        if (err is not null) line += "\n" + string.Format(Tr(err), err == "SHAPE_ERR_SMALL" ? CustomHull.MinCells(t) : CustomHull.MaxCells(t), CustomHull.MaxHeight(t));
        return line;
    }

    // ------------------------------------------------------------------ otomatik deneme

    /// <summary>"-- --editor-demo": birkaç parça koyar ve sokete yaklaşan hayalet gösterir (bulutta görsel kontrol).</summary>
    private bool _demoStill;

    private void DemoStep(double delta)
    {
        _demoTime += delta;
        if (_demoTime > 0.3 && _demoTime - delta <= 0.3)
        {
            var args = OS.GetCmdlineUserArgs();
            string? shipArg = args.FirstOrDefault(a => a.StartsWith("--editor-ship="))?.Substring("--editor-ship=".Length);
            LoadBlueprint(_data.Blueprints.First(b => b.Id == (shipArg ?? (args.Contains("--editor-heavy") ? "heavy_cruiser_mk2" : "light_scout"))));
            if (shipArg is not null) { _demoStill = true; FitZoom(); if (args.Contains("--editor-walls")) { _parts.RemoveAll(p => p.Part == "door"); Rebuild(); } return; }
            if (args.Contains("--editor-mirror")) _mirrorBtn.ButtonPressed = true;
            if (args.Contains("--editor-arcs")) _arcsBtn.ButtonPressed = true;
            if (args.Contains("--editor-guide")) ShowGuide(true);
            if (args.Contains("--editor-arena")) { FillArenaMenu(); RunArena(0); }
            if (args.Contains("--editor-budget")) { FillArenaMenu(); RunBudgetArena(1); }
            if (args.Contains("--editor-shape"))
            {
                _drawBtn.ButtonPressed = true;
                // burna kama, üst ve alta kanat: çizim fırçasını taklit et
                int w0 = _hull.Width, h0 = _hull.Height;
                for (int k = 0; k < 3; k++) for (int yy = k + 1; yy < h0 - k - 1; yy++) { _demoMouse = new NVec(w0 + k + 0.5f, yy + 0.5f); PaintCell(true); }
                for (int xx = 3; xx < 11; xx++) { _demoMouse = new NVec(xx + 0.5f, h0 + 0.5f); PaintCell(true); }
                _demoMouse = new NVec(3.5f, -0.5f); PaintCell(true);
                for (int xx = 4; xx < 11; xx++) { _demoMouse = new NVec(xx + 0.5f, 0.5f); PaintCell(true); }
                _demoMouse = new NVec(_hull.Width + 1.5f, 1.5f);
                return;
            }
            if (args.Contains("--editor-broken")) { _parts.RemoveAll(p => Def(p.Part)?.Category is PartCategory.Engine or PartCategory.Bridge); Rebuild(); }
            PickPart(Def("armor_plate")!);
            _demoMouse = new NVec(3.6f, 3.6f);
        }
        if (_drawHull || _demoStill) return;
        if (_demoTime > 1.0 && _demoTime - delta <= 1.0) LeftClick();
        if (_demoTime > 1.3 && _demoTime - delta <= 1.3) { PickPart(Def("cargo_bay")!); _demoMouse = new NVec(6.9f, 2.4f); }
        if (_demoTime > 2.2 && _demoTime - delta <= 2.2) { _demoMouse = new NVec(3.2f, 0.2f); PickPart(Def("armor_plate_wide")!); RotateGhost(90); }
    }
}

/// <summary>Editör üst katmanı: plan kâğıdı ızgarası, hayalet parça, soket parıltısı, sorunlu parçalar.</summary>
public partial class EditorOverlay : Node2D
{
    private const float U = Units.PixelsPerUnit;
    public EditorScreen Editor = null!;

    public override void _Draw()
    {
        var hull = Editor.Hull;
        if (hull is null) return;

        // Plan kâğıdı ızgarası (karar 426, ikincil) yalnız gövde hücrelerinde
        var gridCol = new Color(0.6f, 0.85f, 1f, 0.18f);
        for (int y = 0; y < hull.Height; y++)
            for (int x = 0; x < hull.Width; x++)
                if (hull.IsMountCell(x, y))
                {
                    var tl = Editor.CellToWorld(new NVec(x, y));
                    DrawRect(new Rect2(tl, new Vector2(U, U)), gridCol, false, 0.5f);
                }

        // Gövde çizimi (C13): çevrede çizilebilir alan ızgarası + fare altındaki hücre
        if (Editor.DrawHullOn)
        {
            var faint = new Color(0.95f, 0.75f, 0.4f, 0.16f);
            var tpl = Editor.Template;
            int gx = Mathf.Max(3, (CustomHull.MaxWidth(tpl) - hull.Width + 1) / 2), gy = Mathf.Max(3, (CustomHull.MaxHeight(tpl) - hull.Height + 1) / 2);
            for (int y = -gy; y < hull.Height + gy; y++)
                for (int x = -gx; x < hull.Width + gx; x++)
                    if (!hull.IsMountCell(x, y))
                        DrawRect(new Rect2(Editor.CellToWorld(new NVec(x, y)), new Vector2(U, U)), faint, false, 0.5f);
            var rs = Editor.RectStart;
            foreach (var (hx, hy) in rs is { } r0 ? Editor.BrushCells(r0.X, r0.Y) : Editor.BrushCells())
            {
                bool filled = hull.IsMountCell(hx, hy);
                var hr = new Rect2(Editor.CellToWorld(new NVec(hx, hy)), new Vector2(U, U));
                DrawRect(hr, filled ? new Color(1f, 0.4f, 0.3f, 0.25f) : new Color(0.4f, 1f, 0.5f, 0.3f));
                DrawRect(hr, filled ? new Color(1f, 0.4f, 0.3f) : new Color(0.4f, 1f, 0.5f), false, 1.5f);
            }
        }

        // Ayna ekseni (görev 156)
        if (Editor.MirrorOn)
        {
            var a = Editor.CellToWorld(new NVec(0, hull.Height / 2f));
            var b = Editor.CellToWorld(new NVec(hull.Width, hull.Height / 2f));
            DrawDashedLine(a, b, new Color(0.3f, 0.75f, 1f, 0.8f), 1f, 4f);
        }

        // Atış açıları (görev 222): sabit silah ±gimbal konisi (geminin burnu yönünde), taret tam daire
        if (Editor.ArcsOn)
        {
            float cell = Units.PixelsPerUnit;
            foreach (var pl in Editor.Placements)
            {
                var d = Editor.Def(pl.Part);
                if (d is null || !d.IsGun) continue;
                var c = WorldRect(d, pl.Rot, new NVec(pl.X, pl.Y)).GetCenter();
                float len = Mathf.Clamp(d.Range * 0.12f, 3f, 9f) * cell;
                if (d.Category == Uzay.Sim.Data.PartCategory.Turret)
                {
                    DrawArc(c, len * 0.6f, 0, Mathf.Tau, 40, new Color(0.45f, 0.85f, 1f, 0.55f), 1.2f);
                    DrawCircle(c, len * 0.6f, new Color(0.45f, 0.85f, 1f, 0.06f));
                }
                else
                {
                    float ang = Mathf.DegToRad(pl.Rot), gim = Mathf.DegToRad(Editor.Gimbal);
                    var pts = new List<Vector2> { c };
                    for (int k = 0; k <= 8; k++) pts.Add(c + Vector2.FromAngle(ang - gim + 2 * gim * k / 8f) * len);
                    DrawColoredPolygon(pts.ToArray(), new Color(1f, 0.6f, 0.3f, 0.18f));
                    DrawLine(c, c + Vector2.FromAngle(ang - gim) * len, new Color(1f, 0.6f, 0.3f, 0.8f), 1.2f);
                    DrawLine(c, c + Vector2.FromAngle(ang + gim) * len, new Color(1f, 0.6f, 0.3f, 0.8f), 1.2f);
                }
            }
        }

        // İç düzen katmanı (Cosmoteer): yaşam odasına yakınlık (yeşil hızlı, kırmızı yavaş müdahale),
        // tayfa yolları (camgöbeği enerji, turuncu mermi; uzun yol kalın ve soluk kırmızı), kapılar, zırhla kesilen silah.
        if (Editor.CrewOn && Editor.Design is { } cdes && Editor.Ghost is null && !Editor.DrawHullOn)
        {
            var room = Uzay.Sim.World.Interior.For(cdes);
            var lg = Uzay.Sim.World.Logistics.For(cdes);
            var cost = Uzay.Sim.World.Logistics.Costs(cdes);
            for (int i = 0; i < cdes.Parts.Count; i++)
            {
                var pp = cdes.Parts[i];
                if (pp.Def.Category == PartCategory.Armor) continue;
                float r = Mathf.Clamp((room.Response[i] - Uzay.Sim.World.Interior.ResponseMin) / (Uzay.Sim.World.Interior.ResponseNear - Uzay.Sim.World.Interior.ResponseMin), 0f, 1f);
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
                if (!Uzay.Sim.World.Logistics.IsSupplied(pp.Def) || i >= lg.Distance.Length) continue;
                if (!room.Routes.Any(r => r.Gun == i) || lg.Distance[i] >= (cdes.Hull.Width + cdes.Hull.Height) * Uzay.Sim.World.Logistics.BlockedPenalty - 0.01f)
                {
                    var c = Editor.CellToWorld(new NVec(pp.Rect.X + pp.Rect.W / 2, pp.Rect.Y + pp.Rect.H / 2));
                    float k = U * 0.35f;
                    DrawLine(c - new Vector2(k, k), c + new Vector2(k, k), new Color(1f, 0.25f, 0.2f), 2.5f);
                    DrawLine(c - new Vector2(k, -k), c + new Vector2(k, -k), new Color(1f, 0.25f, 0.2f), 2.5f);
                }
            }
            _ = cost;
            QueueRedraw(); // akan noktalar için
        }

        // Sorunlu ve üzerine gelinen parçalar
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
            if (i == Editor.Hover && Editor.Ghost is null)
                DrawRect(rect.Grow(1f), new Color(1f, 0.9f, 0.4f), false, 1f);
            if (Editor.Selection.Contains(pl)) // seçili (görev 184): camgöbeği dolgu + kenar
            {
                DrawRect(rect, new Color(0.35f, 0.85f, 1f, 0.22f));
                DrawRect(rect.Grow(1.5f), new Color(0.35f, 0.85f, 1f), false, 1.5f);
            }
        }

        // Hayalet parça
        var g = Editor.Ghost;
        if (g is null) return;
        var snap = Editor.Snap;
        bool ok = Editor.GhostIssue is null;
        var tint = ok ? new Color(0.45f, 1f, 0.45f, 0.75f) : new Color(1f, 0.35f, 0.35f, 0.75f);
        var grect = WorldRect(g, Editor.GhostRot, snap.Center);
        var art = Uzay.Sim.World.Logistics.IsCorridor(g) || Uzay.Sim.World.Logistics.IsQuarters(g) ? null : ShipArt.Part(g.Art);
        if (art is not null)
        {
            var size = new Vector2(g.Width * U, g.Height * U);
            DrawSetTransform(grect.GetCenter(), Mathf.DegToRad(Editor.GhostRot), Vector2.One);
            DrawTextureRect(art.Lit.DiffuseTexture, new Rect2(-size / 2f, size).Grow(ShipArt.PadPx), false, tint);
            DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
        }
        else DrawRect(grect, tint);
        DrawRect(grect, ok ? new Color(0.3f, 1f, 0.3f) : new Color(1f, 0.25f, 0.25f), false, 1.2f);
        if (Editor.MirrorOn)
        {
            var m = DesignTools.Mirror(new PartPlacement(g.Id, snap.Center.X, snap.Center.Y, Editor.GhostRot), hull);
            if (!DesignTools.OnAxis(m, hull))
                DrawRect(WorldRect(g, m.Rot, new NVec(m.X, m.Y)), new Color(0.4f, 0.8f, 1f, 0.9f), false, 1f);
        }

        // Soket parıltısı (karar 247)
        if (snap.Socket is NVec s)
        {
            var p = Editor.CellToWorld(s);
            float pulse = 0.6f + 0.4f * Mathf.Sin(Time.GetTicksMsec() * 0.01f);
            DrawCircle(p, 4.5f, new Color(1f, 0.85f, 0.3f, 0.35f * pulse));
            DrawCircle(p, 2f, new Color(1f, 0.95f, 0.6f, pulse));
        }
    }

    private Rect2 WorldRect(PartDef d, int rot, NVec center)
    {
        var (w, h) = PlacedPart.Footprint(d, rot);
        var tl = Editor.CellToWorld(center - new NVec(w / 2f, h / 2f));
        return new Rect2(tl, new Vector2(w * U, h * U));
    }
}
