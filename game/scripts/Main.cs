using System.Collections.Generic;
using System.Linq;
using Godot;
using Uzay.Sim;
using Uzay.Sim.AI;
using Uzay.Sim.Combat;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using NVec = System.Numerics.Vector2;

namespace Uzay.Game;

/// <summary>
/// Dilim deneme sahnesi: uçuş + savaş. Kurallar Uzay.Sim içinde; burası yalnız girdiyi çekirdeğe
/// verir, sonucu çizer. Tab ile hazır şablonlar arasında geçilir, P ile korsan çağrılır.
/// </summary>
public partial class Main : Node2D
{
    private const int PlayerFaction = 0;
    private const int PirateFaction = 1;
    private static readonly Key[] SpeedKeys = { Key.Key1, Key.Key2, Key.Key3, Key.Key4 };

    private GameData _data = null!;
    private Simulation _sim = null!;
    private readonly List<(string nameKey, BuildResult build)> _designs = new();
    private readonly Dictionary<int, ShipView> _views = new();
    private int _designIndex;
    private Ship? _player;
    private ShipView? _playerView;

    private CameraRig _camera = null!;
    private Background _background = null!;
    private CombatFx _fx = null!;
    private Label _info = null!;
    private Label _stats = null!;
    private Node2D _shipLayer = null!;

    /// <summary>
    /// Yalnız otomatik kontrol için: komut satırında "-- --autopilot" verilirse gemi kendi uçar,
    /// korsan çağırır ve ateş eder. Normal oyunda kapalı.
    /// </summary>
    private bool _autopilot;
    private double _autoTime;

    public override void _Ready()
    {
        _camera = GetNode<CameraRig>("Camera");
        _background = GetNode<Background>("BackgroundLayer/Background");
        _fx = GetNode<CombatFx>("CombatFx");
        _info = GetNode<Label>("Hud/Info");
        _stats = GetNode<Label>("Hud/Stats");
        _shipLayer = GetNode<Node2D>("Ships");

        _autopilot = OS.GetCmdlineUserArgs().Contains("--autopilot");
        BuildWorld(keepState: false);
    }

    /// <summary>
    /// Veriyi okur, şablonları kurar, gemileri yerleştirir. keepState: R ile yeniden yüklemede
    /// oyuncu ve diğer dost gemiler yerinde kalır; korsanlar temizlenir.
    /// </summary>
    private void BuildWorld(bool keepState)
    {
        var old = keepState && _sim is not null
            ? _sim.Ships.Where(s => s.Faction == PlayerFaction).OrderBy(sh => sh == _player ? 0 : 1)
                .Select(sh => (sh.Position, sh.Velocity, sh.Angle)).ToList()
            : new List<(NVec, NVec, float)>();
        var oldClock = _sim?.Clock;

        try
        {
            _data = GameData.Load();
        }
        catch (System.Exception e)
        {
            GD.PushError($"[Uzay] Veri okunamadı: {e.Message}");
            if (_sim is not null) return; // eski dünya çalışmaya devam etsin
            throw;
        }

        // Editörden "Uç" ile gelindiyse o şablonu oyuncuya ver
        if (Session.FlyBlueprint is { } fly)
        {
            _data.Blueprints.RemoveAll(b => b.Id == fly.Id);
            _data.Blueprints.Insert(0, fly);
            _designIndex = 0;
            Session.FlyBlueprint = null;
        }

        foreach (var v in _views.Values) v.QueueFree();
        _views.Clear();
        _designs.Clear();

        _sim = new Simulation(_data.Flight, _data.Combat);
        if (oldClock is not null)
        {
            _sim.Clock.Paused = oldClock.Paused;
            _sim.Clock.Speed = oldClock.Speed;
        }

        foreach (var bp in _data.Blueprints)
        {
            var r = ShipBuilder.Build(bp, _data.Catalog, _data.Build);
            if (!r.IsValid)
                GD.PushWarning($"[Uzay] '{bp.Id}' geçersiz: {string.Join(", ", r.Issues.Select(i => i.Code))}");
            if (r.Design is not null) _designs.Add((bp.NameKey, r));
        }
        if (_designs.Count == 0)
        {
            GD.PushError("[Uzay] Uçurulacak gemi şablonu yok (data/ships).");
            return;
        }
        _designIndex = Mathf.Clamp(_designIndex, 0, _designs.Count - 1);

        // Oyuncu: seçili şablon. Diğerleri yanında boşta durur (karşılaştırma için).
        int slot = 0;
        _player = Place(_designs[_designIndex].build.Design!, slot++, NVec.Zero);
        for (int i = 0; i < _designs.Count; i++)
        {
            if (i == _designIndex) continue;
            Place(_designs[i].build.Design!, slot++, new NVec(0, 18 * i + 18));
        }
        SyncViews();

        Ship Place(ShipDesign d, int index, NVec defaultPos)
        {
            if (index < old.Count)
            {
                var (pos, vel, ang) = old[index];
                var sh = _sim.Spawn(d, pos, ang, PlayerFaction);
                sh.Velocity = vel;
                return sh;
            }
            return _sim.Spawn(d, defaultPos, 0, PlayerFaction);
        }
    }

