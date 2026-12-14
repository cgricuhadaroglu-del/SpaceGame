using System;
using System.Linq;
using Godot;

namespace Uzay.Game;

/// <summary>Yeni oyun seçenekleri (karar 354): seed + galaksi boyutu + yıldız yoğunluğu.</summary>
public sealed record NewGameOptions(int Seed, int SystemCount, float Density, Uzay.Sim.World.DifficultyData? Difficulty = null, string? Scenario = null, bool UseLegacy = true);

/// <summary>Esc menüsü: devam, kaydet, yükle, yeni oyun, ayarlar, çık. Kâğıt panel (karar 423).</summary>
public partial class PauseMenu : CanvasLayer
{
    private PanelContainer _panel = null!;
    private VBoxContainer _main = null!;
    private VBoxContainer _settings = null!;
    private VBoxContainer _sound = null!, _access = null!, _keys = null!, _general = null!;
    private TabContainer _settingsTabs = null!;
    private PanelFit _fit = null!;
    private ScrollContainer _scroll = null!;
    /// <summary>Panel görünümü değişti (Main sahneyi yeniden kurar).</summary>
    public event Action? PanelLookChanged;
    /// <summary>Sahne yeniden kurulunca menü ayarlar sekmesinde açılsın.</summary>
    public static bool ReopenSettings;
    private GridContainer _keyGrid = null!;
    private string? _waitingKey;
    private Button _loadButton = null!;
    private Label _status = null!;

    public event Action? ResumeRequested;
    public event Action? SaveRequested;
    public event Action? LoadRequested;
    public event Action<NewGameOptions>? NewGameRequested;

    /// <summary>Seçenek değerleri: boyut (sistem sayısı) ve yoğunluk.</summary>
    public static readonly int[] Sizes = { 40, 100, 200 }; // kullanıcı kararı 13.12 20:40Z: en çok 200 sistem
    public static readonly float[] Densities = { 0.75f, 1f, 1.4f };
    private VBoxContainer _newGame = null!;
    private CheckBox _legacy = null!;

    /// <summary>Miras kutusunun metni: önceki kariyerler varsa ne kazanılacağı, yoksa gizli.</summary>
    private void RefreshLegacy()
    {
        var b = Uzay.Sim.World.Legacy.BonusFor(LegacyStore.Load(), SimSource?.Invoke()?.CareerId);
        _legacy.Visible = b is not null;
        if (b is not null) _legacy.Text = string.Format(Tr("NEW_LEGACY"), b.Careers, Tr(b.RankKey), b.Credits, b.Reputation);
    }
    private VBoxContainer _career = null!, _backups = null!, _achievements = null!, _feedback = null!, _changes = null!;
    private const string ChangesSeenFile = "user://changelog_seen.txt";
    public event System.Action<string>? LoadSlotRequested;
    /// <summary>Kariyer ekranı için güncel dünya (Main verir).</summary>
    public System.Func<Uzay.Sim.Simulation?>? SimSource { get; set; }
    private LineEdit _seed = null!;
    private OptionButton _size = null!, _density = null!, _difficulty = null!, _scenario = null!;
    private Label _scenarioText = null!;
    private string[] _scenarioIds = System.Array.Empty<string>();
    private GridContainer _customDiff = null!;
    private readonly SpinBox[] _diffSpins = new SpinBox[6];
    public event Action? QuitRequested;

    public bool IsOpen => _panel.Visible;

