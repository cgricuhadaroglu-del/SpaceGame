using System.Collections.Generic;
using System.Linq;
using Godot;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>
/// Atölye v2 arayüzü (docs/atolye-v2.md): solda resimli parça paleti (kategori sekmeleri), üstte araç çubuğu,
/// sağda canlı istatistik + bu değişikliğin bedeli, altta sabit Uygula/Kaydet/Geri.
/// </summary>
public partial class EditorScreen
{
    // palet
    private int _cat; // 0 hepsi, 1.. = PartCategory + 1
    private readonly List<Button> _catButtons = new();
    private GridContainer _tileGrid = null!;
    private readonly List<(PartDef Def, Button Btn)> _tiles = new();
    private Button? _clipBtn;
    private Button _hullTile = null!;
    private readonly List<Button> _shapeBtns = new();

    private void BuildUi()
    {
        var ui = new CanvasLayer { Layer = 5 };
        AddChild(ui);
        float rw = Mathf.Clamp(GetViewport().GetVisibleRect().Size.X * 0.25f, 300f, 360f);

        BuildPalette(ui);
        BuildToolbar(ui, rw);

        // Sağ: tasarım + canlı istatistik (kaydırılır), altta sabit düğmeler
        var right = Panel(ui, new Vector2(-rw - 16, 16), new Vector2(rw, 0), anchorRight: true, anchorBottom: true);
        var rcol = new VBoxContainer();
        right.AddChild(rcol);
        var rscroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        rcol.AddChild(rscroll);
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

        // canlı istatistik: çubuklar + sayılar
        rbox.AddChild(new HSeparator());
        (_massBar, _massText) = StatBar(rbox);
        (_powerBar, _powerText) = StatBar(rbox);
        (_heatBar, _heatText) = StatBar(rbox);
        _careerLabel = new RichTextLabel { BbcodeEnabled = true, FitContent = true, ScrollActive = false };
        rbox.AddChild(_careerLabel);
        _statsLabel = new RichTextLabel { BbcodeEnabled = true, FitContent = true, ScrollActive = false };
        rbox.AddChild(_statsLabel);
        rbox.AddChild(new HSeparator());
        _issues = new RichTextLabel { BbcodeEnabled = true, FitContent = true, CustomMinimumSize = new Vector2(0, 60), ScrollActive = false };
        rbox.AddChild(_issues);

        // yardımcılar
        rbox.AddChild(new HSeparator());
        rbox.AddChild(new Label { Text = Tr("EDITOR_HELPERS") });
        var helpers = new HFlowContainer();
        helpers.AddChild(Button(Tr("EDITOR_COMPLETE"), CompleteMissing, Tr("EDITOR_COMPLETE_TIP")));
        helpers.AddChild(Button(Tr("EDITOR_BALANCE_POWER"), BalancePower, Tr("EDITOR_BALANCE_POWER_TIP")));
        helpers.AddChild(Button(Tr("EDITOR_OPEN_DOORS"), OpenDoors, Tr("EDITOR_OPEN_DOORS_TIP")));
        helpers.AddChild(Button(Tr("EDITOR_FURNISH"), Furnish, Tr("EDITOR_FURNISH_TIP")));
        // otomatik doldur (görev 522): rol seç, boş yerler dolsun
        var auto = new MenuButton { Text = Tr("EDITOR_AUTOFILL"), TooltipText = Tr("EDITOR_AUTOFILL_TIP"), Flat = false };
        for (int ri = 0; ri < DesignTools.AutoRoles.Length; ri++) auto.GetPopup().AddItem(Tr("AUTO_ROLE_" + DesignTools.AutoRoles[ri].ToUpperInvariant()), ri);
        auto.GetPopup().IdPressed += id => AutoFillRole(DesignTools.AutoRoles[(int)id]);
        helpers.AddChild(auto);
        rbox.AddChild(helpers);
        // savaş duruşu (Cosmoteer GAP 2): tasarımla kaydedilir, filodaki gemi böyle savaşır
        var stanceRow = new HFlowContainer { TooltipText = Tr("STANCE_TIP") };
        stanceRow.AddChild(new Label { Text = Tr("STANCE_TITLE") + ":", TooltipText = Tr("STANCE_TIP"), MouseFilter = Control.MouseFilterEnum.Pass });
        _stanceDist = new OptionButton { TooltipText = Tr("STANCE_TIP") };
        foreach (var k in CombatStance.DistanceKeys) _stanceDist.AddItem(Tr(k));
        _stanceDist.Select(_stance.Distance);
        _stanceDist.ItemSelected += i => { _stance = _stance with { Distance = (int)i }; UpdatePanel(); };
        _stanceFace = new OptionButton { TooltipText = Tr("STANCE_TIP") };
        foreach (var k in CombatStance.FacingKeys) _stanceFace.AddItem(Tr(k));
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
            SetStance(CombatStance.Suggest(sd));
            _status.Text = string.Format(Tr("EDITOR_STANCE_SUGGESTED"), Tr(CombatStance.DistanceKeys[_stance.Distance]), Tr(CombatStance.FacingKeys[_stance.Facing]));
            UpdatePanel();
        }, Tr("EDITOR_STANCE_SUGGEST_TIP")));
        rbox.AddChild(stanceRow);
        // test arenası + dosyayla düello (Cosmoteer C2/C9): kaynak harcamadan anında rapor
        var arenaRow = new HFlowContainer();
        arenaRow.AddChild(Button(Tr("EDITOR_TEST_FIGHT"), TestFight, Tr("EDITOR_TEST_FIGHT_TIP")));
        _arena = new MenuButton { Text = Tr("EDITOR_ARENA"), TooltipText = Tr("EDITOR_ARENA_TIP"), Flat = false };
        _arena.AboutToPopup += FillArenaMenu;
        _arena.GetPopup().IdPressed += id => RunArena((int)id);
        arenaRow.AddChild(_arena);
        arenaRow.AddChild(Button(Tr("EDITOR_DUEL_FOLDER"), OpenDuelFolder, Tr("EDITOR_DUEL_FOLDER_TIP")));
        rbox.AddChild(arenaRow);
        var share = new HFlowContainer();
        share.AddChild(Button(Tr("EDITOR_EXPORT"), () => _ = Export(), Tr("EDITOR_EXPORT_TIP")));
        share.AddChild(Button(Tr("EDITOR_IMPORT"), OpenImport, Tr("EDITOR_IMPORT_TIP")));
        rbox.AddChild(share);

        // sabit alt: durum + ana düğmeler
        rcol.AddChild(new HSeparator());
        _status = new Label { Modulate = UiTheme.Good.Lightened(0.25f), AutowrapMode = TextServer.AutowrapMode.WordSmart };
        rcol.AddChild(_status);
        var buttons = new HBoxContainer();
        buttons.AddChild(Button(Tr("EDITOR_NEW"), () => NewDesign(_hull), Tr("EDITOR_NEW_TIP")));
        buttons.AddChild(Button(Tr("EDITOR_SAVE"), Save, Tr("EDITOR_SAVE_TIP")));
        buttons.AddChild(Button(Tr("EDITOR_BACK"), Back, Tr("EDITOR_BACK_TIP")));
        rcol.AddChild(buttons);
        _flyBtn = ButtonStyle.Primary(Button(Tr(_career ? "EDITOR_APPLY" : "EDITOR_FLY"), FlyTest, Tr("EDITOR_FLY_TIP")));
        _flyBtn.CustomMinimumSize = new Vector2(0, 40);
        rcol.AddChild(_flyBtn);

        _flyWhy = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, Visible = false };
        _flyWhy.AddThemeFontSizeOverride("font_size", 14);
        _flyWhy.AddThemeColorOverride("font_color", UiTheme.Warn);
        rcol.AddChild(_flyWhy);

        // Alt orta: bağlama göre ipucu şeridi. Tuşlar tuş kapağı gibi görünür (kısayol her zaman göz önünde).
        var hintBox = new PanelContainer
        {
            AnchorTop = 1, AnchorBottom = 1, AnchorLeft = 0, AnchorRight = 1, GrowVertical = Control.GrowDirection.Begin,
            OffsetTop = -16, OffsetBottom = -16, OffsetLeft = 348, OffsetRight = -rw - 32, MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        hintBox.AddThemeStyleboxOverride("panel", UiTheme.HudBox(12));
        _hint = new RichTextLabel { BbcodeEnabled = true, FitContent = true, ScrollActive = false, MouseFilter = Control.MouseFilterEnum.Ignore, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _hint.AddThemeFontSizeOverride("normal_font_size", 15);
        _hint.AddThemeFontSizeOverride("bold_font_size", 15);
        hintBox.AddChild(_hint);
        ui.AddChild(hintBox);

        // Geri bildirim: her eylemin sonucu çalışma alanının üstünde kısa süre görünen bir bildirimde (yan panelin dibinde kaybolmasın)
        _toast = new PanelContainer { AnchorLeft = 0.5f, AnchorRight = 0.5f, OffsetTop = 104, GrowHorizontal = Control.GrowDirection.Both, MouseFilter = Control.MouseFilterEnum.Ignore, Visible = false };
        _toast.AddThemeStyleboxOverride("panel", UiTheme.Box(new Color(UiTheme.Panel, 0.96f), 14, new Color(UiTheme.Accent, 0.8f), 1, 16, 7));
        var toastLabel = new Label { Name = "T" };
        toastLabel.AddThemeFontSizeOverride("font_size", 16);
        toastLabel.AddThemeColorOverride("font_color", UiTheme.TextStrong);
        _toast.AddChild(toastLabel);
        ui.AddChild(_toast);

        BuildGuide(ui);
    }

    private static (ProgressBar, Label) StatBar(Container parent)
    {
        var l = new Label();
        l.AddThemeFontSizeOverride("font_size", 14);
        parent.AddChild(l);
        var b = new ProgressBar { MinValue = 0, MaxValue = 100, CustomMinimumSize = new Vector2(0, 12), ShowPercentage = false };
        parent.AddChild(b);
        return (b, l);
    }

    // ------------------------------------------------------------------ üst araç çubuğu

    private void BuildToolbar(CanvasLayer ui, float rw)
    {
        var bar = new PanelContainer { AnchorLeft = 0, AnchorRight = 1, OffsetLeft = 348, OffsetRight = -rw - 32, OffsetTop = 16, OffsetBottom = 16 };
        EditorSkin.Apply(bar, 10);
        ui.AddChild(bar);
        var row = new HFlowContainer();
        row.AddThemeConstantOverride("h_separation", 6);
        bar.AddChild(row);

        Button Tool(string text, System.Action act, string tip)
        {
            var b = new Button { Text = text, TooltipText = tip, FocusMode = Control.FocusModeEnum.None };
            b.Pressed += act;
            row.AddChild(b);
            return b;
        }
        CheckButton Toggle(string text, string tip, bool on, System.Action<bool> act)
        {
            var b = new CheckButton { Text = text, TooltipText = tip, ButtonPressed = on, FocusMode = Control.FocusModeEnum.None };
            b.Toggled += v => { act(v); _overlay.QueueRedraw(); };
            row.AddChild(b);
            return b;
        }

        _undoBtn = Tool("↶ " + Tr("EDITOR_UNDO"), Undo, Tr("EDITOR_UNDO_TIP"));
        _redoBtn = Tool("↷ " + Tr("EDITOR_REDO"), Redo, Tr("EDITOR_REDO_TIP"));
        row.AddChild(new VSeparator());
        Tool("⟳ " + Tr("EDITOR_ROTATE") + "  R", () => Rotate(1), Tr("EDITOR_ROTATE_TIP"));
        Tool("⇅ " + Tr("EDITOR_FLIP") + "  F", Flip, Tr("EDITOR_FLIP_TIP"));
        Tool(Tr("EDITOR_COPY"), CopySelection, Tr("EDITOR_COPY_TIP"));
        _clipBtn = Tool(Tr("EDITOR_PASTE"), Paste, Tr("EDITOR_PASTE_TIP"));
        Tool(Tr("EDITOR_DUPLICATE"), Duplicate, Tr("EDITOR_DUPLICATE_TIP"));
        Tool(Tr("EDITOR_DELETE") + "  Del", DeleteSelection, Tr("EDITOR_DELETE_TIP"));
        row.AddChild(new VSeparator());
        _mirrorPick = new OptionButton { TooltipText = Tr("EDITOR_MIRROR_TIP"), FocusMode = Control.FocusModeEnum.None };
        for (int m = 0; m < 4; m++) _mirrorPick.AddItem(Tr("EDITOR_MIRROR_" + m));
        _mirrorPick.ItemSelected += i => SetMirror((int)i);
        row.AddChild(_mirrorPick);
        _gridBtn = Toggle(Tr("EDITOR_GRID") + "  G", Tr("EDITOR_GRID_TIP"), _grid, on => _grid = on);
        row.AddChild(new VSeparator());
        // serbest gövde çizimi (Cosmoteer C13): sol tık/sürükle ekle, sağ tık sil
        _drawBtn = Toggle(Tr("EDITOR_DRAW_HULL"), Tr("EDITOR_DRAW_HULL_TIP"), false, on => { _drawHull = on; if (on) CancelGhost(); _paint = -1; _hullTile.SetPressedNoSignal(on); UpdatePanel(); });
        var brush = new OptionButton { TooltipText = Tr("EDITOR_BRUSH_TIP"), FocusMode = Control.FocusModeEnum.None };
        for (int bi = 1; bi <= 3; bi++) brush.AddItem(string.Format(Tr("EDITOR_BRUSH"), bi, bi));
        brush.ItemSelected += i => { _brush = (int)i + 1; _overlay.QueueRedraw(); };
        row.AddChild(brush);
        Tool(Tr("EDITOR_BLANK"), BlankHull, Tr("EDITOR_BLANK_TIP"));
        Tool(Tr("EDITOR_RESET_SHAPE"), ResetShape, Tr("EDITOR_RESET_SHAPE_TIP"));
        row.AddChild(new VSeparator());
        _crewBtn = Toggle(Tr("EDITOR_CREW_LAYER"), Tr("EDITOR_CREW_LAYER_TIP"), _crewLayer, on => _crewLayer = on);
        _arcsBtn = Toggle(Tr("EDITOR_ARCS"), Tr("EDITOR_ARCS_TIP"), _arcs, on => _arcs = on);
        _linksBtn = Toggle(Tr("EDITOR_LINKS"), Tr("EDITOR_LINKS_TIP"), _links, on => _links = on);
        Tool("? " + Tr("EDITOR_GUIDE") + "  F1", () => ShowGuide(!(_guide?.Visible ?? false)), Tr("EDITOR_GUIDE_TIP"));
    }

    /// <summary>İç düzeni tamamla: boş hücrelere yaşam odası, koridor ve kapı (InteriorFit; var olan parçaya dokunmaz).</summary>
    private void Furnish()
    {
        CancelGhost();
        var bp = CurrentBlueprint();
        var fit = InteriorFit.Furnish(bp, _data.Catalog, _data.Build);
        var parts = fit.Parts;
        // kariyer: eklenen parça depoda ya da tersanede olmalı. Kapı için zırh bölünmüşse ve kapı/levha alınamıyorsa
        // zırha dokunmayan düzene düşülür (yalnız oda ve koridor); o da alınamıyorsa alınabildiği kadarı konur.
        string? missing = Lacking(parts);
        int doors = fit.Doors;
        if (missing is not null && doors > 0)
        {
            parts = _parts.Concat(fit.Parts.Where(p => p.Part is InteriorFit.Quarters or InteriorFit.Bunk or InteriorFit.Corridor && !_parts.Contains(p))).ToList();
            doors = 0;
            missing = Lacking(parts) ?? missing;
        }
        if (Lacking(parts) is not null)
        {
            var left = parts.Where(p => !_parts.Contains(p)).GroupBy(p => p.Part).ToDictionary(g => g.Key, g => Available(g.Key));
            parts = parts.Where(p => _parts.Contains(p) || left[p.Part]-- > 0).ToList();
        }
        int rooms = parts.Count(p => p.Part is InteriorFit.Quarters or InteriorFit.Bunk) - _parts.Count(p => p.Part is InteriorFit.Quarters or InteriorFit.Bunk);
        int corridors = parts.Count(p => p.Part == InteriorFit.Corridor) - _parts.Count(p => p.Part == InteriorFit.Corridor);
        if (rooms <= 0 && corridors <= 0 && doors <= 0)
        {
            var audit = InteriorFit.Audit(bp, _data.Catalog);
            _status.Text = missing is not null ? string.Format(Tr("EDITOR_FURNISH_STOCK"), Tr("PART_" + missing.ToUpperInvariant()))
                : audit.Free == 0 ? Tr("EDITOR_FURNISH_FULL") : Tr("EDITOR_FURNISH_NONE");
            return;
        }
        Remember();
        _parts.Clear();
        _parts.AddRange(parts);
        Rebuild();
        _status.Text = string.Format(Tr("EDITOR_FURNISHED"), Mathf.Max(0, rooms), Mathf.Max(0, corridors), doors);
        AudioDirector.Ui("ui_confirm");
    }

    /// <summary>Yeni düzende eldekinden (depo + tersane) fazla istenen ilk parça; hepsi karşılanıyorsa null.</summary>
    private string? Lacking(System.Collections.Generic.IReadOnlyList<PartPlacement> parts)
    {
        foreach (var g in parts.GroupBy(p => p.Part))
        {
            int had = _parts.Count(p => p.Part == g.Key);
            if (g.Count() > had && g.Count() - had > Available(g.Key)) return g.Key;
        }
        return null;
    }

    // ------------------------------------------------------------------ parça paleti

    private void BuildPalette(CanvasLayer ui)
    {
        var left = Panel(ui, new Vector2(16, 16), new Vector2(316, 0), anchorBottom: true);
        var lbox = new VBoxContainer();
        left.AddChild(lbox);
        lbox.AddChild(Title(Tr("EDITOR_PARTS")));

        // kare kare gemi: gövde karesi paletin ilk aracı
        _hullTile = new Button { ToggleMode = true, FocusMode = Control.FocusModeEnum.None, TooltipText = Tr("EDITOR_DRAW_HULL_TIP"), CustomMinimumSize = new Vector2(0, 44), ClipText = true, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis };
        _hullTile.Pressed += () => _drawBtn.ButtonPressed = _hullTile.ButtonPressed;
        EditorSkin.StyleChip(_hullTile, UiTheme.Accent);
        lbox.AddChild(_hullTile);
        // kare içi geometriler: tam kare, dik üçgen, üçgen, pah, yuvarlak köşe (T sıradaki, R döndür, F çevir)
        var shapes = new HBoxContainer();
        shapes.AddThemeConstantOverride("separation", 4);
        _shapeBtns.Clear();
        for (int f = 0; f < 5; f++)
        {
            char ch = f == 0 ? '#' : CellShapes.Char(f - 1, 0);
            int fam = f;
            var sb = new Button
            {
                ToggleMode = true, ButtonPressed = f == 0, FocusMode = Control.FocusModeEnum.None, Icon = ShipView.ShapeIcon(ch, UiTheme.Accent.Lerp(Colors.White, 0.35f)),
                ExpandIcon = true, CustomMinimumSize = new Vector2(0, 42), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, TooltipText = Tr("EDITOR_SHAPE_" + f),
            };
            EditorSkin.StyleChip(sb, UiTheme.Accent);
            sb.Pressed += () =>
            {
                SetBrushShape(fam == 0 ? '#' : CellShapes.Char(fam - 1, _brushShape == '#' ? 0 : CellShapes.Orient(_brushShape)));
                if (!_drawHull) _drawBtn.ButtonPressed = true;
            };
            shapes.AddChild(sb);
            _shapeBtns.Add(sb);
        }
        lbox.AddChild(shapes);
        // gerçek koridor: gövde karesi gibi boyanan zemin karesi (K)
        _corrTile = new Button { FocusMode = Control.FocusModeEnum.None, TooltipText = Tr("EDITOR_CORRIDOR_TIP"), CustomMinimumSize = new Vector2(0, 40), ClipText = true, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis };
        EditorSkin.StyleChip(_corrTile, UiTheme.Info);
        _corrTile.Pressed += PickCorridor;
        lbox.AddChild(_corrTile);

        var cats = new HFlowContainer();
        cats.AddThemeConstantOverride("h_separation", 4);
        cats.AddThemeConstantOverride("v_separation", 4);
        var names = new List<string> { Tr("CAT_ALL") };
        names.AddRange(System.Enum.GetValues<PartCategory>().Select(c => Tr("CAT_" + c.ToString().ToUpperInvariant())));
        for (int i = 0; i < names.Count; i++)
        {
            int ci = i;
            var b = new Button { Text = names[i], ToggleMode = true, ButtonPressed = i == 0, FocusMode = Control.FocusModeEnum.None,
                TooltipText = i <= 9 ? string.Format(Tr("EDITOR_CAT_KEY"), i) : "" };
            b.AddThemeFontSizeOverride("font_size", 14);
            EditorSkin.StyleChip(b, i == 0 ? null : EditorSkin.Cat((PartCategory)(i - 1)));
            b.Pressed += () => SelectCategory(ci);
            cats.AddChild(b);
            _catButtons.Add(b);
        }
        lbox.AddChild(cats);

        _search = new LineEdit { PlaceholderText = Tr("EDITOR_SEARCH"), ClearButtonEnabled = true, TooltipText = Tr("EDITOR_SEARCH_TIP") };
        _search.TextChanged += _ => FillPartList();
        lbox.AddChild(_search);
        var trow = new HBoxContainer();
        _tierFilter = new OptionButton { TooltipText = Tr("EDITOR_TIER_FILTER_TIP") };
        _tierFilter.AddItem(Tr("EDITOR_TIER_ALL"));
        for (int t = 1; t <= 5; t++) _tierFilter.AddItem(ResearchPanel.TierBadge(t));
        _tierFilter.ItemSelected += _ => FillPartList();
        trow.AddChild(_tierFilter);
        _variantFilter = new OptionButton { TooltipText = Tr("EDITOR_VARIANT_FILTER_TIP"), FitToLongestItem = false, ClipText = true, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _variantFilter.AddItem(Tr("EDITOR_VARIANT_BASE"));
        _variantFilter.AddItem(Tr("EDITOR_VARIANT_ALL"));
        foreach (var v in Variants.Defs.Keys.OrderBy(k => k)) { _variantIds.Add(v); _variantFilter.AddItem(Tr("VARIANT_" + v.ToUpperInvariant())); }
        _variantFilter.ItemSelected += _ => FillPartList();
        trow.AddChild(_variantFilter);
        lbox.AddChild(trow);
        _onlyUsable = new CheckBox { Text = Tr("EDITOR_ONLY_USABLE"), TooltipText = Tr("EDITOR_ONLY_USABLE_TIP"), ButtonPressed = _career };
        _onlyUsable.Toggled += _ => FillPartList();
        lbox.AddChild(_onlyUsable);

        var scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsVertical = Control.SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(0, 300) };
        lbox.AddChild(scroll);
        _tileGrid = new GridContainer { Columns = 2, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _tileGrid.AddThemeConstantOverride("h_separation", 6);
        _tileGrid.AddThemeConstantOverride("v_separation", 6);
        scroll.AddChild(_tileGrid);
        FillPartList();
    }

    private void PickCorridor()
    {
        if (Def("corridor") is not { } cd) return;
        if (_drawBtn.ButtonPressed) _drawBtn.ButtonPressed = false;
        PickPart(cd);
    }

    /// <summary>İpucu şeridi: "Tuş: iş | Tuş: iş" metnindeki tuşları tuş kapağı gibi boyar.</summary>
    private void SetHint(string raw)
    {
        if (raw == _hintRaw) return;
        _hintRaw = raw;
        string cap = EditorSkin.Hex(UiTheme.Surface3), key = EditorSkin.Hex(UiTheme.TextStrong), dim = EditorSkin.Dim;
        var sb = new System.Text.StringBuilder("[center]");
        var lines = raw.Split('\n');
        for (int li = 0; li < lines.Length; li++)
        {
            if (li > 0) sb.Append('\n');
            var parts = lines[li].Split('|');
            for (int i = 0; i < parts.Length; i++)
            {
                string part = parts[i].Trim();
                int c = part.IndexOf(": ", System.StringComparison.Ordinal);
                if (i > 0) sb.Append($"[color={dim}]   ·   [/color]");
                if (parts.Length > 1 && c > 0 && c <= 22) sb.Append($"[bgcolor={cap}][color={key}][b] {part[..c]} [/b][/color][/bgcolor] {part[(c + 2)..]}");
                else sb.Append(part);
            }
        }
        _hint.Text = sb.Append("[/center]").ToString();
    }

    /// <summary>Durum metni değişince bildirimi 3 saniye gösterir.</summary>
    private void UpdateToast(double delta)
    {
        if (_status.Text != _toastText)
        {
            _toastText = _status.Text;
            if (_toastText.Length > 0) { _toast.GetNode<Label>("T").Text = _toastText; _toast.Visible = true; _toast.Modulate = Colors.White; _toastTime = 3.2; _toast.ResetSize(); }
        }
        if (_toastTime <= 0) return;
        _toastTime -= delta;
        _toast.Modulate = new Color(1, 1, 1, (float)Mathf.Clamp(_toastTime / 0.5, 0, 1));
        if (_toastTime <= 0) _toast.Visible = false;
    }

    private void SelectCategory(int i)
    {
        if (i < 0 || i >= _catButtons.Count) return;
        _cat = i;
        for (int k = 0; k < _catButtons.Count; k++) _catButtons[k].SetPressedNoSignal(k == i);
        FillPartList();
    }

    private void FillPartList()
    {
        foreach (var (_, b) in _tiles) b.QueueFree();
        _tiles.Clear();
        string q = _search?.Text ?? "";
        foreach (var p in _data.Catalog.Parts.Values.OrderBy(p => p.Category).ThenBy(p => p.Tier).ThenBy(p => p.Price).ThenBy(p => p.Id))
        {
            if (_cat > 0 && (int)p.Category != _cat - 1) continue;
            if (_tierFilter is { Selected: > 0 } && p.Tier != _tierFilter.Selected) continue;
            if (Variants.VariantOf(p.Id) is { } vr)
            {
                int vf = _variantFilter?.Selected ?? 0;
                bool owned = _career && Owned(p.Id) > 0;
                if (vf == 0 && !owned) continue;
                if (vf >= 2 && _variantIds[vf - 2] != vr) continue;
            }
            else if (_variantFilter is { Selected: >= 2 }) continue;
            if (_onlyUsable is { ButtonPressed: true } && (_career ? Available(p.Id) <= 0 : Session.Sim is { } us && Research.PartLocked(us, p.Id))) continue;
            if (q.Length > 0 && !PartNames.Name(p.Id).Contains(q, System.StringComparison.CurrentCultureIgnoreCase)
                && !p.Id.Contains(q, System.StringComparison.OrdinalIgnoreCase)) continue;

            var def = p;
            var icon = p.Shape is not null ? ShipView.ShapeIcon(CellShapes.Char(p.Shape, 0), p.Tier >= 4 ? new Color(0.42f, 0.44f, 0.5f) : new Color(0.6f, 0.58f, 0.55f))
                : ShipView.CodeMaterial(p) is { } pmat ? ShipView.MaterialIcon(pmat)
                : Logistics.IsCorridor(p) || Logistics.IsQuarters(p) ? null : ShipArt.Part(p.Art)?.Lit.DiffuseTexture;
            var b = new Button
            {
                Icon = icon, ExpandIcon = true, IconAlignment = HorizontalAlignment.Center, VerticalIconAlignment = VerticalAlignment.Top,
                ToggleMode = true, ClipText = true, TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis,
                CustomMinimumSize = new Vector2(136, 104), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill,
                FocusMode = Control.FocusModeEnum.None, TooltipText = PartTooltip(p),
            };
            b.AddThemeFontSizeOverride("font_size", 14);
            b.AddThemeConstantOverride("icon_max_width", 80);
            EditorSkin.StyleTile(b, EditorSkin.Cat(p.Category));
            b.Pressed += () => PickPart(def);
            _tileGrid.AddChild(b);
            _tiles.Add((p, b));
        }
        RefreshPartCounts();
        if (_carryRepeat && _carry.Count == 1) MarkPalette(_carry[0].Def);
    }

    private string TileText(PartDef p)
    {
        string line2 = _career
            ? (_buyable.Contains(p.Id) ? $"{PriceOf(p):0} ¢" : Tr("EDITOR_NOT_SOLD")) + (Owned(p.Id) > 0 ? $"   ×{Owned(p.Id)}" : "")
            : $"{p.Width}×{p.Height} · {p.Mass:0.#} t";
        return $"{ResearchPanel.TierBadge(p.Tier)} {PartNames.Name(p.Id)}\n{line2}";
    }

    /// <summary>Karo yazılarını (fiyat, depodaki adet) ve soluk/normal durumunu günceller; liste yeniden kurulmaz.</summary>
    private void RefreshPartCounts()
    {
        foreach (var (p, b) in _tiles)
        {
            b.Text = TileText(p);
            bool can = Available(p.Id) > 0;
            b.Modulate = can ? Colors.White : new Color(1, 1, 1, 0.45f);
            if (_career && Owned(p.Id) > 0) b.AddThemeColorOverride("font_color", UiTheme.Good);
            else b.RemoveThemeColorOverride("font_color");
        }
        if (_clipBtn is not null) _clipBtn.Disabled = _clip.Count == 0;
        if (_hull is not null) _hullTile.Text = string.Format(Tr("EDITOR_HULL_TILE"), CustomHull.CellPrice(Template), _hull.Cells);
        if (Def("corridor") is { } cd) _corrTile.Text = string.Format(Tr("EDITOR_CORRIDOR_TILE"), PriceOf(cd));
    }

    private void DeselectPalette()
    {
        foreach (var (_, b) in _tiles) b.SetPressedNoSignal(false);
    }

    private void MarkPalette(PartDef def)
    {
        foreach (var (p, b) in _tiles) b.SetPressedNoSignal(p == def);
    }

    // ------------------------------------------------------------------ canlı istatistik

    private static string Delta(float v, string fmt = "0", bool lowerBetter = false)
    {
        if (Mathf.Abs(v) < 0.05f) return "";
        bool good = lowerBetter ? v < 0 : v > 0;
        return $"[color={(good ? EditorSkin.Good : EditorSkin.Bad)}]{(v > 0 ? "+" : "")}{v.ToString(fmt)}[/color]";
    }

    private static void SetBar(ProgressBar bar, Label text, string label, float value, float max, string unit, int level)
    {
        bar.MaxValue = Mathf.Max(max, 0.01f);
        bar.Value = Mathf.Min(value, max);
        float fill = value / Mathf.Max(max, 0.01f);
        var col = level == 2 ? UiTheme.Bad : level == 1 || fill > 0.9f ? UiTheme.Warn : UiTheme.Good;
        var sbFill = UiTheme.Box(col, 4, null, 0, 0, 0);
        bar.AddThemeStyleboxOverride("fill", sbFill);
        bar.AddThemeStyleboxOverride("background", UiTheme.Box(UiTheme.Field, 4, UiTheme.Line, 1, 0, 0));
        text.Text = $"{label}   {value:0.#} / {max:0.#}{unit}";
        text.AddThemeColorOverride("font_color", level == 2 ? UiTheme.Bad : UiTheme.Text);
    }

    private void UpdatePanel()
    {
        var d = _build.Design;
        if (d is null) return;
        var s = d.Stats;
        var perf = FlightPerformance.From(s, _data.Flight);
        float gen = Heat.Generation(d), cool = Heat.Cool(d);
        SetBar(_massBar, _massText, Tr("STAT_MASS"), s.Mass, s.MassLimit, " t", s.Mass > s.MassLimit ? 2 : 0);
        SetBar(_powerBar, _powerText, Tr("EDITOR_POWER_USE"), s.PowerDraw, s.PowerOutput, "", s.PowerBalance < 0 ? 2 : 0);
        SetBar(_heatBar, _heatText, Tr("EDITOR_HEAT"), gen, cool, "/s", gen > cool ? 1 : 0);

        var lg = Logistics.For(d);
        var room = Interior.For(d);
        float price = d.Hull.Price + d.Parts.Sum(p => p.Def.Price);
        var o = _origStats;
        var op = o is null ? null : (FlightPerformance?)FlightPerformance.From(o, _data.Flight);
        var sb = new System.Text.StringBuilder("[table=3]");
        void Row(string label, string val, string delta) => sb.Append($"[cell][color={EditorSkin.Dim}]{label}[/color]    [/cell][cell][b]{val}[/b]  [/cell][cell]{delta}[/cell]");
        Row(Tr("STAT_TOP_SPEED"), $"{perf.TopSpeed:0.0}", op is { } a ? Delta(perf.TopSpeed - a.TopSpeed, "0.0") : "");
        Row(Tr("STAT_ACCEL"), $"{perf.ForwardAccel:0.0} (±{perf.ManeuverAccel:0.0})", op is { } b ? Delta(perf.ForwardAccel - b.ForwardAccel, "0.0") : "");
        Row(Tr("STAT_HALF_TURN"), $"{perf.HalfTurnSeconds:0.0} s", op is { } c ? Delta(perf.HalfTurnSeconds - c.HalfTurnSeconds, "0.0", true) : "");
        Row(Tr("EDITOR_DPS"), $"{s.Dps:0.#}", o is null ? "" : Delta(s.Dps - o.Dps, "0.#"));
        Row(Tr("HUD_SHIELD"), $"{s.ShieldCapacity:0}", o is null ? "" : Delta(s.ShieldCapacity - o.ShieldCapacity));
        Row(Tr("STAT_HP"), $"{s.Hp:0}", o is null ? "" : Delta(s.Hp - o.Hp));
        Row(Tr("STAT_CARGO"), $"{s.Cargo:0}", o is null ? "" : Delta(s.Cargo - o.Cargo));
        Row(Tr("EDITOR_SUPPLY"), $"%{lg.Factor * 100f:0}", "");
        Row(Tr("EDITOR_RESPONSE"), $"%{room.AvgResponse * 100f:0}", "");
        Row(Tr("EDITOR_VALUE"), $"{price:0} ¢", "");
        sb.Append("[/table]");
        if (s.PowerBalance < 0) sb.Append($"\n[color={EditorSkin.Bad}]" + string.Format(Tr("EDITOR_POWER_SHORT"), -s.PowerBalance, 100f * s.PowerOutput / Mathf.Max(0.01f, s.PowerDraw)) + "[/color]");
        // sabit/taret özeti (görev 403) ve atış açısı kapsaması (görev 457)
        if (d.Parts.Any(p => p.Def.IsGun))
        {
            var guns = d.Parts.Where(p => p.Def.IsGun).ToList();
            float Dps(IEnumerable<PlacedPart> l) => l.Sum(p => p.Def.Damage * p.Def.SustainedRate * Mathf.Max(1, p.Def.Pellets));
            var fixedG = guns.Where(p => p.Def.Category != PartCategory.Turret).ToList();
            var turrets = guns.Where(p => p.Def.Category == PartCategory.Turret).ToList();
            sb.Append("\n" + string.Format(Tr("EDITOR_GUN_SUMMARY"), fixedG.Count, Dps(fixedG), turrets.Count, Dps(turrets)));
            float gim = Session.Sim is { } gs && Research.Has(gs, "t_gimbal") ? Round17.GimbalTech : _data.Combat.GimbalDegrees;
            int covered = 0;
            for (int k = 0; k < 36; k++)
            {
                float dir = k * 10f + 5f;
                if (turrets.Count > 0 || fixedG.Any(g => Mathf.Abs(Mathf.Wrap(dir - g.Rot, -180f, 180f)) <= gim + 5f)) covered++;
            }
            sb.Append("\n" + string.Format(Tr("EDITOR_ARC_COVERAGE"), covered * 100 / 36, turrets.Count > 0 ? Tr("EDITOR_ARC_TURRET") : Tr("EDITOR_ARC_FIXED")));
        }
        sb.Append($"\n[color={EditorSkin.Dim}]" + string.Format(Tr("EDITOR_CREW_LINE"), lg.Runners, lg.Factor * 100f, room.AvgResponse * 100f, room.Doors.Count, lg.Corridors, lg.Quarters));
        sb.Append("\n" + string.Format(Tr("EDITOR_PART_COUNT"), _parts.Count, ResearchPanel.TierBadge(TradePanel.DesignTier(d))) + "[/color]");
        _statsLabel.Text = sb.ToString();

        // bu değişikliğin bedeli (tersane)
        bool cantPay = false;
        if (_career && Session.Sim is { } sim)
        {
            var q = CurrentQuote();
            float hullCost = HullCost, total = q.Cost + hullCost;
            cantPay = total > sim.Credits;
            var cb = new System.Text.StringBuilder();
            cb.Append($"[b]{Tr("HUD_CREDITS")}: {sim.Credits:0} ¢[/b]");
            if (_yard is null) cb.Append($"\n[color={EditorSkin.Warn}]{Tr("EDITOR_NO_YARD")}[/color]");
            cb.Append($"\n[color={(cantPay ? EditorSkin.Bad : total > 0 ? EditorSkin.Warn : EditorSkin.Good)}][b]{string.Format(Tr("EDITOR_CHANGE_COST"), total)}[/b][/color]");
            if (hullCost != 0) cb.Append($"\n   {Tr("EDITOR_HULL_COST")}: {hullCost:0} ¢");
            foreach (var (id, n) in q.Buy.OrderByDescending(kv => kv.Value * PriceOf(Def(kv.Key)!)).Take(6))
                cb.Append($"\n   {PartNames.Name(id)} ×{n}: {n * PriceOf(Def(id)!):0} ¢");
            if (q.Buy.Count > 6) cb.Append($"\n   {string.Format(Tr("EDITOR_MORE_ITEMS"), q.Buy.Count - 6)}");
            int back = _stock.Sum(kv => Mathf.Max(0, kv.Value - Used(kv.Key)));
            if (back > 0) cb.Append($"\n[color={EditorSkin.Dim}]{string.Format(Tr("EDITOR_TO_STORAGE"), back)}[/color]");
            _careerLabel.Text = cb.ToString();
        }
        else _careerLabel.Text = $"[color={EditorSkin.Dim}]{Tr("HUD_SANDBOX")}[/color]";

        if (_build.IsValid)
            _issues.Text = $"[color={EditorSkin.Good}]✓ {Tr("BUILD_VALID")}[/color]";
        else
        {
            // her sorun + nasıl düzeltilir (görev 158); aynı tür sorunun ipucu bir kez
            var seen = new HashSet<BuildIssueCode>();
            _issues.Text = string.Join("\n", _build.Issues.Select(i =>
                $"[color={EditorSkin.Bad}]✕ {Tr(i.TextKey)}{(i.PartIndex >= 0 && i.PartIndex < _parts.Count ? " — " + PartNames.Name(_parts[i.PartIndex].Part) : "")}[/color]" +
                (seen.Add(i.Code) ? $"\n   [color={EditorSkin.Dim}][i]→ {Tr(DesignTools.FixKey(i))}[/i][/color]" : "")));
        }
        var shortages = _career ? CurrentQuote().Missing : new Dictionary<string, int>();
        if (_flyBtn is not null)
        {
            bool blocked = _career && (!_build.IsValid || shortages.Count > 0 || cantPay);
            _flyBtn.TooltipText = blocked ? Tr(cantPay ? "EDITOR_FLY_BROKE" : "EDITOR_FLY_BLOCKED") : Tr("EDITOR_FLY_TIP");
            _flyBtn.Modulate = blocked ? new Color(1, 1, 1, 0.6f) : Colors.White;
            _flyWhy.Visible = blocked; // kapalı düğmenin nedeni ipucunda saklı kalmasın
            if (blocked) _flyWhy.Text = "▲ " + _flyBtn.TooltipText;
        }
        _issues.Text += AnalysisText(d);
        if (ShapeInfo() is { Length: > 0 } si) _issues.Text += $"\n[color={EditorSkin.Info}]◈ {si.Replace("\n", "\n   ")}[/color]";
        foreach (var (id, n) in shortages)
            _issues.Text += $"\n[color={EditorSkin.Bad}]✕ {Tr("EDITOR_MISSING")}: {PartNames.Name(id)} ×{n}[/color]";

        RefreshPartCounts();
    }
}
