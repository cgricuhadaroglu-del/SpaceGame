using System.Linq;
using Godot;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;

namespace Uzay.Game;

/// <summary>
/// 14.12 görsel tur: Main'in grafik yönetmeni bağlantısı. Yıldız ışığı yönü, savaş olaylarından dinamik ışık ve ısı dalgası,
/// motor ışıkları, bölge tonu, hız bulanıklığı. Main.cs'te yalnız iki kanca (InitGfx, UpdateGfx).
/// </summary>
public partial class Main
{
    private GfxDirector _gfx = null!;
    private DirectionalLight2D? _starLight;
    private CanvasModulate? _ambient;
    private GpuFx _gpu = null!;
    private SmokeFx _smokeFx = null!;
    private readonly System.Collections.Generic.HashSet<int> _seenShips = new();
    private int _seenSystem = -1;
    private double _fireTick;
    private readonly System.Collections.Generic.Dictionary<int, (string Hull, string Style, float Angle, float Radius)> _looks = new();
    private int _hulkSystem = -1;

    private void InitGfx()
    {
        _gfx = new GfxDirector { Name = "Gfx" };
        AddChild(_gfx);
        _gpu = new GpuFx { Name = "GpuFx" };
        _gfx.AddChild(_gpu);
        _smokeFx = new SmokeFx { Name = "SmokeFx" };
        AddChild(_smokeFx);
        _starLight = GetNodeOrNull<DirectionalLight2D>("StarLight");
        _ambient = GetNodeOrNull<CanvasModulate>("Ambient");
    }

