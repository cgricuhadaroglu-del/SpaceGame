using System.Collections.Generic;
using System.Linq;
using Godot;
using Uzay.Sim;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;

namespace Uzay.Game;

/// <summary>
/// Adım 2 uçuş deneme sahnesi. Kurallar Uzay.Sim içinde; burası yalnız girdiyi çekirdeğe verir,
/// sonucu çizer. Tab ile hazır şablonlar arasında geçilir (uçuş hissi karşılaştırması).
/// </summary>
public partial class Main : Node2D
{
    private static readonly Key[] SpeedKeys = { Key.Key1, Key.Key2, Key.Key3, Key.Key4 };

    private GameData _data = null!;
    private Simulation _sim = null!;
    private readonly List<(string nameKey, BuildResult build)> _designs = new();
    private readonly List<ShipView> _views = new();
    private int _designIndex;
    private Ship _player = null!;
    private ShipView _playerView = null!;

    private CameraRig _camera = null!;
    private Background _background = null!;
    private Label _info = null!;
    private Label _stats = null!;
    private Node2D _shipLayer = null!;

    /// <summary>
    /// Yalnız otomatik kontrol için: komut satırında "-- --autopilot" verilirse gemi kendi uçar
    /// (ileri it, daire çiz, 4 sn'de bir gemi değiştir). Normal oyunda kapalı.
    /// </summary>
    private bool _autopilot;
    private double _autoTime;

    public override void _Ready()
    {
        _camera = GetNode<CameraRig>("Camera");
        _background = GetNode<Background>("BackgroundLayer/Background");
        _info = GetNode<Label>("Hud/Info");
        _stats = GetNode<Label>("Hud/Stats");
        _shipLayer = GetNode<Node2D>("Ships");

        _autopilot = OS.GetCmdlineUserArgs().Contains("--autopilot");
        BuildWorld(keepState: false);
    }