    public override void _Ready()
    {
        Layer = 30;
        _panel = new PanelContainer { Visible = false };
        Paper.Apply(_panel);
        _fit = Paper.Modal(_panel, 460, 760, shrink: true);
        AddChild(_panel);
        var outer = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        _panel.AddChild(outer);
        var root = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        outer.AddChild(root);
        _scroll = outer;

        // ---- ana menü (14.12 arayüz yenilemesi): Devam birincil; kalanlar gruplu, iki sütun
        _main = new VBoxContainer();
        _main.AddThemeConstantOverride("separation", 8);
        root.AddChild(_main);
        _main.AddChild(Paper.Header(Tr("MENU_TITLE"), () => ResumeRequested?.Invoke(), null, out _, out _));
        _main.AddChild(ButtonStyle.Primary(Paper.Button(Tr("MENU_RESUME"), () => ResumeRequested?.Invoke())));
        GridContainer Group(string head)
        {
            _main.AddChild(Paper.Head(Tr(head), 15));
            var g = new GridContainer { Columns = 2 };
            g.AddThemeConstantOverride("h_separation", 8);
            g.AddThemeConstantOverride("v_separation", 8);
            _main.AddChild(g);
            return g;
        }
        var game = Group("MENU_GROUP_GAME");
        game.AddChild(Paper.Button(Tr("MENU_SAVE"), () => SaveRequested?.Invoke()));
        _loadButton = Paper.Button(Tr("MENU_LOAD"), () => LoadRequested?.Invoke());
        game.AddChild(_loadButton);
        game.AddChild(Paper.Button(Tr("MENU_BACKUPS"), OpenBackups));
        game.AddChild(Paper.Button(Tr("MENU_NEW_GAME"), () => { RefreshLegacy(); Show(_newGame); }));
        var career = Group("MENU_GROUP_CAREER");
        career.AddChild(Paper.Button(Tr("MENU_CAREER"), OpenCareer));
        career.AddChild(Paper.Button(Tr("MENU_ACHIEVEMENTS"), OpenAchievements));
        career.AddChild(Paper.Button(Tr("MENU_LORE"), OpenLore));
        var log = Session.Data?.Changelog;
        bool fresh = log is not null && log.IsNewerThan(FileAccess.FileExists(ChangesSeenFile) ? FileAccess.GetFileAsString(ChangesSeenFile).Trim() : null);
        career.AddChild(Paper.Button(Tr("MENU_CHANGELOG") + (fresh ? "  ◈ " + Tr("MENU_CHANGELOG_NEW") : ""), OpenChanges));
        var other = Group("MENU_GROUP_OTHER");
        other.AddChild(Paper.Button(Tr("MENU_SETTINGS"), () => ShowSettings(true)));
        other.AddChild(Paper.Button(Tr("MENU_FEEDBACK"), OpenFeedback));
        _main.AddChild(new Control { CustomMinimumSize = new Vector2(0, 4) });
        _main.AddChild(ButtonStyle.Danger(Paper.Button(Tr("MENU_QUIT"), () => QuitRequested?.Invoke())));
        _status = new Label { HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _status.AddThemeColorOverride("font_color", UiTheme.Accent);
        _main.AddChild(_status);

        // ---- ayarlar: tek ekranda sekmeler (Genel / Ses / Erişilebilirlik / Tuşlar); önceden her biri ayrı alt sayfaydı
        _settings = new VBoxContainer { Visible = false, SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        _settings.AddThemeConstantOverride("separation", 10);
        root.AddChild(_settings);
        _settings.AddChild(Paper.Header(Tr("MENU_SETTINGS"), () => ShowSettings(false), null, out _, out _));
        _settingsTabs = new TabContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill };
        _settings.AddChild(_settingsTabs);
        VBoxContainer Page(string titleKey)
        {
            var sc = new ScrollContainer { Name = Tr(titleKey), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
            var v = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            v.AddThemeConstantOverride("separation", 10);
            sc.AddChild(v);
            _settingsTabs.AddChild(sc);
            return v;
        }
        // seçenek satırı: solda ad, sağda denetim (göz tek sütunda tarar)
        void Row(VBoxContainer box, string key, Control ctl, string? tip = null)
        {
            var row = new HBoxContainer();
            var l = new Label { Text = Tr(key), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, VerticalAlignment = VerticalAlignment.Center, TooltipText = tip ?? "", MouseFilter = tip is null ? Control.MouseFilterEnum.Ignore : Control.MouseFilterEnum.Stop };
            row.AddChild(l);
            ctl.CustomMinimumSize = new Vector2(Mathf.Max(ctl.CustomMinimumSize.X, 230), 0);
            row.AddChild(ctl);
            box.AddChild(row);
        }
        CheckButton Toggle(VBoxContainer box, string key, bool on, System.Action<bool> set, string? tip = null)
        {
            var cb = new CheckButton { Text = Tr(key), ButtonPressed = on, TooltipText = tip ?? "", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            cb.Toggled += v => { set(v); Changed(); };
            box.AddChild(cb);
            return cb;
        }
        _general = Page("SET_GENERAL");
        Toggle(_general, "SET_FULLSCREEN", Settings.Fullscreen, on => Settings.Fullscreen = on);
        var scale = new OptionButton();
        foreach (var s in Settings.UiScales) scale.AddItem($"%{s * 100:0}");
        scale.Select(Settings.UiScaleIndex);
        scale.ItemSelected += i => { Settings.UiScaleIndex = (int)i; Changed(); };
        Row(_general, "SET_UI_SCALE", scale);
        var vfx = new OptionButton();
        for (int i = 0; i < 3; i++) vfx.AddItem(Tr("SET_VFX_" + i));
        vfx.Select(Settings.VfxQuality);
        vfx.ItemSelected += i => { Settings.VfxQuality = (int)i; Changed(); };
        Row(_general, "SET_VFX", vfx);
        _general.AddChild(Paper.Note(Tr("SET_VFX_NOTE")));
        Toggle(_general, "SET_BLOOM", Settings.Bloom, on => Settings.Bloom = on, Tr("SET_BLOOM_TIP"));
        Toggle(_general, "SET_POSTFX", Settings.PostFx, on => Settings.PostFx = on, Tr("SET_POSTFX_TIP"));
        var lang = new OptionButton();
        lang.AddItem("Türkçe");
        lang.AddItem("English");
        lang.Select(TranslationServer.GetLocale().StartsWith("tr") ? 0 : 1);
        lang.ItemSelected += i => { Settings.Locale = i == 0 ? "tr" : "en"; Changed(); };
        Row(_general, "SET_LANGUAGE", lang);
        _general.AddChild(Paper.Note(Tr("SET_LANGUAGE_NOTE")));
        var look = new OptionButton();
        look.AddItem(Tr("SET_PANEL_LOOK_0"));
        look.AddItem(Tr("SET_PANEL_LOOK_1"));
        look.Select(Settings.PanelLook);
        look.ItemSelected += i => { Settings.PanelLook = (int)i; Changed(); PanelLookChanged?.Invoke(); };
        Row(_general, "SET_PANEL_LOOK", look);
        _general.AddChild(Paper.Note(Tr("SET_PANEL_LOOK_NOTE")));
        var dens = new OptionButton { FocusMode = Control.FocusModeEnum.None };
        for (int i = 0; i < 3; i++) dens.AddItem(Tr("SET_HUD_DENSITY_" + i));
        dens.Select(Settings.HudDensity);
        dens.ItemSelected += i => { Settings.HudDensity = (int)i; Changed(); };
        Row(_general, "SET_HUD_DENSITY", dens);
        _general.AddChild(Paper.Note(Tr("SET_HUD_DENSITY_NOTE")));

        // ---- ses (karar 402: kanal mikseri)
        _sound = Page("SET_SOUND");
        Slider(_sound, "SET_VOL_MASTER", Settings.VolMaster, v => Settings.VolMaster = v);
        Slider(_sound, "SET_VOL_MUSIC", Settings.VolMusic, v => Settings.VolMusic = v);
        Slider(_sound, "SET_VOL_SFX", Settings.VolSfx, v => Settings.VolSfx = v);
        Slider(_sound, "SET_VOL_UI", Settings.VolUi, v => Settings.VolUi = v);
        _sound.AddChild(Paper.Note(Tr("SET_SOUND_NOTE")));

        // ---- erişilebilirlik (karar 305, 395, 428)
        _access = Page("SET_ACCESS");
        Toggle(_access, "SET_SHAKE", Settings.ScreenShake, on => Settings.ScreenShake = on);
        Toggle(_access, "SET_DISTORT", Settings.Distortion, on => Settings.Distortion = on, Tr("SET_DISTORT_TIP"));
        Toggle(_access, "SET_ACTION_BAR", Settings.ActionBar, on => Settings.ActionBar = on, Tr("SET_ACTION_BAR_TIP"));
        Toggle(_access, "SET_MINIMAP", Settings.Minimap, v => Settings.Minimap = v, Tr("SET_MINIMAP_TIP"));
        Toggle(_access, "SET_SLOWMO", Settings.SlowMo, v => Settings.SlowMo = v, Tr("SET_SLOWMO_TIP"));
        Toggle(_access, "SET_TIPS", Settings.Tips, on => { Settings.Tips = on; if (on) Settings.TipsSeen.Clear(); });
        Toggle(_access, "SET_CRASH_REPORTS", Settings.CrashReports, on => Settings.CrashReports = on);
        var mode = new OptionButton();
        for (int i = 0; i < 3; i++) mode.AddItem(Tr("SET_ACCESS_MODE_" + i));
        mode.Select(Settings.AccessMode);
        mode.ItemSelected += i => { Settings.AccessMode = (int)i; Changed(); };
        Row(_access, "SET_ACCESS_MODE", mode);
        _access.AddChild(Paper.Note(Tr("SET_ACCESS_NOTE")));

        // ---- tuşlar (karar 383)
        _keys = Page("SET_KEYS");
        _keys.AddChild(Paper.Note(Tr("SET_KEYS_NOTE")));
        _keyGrid = new GridContainer { Columns = 2, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        _keyGrid.AddThemeConstantOverride("h_separation", 12);
        _keyGrid.AddThemeConstantOverride("v_separation", 4);
        _keys.AddChild(_keyGrid);
        _keys.AddChild(ButtonStyle.Ghost(Paper.Button(Tr("SET_KEYS_RESET"), () => { Keybinds.ResetDefaults(); Changed(); RefreshKeys(); }, false)));
        _settingsTabs.TabChanged += t => { _waitingKey = null; if (t == 3) RefreshKeys(); };
        _settings.AddChild(ButtonStyle.Ghost(Paper.Button(Tr("MENU_BACK"), () => { _waitingKey = null; ShowSettings(false); })));

        // ---- yeni oyun ekranı
        _newGame = new VBoxContainer { Visible = false };
        _newGame.AddThemeConstantOverride("separation", 8);
        root.AddChild(_newGame);
        _newGame.AddChild(Paper.Title(Tr("NEW_TITLE"), 28));
        _newGame.AddChild(new Label { Text = Tr("NEW_SEED") });
        var seedRow = new HBoxContainer();
        _seed = new LineEdit { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MaxLength = 10 };
        seedRow.AddChild(_seed);
        seedRow.AddChild(Paper.Button(Tr("NEW_RANDOM"), () => _seed.Text = Main.RandomSeed().ToString()));
        _newGame.AddChild(seedRow);
        _newGame.AddChild(new Label { Text = Tr("NEW_SIZE") });
        _size = new OptionButton();
        for (int i = 0; i < Sizes.Length; i++) _size.AddItem(Tr("NEW_SIZE_" + i));
        _size.Select(2);
        if (Session.Demo) { _size.Clear(); _size.AddItem(Tr("DEMO_SIZE")); _size.Select(0); _size.Disabled = true; }
        _newGame.AddChild(_size);
        _newGame.AddChild(new Label { Text = Tr("NEW_DENSITY") });
        _density = new OptionButton();
        for (int i = 0; i < Densities.Length; i++) _density.AddItem(Tr("NEW_DENSITY_" + i));
        _density.Select(1);
        _newGame.AddChild(_density);
        // başlangıç senaryosu (karar 339)
        _newGame.AddChild(new Label { Text = Tr("NEW_SCENARIO") });
        _scenario = new OptionButton();
        _scenarioIds = (Session.Data ??= GameData.Load()).Economy.Scenarios.Select(s => s.Id).Where(id => Uzay.Sim.World.DemoMode.AllowsScenario(Session.Demo, id)).ToArray();
        foreach (var id in _scenarioIds) _scenario.AddItem(Tr("SCENARIO_" + id.ToUpperInvariant()));
        _newGame.AddChild(_scenario);
        _scenarioText = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart, Modulate = new Color(1, 1, 1, 0.75f), CustomMinimumSize = new Vector2(0, 44) };
        _newGame.AddChild(_scenarioText);
        void ShowScenario(long i) => _scenarioText.Text = i >= 0 && i < _scenarioIds.Length ? Tr("SCENARIO_" + _scenarioIds[i].ToUpperInvariant() + "_TEXT") : "";
        _scenario.ItemSelected += ShowScenario;
        if (_scenarioIds.Length > 0) { _scenario.Select(0); ShowScenario(0); }
        // zorluk (karar 393): hazır + özel çarpanlar
        _newGame.AddChild(new Label { Text = Tr("NEW_DIFFICULTY") });
        _difficulty = new OptionButton();
        foreach (var (key, _) in Uzay.Sim.World.Difficulty.Presets) _difficulty.AddItem(Tr(key));
        _difficulty.AddItem(Tr("DIFF_CUSTOM"));
        _difficulty.Select(1);
        _newGame.AddChild(_difficulty);
        _customDiff = new GridContainer { Columns = 2, Visible = false };
        string[] keys = { "DIFF_ENEMY_DAMAGE", "DIFF_PIRATES", "DIFF_INCOME", "DIFF_REBUILD", "DIFF_START_CREDITS", "DIFF_EVENTS" };
        var n = Uzay.Sim.World.Difficulty.Normal;
        float[] vals = { n.EnemyDamage, n.PirateFrequency, n.Income, n.RebuildShare, n.StartCredits, n.EventFrequency };
        for (int i = 0; i < keys.Length; i++)
        {
            _customDiff.AddChild(new Label { Text = Tr(keys[i]), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
            _diffSpins[i] = new SpinBox { MinValue = i == 3 ? 0 : 0.25, MaxValue = i == 4 ? 10 : 3, Step = 0.05, Value = vals[i], CustomMinimumSize = new Vector2(110, 0) };
            _customDiff.AddChild(_diffSpins[i]);
        }
        _newGame.AddChild(_customDiff);
        _difficulty.ItemSelected += idx => _customDiff.Visible = idx == Uzay.Sim.World.Difficulty.Presets.Length;
        // miras (görev 65, karar 352)
        _legacy = new CheckBox { ButtonPressed = true, AutowrapMode = TextServer.AutowrapMode.WordSmart };
        _legacy.AddThemeColorOverride("font_color", Paper.Ink);
        _legacy.AddThemeColorOverride("font_pressed_color", Paper.Ink);
        _legacy.AddThemeColorOverride("font_hover_color", Paper.Ink);
        _newGame.AddChild(_legacy);
        _newGame.AddChild(new Label { Text = Tr("NEW_WARNING"), AutowrapMode = TextServer.AutowrapMode.WordSmart, Modulate = new Color(1, 1, 1, 0.7f) });
        _newGame.AddChild(ButtonStyle.Primary(Paper.Button(Tr("NEW_START"), StartNew)));
        _newGame.AddChild(ButtonStyle.Ghost(Paper.Button(Tr("MENU_BACK"), () => Show(_main))));

        // ---- kariyer özeti (karar 401)
        _career = new VBoxContainer { Visible = false };
        _career.AddThemeConstantOverride("separation", 4);
        root.AddChild(_career);

        // ---- başarımlar (karar 332)
        _achievements = new VBoxContainer { Visible = false };
        _achievements.AddThemeConstantOverride("separation", 6);
        root.AddChild(_achievements);

        // ---- neler yeni (C8)
        _changes = new VBoxContainer { Visible = false };
        _changes.AddThemeConstantOverride("separation", 6);
        root.AddChild(_changes);

        // ---- geri bildirim (karar 379)
        _feedback = new VBoxContainer { Visible = false };
        _feedback.AddThemeConstantOverride("separation", 6);
        root.AddChild(_feedback);

        // ---- yedekler (karar 394)
        _backups = new VBoxContainer { Visible = false };
        _backups.AddThemeConstantOverride("separation", 6);
        root.AddChild(_backups);
    }

    /// <summary>Başarım listesi: açılanlar üstte, açılmayanlarda ilerleme; gizliler açılana dek adsız.</summary>
    public void OpenAchievements()
    {
        foreach (var c in _achievements.GetChildren()) c.QueueFree();
        var sim = SimSource?.Invoke();
        var all = Uzay.Sim.World.Achievements.All;
        int got = sim is null ? 0 : all.Count(a => sim.Achievements.Contains(a.Id));
        _achievements.AddChild(Paper.Title(string.Format(Tr("ACH_TITLE"), got, all.Length), 28));
        var scroll = new ScrollContainer { CustomMinimumSize = new Vector2(0, 470), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        var list = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        list.AddThemeConstantOverride("separation", 6);
        scroll.AddChild(list);
        foreach (var a in all.OrderBy(a => sim is not null && sim.Achievements.Contains(a.Id) ? 0 : 1))
        {
            bool done = sim is not null && sim.Achievements.Contains(a.Id);
            float prog = sim is null ? 0 : Uzay.Sim.World.Achievements.Progress(sim, a);
            string key = "ACH_" + a.Id.ToUpperInvariant();
            bool hide = a.Hidden && !done;
            var row = new HBoxContainer();
            var mark = new Label { Text = done ? "★" : "☆", CustomMinimumSize = new Vector2(26, 0) };
            mark.AddThemeColorOverride("font_color", done ? UiTheme.Accent : UiTheme.TextFaint);
            mark.AddThemeFontSizeOverride("font_size", 22);
            row.AddChild(mark);
            var text = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
            text.AddThemeConstantOverride("separation", 0);
            var n = new Label { Text = hide ? Tr("ACH_HIDDEN") : Tr(key + "_NAME") };
            n.AddThemeColorOverride("font_color", Paper.Ink);
            var d = new Label { Text = hide ? "?" : Tr(key + "_DESC"), Modulate = new Color(1, 1, 1, 0.7f), AutowrapMode = TextServer.AutowrapMode.WordSmart };
            d.AddThemeFontSizeOverride("font_size", 13);
            text.AddChild(n); text.AddChild(d);
            row.AddChild(text);
            if (!done && !hide)
                row.AddChild(new ProgressBar { MinValue = 0, MaxValue = 1, Value = prog, ShowPercentage = false, CustomMinimumSize = new Vector2(90, 10), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter });
            row.Modulate = done ? Colors.White : new Color(1, 1, 1, 0.75f);
            list.AddChild(row);
        }
        _achievements.AddChild(scroll);
        _achievements.AddChild(ButtonStyle.Ghost(Paper.Button(Tr("MENU_BACK"), () => Show(_main))));
        Show(_achievements);
    }

    /// <summary>Kadim parçalar (görev 58): bulunan parçaların metinleri, sırayla. Başarım sayfasının kabını kullanır.</summary>
    public void OpenLore()
    {
        foreach (var c in _achievements.GetChildren()) c.QueueFree();
        var sim = SimSource?.Invoke();
        int found = sim is null ? 0 : Uzay.Sim.World.Lore.Found(sim);
        _achievements.AddChild(Paper.Title(string.Format(Tr("LORE_TITLE"), found, Uzay.Sim.World.Lore.Fragments), 28));
        var scroll = new ScrollContainer { CustomMinimumSize = new Vector2(0, 470), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        var list = new VBoxContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
        list.AddThemeConstantOverride("separation", 10);
        scroll.AddChild(list);
        var intro = new Label { Text = Tr(found == 0 ? "LORE_NONE" : "LORE_INTRO"), AutowrapMode = TextServer.AutowrapMode.WordSmart, Modulate = new Color(1, 1, 1, 0.7f) };
        intro.AddThemeColorOverride("font_color", Paper.Ink);
        list.AddChild(intro);
        for (int i = 1; i <= Uzay.Sim.World.Lore.Fragments; i++)
        {
            var l = new Label { Text = i <= found ? $"{i}. {Tr("LORE_" + i)}" : $"{i}. …", AutowrapMode = TextServer.AutowrapMode.WordSmart };
            l.AddThemeColorOverride("font_color", Paper.Ink);
            if (i > found) l.Modulate = new Color(1, 1, 1, 0.4f);
            list.AddChild(l);
        }
        if (sim is not null && Uzay.Sim.World.Lore.IsAwake(sim))
        {
            var aw = new Label { Text = Tr("LORE_AWAKE"), AutowrapMode = TextServer.AutowrapMode.WordSmart };
            aw.AddThemeColorOverride("font_color", UiTheme.Info);
            list.AddChild(aw);
        }
        _achievements.AddChild(scroll);
        _achievements.AddChild(ButtonStyle.Ghost(Paper.Button(Tr("MENU_BACK"), () => Show(_main))));
        Show(_achievements);
    }

    /// <summary>
    /// Geri bildirim formu: tür + metin + (isteğe bağlı) oyun durumu özeti, user://reports altına metin dosyası olarak kaydedilir.
    /// Ağ yok (karar 380); oyuncu dosyayı Steam forumu ya da Discord'a kendisi ekler.
    /// </summary>
    public void OpenFeedback()
    {
        foreach (var c in _feedback.GetChildren()) c.QueueFree();
        _feedback.AddChild(Paper.Title(Tr("FEEDBACK_TITLE"), 28));
        _feedback.AddChild(new Label { Text = Tr("FEEDBACK_NOTE"), AutowrapMode = TextServer.AutowrapMode.WordSmart, Modulate = new Color(1, 1, 1, 0.75f) });
        var cat = new OptionButton();
        foreach (var k in Uzay.Sim.World.Reports.Categories) cat.AddItem(Tr("FEEDBACK_CAT_" + k.ToUpperInvariant()));
        _feedback.AddChild(cat);
        var text = new TextEdit { CustomMinimumSize = new Vector2(0, 200), PlaceholderText = Tr("FEEDBACK_HINT"), WrapMode = TextEdit.LineWrappingMode.Boundary };
        _feedback.AddChild(text);
        var state = new CheckBox { Text = Tr("FEEDBACK_STATE"), ButtonPressed = true };
        state.AddThemeColorOverride("font_color", Paper.Ink);
        state.AddThemeColorOverride("font_pressed_color", Paper.Ink);
        state.AddThemeColorOverride("font_hover_color", Paper.Ink);
        _feedback.AddChild(state);
        var result = new Label { AutowrapMode = TextServer.AutowrapMode.WordSmart };
        result.AddThemeColorOverride("font_color", Paper.Ink);
        _feedback.AddChild(Paper.Button(Tr("FEEDBACK_SAVE"), () =>
        {
            var now = System.DateTime.Now;
            string body = Uzay.Sim.World.Reports.Feedback(Uzay.Sim.World.Reports.Categories[Mathf.Max(0, cat.Selected)], text.Text, $"{Main.Version} ({Session.Data?.Changelog.Channel ?? "test"})", OS.GetName(),
                now.ToString("yyyy-MM-dd HH:mm"), state.ButtonPressed ? SimSource?.Invoke() : null);
            DirAccess.MakeDirRecursiveAbsolute(CrashReporter.Dir);
            string path = ProjectSettings.GlobalizePath($"{CrashReporter.Dir}/feedback-{Uzay.Sim.World.Reports.Stamp(now)}.txt");
            System.IO.File.WriteAllText(path, body);
            result.Text = string.Format(Tr("FEEDBACK_SAVED"), path);
            text.Text = "";
        }));
        _feedback.AddChild(result);
        _feedback.AddChild(Paper.Button(Tr("FEEDBACK_OPEN_DIR"), () => OS.ShellOpen(ProjectSettings.GlobalizePath(CrashReporter.Dir))));
        _feedback.AddChild(ButtonStyle.Ghost(Paper.Button(Tr("MENU_BACK"), () => Show(_main))));
        Show(_feedback);
    }

    /// <summary>Neler yeni (C8): sürüm kanalı, son sürümlerin notları, test sürümü ve geri bildirim yolu.</summary>
    public void OpenChanges()
    {
        foreach (var c in _changes.GetChildren()) c.QueueFree();
        var log = Session.Data?.Changelog;
        _changes.AddChild(Paper.Title(Tr("CHANGELOG_TITLE"), 28));
        string channel = log?.Channel ?? "test";
        _changes.AddChild(new Label { Text = string.Format(Tr("CHANGELOG_CHANNEL"), Main.Version, Tr("CHANNEL_" + channel.ToUpperInvariant())) + "\n" + Tr("CHANNEL_" + channel.ToUpperInvariant() + "_NOTE"),
            AutowrapMode = TextServer.AutowrapMode.WordSmart, Modulate = new Color(1, 1, 1, 0.8f) });
        var text = new RichTextLabel { BbcodeEnabled = true, FitContent = true, CustomMinimumSize = new Vector2(520, 0), ScrollActive = false };
        text.AddThemeColorOverride("default_color", Paper.Ink);
        var sb = new System.Text.StringBuilder();
        string lang = TranslationServer.GetLocale();
        foreach (var e in (log?.Entries ?? new()).Take(3))
        {
            sb.Append($"[b]v{e.Version}[/b]  ({e.Date})\n");
            foreach (var line in Uzay.Sim.World.ChangelogFile.Lines(e, lang)) sb.Append("  • ").Append(line).Append('\n');
            sb.Append('\n');
        }
        text.Text = sb.ToString();
        _changes.AddChild(text);
        _changes.AddChild(Paper.Button(Tr("MENU_FEEDBACK"), OpenFeedback));
        _changes.AddChild(ButtonStyle.Ghost(Paper.Button(Tr("MENU_BACK"), () => Show(_main))));
        if (log?.Latest is { } l) { using var f = FileAccess.Open(ChangesSeenFile, FileAccess.ModeFlags.Write); f?.StoreString(l.Version); }
        Show(_changes);
    }

    /// <summary>Dönen yedekler: en yeni 10 yedek, her biri yüklenebilir.</summary>
    public void OpenBackups()
    {
        foreach (var c in _backups.GetChildren()) c.QueueFree();
        _backups.AddChild(Paper.Title(Tr("BACKUPS_TITLE"), 28));
        _backups.AddChild(new Label { Text = Tr("BACKUPS_NOTE"), AutowrapMode = TextServer.AutowrapMode.WordSmart, Modulate = new Color(1, 1, 1, 0.75f) });
        var list = SaveService.ListBackups();
        if (list.Count == 0) _backups.AddChild(new Label { Text = Tr("BACKUPS_NONE") });
        foreach (var e in list.Take(10))
        {
            var row = new HBoxContainer();
            string kind = Tr(e.Name.StartsWith(SaveService.Manual) ? "BACKUPS_MANUAL" : "BACKUPS_AUTO");
            row.AddChild(new Label { Text = $"{e.Time:yyyy-MM-dd HH:mm}  {kind}", SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
            var name = e.Name;
            row.AddChild(Paper.Button(Tr("BACKUPS_LOAD"), () => LoadSlotRequested?.Invoke(SaveService.BackupSlot(name)), false));
            _backups.AddChild(row);
        }
        _backups.AddChild(ButtonStyle.Ghost(Paper.Button(Tr("MENU_BACK"), () => Show(_main))));
        Show(_backups);
    }

    /// <summary>Kariyer özeti: unvan + iki sütunlu sayaç tablosu (Uzay.Sim.World.Career).</summary>
    public void OpenCareer()
    {
        foreach (var c in _career.GetChildren()) c.QueueFree();
        _career.AddChild(Paper.Title(Tr("CAREER_TITLE"), 28));
        if (SimSource?.Invoke() is { } sim)
        {
            var rank = Paper.Title(string.Format(Tr("CAREER_RANK"), Tr(Uzay.Sim.World.Career.RankKey(sim))), 20);
            _career.AddChild(rank);
            if (sim.Legacy is { } lg)
            {
                var ll = new Label { Text = string.Format(Tr("CAREER_LEGACY"), Tr(lg.RankKey), lg.Careers), AutowrapMode = TextServer.AutowrapMode.WordSmart };
                ll.AddThemeColorOverride("font_color", UiTheme.Accent);
                _career.AddChild(ll);
            }
            var grid = new GridContainer { Columns = 2 };
            grid.AddThemeConstantOverride("h_separation", 18);
            foreach (var l in Uzay.Sim.World.Career.Lines(sim))
            {
                var k = new Label { Text = Tr(l.Key), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill };
                k.AddThemeColorOverride("font_color", Paper.Ink);
                var v = new Label { Text = l.Value, HorizontalAlignment = HorizontalAlignment.Right };
                v.AddThemeColorOverride("font_color", Paper.Ink);
                grid.AddChild(k);
                grid.AddChild(v);
            }
            _career.AddChild(grid);
        }
        _career.AddChild(ButtonStyle.Ghost(Paper.Button(Tr("MENU_BACK"), () => Show(_main))));
        Show(_career);
    }

    private void StartNew()
    {
        // sayı değilse metnin özeti seed olur (ör. "kadim" yazılabilir)
        string t = _seed.Text.Trim();
        int seed = t.Length == 0 ? Main.RandomSeed()
            : int.TryParse(t, out var n) ? n
            : t.Aggregate(17, (h, ch) => unchecked(h * 31 + ch)) & int.MaxValue;
        var diff = _difficulty.Selected < Uzay.Sim.World.Difficulty.Presets.Length
            ? Uzay.Sim.World.Difficulty.Presets[_difficulty.Selected].Data
            : new Uzay.Sim.World.DifficultyData((float)_diffSpins[0].Value, (float)_diffSpins[1].Value, (float)_diffSpins[2].Value, (float)_diffSpins[3].Value, (float)_diffSpins[4].Value, (float)_diffSpins[5].Value);
        string? scen = _scenario.Selected >= 0 && _scenario.Selected < _scenarioIds.Length ? _scenarioIds[_scenario.Selected] : null;
        NewGameRequested?.Invoke(new NewGameOptions(seed, Sizes[_size.Selected], Densities[_density.Selected], diff, scen, _legacy.Visible && _legacy.ButtonPressed));
    }

    private void Show(Control panel)
    {
        // ayar alt sayfaları artık sekme: sayfaya git = ayarları aç + o sekmeyi seç
        int tab = panel == _general ? 0 : panel == _sound ? 1 : panel == _access ? 2 : panel == _keys ? 3 : -1;
        if (tab >= 0) { _settingsTabs.CurrentTab = tab; if (tab == 3) RefreshKeys(); panel = _settings; }
        _main.Visible = panel == _main;
        _settings.Visible = panel == _settings;
        _newGame.Visible = panel == _newGame;
        _career.Visible = panel == _career;
        _achievements.Visible = panel == _achievements;
        _feedback.Visible = panel == _feedback;
        _backups.Visible = panel == _backups;
        _changes.Visible = panel == _changes; // önceden listede yoktu: "Neler yeni" boş açılıyordu
        // ana menü dar ve içeriğe göre; diğer sayfalar geniş ve sabit yükseklik (sekme/listeler kayar)
        bool narrow = panel == _main;
        _fit.Shrink = narrow || panel == _backups || panel == _career;
        _fit.SetMax(narrow ? 460 : 760, narrow ? 760 : 820);
        _scroll.VerticalScrollMode = panel == _settings ? ScrollContainer.ScrollMode.Disabled : ScrollContainer.ScrollMode.Auto;
        _scroll.ScrollVertical = 0;
        if (panel == _newGame && _seed.Text.Length == 0) _seed.Text = Main.RandomSeed().ToString();
    }

    private void Changed()
    {
        Settings.Apply(GetTree());
        Settings.Save();
    }

    private void Slider(VBoxContainer box, string key, float value, System.Action<float> set)
    {
        var row = new HBoxContainer();
        row.AddChild(new Label { Text = Tr(key), CustomMinimumSize = new Vector2(150, 0) });
        var sl = new HSlider { MinValue = 0, MaxValue = 1, Step = 0.05, Value = value, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, CustomMinimumSize = new Vector2(200, 24) };
        var pct = new Label { Text = $"%{value * 100:0}", CustomMinimumSize = new Vector2(48, 0) };
        sl.ValueChanged += v => { set((float)v); pct.Text = $"%{v * 100:0}"; Changed(); };
        row.AddChild(sl);
        row.AddChild(pct);
        box.AddChild(row);
    }

    private void RefreshKeys()
    {
        foreach (var c in _keyGrid.GetChildren()) c.QueueFree();
        foreach (var (a, _) in Keybinds.Actions)
        {
            _keyGrid.AddChild(new Label { Text = Tr("KEY_" + a.ToUpperInvariant()), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill });
            var b = new Button { Text = _waitingKey == a ? Tr("SET_KEYS_PRESS") : Keybinds.Label(a), CustomMinimumSize = new Vector2(120, 0) };
            var action = a;
            b.Pressed += () => { _waitingKey = action; RefreshKeys(); };
            _keyGrid.AddChild(b);
        }
    }

    public override void _Input(InputEvent e)
    {
        if (_waitingKey is null || !_keys.Visible || e is not InputEventKey { Pressed: true, Echo: false } k) return;
        GetViewport().SetInputAsHandled();
        if (k.Keycode != Key.Escape) { Keybinds.Set(_waitingKey, k.Keycode != Key.None ? k.Keycode : k.PhysicalKeycode); Changed(); }
        _waitingKey = null;
        RefreshKeys();
    }

    private void ShowSettings(bool on) => Show(on ? _settings : _main);

    /// <summary>Otomatik görsel kontrol: 0 genel, 1 ses, 2 erişilebilirlik, 3 tuşlar.</summary>
    public void OpenSettingsPage(int i)
    {
        Open();
        Show(i == 0 ? _general : i == 1 ? _sound : i == 2 ? _access : _keys);
    }

    public void Open()
    {
        _status.Text = "";
        _loadButton.Disabled = SaveService.Latest() is null;
        ShowSettings(false);
        _panel.Visible = true;
        UiFx.In(_panel);
    }

    public void Close() => _panel.Visible = false;

    /// <summary>Menüyü doğrudan yeni oyun ekranında açar.</summary>
    public void OpenNewGame()
    {
        Open();
        RefreshLegacy();
        Show(_newGame);
    }

    public void SetStatus(string text)
    {
        _status.Text = text;
        _loadButton.Disabled = SaveService.Latest() is null;
    }
}