    private void UpdateGfx(double delta, Rect2 cull)
    {
        if (_gfx is null || _sim is null) return;
        _gfx.Lights.Cull = cull.Grow(200);
        _gpu.Cull = cull.Grow(120);
        _smokeFx.Cull = cull.Grow(120); _smokeFx.Zoom = _camera.Zoom.X;
        _decor.View = cull;
        var cam = _camera.GlobalPosition;

        // yıldız ışığı (madde 7): ışık yıldızdan kameraya doğru gelir, rengi yıldız türünden. Uzak sistemde zayıflar.
        var star = Units.ToPixels(_sim.CurrentSystem.StarPosition);
        var sc = StarColor();
        if (_starLight is not null)
        {
            var dir = cam - star;
            if (dir.LengthSquared() < 1f) dir = new Vector2(1, 1);
            _starLight.Rotation = dir.Angle() - Mathf.Pi / 2f;
            _smokeFx.LightDir = -dir.Normalized();
            _starLight.Color = sc.Lerp(Colors.White, 0.35f);
            float dist = dir.Length() / Units.PixelsPerUnit;
            _starLight.Energy = Mathf.Lerp(0.95f, 0.55f, Mathf.Clamp(dist / 1200f, 0f, 1f));
            _starLight.Height = 0.3f;
        }
        if (_ambient is not null)
        {
            // gölgedeki yüzler tamamen kararmasın: ortam ışığı bölgeye göre hafif renkli
            var mood = _background.Mood ?? "";
            var amb = mood switch
            {
                "machine" or "orgu" => new Color(0.62f, 0.6f, 0.66f),
                "orun" => new Color(0.6f, 0.72f, 0.72f),
                "kul" => new Color(0.68f, 0.6f, 0.66f),
                _ => new Color(0.62f, 0.64f, 0.74f),
            };
            _ambient.Color = _ambient.Color.Lerp(amb.Lerp(sc, 0.08f), 0.05f);
        }
        bool betrayal = _sim is not null && Uzay.Sim.World.MainStory.State(_sim, "main") is { } bms && Uzay.Sim.World.MainStory.CurrentStep(_sim, bms)?.Id == "c4_betrayal";
        _gfx.Grey = betrayal; AudioDirector.Hush = betrayal;
        _gfx.SetMood(_background.Mood ?? "");
        _gfx.Post.SetTint(_background.Mood switch
        {
            "machine" or "orgu" => new Color(0.9f, 0.92f, 1.05f, 0.25f),
            "orun" => new Color(0.9f, 1.05f, 1.0f, 0.25f),
            "kul" => new Color(1.04f, 0.92f, 1.0f, 0.25f),
            _ => new Color(sc.Lerp(Colors.White, 0.8f), 0.2f),
        });

        // enkaz için son görünüm (gemi silinmeden önce): yalnız görünen gemiler
        foreach (var v in _views.Values)
            if (v.Visible && v.Ship is { } vs && !vs.Design.Hull.Custom)
                _looks[vs.Id] = (vs.Design.Hull.Id, vs.Style ?? "", vs.Angle, vs.Design.Radius);
        if (_looks.Count > 600) _looks.Clear();
        if (_sim.CurrentSystem.Id != _hulkSystem) { if (_hulkSystem >= 0) _decor.ClearHulks(); _hulkSystem = _sim.CurrentSystem.Id; }

        // savaş olayları → ışık ve ısı dalgası
        foreach (var e in _sim.Events)
        {
            var pos = Units.ToPixels(e.Position);
            switch (e.Kind)
            {
                case CombatEventKind.Fired:
                    if (_views.TryGetValue(e.ShipId, out var fv)) fv.NoteFired(e.PartIndex);
                    _gfx.Lights.Flash(pos, e.Type == DamageType.Energy ? CombatFx.WeaponColor(e.WeaponId) : new Color(1f, 0.75f, 0.4f), 0.7f, 60f, 0.08f);
                    break;
                case CombatEventKind.Hit:
                {
                    if (_views.TryGetValue(e.ShipId, out var hv)) { hv.Jolt = Mathf.Max(hv.Jolt, e.Type == DamageType.Explosive ? 1f : 0.35f); }
                    var nrm = _sim.FindShip(e.ShipId) is { } hs ? (pos - Units.ToPixels(hs.Position)).Normalized() : Vector2.Right;
                    _gpu.Impact(pos, nrm, e.Type == DamageType.Energy ? CombatFx.WeaponColor(e.WeaponId) : new Color(1f, 0.7f, 0.35f), e.Type == DamageType.Explosive);
                    bool big = e.Type == DamageType.Explosive || e.WeaponId is "torpedo_launcher" or "turret_nova" or "plasma_t4";
                    var c = e.Type == DamageType.Energy ? CombatFx.WeaponColor(e.WeaponId) : new Color(1f, 0.62f, 0.3f);
                    _gfx.Lights.Flash(pos, c, big ? 1.8f : 0.9f, big ? 170f : 80f, big ? 0.45f : 0.18f);
                    if (big) _gfx.Post.Shock(pos, 90f, 0.5f, 0.4f);
                    break;
                }
                case CombatEventKind.ShieldHit:
                    _gfx.Lights.Flash(pos, new Color(0.45f, 0.85f, 1f), 0.8f, 90f, 0.22f);
                    _gfx.Post.Shock(pos, 34f, 0.35f, 0.3f);
                    break;
                case CombatEventKind.ShieldBreak:
                    _gfx.Lights.Flash(pos, new Color(0.45f, 0.9f, 1f), 1.6f, 220f, 0.5f);
                    _gfx.Post.Shock(pos, Mathf.Max(60f, e.Radius * Units.PixelsPerUnit * 1.6f), 0.8f, 0.5f);
                    break;
                case CombatEventKind.PartDestroyed:
                    _gpu.PartBlast(pos);
                    if (_views.TryGetValue(e.ShipId, out var pv2)) pv2.Jolt = 1f;
                    _gfx.Lights.Flash(pos, new Color(1f, 0.55f, 0.22f), 1.4f, 180f, 0.5f);
                    _gfx.Post.Shock(pos, 80f, 0.45f, 0.4f);
                    break;
                case CombatEventKind.ShipDestroyed:
                {
                    float rad = e.Radius > 0 ? e.Radius * Units.PixelsPerUnit : 40f;
                    _gpu.Explosion(pos, rad, e.SizeClass);
                    _gfx.Lights.Flash(pos, new Color(1f, 0.6f, 0.28f), 2.1f, Mathf.Clamp(rad * 6f, 260f, 1400f), 1.1f + e.SizeClass * 0.15f);
                    _gfx.Post.Shock(pos, Mathf.Clamp(rad * 4f, 140f, 900f), 1f, 0.7f + e.SizeClass * 0.08f);
                    // 14.12 eleştiri 4: kargosuz ölen gemi kısa ömürlü kırık gövde bırakır (kargolu olanı Wreck çizer)
                    if (_looks.TryGetValue(e.ShipId, out var lk) && !_sim.CurrentSystem.Wrecks.Any(w => w.Hull != null && System.Numerics.Vector2.Distance(w.Position, e.Position) < 1.5f))
                        _decor.AddHulk(lk.Hull, lk.Style, pos, lk.Angle, lk.Radius, (uint)(e.ShipId * 7919 + 3));
                    break;
                }
            }
            if (Player is { } hp && e.ShipId == hp.Id && e.Kind is CombatEventKind.Hit or CombatEventKind.PartDestroyed)
                _gfx.Post.Hurt(e.Kind == CombatEventKind.PartDestroyed ? 1f : 0.45f);
        }

        // yanan parçalar (madde 3): yangın her zumda okunur; GPU alev + duman + sıcak ışık. Kare başına bütçeli.
        _fireTick += delta;
        if (_fireTick >= 0.18)
        {
            _fireTick = 0;
            int budget = 24;
            foreach (var v in _views.Values)
            {
                if (budget <= 0) break;
                if (!v.Visible || v.Ship?.CrewLog is not { } cl) continue;
                var d = v.Ship.Design;
                for (int i = 0; i < cl.Fire.Length && i < d.Parts.Count && budget > 0; i++)
                {
                    if (cl.Fire[i] <= 0) continue;
                    var wp = v.ToGlobal(ShipView.PartRect(d, d.Parts[i]).GetCenter());
                    _gpu.Burst(GpuFx.Kind.Fire, wp, 0.45f);
                    if ((i + (int)(_sim.Clock.SimSeconds * 3)) % 3 == 0) SmokeFx.Damage(wp, new Vector2(v.Ship.Velocity.X, v.Ship.Velocity.Y) * Units.PixelsPerUnit, 9f, hot: true);
                    _gfx.Lights.Flash(wp, new Color(1f, 0.45f, 0.15f), 0.9f, 90f, 0.35f);
                    budget--;
                }
            }
        }

        // atlama girişi (madde 4): kapıdan yeni gelen gemi beyaz parlama + şok dalgası + kıvılcım ile belirir
        if (_seenSystem != _sim.CurrentSystem.Id) { _seenSystem = _sim.CurrentSystem.Id; _seenShips.Clear(); foreach (var s0 in _sim.Ships) _seenShips.Add(s0.Id); }
        foreach (var sh in _sim.Ships)
        {
            if (!_seenShips.Add(sh.Id)) continue;
            foreach (var g in _sim.CurrentSystem.Gates)
                if (System.Numerics.Vector2.Distance(g.Position, sh.Position) < 40f)
                {
                    var wp = Units.ToPixels(sh.Position);
                    float rr = sh.Design.Radius * Units.PixelsPerUnit;
                    _gpu.Burst(GpuFx.Kind.Flash, wp, Mathf.Max(1f, rr / 30f), new Color(0.7f, 0.9f, 1f));
                    _gpu.Burst(GpuFx.Kind.Sparks, wp, 1.2f, new Color(0.6f, 0.85f, 1f));
                    _gfx.Lights.Flash(wp, new Color(0.6f, 0.85f, 1f), 2f, 260f, 0.6f);
                    _gfx.Post.Shock(wp, rr * 3f + 60f, 0.7f, 0.5f);
                    break;
                }
        }

        // motor ışıkları: kameraya en yakın itkideki gemiler (madde 4/7)
        int engines = Gfx.EngineLights;
        if (engines > 0)
        {
            foreach (var v in _views.Values.Where(v => v.Visible && v.Ship is { } s && s.Control.Thrust > 0.05f)
                         .OrderBy(v => v.Position.DistanceSquaredTo(cam)).Take(engines))
            {
                var s = v.Ship!;
                var d = s.Design;
                Vector2 sum = Vector2.Zero; int n = 0; Color col = default;
                for (int i = 0; i < d.Parts.Count; i++)
                {
                    var p = d.Parts[i];
                    if (p.Def.Category != PartCategory.Engine || !s.IsPartAlive(i)) continue;
                    var r = ShipView.PartRect(d, p);
                    sum += new Vector2(r.Position.X, r.GetCenter().Y); n++;
                    col = EmitView.FlameStyle(p.Def, s.Style ?? "").Col;
                }
                if (n == 0) continue;
                var local = sum / n + Vector2.Left * 14f;
                float thrust = Mathf.Clamp(s.Control.Thrust, 0f, 1f);
                _gfx.Lights.Steady(v.ToGlobal(local), col, 0.55f + 0.6f * thrust, 60f + d.Radius * Units.PixelsPerUnit * 0.9f);
            }
        }

        // hız/atlama bulanıklığı: atlama sırasında güçlü, art yakıcıda hafif
        float speed = 0f;
        if (_jump.Running) speed = 0f;
        else if (Player is { } ps) speed = Mathf.Clamp((ps.Velocity.Length() - 55f) / 40f, 0f, 0.25f);
        _gfx.Post.Speed = speed;
        UpdateJumpFx();
        VfxDemo(delta);
        ZoomSweepDemo(delta);
    }
    // ------------------------------------------------------------------ 14.12 eleştiri 2: kapı atlaması dünya içi efektleri
    private Uzay.Sim.World.Gate? _jumpGate;
    private int _jumpFrom = -1;
    private bool _arrivalFired, _chargeFlashFired;