    /// <summary>
    /// Veriyi okur, şablonları kurar, gemileri yerleştirir. keepState: R ile yeniden yüklemede
    /// gemiler yerinde kalır, yalnız değerler (flight.json, parça kayıtları) güncellenir.
    /// </summary>
    private void BuildWorld(bool keepState)
    {
        // Önce oyuncu, sonra diğerleri: yeniden kurulumda aynı sırayla yerlerine konur.
        var old = keepState && _sim is not null
            ? _sim.Ships.OrderBy(sh => sh == _player ? 0 : 1)
                .Select(sh => (sh.Position, sh.Velocity, sh.Angle)).ToList()
            : new List<(System.Numerics.Vector2, System.Numerics.Vector2, float)>();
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

        foreach (var v in _views) v.QueueFree();
        _views.Clear();
        _designs.Clear();

        _sim = new Simulation(_data.Flight);
        if (oldClock is not null)
        {
            _sim.Clock.Paused = oldClock.Paused;
            _sim.Clock.Speed = oldClock.Speed;
        }

        foreach (var bp in _data.Blueprints)
        {
            var r = ShipBuilder.Build(bp, _data.Catalog);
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
        _player = Place(_designs[_designIndex].build.Design!, slot++, new System.Numerics.Vector2(0, 0));
        _playerView = AddView(_player, isPlayer: true);
        for (int i = 0; i < _designs.Count; i++)
        {
            if (i == _designIndex) continue;
            AddView(Place(_designs[i].build.Design!, slot++, new System.Numerics.Vector2(0, 18 * i + 18)), false);
        }

        Ship Place(ShipDesign d, int index, System.Numerics.Vector2 defaultPos)
        {
            if (index < old.Count)
            {
                var (pos, vel, ang) = old[index];
                var sh = _sim.Spawn(d, pos, ang);
                sh.Velocity = vel;
                return sh;
            }
            return _sim.Spawn(d, defaultPos);
        }
    }

    private ShipView AddView(Ship ship, bool isPlayer)
    {
        var view = new ShipView { IsPlayer = isPlayer, Name = $"Ship{ship.Id}" };
        view.Bind(ship);
        _shipLayer.AddChild(view);
        _views.Add(view);
        return view;
    }

    public override void _Process(double delta)
    {
        if (_designs.Count == 0) return;

        if (_autopilot) Autopilot(delta); else ReadFlightInput();
        _sim.Update(delta);

        float alpha = (float)_sim.Clock.Alpha;
        foreach (var v in _views)
        {
            v.Sync(alpha);
            v.SetZoom(_camera.Zoom.X);
        }

        _camera.Follow(_playerView.Position, delta);
        _background.CameraPosition = _camera.GetScreenCenterPosition();
        _background.CameraZoom = _camera.Zoom.X;

        UpdateHud();
    }

    private void ReadFlightInput()
    {
        // Varsayım: tuşlar sabit (W/A/S/D); tam yeniden atama (karar 383) ayarlar menüsüyle gelecek.
        float thrust = (Input.IsKeyPressed(Key.W) ? 1 : 0) - (Input.IsKeyPressed(Key.S) ? 1 : 0);
        float strafe = (Input.IsKeyPressed(Key.D) ? 1 : 0) - (Input.IsKeyPressed(Key.A) ? 1 : 0);
        var toMouse = GetGlobalMousePosition() - _playerView.Position;

        _player.Control.Thrust = thrust;
        _player.Control.Strafe = strafe;
        _player.Control.TargetAngle = toMouse.LengthSquared() > 16f * 16f ? toMouse.Angle() : null;
    }

    private void Autopilot(double delta)
    {
        _autoTime += delta;
        _player.Control.Thrust = 1f;
        _player.Control.Strafe = 0f;
        _player.Control.TargetAngle = (float)(_autoTime * 0.8);
        if (_autoTime > 2.5 && _autoTime - delta <= 2.5)
            BuildWorld(keepState: true); // yeniden yükleme yolunu da sına
        if (_autoTime > 4 && (int)(_autoTime / 4) != (int)((_autoTime - delta) / 4))
            SwitchPlayerShip();
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e is InputEventMouseButton { Pressed: true } mb)
        {
            if (mb.ButtonIndex == MouseButton.WheelUp) _camera.StepZoom(-1);
            else if (mb.ButtonIndex == MouseButton.WheelDown) _camera.StepZoom(+1);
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

    /// <summary>Kontrolü sıradaki gemiye geçirir; bırakılan gemi boşta süzülür (karşılaştırma için).</summary>
    private void SwitchPlayerShip()
    {
        if (_views.Count < 2) return;
        int cur = _views.IndexOf(_playerView);
        var next = _views[(cur + 1) % _views.Count];

        _player.Control = default;
        _playerView.IsPlayer = false;
        _playerView.QueueRedraw();

        _playerView = next;
        _playerView.IsPlayer = true;
        _player = next.Ship!;
        _designIndex = _designs.FindIndex(d => d.build.Design == _player.Design);
    }

    private void UpdateHud()
    {
        var c = _sim.Clock;
        _info.Text =
            $"{Tr("GAME_TITLE")}  v0.2 (uçuş denemesi)\n" +
            $"{Tr("HUD_SPEED")}: {c.Speed}x   {Tr("HUD_TICK")}: {c.Tick}" +
            (c.Paused ? $"   [{Tr("HUD_PAUSED")}]" : "") + "\n" +
            $"{Tr("HUD_ZOOM")}: {Tr(CameraRig.ZoomKeys[_camera.ZoomIndex])}\n" +
            Tr("HUD_HELP");

        var (nameKey, build) = _designs[_designIndex];
        var s = _player.Design.Stats;
        var p = _player.Performance;
        string validity = build.IsValid
            ? Tr("BUILD_VALID")
            : string.Join("\n", build.Issues.Select(i => Tr(i.TextKey)));
        _stats.Text =
            $"{Tr("HUD_SHIP")}: {Tr(nameKey)}  ({_designIndex + 1}/{_designs.Count})\n" +
            $"{Tr("HUD_VELOCITY")}: {_player.Velocity.Length():0.0} / {p.TopSpeed:0.0}\n" +
            $"{Tr("STAT_MASS")}: {s.Mass:0.#} / {s.MassLimit:0.#}\n" +
            $"{Tr("STAT_ACCEL")}: {p.ForwardAccel:0.0}  (±{p.ManeuverAccel:0.0})\n" +
            $"{Tr("STAT_HALF_TURN")}: {p.HalfTurnSeconds:0.0} s\n" +
            $"{Tr("STAT_POWER")}: {s.PowerOutput:0.#} / {s.PowerDraw:0.#}\n" +
            $"{Tr("STAT_CARGO")}: {s.Cargo:0.#}   {Tr("STAT_HP")}: {s.Hp:0}\n" +
            validity;
    }
}