    /// <summary>Simülasyondaki gemilerle görüntüleri eşler: yenilere görüntü ekler, yok olanları kaldırır.</summary>
    private void SyncViews()
    {
        var alive = new HashSet<int>();
        foreach (var ship in _sim.Ships)
        {
            alive.Add(ship.Id);
            if (_views.ContainsKey(ship.Id)) continue;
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

        if (_player is not null && !alive.Contains(_player.Id))
        {
            // Oyuncu gemisi yok oldu: kalan dost gemiye geç (dilimde istasyonda yeniden doğma adım 6'da)
            _player = _sim.Ships.FirstOrDefault(s => s.Faction == PlayerFaction);
        }
        _playerView = _player is not null ? _views[_player.Id] : null;
        foreach (var v in _views.Values) v.IsPlayer = v == _playerView;
    }

    public override void _Process(double delta)
    {
        if (_designs.Count == 0) return;

        if (_autopilot) Autopilot(delta); else ReadInput();
        _sim.Update(delta);
        SyncViews();

        float alpha = (float)_sim.Clock.Alpha;
        foreach (var v in _views.Values)
        {
            v.Sync(alpha);
            v.SetZoom(_camera.Zoom.X);
        }
        _fx.MarkedTargetId = _player?.CurrentTargetId;
        _fx.Sync(_sim, alpha, delta);

        if (_playerView is not null) _camera.Follow(_playerView.Position, delta);
        _background.CameraPosition = _camera.GetScreenCenterPosition();
        _background.CameraZoom = _camera.Zoom.X;

        UpdateHud();
    }

    private void ReadInput()
    {
        if (_player is null || _playerView is null) return;
        // Varsayım: tuşlar sabit (W/A/S/D, fare); tam yeniden atama (karar 383) ayarlar menüsüyle gelecek.
        float thrust = (Input.IsKeyPressed(Key.W) ? 1 : 0) - (Input.IsKeyPressed(Key.S) ? 1 : 0);
        float strafe = (Input.IsKeyPressed(Key.D) ? 1 : 0) - (Input.IsKeyPressed(Key.A) ? 1 : 0);
        var mouse = GetGlobalMousePosition();
        var toMouse = mouse - _playerView.Position;

        _player.Control.Thrust = thrust;
        _player.Control.Strafe = strafe;
        _player.Control.TargetAngle = toMouse.LengthSquared() > 16f * 16f ? toMouse.Angle() : null;
        _player.Control.Fire = Input.IsMouseButtonPressed(MouseButton.Left);
        _player.Control.AimPoint = Units.ToWorld(mouse);
    }

    private void Autopilot(double delta)
    {
        if (_player is null) return;
        _autoTime += delta;
        if (_autoTime - delta <= 0.5 && _autoTime > 0.5) SpawnPirate();
        if (_autoTime - delta <= 2.5 && _autoTime > 2.5) SpawnPirate();

        var target = _player.CurrentTargetId is int id ? _sim.FindShip(id) : null;
        _player.Control.Thrust = target is null ? 0.6f : 0.2f;
        _player.Control.Strafe = 0.4f;
        _player.Control.TargetAngle = target is not null
            ? CombatModel.LeadAngle(_player.Position, _player.Velocity, target, _player.MainProjectileSpeed)
            : (float)(_autoTime * 0.6);
        _player.Control.Fire = target is not null;
    }

    private void SpawnPirate()
    {
        if (_designs.Count == 0 || _player is null) return;
        // Korsan: hafif şablon, oyuncudan rastgele yönde 55 birim
        var design = _designs.Select(d => d.build.Design!).OrderBy(d => d.Stats.Mass).First();
        float ang = (float)GD.RandRange(0, Mathf.Tau);
        var pos = _player.Position + new NVec(Mathf.Cos(ang), Mathf.Sin(ang)) * 55f;
        _sim.Spawn(design, pos, ang + Mathf.Pi, PirateFaction, AiKind.Pirate);
        SyncViews();
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventMouseButton { Pressed: true } mb)
        {
            if (mb.ButtonIndex == MouseButton.WheelUp) _camera.StepZoom(-1);
            else if (mb.ButtonIndex == MouseButton.WheelDown) _camera.StepZoom(+1);
            else if (mb.ButtonIndex == MouseButton.Right) SelectTargetUnderMouse();
            return;
        }

        if (e is not InputEventKey { Pressed: true, Echo: false } key) return;

        switch (key.Keycode)
        {
            case Key.Space:
                _sim.Clock.Paused = !_sim.Clock.Paused;
                break;
            case Key.Tab:
                SwitchPlayerShip();
                break;
            case Key.P:
                SpawnPirate();
                break;
            case Key.B:
                // Atölyeye git: şu anki geminin şablonu açılır
                Session.EditBlueprint = _player?.Design.Blueprint;
                GetTree().ChangeSceneToFile("res://scenes/Editor.tscn");
                break;
            case Key.R:
                ShipArt.Clear();
                BuildWorld(keepState: true); // veri dosyalarını yeniden oku (uçuş ayarı denemek için)
                break;
            case Key.F3:
                ShipView.ShowDebug = !ShipView.ShowDebug;
                break;
            case Key.L:
                TranslationServer.SetLocale(TranslationServer.GetLocale().StartsWith("tr") ? "en" : "tr");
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
        if (_player is null) return;
        var mouse = Units.ToWorld(GetGlobalMousePosition());
        var hit = _sim.Ships
            .Where(s => s.Faction != _player.Faction)
            .Select(s => (s, d: NVec.Distance(s.Position, mouse)))
            .Where(t => t.d <= t.s.Design.Radius + 2f)
            .OrderBy(t => t.d)
            .Select(t => t.s)
            .FirstOrDefault();
        _player.Control.TargetId = hit?.Id;
    }

    /// <summary>Kontrolü sıradaki dost gemiye geçirir; bırakılan gemi boşta süzülür (karşılaştırma için).</summary>
    private void SwitchPlayerShip()
    {
        var friends = _sim.Ships.Where(s => s.Faction == PlayerFaction).ToList();
        if (friends.Count < 2 || _player is null) return;
        int cur = friends.IndexOf(_player);
        _player.Control = default;
        _player = friends[(cur + 1) % friends.Count];
        _designIndex = _designs.FindIndex(d => d.build.Design == _player.Design);
        SyncViews();
    }

    private void UpdateHud()
    {
        var c = _sim.Clock;
        _info.Text =
            $"{Tr("GAME_TITLE")}  v0.3 (uçuş + savaş denemesi)\n" +
            $"{Tr("HUD_SPEED")}: {c.Speed}x" +
            (c.Paused ? $"   [{Tr("HUD_PAUSED")}]" : "") + "\n" +
            $"{Tr("HUD_ZOOM")}: {Tr(CameraRig.ZoomKeys[_camera.ZoomIndex])}\n" +
            Tr("HUD_HELP") + "\n" + Tr("HUD_HELP_COMBAT");

        if (_player is null)
        {
            _stats.Text = Tr("HUD_NO_SHIP");
            return;
        }
        int di = Mathf.Max(_designIndex, 0);
        var (nameKey, build) = _designs[di];
        var s = _player.CurrentStats;
        var p = _player.Performance;
        string validity = build.IsValid
            ? Tr("BUILD_VALID")
            : string.Join("\n", build.Issues.Select(i => Tr(i.TextKey)));
        int lost = _player.PartHp.Count(hp => hp <= 0);
        var target = _player.CurrentTargetId is int tid ? _sim.FindShip(tid) : null;
        _stats.Text =
            $"{Tr("HUD_SHIP")}: {Tr(nameKey)}\n" +
            $"{Tr("HUD_SHIELD")}: {_player.Shield:0}/{_player.ShieldMax:0}   {Tr("HUD_HULL")}: {_player.HullHp:0}/{_player.HullMax:0}\n" +
            (lost > 0 ? $"{Tr("HUD_PARTS_LOST")}: {lost}\n" : "") +
            $"{Tr("HUD_VELOCITY")}: {_player.Velocity.Length():0.0} / {p.TopSpeed:0.0}\n" +
            $"{Tr("STAT_MASS")}: {s.Mass:0.#} / {s.MassLimit:0.#}\n" +
            $"{Tr("STAT_ACCEL")}: {p.ForwardAccel:0.0}  (±{p.ManeuverAccel:0.0})\n" +
            $"{Tr("STAT_HALF_TURN")}: {p.HalfTurnSeconds:0.0} s\n" +
            $"{Tr("STAT_POWER")}: {s.PowerOutput:0.#} / {s.PowerDraw:0.#}\n" +
            validity +
            (target is not null
                ? $"\n\n{Tr("HUD_TARGET")}{(_player.Control.TargetId is null ? " (" + Tr("HUD_AUTO") + ")" : "")}\n" +
                  $"{Tr("HUD_SHIELD")}: {target.Shield:0}/{target.ShieldMax:0}   {Tr("HUD_HULL")}: {target.HullHp:0}/{target.HullMax:0}\n" +
                  $"{NVec.Distance(target.Position, _player.Position):0} m"
                : "");
    }
}