    /// <summary>StartJump çağırır: hangi kapıdan, hangi sistemden çıkıldığı.</summary>
    private void BeginJumpFx(Uzay.Sim.World.Gate? gate)
    {
        _jumpGate = gate; _jumpFrom = _sim.CurrentSystem.Id; _arrivalFired = false; _chargeFlashFired = false;
    }

    private void UpdateJumpFx()
    {
        var pv = _playerView;
        if (!_jump.Running)
        {
            if (pv is not null && (pv.WarpStretch > 0 || pv.WarpAlpha < 1 || pv.WarpOffset != Vector2.Zero || pv.WarpAngle.HasValue))
            { pv.WarpStretch = 0; pv.WarpAlpha = 1; pv.WarpOffset = Vector2.Zero; pv.WarpAngle = null; }
            _decor.Charge = 0; _decor.ChargeGate = null;
            if (_decor.Pulse > 0) _decor.Pulse = Mathf.Max(0, _decor.Pulse - (float)GetProcessDeltaTime() * 0.9f);
            _jumpGate = null;
            return;
        }
        float t = _jump.T;
        if (pv is null || Player is not { } p) return;
        var shipPx = Units.ToPixels(p.Position);
        if (!_jump.Switched)
        {
            // yükleme: gemi kapı merkezine çekilir, burnu kapıya döner, boyuna gerilir, parlar
            float k = Mathf.Clamp(t / JumpSequence.ChargeEnd, 0, 1);
            if (_jumpGate is { } g)
            {
                var gp = Units.ToPixels(g.Position);
                _decor.ChargeGate = g.Id; _decor.Charge = k;
                var to = gp - shipPx;
                pv.WarpAngle = Mathf.LerpAngle(p.Angle, to.Angle(), Mathf.SmoothStep(0, 0.5f, k));
                pv.WarpOffset = to * Mathf.Pow(k, 3f);
                _gfx.Lights.Flash(gp, new Color(0.6f, 0.95f, 1f), 0.6f + 2.4f * k * k, 220 + 380 * k, 0.05f);
                if (k > 0.98f && !_chargeFlashFired)
                {
                    _chargeFlashFired = true;
                    _gpu.Burst(GpuFx.Kind.Flash, gp, 3f, new Color(0.7f, 0.95f, 1f));
                    _gpu.Burst(GpuFx.Kind.Sparks, gp, 2.5f, new Color(0.6f, 0.9f, 1f));
                    _gfx.Post.Shock(gp, 900, 1.2f, 0.6f);
                }
            }
            pv.WarpStretch = 2.6f * Mathf.Pow(k, 2.5f);
            pv.WarpAlpha = t > JumpSequence.FlashIn ? 0f : 1f;
            _gfx.Post.Speed = Mathf.Max(_gfx.Post.Speed, k * k);
            if (k > 0.3f) _camera.Shake(0.02f * k);
        }
        else if (t < JumpSequence.ArriveStart)
        {
            _decor.ChargeGate = null; _decor.Charge = 0;
            pv.WarpAlpha = 0f; pv.WarpStretch = 3f;
        }
        else
        {
            // varış: çıkış kapısından ışık hızında fırlar, geri yaylanır, titreşir; kapı halkası dalga verir
            float k = Mathf.Clamp((t - JumpSequence.ArriveStart) / (JumpSequence.Duration - JumpSequence.ArriveStart), 0, 1);
            var exitGate = _sim.CurrentSystem.Gates.FirstOrDefault(x => x.ToSystem == _jumpFrom)
                           ?? _sim.CurrentSystem.Gates.OrderBy(x => System.Numerics.Vector2.Distance(x.Position, p.Position)).FirstOrDefault();
            var fwd = Vector2.FromAngle(p.Angle);
            if (exitGate is not null)
            {
                var gp = Units.ToPixels(exitGate.Position);
                if ((shipPx - gp).LengthSquared() > 1) fwd = (shipPx - gp).Normalized();
                _decor.PulseGate = exitGate.Id;
                if (!_arrivalFired) _decor.Pulse = 1f;
            }
            float e = 1 - k;
            pv.WarpAngle = Mathf.LerpAngle(fwd.Angle(), p.Angle, Mathf.SmoothStep(0.5f, 1f, k));
            pv.WarpStretch = 3.2f * e * e * e;
            pv.WarpOffset = -fwd * 140f * e * e * e + fwd * 10f * Mathf.Sin(k * Mathf.Pi) ; // fırlar, hafif ileri taşar, oturur
            pv.WarpAlpha = Mathf.Clamp(k * 6f, 0, 1);
            _gfx.Post.Speed = Mathf.Max(_gfx.Post.Speed, e * e);
            if (!_arrivalFired)
            {
                _arrivalFired = true;
                _gpu.Burst(GpuFx.Kind.Flash, shipPx, 2.6f, new Color(0.75f, 0.95f, 1f));
                _gpu.Burst(GpuFx.Kind.Sparks, shipPx, 2.2f, new Color(0.6f, 0.9f, 1f), -fwd, 0.8f);
                _gpu.Burst(GpuFx.Kind.Embers, shipPx, 1.6f, new Color(0.55f, 0.85f, 1f));
                _gfx.Lights.Flash(shipPx, new Color(0.65f, 0.95f, 1f), 3.5f, 700, 0.9f);
                _gfx.Post.Shock(shipPx, 1100, 1.6f, 0.75f);
                _camera.Shake(0.45f);
                _camera.Punch(1.12f); // kısa zum vuruşu; kamera hedef zuma geri yumuşar
            }
        }
    }
    // ------------------------------------------------------------------ bulutta görsel kontrol: --vfx-demo (efektleri sırayla tetikler)
    private double _vfxDemoT = -1; private int _vfxDemoN;
    private void VfxDemo(double delta)
    {
        if (_vfxDemoT < 0) { if (!OS.GetCmdlineUserArgs().Contains("--vfx-demo")) { _vfxDemoT = 1e9; return; } _vfxDemoT = 0.6; _holdStill = true; }
        if (_vfxDemoT > 1e8 || Player is not { } p) return;
        _vfxDemoT -= delta;
        if (_vfxDemoT > 0) return;
        var c = Units.ToPixels(p.Position);
        int n = _vfxDemoN++ % 3;
        _vfxDemoT = 2.6;
        // üç boy patlama yan yana + isabetler
        var pos = c + new Vector2(-330 + n * 330, -150);
        float rad = new[] { 30f, 70f, 150f }[n]; int sc = n + 1;
        _gpu.Explosion(pos, rad, sc);
        _gfx.Lights.Flash(pos, new Color(1f, 0.6f, 0.28f), 2.1f, Mathf.Clamp(rad * 6f, 260f, 1400f), 1.1f + sc * 0.15f);
        _gfx.Post.Shock(pos, Mathf.Clamp(rad * 4f, 140f, 900f), 1f, 0.7f + sc * 0.08f);
        _gpu.Impact(c + new Vector2(-250, 170), Vector2.Up, new Color(1f, 0.8f, 0.4f), false);
        _gpu.Impact(c + new Vector2(0, 170), Vector2.Up, new Color(0.5f, 0.9f, 1f), true);
        _gpu.PartBlast(c + new Vector2(250, 170));
    }

