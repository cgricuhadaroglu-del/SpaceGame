using System;
using System.Collections.Generic;
using System.Linq;
using Godot;
using Uzay.Sim;
using Uzay.Sim.AI;
using Uzay.Sim.Combat;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using NVec = System.Numerics.Vector2;

namespace Uzay.Game;

/// <summary>
/// Dilim oyun sahnesi: tek sistem; uç, kaz, istasyonda sat, korsanla savaş, atölyede gemiyi değiştir.
/// Kurallar Uzay.Sim içinde; burası yalnız girdiyi çekirdeğe verir, sonucu çizer.
/// Dünya Session.Sim'de durur, atölyeye gidip gelince kaybolmaz.
/// </summary>
public partial class Main : Node2D
{
    private const int PirateFaction = 1;

    private GameData _data = null!;
    private Simulation _sim = null!;
    // platform katmanı (görev 71): Steam varsa başarım/istatistik eşitleme, yoksa NullPlatform
    private Uzay.Sim.Platform.PlatformSync? _platform;
    private double _platformTimer;
    private readonly Dictionary<int, ShipView> _views = new();
    private ShipView? _playerView;

    private CameraRig _camera = null!;
    private Background _background = null!;
    private WorldDecor _decor = null!;
    private CombatFx _fx = null!;
    private ShipFx _shipFx = null!;
    private Label _info = null!;
    private HudBar _bar = null!;
    private Label _stats = null!;
    private Label _prompt = null!;
    private Node2D _shipLayer = null!;
    private TradePanel _trade = null!;
    private PauseMenu _menu = null!;
    private GalaxyMap _map = null!;
    private CodexScreen _codex = null!;
    private FleetPanel _fleet = null!;
    private EventCard _eventCard = null!;
    private BattleCard _battleCard = null!;
    private NotificationLog _log = null!;
    /// <summary>Yüklemeden sonra ana menü kapanınca gösterilecek özet.</summary>
    private (string SavedAt, Uzay.Sim.World.RecapData Data)? _pendingRecap;
    private ObjectivePanel _objective = null!;
    private StoryUi _story = null!;
    private bool _storyDismissed, _pausedBeforeStory;
    private TipCard _tips = null!;
    // fotoğraf modu (karar 333): arayüz gizli, oyun duraklı, serbest kamera, ekran görüntüsü
    private bool _photo, _photoPausedBefore;
    private readonly bool _cleanShot = OS.GetCmdlineUserArgs().Contains("--clean");
    private readonly bool _stressFps = OS.GetCmdlineUserArgs().Any(a => a.StartsWith("--stress="));
    private double _fpsTimer, _lastSimMs;
    private Vector2 _photoPos;
    private CanvasLayer _photoLayer = null!;
    private Label _photoHint = null!;
    private TitleScreen _title = null!;
    private AudioDirector _audio = null!;
    private DamageFlash _flash = null!;
    private readonly System.Collections.Generic.Dictionary<string, float> _pickupSum = new();
    private double _pickupTimer;
    private bool _pausedBeforeCodex;
    private JumpSequence _jump = null!;
    private bool _pausedBeforeMap;
    private Label _toast = null!;
    private double _toastTime;
    private bool _wasDocked = true;
    private bool _pausedBeforeMenu;
    private bool _pausedBeforePanel;
    private bool _leaving; // sahne değişimi istendi: bu kare artık ağaçta sayılmayız

    /// <summary>
    /// Yalnız otomatik kontrol için: komut satırında "-- --autopilot" verilirse gemi kendi uçar:
    /// asteroide gider, kazar, istasyona döner, satar; yolda korsanla dövüşür. Normal oyunda kapalı.
    /// </summary>
    private bool _autopilot;
    /// <summary>Görsel kontrol demolarında otomatik pilot gemiyi oynatmasın.</summary>
    private bool _holdStill;
    private Vector2? _demoCam; private float _demoCamZoom = 1f; // --station-grid: sabit kamera
    private double _autoTime;
    private int _autoStage;
    private double _autoStageStart;

