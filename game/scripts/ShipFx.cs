using System.Collections.Generic;
using Godot;
using Uzay.Sim;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;

namespace Uzay.Game;

/// <summary>
/// Gemi parçacıkları: motor izi (karar 454: sönen parçacık izi) ve hasara göre duman/kıvılcım (karar 455).
/// İz dünyada kalır (gemi ilerledikçe arkasında sönen çizgi), gemiyle birlikte dönmez. Duman normal karışımla,
/// iz ve kıvılcım toplamalı (additive) ışıkla çizilir. Gövde %65'in altına inince duman, %35'in altında kıvılcım başlar;
/// kopmuş her parça kendi yerinden tüter. Sıklık ve üst sınır VFX kalitesi ayarına bağlı (Settings.VfxScale / VfxCap; karar 398).
/// </summary>
public partial class ShipFx : Node2D
{
    private const float U = Units.PixelsPerUnit;
    public const int Max = 1600;

    private enum Kind { Trail, Smoke, Spark }

    private struct P
    {
        public Kind Kind;
        public Vector2 Pos, Vel;
        public float Age, Life, Size;
        public Color Color;
    }

    private readonly List<P> _ps = new();
    private readonly Dictionary<int, float> _acc = new();
    private readonly RandomNumberGenerator _rng = new() { Seed = 4242 };
    private Layer _under = null!, _smoke = null!, _glow = null!;

    private sealed partial class Layer : Node2D
    {
        public ShipFx Owner = null!;
        public System.Action<Layer> Paint = null!;
        public override void _Draw() => Paint(this);
    }

