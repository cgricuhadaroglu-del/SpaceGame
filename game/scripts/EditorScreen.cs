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
    // elde taşınan parçalar (atölye v2): paletten tek parça, taşınan seçim ya da yapıştırılan grup (EditorTools.cs)
    private readonly List<CarryItem> _carry = new();
    private List<PartPlacement>? _carryOrigin; // taşınan parçaların eski hali (iptalde geri konur)
    private bool _carryRepeat;                 // palet/yapıştır: koyduktan sonra elde kalır
    private NVec? _socket;
    private bool Holding => _carry.Count > 0;
    private int _hover = -1;
    // çoklu seçim ve pano (görev 184): Shift+tık seç, Ctrl+A hepsi, Ctrl+C kopyala, Ctrl+V imlece yapıştır, Delete sil
    private readonly List<PartPlacement> _sel = new();
    private List<PartPlacement> _clip = new();

    private Camera2D _camera = null!;
    private ShipView _view = null!;
    private EditorOverlay _overlay = null!;
    private int _zoomIndex = 1;

    // arayüz
    private LineEdit _search = null!; // parça arama (görev 220)
    private OptionButton _tierFilter = null!; // kademe süzgeci (görev 301)
    private OptionButton _variantFilter = null!; // varyant süzgeci (C7): 0 temel, 1 tümü, 2+ tek varyant
    private readonly List<string> _variantIds = new();
    private CheckBox _onlyUsable = null!; // yalnız kullanılabilir (görev 316)
    private CheckButton _arcsBtn = null!; // atış açıları (görev 222)
    private CheckButton _crewBtn = null!; // tayfa yolları + kapılar + müdahale (iç düzen, Cosmoteer)
    private bool _crewLayer;
    private StanceDef _stance = StanceDef.Default; // savaş duruşu tasarımla kaydedilir (GAP 2)
    private OptionButton _stanceDist = null!, _stanceFace = null!;
    private CheckBox _stanceOrbit = null!;
    private bool _arcs;
    private ShipStats? _origStats; // mevcut gemiyle kıyas (görev 221)
    private OptionButton _hullPicker = null!;
    private OptionButton _loadPicker = null!;
    private LineEdit _nameEdit = null!;
    private RichTextLabel _statsLabel = null!;
    private ProgressBar _massBar = null!, _powerBar = null!, _heatBar = null!;
    private Label _massText = null!, _powerText = null!, _heatText = null!;
    private RichTextLabel _issues = null!;
    private RichTextLabel _hint = null!;
    private string _hintRaw = "";
    private PanelContainer _toast = null!;
    private string _toastText = "";
    private double _toastTime;
    private Label _flyWhy = null!;
    private Button _corrTile = null!;
    private Label _status = null!;
    private readonly List<PartDef> _listedParts = new();

    // kariyer: parçalar envanterden gelir (Session.Sim); kum havuzunda sınırsız
    private bool _career;
    private readonly Dictionary<string, int> _stock = new();
    private HullDef? _origHull;
    private RichTextLabel _careerLabel = null!;
    private Station? _yard;                              // yanaşık istasyon: tersane (parça burada satın alınır)
    private readonly HashSet<string> _buyable = new();

    // 8. tur kolaylıkları (görev 155-161)
    private readonly EditHistory<(HullDef Hull, List<PartPlacement> Parts)> _history = new();
    private int _mirrorMode; // 0 kapalı, 1 borda, 2 baş/kıç, 3 dört yön
    private bool _grid = true;
    private Button _undoBtn = null!, _redoBtn = null!, _flyBtn = null!;
    private CheckButton _gridBtn = null!, _drawBtn = null!, _linksBtn = null!;
    private OptionButton _mirrorPick = null!;
    private bool _links;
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

        _view = new ShipView { Name = "Preview", Showcase = true };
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
        _origStats ??= _build.Design?.Stats; // kum havuzunda fark = açılan tasarıma göre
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
        DropCarry();
        _hull = st.Hull;
        _parts.Clear();
        _parts.AddRange(st.Parts);
        SelectHullInPicker();
        Rebuild();
        UpdateUndoButtons();
    }

    private void Undo()
    {
        if (Holding) CancelGhost();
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
        if (Session.Sim is null && OS.GetCmdlineUserArgs().Contains("--editor-career"))
        {
            // bulutta görsel kontrol: tek sistemlik dünya, başlangıç gemisi bir istasyona yanaşık, 1500 kredi
            var demo = new Uzay.Sim.Simulation(_data.Flight, _data.Combat);
            demo.SetupGalaxy(GalaxyGenerator.Generate(_data.Galaxy with { SystemCount = 1 }, _data.Economy, 4242), _data.Economy);
            demo.Catalog = _data.Catalog;
            var first = ShipBuilder.Build(_data.Blueprints.First(b => b.Id == _data.Economy.BasicShip), _data.Catalog, _data.Build).Design!;
            demo.PlayerShipId = demo.Spawn(first, demo.Stations[0].Position).Id;
            demo.Credits = 1500;
            Session.Sim = demo;
            Session.EditBlueprint = first.Blueprint;
        }
        var sim = Session.Sim;
        _career = sim is not null && !Session.Sandbox;
        _stock.Clear();
        _buyable.Clear();
        if (!_career || sim is null) return;
        foreach (var (id, n) in sim.Inventory) _stock[id] = n;
        if (sim.PlayerShip is { } ship)
        {
            foreach (var pp in ship.Design.Blueprint.Parts)
                _stock[pp.Part] = _stock.GetValueOrDefault(pp.Part) + 1;
            _origHull = ship.Design.Hull;
            _origStats = ship.Design.Stats;
            _yard = sim.DockedStation(ship);
        }
        // tersane (atölye v2): araştırması açık her parça burada satın alınır
        foreach (var p in _data.Catalog.Parts.Values)
            if (Workbench.CanBuy(sim, _yard, p)) _buyable.Add(p.Id);
    }

    private int Used(string id) => _parts.Count(p => p.Part == id) + (_carryOrigin is not null ? _carry.Count(c => c.Def.Id == id) : 0);
    private int Owned(string id) => _stock.GetValueOrDefault(id) - Used(id);
    /// <summary>Daha kaç tane konabilir: kum havuzunda ve tersanenin sattığı parçada sınırsız, yoksa eldeki kadar.</summary>
    private int Available(string id) => !_career || _buyable.Contains(id) ? 9999 : Owned(id);
    private float PriceOf(PartDef p) => _career && _yard is not null ? Workbench.UnitPrice(_yard, p) : p.Price;

    private Workbench.Quote CurrentQuote() =>
        Workbench.For(Session.Sim!, _yard, _data.Catalog, _stock, _parts.Select(p => p.Part).Concat(_carryOrigin is not null ? _carry.Select(c => c.Def.Id) : Enumerable.Empty<string>()));

    /// <summary>Atölyede seçilebilen gövdeler (NPC gövdeleri hariç).</summary>
    private System.Collections.Generic.List<HullDef> PlayerHulls => _data.Catalog.Hulls.Values
        .Where(h => !h.NpcOnly && (!Session.Demo || Uzay.Sim.World.DemoMode.Hulls.Contains(h.Id))).ToList();

    private float HullCost => !_career ? 0 : Workbench.HullCost(_origHull, _hull, Session.Sim?.Economy.PartResale ?? 0.5f);

    private List<string> Shortages() => !_career ? new List<string>() : CurrentQuote().Missing.Keys.ToList();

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
        for (int i = 0; i < Zooms.Length; i++)
            if (_hull.Width * u * Zooms[i] <= freeW * (i == 0 ? 0.6f : 0.8f) && _hull.Height * u * Zooms[i] <= freeH * (i == 0 ? 0.6f : 0.85f)) { _zoomIndex = i; return; }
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
    internal IReadOnlyList<CarryItem> Carry => _carry;
    internal NVec? Socket => _socket;
    internal bool CarryIsMove => _carryOrigin is not null;
    internal int MirrorMode => _mirrorMode;
    internal bool LinksOn => _links;
    internal (NVec A, NVec B)? Box => _boxStart is { } b ? (b, MouseCell) : null;
    internal int Hover => _hover;
    internal IReadOnlyList<PartPlacement> Selection => _sel;
    internal bool MirrorOn => _mirrorMode != 0;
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
            if (_origHull?.Id != _hull.Id && Research.HullLocked(sim, _hull.Id)) { _status.Text = Tr("EDITOR_HULL_LOCKED"); AudioDirector.Ui("ui_error"); return; }
            // büyük gövde (XL/XXL) yalnız büyümüş istasyonun tersanesinde (docs/gemi-olcegi.md)
            if ((_origHull is null || _origHull.Id != _hull.Id || _hull.SizeClass > _origHull.SizeClass) && sim.PlayerShip is { } ps && sim.DockedStation(ps) is { } yard && _hull.SizeClass > Shipyard.MaxClass(yard))
            { _status.Text = Tr("EDITOR_YARD_TOO_SMALL"); return; }
            CancelGhost();
            var q = CurrentQuote();
            float hullCost = HullCost;
            if (q.Cost + hullCost > sim.Credits) { _status.Text = string.Format(Tr("EDITOR_CANT_AFFORD"), q.Cost + hullCost, sim.Credits); AudioDirector.Ui("ui_error"); return; }
            if (Workbench.Apply(sim, q, _stock, _parts.Select(p => p.Part), hullCost) != TradeResult.Ok) { _status.Text = Tr("EDITOR_CANT_APPLY"); return; }
            bp = CurrentBlueprint();
        }
        Session.FlyBlueprint = bp;
        GetTree().ChangeSceneToFile("res://scenes/Main.tscn");
    }

    /// <summary>Test savaşı (görev 185): envanter ve kredi harcanmaz, oyun kaydı değişmez.</summary>
    private void TestFight()
    {
        if (_build.Design is null || !_build.IsValid) { _status.Text = Tr("EDITOR_TEST_FIGHT_INVALID"); return; }
        CancelGhost();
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
            string col = f.Severity == 2 ? EditorSkin.Bad : f.Severity == 1 ? EditorSkin.Warn : EditorSkin.Info;
            string mark = f.Severity == 2 ? "✕" : f.Severity == 1 ? "▲" : "◈";
            sb.Append($"\n[color={col}]{mark} {string.Format(Tr(f.Key), f.Value)}[/color]");
        }
        float tto = Uzay.Sim.World.Heat.TimeToOverheat(d), tov = Uzay.Sim.World.Heat.TimeToOverheat(d, true);
        sb.Append($"\n[color={EditorSkin.Dim}]{string.Format(Tr("ANALYSIS_HEAT_LINE"), Uzay.Sim.World.Heat.Generation(d), Uzay.Sim.World.Heat.Cool(d),
            float.IsInfinity(tto) ? Tr("ANALYSIS_NEVER") : $"{tto:0}", float.IsInfinity(tov) ? Tr("ANALYSIS_NEVER") : $"{tov:0}")}[/color]");
        var lay = Uzay.Sim.World.Layout.For(d);
        if (lay.ReactorLinked + lay.RadiatorLinked > 0)
            sb.Append($"\n[color={EditorSkin.Good}]● {string.Format(Tr("ANALYSIS_LAYOUT"), lay.ReactorLinked, lay.RadiatorLinked)}[/color]");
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
        EditorSkin.Apply(p); // v0.48: koyu tersane görünümü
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

    private string PartTooltip(PartDef p)
    {
        var lines = new List<string> { $"{PartNames.Name(p.Id)}  ({ResearchPanel.TierBadge(p.Tier)})", Tr("PART_DESC_" + p.Category.ToString().ToUpperInvariant()) };
        if (Tr("PART_DESC_" + p.Id.ToUpperInvariant()) is var own && own != "PART_DESC_" + p.Id.ToUpperInvariant()) lines.Add(own);
        if (Session.Sim is { } rs && Research.PartLocked(rs, p.Id) && Research.UnlockerOf(p.Id) is { } ut)
            lines.Add(string.Format(Tr("TIER_NEEDS_TECH"), Tr("TECH_" + ut.Id.ToUpperInvariant()), ut.Era));
        if (p.Unique) lines.Add(Tr("PART_UNIQUE"));
        if (p.MinClass > 0) lines.Add(string.Format(Tr("PART_NEEDS_CLASS"), new[] { "S", "M", "L", "XL", "XXL" }[Mathf.Clamp(p.MinClass, 0, 4)]));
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
        if (p.Category == PartCategory.Engine)
        {
            lines.Add(Tr("ENGINE_TECH_" + Uzay.Sim.Combat.Arsenal.EngineTech(p).ToUpperInvariant()));
            if (p.Spool > 0) lines.Add(string.Format(Tr("PART_TIP_SPOOL"), p.Spool.ToString("0.#")));
        }
        if (p.Category == PartCategory.Armor && !p.HasTag("door"))
        {
            lines.Add(Tr("ARMOR_MAT_" + Uzay.Sim.Combat.Arsenal.ArmorMaterial(p).ToUpperInvariant()));
            if (p.KineticResist != 1f || p.EnergyResist != 1f || p.ExplosiveResist != 1f)
                lines.Add(string.Format(Tr("PART_TIP_RESIST"), p.KineticResist.ToString("0.##"), p.EnergyResist.ToString("0.##"), p.ExplosiveResist.ToString("0.##")));
            if (p.HasTag("crystal")) lines.Add(Tr("PART_TIP_CRYSTAL"));
        }
        if (p.HasTag("selfrepair")) lines.Add(Tr("PART_TIP_SELFREPAIR"));
        if (p.IsGun && !p.HasTag("pd"))
        {
            lines.Add($"{Tr("EDITOR_DPS")}: {p.Damage * p.SustainedRate * Mathf.Max(1, p.Pellets):0.#}  ({Tr("EDITOR_RANGE")} {p.Range:0})");
            lines.Add(string.Format(Tr("PART_TIP_ALPHA"), (p.Damage * Mathf.Max(1, p.Pellets)).ToString("0.#")));
            if (p.SpinUp > 0) lines.Add(string.Format(Tr("PART_TIP_SPINUP"), p.SpinUp.ToString("0.#")));
            if (p.Burst > 1) lines.Add(string.Format(Tr("PART_TIP_BURST"), p.Burst, p.BurstPause.ToString("0.#")));
            if (p.RangeDamage < 1f) lines.Add(string.Format(Tr("PART_TIP_RANGE_FALL"), (p.RangeDamage * 100).ToString("0")));
            if (p.RangeDamage > 1f) lines.Add(string.Format(Tr("PART_TIP_RANGE_GAIN"), (p.RangeDamage * 100).ToString("0")));
            if (p.VsShield != 1f || p.VsArmor != 1f || p.VsHull != 1f) lines.Add(string.Format(Tr("PART_TIP_VS"), p.VsShield.ToString("0.#"), p.VsArmor.ToString("0.#"), p.VsHull.ToString("0.#")));
        }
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

    // ------------------------------------------------------------------ gövde çizimi (C13)

    internal bool DrawHullOn => _drawHull;
    internal HullDef Template => _data.Catalog.Hulls.TryGetValue(_hull.Id, out var t) ? t : _hull;

    internal int Brush => _brush;
    internal (int X, int Y)? RectStart => _rectStart;

    /// <summary>Fırça altındaki hücreler (fırça boyu N×N; ayna açıksa karşı yarıda da).</summary>
    internal List<(int X, int Y)> BrushCells(int? fromX = null, int? fromY = null) => MirrorCells(BrushBase(fromX, fromY));

    /// <summary>Gövde fırçasının biçimi: '#' tam kare ya da 'a'..'p' (üçgen, pah, yuvarlak köşe; R döndürür, F çevirir).</summary>
    private char _brushShape = '#';
    internal char BrushShape => _brushShape;

    /// <summary>Fırça altındaki hücreler biçim harfiyle (ayna karşı tarafa biçimin aynasını koyar).</summary>
    internal List<(int X, int Y, char C)> BrushShaped(int? fromX = null, int? fromY = null) =>
        MirrorShaped(BrushBase(fromX, fromY).Select(c => (c.X, c.Y, _brushShape)).ToList());

    private void SetBrushShape(char ch)
    {
        _brushShape = ch;
        for (int i = 0; i < _shapeBtns.Count; i++) _shapeBtns[i].SetPressedNoSignal(i == (ch == '#' ? 0 : 1 + CellShapes.Family(ch)));
        _overlay?.QueueRedraw();
    }

    /// <summary>Ayna kipine göre biçimli hücrelerin karşı taraftaki eşleri (biçim de aynalanır).</summary>
    private List<(int X, int Y, char C)> MirrorShaped(List<(int X, int Y, char C)> list)
    {
        list = list.ToList();
        if (_mirrorMode is 1 or 3)
            foreach (var (x, y, c) in list.ToList()) { int my = _hull.Height - 1 - y; if (!list.Any(o => o.X == x && o.Y == my)) list.Add((x, my, CellShapes.FlipY(c))); }
        if (_mirrorMode is 2 or 3)
            foreach (var (x, y, c) in list.ToList()) { int mx = _hull.Width - 1 - x; if (!list.Any(o => o.X == mx && o.Y == y)) list.Add((mx, y, CellShapes.FlipX(c))); }
        return list;
    }

    /// <summary>Karenin üstünde parça var mı (biçim değiştirirken parçalı kareye dokunulmaz).</summary>
    private bool PartOver(int x, int y)
    {
        var one = new RectF(x, y, 1, 1);
        foreach (var p in _parts)
        {
            if (Def(p.Part) is not { } d) continue;
            var (w, h) = PlacedPart.Footprint(d, p.Rot);
            if (RectF.FromCenter(new NVec(p.X, p.Y), w, h).OverlapArea(one) > 0.02f) return true;
        }
        return false;
    }

    private List<(int X, int Y)> BrushBase(int? fromX = null, int? fromY = null)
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
        return list;
    }

    /// <summary>Kare kare gövde: fırça altındaki hücreleri ekler/siler; sınır dışına eklemek tuvali büyütür, parçalar kaymaz.</summary>
    private void PaintCell(bool on) => PaintBrush(on, null, null);

    /// <summary>Fırçayı (ya da Shift dikdörtgenini) uygular. Biçimli fırça var olan kareyi de o biçime çevirir; üstünde parça olan kare değişmez.</summary>
    private void PaintBrush(bool on, int? fromX, int? fromY)
    {
        if (!on) { PaintCells(BrushCells(fromX, fromY), false); return; }
        var cur = _hull.Custom ? _hull.Layout : CustomHull.FromTemplate(Template);
        PaintShaped(BrushShaped(fromX, fromY).Where(c => !(CustomHull.Filled(cur, c.X, c.Y) && PartOver(c.X, c.Y))).ToList());
    }

    /// <summary>Son gövde değişiminde ızgaranın kaydığı hücre sayısı (sola/üste kare eklenince parçalar ve elde taşınanlar kayar).</summary>
    private NVec _lastShift;

    /// <summary>Ayna kipine göre hücrelerin karşı taraftaki eşlerini ekler.</summary>
    private List<(int X, int Y)> MirrorCells(List<(int X, int Y)> list)
    {
        list = list.ToList();
        if (_mirrorMode is 1 or 3)
            foreach (var (x, y) in list.ToList()) { var m = (x, _hull.Height - 1 - y); if (!list.Contains(m)) list.Add(m); }
        if (_mirrorMode is 2 or 3)
            foreach (var (x, y) in list.ToList()) { var m = (_hull.Width - 1 - x, y); if (!list.Contains(m)) list.Add(m); }
        return list;
    }

    /// <returns>Gövde değişti mi (sınıra takılırsa ya da gövdeyi bölerse false ve nedeni durum satırında).</returns>
    private bool PaintCells(List<(int X, int Y)> cells, bool on, bool remember = true) =>
        PaintShaped(cells.Select(c => (c.X, c.Y, on ? '#' : '.')).ToList(), remember);

    /// <summary>Kareleri verilen harfe çevirir ('#' tam, '.' sök, 'a'..'p' biçimli).</summary>
    private bool PaintShaped(List<(int X, int Y, char C)> cells, bool remember = true)
    {
        _lastShift = NVec.Zero;
        var shape = _hull.Custom ? _hull.Layout : CustomHull.FromTemplate(Template);
        cells = cells.Where(c => CustomHull.At(shape, c.X, c.Y) != c.C).ToList();
        if (cells.Count == 0) return false;
        bool on = cells.Any(c => c.C != '.');
        if (!on && CustomHull.Cells(shape) - cells.Count < CustomHull.MinCells(Template)) { ShapeRefused(string.Format(Tr("SHAPE_ERR_SMALL"), CustomHull.MinCells(Template))); return false; }
        var t = Template;
        int dx = Mathf.Max(0, -cells.Min(c => c.X)), dy = Mathf.Max(0, -cells.Min(c => c.Y));
        var rows = shape.Select(r => new string('.', dx) + r).ToList();
        for (int k = 0; k < dy; k++) rows.Insert(0, "");
        while (cells.Max(c => c.Y) + dy >= rows.Count) rows.Add("");
        var canvas = rows.ToArray();
        foreach (var (x, y, ch) in cells) canvas = CustomHull.Set(canvas, x + dx, y + dy, ch);
        var (trimmed, tx, ty) = CustomHull.Trim(canvas);
        // sert sınırlar: tıklama reddedilir ve nedeni gösterilir
        if (on && CustomHull.Cells(trimmed) > CustomHull.MaxCells(t)) { ShapeRefused(string.Format(Tr("SHAPE_ERR_BIG"), CustomHull.MaxCells(t))); return false; }
        if (on && (CustomHull.Width(trimmed) > CustomHull.MaxWidth(t) || trimmed.Length > CustomHull.MaxHeight(t)))
        { ShapeRefused(string.Format(Tr("SHAPE_ERR_SPAN"), CustomHull.MaxWidth(t), CustomHull.MaxHeight(t))); return false; }
        // her kare bir başkasına değmeli: kopuk kare eklenmez, gövdeyi ikiye bölen kare sökülmez
        if (CustomHull.Connected(shape) && !CustomHull.Connected(trimmed)) { ShapeRefused(Tr("SHAPE_ERR_SPLIT")); return false; }
        if (remember) Remember();
        var half0 = HullHalf;
        int sx = dx - tx, sy = dy - ty;
        if (sx != 0 || sy != 0)
            for (int i = 0; i < _parts.Count; i++) _parts[i] = _parts[i] with { X = _parts[i].X + sx, Y = _parts[i].Y + sy };
        bool same = trimmed.Length == t.Height && trimmed.SequenceEqual(CustomHull.FromTemplate(t));
        _hull = same ? t : CustomHull.Make(t, trimmed);
        // aynı kare ekranda aynı yerde kalsın: ızgara kayması ve gövde merkezinin yer değiştirmesi kameraya eklenir
        _lastShift = new NVec(sx, sy);
        _camera.Position += Units.ToPixels(_lastShift - (HullHalf - half0));
        _camera.ForceUpdateScroll();
        if (_demoMouse is { } dm) _demoMouse = dm + _lastShift;
        AudioDirector.Ui("ui_click");
        Rebuild();
        return true;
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
    private bool _demoStill, _selfTest;

    /// <summary>"--editor-career --editor-selftest": fare akışlarını (boya, alan seç, döndür, taşı, sök, geri al) sırayla oynatır ve sonucu yazar.</summary>
    private void SelfTest(double delta)
    {
        bool At(double t) => _demoTime > t && _demoTime - delta <= t;
        void Log(string what) => GD.Print($"SELFTEST {what}: cells={_hull.Cells} parts={_parts.Count} sel={_sel.Count} carry={_carry.Count} cost={(_career ? CurrentQuote().Cost : 0):0} valid={_build.IsValid} status='{_status.Text}'");
        if (At(0.5)) { Log("start"); _lmb = true; LeftPress(false, false); Log("place+mirror"); }
        if (At(0.6)) _demoMouse = new NVec(3.5f, 0.5f);
        if (At(0.7)) _demoMouse = new NVec(4.5f, 0.5f);
        if (At(0.8)) { _lmb = false; _stroke = false; Log("after paint drag"); CancelGhost(); Undo(); Log("undo paint (one step)"); Redo(); }
        if (At(0.9)) { SetMirror(0); _demoMouse = new NVec(-1f, -1f); _lmb = true; LeftPress(false, false); }
        if (At(1.0)) _demoMouse = new NVec(_hull.Width + 1f, 1.2f);
        if (At(1.1)) { FinishBox(_boxStart!.Value, MouseCell); _boxStart = null; _lmb = false; Log("box select top row"); }
        if (At(1.2)) { Rotate(1); Log("rotate selection"); }
        if (At(1.3)) { CancelGhost(); _sel.Clear(); var p0 = _parts[^1]; _demoMouse = new NVec(p0.X, p0.Y); _lmb = true; LeftPress(false, false); Log("press on part"); }
        if (At(1.4)) _demoMouse = new NVec(_hull.Width / 2f, _hull.Height + 3f);
        if (At(1.5)) Log("dragging (off hull)");
        if (At(1.6)) { _lmb = false; PollRelease(); Log("released off hull (stays in hand)"); CancelGhost(); Log("esc puts it back"); }
        if (At(1.7)) { var p0 = _parts[0]; _demoMouse = new NVec(p0.X, p0.Y); _stroke = false; EraseAt(MouseCell); Log("erase one"); Undo(); Log("undo erase"); }
        if (At(1.8)) { _sel.Clear(); _sel.Add(_parts[^1]); CopySelection(); Paste(); Log("copy+paste in hand"); _demoMouse = new NVec(5.5f, 0.5f); }
        if (At(1.9)) { Flip(); RotateCarry(1); CancelGhost(); LoadBlueprint(_data.Blueprints.First(b => b.Id == "heavy_frigate")); Log("load other template in career"); _demoStill = true; }
        if (At(2.0))
        {
            // kare kare: gövdenin soluna parça koy, gövde altına uzasın; sonra parçayı ve kareyi sök
            int row = Enumerable.Range(0, _hull.Height).First(y => _hull.IsMountCell(0, y));
            PickPart(Def("armor_plate")!); _demoMouse = new NVec(-0.5f, row + 0.5f);
            UpdateCarry(); int before = _hull.Cells; _stroke = false; TryPlace(false);
            Log($"auto-grow hull {before}->{_hull.Cells} custom={_hull.Custom} mouse={_demoMouse}");
            CancelGhost(); _stroke = false; EraseAt(new NVec(0.5f, row + 0.5f)); _stroke = false; EraseCell(new NVec(0.5f, row + 0.5f));
            Log($"erase part then tile -> cells={_hull.Cells} custom={_hull.Custom}");
            PickPart(Def("armor_plate")!); _demoMouse = new NVec(-3.5f, row + 0.5f); UpdateCarry(); bool far = TryPlace(false);
            Log($"detached tile refused={!far}"); _demoMouse = new NVec(-0.5f, row + 0.5f);
        }
    }

    private void DemoStep(double delta)
    {
        _demoTime += delta;
        if (_demoTime > 0.3 && _demoTime - delta <= 0.3)
        {
            var args = OS.GetCmdlineUserArgs();
            if (args.Contains("--editor-career"))
            {
                // kariyer denemesi (bulutta görsel kontrol): tersaneden bir silah seç, boş bir yere tut
                _demoStill = true;
                SelectCategory((int)PartCategory.Armor + 1);
                if (_tiles.Select(t => t.Def).FirstOrDefault(d => Available(d.Id) > 0) is { } pick) { SetMirror(1); PickPart(pick); _demoMouse = new NVec(2.5f, 0.5f); }
                _selfTest = args.Contains("--editor-selftest");
                if (args.Contains("--editor-furnish")) { CancelGhost(); int n0 = _parts.Count; Furnish(); GD.Print($"SELFTEST furnish career: parts {n0} -> {_parts.Count} valid={_build.IsValid} status='{_status.Text}'"); }
                return;
            }
            string? shipArg = args.FirstOrDefault(a => a.StartsWith("--editor-ship="))?.Substring("--editor-ship=".Length);
            LoadBlueprint(_data.Blueprints.First(b => b.Id == (shipArg ?? (args.Contains("--editor-heavy") ? "heavy_cruiser_mk2" : "light_scout"))));
            if (args.Contains("--editor-furnish"))
            {
                // bulutta kontrol (v0.72): "İç düzeni tamamla" düğmesi; iki kez basılır (ikincisi "eklenecek bir şey yok" demeli)
                _demoStill = true; FitZoom(); _crewBtn.ButtonPressed = true;
                int n0 = _parts.Count; Furnish();
                GD.Print($"SELFTEST furnish {_hull.Id}: parts {n0} -> {_parts.Count} bunk={_parts.Count(p => p.Part == "bunk")} quarters={_parts.Count(p => p.Part == "quarters")} corridor={_parts.Count(p => p.Part == "corridor")} valid={_build.IsValid} status='{_status.Text}'");
                string first = _status.Text; Furnish();
                GD.Print($"SELFTEST furnish again: parts={_parts.Count} status='{_status.Text}'");
                _status.Text = first;
                return;
            }
            if (shipArg is not null) { _demoStill = true; FitZoom(); if (args.Contains("--editor-walls")) { _parts.RemoveAll(p => p.Part == "door"); Rebuild(); } return; }
            if (args.Contains("--editor-mirror")) SetMirror(1);
            if (args.Contains("--editor-mirror4")) SetMirror(3);
            if (args.Contains("--editor-links")) _linksBtn.ButtonPressed = true;
            if (args.Contains("--editor-group")) { DemoGroup(); return; }
            if (args.Contains("--editor-arcs")) _arcsBtn.ButtonPressed = true;
            if (args.Contains("--editor-guide")) ShowGuide(true);
            if (args.Contains("--editor-arena")) { FillArenaMenu(); RunArena(0); }
            if (args.Contains("--editor-budget")) { FillArenaMenu(); RunBudgetArena(1); }
            if (args.Contains("--editor-shapes"))
            {
                // bulutta kontrol (v0.55): kare içi geometriler. Boş gövdeye fırçayla dik üçgen, pah, yuvarlak köşe, üçgen; sonra biçimli zırh.
                _demoStill = true;
                BlankHull(); SetMirror(0);
                void Dab(char ch, int x, int y) { SetBrushShape(ch); _demoMouse = new NVec(x + 0.5f, y + 0.5f); PaintCell(true); }
                for (int yy = 0; yy < 4; yy++) for (int xx = 0; xx < 6; xx++) Dab('#', xx, yy);
                Dab('a', 6, 1); Dab('b', 6, 2);           // burun: iki dik üçgen
                Dab('l', 0, 0); Dab('k', 0, 3);           // kıç köşeleri pahlı
                Dab('m', 5, 0); Dab('n', 5, 3);           // ön köşeler yuvarlak
                Dab('g', 2, 4); Dab('g', 3, 4);           // altta iki üçgen diş
                GD.Print($"SELFTEST shapes painted: cells={_hull.Cells} area={_hull.Area:0.00} rows={string.Join("/", _hull.Layout)} status='{_status.Text}'");
                Dab('e', 8, 1);                           // kopuk kare: reddedilmeli
                GD.Print($"SELFTEST detached refused: cells={_hull.Cells} status='{_status.Text}'");
                _drawBtn.ButtonPressed = false; SetBrushShape('#');
                void Arm(string id, int rot, float x, float y)
                {
                    PickPart(Def(id)!); while (_carry.Count > 0 && _carry[0].Rot != rot) RotateCarry(1);
                    _demoMouse = new NVec(x, y); UpdateCarry(); _stroke = false; bool ok = TryPlace(false);
                    GD.Print($"SELFTEST {id} rot={rot} at {x},{y}: placed={ok} cells={_hull.Cells} parts={_parts.Count} status='{_status.Text}'");
                    CancelGhost();
                }
                Arm("armor_wedge", 0, 6.5f, 1.5f); Arm("armor_wedge", 90, 6.5f, 2.5f);   // var olan biçimli kareye
                Arm("armor_wedge", 180, 6.5f, 1.5f); Arm("armor_wedge", 270, 6.5f, 1.5f); Arm("armor_tri", 0, 6.5f, 1.5f); Arm("armor_wedge", 0, 6.5f, 1.5f);   // v0.64: dolu biçimli kareye ters/ayna üçgen: hepsi reddedilmeli
                Arm("armor_bevel", 270, 0.5f, 0.5f); Arm("armor_round", 0, 5.5f, 0.5f);
                Arm("armor_wedge", 90, 4.5f, 4.5f);                                         // boşluğa: altına dik üçgen kare açar
                Arm("armor_wedge", 0, 2.5f, 1.5f);                                          // tam kareye: kareyi dik üçgene çevirmeye çalışır (gövdeyi bölmezse olur)
                Arm("armor_plate", 0, 6.5f, 1.5f);                                          // dolu biçimli kareye sıradan zırh: çakışma
                Arm("bridge", 0, 4f, 1.5f); Arm("engine_small", 0, 0.5f, 1.5f); Arm("engine_small", 0, 0.5f, 2.5f); Arm("reactor_small", 0, 2f, 2f); Arm("cannon", 0, 5f, 2.5f); Arm("armor_tri", 180, 2.5f, 4.5f); Arm("engine_colossus", 0, 3.5f, 2.5f);
                GD.Print($"SELFTEST final: rows={string.Join("/", _hull.Layout)} parts={string.Join(",", _parts.Select(q => q.Part + "@" + q.Rot))} valid={_build.IsValid} issues={string.Join(",", _build.Issues.Select(i => i.Code))}");
                FitZoom();
                return;
            }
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
        if (_selfTest) SelfTest(delta);
        if (_drawHull || _demoStill) return;
        if (_demoTime > 1.0 && _demoTime - delta <= 1.0) LeftClick();
        if (_demoTime > 1.3 && _demoTime - delta <= 1.3) { PickPart(Def("cargo_bay")!); _demoMouse = new NVec(6.9f, 2.4f); }
        if (_demoTime > 2.2 && _demoTime - delta <= 2.2) { _demoMouse = new NVec(3.2f, 0.2f); PickPart(Def("armor_plate_wide")!); RotateGhost(90); }
    }
}