    public override void _Ready()
    {
        // dil önce: alt ekranlar _Ready'de metinlerini Tr() ile kuruyor
        Settings.LoadAndApply(GetTree());
        CrashReporter.Install();
        CrashReporter.SimSource = () => _sim;
        _camera = GetNode<CameraRig>("Camera");
        _background = GetNode<Background>("BackgroundLayer/Background");
        _decor = GetNode<WorldDecor>("WorldDecor");
        _fx = GetNode<CombatFx>("CombatFx");
        CombatFx.Recoil = (ship, part) => _views.TryGetValue(ship, out var rv) && GodotObject.IsInstanceValid(rv) ? rv.RecoilLocal(part) : Vector2.Zero;
        _shipFx = new ShipFx { Name = "ShipFx" };
        AddChild(_shipFx);
        InitGfx();
        _info = GetNode<Label>("Hud/Info");
        _stats = GetNode<Label>("Hud/Stats");
        // sanat turu v0.44: sağ bilgi sütunu küçük yazılı, çerçeveli, dar bir panel (metin duvarı yerine)
        foreach (var (lab, right) in new[] { (_stats, true), (_info, false) })
        {
            lab.AddThemeStyleboxOverride("normal", UiTheme.HudBox(10)); // 14.12: HUD kutuları tek stil
            lab.AddThemeFontSizeOverride("font_size", 14);
            lab.AddThemeConstantOverride("outline_size", 3);
            lab.AddThemeConstantOverride("line_spacing", 1);
            lab.AutowrapMode = TextServer.AutowrapMode.WordSmart;
            if (right) { lab.OffsetLeft = -330; lab.OffsetRight = -12; lab.OffsetTop = 52; lab.OffsetBottom = 60; lab.GrowHorizontal = Control.GrowDirection.Begin; }
            else { lab.OffsetLeft = 12; lab.OffsetTop = 12; lab.OffsetRight = 400; lab.OffsetBottom = 20; }
        }
        _shipLayer = GetNode<Node2D>("Ships");
        _prompt = new Label
        {
            AnchorLeft = 0.5f, AnchorRight = 0.5f, AnchorTop = 1, AnchorBottom = 1,
            OffsetLeft = -500, OffsetRight = 500, OffsetTop = -120, OffsetBottom = -80,
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        _prompt.AddThemeColorOverride("font_outline_color", Colors.Black);
        _prompt.AddThemeConstantOverride("outline_size", 6);
        _prompt.AddThemeFontSizeOverride("font_size", 24);
        GetNode("Hud").AddChild(_prompt);

        _trade = new TradePanel();
        AddChild(_trade);
        _trade.Closed += () => _sim.Clock.Paused = _pausedBeforePanel;
        _trade.WorkshopRequested += OpenWorkshop;

        _toast = new Label
        {
            // üst çubuğun ve yardım satırlarının altında; birden çok bildirim alt alta dizilir
            AnchorLeft = 0.5f, AnchorRight = 0.5f, OffsetLeft = -360, OffsetRight = 360, OffsetTop = 104, OffsetBottom = 132, GrowVertical = Control.GrowDirection.End,
            HorizontalAlignment = HorizontalAlignment.Center, AutowrapMode = TextServer.AutowrapMode.WordSmart,
        };
        _toast.AddThemeColorOverride("font_color", new Color(0.75f, 1f, 0.8f));
        _toast.AddThemeColorOverride("font_outline_color", Colors.Black);
        _toast.AddThemeConstantOverride("outline_size", 3);
        _toast.AddThemeFontSizeOverride("font_size", 16);
        // sanat turu 6: bildirim sahnenin ortasında dev yeşil yazı değil; üstte koyu, kehribar kenarlı ince şerit
        var tsb = new StyleBoxFlat { BgColor = new Color(0.04f, 0.05f, 0.08f, 0.78f), BorderColor = new Color(UiTheme.Accent, 0.8f) };
        tsb.BorderWidthLeft = 3; tsb.SetCornerRadiusAll(5); tsb.ContentMarginLeft = 14; tsb.ContentMarginRight = 14; tsb.ContentMarginTop = 6; tsb.ContentMarginBottom = 6;
        _toast.AddThemeStyleboxOverride("normal", tsb);
        _toast.Modulate = new Color(1, 1, 1, 0);
        GetNode("Hud").AddChild(_toast);
        _bar = new HudBar { Name = "Bar" };
        GetNode("Hud").AddChild(_bar);

        _menu = new PauseMenu();
        AddChild(_menu);
        _menu.ResumeRequested += CloseMenu;
        _menu.SaveRequested += () => _menu.SetStatus(_testFight ? Tr("TEST_FIGHT_NO_SAVE") : SaveService.Write(_sim, SaveService.Manual) ? Tr("MENU_SAVED") : Tr("MENU_SAVE_FAILED"));
        _menu.LoadRequested += () => { if (LoadLatest()) CloseMenu(); };
        _menu.LoadSlotRequested += slot => { if (LoadSlot(slot)) CloseMenu(); };
        _menu.NewGameRequested += opt => { NewWorld(opt); CloseMenu(); AutoSave(); Toast(Tr("TOAST_NEW_GAME") + $"  (seed {opt.Seed})"); };
        _menu.QuitRequested += Quit;
        _menu.PanelLookChanged += () => // 14.12: panel görünümü değişince arayüzü yeniden kur, ayarlara geri dön
        {
            UiTheme.Reinstall();
            PauseMenu.ReopenSettings = true;
            _leaving = true;
            GetTree().CallDeferred(SceneTree.MethodName.ReloadCurrentScene);
        };
        _menu.SimSource = () => _sim;
        if (CrashReporter.Unseen(Settings.LastReportSeen) is { Length: > 0 } unseen) // önceki oturumdan kalan hata raporu
        {
            Settings.LastReportSeen = unseen[^1];
            Settings.Save();
            GetTree().CreateTimer(2.0).Timeout += () => Toast(string.Format(Tr("TOAST_REPORT_SAVED"), unseen.Length, CrashReporter.DirPath), true);
        }

        _map = new GalaxyMap();
        AddChild(_map);
        _map.Closed += () => _sim.Clock.Paused = _pausedBeforeMap;
        _map.FastTravelRequested += target =>
        {
            _map.Close();
            var dest = _sim.Galaxy[target];
            StartSequence(dest.Name, () => _sim.FastTravel(target) > 0);
        };
        _map.BeaconJumpRequested += target =>
        {
            _map.Close();
            var dest = _sim.Galaxy[target];
            StartSequence(dest.Name, () => Round21.BeaconJump(_sim, target) == TradeResult.Ok);
        };
        _audio = new AudioDirector();
        AddChild(_audio);
        _flash = new DamageFlash();
        AddChild(_flash);
        _fleet = new FleetPanel();
        AddChild(_fleet);
        SetupRound6();
        SetupRound8();
        SetupRound9();
        SetupRound10();
        SetupRound11();
        SetupRound25();
        SetupRound27();
        SetupRound31();
        SetupHud();
        _eventCard = new EventCard();
        AddChild(_eventCard);
        _battleCard = new BattleCard();
        AddChild(_battleCard);
        _log = new NotificationLog();
        AddChild(_log);
        _objective = new ObjectivePanel();
        AddChild(_objective);
        _story = new StoryUi();
        AddChild(_story);
        _story.Chosen += id =>
        {
            _story.CloseChoice();
            if (Uzay.Sim.World.Story.Choose(_sim, id) && id == "open") { Toast(Tr("TOAST_STORY_HOLD"), true); AudioDirector.Ui("alert"); }
            if (!_story.IsOpen) _sim.Clock.Paused = _pausedBeforeStory;
            _storyDismissed = true;
        };
        _story.Closed += () => { _storyDismissed = true; _sim.Clock.Paused = _pausedBeforeStory; };
        _photoLayer = new CanvasLayer { Layer = 20, Visible = false };
        AddChild(_photoLayer);
        _photoHint = new Label { Position = new Vector2(20, 20) };
        _photoHint.AddThemeColorOverride("font_outline_color", Colors.Black);
        _photoHint.AddThemeConstantOverride("outline_size", 6);
        _photoLayer.AddChild(_photoHint);
        _tips = new TipCard();
        AddChild(_tips);
        _title = new TitleScreen();
        AddChild(_title);
        _title.ContinueRequested += () => { _title.Close(); _sim.Clock.Paused = false; };
        _title.NewGameRequested += () => { _title.Close(); _menu.OpenNewGame(); };
        _title.SettingsRequested += () => { _title.Close(); _menu.OpenSettingsPage(0); };
        _title.QuitRequested += Quit;
        _codex = new CodexScreen();
        AddChild(_codex);
        _codex.Closed += () => _sim.Clock.Paused = _pausedBeforeCodex;
        _jump = new JumpSequence();
        AddChild(_jump);

        _autopilot = OS.GetCmdlineUserArgs().Contains("--autopilot");
        _platform = new Uzay.Sim.Platform.PlatformSync(_autopilot ? new Uzay.Sim.Platform.NullPlatform() : GodotSteamPlatform.Create());
        GD.Print($"[Uzay] platform: {_platform.Platform.Name}");
        _galaxyCheck = OS.GetCmdlineUserArgs().Contains("--galaxy-check");
        StartOrResume();
        SetupUiDemo();
        if (PauseMenu.ReopenSettings) { PauseMenu.ReopenSettings = false; _pausedBeforeMenu = false; OpenMenu(); _menu.OpenSettingsPage(0); }
        if (OS.GetCmdlineUserArgs().FirstOrDefault(x => x.StartsWith("--event-demo=")) is { } evd)
            Uzay.Sim.World.Events.Fire(_sim, evd["--event-demo=".Length..]); // bulutta görsel kontrol
        if (OS.GetCmdlineUserArgs().Contains("--fragment-demo") && Player is { } frp) // bulutta görsel kontrol
            foreach (var (dx, dy, g) in new[] { (10f, -4f, "iron_ore"), (14f, 5f, "crystal"), (7f, 8f, "iron_ore") })
                _sim.CurrentSystem.Wrecks.Add(new Uzay.Sim.World.Wreck { Id = 950 + (int)dx, Position = frp.Position + new NVec(dx, dy), Cargo = new() { [g] = 2 }, Life = 40, Fragment = true });
        if (OS.GetCmdlineUserArgs().Contains("--gate-demo") && Player is { } gp // bulutta görsel kontrol: mühürlü kapı
            && Uzay.Sim.World.GateClosure.Close(_sim, 300, new System.Random(1)) is { } cg)
        {
            gp.Teleport(cg.Position + new NVec(-30, 6), 0); gp.Velocity = NVec.Zero;
            if (OS.GetCmdlineUserArgs().Contains("--map-demo")) _map.Open(_sim);
        }
        if (OS.GetCmdlineUserArgs().Contains("--beacon-demo") && Player is { } bp) // bulutta görsel kontrol: kurtarma sinyali
            _sim.Beacons.Add(new Uzay.Sim.World.RescueBeacon(_sim.CurrentSystem.Id, bp.Position.X + 30, bp.Position.Y - 10,
                new() { new Uzay.Sim.World.Officer("Ayla Kaya", Uzay.Sim.World.OfficerRole.Pilot, 2, 0) }, 2));
        if (OS.GetCmdlineUserArgs().Contains("--loss-demo") && Player is { } lp) // bulutta görsel kontrol
        { lp.AddCargo("iron_ore", 4); _sim.CrewTotal = 6; Uzay.Sim.Combat.CombatModel.ApplyHit(_sim, lp, lp.Position, -1, 1e6f, Uzay.Sim.Data.DamageType.Kinetic); }
        if (OS.GetCmdlineUserArgs().FirstOrDefault(x => x.StartsWith("--zoom=")) is { } zd) // bulutta görsel kontrol
            _camera.StepZoom(int.Parse(zd["--zoom=".Length..]) - _camera.ZoomIndex);
        if (OS.GetCmdlineUserArgs().FirstOrDefault(x => x.StartsWith("--nebula-demo=")) is { } nbd && Player is { } nbp) // bulutta görsel kontrol: bulutsu
            _sim.CurrentSystem.Nebula = new Uzay.Sim.World.Nebula(nbd.Split('=')[1], nbp.Position + new NVec(40, 10), 60);
        if (OS.GetCmdlineUserArgs().Contains("--tower-demo") && _sim.Stations.FirstOrDefault() is { } tst) // bulutta görsel kontrol: kuleler + baskın
        {
            _sim.Towers[tst.Id] = 3;
            Uzay.Sim.World.Defense.OnEnterSystem(_sim);
            if (Player is { } tp) { tp.Teleport(tst.Position + new NVec(tst.Def.Radius + 25, 0), MathF.PI); tp.Velocity = NVec.Zero; }
            _sim.PiratesEnabled = true;
            if (OS.GetCmdlineUserArgs().Contains("--raid")) Uzay.Sim.World.Events.Fire(_sim, "station_raid");
        }
        if (OS.GetCmdlineUserArgs().FirstOrDefault(x => x.StartsWith("--story-demo=")) is { } sdd && Player is not null) // bulutta görsel kontrol: ana hedef
        {
            string what = sdd.Split('=')[1];
            var ss = Uzay.Sim.World.Lore.SilentSystem(_sim.Galaxy)!;
            for (int i = 0; i < Uzay.Sim.World.Lore.Fragments; i++) _sim.Lore.Add("gate:demo" + i);
            Uzay.Sim.World.Lore.Complete(_sim, new Uzay.Sim.World.LoreSite(Uzay.Sim.World.Lore.Awake, "awake", ss.MegaPosition));
            _sim.LastLore = null;
            int stage = what switch { "1" => 1, "2" => 2, _ => 3 };
            _sim.StoryStage = stage;
            NVec at = stage == 1 ? Uzay.Sim.World.Story.OrunStation(_sim)!.Position + new NVec(60, 0)
                : stage == 2 ? Uzay.Sim.World.Story.TracePosition(_sim)!.Value + new NVec(18, 6) : ss.MegaPosition + new NVec(what == "choice" ? 12 : 60, 0);
            _sim.DebugEnterSystem(stage == 1 ? Uzay.Sim.World.Species.RareSystem(_sim)!.Id : ss.Id, at);
            if (Player is { } sp) { sp.Teleport(at, 0); sp.Velocity = NVec.Zero; }
            if (what == "ash") { _sim.AshTimer = 0.01f; }
            if (what.StartsWith("end-")) { _sim.Ending = what[4..]; _sim.LastStory = new Uzay.Sim.World.StoryReport("ending", 4, what[4..]); }
            if (what == "hold") { if (Player is { } hp) hp.Teleport(ss.MegaPosition + new NVec(12, 0), 0); _sim.GateHold = 70; _sim.AshTimer = 0.01f; _storyDismissed = true; }
        }
        if (OS.GetCmdlineUserArgs().FirstOrDefault(x => x.StartsWith("--stress=")) is { } std && Player is { } stp && _sim.PirateDesign is { } spd) // bulutta: çizim stres testi (görev 89)
        {
            int count = int.Parse(std.Split('=')[1]);
            var rnd = new System.Random(3);
            _sim.PiratesEnabled = false;
            for (int i = 0; i < count; i++)
            {
                var pos = stp.Position + new NVec((float)rnd.NextDouble() * 1600 - 800, (float)rnd.NextDouble() * 1600 - 800);
                var sdsg = i % 2 == 0 ? spd : _sim.BasicDesign!;
                _sim.Spawn(sdsg, pos, (float)rnd.NextDouble() * MathF.Tau, i % 2 == 0 ? PirateFaction : 0, AiKind.Pirate);
            }
        }
        if (OS.GetCmdlineUserArgs().FirstOrDefault(x => x.StartsWith("--bigbattle-demo")) is { } bbd && Player is { } bbp) // bulutta: büyük savaş (armada dalgaları + savunma), FPS ölçümü
        {
            int era = bbd.Contains('=') ? int.Parse(bbd[(bbd.IndexOf('=') + 1)..]) : 5;
            _sim.Mech.ResearchAll = true;
            var ids = Uzay.Sim.World.BigBattle.LaunchArmada(_sim, era);
            _sim.Mech.Armada = new Uzay.Sim.World.ArmadaState(_sim.CurrentSystem.Id, 0, era, true, ids);
            _holdStill = true;
            if (OS.GetCmdlineUserArgs().Contains("--bigbattle-cam") && ids.Count > 0 && _sim.FindShip(ids[ids.Count / 2]) is { } bbs)
            { bbp.Teleport(bbs.Position + new NVec(30, 0), 0); bbp.Velocity = NVec.Zero; _sim.Mech.God = true; }   // kamerayı savaşın içine koy (görsel doğrulama)
        }
        if (OS.GetCmdlineUserArgs().Contains("--warband-demo") && Player is { } wbp) // bulutta görsel kontrol: büyük çatışma (görev 97)
        {
            wbp.Teleport(wbp.Position + new NVec(0, -160), 0); wbp.Velocity = NVec.Zero;
            foreach (var id in new[] { "strike_destroyer", "patrol_corvette", "heavy_frigate", "patrol_corvette" })
                if (_sim.ShipyardDesigns.FirstOrDefault(d => d.Blueprint.Id == id) is { } wd && Uzay.Sim.World.Fleet.HasRoom(_sim, wd)) Uzay.Sim.World.Fleet.Add(_sim, wd, wbp.Position, wbp.Style);
            Uzay.Sim.World.Fleet.Regroup(_sim, wbp.Position, 0);
            _sim.Mech.FocusFire = true; _holdStill = true; if (!OS.GetCmdlineUserArgs().Contains("--close")) _camera.StepZoom(1);
            Uzay.Sim.World.Warbands.Launch(_sim, 8);
            Uzay.Sim.World.Warbands.SpawnPatrol(_sim);
            _sim.Mech.PatrolTimer = -1;
        }
        if (OS.GetCmdlineUserArgs().Contains("--scale-demo") && Player is { } scp) // bulutta görsel kontrol: avcıdan zırhlıya büyük filo (13.12)
        {
            scp.Teleport(scp.Position + new NVec(0, -220), 0); scp.Velocity = NVec.Zero;
            var ids = new List<string> { "battleship", "heavy_cruiser", "heavy_cruiser", "fleet_carrier" };
            for (int i = 0; i < 14; i++) ids.Add("interceptor");
            foreach (var id in ids)
                if (_sim.ShipyardDesigns.FirstOrDefault(d => d.Blueprint.Id == id) is { } scd) Uzay.Sim.World.Fleet.Add(_sim, scd, scp.Position, scp.Style);
            Uzay.Sim.World.Groups.AutoByRole(_sim);
            Uzay.Sim.World.Fleet.Regroup(_sim, scp.Position, 0);
            _holdStill = true; _camera.StepZoom(1);
            Uzay.Sim.World.Warbands.Launch(_sim, 14);
            _sim.Mech.PatrolTimer = -1;
        }
        if (OS.GetCmdlineUserArgs().Contains("--tier-demo") && Player is { } tdp) // bulutta görsel kontrol: üst kademe filo, seçkin korsanlar, nova/plazma (13-14. tur)
        {
            tdp.Teleport(tdp.Position + new NVec(0, -200), 0); tdp.Velocity = NVec.Zero;
            foreach (var t in Uzay.Sim.World.Research.Techs) _sim.Mech.Techs.Add(t.Id);
            foreach (var id in new[] { "heavy_cruiser", "heavy_frigate", "heavy_frigate", "strike_destroyer", "strike_destroyer" })
                if (_sim.ShipyardDesigns.FirstOrDefault(d => d.Blueprint.Id == id) is { } td)
                {
                    var plan = Uzay.Sim.World.Upgrades.For(_sim, _data.Catalog, td);
                    var built = plan is null ? td : ShipBuilder.Build(plan.Blueprint, _data.Catalog, _data.Build).Design ?? td;
                    Uzay.Sim.World.Fleet.Add(_sim, built, tdp.Position, tdp.Style);
                }
            Uzay.Sim.World.Fleet.Regroup(_sim, tdp.Position, 0);
            _sim.Mech.FocusFire = true; _holdStill = true; _camera.StepZoom(1);
            Uzay.Sim.World.Warbands.Launch(_sim, 10);
            int k = 0;
            foreach (var ps in _sim.Ships.Where(x => x.Faction == PirateFaction && !x.Destroyed))
            {
                Uzay.Sim.World.Round13.Scale(_sim, ps);
                if (k++ % 3 == 0 && !ps.Elite) { ps.Elite = true; ps.Toughness *= 1.4f; ps.Threat *= 1.25f; Uzay.Sim.World.Round15.RollTrait(_sim, ps); }
            }
            Uzay.Sim.World.Abilities.Use(_sim, "barrage");
            _sim.Mech.PatrolTimer = -1;
        }
        if (OS.GetCmdlineUserArgs().Contains("--mk-demo") && Player is { } mkp) // bulutta görsel kontrol: Mk II filo, ön hat, kademe mermileri (15-16. tur)
        {
            mkp.Teleport(mkp.Position + new NVec(0, -200), 0); mkp.Velocity = NVec.Zero;
            foreach (var t in Uzay.Sim.World.Research.Techs) _sim.Mech.Techs.Add(t.Id);
            foreach (var id in new[] { "heavy_cruiser_mk2", "heavy_frigate_mk2", "heavy_frigate_mk2", "strike_destroyer_mk2", "strike_destroyer_mk2" })
                if (_sim.ShipyardDesigns.FirstOrDefault(d => d.Blueprint.Id == id) is { } md) Uzay.Sim.World.Fleet.Add(_sim, md, mkp.Position, mkp.Style);
            _sim.Mech.Formation = Uzay.Sim.World.Round15.Vanguard;
            Uzay.Sim.World.Fleet.Regroup(_sim, mkp.Position, 0);
            _sim.Mech.FocusFire = true; _holdStill = true; _camera.StepZoom(1);
            Uzay.Sim.World.Warbands.Launch(_sim, 10);
            _sim.Mech.PatrolTimer = -1;
        }
        if (OS.GetCmdlineUserArgs().Contains("--empire-demo") && Player is { } edp) // bulutta görsel kontrol: üs ağı, koloni, ittifak (25-26. tur)
        {
            foreach (var t in Uzay.Sim.World.Research.Techs) _sim.Mech.Techs.Add(t.Id);
            var m = _sim.Mech;
            int here = _sim.CurrentSystem.Id;
            var near = _sim.CurrentSystem.Gates.Select(g => g.ToSystem).Distinct().Take(2).ToList();
            m.Bases.Add(new Uzay.Sim.World.BaseState(1, here, edp.Position.X + 150, edp.Position.Y, "trade", new() { "market", "habitat", "depot" }, 0, true));
            for (int i = 0; i < near.Count; i++)
                m.Bases.Add(new Uzay.Sim.World.BaseState(2 + i, near[i], 0, 0, i == 0 ? "military" : "research", i == 0 ? new() { "turret", "turret", "hangar" } : new() { "lab", "lab" }, 0));
            m.Colonies.Add(new Uzay.Sim.World.ColonyState(here, 0, "ocean", 4.2f));
            if (near.Count > 0) m.Colonies.Add(new Uzay.Sim.World.ColonyState(near[0], 0, "rock", 2.1f, "disease", _sim.Day));
            _sim.Credits += 60000;
            foreach (var r in Uzay.Sim.World.Round25.RepublicIds(_sim)) Uzay.Sim.World.Reputation.Add(_sim, r, 75);
            Uzay.Sim.World.Round25.Ally(_sim, Uzay.Sim.World.Round25.RepublicIds(_sim).First());
            m.Choice = new Uzay.Sim.World.PendingChoice("refugees", 1);
            m.LastNetwork = 812;
            _holdStill = true;
            if (OS.GetCmdlineUserArgs().Contains("--map-relations")) { _map.Open(_sim); _map.ShowRelations(); }
            else _empire.Toggle(_sim, OS.GetCmdlineUserArgs().Contains("--empire-diplo") ? "diplomacy" : "bases");
        }
        if (OS.GetCmdlineUserArgs().Contains("--heat-demo") && Player is { } hdp) // bulutta görsel kontrol: ısı + aşırı yük (Cosmoteer C4)
        {
            hdp.Teleport(hdp.Position + new NVec(0, -220), 0); hdp.Velocity = NVec.Zero;
            foreach (var t in Uzay.Sim.World.Research.Techs) _sim.Mech.Techs.Add(t.Id);
            foreach (var id in new[] { "battleship_mk2", "heavy_cruiser_mk2", "heavy_cruiser_mk2", "strike_destroyer_mk2" })
                if (_sim.ShipyardDesigns.FirstOrDefault(d => d.Blueprint.Id == id) is { } md) Uzay.Sim.World.Fleet.Add(_sim, md, hdp.Position, hdp.Style);
            Uzay.Sim.World.Fleet.Regroup(_sim, hdp.Position, 0);
            Uzay.Sim.World.Heat.ToggleOverload(_sim);
            hdp.Heat = Uzay.Sim.World.Heat.Cap(hdp.Design) * 0.7f;
            _sim.Mech.FocusFire = true; _holdStill = true; _camera.StepZoom(-1); _camera.StepZoom(-1);
            Uzay.Sim.World.Warbands.Launch(_sim, 16);
            _sim.Mech.PatrolTimer = -1;
        }
        if (OS.GetCmdlineUserArgs().Contains("--quests-demo")) // bulutta görsel kontrol: görev izleyici + hile konsolu (oynama notu)
        {
            var others = _sim.Galaxy.Systems.Where(s => s.Id != _sim.CurrentSystem.Id).Take(3).ToList();
            if (others.Count >= 2)
            {
                _sim.Contracts.Add(new Uzay.Sim.World.Contract { Id = "qd1", FromStation = "x", ToStation = "y", ToSystem = others[0].Id, Good = _sim.Economy.Goods[0].Id, Amount = 8, Reward = 1400 });
                _sim.Contracts.Add(new Uzay.Sim.World.Contract { Id = "qd2", Kind = Uzay.Sim.World.Contracts.Bounty, FromSystem = _sim.CurrentSystem.Id, FromStation = "x", ToStation = "y", ToSystem = others[1].Id, Good = "", Kills = 4, Progress = 1, Reward = 2200 });
            }
            if (_sim.Mech.Uniques.Count > 0) _sim.Mech.Uniques[0] = _sim.Mech.Uniques[0] with { Known = true };
            if (OS.GetCmdlineUserArgs().Contains("--cheats")) { OpenCheats(); RunCheat("kredi 50000"); }
            _holdStill = true;
        }
        if (OS.GetCmdlineUserArgs().Contains("--crew-demo") && Player is { } cwp) // bulutta görsel kontrol: mürettebat, yangın, yırtılma (C11/C12)
        {
            cwp.Teleport(cwp.Position + new NVec(0, -220), 0); cwp.Velocity = NVec.Zero;
            foreach (var t in Uzay.Sim.World.Research.Techs) _sim.Mech.Techs.Add(t.Id);
            if ((_sim.ShipyardDesigns.FirstOrDefault(d => d.Blueprint.Id == "battleship_mk3") ?? _sim.ShipyardDesigns.FirstOrDefault(d => d.Blueprint.Id == "battleship_mk2")) is { } bd)
            {
                Uzay.Sim.World.Fleet.Add(_sim, bd, cwp.Position + new NVec(0, 30), cwp.Style);
                if (_sim.Ships.LastOrDefault(s => s.Design == bd) is { } np)
                {
                    np.Teleport(cwp.Position + new NVec(0, 13), 0); np.Velocity = NVec.Zero;
                    var c = Uzay.Sim.World.Logistics.State(np);
                    for (int i = 0; i < c.Buffer.Length; i += 2) c.Buffer[i] = 0.5f;
                    for (int i = 1; i < c.Fire.Length; i += 6) if (np.Design.Parts[i].Def.Category != Uzay.Sim.Data.PartCategory.Armor) c.Fire[i] = 30f;
                    Uzay.Sim.World.DamageControl.OnHit(_sim, np, -1, 0, np.HullMax * 0.2f, Uzay.Sim.Data.DamageType.Kinetic);
                    Uzay.Sim.World.DamageControl.OnHit(_sim, np, -1, 0, np.HullMax * 0.2f, Uzay.Sim.Data.DamageType.Kinetic);
                    c.BreachWork = 60f;
                    np.Order = Uzay.Sim.AI.FleetOrder.Escort;
                    FilmSetup(np);
                    if (OS.GetCmdlineUserArgs().Contains("--starve")) { c.Lost = 999; for (int i = 0; i < c.Buffer.Length; i++) c.Buffer[i] = 0f; np.Agents?.Clear(); } // beslenmeyen silah işareti
                }
            }
            _holdStill = true; _camera.StepZoom(-3);
            _sim.Mech.PatrolTimer = -1;
        }
        Round31Demo();
        if (OS.GetCmdlineUserArgs().Contains("--unique-demo") && Player is { } uqp) // bulutta görsel kontrol: beş benzersiz gemi
        {
            uqp.Teleport(uqp.Position + new NVec(0, -300), 0); uqp.Velocity = NVec.Zero;
            foreach (var t in Uzay.Sim.World.Research.Techs) _sim.Mech.Techs.Add(t.Id);
            foreach (var ud in _sim.UniqueDesigns.Values) Uzay.Sim.World.Fleet.Add(_sim, ud, uqp.Position, uqp.Style);
            Uzay.Sim.World.Fleet.Regroup(_sim, uqp.Position, 0);
            _holdStill = true; _camera.StepZoom(-1); _camera.StepZoom(-1); _camera.StepZoom(-1);
        }
        if (OS.GetCmdlineUserArgs().Contains("--dread-demo") && Player is { } ddp) // bulutta görsel kontrol: dretnot + savaş ağası (21-24. tur)
        {
            ddp.Teleport(ddp.Position + new NVec(0, -260), 0); ddp.Velocity = NVec.Zero;
            foreach (var t in Uzay.Sim.World.Research.Techs) _sim.Mech.Techs.Add(t.Id);
            foreach (var id in new[] { "dreadnought", "escort_carrier", "supply_tender", "interceptor_mk2", "interceptor_mk2" })
                if (_sim.ShipyardDesigns.FirstOrDefault(d => d.Blueprint.Id == id) is { } md) Uzay.Sim.World.Fleet.Add(_sim, md, ddp.Position, ddp.Style);
            Uzay.Sim.World.Fleet.Regroup(_sim, ddp.Position, 0);
            _sim.Mech.Doctrine = 1; _sim.Mech.FocusFire = true; _holdStill = true; _camera.StepZoom(-1); _camera.StepZoom(-1); _camera.StepZoom(-1);
            Uzay.Sim.World.Warbands.Launch(_sim, 14);
            foreach (var s in _sim.Ships.Where(s => s.Faction == 1 && s.Leader)) { s.Elite = true; s.EliteTrait = 4; }
            _sim.Mech.PatrolTimer = -1;
        }
        if (OS.GetCmdlineUserArgs().Contains("--carrier-demo") && Player is { } cdp) // bulutta görsel kontrol: dron kanadı + bombacı kipi + ivme (19-20. tur)
        {
            cdp.Teleport(cdp.Position + new NVec(0, -200), 0); cdp.Velocity = NVec.Zero;
            foreach (var t in Uzay.Sim.World.Research.Techs) _sim.Mech.Techs.Add(t.Id);
            foreach (var id in new[] { "fleet_carrier_mk2", "fleet_carrier_mk2", "heavy_cruiser_mk2", "interceptor_mk2", "interceptor_mk2" })
                if (_sim.ShipyardDesigns.FirstOrDefault(d => d.Blueprint.Id == id) is { } md) Uzay.Sim.World.Fleet.Add(_sim, md, cdp.Position, cdp.Style);
            Uzay.Sim.World.Fleet.Regroup(_sim, cdp.Position, 0);
            _sim.Mech.DroneBomber = true; _sim.Mech.FocusFire = true; _holdStill = true;
            Uzay.Sim.World.Warbands.Launch(_sim, 12);
            _sim.Mech.PatrolTimer = -1;
        }
        if (OS.GetCmdlineUserArgs().Contains("--armada-demo") && Player is { } adp) // bulutta görsel kontrol: korsan armadası (17-18. tur)
        {
            adp.Teleport(adp.Position + new NVec(0, -200), 0); adp.Velocity = NVec.Zero;
            foreach (var t in Uzay.Sim.World.Research.Techs) _sim.Mech.Techs.Add(t.Id);
            foreach (var id in new[] { "battleship_mk2", "heavy_cruiser_mk2", "fleet_carrier_mk2", "interceptor_mk2", "interceptor_mk2", "heavy_frigate_mk2" })
                if (_sim.ShipyardDesigns.FirstOrDefault(d => d.Blueprint.Id == id) is { } md) Uzay.Sim.World.Fleet.Add(_sim, md, adp.Position, adp.Style);
            Uzay.Sim.World.Fleet.Regroup(_sim, adp.Position, 0);
            _sim.Mech.Doctrine = 1; _sim.Mech.DroneBomber = true; _sim.Mech.FocusFire = true;
            _sim.Mech.Armada = new Uzay.Sim.World.ArmadaState(_sim.CurrentSystem.Id, 600, 4);
            Uzay.Sim.World.Round17.OnEnter(_sim);
            _sim.Mech.PatrolTimer = -1; _holdStill = true;
        }
        if (OS.GetCmdlineUserArgs().Contains("--signal-demo") && Player is { } sgp) // bulutta görsel kontrol: sinyaller (görev 107)
        {
            var sg = Uzay.Sim.World.Signals.Of(_sim, _sim.CurrentSystem).FirstOrDefault();
            if (sg is not null) { sgp.Teleport(new NVec(sg.X - 60, sg.Y + 20), 0); sgp.Velocity = NVec.Zero; }
            Uzay.Sim.World.Signals.Ping(_sim);
        }
        if (OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--unique-demo")) is { } udArg) // bulutta görsel kontrol: benzersiz olay
        {
            Uzay.Sim.World.Uniques.Ensure(_sim);
            string uid = udArg.Contains('=') ? udArg[(udArg.IndexOf('=') + 1)..] : "silent_leviathan";
            var un = _sim.Mech.Uniques.First(x => x.Id == uid);
            var site = new System.Numerics.Vector2(un.X, un.Y);
            _sim.DebugEnterSystem(un.System, site + new System.Numerics.Vector2(-25, 12)); _holdStill = true;
            ResetViews();
        }
        if (OS.GetCmdlineUserArgs().Contains("--research-demo")) // bulutta görsel kontrol: teknoloji ağacı
        {
            _sim.Mech.ResearchExtra = 140;
            foreach (var t in new[] { "t_sensors", "t_kits", "t_logistics", "t_autoguns", "t_frigates" }) Uzay.Sim.World.Research.Learn(_sim, t);
            _research.Toggle(_sim, _data.Catalog);
        }
        if (OS.GetCmdlineUserArgs().Contains("--captain-demo")) // bulutta görsel kontrol: kaptan paneli
        {
            Uzay.Sim.World.Career.Add(_sim, "scans", 12); _sim.Mech.ResearchBonus = 30; _sim.Mech.Prisoners = 3;
            Uzay.Sim.World.Research.Learn(_sim, "t_sensors");
            _captain.Toggle(_sim);
        }
        if (OS.GetCmdlineUserArgs().Contains("--pirate-mix") && Player is { } pmp && _sim.PirateDesign is { } pmd) // bulutta görsel kontrol: korsan rolleri
        {
            pmp.Teleport(pmp.Position + new NVec(0, -150), 0); pmp.Velocity = NVec.Zero;
            var list = new List<Uzay.Sim.Ships.ShipDesign> { pmd }; list.AddRange(_sim.PirateVariants);
            for (int i = 0; i < list.Count; i++)
            {
                var ps = _sim.Spawn(list[i], pmp.Position + new NVec(45 + i * 10, -25 + i * 25), MathF.PI, PirateFaction, AiKind.Pirate);
                ps.Style = _sim.Galaxy.Def.Factions.FirstOrDefault(f => f.Kind == Uzay.Sim.Data.FactionKind.Pirate)?.ArtStyle ?? "";
            }
        }
        if (OS.GetCmdlineUserArgs().FirstOrDefault(x => x.StartsWith("--station-style=")) is { } ssty) WorldDecor.DemoStationStyle = ssty.Split('=')[1]; // bulutta görsel kontrol: istasyon ırk dili
        if (OS.GetCmdlineUserArgs().FirstOrDefault(x => x.StartsWith("--station-kind=")) is { } sknd) WorldDecor.DemoStationKind = sknd.Split('=')[1]; // bulutta görsel kontrol: istasyon türü
        if (OS.GetCmdlineUserArgs().FirstOrDefault(x => x.StartsWith("--station-level=")) is { } sld && _sim.Stations.FirstOrDefault() is { } slst) // bulutta görsel kontrol: istasyon seviyesi
        {
            Uzay.Sim.World.StationGrowth.OnTrade(_sim, slst, new[] { 0f, 0f, 150f, 500f, 1200f }[int.Parse(sld.Split('=')[1])]);
            bool sclose = OS.GetCmdlineUserArgs().Contains("--station-close");
            if (Player is { } slp) { slp.Teleport(slst.Position + (sclose ? new NVec(slst.Def.Radius * 0.75f, slst.Def.Radius * 1.25f) : new NVec(slst.Def.Radius + 25, 0)), MathF.PI); slp.Velocity = NVec.Zero; _holdStill = true; }
            if (sclose) _camera.StepZoom(-_camera.ZoomIndex); // v0.59: yakın plan gerçekten yakınlaşır (en yakın kademe)
        }
        if (OS.GetCmdlineUserArgs().FirstOrDefault(x => x.StartsWith("--station-grid=")) is { } sgd && _sim.Stations.FirstOrDefault() is { } sgst) // bulutta görsel tarama: 6 ırk × 8 tür tek karede
        {
            // --station-grid=seviye[:çeyrek]  çeyrek 1..4 = levhanın dörtte biri (4 tür × 3 ırk) yakından
            var sga = sgd.Split('=')[1].Split(':');
            WorldDecor.DemoStationGrid = int.Parse(sga[0]);
            int sgq = sga.Length > 1 ? int.Parse(sga[1]) : 0;
            float gr = sgst.Def.Radius * Units.PixelsPerUnit, gs = gr * WorldDecor.GridStep;
            var vp = GetViewportRect().Size;
            _demoCam = Units.ToPixels(sgst.Position) + (sgq == 0 ? new Vector2(3.5f, 2.5f) : new Vector2(1.5f + 4 * ((sgq - 1) % 2), 1f + 3 * ((sgq - 1) / 2))) * gs;
            _demoCamZoom = sgq == 0 ? Mathf.Min(vp.X / (8f * gs), vp.Y / (6f * gs)) : Mathf.Min(vp.X / (4f * gs), vp.Y / (3f * gs));
            if (Player is { } sgpl) { sgpl.Teleport(sgst.Position + new NVec(-sgst.Def.Radius * 3.2f, -sgst.Def.Radius * 3.2f), 0); sgpl.Velocity = NVec.Zero; }
            _holdStill = true;
        }
        if (OS.GetCmdlineUserArgs().FirstOrDefault(x => x.StartsWith("--hazard-demo=")) is { } hzd && Player is { } hzp) // bulutta görsel kontrol: tehlike bölgesi
            _sim.CurrentSystem.Hazard = new Uzay.Sim.World.Hazard(hzd.Split('=')[1], hzp.Position + new NVec(20, 5), 40);
        if (OS.GetCmdlineUserArgs().FirstOrDefault(x => x.StartsWith("--lore-n=")) is { } lnd) // bulutta görsel kontrol: bulunmuş parçalar
            for (int i = 0; i < int.Parse(lnd["--lore-n=".Length..]); i++) _sim.Lore.Add("gate:demo" + i);
        if (OS.GetCmdlineUserArgs().FirstOrDefault(x => x.StartsWith("--lore-demo=")) is { } ld) // bulutta görsel kontrol: kadim yerler
        {
            string kind = ld.Split('=')[1];
            var g = _sim.Galaxy;
            StarSystem? ls = kind switch
            {
                "inscription" => g.Systems.FirstOrDefault(x => x.InscribedGate is not null),
                "ruin" => g.Systems.FirstOrDefault(x => x.Ruin is not null),
                "silent" => g.Systems.FirstOrDefault(x => x.Mega == "silent_gate"),
                "ring" => g.Systems.FirstOrDefault(x => x.Mega == "broken_ring"),
                "cage" => g.Systems.FirstOrDefault(x => x.Mega == "sun_cage"),
                _ => null,
            };
            if (ls is not null)
            {
                NVec at = kind switch
                {
                    "inscription" => ls.Gates.First(x => x.Id == ls.InscribedGate).Position + new NVec(12, 4),
                    "ruin" => ls.Ruin!.Value + new NVec(10, 4),
                    "silent" => ls.MegaPosition + new NVec(0, 40),
                    "ring" => ls.StarPosition + new NVec(0, 105),
                    _ => ls.StarPosition + new NVec(0, 75),
                };
                ls.Visited = ls.Known = true;
                _sim.DebugEnterSystem(ls.Id, at);
                if (OS.GetCmdlineUserArgs().Contains("--map-demo")) _map.Open(_sim);
            }
        }
        if (OS.GetCmdlineUserArgs().Contains("--lore-page")) { OpenMenu(); _menu.OpenLore(); }
        if (OS.GetCmdlineUserArgs().Contains("--crash-test")) // bulutta kontrol: hata raporu yazılıyor mu
        {
            Settings.CrashReports = true;
            GetTree().CreateTimer(0.5).Timeout += () => throw new System.InvalidOperationException("crash-test");
        }
        if (OS.GetCmdlineUserArgs().Contains("--feedback-demo")) { OpenMenu(); _menu.OpenFeedback(); }
        if (OS.GetCmdlineUserArgs().Contains("--jump-demo") && _sim.CurrentSystem.Gates.FirstOrDefault() is { } jg) // bulutta görsel kontrol: atlama + ipucu
            { if (Player is { } jp) { jp.Teleport(jg.Position + new NVec(34, 10), 0); jp.Velocity = NVec.Zero; } GetTree().CreateTimer(1.0).Timeout += () => StartJump(jg); }
        if (OS.GetCmdlineUserArgs().FirstOrDefault(x => x.StartsWith("--interior-demo")) is { } intd && Player is { } intp) InteriorDemo(intp, intd.Contains('=') ? intd.Substring(intd.IndexOf('=') + 1) : ""); // bulutta görsel kontrol: iç parçalar (v0.63)
        if (OS.GetCmdlineUserArgs().FirstOrDefault(x => x.StartsWith("--arsenal-demo=")) is { } arsd && Player is { } arsp) ArsenalDemo(arsp, arsd.Substring("--arsenal-demo=".Length)); // bulutta görsel kontrol: motor/silah/zırh aileleri (v0.61)
        if (OS.GetCmdlineUserArgs().Contains("--cell-demo") && Player is { } cellp) CellDemo(cellp); // bulutta görsel kontrol: kare kare hasar, kopan parça
        if (OS.GetCmdlineUserArgs().Contains("--damage-demo") && Player is { } dmp) // bulutta görsel kontrol: duman, kıvılcım, motor izi
        {
            dmp.DestroyPart(1); dmp.DestroyPart(3); dmp.HullHp = dmp.HullMax * 0.25f;
        }
        if (OS.GetCmdlineUserArgs().Contains("--log-demo")) // bulutta görsel kontrol: bildirim geçmişi
        {
            Toast(Tr("TOAST_NEW_GAME")); Uzay.Sim.World.Events.Fire(_sim, "gate_closure");
            Toast("★ " + string.Format(Tr("TOAST_ACHIEVEMENT"), Tr("ACH_FIRST_JUMP_NAME")), true);
            Toast(string.Format(Tr("TOAST_RESCUED"), "Ayla Kaya", 2), true);
            GetTree().CreateTimer(0.5).Timeout += _log.Toggle;
        }
        if (OS.GetCmdlineUserArgs().Contains("--career-demo")) // bulutta görsel kontrol
        {
            Uzay.Sim.World.Career.Add(_sim, "play_time", 5420); Uzay.Sim.World.Career.Add(_sim, "trade_income", 18400);
            Uzay.Sim.World.Career.Add(_sim, "jumps", 23); Uzay.Sim.World.Career.Add(_sim, "battles", 7); Uzay.Sim.World.Career.Add(_sim, "mined", 160);
            if (OS.GetCmdlineUserArgs().Contains("--ach")) { Uzay.Sim.World.Achievements.Check(_sim); OpenMenu(); _menu.OpenAchievements(); }
            else { OpenMenu(); _menu.OpenCareer(); }
        }
        if (OS.GetCmdlineUserArgs().Contains("--recap-demo")) // bulutta görsel kontrol
        {
            Uzay.Sim.World.Events.Fire(_sim, _sim.Economy.Events[0].Id); _sim.NewEvent = null;
            Uzay.Sim.World.Career.Add(_sim, "play_time", 3900);
            _pendingRecap = ("2026-12-12 18:40", Uzay.Sim.World.Recap.Build(_sim));
        }
        if (OS.GetCmdlineUserArgs().Contains("--backups-demo")) // bulutta görsel kontrol
        {
            for (int i = 0; i < 3; i++) SaveService.Write(_sim, SaveService.Manual);
            OpenMenu(); _menu.OpenBackups();
        }
        if (OS.GetCmdlineUserArgs().Contains("--photo-demo")) { _camera.StepZoom(-1); TogglePhoto(); if (OS.GetCmdlineUserArgs().Contains("--photo-save")) _ = TakePhoto(); } // bulutta görsel kontrol
        if (OS.GetCmdlineUserArgs().Contains("--livery-demo") && Player is { } lvp) // bulutta görsel kontrol
        {
            Uzay.Sim.World.Livery.Set(_sim, lvp, "Kızıl Kartal", 3, 0);
            if (_trade.IsOpen) { _trade.Refresh(); _trade.ScrollServicesToEnd(); }
        }
        if (OS.GetCmdlineUserArgs().Contains("--battle-demo")) // bulutta görsel kontrol
            _sim.LastBattle = new Uzay.Sim.World.BattleReport(42, 3, 610, 145, 38, 360, 0, 1, false, false, 1);
        if (OS.GetCmdlineUserArgs().Contains("--scan-demo")) Uzay.Sim.World.Scanning.Complete(_sim); // bulutta görsel kontrol
        if (OS.GetCmdlineUserArgs().Contains("--prize-demo") && Player is { } pp && _sim.PirateDesign is { } pd)
        {
            // bulutta görsel kontrol: oyuncunun yanında etkisiz korsan
            pp.Teleport(pp.Position + new NVec(150, 0), 0); pp.Velocity = NVec.Zero;
            var pr = _sim.Spawn(pd, pp.Position + new NVec(pp.Design.Radius + pd.Radius + 3, 0), 3.4f, 1, Uzay.Sim.AI.AiKind.Pirate);
            pr.Shield = 0;
            while (!pr.Disabled && !pr.Destroyed) Uzay.Sim.Combat.CombatModel.ApplyHit(_sim, pr, pr.Position, -1, 3f, Uzay.Sim.Data.DamageType.Kinetic);
        }
        if (OS.GetCmdlineUserArgs().FirstOrDefault(x => x.StartsWith("--services-demo=")) is { } sd && Player is { } dp
            && _sim.DockedStation(dp) is { } dst)
        {
            // bulutta görsel kontrol: hasar, itibar, bir sözleşme; istasyon paneli istenen sekmede
            dp.DestroyPart(1); dp.HullHp -= 25;
            foreach (var f in Uzay.Sim.World.Reputation.Republics(_sim)) Uzay.Sim.World.Reputation.Add(_sim, f, f == _sim.CurrentSystem.Owner ? 35 : 12);
            _sim.Credits = 2400;
            if (OS.GetCmdlineUserArgs().Contains("--prices-demo")) // fiyat defterine birkaç uzak istasyon
            {
                Uzay.Sim.World.Career.Add(_sim, "play_time", 900);
                foreach (var sys in _sim.Galaxy.Systems.Take(4))
                    foreach (var pst in sys.Stations.Take(1))
                        foreach (var pm in pst.Market)
                        {
                            float mid = Uzay.Sim.World.Economy.MidPrice(_sim.Good(pm.Good), pm);
                            _sim.Prices[pst.Id + "|" + pm.Good] = new Uzay.Sim.World.PriceQuote(pst.Id, sys.Id, pm.Good, mid * 1.08f, mid * 0.92f, 900 - sys.Id * 60);
                        }
                Uzay.Sim.World.PriceBook.Record(_sim, dst);
            }
            if (OS.GetCmdlineUserArgs().Contains("--officer-demo"))
            {
                _sim.Credits = 9000;
                Uzay.Sim.World.Officers.Hire(_sim, dp, dst, new Uzay.Sim.World.Officer("Deniz Kaya", Uzay.Sim.World.OfficerRole.Gunner, 2, 3));
                Uzay.Sim.World.Officers.Hire(_sim, dp, dst, new Uzay.Sim.World.Officer("Vel-Oru", Uzay.Sim.World.OfficerRole.Engineer, 3, 1, "orun"));
            }
            var offer = Uzay.Sim.World.Contracts.Offers(_sim, dst).FirstOrDefault(o => !o.IsBounty);
            if (offer is not null) Uzay.Sim.World.Contracts.Accept(_sim, dp, dst, offer);
            var hunt = Uzay.Sim.World.Contracts.Offers(_sim, dst).FirstOrDefault(o => o.IsBounty);
            if (hunt is not null && OS.GetCmdlineUserArgs().Contains("--accept-hunt")) Uzay.Sim.World.Contracts.Accept(_sim, dp, dst, hunt);
            if (OS.GetCmdlineUserArgs().Contains("--wanted") && Uzay.Sim.World.Reputation.RepublicOf(_sim, _sim.CurrentSystem) is { } wr)
            {
                Uzay.Sim.World.Law.AddWanted(_sim, wr, 60);
                dp.AddCargo("contraband", 3);
            }
            _sim.Clock.Paused = true;
            _trade.Open(_sim, _data.Catalog, dst);
            _trade.ShowTab(int.Parse(sd.Split('=')[1]));
            if (OS.GetCmdlineUserArgs().FirstOrDefault(x => x.StartsWith("--scroll=")) is { } scr) _trade.ScrollServicesBy(int.Parse(scr.Split('=')[1]));
        }
        if (OS.GetCmdlineUserArgs().FirstOrDefault(x => x.StartsWith("--codex-demo=")) is { } cd)
        {
            // bulutta görsel kontrol: birkaç kartı aç, ansiklopediyi istenen kartta göster
            Uzay.Sim.World.Codex.OnEnterSystem(_sim, _sim.CurrentSystem);
            Uzay.Sim.World.Codex.OnTick(_sim);
            foreach (var x in new[] { "site:nest", "faction:pirates", "planet:gas", "planet:lava", "good:crystal" }) Uzay.Sim.World.Codex.Unlock(_sim, x);
            OpenCodex();
            _codex.Select(cd.Split('=')[1]);
        }
        if (OS.GetCmdlineUserArgs().Contains("--wreck-demo") && Player is { } wp)
        {
            // bulutta görsel kontrol: oyuncu enkazı + korsan ganimeti
            _sim.CurrentSystem.Wrecks.Add(new Uzay.Sim.World.Wreck { Id = 900, Position = wp.Position + new NVec(-12, -7), Cargo = new() { ["crystal"] = 4 }, Life = 880, FromPlayer = true, Hull = wp.Design.Hull.Custom ? null : wp.Design.Hull.Id, Style = wp.Style, Radius = wp.Design.Radius, Angle = 0.6f });
            _sim.CurrentSystem.Wrecks.Add(new Uzay.Sim.World.Wreck { Id = 901, Position = wp.Position + new NVec(12, 8), Cargo = new() { ["iron_ore"] = 3 }, Life = 150 });
            // süs enkazları: taze (kızgın) ve eski (ayrılmış), farklı ırklar
            if (OS.GetCmdlineUserArgs().Contains("--hulk-demo"))
            {
                var hp0 = Units.ToPixels(wp.Position);
                GetTree().CreateTimer(0.5).Timeout += () =>
                {
                    _decor.AddHulk("hull_destroyer", "korsan", hp0 + new Vector2(300, -190), 2.2f, 9f, 11, 2f);
                    _decor.AddHulk("hull_frigate", "orun", hp0 + new Vector2(260, 200), -0.4f, 6f, 23, 30f);
                    _decor.AddHulk("hull_corvette", "kul", hp0 + new Vector2(520, 20), 1.1f, 4.5f, 37, 12f);
                };
            }
        }
        if (OS.GetCmdlineUserArgs().Contains("--fleet-demo") && Player is { } fp && _sim.DockedStation(fp) is { } fst)
        {
            // bulutta görsel kontrol: üç filo gemisi (2 eskort, 1 madenci) + filo paneli
            _sim.Credits = 40000;
            var ids = OS.GetCmdlineUserArgs().Contains("--hulls3") ? new[] { "heavy_frigate", "deep_miner", "heavy_frigate" } : OS.GetCmdlineUserArgs().Contains("--new-hulls") ? new[] { "patrol_corvette", "patrol_corvette", "bulk_freighter" } : new[] { "light_scout", "light_scout", "mining_barge" };
            foreach (var id in ids)
                if (_sim.ShipyardDesigns.FirstOrDefault(d => d.Blueprint.Id == id) is { } fd) Uzay.Sim.World.Fleet.Buy(_sim, fp, fst, fd);
            _fleet.Toggle(_sim);
            if (OS.GetCmdlineUserArgs().Contains("--fight")) { _fleet.Close(); fp.Teleport(fp.Position + new NVec(120, 0), 0); fp.Velocity = NVec.Zero; Uzay.Sim.World.Fleet.Regroup(_sim, fp.Position, 0); SpawnPirate(); SpawnPirate(); }
        }
        if (OS.GetCmdlineUserArgs().FirstOrDefault(x => x.StartsWith("--settings-demo=")) is { } sdm)
        {
            _sim.Clock.Paused = true;
            _menu.OpenSettingsPage(int.Parse(sdm.Split('=')[1]));
        }
        if (OS.GetCmdlineUserArgs().FirstOrDefault(x => x.StartsWith("--access-demo=")) is { } adm)
            Settings.AccessMode = int.Parse(adm.Split('=')[1]);
        if (OS.GetCmdlineUserArgs().FirstOrDefault(x => x.StartsWith("--goto-good=")) is { } gg)
        {
            // bulutta görsel kontrol: bu malın asteroidi olan ilk sisteme ışınlan
            var good = gg.Split('=')[1];
            var gs = _sim.Galaxy.Systems.FirstOrDefault(s => s.Asteroids.Any(r => r.Good == good));
            var rock = gs?.Asteroids.First(r => r.Good == good);
            if (gs is not null && rock is not null) { _sim.DebugEnterSystem(gs.Id, rock.Position + new NVec(30, 6)); ResetViews(); }
        }
        if ((!_autopilot && !Session.TitleShown) || OS.GetCmdlineUserArgs().Contains("--title-demo"))
        {
            // ana menü (karar 361/459): son kaydın dünyası arkada, duraklatılmış
            Session.TitleShown = true;
            _sim.Clock.Paused = true;
            _title.Open(_sim);
        }
        if (OS.GetCmdlineUserArgs().Contains("--rare-demo") && Uzay.Sim.World.Species.RareSystem(_sim) is { } rz)
        {
            // bulutta görsel kontrol: nadir bölgeye, Orun durağının yanına
            var alien = rz.Stations.FirstOrDefault(s => s.Def.Kind == "alien");
            _sim.DebugEnterSystem(rz.Id, (alien?.Position ?? NVec.Zero) + new NVec(40, 20));
            ResetViews();
        }
        if (OS.GetCmdlineUserArgs().Contains("--route-demo")) // bulutta görsel kontrol: komşuları "gezilmiş" say, 3 atlamalık rota
        {
            var g = _sim.Galaxy;
            foreach (var n in g.Neighbors(_sim.CurrentSystem.Id).ToList()) { g[n].Visited = true; foreach (var m in g.Neighbors(n)) { g[m].Known = true; } }
            var far = g.Systems.Where(x => x.Known && Uzay.Sim.World.Route.Plan(_sim, x.Id) is { } pl && pl.Count >= 2).OrderByDescending(x => Uzay.Sim.World.Route.Plan(_sim, x.Id)!.Count).FirstOrDefault();
            if (far is not null) Uzay.Sim.World.Route.Set(_sim, far.Id);
        }
        if (OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--zoom2=")) is { } zd2) _camera.StepZoom(int.Parse(zd2["--zoom2=".Length..]) - _camera.ZoomIndex); // demo zumunu ez
        if (OS.GetCmdlineUserArgs().Contains("--map-reveal")) // bulutta görsel kontrol: yakın 40 sistem gezilmiş sayılır
            foreach (var ms in _sim.Galaxy.Systems.OrderBy(q => System.Numerics.Vector2.Distance(q.MapPosition, _sim.CurrentSystem.MapPosition)).Take(40)) { ms.Known = true; ms.Visited = true; }
        if (OS.GetCmdlineUserArgs().Contains("--map-demo")) OpenMap(); // bulutta görsel kontrol
        if (OS.GetCmdlineUserArgs().Contains("--map-character")) { OpenMap(); _map.ShowCharacter(); _map.DemoHover(_sim.Galaxy.Neighbors(_sim.CurrentSystem.Id).FirstOrDefault(-1)); } // 14.12 karakter katmanı
        if (OS.GetCmdlineUserArgs().Contains("--newgame-demo")) { _sim.Clock.Paused = true; _menu.OpenNewGame(); }
        if (OS.GetCmdlineUserArgs().Contains("--nest-demo"))
        {
            // bulutta görsel kontrol: korsan yuvasının yanına ışınlan
            var ps = _sim.Galaxy.Systems.FirstOrDefault(s => s.NestAlive);
            if (ps is not null) { _sim.DebugEnterSystem(ps.Id, ps.NestPosition + new NVec(26, 10)); ResetViews(); }
        }
    }

    /// <summary>Session'da dünya varsa onu kullanır, yoksa yeni oyun kurar. Atölyeden gelen şablonu gemiye uygular.</summary>
    private void StartOrResume()
    {
        _data = Session.Data ??= GameData.Load();
        foreach (var pd in _data.Catalog.Parts.Values) CombatFx.Tiers[pd.Id] = pd.Tier; // kademe görseli (görev 328)
        if (Session.TestFight is { } tf) { StartTestFight(tf); return; }
        if (Session.Sim is null)
        {
            // ilk açılış: son kayıt varsa ondan devam (otomatik denemede kayıtlar yok sayılır)
            if (_autopilot || !LoadLatest(quiet: true)) NewWorld();
            else Toast(Tr("TOAST_LOADED"));
            return;
        }
        _sim = Session.Sim;

        if (Session.FlyBlueprint is { } fly)
        {
            Session.FlyBlueprint = null;
            var r = ShipBuilder.Build(fly, _data.Catalog, _data.Build);
            if (r.Design is not null) _sim.ReplacePlayerShip(r.Design);
            AutoSave();
        }
        _sim.Clock.Paused = false;
        ResetViews();
    }

    /// <summary>Boş dünya kurar (istasyonlar, taşlar, başlangıç gemisi). Kayıt yüklerken de temel budur.</summary>
    private Simulation CreateWorld(int seed, int systemCount = 0, float density = 0, int rev = GalaxyGenerator.CurrentRev)
    {
        var sim = new Simulation(_data.Flight, _data.Combat);
        sim.SightsEnabled = true; // görülecek yerler (tur 31)
        var def = _data.Galaxy with
        {
            SystemCount = systemCount > 0 ? systemCount : _data.Galaxy.SystemCount,
            Density = density > 0 ? density : _data.Galaxy.Density,
        };
        sim.SetupGalaxy(GalaxyGenerator.Generate(def, _data.Economy, seed, rev), _data.Economy);
        sim.NestDesign = Design(_data.Economy.PirateNest);
        sim.Catalog = _data.Catalog;
        sim.TowerDesign = Design(_data.Economy.DefenseTower);
        sim.BasicDesign = Design(_data.Economy.BasicShip);
        sim.PirateDesign = Design(_data.Economy.PirateShip);
        sim.DroneDesign = Design("drone_fighter"); // hangar dronu (görev 142)
        foreach (var pv in _data.Economy.PirateVariants) sim.PirateVariants.Add(Design(pv));
        sim.AshDesign = Design(_data.Economy.AshShip);
        foreach (var id in _data.Economy.TraderShips)
            if (Design(id) is { } td) sim.TraderDesigns.Add(td);
        foreach (var id in _data.Economy.FleetShips)
            if (Design(id) is { } fd) sim.ShipyardDesigns.Add(fd);
        // beş Hane'nin benzersiz gemileri: tersanede satılmaz, kadim görev zincirlerinin ödülüdür (MainStory)
        foreach (var uid in new[] { "unique_kor", "unique_yolcu", "unique_filiz", "unique_sur", "unique_gri_kabuk" })
            if (Design(uid) is { } ud) sim.UniqueDesigns[uid] = ud;
        // Örgü (robot ağı) gemileri: yalnız NPC
        foreach (var nid in new[] { "orgu_igne", "orgu_dugum", "orgu_cekirdek" })
            if (Design(nid) is { } nd) sim.NpcDesigns[nid] = nd;
        // ırka özel hazır gemiler (v0.57): ortak tersane listesine girmez, RaceKit seçer
        foreach (var bp in _data.Blueprints.Where(b => b.Race is not null).OrderBy(b => b.Id, StringComparer.Ordinal))
            if (Design(bp.Id) is { } rd) sim.RaceShips.Add(rd);
        if (Session.Demo) Uzay.Sim.World.DemoMode.Apply(sim);
        return sim;
    }

    /// <summary>Rastgele seed (otomatik denemede sabit 42).</summary>
    /// <summary>Oyun sürümü (HUD, raporlar, OKU-BENI).</summary>
    public const string Version = "0.202";

    public static int RandomSeed() => (int)(Time.GetUnixTimeFromSystem() % 1_000_000_007);

    /// <summary>Seçeneksiz açılışta sistem sayısı: --systems=N (bulutta kontrol), otopilotta veri varsayılanı (24), oyuncuda orta boy (100).</summary>
    private int SystemsArg()
    {
        if (OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--systems=")) is { } a && int.TryParse(a[10..], out int n)) return Math.Clamp(n, 8, 200);
        return _autopilot ? 0 : PauseMenu.Sizes[2]; // varsayılan 200 sistem (kullanıcı kararı 13.12 20:40Z)
    }

    private void NewWorld(NewGameOptions? opt = null)
    {
        // yeni oyun (karar 354): seçenekler yeni oyun ekranından; ilk açılışta galaxy.json varsayılanları
        int seed = opt?.Seed ?? (_autopilot ? 42 : RandomSeed());
        var sim = CreateWorld(seed, Session.Demo ? Uzay.Sim.World.DemoMode.SystemCount : opt?.SystemCount ?? SystemsArg(), opt?.Density ?? 0);
        var st = sim.FindStation(_data.Economy.StartStation) ?? sim.Stations.FirstOrDefault();
        if (sim.BasicDesign is null || st is null)
        {
            GD.PushError("[Uzay] economy.json: başlangıç gemisi ya da istasyonu bulunamadı.");
            return;
        }
        Uzay.Sim.World.Difficulty.Apply(sim, opt?.Difficulty ?? Uzay.Sim.World.Difficulty.Normal);
        sim.PlayerShipId = sim.Spawn(sim.BasicDesign, st.Position).Id;
        // başlangıç senaryosu (karar 339); ilk açılışta "genç pilot"
        sim.Update(1.0 / 60); // kenetlenme durumu otursun (senaryo sözleşmesi için)
        var scen = Uzay.Sim.World.Scenarios.Find(sim, opt?.Scenario ?? OS.GetCmdlineUserArgs().FirstOrDefault(x => x.StartsWith("--scenario="))?["--scenario=".Length..]);
        if (scen is not null) Uzay.Sim.World.Scenarios.Apply(sim, scen, Design(scen.Ship));
        // rehberli açılış (karar 400): senaryo isterse; bulut otomatik pilotunda yalnız istenirse
        // miras (görev 65, karar 352): önceki kariyerlerden; bulut otomatik pilotunda kapalı (belirlenimci denemeler)
        sim.CareerId = Guid.NewGuid().ToString("N")[..12];
        if ((opt?.UseLegacy ?? true) && !_autopilot && Uzay.Sim.World.Legacy.BonusFor(LegacyStore.Load()) is { } legacy)
            Uzay.Sim.World.Legacy.Apply(sim, legacy);
        if ((scen?.Tutorial ?? true) && (!_autopilot || OS.GetCmdlineUserArgs().Contains("--tutorial-demo"))) Uzay.Sim.World.Tutorial.Start(sim);
        // ana görev zinciri (ölçüm turu 14.12: yeni oyunda hiç başlatılmıyordu, yalnız eski kayıtta açılıyordu)
        if (!_autopilot || OS.GetCmdlineUserArgs().Contains("--main-story")) Uzay.Sim.World.MainStory.Start(sim);
        Session.Sim = _sim = sim;
        ResetViews();
    }

    private bool LoadLatest(bool quiet = false) => SaveService.Latest() is { } slot && LoadSlot(slot, quiet);

    /// <summary>Bir kayıt yuvasını (ya da yedeği) yükle.</summary>
    private bool LoadSlot(string slot, bool quiet = false)
    {
        try
        {
            var save = SaveService.Read(slot);
            var sim = CreateWorld(save.Seed, save.SystemCount, save.Density, save.WorldRev); // eski kayıt kendi dünya adımıyla (kadim ırk bölgesi yok)
            SaveSystem.Restore(sim, save, _data.Catalog, _data.Build);
            sim.DemoMode = Session.Demo; // demo kaydı tam sürümde sınırsız devam eder (karar 376)
            Session.Sim = _sim = sim;
            ResetViews();
            if (!quiet) Toast(string.Format(Tr("TOAST_LOADED_AT"), save.SavedAt));
            _pendingRecap = (save.SavedAt, Uzay.Sim.World.Recap.Build(sim));
            return true;
        }
        catch (System.Exception e)
        {
            GD.PushWarning($"[Uzay] Kayıt yüklenemedi: {e.Message}");
            if (!quiet) _menu.SetStatus(Tr("MENU_LOAD_FAILED"));
            else Toast(Tr("MENU_LOAD_FAILED"));
            return false;
        }
    }

    private void AutoSave()
    {
        if (_autopilot || _sim is null || _testFight) return; // test savaşı kaydedilmez
        SaveService.Write(_sim, SaveService.Auto);
    }

    private void Quit()
    {
        AutoSave();
        GetTree().Quit();
    }

    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest) AutoSave();
    }

    /// <summary>Kısa bildirim. Önceki bildirim hâlâ okunuyorsa üstüne yazmaz, altına ekler (en çok 3 satır).</summary>
    private void Toast(string text, bool important = false)
    {
        var pt = TimeSpan.FromSeconds(Uzay.Sim.World.Career.Get(_sim, "play_time"));
        _log?.Add(text, important, $"{(int)pt.TotalMinutes}:{pt.Seconds:00}");
        if (_toastTime > 0.8 && _toast.Text.Length > 0 && _toast.Text != text)
        {
            var lines = _toast.Text.Split('\n').TakeLast(2).Append(text);
            _toast.Text = string.Join("\n", lines);
            _toastTime = Math.Max(_toastTime, 2.5) + 1.0;
            return;
        }
        _toast.Text = text;
        _toastTime = 3.0;
    }

    private void OpenMenu()
    {
        _pausedBeforeMenu = _sim.Clock.Paused;
        _sim.Clock.Paused = true;
        if (Player is { } p) p.Control = default;
        _menu.Open();
    }

    private void CloseMenu()
    {
        _menu.Close();
        _sim.Clock.Paused = _pausedBeforeMenu;
    }

    /// <summary>Dünya değişti (yeni oyun / yükleme): tüm görüntüleri yeniden kur, kamerayı gemiye al.</summary>
    private void ResetViews()
    {
        _nestsSeen = _sim.NestsDestroyed;
        foreach (var v in _views.Values) v.QueueFree();
        _views.Clear();
        _trade?.Close();
        _wasDocked = true; // yüklenir yüklenmez otomatik kayıt yapma
        SyncViews();
        if (_playerView is not null) _camera.Position = _playerView.Position;
    }

    private ShipDesign? Design(string blueprintId)
    {
        var bp = _data.Blueprints.FirstOrDefault(b => b.Id == blueprintId);
        if (bp is null) return null;
        var r = ShipBuilder.Build(bp, _data.Catalog, _data.Build);
        if (!r.IsValid) GD.PushWarning($"[Uzay] '{bp.Id}' geçersiz: {string.Join(", ", r.Issues.Select(i => i.Code))}");
        return r.Design;
    }

    private Ship? Player => _sim.PlayerShip;

    /// <summary>Simülasyondaki gemilerle görüntüleri eşler: yenilere görüntü ekler, yok olanları kaldırır.</summary>
    private void SyncViews()
    {
        var alive = new HashSet<int>();
        foreach (var ship in _sim.Ships)
        {
            alive.Add(ship.Id);
            if (_views.TryGetValue(ship.Id, out var existing))
            {
                if (existing.Ship == ship) continue;
                existing.QueueFree(); // aynı kimlik başka gemi (olmamalı ama güvenli)
            }
            var view = new ShipView { Name = $"Ship{ship.Id}" };
            view.Bind(ship);
            if (ship.Faction == PirateFaction)
                view.SelfModulate = new Color(1f, 0.72f, 0.68f); // yer tutucu korsan paleti (karar 418 sonra)
            _shipLayer.AddChild(view);
            _views[ship.Id] = view;
        }
        foreach (var id in _views.Keys.Where(k => !alive.Contains(k)).ToList())
        {
            _views[id].QueueFree();
            _views.Remove(id);
        }
        _playerView = Player is { } p && _views.TryGetValue(p.Id, out var pv) ? pv : null;
        foreach (var v in _views.Values) { v.IsPlayer = v == _playerView; v.IsWingman = v.Ship?.Ai == Uzay.Sim.AI.AiKind.Wingman; v.IsHostile = v.Ship is { } vs && vs.Faction != 0; }
        if (_playerView is not null)
        {
            // kişiselleştirme (karar 370) yalnız oyuncu gemisinde
            var lv = _sim.Livery;
            _playerView.Paint = Uzay.Sim.World.Livery.PaintHex(_sim) is { } ph ? new Color(ph) : null;
            _playerView.Emblem = lv.Emblem;
            _playerView.NameLabel = lv.Name.Length > 0 ? lv.Name : null;
        }
    }

    public override void _Process(double delta)
    {
        if (_sim is null || _leaving || !IsInsideTree()) return;
        if (_platform?.Platform is GodotSteamPlatform gsp) gsp.Tick();
        if (_platform is not null && (_platformTimer -= delta) <= 0) { _platformTimer = 5; _platform.Sync(_sim); }
        UpdateBox();
        Update10(delta);
        UpdateActionBar(delta);
        UpdateGauge();

        if (_toastTime > 0)
        {
            _toastTime -= delta;
            _toast.Modulate = new Color(1, 1, 1, Mathf.Clamp((float)_toastTime, 0, 1));
        }

        if (_autopilot && !_holdStill) Autopilot(delta);
        else if (_photo) PhotoPan(delta);
        else if (!_trade.IsOpen && !_menu.IsOpen && !_map.IsOpen && !_jump.Running && !_title.IsOpen && !_story.IsOpen && !_empire.Typing && !(_cheats?.Visible ?? false)) ReadInput();
        if (_leaving) return;
        var simWatch = System.Diagnostics.Stopwatch.StartNew();
        _sim.Update(delta * SlowFactor(delta));
        _lastSimMs = simWatch.Elapsed.TotalMilliseconds;
        SyncViews();

        float alpha = (float)_sim.Clock.Alpha;
        // ekran dışı kırpma (görev 89): görünür alan + pay dışında kalan gemiler çizilmez
        var vp = GetViewport().GetVisibleRect();
        var inv = GetViewport().GetCanvasTransform().AffineInverse();
        var cull = new Rect2(inv * vp.Position, Vector2.Zero).Expand(inv * (vp.Position + vp.Size)).Grow(240);
        ShipView.SimTime = (float)(_sim.Clock.SimSeconds + alpha * Uzay.Sim.SimClock.StepSeconds);
        foreach (var v in _views.Values)
        {
            v.Sync(alpha, cull);
            v.SetZoom(_camera.Zoom.X);
        }
        if (_stressFps && (_fpsTimer -= delta) <= 0) { _fpsTimer = 2; GD.Print($"[stres] gemi={_sim.Ships.Count} görünen={_views.Values.Count(v => v.Visible)} fps={Engine.GetFramesPerSecond()} sim_ms={_lastSimMs:0.00}"); }
        _fx.MarkedTargetId = Player?.CurrentTargetId;
        _fx.Sync(_sim, alpha, delta);
        _overlay.Sync(_sim, alpha, _camera.ZoomIndex, _camera.TierF);
        _shipFx.Cull = cull;
        _fx.Cull = cull;
        _overlay.Cull = cull;
        _shipFx.Step(_sim, alpha, (float)delta);
        _smokeFx.Step(_sim.Clock.Paused ? 0f : (float)delta);
        UpdateGfx(delta, cull);
        _audio.Sync(_sim, Player?.Position ?? Units.ToWorld(_camera.GlobalPosition), delta);
        if (Player is { } hp)
        {
            foreach (var ev in _sim.Events)
            {
                if (ev.ShipId == hp.Id && ev.Kind is Uzay.Sim.Combat.CombatEventKind.Hit or Uzay.Sim.Combat.CombatEventKind.PartDestroyed)
                { _camera.Shake(ev.Kind == Uzay.Sim.Combat.CombatEventKind.Hit ? 0.12f : 0.3f); _flash.Flash(0.35f); }
                else if (ev.Kind == Uzay.Sim.Combat.CombatEventKind.ShipDestroyed)
                {
                    // boyuta göre sarsıntı (görev 193): dev gemi patlaması uzaktan da hissedilir
                    int cls = ev.Radius > 0 ? ev.SizeClass : 2;
                    float reach = 40f + 30f * cls;
                    float dist = NVec.Distance(ev.Position, hp.Position);
                    if (dist < reach) _camera.Shake((0.15f + 0.12f * cls) * (1f - dist / reach * 0.6f));
                }
            }
        }
        var docked = Player is { } pl ? _sim.DockedStation(pl) : null;
        _decor.HighlightStation = docked?.Id;
        var gateHere = Player is not null ? _sim.PlayerGate() : null;
        _decor.HighlightGate = gateHere?.Id;
        _decor.PlayerPos = Player?.Position;
        _decor.ZoomTier = _camera.ZoomIndex; _decor.TierF = _camera.TierF;
        _background.StarTint = StarColor().Lerp(Colors.White, 0.55f);
        _background.SystemSeed = _sim.Galaxy.Seed * 31 + _sim.CurrentSystem.Id;
        {
            // bölge havası: Sayıcı bölgesi, Orun kuşağı, sahibin şekil dili
            var bsys = _sim.CurrentSystem;
            string style = _sim.Galaxy.Def.Factions.FirstOrDefault(f => f.Id == bsys.Owner)?.ArtStyle ?? "";
            if (!OS.GetCmdlineUserArgs().Any(a => a.StartsWith("--mood="))) _background.Mood = Uzay.Sim.World.Tactics.MachineSystem(_sim, bsys) ? "machine" : bsys.RareZone ? "orun" : style;
        }
        // kenetlenince otomatik kayıt (karar 394'ün dilim hali)
        if (docked is not null && !_wasDocked) { AutoSave(); if (!_autopilot) Toast(Tr("TOAST_AUTOSAVED")); }
        _wasDocked = docked is not null;
        _decor.Sync(_sim);
        if (_sim.Pickups.Count > 0)
        {
            // toplanan enkaz kargosu (karar 326)
            foreach (var grp in _sim.Pickups.GroupBy(x => x.Good))
                _pickupSum[grp.Key] = _pickupSum.GetValueOrDefault(grp.Key) + grp.Sum(x => x.Amount);
            _pickupTimer = 0.6;
        }
        foreach (var lost in _sim.FleetLost) Toast(string.Format(Tr("TOAST_FLEET_LOST"), Tr(lost)));
        if (_sim.LastScan is { } scan)
        {
            Toast(string.Format(Tr("TOAST_SCANNED"), Tr(_sim.Galaxy.Faction(scan.Faction).NameKey), scan.Seized, scan.Fine));
            AudioDirector.Ui("alert");
            _sim.LastScan = null;
        }
        bool clean = _photo || _cleanShot; // --clean: mağaza görselleri için arayüzsüz kare (görev 86)
        GetNode<CanvasLayer>("Hud").Visible = _objective.Visible = !_title.IsOpen && !clean; // ana menüde ve fotoğrafta arayüz gizli
        _eventCard.Visible = _battleCard.Visible = _tips.Visible = _fleet.Visible = !clean;
        if (_cleanShot) _toast.Visible = false;
        _objective.Sync(_sim);
        if (!_autopilot || OS.GetCmdlineUserArgs().Contains("--tips-demo")) _tips.Sync(_sim, GetProcessDeltaTime());
        if (_sim.TutorialJustDone >= 0)
        {
            int done = _sim.TutorialJustDone;
            _sim.TutorialJustDone = -1;
            Toast(string.Format(Tr("TUTORIAL_DONE"), Tr($"TUTORIAL_{done}_TITLE"), done == Uzay.Sim.World.Tutorial.Count - 1 ? Uzay.Sim.World.Tutorial.FinalReward : Uzay.Sim.World.Tutorial.StepReward));
            AudioDirector.Ui("ui_confirm");
        }
        if (_pendingRecap is { } rc && !_title.IsOpen && !_menu.IsOpen)
        {
            _pendingRecap = null;
            _battleCard.ShowText(string.Format(Tr("RECAP_TITLE"), rc.SavedAt),
                BattleCard.FormatRecap(rc.Data, id => _sim.FindStation(id) is { } fs ? WorldDecor.StationName(fs) : id), "ui_map", 16f);
        }
        if (_sim.RouteArrived)
        {
            _sim.RouteArrived = false;
            Toast(Tr("TOAST_ROUTE_ARRIVED"));
        }
        if (_sim.LastBattle is { } battle)
        {
            _battleCard.Show(battle);
            _sim.LastBattle = null;
        }
        if (_sim.LastLoss is { } loss)
        {
            string where = loss.StationId is { } lsid && _sim.FindStation(lsid) is { } lst ? WorldDecor.StationName(lst) : "?";
            string head = loss.Rebuilt ? string.Format(Tr("TOAST_LOSS_REBUILT"), where, Tr(loss.LostNameKey), loss.Cost)
                : string.Format(Tr("TOAST_LOSS_BASIC"), where);
            Toast(head + (loss.CrewLost > 0 ? "  " + string.Format(Tr("TOAST_LOSS_CREW"), loss.CrewLost) : "")
                + (loss.CargoInWreck > 0.05f ? "  " + string.Format(Tr("TOAST_LOSS_CARGO"), loss.CargoInWreck) : "")
                + (loss.OfficersStranded > 0 ? "  " + string.Format(Tr("TOAST_LOSS_OFFICERS"), loss.OfficersStranded) : ""), true);
            _sim.LastLoss = null;
        }
        if (_sim.NewAchievements.TryDequeue(out var achId))
        {
            Toast("★ " + string.Format(Tr("TOAST_ACHIEVEMENT"), Tr("ACH_" + achId.ToUpperInvariant() + "_NAME")), true);
            AudioDirector.Ui("ui_confirm");
        }
        if (_sim.LastRescue is { } rsc)
        {
            Toast(string.Format(Tr("TOAST_RESCUED"), rsc.Names.Count > 0 ? string.Join(", ", rsc.Names) : "-", rsc.Crew)
                + (rsc.Thanks > 0 ? "  " + string.Format(Tr("TOAST_RESCUE_THANKS"), rsc.Thanks) : ""), true);
            AudioDirector.Ui("ui_confirm");
            _sim.LastRescue = null;
        }
        if (_sim.LastStationLevel is { } slv)
        {
            Toast(string.Format(Tr("TOAST_STATION_LEVEL"), string.Format(Tr(slv.StationKey), slv.StationArg ?? ""), slv.Level), true);
            AudioDirector.Ui("ui_confirm");
            _sim.LastStationLevel = null;
        }
        if (_sim.LastRushBonus > 0)
        {
            Toast(string.Format(Tr("TOAST_RUSH_BONUS"), _sim.LastRushBonus));
            _sim.LastRushBonus = 0;
        }
        if (_sim.LastSpy is { } spy)
        {
            string fac = Tr(_sim.Galaxy.Faction(spy.Target).NameKey);
            Toast(spy.Caught ? string.Format(Tr("TOAST_SPY_CAUGHT"), fac, Uzay.Sim.World.Espionage.CaughtLoss(spy.Kind))
                : spy.Kind == Uzay.Sim.World.SpyKind.Tech ? string.Format(Tr("TOAST_SPY_TECH"), fac, spy.Systems, spy.Good is { } tg ? Tr("TECH_" + tg.ToUpperInvariant()) : "-")
                : spy.Kind == Uzay.Sim.World.SpyKind.Info ? string.Format(Tr("TOAST_SPY_INFO"), fac, spy.Systems)
                : spy.StationKey is null ? string.Format(Tr("TOAST_SPY_NOTHING"), fac)
                : string.Format(Tr("TOAST_SPY_SABOTAGE"), string.Format(Tr(spy.StationKey), spy.StationArg ?? ""), Tr("GOOD_" + spy.Good!.ToUpperInvariant())), true);
            AudioDirector.Ui(spy.Caught ? "ui_error" : "ui_confirm");
            _sim.LastSpy = null;
        }
        if (_sim.LastRaid is { } rr)
        {
            string stn = string.Format(Tr(rr.StationKey), rr.StationArg ?? "");
            Toast(rr.Repelled
                ? (rr.ByPlayer ? string.Format(Tr("TOAST_RAID_REPELLED"), stn, rr.Reward) : string.Format(Tr("TOAST_RAID_HELD"), stn))
                : string.Format(Tr("TOAST_RAID_LOOTED"), stn, rr.StockLost), true);
            AudioDirector.Ui(rr.Repelled ? "ui_confirm" : "alert");
            _sim.LastRaid = null;
        }
        Round6Toasts();
        Round7Toasts();
        Round8Toasts();
        Round9Toasts();
        Round10Toasts();
        Round11Toasts();
        Round12Toasts();
        Round13Toasts();
        Round17Toasts();
        Round19Toasts();
        Round21Toasts();
        Round25Toasts();
        Round27Toasts();
        Round31Toasts();
        if (_sim.LastStory is { } story) // ana hedef (görev 77-79)
        {
            switch (story.Kind)
            {
                case "stage":
                    string sysName = Uzay.Sim.World.Story.TargetSystem(_sim)?.Name ?? "";
                    Toast(string.Format(Tr("TOAST_STORY_" + story.Stage), sysName), true);
                    AudioDirector.Ui("ui_confirm");
                    break;
                case "ending":
                    _pausedBeforeStory = _sim.Clock.Paused;
                    _sim.Clock.Paused = true;
                    _story.ShowEnding(_sim, story.Ending!);
                    break;
                case "hold_failed":
                    Toast(Tr("TOAST_STORY_HOLD_FAILED"), true);
                    AudioDirector.Ui("alert");
                    break;
                case "ash_hold":
                    Toast(Tr("TOAST_ASH_HOLD"), true);
                    AudioDirector.Ui("alert");
                    break;
                case "ash_raid":
                    Toast(string.Format(Tr("TOAST_ASH_RAID"), story.Count), true);
                    AudioDirector.Ui("alert");
                    break;
            }
            _sim.LastStory = null;
        }
        if (Uzay.Sim.World.Story.AtChoice(_sim))
        {
            if (!_storyDismissed && !_story.IsOpen && !_menu.IsOpen && !_trade.IsOpen && !_map.IsOpen)
            {
                _pausedBeforeStory = _sim.Clock.Paused;
                _sim.Clock.Paused = true;
                _story.OpenChoice(_sim);
            }
        }
        else if (_sim.PlayerShip is { } stp && stp.Velocity.Length() > 6f) _storyDismissed = false; // kapıdan uzaklaşıp dönünce yeniden sorar
        if (_sim.LastLore is { } lore)
        {
            string head = Tr("TOAST_LORE_" + lore.Kind.ToUpperInvariant());
            if (lore.Credits > 0) head += "  " + string.Format(Tr("TOAST_LORE_CREDITS"), lore.Credits);
            if (lore.Fragment > 0) head += "\n" + string.Format(Tr("TOAST_LORE_FRAGMENT"), lore.Fragment, Uzay.Sim.World.Lore.Fragments, Tr("LORE_" + lore.Fragment));
            if (lore.Fragment == Uzay.Sim.World.Lore.RevealAt) head += "\n" + Tr("TOAST_LORE_REVEAL");
            Toast(head, true);
            AudioDirector.Ui("ui_confirm");
            _sim.LastLore = null;
        }
        if (_sim.BeaconAmbush > 0)
        {
            Toast(string.Format(Tr("TOAST_BEACON_AMBUSH"), _sim.BeaconAmbush), true);
            AudioDirector.Ui("alert");
            _sim.BeaconAmbush = 0;
        }
        if (_sim.LastScanResult is { } sr)
        {
            Toast(string.Format(Tr("TOAST_SURVEY"), sr.System, sr.Revealed) + (sr.CacheFound ? "  " + Tr("TOAST_SURVEY_CACHE") : ""));
            AudioDirector.Ui("ui_confirm");
            _sim.LastScanResult = null;
        }
        if (_sim.NewEvent is { } newEv)
        {
            _eventCard.Show(newEv);
            var (evT, evX) = EventCard.Describe(newEv);
            var ept = TimeSpan.FromSeconds(Uzay.Sim.World.Career.Get(_sim, "play_time"));
            _log.Add(evT + ": " + evX, true, $"{(int)ept.TotalMinutes}:{ept.Seconds:00}");
            _sim.NewEvent = null;
        }
        if (_pickupTimer > 0 && (_pickupTimer -= delta) <= 0 && _pickupSum.Count > 0)
        {
            Toast(Tr("TOAST_PICKUP") + " " + string.Join(", ", _pickupSum.Select(kv => $"{kv.Value:0.#} {Tr("GOOD_" + kv.Key.ToUpperInvariant())}")));
            _pickupSum.Clear();
        }

        if (FilmCamera(delta)) { }
        else if (_photo) _camera.Hold(_photoPos, delta);
        else if (_playerView is not null)
        {
            // tuşla zum (PageUp/PageDown): tekerlekle aynı hız duygusu, basılı tutunca sürekli (saniyede ~7 çentik)
            if (!(_trade.IsOpen || _menu.IsOpen || _map.IsOpen || _codex.IsOpen || _jump.Running || _title.IsOpen))
            {
                float zk = (Input.IsKeyPressed(Key.Pagedown) ? 1f : 0f) - (Input.IsKeyPressed(Key.Pageup) ? 1f : 0f);
                if (zk != 0f) _camera.Nudge(zk * 7f * (float)delta);
            }
            Round7Camera(); _camera.Follow(CamTarget(delta) + PlanetCloseup(delta), delta);
            if (_demoCam is { } dcam) _camera.Set(dcam, _demoCamZoom);
        }
        _background.CameraPosition = _camera.GetScreenCenterPosition();
        _background.CameraZoom = _camera.Zoom.X;

        UpdateHud(docked);
    }

    private void TogglePhoto()
    {
        _photo = !_photo;
        if (_photo)
        {
            _photoPausedBefore = _sim.Clock.Paused;
            _sim.Clock.Paused = true;
            if (Player is { } p) p.Control = default;
            _photoPos = _camera.Position;
            _photoHint.Text = string.Format(Tr("PHOTO_HINT"), Keybinds.Label("photo"));
        }
        else _sim.Clock.Paused = _photoPausedBefore;
        _photoLayer.Visible = _photo;
    }

    /// <summary>Fotoğraf modunda WASD (atanan tuşlar) ile kaydır; hız yakınlığa göre.</summary>
    private void PhotoPan(double delta)
    {
        var dir = new Vector2((Keybinds.Held("strafe_right") ? 1 : 0) - (Keybinds.Held("strafe_left") ? 1 : 0),
                              (Keybinds.Held("reverse") ? 1 : 0) - (Keybinds.Held("thrust") ? 1 : 0));
        _photoPos += dir * (float)(700 * delta / _camera.Zoom.X);
    }

    /// <summary>İpucu satırı görünmeden bir kare çiz, sonra user://screenshots altına PNG yaz.</summary>
    private async System.Threading.Tasks.Task TakePhoto()
    {
        _photoLayer.Visible = false;
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        await ToSignal(RenderingServer.Singleton, RenderingServer.SignalName.FramePostDraw);
        var img = GetViewport().GetTexture().GetImage();
        DirAccess.MakeDirRecursiveAbsolute("user://screenshots");
        string path = $"user://screenshots/uzay-{System.DateTime.Now:yyyyMMdd-HHmmss}.png";
        var err = img.SavePng(path);
        _photoLayer.Visible = _photo;
        _photoHint.Text = string.Format(Tr("PHOTO_HINT"), Keybinds.Label("photo")) + "\n" +
            (err == Error.Ok ? string.Format(Tr("PHOTO_SAVED"), ProjectSettings.GlobalizePath(path)) : Tr("PHOTO_FAILED"));
        AudioDirector.Ui("ui_confirm");
    }

    private void ReadInput()
    {
        if (Player is not { } player || _playerView is null) return;
        // Varsayım: tuşlar sabit; tam yeniden atama (karar 383) ayarlar menüsüyle gelecek.
        float thrust = (Keybinds.Held("thrust") ? 1 : 0) - (Keybinds.Held("reverse") ? 1 : 0);
        float strafe = (Keybinds.Held("strafe_right") ? 1 : 0) - (Keybinds.Held("strafe_left") ? 1 : 0);
        var mouse = GetGlobalMousePosition();
        var toMouse = mouse - _playerView.Position;

        player.Control.Thrust = thrust;
        player.Control.Strafe = strafe;
        player.Control.TargetAngle = toMouse.LengthSquared() > 16f * 16f ? toMouse.Angle() : null;
        player.Control.Fire = Input.IsMouseButtonPressed(MouseButton.Left) && GetViewport().GuiGetHoveredControl() is not BaseButton && _boxScreen is null && !Input.IsKeyPressed(Key.Alt);
        player.Control.AimPoint = Units.ToWorld(mouse);
        // Varsayım: madencilik F basılı tutulurken (en yakın taşa kendiliğinden kilitlenir)
        player.Control.Mine = Keybinds.Held("mine");
        player.Control.Scan = Keybinds.Held("scan") || _heldAction == "scan";
    }

    // ------------------------------------------------------------------ istasyon / atölye

    private void ToggleTrade()
    {
        if (_trade.IsOpen) { _trade.Close(); return; }
        if (Player is not { } p || _sim.DockedStation(p) is not { } st) return;
        _pausedBeforePanel = _sim.Clock.Paused;
        _sim.Clock.Paused = true;
        p.Control = default;
        _trade.Open(_sim, _data.Catalog, st);
    }

    private void OpenWorkshop()
    {
        if (Player is not { } p) return;
        if (!Session.Sandbox && !_testFight && _sim.DockedStation(p) is null) return; // kariyerde yalnız istasyonda
        Session.EditBlueprint = p.Design.Blueprint;
        AutoSave();
        _leaving = true;
        GetTree().ChangeSceneToFile("res://scenes/Editor.tscn");
    }

    // ------------------------------------------------------------------ kapılar ve harita (MVP-1)

    private string GateName(Gate gate)
    {
        var d = _sim.Galaxy[gate.ToSystem];
        return d.Visited ? d.Name : "?";
    }

    private Color StarColor()
    {
        var st = _sim.Galaxy.Def.StarTypes.FirstOrDefault(t => t.Id == _sim.CurrentSystem.StarType);
        return Color.FromString(st?.Color ?? "#ffd76a", new Color(1f, 0.92f, 0.8f));
    }

    private void StartJump(Gate gate)
    {
        var dest = _sim.Galaxy[gate.ToSystem];
        if (Uzay.Sim.World.GateClosure.Blocks(_sim, gate))
        {
            Toast(string.Format(Tr("TOAST_GATE_CLOSED"), _sim.ClosedGates.GetValueOrDefault(gate.Id) / 60f, Uzay.Sim.World.GateClosure.PassRep), true);
            AudioDirector.Ui("ui_error");
            return;
        }
        BeginJumpFx(gate);
        StartSequence(dest.Visited ? dest.Name : Tr("MAP_UNKNOWN"), () => _sim.Jump(gate));
    }

    /// <summary>Atlama sekansını oynatır; dünya ekran kapalıyken değişir, sonunda otomatik kayıt.</summary>
    private void StartSequence(string title, System.Func<bool> switchWorld)
    {
        AudioDirector.Ui("jump");
        bool wasPaused = _sim.Clock.Paused;
        _sim.Clock.Paused = true;
        if (Player is { } p) p.Control = default;
        _jump.Play(title, () =>
        {
            switchWorld();
            ResetViews();
        }, () =>
        {
            _sim.Clock.Paused = wasPaused;
            AutoSave();
            var sys = _sim.CurrentSystem;
            Toast(string.Format(Tr("TOAST_ARRIVED"), sys.Name, Tr(_sim.Galaxy.Faction(sys.Owner).NameKey)) +
                  (_sim.Contracts.Any(c => c.ToSystem == sys.Id && !c.IsBounty) ? "\n" + Tr("TOAST_CONTRACT_TARGET") : "") +
                  (_sim.Contracts.Any(c => c.ToSystem == sys.Id && c.IsBounty && !c.BountyDone) ? "\n" + Tr("TOAST_BOUNTY_TARGET") : ""));
        });
    }

    private void OpenCodex()
    {
        _pausedBeforeCodex = _sim.Clock.Paused;
        _sim.Clock.Paused = true;
        if (Player is { } p) p.Control = default;
        _codex.Open(_sim, _data.Catalog);
    }

    private void OpenMap()
    {
        _pausedBeforeMap = _sim.Clock.Paused;
        _sim.Clock.Paused = true;
        if (Player is { } p) p.Control = default;
        _map.Open(_sim);
    }

    // ------------------------------------------------------------------ otomatik deneme

    private void Autopilot(double delta)
    {
        _autoTime += delta;
        if (_autoStage == 99) return;
        if (OS.GetCmdlineUserArgs().Contains("--autolog") && (int)(_autoTime * 2) != (int)((_autoTime - delta) * 2) && Player is { } lp)
            GD.Print($"[auto] t={_autoTime:0.0} st={_autoStage} pos={lp.Position} v={lp.Velocity.Length():0.0} cargo={lp.CargoUsed:0.0} dock={_sim.DockedStation(lp)?.Id} ships={_sim.Ships.Count}");
        _sim.PiratesEnabled = _autoStage >= 4; // önce kaz-sat döngüsü görünsün
        if (_trade.IsOpen) { AutopilotPanel(); return; }
        if (Player is not { } p) return;

        void FlyTo(NVec target, float stopDist)
        {
            // istenen hız: hedefe doğru, mesafeyle orantılı; burun hız hatasına döner, hizalıysa itilir
            var to = target - p.Position;
            float d = to.Length();
            float want = Math.Clamp((d - stopDist) * 0.5f, 0f, 25f);
            var desired = d > 0.01f ? to / d * want : NVec.Zero;
            var err = desired - p.Velocity;
            p.Control.Strafe = 0;
            if (err.Length() < 0.8f) { p.Control.Thrust = 0; return; }
            float ang = MathF.Atan2(err.Y, err.X);
            p.Control.TargetAngle = ang;
            float cos = MathF.Cos(Angles.Delta(p.Angle, ang));
            p.Control.Thrust = cos > 0.9f ? Math.Clamp(err.Length() / 5f, 0.2f, 1f) : 0f;
        }

        if (_galaxyCheck) { GalaxyAutopilot(p, FlyTo); return; }

        var target = p.CurrentTargetId is int id ? _sim.FindShip(id) : null;
        p.Control.Fire = target is not null;
        p.Control.Mine = false;
        double inStage = _autoTime - _autoStageStart;
        void Next(int stage) { _autoStage = stage; _autoStageStart = _autoTime; }

        // korsan saldırırsa her aşamada önce dövüş
        if (target is not null && _autoStage != 1)
        {
            p.Control.TargetAngle = CombatModel.LeadAngle(p.Position, p.Velocity, target, p.MainProjectileSpeed);
            p.Control.Thrust = 0.2f;
            p.Control.Strafe = 0.4f;
            return;
        }

        switch (_autoStage)
        {
            case 0: // en yakın dolu taşa git
            {
                var rock = _sim.Asteroids.Where(a => a.Amount > 0)
                    .OrderBy(a => NVec.DistanceSquared(a.Position, p.Position)).FirstOrDefault();
                if (rock is null) return;
                FlyTo(rock.Position, rock.Radius + 5f);
                if (NVec.Distance(rock.Position, p.Position) < rock.Radius + 8f) Next(1);
                break;
            }
            case 1: // kaz
                p.Control.Thrust = p.Velocity.Length() > 1f ? -0.5f : 0;
                p.Control.Mine = true;
                if (p.CargoFree < 0.5f || (p.MiningTargetId is null && inStage > 1)) Next(2);
                break;
            case 2: // istasyona dön, kenetlen, paneli aç
            {
                // ambardaki en çok malı alan en yakın istasyon
                var main = p.Cargo.OrderByDescending(kv => kv.Value).Select(kv => kv.Key).FirstOrDefault();
                var st = _sim.Stations.Where(x => main is null || x.Entry(main) is not null)
                    .OrderBy(x => NVec.DistanceSquared(x.Position, p.Position)).FirstOrDefault()
                    ?? _sim.NearestStation(p.Position)!;
                FlyTo(st.Position, 2f);
                if (_sim.DockedStation(p) == st) { Next(3); ToggleTrade(); }
                break;
            }
            case 4: // satıştan sonra korsan çağır, dövüş (yukarıda)
                if (inStage > 0.5 && _sim.PiratesKilled == 0 && _sim.Ships.All(s => s.Ai != AiKind.Pirate))
                    SpawnPirate();
                p.Control.Thrust = 0;
                break;
        }
    }

    /// <summary>Otomatik denemede panel açıkken: 1 sn sonra hepsini sat, 2,5 sn sonra kapat.</summary>
    private void AutopilotPanel()
    {
        double inStage = _autoTime - _autoStageStart;
        if (OS.GetCmdlineUserArgs().Any(a => a.StartsWith("--ui-demo="))) return; // arayüz denetimi: panel açık kalsın
        if (inStage > 1.0 && _autoStage == 3) { _trade.SellAll(); _autoStage = 31; }
        if (inStage > 2.5 && OS.GetCmdlineUserArgs().Contains("--workshop-check")) { _trade.Close(); OpenWorkshop(); return; }
        if (inStage > 2.5 && OS.GetCmdlineUserArgs().Contains("--save-check"))
        {
            // kaydet → yükle → karşılaştır, sonra menüyü açık bırak (görsel kontrol)
            _trade.Close();
            float credits = _sim.Credits;
            var pos = Player?.Position;
            bool ok = SaveService.Write(_sim, SaveService.Manual);
            bool loaded = LoadLatest();
            GD.Print($"[save-check] yazıldı={ok} yüklendi={loaded} kredi {credits:0} -> {_sim.Credits:0} konum {pos} -> {Player?.Position}");
            _autoStage = 99;
            OpenMenu();
            return;
        }
        if (inStage > 2.5) { _trade.Close(); _autoStage = 4; _autoStageStart = _autoTime; }
    }

    private bool _galaxyCheck;
    private int _nestsSeen;
    private int _galaxyJumps;
    private int _galaxyHome = -1;

    /// <summary>"--galaxy-check": iki kapıdan atla, haritayı aç, hızlı atlamayla eve dön, ekonomi katmanını göster.</summary>
    private void GalaxyAutopilot(Ship p, System.Action<NVec, float> flyTo)
    {
        _sim.PiratesEnabled = false;
        if (_galaxyHome < 0) _galaxyHome = _sim.CurrentSystem.Id;
        if (_jump.Running) return;
        double inStage = _autoTime - _autoStageStart;
        void Next(int st) { _autoStage = st; _autoStageStart = _autoTime; }
        p.Control.Fire = false;
        p.Control.Mine = false;
        switch (_autoStage)
        {
            case 0: // keşfedilmemiş yere giden kapıya uç ve atla
            {
                var gate = _sim.CurrentSystem.Gates.FirstOrDefault(g => !_sim.Galaxy[g.ToSystem].Visited) ?? _sim.CurrentSystem.Gates[0];
                flyTo(gate.Position, 0f);
                if (_sim.PlayerGate() is { } usable) { StartJump(usable); _galaxyJumps++; Next(1); }
                break;
            }
            case 1:
                p.Control = default;
                if (inStage > 1.5) Next(_galaxyJumps < 2 ? 0 : 2);
                break;
            case 2: // en yakın kapıda dur, haritayı aç
            {
                var gate = _sim.CurrentSystem.Gates.OrderBy(g => NVec.Distance(g.Position, p.Position)).First();
                flyTo(gate.Position, 0f);
                if (_sim.PlayerGate() is not null) { p.Control = default; OpenMap(); Next(3); }
                break;
            }
            case 3:
                if (inStage > 2.0) { _map.SelectAndTravel(_galaxyHome); Next(4); }
                break;
            case 4:
                if (inStage > 1.5 && !_map.IsOpen) { OpenMap(); _map.ShowEconomy(); Next(5); }
                break;
        }
    }

    /// <summary>Etkisiz korsanı ele geçir (karar 408/409): filoya kat ya da hurdaya sök.</summary>
    private void TryPrize(bool keep)
    {
        if (Player is not { } p || Uzay.Sim.World.Prize.Nearby(_sim, p) is not { } prize) return;
        float value = Uzay.Sim.World.Prize.ScrapValue(prize);
        var r = keep ? Uzay.Sim.World.Prize.TakeIntoFleet(_sim, p, prize, p.Style) : Uzay.Sim.World.Prize.Scrap(_sim, p, prize);
        if (r == Uzay.Sim.World.TradeResult.Ok)
        {
            Toast(keep ? Tr("TOAST_PRIZE_FLEET") : string.Format(Tr("TOAST_PRIZE_SCRAP"), value + _sim.Economy.PirateBounty));
            AudioDirector.Ui("ui_confirm");
        }
        else
        {
            Toast(Tr("TRADE_ERR_" + r.ToString().ToUpperInvariant()));
            AudioDirector.Ui("ui_error");
        }
    }

    private void SpawnPirate()
    {
        if (_sim.PirateDesign is null || Player is not { } p) return;
        float ang = (float)GD.RandRange(0, Mathf.Tau);
        var pos = p.Position + new NVec(Mathf.Cos(ang), Mathf.Sin(ang)) * 55f;
        var pirate = _sim.Spawn(_sim.PirateDesign, pos, ang + Mathf.Pi, PirateFaction, AiKind.Pirate);
        pirate.Style = "korsan";
        SyncViews();
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (HandleBoxSelect(e)) return;
        if (!(_trade.IsOpen || _menu.IsOpen || _map.IsOpen || _codex.IsOpen || _jump.Running || _title.IsOpen) && HandleRound11Mouse(e)) return;
        if (e is InputEventMouseButton { Pressed: true } mb)
        {
            if (_trade.IsOpen || _menu.IsOpen || _map.IsOpen || _codex.IsOpen || _jump.Running) return;
            // 14.12 yumuşak zum: çentik başına sabit çarpan (hızlı çevirince factor büyür), imleç altına
            if (mb.ButtonIndex == MouseButton.WheelUp) _camera.Nudge(-Mathf.Max(1f, mb.Factor), mb.Position);
            else if (mb.ButtonIndex == MouseButton.WheelDown) _camera.Nudge(Mathf.Max(1f, mb.Factor), mb.Position);
            else if (mb.ButtonIndex == MouseButton.Right) { if (mb.ShiftPressed && QueueWaypointUnderMouse()) { } else if (!GroupOrderUnderMouse()) SelectTargetUnderMouse(); }
            return;
        }

        if (e is not InputEventKey { Pressed: true, Echo: false } key) return;

        if (_jump.Running)
        {
            if (key.Keycode == Key.Escape || Keybinds.Is(key, "pause") || Keybinds.Is(key, "jump")) _jump.Skip();
            return;
        }
        if (_title.IsOpen) return; // ana menü: yalnız düğmeler
        if (_photo)
        {
            if (key.Keycode == Key.Escape || Keybinds.Is(key, "photo")) TogglePhoto();
            else if (key.Keycode is Key.Enter or Key.KpEnter || Keybinds.Is(key, "pause")) _ = TakePhoto();
            return;
        }
        if (_menu.IsOpen)
        {
            if (key.Keycode == Key.Escape) CloseMenu();
            return;
        }
        if (_codex.IsOpen)
        {
            if (key.Keycode == Key.Escape || Keybinds.Is(key, "codex")) _codex.Close();
            return;
        }
        if (_map.IsOpen)
        {
            if (key.Keycode == Key.Escape || Keybinds.Is(key, "map")) _map.Close();
            return;
        }
        if (_log.IsOpen && (key.Keycode == Key.Escape || Keybinds.Is(key, "notifications")))
        {
            _log.Close();
            return;
        }
        if (HandleRound25Key(key)) return;
        if (HandleRound27Key(key)) return;
        if (HandleRound31Key(key)) return;
        if (_captain.IsOpen && (key.Keycode == Key.Escape || Keybinds.Is(key, "captain"))) { _captain.Close(); return; }
        if (_research.IsOpen && (key.Keycode == Key.Escape || Keybinds.Is(key, "research"))) { _research.Close(); return; }
        if (_help.Visible && (key.Keycode == Key.Escape || Keybinds.Is(key, "help"))) { _help.Visible = false; return; }
        if (key.Keycode == Key.Escape && !_trade.IsOpen)
        {
            OpenMenu();
            return;
        }
        if (_trade.IsOpen)
        {
            if (key.Keycode == Key.Escape || Keybinds.Is(key, "trade")) _trade.Close();
            else if (Keybinds.Is(key, "workshop")) OpenWorkshop();
            return;
        }

        if (HandleRound13Key(key)) return;
        if (HandleRound19Key(key)) return;
        if (HandleRound11Key(key)) return;
        if (HandleRound9Key(key)) return;
        if (HandleRound8Key(key)) return;
        if (HandleRound7Key(key)) return;
        if (HandleRound6Key(key)) return;
        if (Keybinds.Is(key, "photo")) TogglePhoto();
        else if (Keybinds.Is(key, "notifications")) _log.Toggle();
        else if (Keybinds.Is(key, "pause")) _sim.Clock.Paused = !_sim.Clock.Paused;
        else if (Keybinds.Is(key, "map")) OpenMap();
        else if (Keybinds.Is(key, "codex")) OpenCodex();
        else if (Keybinds.Is(key, "fleet")) _fleet.Toggle(_sim);
        else if (Keybinds.Is(key, "fleet_retreat") && Uzay.Sim.World.Fleet.Count(_sim) > 0) { Uzay.Sim.World.Fleet.RetreatAll(_sim); Toast(Tr("TOAST_FLEET_RETREAT")); }
        else if (Keybinds.Is(key, "fleet_recall") && Uzay.Sim.World.Fleet.Count(_sim) > 0) { Uzay.Sim.World.Fleet.Recall(_sim); Toast(Tr("TOAST_FLEET_RECALL")); }
        else if (Keybinds.Is(key, "capture") || Keybinds.Is(key, "scrap")) TryPrize(Keybinds.Is(key, "capture"));
        else if (Keybinds.Is(key, "jump")) { if (_sim.PlayerGate() is { } gate) StartJump(gate); }
        else if (Keybinds.Is(key, "trade")) ToggleTrade();
        else if (Keybinds.Is(key, "call_pirate")) SpawnPirate();
        else if (Keybinds.Is(key, "workshop")) OpenWorkshop();
        else if (Keybinds.Is(key, "sandbox")) Session.Sandbox = !Session.Sandbox;
        else if (Keybinds.Is(key, "debug_lines")) ShipView.ShowDebug = !ShipView.ShowDebug;
        else if (Keybinds.Is(key, "language"))
        {
            Settings.Locale = TranslationServer.GetLocale().StartsWith("tr") ? "en" : "tr";
            Settings.Apply(GetTree());
            Settings.Save();
        }
        else
        {
            for (int i = 0; i < 4; i++)
                if (Keybinds.Is(key, "speed" + (i + 1))) _sim.Clock.Speed = SimClock.AllowedSpeeds[i];
        }
    }

    /// <summary>Sağ tık: fare altındaki düşmanı hedef seç; boşa tıklarsa otomatik hedefe dön (karar 347).</summary>
    private void SelectTargetUnderMouse()
    {
        if (Player is not { } player) return;
        var mouse = Units.ToWorld(GetGlobalMousePosition());
        var hit = _sim.Ships
            .Where(s => s.Faction != player.Faction)
            .Select(s => (s, d: NVec.Distance(s.Position, mouse)))
            .Where(t => t.d <= t.s.Design.Radius + 2f)
            .OrderBy(t => t.d)
            .Select(t => t.s)
            .FirstOrDefault();
        player.Control.TargetId = hit?.Id;
    }

    private void UpdateHud(Station? docked)
    {
        var c = _sim.Clock;
        _info.Text = InfoText(
            $"{Tr("GAME_TITLE")}  v{Version} {Tr("CHANNEL_" + (Session.Data?.Changelog.Channel ?? "test").ToUpperInvariant())}" + (_sim.DemoMode ? $"   [{Tr("HUD_DEMO")}]" : "") + (Session.Sandbox ? $"   [{Tr("HUD_SANDBOX")}]" : "") + "\n" +
            $"{Tr("HUD_SYSTEM")}: {_sim.CurrentSystem.Name}  ({Tr(_sim.Galaxy.Faction(_sim.CurrentSystem.Owner).NameKey)}, {Tr("MAP_DANGER")}: {Tr("MAP_DANGER_" + _sim.CurrentSystem.Danger)})\n" +
            $"{Tr("HUD_SPEED")}: {c.Speed}x" + (c.Paused ? $"   [{Tr("HUD_PAUSED")}]" : "") + $"   {Tr("HUD_ZOOM")}: {Tr(CameraRig.ZoomKeys[_camera.ZoomIndex])}   {Keybinds.Label("help")}: {Tr("ACT_HELP")}");

        if (Player is not { } player)
        {
            _stats.Text = $"{Tr("HUD_CREDITS")}: {_sim.Credits:0} ¢\n\n" +
                          string.Format(Tr("HUD_RESPAWN"), Mathf.Max(_sim.RespawnIn, 0).ToString("0.0"));
            _prompt.Text = Tr("HUD_SHIP_LOST");
            return;
        }

        // korsan yuvası yok edildi mi (karar: yuva ödülü)
        if (_sim.NestsDestroyed > _nestsSeen) Toast(string.Format(Tr("TOAST_NEST_DESTROYED"), _data.Economy.NestBounty));
        _nestsSeen = _sim.NestsDestroyed;
        var nest = _sim.Nest;
        bool nearNest = nest is not null && NVec.Distance(nest.Position, player.Position) < _data.Economy.NestRange;

        var gate = _sim.PlayerGate();
        var nearGate = _sim.CurrentSystem.Gates.FirstOrDefault(g => NVec.Distance(g.Position, player.Position) < _sim.Galaxy.Def.GateRadius * 2.5f);
        _prompt.Text = _trade.IsOpen || _jump.Running ? ""
            : gate is not null ? string.Format(Tr("HUD_GATE_PROMPT"), GateName(gate))
            : nearGate is not null ? Tr("HUD_GATE_SLOW")
            : docked is not null ? string.Format(Tr("HUD_DOCK_PROMPT"), WorldDecor.StationName(docked))
            : player.Control.Mine && player.MiningTargetId is not null && player.CargoFree <= 0.001f ? Tr("HUD_CARGO_FULL")
            : player.Control.Mine && player.MiningTargetId is null ? Tr("HUD_NO_ROCK")
            : nearNest ? Tr("HUD_NEST_NEAR")
            : "";

        var s = player.CurrentStats;
        var warn = new Color(1f, 0.55f, 0.4f);
        _bar.Set("credits", $"{_sim.Credits:0}");
        _bar.Set("cargo", $"{player.CargoUsed:0.#}/{player.CargoCapacity:0}", player.CargoFree <= 0.001f ? warn : null);
        _bar.Set("hull", $"{player.HullHp:0}/{player.HullMax:0}", player.HullHp < player.HullMax * 0.35f ? warn : null);
        _bar.Set("shield", $"{player.Shield:0}/{player.ShieldMax:0}");
        _bar.Set("power", $"{s.PowerOutput:0.#}/{s.PowerDraw:0.#}", s.PowerDraw > s.PowerOutput ? warn : null);
        int danger = _sim.CurrentSystem.Danger;
        _bar.Set("danger", Tr("MAP_DANGER_" + danger), danger >= 2 ? warn : danger == 1 ? new Color(1f, 0.85f, 0.5f) : null);
        _bar.Set("date", string.Format(Tr("CAL_SHORT"), Calendar.DayOfYear(_sim.Day), Calendar.Year(_sim.Day))); // takvim (görev 66)
        int lost = player.PartHp.Count(hp => hp <= 0);
        var target = player.CurrentTargetId is int tid ? _sim.FindShip(tid) : null;
        Crew.Assign(_sim); // duraklatılmışken de güncel kadro
        string cargo = string.Join("\n", player.Cargo.Where(kv => kv.Value > 0.05f)
            .Select(kv => $"  {Tr("GOOD_" + kv.Key.ToUpperInvariant())}: {kv.Value:0.#}"));
        _stats.Text =
            $"{Tr("HUD_SHIP")}: {Tr(player.Design.Blueprint.NameKey)}\n" +
            (cargo.Length > 0 ? cargo + "\n" : "") +
            (lost > 0 ? $"{Tr("HUD_PARTS_LOST")}: {lost}\n" : "") +
            (player.AmmoMax > 0 ? $"{Tr("HUD_AMMO")}: {player.Ammo}/{player.AmmoMax}{(player.Ammo == 0 ? "  " + Tr("HUD_AMMO_EMPTY") : "")}\n" : "") +
            Round6Hud(player) + Round7Hud(player) + Round8Hud(player) + Round9Hud(player) + Round10Hud(player) + Round11Hud(player) + Round12Hud(player) + Round13Hud(player) + Round17Hud(player) + Round19Hud(player) + Round21Hud(player) + Round25Hud(player) + Round27Hud(player) + Round31Hud(player) +
            $"{Tr("HUD_CREW")}: {Math.Max(0, player.Crew)}/{Crew.Needed(player)}  {Tr("HUD_MORALE")}: {_sim.Morale:0}{(_sim.WagesOwed > 0 ? "  " + Tr("HUD_WAGES_OWED") : "")}\n" +
            (Reputation.RepublicOf(_sim, _sim.CurrentSystem) is { } hr && Law.WantedOf(_sim, hr) > 0 ? $"{Tr("HUD_WANTED")}: {Law.WantedOf(_sim, hr):0}{(Law.Refused(_sim) ? "  " + Tr("HUD_REFUSED") : "")}\n" : "") +
            (Law.ContrabandAmount(_sim, player) > 0 && Reputation.RepublicOf(_sim, _sim.CurrentSystem) is not null ? Tr("HUD_CONTRABAND_RISK") + "\n" : "") +
            (Uzay.Sim.World.Prize.Nearby(_sim, player) is { } prz
                ? string.Format(Tr("HUD_PRIZE"), Keybinds.Label("capture"), Keybinds.Label("scrap"), Uzay.Sim.World.Prize.ScrapValue(prz), prz.DisabledTimer) + "\n" : "") +
            (_sim.ScanProgress > 0
                ? string.Format(Tr("HUD_SCANNING"), _sim.ScanProgress / Uzay.Sim.World.Scanning.TimeFor(player) * 100) + "\n"
                : !_sim.CurrentSystem.Scanned ? string.Format(Tr("HUD_SCAN_HINT"), Keybinds.Label("scan")) + "\n" : "") +
            (_sim.SurveyData > 0 ? string.Format(Tr("HUD_SURVEY_DATA"), _sim.SurveyData) + "\n" : "") +
            (Uzay.Sim.World.Nebulae.KindAt(_sim.CurrentSystem, player.Position) is { } nbk ? Tr(nbk == "ion" ? "HUD_NEBULA_ION" : "HUD_NEBULA_DUST") + "\n" : "") +
            (Uzay.Sim.World.Lore.Near(_sim) is { } lsite
                ? (_sim.LoreProgress > 0 ? string.Format(Tr("HUD_LORE_READING"), _sim.LoreProgress * 100) : Tr("HUD_LORE_NEAR_" + lsite.Kind.ToUpperInvariant())) + "\n" : "") +
            (_sim.GateHold is { } gh ? string.Format(Tr("HUD_GATE_HOLD"), gh, Uzay.Sim.World.Story.HoldRange) + "\n" : "") +
            (_sim.StoryStage == Uzay.Sim.World.Story.StageTrace && _sim.TraceProgress > 0 ? string.Format(Tr("HUD_LORE_READING"), _sim.TraceProgress * 100) + "\n" : "") +
            (Uzay.Sim.World.Story.AtChoice(_sim) && _storyDismissed ? Tr("HUD_STORY_CHOICE") + "\n" : "") +
            (_sim.Raid is { } raid ? string.Format(Tr("HUD_RAID"), Uzay.Sim.World.Defense.RaidersAlive(_sim), raid.Timer) + "\n" : "") +
            (Uzay.Sim.World.Hazards.KindAt(_sim.CurrentSystem, player.Position) is { } hzk ? Tr(hzk == "radiation" ? "HUD_HAZARD_RADIATION" : "HUD_HAZARD_STORM") + "\n" : "") +
            (_sim.CurrentSystem.Mega is "broken_ring" or "sun_cage" ? Tr("HUD_MEGA_" + _sim.CurrentSystem.Mega.ToUpperInvariant()) + "\n" : "") +
            (_sim.Beacons.Count > 0 ? string.Format(Tr("HUD_RESCUE"), string.Join(", ", _sim.Beacons.Select(b => _sim.Galaxy[b.System].Name).Distinct())) + "\n" : "") +
            (_sim.RouteTarget is { } rtt && Uzay.Sim.World.Route.NextGate(_sim) is { } rng
                ? string.Format(Tr("HUD_ROUTE"), _sim.Galaxy[rtt].Visited ? _sim.Galaxy[rtt].Name : "?", Uzay.Sim.World.Route.HopsLeft(_sim), GateName(rng)) + "\n" : "") +
            $"{Tr("HUD_VELOCITY")}: {player.Velocity.Length():0.0} / {MathF.Min(player.Performance.TopSpeed, _sim.Flight.MaxSpeed * player.SpeedFactor):0.0}\n" +
            $"{Tr("STAT_POWER")}: {s.PowerOutput:0.#} / {s.PowerDraw:0.#}\n" +
            $"{Tr("HUD_PIRATES_KILLED")}: {_sim.PiratesKilled}" +
            (target is not null
                ? $"\n\n{Tr("HUD_TARGET")}{(player.Control.TargetId is null ? " (" + Tr("HUD_AUTO") + ")" : "")}\n" +
                  $"{Tr("HUD_SHIELD")}: {target.Shield:0}/{target.ShieldMax:0}   {Tr("HUD_HULL")}: {target.HullHp:0}/{target.HullMax:0}\n" +
                  $"{NVec.Distance(target.Position, player.Position):0} m"
                : "");
        // 14.12 uçuş ekranı yoğunluğu: Ayrıntılı = her şey, Normal = özet, Sade = yalnız eylem isteyen satırlar
        string full = _stats.Text;
        string shown = Settings.HudDensity == 2 ? full : CompactStats(full);
        if (Sade && !_statsDetail) shown = SadeStats(shown);
        if (Settings.HudDensity == 2 && _statsToggle is not null) _statsToggle.Visible = false;
        _stats.Text = shown;
        _stats.SelfModulate = new Color(1, 1, 1, shown.Length > 0 ? 1 : 0); // boş kutu çizilmesin (ayrıntı düğmesi kalır)
    }

    // sanat turu v0.44 (3. bölüm): sağ bilgi kutusu varsayılan olarak yalnız o an önemli satırları gösterir;
    // hep aynı kalan durum satırları (hız, enerji, kaptan seviyesi, keşif yüzdesi...) "ayrıntı" düğmesiyle açılır.
    private static readonly string[] QuietKeys = { "HUD_POWER", "HUD_CAPTAIN", "HUD_OVERDRIVE_READY", "HUD_DISCOVERED", "HUD_ERA", "HUD_CREW_WORK", "HUD_CREW",
        "HUD_VELOCITY", "STAT_POWER", "HUD_PIRATES_KILLED", "HUD_NETWORK", "HUD_DOCTRINE", "HUD_STANCES", "HUD_FIRE_MODE", "HUD_OUTPOSTS", "HUD_SCAN_HINT", "HUD_MISSILE_SAVER" };
    private string[]? _quietPrefixes;
    private bool _statsDetail;
    private Button? _statsToggle;

    private string CompactStats(string text)
    {
        if (_statsToggle is null)
        {
            _statsToggle = new Button { Flat = true, FocusMode = Control.FocusModeEnum.None, AnchorLeft = 1, AnchorRight = 1, OffsetLeft = -330, OffsetRight = -12, OffsetTop = 30, OffsetBottom = 50, Alignment = HorizontalAlignment.Right };
            _statsToggle.AddThemeFontSizeOverride("font_size", 12);
            _statsToggle.AddThemeColorOverride("font_color", new Color(0.9f, 0.75f, 0.45f, 0.85f));
            _statsToggle.Pressed += () => _statsDetail = !_statsDetail;
            _stats.GetParent().AddChild(_statsToggle);
        }
        _statsToggle.Visible = _stats.Visible && !_photo;
        _statsToggle.Text = Tr(_statsDetail ? "HUD_DETAIL_LESS" : "HUD_DETAIL_MORE");
        if (_statsDetail) return text;
        _quietPrefixes ??= QuietKeys.Select(k => { var t = Tr(k).TrimStart(); int cut = t.IndexOfAny(new[] { '{', ':' }); return (cut >= 3 ? t[..cut] : t).TrimEnd(); }).Where(t => t.Length >= 3).Distinct().ToArray();
        var keep = new System.Collections.Generic.List<string>();
        foreach (var line in text.Split('\n'))
        {
            var l = line.TrimStart();
            if (l.Length > 0 && _quietPrefixes.Any(q => l.StartsWith(q, StringComparison.Ordinal))) continue;
            keep.Add(line);
        }
        return string.Join("\n", keep).TrimEnd();
    }
}