    public override void _Ready()
    {
        var add = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add, LightMode = CanvasItemMaterial.LightModeEnum.Unshaded };
        _under = new Layer { Owner = this, Paint = l => DrawKind(l, Kind.Trail), ZIndex = -1, Material = add };
        _smoke = new Layer { Owner = this, Paint = l => DrawKind(l, Kind.Smoke), ZIndex = 5, Material = new CanvasItemMaterial { LightMode = CanvasItemMaterial.LightModeEnum.Unshaded } };
        _glow = new Layer { Owner = this, Paint = l => DrawKind(l, Kind.Spark), ZIndex = 6, Material = add };
        AddChild(_under); AddChild(_smoke); AddChild(_glow);
    }

    public int Count => _ps.Count;

    /// <summary>Bu alanın dışındaki gemiler parçacık üretmez (görev 89; Main her kare ayarlar).</summary>
    public Rect2? Cull { get; set; }

    public void Step(Simulation sim, float alpha, float dt)
    {
        if (dt <= 0 || sim.Clock.Paused) { Redraw(); return; }
        foreach (var s in sim.Ships)
        {
            if (s.Destroyed) continue;
            var pos = Units.ToPixels(s.InterpolatedPosition(alpha));
            if (Cull is { } cr && !cr.HasPoint(pos)) continue;
            float ang = s.InterpolatedAngle(alpha);
            var fwd = Vector2.FromAngle(ang);
            var vel = new Vector2(s.Velocity.X, s.Velocity.Y) * U;
            var d = s.Design;
            float thrust = s.SpoolTime > 0.01f && s.Control.Thrust > 0 ? Mathf.Clamp(s.Throttle, 0f, 1f) : Mathf.Clamp(s.Control.Thrust, 0f, 1f);
            // --- motor izi
            if (thrust > 0.05f)
            {
                float a = _acc.GetValueOrDefault(s.Id * 3) + dt * 40f * thrust * Settings.VfxScale;
                while (a >= 1f)
                {
                    a -= 1f;
                    for (int i = 0; i < d.Parts.Count; i++)
                    {
                        var p = d.Parts[i];
                        if (p.Def.Category != PartCategory.Engine || !s.IsPartAlive(i)) continue;
                        var local = d.PartCenterLocal(i);
                        var back = new Vector2(local.X - p.W / 2f, local.Y) * U;
                        var wp = pos + back.Rotated(ang) + new Vector2(_rng.RandfRange(-1, 1), _rng.RandfRange(-1, 1));
                        // boyuta göre iz (görev 212): büyük gemide daha uzun ve kalın, küçük avcıda kısa ve sıcak
                        int cls = d.Hull.SizeClass;
                        // sanat turu v0.44: iz, motorun alev imzasından renk ve boy alır (iyon ince uzun mavi, Kül geniş sis, Sayıcı izsiz)
                        var fs = EmitView.FlameStyle(p.Def, s.Style ?? "");
                        if (fs.Len < 0.3f) continue;
                        // v0.61: iz de teknolojiye göre. Darbe motoru kesik topaklar bırakır, kimyasal kurum tüttürür,
                        // çekim sürücüsü iz bırakmaz, iyon ve meşale ince ve uzun ömürlü çizgi çeker.
                        var ek = EngineFx.Of(p.Def);
                        if (ek == EngineFx.Kind.Grav) continue;
                        float now = Time.GetTicksMsec() * 0.001f;
                        if (ek == EngineFx.Kind.Pulse && (now * 9f + i * 0.37f) % 1f > 0.45f) continue;
                        if (ek == EngineFx.Kind.Chemical && _rng.Randf() < 0.12f)
                            Spawn(new P { Kind = Kind.Smoke, Pos = wp - fwd * p.H * U * 0.8f, Vel = vel * 0.2f - fwd * 40f + new Vector2(_rng.RandfRange(-10, 10), _rng.RandfRange(-10, 10)), Life = 0.9f, Size = p.H * U * 0.16f, Color = new Color(0.3f, 0.27f, 0.25f) });
                        if (ek is EngineFx.Kind.Ion or EngineFx.Kind.Torch)
                        {
                            Spawn(new P { Kind = Kind.Trail, Pos = wp, Vel = vel * 0.05f - fwd * 20f, Life = (1.3f + 0.5f * thrust) * (0.8f + 0.25f * cls), Size = p.H * U * (ek == EngineFx.Kind.Ion ? 0.12f : 0.16f), Color = fs.Col.Lerp(Colors.White, 0.35f) });
                            continue;
                        }
                        Spawn(new P { Kind = Kind.Trail, Pos = wp, Vel = vel * 0.15f - fwd * (30f + 6f * cls) * fs.Len, Life = (0.55f + 0.25f * thrust) * (0.8f + 0.25f * cls) * Mathf.Lerp(0.8f, 1.5f, Mathf.Clamp(fs.Len - 0.6f, 0f, 1f)), Size = p.H * U * (0.28f + 0.04f * cls) * Mathf.Clamp(fs.Wid, 0.6f, 1.5f), Color = fs.Col.Lerp(Colors.White, 0.12f) });
                    }
                }
                _acc[s.Id * 3] = a;
            }
            // --- duman ve kıvılcım
            float hull = s.HullMax > 0 ? s.HullHp / s.HullMax : 1f;
            int lost = 0;
            for (int i = 0; i < d.Parts.Count; i++) if (!s.IsPartAlive(i)) lost++;
            float smokeRate = (hull < 0.65f ? (0.65f - hull) * 14f : 0f) + lost * 1.5f;
            float sparkRate = (hull < 0.35f ? 2.5f : 0f) + lost * 0.6f;
            float sa = _acc.GetValueOrDefault(s.Id * 3 + 1) + dt * smokeRate * Settings.VfxScale;
            while (sa >= 1f)
            {
                sa -= 1f;
                var at = RandomDamagePoint(s, d, lost);
                Spawn(new P { Kind = Kind.Smoke, Pos = pos + at.Rotated(ang), Vel = vel * 0.4f + new Vector2(_rng.RandfRange(-12, 12), _rng.RandfRange(-12, 12)), Life = 1.8f, Size = U * 0.55f, Color = new Color(0.55f, 0.52f, 0.5f) });
            }
            _acc[s.Id * 3 + 1] = sa;
            float ka = _acc.GetValueOrDefault(s.Id * 3 + 2) + dt * sparkRate * Settings.VfxScale;
            while (ka >= 1f)
            {
                ka -= 1f;
                var at = pos + RandomDamagePoint(s, d, lost).Rotated(ang);
                int n = _rng.RandiRange(3, 5);
                for (int k = 0; k < n; k++)
                    Spawn(new P { Kind = Kind.Spark, Pos = at, Vel = vel + Vector2.FromAngle(_rng.Randf() * Mathf.Tau) * _rng.RandfRange(50, 110), Life = _rng.RandfRange(0.2f, 0.4f), Size = 2f, Color = new Color(1f, 0.85f, 0.45f) });
            }
            _acc[s.Id * 3 + 2] = ka;
        }
        for (int i = _ps.Count - 1; i >= 0; i--)
        {
            var p = _ps[i];
            p.Age += dt;
            if (p.Age >= p.Life) { _ps.RemoveAt(i); continue; }
            p.Pos += p.Vel * dt;
            p.Vel *= p.Kind == Kind.Spark ? 0.96f : 0.985f;
            _ps[i] = p;
        }
        if (_acc.Count > 3000) _acc.Clear();
        Redraw();
    }

    /// <summary>Kopmuş parça varsa onun yeri, yoksa gövdede rastgele nokta (gemi yerel pikseli).</summary>
    private Vector2 RandomDamagePoint(Ship s, Uzay.Sim.Ships.ShipDesign d, int lost)
    {
        if (lost > 0 && _rng.Randf() < 0.7f)
        {
            int pick = _rng.RandiRange(0, lost - 1);
            for (int i = 0; i < d.Parts.Count; i++)
                if (!s.IsPartAlive(i) && pick-- == 0) { var c = d.PartCenterLocal(i); return new Vector2(c.X, c.Y) * U; }
        }
        float r = d.Radius * U * 0.6f;
        return new Vector2(_rng.RandfRange(-r, r), _rng.RandfRange(-r * 0.6f, r * 0.6f));
    }

    private void Spawn(P p)
    {
        while (_ps.Count >= Settings.VfxCap) _ps.RemoveAt(0);
        _ps.Add(p);
    }

    private void Redraw() { _under.QueueRedraw(); _smoke.QueueRedraw(); _glow.QueueRedraw(); }

    private void DrawKind(Layer l, Kind kind)
    {
        foreach (var p in _ps)
        {
            if (p.Kind != kind) continue;
            float t = p.Age / p.Life;
            switch (kind)
            {
                case Kind.Trail:
                {
                    // sanat turu 6: iz beyaza patlamasın. Yumuşak, düşük alfalı diskler; renk soğuyarak koyulaşır
                    var c = p.Color.Lerp(p.Color.Darkened(0.45f), t);
                    Glow.Disc(l, p.Pos, p.Size * (1.7f - 0.7f * t), new Color(c, 0.2f * (1f - t) * (1f - t)));
                    break;
                }
                case Kind.Smoke:
                    l.DrawCircle(p.Pos, p.Size * (1f + 1.6f * t), new Color(p.Color, 0.55f * (1f - t) * (1f - t)));
                    break;
                default:
                    l.DrawLine(p.Pos, p.Pos - p.Vel * 0.04f, new Color(p.Color, 1f - t), p.Size, true);
                    break;
            }
        }
    }
}
