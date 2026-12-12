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
    private static readonly Key[] SpeedKeys = { Key.Key1, Key.Key2, Key.Key3, Key.Key4 };

    private GameData _data = null!;
    private Simulation _sim = null!;
    private readonly Dictionary<int, ShipView> _views = new();
    private ShipView? _playerView;

    private CameraRig _camera = null!;
    private Background _background = null!;
    private WorldDecor _decor = null!;
    private CombatFx _fx = null!;
    private Label _info = null!;
    private Label _stats = null!;
    private Label _prompt = null!;
    private Node2D _shipLayer = null!;
    private TradePanel _trade = null!;
    private PauseMenu _menu = null!;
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
    private double _autoTime;
    private int _autoStage;
    private double _autoStageStart;

    public override void _Ready()
    {
        _camera = GetNode<CameraRig>("Camera");
        _background = GetNode<Background>("BackgroundLayer/Background");
        _decor = GetNode<WorldDecor>("WorldDecor");
        _fx = GetNode<CombatFx>("CombatFx");
        _info = GetNode<Label>("Hud/Info");
        _stats = GetNode<Label>("Hud/Stats");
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
            AnchorLeft = 0.5f, AnchorRight = 0.5f, OffsetLeft = -400, OffsetRight = 400, OffsetTop = 24, OffsetBottom = 60,
            HorizontalAlignment = HorizontalAlignment.Center,
        };
        _toast.AddThemeColorOverride("font_color", new Color(0.75f, 1f, 0.8f));
        _toast.AddThemeColorOverride("font_outline_color", Colors.Black);
        _toast.AddThemeConstantOverride("outline_size", 6);
        _toast.AddThemeFontSizeOverride("font_size", 22);
        GetNode("Hud").AddChild(_toast);

        _menu = new PauseMenu();
        AddChild(_menu);
        _menu.ResumeRequested += CloseMenu;
        _menu.SaveRequested += () => _menu.SetStatus(SaveService.Write(_sim, SaveService.Manual) ? Tr("MENU_SAVED") : Tr("MENU_SAVE_FAILED"));
        _menu.LoadRequested += () => { if (LoadLatest()) CloseMenu(); };
        _menu.NewGameRequested += () => { NewWorld(); CloseMenu(); Toast(Tr("TOAST_NEW_GAME")); };
        _menu.QuitRequested += Quit;

        Settings.LoadAndApply(GetTree());
        _autopilot = OS.GetCmdlineUserArgs().Contains("--autopilot");
        StartOrResume();
    }

    /// <summary>Session'da dünya varsa onu kullanır, yoksa yeni oyun kurar. Atölyeden gelen şablonu gemiye uygular.</summary>
    private void StartOrResume()
    {
        _data = Session.Data ??= GameData.Load();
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
    private Simulation CreateWorld()
    {
        var sim = new Simulation(_data.Flight, _data.Combat);
        sim.SetupWorld(_data.Economy);
        sim.BasicDesign = Design(_data.Economy.BasicShip);
        sim.PirateDesign = Design(_data.Economy.PirateShip);
        return sim;
    }

    private void NewWorld()
    {
        var sim = CreateWorld();
        var st = sim.FindStation(_data.Economy.StartStation) ?? sim.Stations.FirstOrDefault();
        if (sim.BasicDesign is null || st is null)
        {
            GD.PushError("[Uzay] economy.json: başlangıç gemisi ya da istasyonu bulunamadı.");
            return;
        }
        sim.PlayerShipId = sim.Spawn(sim.BasicDesign, st.Position).Id;
        Session.Sim = _sim = sim;
        ResetViews();
    }

    private bool LoadLatest(bool quiet = false)
    {
        var slot = SaveService.Latest();
        if (slot is null) return false;
        try
        {
            var save = SaveService.Read(slot);
            var sim = CreateWorld();
            SaveSystem.Restore(sim, save, _data.Catalog, _data.Build);
            Session.Sim = _sim = sim;
            ResetViews();
            if (!quiet) Toast(string.Format(Tr("TOAST_LOADED_AT"), save.SavedAt));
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
        if (_autopilot || _sim is null) return;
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

    private void Toast(string text)
    {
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
        foreach (var v in _views.Values) v.IsPlayer = v == _playerView;
    }

    public override void _Process(double delta)
    {
        if (_sim is null || _leaving || !IsInsideTree()) return;

        if (_toastTime > 0)
        {
            _toastTime -= delta;
            _toast.Modulate = new Color(1, 1, 1, Mathf.Clamp((float)_toastTime, 0, 1));
        }

        if (_autopilot) Autopilot(delta);
        else if (!_trade.IsOpen && !_menu.IsOpen) ReadInput();
        if (_leaving) return;
        _sim.Update(delta);
        SyncViews();

        float alpha = (float)_sim.Clock.Alpha;
        foreach (var v in _views.Values)
        {
            v.Sync(alpha);
            v.SetZoom(_camera.Zoom.X);
        }
        _fx.MarkedTargetId = Player?.CurrentTargetId;
        _fx.Sync(_sim, alpha, delta);
        var docked = Player is { } pl ? _sim.DockedStation(pl) : null;
        _decor.HighlightStation = docked?.Id;
        // kenetlenince otomatik kayıt (karar 394'ün dilim hali)
        if (docked is not null && !_wasDocked) { AutoSave(); if (!_autopilot) Toast(Tr("TOAST_AUTOSAVED")); }
        _wasDocked = docked is not null;
        _decor.Sync(_sim);

        if (_playerView is not null) _camera.Follow(_playerView.Position, delta);
        _background.CameraPosition = _camera.GetScreenCenterPosition();
        _background.CameraZoom = _camera.Zoom.X;

        UpdateHud(docked);
    }

    private void ReadInput()
    {
        if (Player is not { } player || _playerView is null) return;
        // Varsayım: tuşlar sabit; tam yeniden atama (karar 383) ayarlar menüsüyle gelecek.
        float thrust = (Input.IsKeyPressed(Key.W) ? 1 : 0) - (Input.IsKeyPressed(Key.S) ? 1 : 0);
        float strafe = (Input.IsKeyPressed(Key.D) ? 1 : 0) - (Input.IsKeyPressed(Key.A) ? 1 : 0);
        var mouse = GetGlobalMousePosition();
        var toMouse = mouse - _playerView.Position;

        player.Control.Thrust = thrust;
        player.Control.Strafe = strafe;
        player.Control.TargetAngle = toMouse.LengthSquared() > 16f * 16f ? toMouse.Angle() : null;
        player.Control.Fire = Input.IsMouseButtonPressed(MouseButton.Left);
        player.Control.AimPoint = Units.ToWorld(mouse);
        // Varsayım: madencilik F basılı tutulurken (en yakın taşa kendiliğinden kilitlenir)
        player.Control.Mine = Input.IsKeyPressed(Key.F);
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
        if (!Session.Sandbox && _sim.DockedStation(p) is null) return; // kariyerde yalnız istasyonda
        Session.EditBlueprint = p.Design.Blueprint;
        AutoSave();
        _leaving = true;
        GetTree().ChangeSceneToFile("res://scenes/Editor.tscn");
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

    private void SpawnPirate()
    {
        if (_sim.PirateDesign is null || Player is not { } p) return;
        float ang = (float)GD.RandRange(0, Mathf.Tau);
        var pos = p.Position + new NVec(Mathf.Cos(ang), Mathf.Sin(ang)) * 55f;
        _sim.Spawn(_sim.PirateDesign, pos, ang + Mathf.Pi, PirateFaction, AiKind.Pirate);
        SyncViews();
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventMouseButton { Pressed: true } mb)
        {
            if (_trade.IsOpen || _menu.IsOpen) return;
            if (mb.ButtonIndex == MouseButton.WheelUp) _camera.StepZoom(-1);
            else if (mb.ButtonIndex == MouseButton.WheelDown) _camera.StepZoom(+1);
            else if (mb.ButtonIndex == MouseButton.Right) SelectTargetUnderMouse();
            return;
        }

        if (e is not InputEventKey { Pressed: true, Echo: false } key) return;

        if (_menu.IsOpen)
        {
            if (key.Keycode == Key.Escape) CloseMenu();
            return;
        }
        if (key.Keycode == Key.Escape && !_trade.IsOpen)
        {
            OpenMenu();
            return;
        }
        if (_trade.IsOpen)
        {
            if (key.Keycode is Key.T or Key.Escape) _trade.Close();
            else if (key.Keycode == Key.B) OpenWorkshop();
            return;
        }

        switch (key.Keycode)
        {
            case Key.Space:
                _sim.Clock.Paused = !_sim.Clock.Paused;
                break;
            case Key.T:
                ToggleTrade();
                break;
            case Key.P:
                SpawnPirate();
                break;
            case Key.B:
                OpenWorkshop();
                break;
            case Key.F9:
                Session.Sandbox = !Session.Sandbox;
                break;
            case Key.F3:
                ShipView.ShowDebug = !ShipView.ShowDebug;
                break;
            case Key.L:
                Settings.Locale = TranslationServer.GetLocale().StartsWith("tr") ? "en" : "tr";
                Settings.Apply(GetTree());
                Settings.Save();
                break;
            default:
                int i = System.Array.IndexOf(SpeedKeys, key.Keycode);
                if (i >= 0) _sim.Clock.Speed = SimClock.AllowedSpeeds[i];
                break;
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
        _info.Text =
            $"{Tr("GAME_TITLE")}  v0.5 (dikey dilim)" + (Session.Sandbox ? $"   [{Tr("HUD_SANDBOX")}]" : "") + "\n" +
            $"{Tr("HUD_SPEED")}: {c.Speed}x" +
            (c.Paused ? $"   [{Tr("HUD_PAUSED")}]" : "") + "\n" +
            $"{Tr("HUD_ZOOM")}: {Tr(CameraRig.ZoomKeys[_camera.ZoomIndex])}\n" +
            Tr("HUD_HELP") + "\n" + Tr("HUD_HELP_COMBAT") + "\n" + Tr("HUD_HELP_ECONOMY");

        if (Player is not { } player)
        {
            _stats.Text = $"{Tr("HUD_CREDITS")}: {_sim.Credits:0} ¢\n\n" +
                          string.Format(Tr("HUD_RESPAWN"), Mathf.Max(_sim.RespawnIn, 0).ToString("0.0"));
            _prompt.Text = Tr("HUD_SHIP_LOST");
            return;
        }

        _prompt.Text = _trade.IsOpen ? ""
            : docked is not null ? string.Format(Tr("HUD_DOCK_PROMPT"), Tr(docked.Def.NameKey))
            : player.Control.Mine && player.MiningTargetId is not null && player.CargoFree <= 0.001f ? Tr("HUD_CARGO_FULL")
            : player.Control.Mine && player.MiningTargetId is null ? Tr("HUD_NO_ROCK")
            : "";

        var s = player.CurrentStats;
        int lost = player.PartHp.Count(hp => hp <= 0);
        var target = player.CurrentTargetId is int tid ? _sim.FindShip(tid) : null;
        string cargo = string.Join("\n", player.Cargo.Where(kv => kv.Value > 0.05f)
            .Select(kv => $"  {Tr("GOOD_" + kv.Key.ToUpperInvariant())}: {kv.Value:0.#}"));
        _stats.Text =
            $"{Tr("HUD_CREDITS")}: {_sim.Credits:0} ¢\n" +
            $"{Tr("STAT_CARGO")}: {player.CargoUsed:0.#} / {player.CargoCapacity:0}\n" +
            (cargo.Length > 0 ? cargo + "\n" : "") +
            $"\n{Tr("HUD_SHIP")}: {Tr(player.Design.Blueprint.NameKey)}\n" +
            $"{Tr("HUD_SHIELD")}: {player.Shield:0}/{player.ShieldMax:0}   {Tr("HUD_HULL")}: {player.HullHp:0}/{player.HullMax:0}\n" +
            (lost > 0 ? $"{Tr("HUD_PARTS_LOST")}: {lost}\n" : "") +
            $"{Tr("HUD_VELOCITY")}: {player.Velocity.Length():0.0} / {player.Performance.TopSpeed:0.0}\n" +
            $"{Tr("STAT_POWER")}: {s.PowerOutput:0.#} / {s.PowerDraw:0.#}\n" +
            $"{Tr("HUD_PIRATES_KILLED")}: {_sim.PiratesKilled}" +
            (target is not null
                ? $"\n\n{Tr("HUD_TARGET")}{(player.Control.TargetId is null ? " (" + Tr("HUD_AUTO") + ")" : "")}\n" +
                  $"{Tr("HUD_SHIELD")}: {target.Shield:0}/{target.ShieldMax:0}   {Tr("HUD_HULL")}: {target.HullHp:0}/{target.HullMax:0}\n" +
                  $"{NVec.Distance(target.Position, player.Position):0} m"
                : "");
    }
}