    private static readonly bool _zoomSweep = OS.GetCmdlineUserArgs().Contains("--zoom-sweep");
    private double _zsT, _zsNext = 1.0;
    /// <summary>Bulutta yumuşak zum kontrolü: tekerlek çentiklerini taklit eder (önce uzaklaş, sonra imleç yönüne yaklaş).</summary>
    private void ZoomSweepDemo(double delta)
    {
        if (!_zoomSweep) return;
        _zsT += delta;
        if (_zsT < _zsNext) return;
        _zsNext = _zsT + 0.16;
        var vp = GetViewportRect().Size;
        if (_zsT < 3.2) _camera.Nudge(1f, vp * new Vector2(0.5f, 0.5f));
        else if (_zsT > 4.2 && _zsT < 7.6) _camera.Nudge(-1f, vp * new Vector2(0.62f, 0.42f));
    }

    private Vector2 _planetShift;
    private static readonly float _planetZoomArg = OS.GetCmdlineUserArgs().FirstOrDefault(a => a.StartsWith("--planet-zoom=")) is { } pz
        ? float.Parse(pz["--planet-zoom=".Length..], System.Globalization.CultureInfo.InvariantCulture) : 0f;
    private double _pzT;
    /// <summary>
    /// 14.12 gezegen yakın planı (yalnız görsel): gemi bir gezegenin yanındayken yakınlaşma sınırı büyür (gezegen ekranda en çok
    /// ~380 px yarıçap) ve yakınlaştıkça kamera gemi ile gezegen arasına kayar. Gezegenden uzaklaşınca sınır eski değerine iner.
    /// </summary>
    private Vector2 PlanetCloseup(double delta)
    {
        float limit = CameraRig.MaxZoom; var want = Vector2.Zero;
        if (Player is { } p && _playerView is not null && !_jump.Running)
        {
            var sys = _sim.CurrentSystem;
            foreach (var pl in sys.Planets)
            {
                var pp = Uzay.Sim.World.Surveys.PlanetPos(sys, pl);
                float d = System.Numerics.Vector2.Distance(pp, p.Position);
                if (d > pl.Size * 1.5f + 3f) continue;
                limit = Mathf.Clamp(345f / (pl.Size * Units.PixelsPerUnit) * _camera.SizeScale, CameraRig.MaxZoom, 4.2f);
                // gezegenin tamamı ekrana sığsın: gezegen merkezi ekran merkezinden en çok ~150 px uzakta kalır
                var toPlanet = Units.ToPixels(pp) - _playerView.Position;
                float dScreen = Mathf.Max(1f, toPlanet.Length() * _camera.Zoom.X);
                float k = Mathf.SmoothStep(CameraRig.MaxZoom, CameraRig.MaxZoom * 1.5f, _camera.Zoom.X * _camera.SizeScale) * Mathf.Clamp(Mathf.Min(1f - 115f / dScreen, 0.34f * GetViewportRect().Size.Y / dScreen), 0f, 0.8f);   // gemi de ekranda kalır
                want = toPlanet * k;
                break;
            }
        }
        _camera.CloseLimit = limit;
        if (_planetZoomArg > 0f) { _pzT += delta; if (_pzT > 0.4) _camera.Goal(_planetZoomArg); }
        _planetShift = _planetShift.Lerp(want, 1f - Mathf.Exp(-3.5f * (float)delta));
        return _planetShift;
    }
}
