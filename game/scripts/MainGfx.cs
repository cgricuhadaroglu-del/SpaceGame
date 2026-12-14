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
    private readonly System.Collections.Generic.HashSet<int> _seenShips = new();
    private int _seenSystem = -1;
    private double _fireTick;

    private void InitGfx()
    {
        _gfx = new GfxDirector { Name = "Gfx" };
        AddChild(_gfx);
        _gpu = new GpuFx { Name = "GpuFx" };
        _gfx.AddChild(_gpu);
        _starLight = GetNodeOrNull<DirectionalLight2D>("StarLight");
        _ambient = GetNodeOrNull<CanvasModulate>("Ambient");
    }

    private void UpdateGfx(double delta, Rect2 cull)
    {
        if (_gfx is null || _sim is null) return;
        _gfx.Lights.Cull = cull.Grow(200);
        _gpu.Cull = cull.Grow(120);
        var cam = _camera.GlobalPosition;

        // yıldız ışığı (madde 7): ışık yıldızdan kameraya doğru gelir, rengi yıldız türünden. Uzak sistemde zayıflar.
        var star = Units.ToPixels(_sim.CurrentSystem.StarPosition);
        var sc = StarColor();
        if (_starLight is not null)
        {
            var dir = cam - star;
            if (dir.LengthSquared() < 1f) dir = new Vector2(1, 1);
            _starLight.Rotation = dir.Angle() - Mathf.Pi / 2f;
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

        // savaş olayları → ışık ve ısı dalgası
        foreach (var e in _sim.Events)
        {
            var pos = Units.ToPixels(e.Position);
            switch (e.Kind)
            {
                case CombatEventKind.Fired:
                    _gfx.Lights.Flash(pos, e.Type == DamageType.Energy ? CombatFx.WeaponColor(e.WeaponId) : new Color(1f, 0.75f, 0.4f), 1.1f, 70f, 0.1f);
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
                    _gfx.Lights.Flash(pos, new Color(1f, 0.55f, 0.22f), 2f, 200f, 0.6f);
                    _gfx.Post.Shock(pos, 80f, 0.45f, 0.4f);
                    break;
                case CombatEventKind.ShipDestroyed:
                {
                    float rad = e.Radius > 0 ? e.Radius * Units.PixelsPerUnit : 40f;
                    _gpu.Explosion(pos, rad, e.SizeClass);
                    _gfx.Lights.Flash(pos, new Color(1f, 0.6f, 0.28f), 3.2f, Mathf.Clamp(rad * 6f, 260f, 1400f), 1.1f + e.SizeClass * 0.15f);
                    _gfx.Post.Shock(pos, Mathf.Clamp(rad * 4f, 140f, 900f), 1f, 0.7f + e.SizeClass * 0.08f);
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
                    if ((i + (int)(_sim.Clock.SimSeconds * 3)) % 3 == 0) _gpu.Burst(GpuFx.Kind.Smoke, wp, 0.5f);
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
        if (_jump.Running) speed = 1f;
        else if (Player is { } ps) speed = Mathf.Clamp((ps.Velocity.Length() - 55f) / 40f, 0f, 0.25f);
        _gfx.Post.Speed = speed;
    }
}
