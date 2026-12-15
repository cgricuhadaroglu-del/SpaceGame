using System.Collections.Generic;
using Godot;
using Uzay.Sim;
using Uzay.Sim.Combat;

namespace Uzay.Game;

/// <summary>
/// Mermiler, isabet kıvılcımı, kalkan dalgası, patlama ve hedef işareti (yer tutucu efektler,
/// karar 308, 427, 455). Toplamalı ve ışıktan bağımsız çizilir. Simülasyonu etkilemez.
/// </summary>
public partial class CombatFx : Node2D
{
    private const float U = Units.PixelsPerUnit;

    private struct Fx
    {
        public CombatEventKind Kind;
        public Vector2 Pos;
        public float Age, Life, Size;
        public Color Color;
        public Vector2[] Debris;
        public Vector2 Dir;
        public string Weapon;
        public bool Energy;
        // v0.65: namlu ateşi gemiye ve geri tepen namlu ucuna bağlı (Ship > 0 ise Pos her kare Local'dan hesaplanır)
        public int Ship, Part;
        public Vector2 Local;
        public float DirLocal;
        public bool Fixed;
    }

    /// <summary>v0.65: (gemi, parça) → namlu ucunun o anki geri tepme kayması (gemi yerel pikseli). Main bağlar; görünüm yoksa sıfır.</summary>
    public static System.Func<int, int, Vector2>? Recoil;

    /// <summary>Füze dumanı (görev 114): yerinde kalır, genişler, söner.</summary>
    /// <summary>Füzelerin geçmiş konumları: kıvrımlı iz (görev 114).</summary>
    private readonly Dictionary<Projectile, List<Vector2>> _trails = new();
    /// <summary>
    /// 14.12 kalite turu 2: GPU parçacıkları (GpuFx) patlama ve isabeti çizerken eski CPU katmanı aynı olayı İKİNCİ kez çiziyordu
    /// (üst üste binen diskler, halkalar, ışın demetleri = beyaz taşma). Yalın kipte CPU katmanı yalnız kısa bir sıcak çekirdek bırakır.
    /// </summary>
    private static bool Lean => GpuFx.Instance is not null && Gfx.Q >= 1;
    private float _puffTimer;

    private readonly List<Fx> _fx = new();

    /// <summary>Sanat turu 7: gemiye yapışan iz. İsabet noktasında kızgın metal (beyaz → turuncu → kor, 3-4 sn soğur),
    /// ateş eden namluda kısa kızıllık. Gemiyle birlikte döner; gemi yoksa silinir.</summary>
    private struct Scar { public int Ship, Part; public Vector2 Local; public float Age, Life, Size; public bool Barrel; public Color Tint; }
    private readonly List<Scar> _scars = new();

    private void AddScar(int shipId, Vector2 worldPx, float size, float life, bool barrel, Color tint, int part = -1)
    {
        if (Settings.VfxScale <= 0.3f || _sim?.FindShip(shipId) is not { } sh) return;
        if (_scars.Count > 260) _scars.RemoveAt(0);
        var center = Units.ToPixels(sh.Position);
        var local = (worldPx - center).Rotated(-sh.Angle);
        _scars.Add(new Scar { Ship = shipId, Part = part, Local = local, Life = life * _rng.RandfRange(0.85f, 1.15f), Size = size, Barrel = barrel, Tint = tint });
    }
    private readonly RandomNumberGenerator _rng = new() { Seed = 99 };
    private Simulation? _sim;
    private float _alpha;

    public int? MarkedTargetId { get; set; }
    /// <summary>Ekran dikdörtgeni (piksel, pay ile): dışındaki mermi, efekt ve duman çizilmez/üretilmez (görev 116).</summary>
    public Rect2 Cull { get; set; } = new(-1e6f, -1e6f, 2e6f, 2e6f);

    public override void _Ready()
    {
        Material = new CanvasItemMaterial
        {
            BlendMode = CanvasItemMaterial.BlendModeEnum.Add,
            LightMode = CanvasItemMaterial.LightModeEnum.Unshaded,
        };
        ZIndex = 10;
    }

    public void Sync(Simulation sim, float alpha, double delta)
    {
        _sim = sim;
        _alpha = alpha;
        float dt = sim.Clock.Paused ? 0f : (float)delta;

        foreach (var e in sim.Events) Spawn(e);

        for (int i = _fx.Count - 1; i >= 0; i--)
        {
            var f = _fx[i];
            f.Age += dt;
            if (f.Age >= f.Life) _fx.RemoveAt(i);
            else _fx[i] = f;
        }
        for (int i = _scars.Count - 1; i >= 0; i--)
        {
            var q = _scars[i];
            q.Age += dt;
            if (q.Age >= q.Life) _scars.RemoveAt(i); else _scars[i] = q;
        }
        UpdateTrails(sim, dt);
        QueueRedraw();
    }

    /// <summary>Silah kimliği → kademe (Main katalogdan doldurur). Namlu ateşi ve isabet kademeyle büyür (görev 328).</summary>
    public static Dictionary<string, int> Tiers { get; } = new();

    private void Spawn(CombatEvent e)
    {
        int before = _fx.Count;
        SpawnInner(e);
        if (e.Kind is not (CombatEventKind.Hit or CombatEventKind.Fired) || !Tiers.TryGetValue(e.WeaponId, out int tier) || tier <= 1) return;
        float tk = 1f + 0.18f * (tier - 1);
        for (int i = before; i < _fx.Count; i++) { var f = _fx[i]; f.Size *= tk; f.Life *= 1f + 0.08f * (tier - 1); _fx[i] = f; }
    }

    private void SpawnInner(CombatEvent e)
    {
        var pos = Units.ToPixels(e.Position);
        if (!Cull.HasPoint(pos)) return; // ekran dışı: efekt yok
        switch (e.Kind)
        {
            case CombatEventKind.Hit when e.WeaponId == "torpedo_launcher":
                // torpido (görev 191): büyük, iki aşamalı patlama + kalın duman
                _fx.Add(new Fx { Kind = e.Kind, Pos = pos, Life = 0.9f, Size = 62, Color = new Color(1f, 0.45f, 0.25f), Debris = Scatter(18, 130), Weapon = "boom" });
                _fx.Add(new Fx { Kind = e.Kind, Pos = pos, Age = -0.12f, Life = 0.6f, Size = 30, Color = new Color(1f, 0.85f, 0.6f), Weapon = "boom" });
                if (!Lean) AddSmoke(pos, 6, 34f, 1.6f);
                break;
            case CombatEventKind.Hit when e.WeaponId == "ion_cannon":
                // iyon isabeti: mavi elektrik patlaması (zikzak arklar çizimde)
                _fx.Add(new Fx { Kind = e.Kind, Pos = pos, Life = 0.45f, Size = 20, Color = WeaponColor(e.WeaponId), Weapon = "ion" });
                break;
            case CombatEventKind.Hit when e.WeaponId is "plasma_t4" or "turret_plasma" or "turret_nova" or "cannon_t3":
                // ağır kademe isabeti: büyük renkli patlama halkası + kıvılcım saçılması
                _fx.Add(new Fx { Kind = e.Kind, Pos = pos, Life = e.WeaponId == "turret_nova" ? 0.6f : 0.4f, Size = e.WeaponId == "turret_nova" ? 30 : 20,
                    Color = e.WeaponId == "cannon_t3" ? new Color(0.75f, 0.9f, 1f) : WeaponColor(e.WeaponId), Debris = Scatter(10, 110), Weapon = e.WeaponId });
                if (Settings.VfxScale > 0.5f) AddSmoke(pos, 2, 10f, 0.6f, null, e.WeaponId != "cannon_t3");
                break;
            case CombatEventKind.Hit when e.WeaponId is "sniper_cannon" or "sniper_t4":
                // keskin nişancı: tek sert çakma, geniş halka ve uzağa saçılan kıvılcım
                if (e.ShipId > 0) AddScar(e.ShipId, pos, 9f, 4f, false, new Color(1f, 0.7f, 0.3f));
                _fx.Add(new Fx { Kind = e.Kind, Pos = pos, Life = 0.45f, Size = 26, Color = e.WeaponId == "sniper_t4" ? new Color(0.7f, 0.9f, 1f) : new Color(1f, 0.85f, 0.55f), Debris = Scatter(14, 150), Weapon = "cannon_t3" });
                if (Settings.VfxScale > 0.5f) AddSmoke(pos, 2, 12f, 0.7f);
                break;
            case CombatEventKind.Hit when e.WeaponId is "gatling" or "gatling_t4" or "turret_gatling" or "scatter_cannon" or "scatter_t3":
                // sık küçük isabet: kısa kıvılcım, iz bırakmaz (yüzlerce isabet ekranı boğmasın)
                _fx.Add(new Fx { Kind = e.Kind, Pos = pos, Life = 0.16f, Size = 6, Color = new Color(1f, 0.85f, 0.5f), Debris = Scatter(3, 60), Weapon = e.WeaponId });
                break;
            case CombatEventKind.Hit when e.WeaponId is "thermal_lance" or "plasma_thrower":
                // eriyen metal: kalıcı akkor iz ve alevli duman
                if (e.ShipId > 0) AddScar(e.ShipId, pos, 8f, 5f, false, WeaponColor(e.WeaponId));
                _fx.Add(new Fx { Kind = e.Kind, Pos = pos, Life = 0.3f, Size = e.WeaponId == "thermal_lance" ? 15 : 9, Color = WeaponColor(e.WeaponId), Debris = Scatter(4, 50), Weapon = e.WeaponId });
                if (Settings.VfxScale > 0.5f && _rng.Randf() < (e.WeaponId == "thermal_lance" ? 1f : 0.25f)) AddSmoke(pos, 1, 9f, 0.6f, null, true);
                break;
            case CombatEventKind.Hit when e.Type == Uzay.Sim.Data.DamageType.Explosive:
                if (e.ShipId > 0) AddScar(e.ShipId, pos, 12f, 4.5f, false, new Color(1f, 0.5f, 0.2f));
                // füze isabeti: ateş topu + şok halkası + kıvılcım çizgileri + duman
                _fx.Add(new Fx { Kind = e.Kind, Pos = pos, Life = 0.55f, Size = 34, Color = new Color(1f, 0.55f, 0.2f), Debris = Scatter(10, 90), Weapon = "boom" });
                if (!Lean) AddSmoke(pos, 4, 26f, 1.1f);
                break;
            case CombatEventKind.Hit:
                if (e.ShipId > 0) AddScar(e.ShipId, pos, e.Type == Uzay.Sim.Data.DamageType.Energy ? 5f : 6.5f, 3.2f, false,
                    e.Type == Uzay.Sim.Data.DamageType.Energy ? WeaponColor(e.WeaponId) : new Color(1f, 0.6f, 0.25f));
                _fx.Add(new Fx { Kind = e.Kind, Pos = pos, Life = 0.28f, Size = 11, Color = e.Type == Uzay.Sim.Data.DamageType.Energy ? WeaponColor(e.WeaponId) : new Color(1f, 0.75f, 0.35f), Debris = Scatter(6, 70), Weapon = e.WeaponId });
                break;
            case CombatEventKind.ShieldBreak:
                // kalkan çöküşü (görev 334): genişleyen kırık camgöbeği halka + kıymıklar
                _fx.Add(new Fx { Kind = e.Kind, Pos = pos, Life = 0.6f, Size = Mathf.Max(30f, e.Radius * U * 1.2f), Color = new Color(0.45f, 0.9f, 1f), Debris = Scatter(14, 120) });
                break;
            case CombatEventKind.ShieldHit:
            {
                var dir = Vector2.Zero;
                if (_sim?.FindShip(e.ShipId) is { } sh) dir = (pos - Units.ToPixels(sh.Position)).Normalized();
                float rad = _sim?.FindShip(e.ShipId) is { } s2 ? s2.Design.Radius * U + 6f : 30f;
                _fx.Add(new Fx { Kind = e.Kind, Pos = pos, Life = 0.38f, Size = rad, Color = new Color(0.45f, 0.9f, 1f), Dir = dir });
                break;
            }
            case CombatEventKind.PartDestroyed:
                _fx.Add(new Fx { Kind = e.Kind, Pos = pos, Life = 0.7f, Size = 28, Color = new Color(1f, 0.6f, 0.25f), Debris = Scatter(12, 90), Weapon = "boom" });
                if (!Lean) AddSmoke(pos, 3, 20f, 1.4f);
                break;
            case CombatEventKind.HullBreak:
                // kare koptu: kıvılcım saçılması, levha kırıntısı ve duman
                _fx.Add(new Fx { Kind = CombatEventKind.PartDestroyed, Pos = pos, Life = 0.5f, Size = 16, Color = new Color(1f, 0.7f, 0.35f), Debris = Scatter(Lean ? 4 : 8, 70), Weapon = "boom" });
                if (!Lean) AddSmoke(pos, 2, 14f, 1.8f);
                break;
            case CombatEventKind.ChunkLost:
            {
                // gövdeden parça ayrıldı: kopma hattında patlama, bol kırıntı ve koyu duman
                float sz = Mathf.Clamp(e.Radius * U * 1.4f, 26f, 120f);
                _fx.Add(new Fx { Kind = CombatEventKind.PartDestroyed, Pos = pos, Life = 0.9f, Size = sz, Color = new Color(1f, 0.6f, 0.25f), Debris = Scatter(Lean ? 8 : 18, 110), Weapon = "boom" });
                AddSmoke(pos, Lean ? 2 : 5, sz * 0.8f, 2.4f);
                break;
            }
            case CombatEventKind.ShipDestroyed:
            {
                // boyuta göre patlama (görev 192): yarıçapla büyür; L ve üstü gemide gövde boyunca zincirleme ikincil patlamalar
                float rad = e.Radius > 0 ? e.Radius * U : 40f;
                int cls = e.Radius > 0 ? e.SizeClass : 2;
                float size = Mathf.Clamp(rad * 1.5f, 60f, 420f);
                int chain = Lean ? 0 : cls >= 3 ? 3 + (cls - 3) * 3 : 0;   // yalın kipte zincirleme patlamayı GpuFx.Explosion yapar
                float delay = chain * 0.16f;
                for (int k = 0; k < chain; k++)
                {
                    var off = Vector2.FromAngle(_rng.RandfRange(0, Mathf.Tau)) * _rng.RandfRange(0.2f, 0.9f) * rad;
                    _fx.Add(new Fx { Kind = e.Kind, Pos = pos + off, Age = -k * 0.16f, Life = 0.6f, Size = Mathf.Clamp(rad * 0.45f, 30f, 110f), Color = new Color(1f, 0.6f, 0.25f), Debris = Scatter(8, 90), Weapon = "boom" });
                    if (k % 2 == 0) AddSmoke(pos + off, 2, 26f, 1.6f);
                }
                _fx.Add(new Fx { Kind = e.Kind, Pos = pos, Age = -delay, Life = 1.5f + cls * 0.15f, Size = size, Color = new Color(1f, 0.55f, 0.2f), Debris = Scatter(28 + chain * 4, 150 + rad * 0.6f), Weapon = "boom" });
                if (!Lean) AddSmoke(pos, 8 + chain, Mathf.Max(50f, rad * 0.6f), 2.4f + cls * 0.3f);
                break;
            }
            case CombatEventKind.Fired:
            {
                // namlu ateşi (görev 113): atış yönünde koni + kinetikte küçük duman
                var dir = Vector2.Right;
                float ksize = 11f;
                var fx = new Fx { Kind = e.Kind, Pos = pos, Part = e.PartIndex };
                if (_sim?.FindShip(e.ShipId) is { } sh && e.PartIndex >= 0 && e.PartIndex < sh.Design.Parts.Count)
                {
                    var def = sh.Design.Parts[e.PartIndex].Def;
                    // v0.62: namlu alevi silahın ağırlığına göre (seri atan küçük, ağır top büyük)
                    ksize = def.FireRate >= 8f ? 6.5f : def.HasTag("heavy") || def.HasTag("sniper") || def.Width >= 3 ? 15f : def.HasTag("scatter") ? 13f : 11f;
                    bool tur = def.Category == Uzay.Sim.Data.PartCategory.Turret;
                    float ang = tur ? sh.TurretAngle[e.PartIndex] : sh.Angle + Mathf.DegToRad(sh.Design.Parts[e.PartIndex].Rot);
                    dir = Vector2.FromAngle(ang);
                    // v0.65: parlama geminin yerel çerçevesinde tutulur; çizimde geminin ara değerli konumu ve namlunun geri tepmesi eklenir
                    fx.Ship = e.ShipId; fx.Fixed = !tur; fx.DirLocal = ang - sh.Angle;
                    fx.Local = (pos - Units.ToPixels(sh.Position)).Rotated(-sh.Angle);
                }
                bool energy = e.Type == Uzay.Sim.Data.DamageType.Energy;
                if (!energy && e.ShipId > 0) AddScar(e.ShipId, pos - dir * 4f, 4.5f, 0.9f, true, new Color(1f, 0.45f, 0.18f), e.PartIndex);
                _fx.Add(fx with { Life = energy ? 0.16f : 0.14f, Size = energy ? 9 : ksize, Energy = energy, Color = energy ? WeaponColor(e.WeaponId) : new Color(1f, 0.85f, 0.5f), Dir = dir, Weapon = e.WeaponId });
                FireSmoke(e, pos, dir);
                break;
            }
        }
    }

    /// <summary>Silaha göre renk (karar 308: tür başına renk): lazer kırmızı, Orun mızrağı mor-camgöbeği.</summary>
    internal static Color WeaponColor(string weapon) => weapon switch
    {
        "void_lance" => new Color(0.55f, 0.75f, 1f),
        "pulse_laser" => new Color(0.3f, 1f, 0.85f),
        "pulse_laser_t4" => new Color(0.45f, 0.95f, 1f),
        "disruptor" => new Color(0.75f, 0.45f, 1f),
        "thermal_lance" => new Color(1f, 0.62f, 0.2f),
        "plasma_thrower" => new Color(0.5f, 0.72f, 1f),
        "ion_cannon" => new Color(0.4f, 0.75f, 1f),
        "point_defense" => new Color(1f, 0.9f, 0.5f),
        "laser_t2" => new Color(1f, 0.55f, 0.2f),
        "laser_t3" => new Color(1f, 0.3f, 0.75f),
        "plasma_t4" or "turret_plasma" => new Color(0.45f, 1f, 0.45f),
        "turret_nova" => new Color(1f, 0.82f, 0.3f),
        _ => new Color(1f, 0.32f, 0.28f),
    };

    /// <summary>
    /// v0.61 silah aileleri: her ailenin mermisi ayrı biçimde. Gatling kısa sık izli mermi, keskin nişancı uzun iğne + halka,
    /// saçma menzille sönen küçük kıvılcım, darbe lazeri kısa kalın cıvata, kalkan bozucu titreşen halka çifti,
    /// ısıl mızrak kalın akkor şerit, plazma püskürtücü büyüyerek sönen alev topağı. Çizdiyse true.
    /// </summary>
    private bool ArsenalShot(Projectile p, Vector2 pos, Vector2 dir, float tk, float time)
    {
        if (p.Gun is not { } g) return false;
        var side = dir.Orthogonal();
        float used = p.Life0 > 0 ? Mathf.Clamp(1f - p.Life / p.Life0, 0f, 1f) : 0f;
        if (g.HasTag("gatling"))
        {
            DrawLine(pos - dir * 16f * tk, pos, new Color(1f, 0.8f, 0.35f, 0.55f), 1.6f * tk);
            DrawLine(pos - dir * 7f * tk, pos, new Color(1f, 1f, 0.85f, 1f), 1.2f * tk);
            return true;
        }
        if (g.HasTag("sniper"))
        {
            bool gauss = p.Rail;
            var c = gauss ? new Color(0.6f, 0.85f, 1f) : new Color(1f, 0.78f, 0.4f);
            Glow.Streak(this, pos + dir * 8f, dir, 190f * tk, 12f, new Color(c, 0.4f));
            DrawLine(pos - dir * 120f * tk, pos, new Color(c, 0.45f), 1.6f);
            DrawLine(pos - dir * 46f * tk, pos, new Color(1f, 1f, 1f, 1f), 2f);
            for (int k = 1; k <= 3; k++)
                Glow.Shock(this, pos - dir * (26f * k) * tk, (5f + 3f * k) * (0.8f + 0.2f * tk), new Color(c.Lightened(0.3f), 0.55f / k));
            Glow.Disc(this, pos, 7f * tk, new Color(1f, 1f, 1f, 0.9f), Glow.Hot);
            return true;
        }
        if (g.HasTag("scatter"))
        {
            float a = 1f - 0.75f * used;
            DrawLine(pos - dir * 7f * tk, pos, new Color(1f, 0.6f, 0.25f, 0.7f * a), 2.2f * tk);
            DrawCircle(pos, 1.7f * tk, new Color(1f, 0.95f, 0.75f, a));
            return true;
        }
        if (g.HasTag("pulse") && p.Type == Uzay.Sim.Data.DamageType.Energy)
        {
            var c = WeaponColor(p.WeaponId);
            Glow.Streak(this, pos + dir * 5f, dir, 30f * tk, 20f * tk, new Color(c, 0.5f));
            DrawLine(pos - dir * 12f * tk, pos, new Color(c, 1f), 5f * tk);
            DrawLine(pos - dir * 10f * tk, pos - dir * 1f, new Color(1f, 1f, 1f, 1f), 2.2f * tk);
            Glow.Disc(this, pos, 6f * tk, new Color(1f, 1f, 1f, 0.6f), Glow.Hot);
            return true;
        }
        if (g.HasTag("disruptor"))
        {
            var c = WeaponColor("disruptor");
            float w = 6f + 2.5f * Mathf.Sin(time * 26f + p.GetHashCode());
            Glow.Disc(this, pos, 13f, new Color(c, 0.45f));
            for (int k = 0; k < 2; k++)
            {
                var o = pos - dir * (7f * k);
                DrawLine(o - side * w, o + side * w, new Color(c.Lightened(0.35f), 0.95f - 0.4f * k), 2f, true);
                DrawArc(o, w, dir.Angle() - 1.2f, dir.Angle() + 1.2f, 8, new Color(c, 0.8f - 0.3f * k), 1.6f, true);
            }
            DrawLine(pos - dir * 22f, pos - dir * 8f, new Color(c, 0.3f), 3f);
            return true;
        }
        if (g.HasTag("thermal"))
        {
            var c = WeaponColor("thermal_lance");
            Glow.Streak(this, pos + dir * 6f, dir, 64f, 26f, new Color(c, 0.5f));
            Glow.Streak(this, pos + dir * 4f, dir, 54f, 11f, new Color(1f, 0.85f, 0.55f, 0.95f), Glow.Hot);
            DrawLine(pos - dir * 34f, pos, new Color(1f, 1f, 0.92f, 1f), 3f);
            for (int k = 0; k < 2; k++)
            {
                float u = ((time * 5f + k * 0.5f + (p.GetHashCode() & 15) * 0.07f) % 1f + 1f) % 1f;
                DrawCircle(pos - dir * 30f * u + side * (k == 0 ? 1 : -1) * (3f + 7f * u), 1.4f * (1f - u) + 0.5f, new Color(1f, 0.7f, 0.3f, 1f - u));
            }
            return true;
        }
        if (g.HasTag("thrower"))
        {
            var c = WeaponColor("plasma_thrower");
            float r = 5f + 13f * used;
            float a = 1f - used * used;
            Glow.Disc(this, pos, r * 2.2f, new Color(c, 0.4f * a));
            Glow.Disc(this, pos, r * 1.2f, new Color(c.Lerp(new Color(0.8f, 0.5f, 1f), used), 0.75f * a));
            Glow.Disc(this, pos, r * 0.55f, new Color(1f, 1f, 1f, 0.85f * (1f - used)), Glow.Hot);
            return true;
        }
        return false;
    }

    /// <summary>v0.64: duman SmokeFx'te. Küçük boy (isabet) tek ince tutam, büyük boy patlama dumanı.</summary>
    private void AddSmoke(Vector2 at, int n, float size, float life, Vector2? push = null, bool fire = false)
    {
        if (size < 13f) SmokeFx.Damage(at, push ?? Vector2.Zero, size * 0.8f, fire);
        else SmokeFx.Blast(at, size * 0.9f, push);
    }

    private int _shotCount;

    /// <summary>
    /// Atış dumanı (v0.64): yalnız kinetik ve patlayıcı (enerji silahı duman çıkarmaz, v0.62 kuralı). Seri atan silah her atışta
    /// değil birkaç atışta bir tüter; ağır top namludan iri püskürtür ve mekanizmadan iki yana buhar verir; füze arkaya püskürtür.
    /// </summary>
    private void FireSmoke(CombatEvent e, Vector2 pos, Vector2 dir)
    {
        if (e.Type == Uzay.Sim.Data.DamageType.Energy || _sim?.FindShip(e.ShipId) is not { } sh || e.PartIndex < 0 || e.PartIndex >= sh.Design.Parts.Count) return;
        var def = sh.Design.Parts[e.PartIndex].Def;
        if (def.HasTag("pd")) return;
        var sv = new Vector2(sh.Velocity.X, sh.Velocity.Y) * U;
        _shotCount++;
        if (e.Type == Uzay.Sim.Data.DamageType.Explosive && !def.HasTag("kor"))
        {
            // geri püskürme: tüpün arkasından
            if (def.Category != Uzay.Sim.Data.PartCategory.Turret && !(def.Width >= 3 && def.Height >= 3))
                SmokeFx.Vent(pos - dir * def.Width * U, -dir, sv, U * 0.32f, new Color(0.8f, 0.78f, 0.74f));
            return;
        }
        bool heavy = def.HasTag("heavy") || def.HasTag("sniper") || def.HasTag("kor") || def.Width >= 3;
        int every = def.FireRate >= 8f ? 6 : def.FireRate >= 3f ? 2 : 1;
        if (_shotCount % every != 0) return;
        SmokeFx.Muzzle(pos, dir, sv, heavy ? 1f : def.HasTag("scatter") ? 0.7f : def.FireRate >= 8f ? 0.15f : 0.4f);
        if (heavy && def.Category != Uzay.Sim.Data.PartCategory.Turret)
        {
            var breech = pos - dir * def.Width * U * 0.75f; var side = new Vector2(-dir.Y, dir.X);
            SmokeFx.Vent(breech + side * def.Height * U * 0.4f, side, sv, U * 0.26f);
            SmokeFx.Vent(breech - side * def.Height * U * 0.4f, -side, sv, U * 0.26f);
        }
    }

    private void UpdateTrails(Simulation sim, float dt)
    {
        var alive = new HashSet<Projectile>();
        _puffTimer += dt;
        bool emit = _puffTimer > 0.04f;
        if (emit) _puffTimer = 0;
        foreach (var p in sim.Projectiles)
        {
            if (p.Type != Uzay.Sim.Data.DamageType.Explosive) continue;
            var px = Units.ToPixels(p.Position);
            if (!Cull.HasPoint(px)) continue;
            alive.Add(p);
            if (!_trails.TryGetValue(p, out var list)) _trails[p] = list = new List<Vector2>();
            if (dt > 0 && (list.Count == 0 || list[^1].DistanceTo(px) > 4f)) list.Add(px);
            if (list.Count > 26) list.RemoveAt(0);
            if (emit && dt > 0)
            {
                var dir = new Vector2(p.Velocity.X, p.Velocity.Y).Normalized();
                SmokeFx.Trail(px - dir * 10f, -dir * 6f, 5f);
            }
        }
        foreach (var k in new List<Projectile>(_trails.Keys)) if (!alive.Contains(k)) _trails.Remove(k);
    }

    private Vector2[] Scatter(int n, float speed)
    {
        n = Mathf.Max(2, Mathf.RoundToInt(n * Settings.VfxScale)); // VFX kalitesi (karar 398)
        var v = new Vector2[n];
        for (int i = 0; i < n; i++) v[i] = Vector2.FromAngle(_rng.RandfRange(0, Mathf.Tau)) * _rng.RandfRange(speed * 0.3f, speed);
        return v;
    }

    public override void _Draw()
    {
        if (_sim is null) return;


        // Füze izleri: kıvrımlı, uca doğru sıcaklaşan şerit (görev 114)
        foreach (var (pr, list) in _trails)
        {
            if (list.Count < 2) continue;
            for (int i = 1; i < list.Count; i++)
            {
                float k = i / (float)list.Count;
                DrawLine(list[i - 1], list[i], new Color(1f, 0.55f + 0.3f * k, 0.25f, 0.08f + 0.35f * k), 2f + 4f * k);
            }
        }

        DrawScars();

        // Mermiler (görev 113): parlak çekirdek + yumuşak hale + iz
        float time = (float)Time.GetTicksMsec() / 1000f;
        bool far = (GetViewport()?.GetCamera2D()?.Zoom.X ?? 1f) < 0.42f;
        foreach (var p in _sim.Projectiles)
        {
            var pos = Units.ToPixels(p.InterpolatedPosition(_alpha));
            if (!Cull.HasPoint(pos)) continue;
            var dir = new Vector2(p.Velocity.X, p.Velocity.Y).Normalized();
            // kademe görseli (görev 327-328): T1 = 1, her kademe %18 daha iri; T3+ kademe renginde dış hale, T4+ kıvılcım kuyruğu
            float tk = 1f + 0.18f * (Mathf.Clamp(p.Tier, 1, 5) - 1);
            var wc = p.Type == Uzay.Sim.Data.DamageType.Energy || p.Ion || p.Plasma || p.Nova ? WeaponColor(p.WeaponId) : p.Type == Uzay.Sim.Data.DamageType.Explosive ? new Color(1f, 0.5f, 0.2f) : new Color(1f, 0.7f, 0.3f);
            if (far) tk *= 1.5f;   // uzak zum: hale ve süs yok, çekirdek iri (nokta olarak seçilsin)
            bool bolt = p.Type == Uzay.Sim.Data.DamageType.Energy || p.Ion || p.Plasma || p.Nova || p.Rail;
            // v0.62: yumuşak hale yalnız enerji atımında; kinetik mermi metal gövde olarak okunur
            if (Settings.VfxScale > 0.3f && !far && (bolt || p.Type == Uzay.Sim.Data.DamageType.Explosive)) Glow.Disc(this, pos, 10f * tk, new Color(wc, 0.22f));
            if (p.Tier >= 3 && Settings.VfxScale > 0.3f && !far)
            {
                var tc = ResearchPanel.TierColor(p.Tier);
                DrawCircle(pos, 7f * tk, new Color(tc, 0.12f));
                if (p.Tier >= 4)
                    for (int k = 0; k < p.Tier - 2; k++)
                    {
                        float u = (time * 3f + k * 0.37f + (p.GetHashCode() & 7) * 0.1f) % 1f;
                        DrawCircle(pos - dir * (10f + 30f * u) * tk + dir.Orthogonal() * Mathf.Sin(time * 25f + k) * 4f, 2f * (1 - u) + 0.6f, new Color(tc.Lightened(0.3f), 0.8f * (1 - u)));
                    }
            }
            if (ArsenalShot(p, pos, dir, tk, time)) continue;
            if (p.WeaponId == "torpedo_launcher")
            {
                // torpido (görev 191): kalın gövde, nabız gibi atan kırmızı-beyaz çekirdek, geniş sıcak hale
                float pl = 0.7f + 0.3f * Mathf.Sin(time * 14f + p.GetHashCode());
                Glow.Disc(this, pos, 26f * pl, new Color(1f, 0.35f, 0.25f, 0.55f));
                Glow.Streak(this, pos - dir * 14f, dir, 60f * pl, 16f, new Color(1f, 0.6f, 0.3f, 0.7f), Glow.Hot);
                DrawLine(pos - dir * 14f, pos + dir * 5f, Paper.InkDark, 9f);
                DrawLine(pos - dir * 13f, pos + dir * 4f, new Color(0.55f, 0.55f, 0.6f), 6f);
                DrawCircle(pos + dir * 5f, 4f * pl, new Color(1f, 0.4f, 0.3f));
                DrawCircle(pos + dir * 5f, 2f, new Color(1f, 1f, 0.9f));
                var tb = pos - dir * 14f;
                var ts = dir.Orthogonal();
                DrawColoredPolygon(new[] { tb + ts * 4f, tb - ts * 4f, tb - dir * 22f * pl }, new Color(1f, 0.55f, 0.25f, 0.8f));
            }
            else if (p.Ion || p.WeaponId == "ion_cannon")
            {
                // iyon: titreyen mavi küre + çevresinde küçük arklar
                var c = WeaponColor("ion_cannon");
                DrawLine(pos - dir * 18f, pos, new Color(c, 0.25f), 8f);
                Glow.Disc(this, pos, 14f, new Color(c, 0.6f));
                DrawCircle(pos, 3.5f, new Color(0.85f, 0.95f, 1f));
                for (int k = 0; k < 3; k++)
                {
                    var a0 = pos + Vector2.FromAngle(time * 20f + k * 2.1f) * 3f;
                    DrawLine(a0, a0 + Vector2.FromAngle(time * 31f + k * 1.7f) * 8f, new Color(0.7f, 0.9f, 1f, 0.8f), 1.2f);
                }
            }
            else if (p.Plasma || p.Nova)
            {
                // plazma (T4) yeşil, nova (T5) altın: dalgalanan sıcak küre + uzun soluk kuyruk + kıvılcımlar
                bool nova = p.Nova;
                var c = nova ? WeaponColor("turret_nova") : WeaponColor("plasma_t4");
                float r = (nova ? 9f : 6.5f) * (0.85f + 0.1f * (p.Tier - 4)) * (0.85f + 0.15f * Mathf.Sin(time * 30f + p.GetHashCode()));
                DrawLine(pos - dir * (nova ? 40f : 28f), pos, new Color(c, 0.18f), r * 1.6f);
                DrawLine(pos - dir * (nova ? 26f : 18f), pos, new Color(c, 0.45f), r * 0.8f);
                Glow.Disc(this, pos, r * 3.2f, new Color(c, 0.55f));
                Glow.Streak(this, pos, dir, (nova ? 70f : 48f), r * 2.6f, new Color(c, 0.4f));
                DrawCircle(pos, r, new Color(c, 0.85f));
                DrawCircle(pos, r * 0.45f, new Color(1f, 1f, 0.92f));
                for (int k = 0; k < (nova ? 4 : 2); k++)
                {
                    var a0 = pos + Vector2.FromAngle(time * 17f + k * 1.9f) * r;
                    DrawLine(a0, a0 + Vector2.FromAngle(time * 23f + k * 2.3f) * r * 0.9f, new Color(c.Lightened(0.4f), 0.8f), 1.3f);
                }
            }
            else if (p.Rail)
            {
                // ray topu (T3): çok uzun, ince, beyaz-mavi iz; çekirdek parlak
                Glow.Streak(this, pos + dir * 6f, dir, 110f, 16f, new Color(0.55f, 0.8f, 1f, 0.5f));
                DrawLine(pos - dir * 48f, pos, new Color(0.75f, 0.9f, 1f, 0.6f), 2.4f);
                DrawLine(pos - dir * 20f, pos, new Color(1f, 1f, 1f, 0.95f), 1.4f);
                DrawCircle(pos, 3.5f, new Color(0.85f, 0.95f, 1f));
            }
            else if (p.WeaponId == "point_defense")
            {
                // nokta savunma izli mermisi: ince, kısa, parlak sarı çizgi
                DrawLine(pos - dir * 12f, pos, new Color(1f, 0.9f, 0.5f, 0.9f), 1.4f);
                DrawCircle(pos, 1.6f, new Color(1f, 1f, 0.85f));
            }
            else if (p.Type == Uzay.Sim.Data.DamageType.Explosive)
            {
                // füze gövdesi + titrek alev konisi
                float fl = 0.8f + 0.2f * Mathf.Sin(time * 50f + p.GetHashCode());
                var back = pos - dir * 9f;
                var side = dir.Orthogonal();
                DrawColoredPolygon(new[] { back + side * 3.5f * tk, back - side * 3.5f * tk, back - dir * 16f * fl * tk }, new Color(1f, 0.6f, 0.2f, 0.85f));
                DrawColoredPolygon(new[] { back + side * 2f, back - side * 2f, back - dir * 9f * fl }, new Color(1f, 0.95f, 0.7f, 0.95f));
                Glow.Disc(this, back - dir * 4f, 16f * tk, new Color(1f, 0.55f, 0.2f, 0.6f));
                Glow.Streak(this, back, dir, 34f * fl * tk, 10f * tk, new Color(1f, 0.8f, 0.45f, 0.8f), Glow.Hot);
                DrawLine(pos - dir * 9f, pos + dir * 3f, Paper.InkDark, 6f);
                DrawLine(pos - dir * 8f, pos + dir * 2f, new Color(0.85f, 0.85f, 0.8f), 3.6f);
                DrawCircle(pos + dir * 3f, 2f, new Color(0.85f, 0.35f, 0.23f));
            }
            else if (p.Type == Uzay.Sim.Data.DamageType.Energy)
            {
                // lazer: geniş yumuşak hale, renkli orta, beyaz çekirdek
                var c = WeaponColor(p.WeaponId);
                float len = (p.WeaponId == "void_lance" ? 34f : p.WeaponId == "laser_t3" ? 40f : p.WeaponId == "laser_t2" ? 30f : 26f) * (0.8f + 0.2f * tk);
                Glow.Streak(this, pos + dir * 4f, dir, len * 1.7f, 22f * tk, new Color(c, 0.45f));
                Glow.Streak(this, pos + dir * 2f, dir, len * 1.15f, 9f * tk, new Color(c, 0.95f), Glow.Hot);
                DrawLine(pos - dir * (len * 0.7f), pos, new Color(1f, 0.95f, 0.92f, 1f), 1.6f * tk);
                DrawCircle(pos, 4.5f * tk, new Color(c, 0.5f));
                DrawCircle(pos, 2f * tk, new Color(1, 1, 1, 0.95f));
            }
            else
            {
                // v0.62 kinetik: dünyevi mermi. Koyu konturlu pirinç gövde, bakır burun, dipte küçük izli mermi koru ve ince sönük iz
                bool flak = p.WeaponId is "flak_cannon" or "flak_t3" or "reef_turret";
                float len = (flak ? 5f : 8f) * tk, w = (flak ? 3.4f : 2.8f) * tk;
                if (far) { DrawLine(pos - dir * 10f * tk, pos, new Color(1f, 0.75f, 0.4f, 0.8f), 2f * tk); DrawCircle(pos, 2.2f * tk, new Color(1f, 0.95f, 0.75f)); continue; }
                var sd = dir.Orthogonal();
                DrawLine(pos - dir * len * 3.2f, pos - dir * len, new Color(1f, 0.62f, 0.3f, 0.28f), 1.4f * tk);      // iz
                Glow.Disc(this, pos - dir * len, 3.4f * tk, new Color(1f, 0.6f, 0.25f, 0.7f));                       // dipteki kor
                DrawLine(pos - dir * (len + 0.8f), pos + dir * 1.6f, new Color(0.08f, 0.07f, 0.06f), w + 1.6f);
                DrawLine(pos - dir * len, pos - dir * len * 0.2f, new Color(0.74f, 0.58f, 0.26f), w);                // pirinç gövde
                DrawLine(pos - dir * len * 0.2f, pos + dir * 1f, new Color(0.62f, 0.36f, 0.2f), w * 0.8f);           // bakır burun
                DrawLine(pos - dir * len - sd * w * 0.22f, pos - sd * w * 0.22f, new Color(1f, 0.92f, 0.65f, 0.8f), Mathf.Max(0.8f, w * 0.22f));
            }
        }

        foreach (var f0 in _fx)
        {
            var f = f0;
            if (f.Age < 0) continue; // gecikmeli (zincirleme) patlama henüz başlamadı
            float t = f.Age / f.Life;
            var c = f.Color;
            switch (f.Kind)
            {
                case CombatEventKind.ShieldBreak:
                {
                    float a = 1 - t, r = f.Size * (0.8f + 0.5f * t);
                    for (int q = 0; q < 8; q++)
                    {
                        float a0 = q * Mathf.Tau / 8 + t * 0.6f;
                        DrawArc(f.Pos, r + (q % 2) * 4f * t, a0, a0 + 0.55f, 8, new Color(c, 0.9f * a), 3f, true);
                    }
                    if (f.Debris is { } sh)
                        foreach (var d in sh) DrawLine(f.Pos + d * t * 0.6f, f.Pos + d * t * 0.6f + d.Normalized() * 6f, new Color(0.8f, 1f, 1f, a), 2f);
                    break;
                }
                case CombatEventKind.ShieldHit:
                {
                    // kalkan dalgası (görev 115): gemi çevresinde isabet tarafında parlayan yay + yerinde halka
                    float a = 1 - t;
                    if (f.Dir != Vector2.Zero)
                    {
                        var center = f.Pos - f.Dir * f.Size;
                        float ang = f.Dir.Angle();
                        float spread = 0.5f + 0.6f * t;
                        // 14.12 kalite turu: isabet noktası parlar, enerji kalkan yüzeyi boyunca iki yana DALGA olarak yayılır
                        // (önce sıkı parlak yay, ardından uzaklaşan ve incelen iki dalga cephesi); dolgu yok, yalnız çizgi.
                        float e = 1f - (1f - t) * (1f - t);                              // ease-out
                        float core = 0.22f + 0.2f * e;
                        float ca = Mathf.Max(0f, 1f - t * 2.2f);
                        if (ca > 0f) DrawArc(center, f.Size, ang - core, ang + core, 14, new Color(c.Lightened(0.5f), 0.95f * ca), 3.2f, true);
                        for (int w = 0; w < 2; w++)
                        {
                            float off = (0.25f + 1.15f * e) * (1f - 0.35f * w);
                            float len = 0.2f * (1f - 0.5f * t);
                            float wa = a * (w == 0 ? 0.8f : 0.4f);
                            DrawArc(center, f.Size, ang + off - len, ang + off, 8, new Color(c, wa), 2.4f - 1.2f * t, true);
                            DrawArc(center, f.Size, ang - off, ang - off + len, 8, new Color(c, wa), 2.4f - 1.2f * t, true);
                        }
                        DrawArc(center, f.Size, ang - spread, ang + spread, 20, new Color(c, 0.22f * a), 1.5f, true);
                    }
                    Glow.Disc(this, f.Pos, 9f * Mathf.Max(0f, 1f - t * 2.5f), new Color(0.75f, 0.97f, 1f, 0.9f * a));
                    break;
                }
                case CombatEventKind.Fired:
                {
                    // v0.65: parlama kayan namlu ucunu izler (gemi ilerler, namlu geri teper; ışık yerinde kalmaz)
                    if (f.Ship > 0 && _sim?.FindShip(f.Ship) is { } fs)
                    {
                        float fa0 = fs.InterpolatedAngle(_alpha);
                        f.Pos = Units.ToPixels(fs.InterpolatedPosition(_alpha)) + (f.Local + (Recoil?.Invoke(f.Ship, f.Part) ?? Vector2.Zero)).Rotated(fa0);
                        if (f.Fixed) f.Dir = Vector2.FromAngle(fa0 + f.DirLocal);
                    }
                    // sanat turu 6: namlu ateşi iki evreli. İlk üçte bir: beyaz patlama + yıldız kolları; sonra renkli dil söner, halka açılır.
                    float a = 1 - t, a2 = a * a;
                    var side = f.Dir.Orthogonal();
                    bool energy = f.Energy;
                    if (f.Energy)
                    {
                        // v0.62 enerji atımı: alev dili yok. Mercekte beyaz parlama, ince ışın iğnesi ve açılan halka
                        Glow.Disc(this, f.Pos, f.Size * 2.6f, new Color(c, 0.3f * a));
                        Glow.Disc(this, f.Pos, f.Size * 1.2f * a, new Color(1f, 1f, 1f, a), Glow.Hot);
                        Glow.Streak(this, f.Pos + f.Dir * f.Size * 3.2f, f.Dir, f.Size * 4.5f, f.Size * 0.45f, new Color(c.Lightened(0.4f), 0.9f * a2), Glow.Hot);
                        Glow.Streak(this, f.Pos + side * f.Size * 1.6f, side, f.Size * 3.2f, f.Size * 0.16f, new Color(c.Lightened(0.5f), 0.7f * a2), Glow.Hot);
                        Glow.Shock(this, f.Pos + f.Dir * f.Size * 0.4f, f.Size * (0.6f + 2.2f * t), new Color(c, 0.6f * a));
                        break;
                    }
                    float L = f.Size * (2.6f + 1.2f * (1 - t));
                    Glow.Disc(this, f.Pos + f.Dir * f.Size * 0.6f, f.Size * 2.8f, new Color(c, 0.18f * a));       // gövdeye vuran ışık
                    Glow.Streak(this, f.Pos + f.Dir * L * 1.4f, f.Dir, L * 1.7f, f.Size * 1.5f, new Color(c, 0.75f * a));
                    Glow.Streak(this, f.Pos + f.Dir * L, f.Dir, L * 1.1f, f.Size * 0.8f, new Color(c.Lightened(0.45f), 0.95f * a), Glow.Hot);
                    // yan püskürme (namlu freni): iki kısa çapraz dil
                    foreach (float sg in new[] { 1f, -1f })
                    {
                        var sd = (side * sg + f.Dir * 0.55f).Normalized();
                        Glow.Streak(this, f.Pos + sd * f.Size * 1.5f, sd, f.Size * 1.6f, f.Size * 0.5f, new Color(c.Lightened(0.25f), 0.8f * a2), Glow.Hot);
                    }
                    if (t < 0.25f)
                    {
                        float fa = 1 - t / 0.25f;
                        Glow.Disc(this, f.Pos + f.Dir * f.Size * 0.5f, f.Size * 1.5f, new Color(1f, 1f, 0.92f, fa), Glow.Hot);
                        if (f.Size >= 9f) Glow.Streak(this, f.Pos + side * f.Size * 1.5f, side, f.Size * 3f, f.Size * 0.22f, new Color(1f, 1f, 0.9f, 0.6f * fa), Glow.Hot);
                    }
                    if (!energy)
                        for (int k = 0; k < 3; k++)   // kinetik: namludan saçılan kıvılcımlar
                        {
                            var sdir = (f.Dir + side * (k - 1) * 0.45f).Normalized();
                            var sp = f.Pos + sdir * f.Size * (1.5f + 5f * t + k * 0.6f);
                            DrawLine(sp, sp - sdir * 4f, new Color(1f, 0.85f, 0.45f, a), 1.5f);
                        }
                    break;
                }
                default:
                {
                    // ateş topu + şok halkası + kıvılcım çizgileri
                    float r = f.Size * (0.4f + 0.8f * Mathf.Sqrt(t));
                    float a = 1 - t;
                    // katmanlı ateş topu: geniş soluk ışık, renkli gövde (dalgalı loblar), sıcak çekirdek
                    bool lean = Lean;
                    if (lean)
                    {
                        if (f.Weapon == "boom") Glow.Disc(this, f.Pos, Mathf.Min(r * 1.5f, 120f), new Color(c, 0.14f * a * a));
                        else if (t < 0.3f) Glow.Disc(this, f.Pos, Mathf.Min(f.Size * 0.75f, 10f), new Color(c.Lightened(0.55f), 0.9f * (1f - t / 0.3f)), Glow.Hot);   // küçük sıcak çekirdek (büyük silahta da top olmaz)
                    }
                    if (!lean) Glow.Disc(this, f.Pos, r * 2.4f, new Color(c, 0.35f * a));
                    if (!lean) Glow.Disc(this, f.Pos, r * 1.25f, new Color(c, 0.8f * a), Glow.Hot);
                    for (int lb = 0; lb < 5 && f.Size > 18f && !lean; lb++)
                    {
                        float la = lb * 1.257f + f.Pos.X * 0.01f;
                        Glow.Disc(this, f.Pos + Vector2.FromAngle(la) * r * 0.55f, r * (0.55f + 0.12f * Mathf.Sin(la * 3f)), new Color(c.Lightened(0.15f), 0.5f * a), Glow.Hot);
                    }
                    if (!lean) Glow.Disc(this, f.Pos, r * 0.55f * (1f - 0.5f * t), new Color(1f, 1f, 0.9f, 0.95f * a), Glow.Hot);
                    if (!lean && f.Kind == CombatEventKind.Hit && f.Weapon != "boom" && f.Size < 18f)
                    {
                        // küçük isabet: ince kıvılcım halkası + kısa beyaz parlama (her mermi vuruşu hissedilsin)
                        Glow.Shock(this, f.Pos, f.Size * (0.6f + 2.4f * t), new Color(c.Lightened(0.2f), 0.75f * a * a));
                        if (t < 0.25f) Glow.Disc(this, f.Pos, f.Size * 2.2f, new Color(1f, 1f, 0.92f, 0.7f * (1 - t / 0.25f)), Glow.Hot);
                    }
                    if (f.Weapon == "ion")
                    {
                        // elektrik arkları: her karede yeniden dağılan zikzaklar
                        for (int k = 0; k < 5; k++)
                        {
                            var p0 = f.Pos;
                            float ang = _rng.RandfRange(0, Mathf.Tau);
                            for (int j = 0; j < 4; j++)
                            {
                                var p1 = p0 + Vector2.FromAngle(ang + _rng.RandfRange(-0.9f, 0.9f)) * f.Size * 0.45f * (0.5f + t);
                                DrawLine(p0, p1, new Color(0.75f, 0.9f, 1f, a), 1.6f);
                                p0 = p1;
                            }
                        }
                    }
                    if (!lean && f.Weapon == "boom")
                    {
                        float sr = f.Size * (0.3f + 1.6f * t);
                        Glow.Shock(this, f.Pos, sr * 1.15f, new Color(1f, 0.85f, 0.6f, 0.8f * a * a));
                        if (t < 0.15f) Glow.Disc(this, f.Pos, f.Size * 2.6f, new Color(1, 1, 0.95f, 0.85f * (1 - t / 0.15f)));
                        if (f.Size >= 28f && Settings.VfxScale > 0.3f)
                        {
                            // sanat turu v0.44: ikinci, gecikmeli ince şok halkası + yatay mercek parlaması + dönen ışık huzmeleri (büyük patlamalar okunur olsun)
                            if (t > 0.12f) Glow.Shock(this, f.Pos, f.Size * (0.2f + 2.3f * (t - 0.12f)), new Color(1f, 0.6f, 0.35f, 0.45f * a * a));
                            if (t < 0.35f)
                            {
                                float fa = 1 - t / 0.35f;
                                Glow.Streak(this, f.Pos + Vector2.Right * f.Size * 2.2f, Vector2.Right, f.Size * 4.4f, f.Size * 0.22f, new Color(1f, 0.92f, 0.8f, 0.75f * fa), Glow.Hot);
                                int rays = f.Size > 80f ? 7 : 4;
                                for (int ry = 0; ry < rays; ry++)
                                {
                                    var rd = Vector2.FromAngle(ry * Mathf.Tau / rays + f.Pos.Y * 0.013f + t * 0.6f);
                                    float rl = f.Size * (1.1f + 0.5f * Mathf.Sin(ry * 2.4f)) * (0.6f + t * 2f);
                                    Glow.Streak(this, f.Pos + rd * rl, rd, rl, f.Size * 0.16f, new Color(1f, 0.8f, 0.5f, 0.5f * fa), Glow.Hot);
                                }
                            }
                        }
                    }
                    if (!lean && f.Debris is not null)
                        foreach (var d in f.Debris)
                        {
                            // kıvılcım yavaşlar ve soğur: beyaz-sarı → turuncu → kor kırmızısı
                            var p0 = f.Pos + d * f.Age * (1f - 0.35f * t);
                            var sc = t < 0.3f ? new Color(1f, 0.97f, 0.8f) : t < 0.65f ? new Color(1f, 0.7f, 0.3f) : new Color(0.95f, 0.35f, 0.18f);
                            DrawLine(p0, p0 - d * 0.09f * (1f - 0.5f * t), new Color(sc, a), 1.8f);
                            Glow.Disc(this, p0, 5f, new Color(sc, 0.7f * a));
                        }
                    break;
                }
            }
        }

        DrawMining();

        // Hedef işareti (köşe parantezleri)
        if (MarkedTargetId is int id && _sim.FindShip(id) is { } target)
        {
            var center = Units.ToPixels(target.InterpolatedPosition(_alpha));
            float r = target.Design.Radius * U + 8f;
            var col = new Color(1f, 0.35f, 0.3f, 0.9f);
            for (int k = 0; k < 4; k++)
            {
                var corner = center + new Vector2(k % 2 == 0 ? -r : r, k < 2 ? -r : r);
                var sx = new Vector2(k % 2 == 0 ? 10 : -10, 0);
                var sy = new Vector2(0, k < 2 ? 10 : -10);
                DrawLine(corner, corner + sx, col, 2f);
                DrawLine(corner, corner + sy, col, 2f);
            }
        }
    }

    private void DrawScars()
    {
        if (_scars.Count == 0 || _sim is null) return;
        int lastId = -1; Uzay.Sim.Flight.Ship? sh = null; Vector2 c = default; float ang = 0;
        foreach (var q in _scars)
        {
            if (q.Ship != lastId)
            {
                lastId = q.Ship; sh = _sim.FindShip(q.Ship);
                if (sh is not null) { c = Units.ToPixels(sh.InterpolatedPosition(_alpha)); ang = sh.InterpolatedAngle(_alpha); }
            }
            if (sh is null) continue;
            var p = c + (q.Barrel && q.Part >= 0 && Recoil is { } rc ? q.Local + rc(q.Ship, q.Part) : q.Local).Rotated(ang);
            if (!Cull.HasPoint(p)) continue;
            float t = q.Age / q.Life, a = 1 - t;
            if (q.Barrel)
            {
                // namlu kızıllığı: atıştan sonra kısa süre kor rengi, toplamalı
                Glow.Disc(this, p, q.Size * 2.2f, new Color(q.Tint, 0.55f * a * a));
                continue;
            }
            // kızgın metal: ilk anlar beyaz-sarı çekirdek, sonra turuncu, sonunda koyu kor; titrek
            float fl = 0.85f + 0.15f * Mathf.Sin(q.Age * 23f + q.Local.X);
            var hot = t < 0.15f ? new Color(1f, 0.95f, 0.8f) : t < 0.5f ? new Color(1f, 0.62f, 0.25f) : new Color(0.85f, 0.25f, 0.12f);
            Glow.Disc(this, p, q.Size * 2.6f * fl, new Color(q.Tint, 0.28f * a));
            Glow.Disc(this, p, q.Size * (1.1f - 0.4f * t), new Color(hot, 0.9f * a), Glow.Hot);
        }
    }

    /// <summary>Madencilik ışını (karar 365): lazer parçasından taşa titrek ışın + taştan gemiye akan parçacıklar.</summary>
    private void DrawMining()
    {
        if (_sim is null) return;
        float time = (float)Time.GetTicksMsec() / 1000f;
        foreach (var ship in _sim.Ships)
        {
            if (ship.MiningTargetId is not int aid) continue;
            Uzay.Sim.World.Asteroid? rock = null;
            foreach (var a in _sim.Asteroids) if (a.Id == aid) { rock = a; break; }
            if (rock is null) continue;

            var parts = ship.Design.Parts;
            int li = -1;
            for (int i = 0; i < parts.Count; i++)
                if (parts[i].Def.Category == Uzay.Sim.Data.PartCategory.MiningLaser && ship.IsPartAlive(i)) { li = i; break; }
            if (li < 0) continue;

            var pos = ship.InterpolatedPosition(_alpha);
            float ang = ship.InterpolatedAngle(_alpha);
            var from = Units.ToPixels(pos + Uzay.Sim.Flight.FlightModel.Rotate(ship.Design.PartCenterLocal(li), ang));
            var rockPx = Units.ToPixels(rock.Position);
            var dir = (rockPx - from).Normalized();
            // 14.12: ışın taşın yüzeyinde (kazıldıkça küçülen yarıçapa göre) biter; kızgın nokta, kopan kaya kırıntıları, toz
            float kr = 0.45f + 0.55f * Mathf.Sqrt(rock.Amount / Mathf.Max(rock.StartAmount, 0.01f));
            var to = rockPx - dir * rock.Radius * U * kr * 0.7f;
            float flick = 0.75f + 0.25f * Mathf.Sin(time * 40f);

            // 14.12 kalite turu 2: ışın = ince parlak çekirdek + dar hale + namludan taşa akan enerji boğumları; temas noktası küçük ve sıcak.
            // Kırıntı/kıvılcım GPU parçacıklarında (MiningExtras); burada ikinci kez çizilmez.
            float blen = from.DistanceTo(to);
            Glow.Streak(this, to, dir, blen, 9f, new Color(0.3f, 1f, 0.75f, 0.2f * flick));
            DrawLine(from, to, new Color(0.55f, 1f, 0.85f, 0.55f), 3f, true);
            DrawLine(from, to, new Color(0.92f, 1f, 0.97f, 0.95f), 1.2f, true);
            for (int k = 0; k < 3; k++)
            {
                float u = Mathf.PosMod(time * 1.8f + k / 3f, 1f);
                Glow.Disc(this, from.Lerp(to, u), 5f, new Color(0.8f, 1f, 0.92f, 0.55f * Mathf.Sin(u * Mathf.Pi)), Glow.Hot);
            }
            Glow.Disc(this, from, 6f, new Color(0.6f, 1f, 0.85f, 0.5f * flick), Glow.Hot);         // namlu ucu
            Glow.Disc(this, to, 7f * flick, new Color(1f, 0.55f, 0.2f, 0.5f), Glow.Hot);           // eriyen kaya
            Glow.Disc(this, to, 2.8f, new Color(1f, 0.97f, 0.85f, 0.9f), Glow.Hot);
            if (!Lean)
            {
                var rockCol = new Color(0.42f, 0.38f, 0.34f);
                for (int k = 0; k < 9; k++)
                {
                    float ph = Mathf.PosMod(time * (1.1f + 0.13f * k) + k * 0.37f, 1f);
                    var cp = to + (-dir).Rotated(Mathf.Sin(k * 2.7f) * 1.1f) * (6f + ph * (26f + 6f * (k % 3)));
                    DrawRect(new Rect2(cp - Vector2.One * 1.6f * (1f - ph * 0.5f), Vector2.One * 3.2f * (1f - ph * 0.5f)), new Color(rockCol, 1f - ph));
                }
            }

            var ore = Color.FromString(_sim.Good(rock.Good).Color, Colors.White);
            bool full = ship.CargoFree <= 0.001f;
            MiningExtras(ship, pos, ang, from, to, dir, rockPx, ore, full, time);
        }
    }

    private double _mineBurst;

    /// <summary>
    /// 14.12 sanat eleştirisi 5: madencilikte parçacık. Lazer değdiği yerde kırılma (GPU kırıntı + cevher renkli kıvılcım, gerçek ışık),
    /// taştan ambara manyetik toplama akışı (sarmal çekim ışını boyunca hızlanan dönen cevher parçaları), ambara girişte parıltı,
    /// rafineri parçası varsa işleme ışığı + kıvılcım + buhar. Renk cevher türünden.
    /// </summary>
    private void MiningExtras(Uzay.Sim.Flight.Ship ship, System.Numerics.Vector2 pos, float ang, Vector2 from, Vector2 to, Vector2 dir, Vector2 rockPx, Color ore, bool full, float time)
    {
        if (!Cull.HasPoint(to) && !Cull.HasPoint(from)) return;
        var parts = ship.Design.Parts;
        int cargo = -1, refinery = -1;
        for (int i = 0; i < parts.Count; i++)
        {
            if (!ship.IsPartAlive(i)) continue;
            if (cargo < 0 && parts[i].Def.Category == Uzay.Sim.Data.PartCategory.Cargo) cargo = i;
            if (refinery < 0 && parts[i].Def.HasTag("refinery")) refinery = i;
        }
        Vector2 PartPx(int i) => Units.ToPixels(pos + Uzay.Sim.Flight.FlightModel.Rotate(ship.Design.PartCenterLocal(i), ang));
        var hold = cargo >= 0 ? PartPx(cargo) : Units.ToPixels(pos);
        var hot = Gfx.Hot(ore.Lerp(Colors.White, 0.35f), 1.8f);

        // kırılma: GPU parçacık patlamaları (her ~0,12 sn), temas noktasında gerçek ışık
        if (ship.Id == (_sim!.PlayerShip?.Id ?? -1) || Cull.HasPoint(to))
        {
            Gfx.Director?.Lights.Steady(to, new Color(1f, 0.6f, 0.3f), 0.45f, 120f);
            double now = Time.GetTicksMsec() / 1000.0;
            if (now >= _mineBurst || ship.Id != (_sim.PlayerShip?.Id ?? -1))
            {
                if (ship.Id == (_sim.PlayerShip?.Id ?? -1)) _mineBurst = now + 0.34;
                if (GpuFx.Instance is { } gx && (ship.Id == (_sim.PlayerShip?.Id ?? -1) || GD.Randf() < 0.08f))
                {
                    gx.Burst(GpuFx.Kind.Debris, to, 0.45f, new Color(0.45f, 0.4f, 0.36f), -dir, 70f);
                    gx.Burst(GpuFx.Kind.Sparks, to, 0.28f, ore.Lerp(new Color(1f, 0.7f, 0.35f), 0.5f), -dir, 55f);
                }
            }
        }
        if (full) return;

        // manyetik toplama: taştan ambara sarmal çekim ışını
        var a = to - dir * 4f;
        float L = a.DistanceTo(hold);
        if (L < 4f) return;
        var d2 = (hold - a) / L; var n2 = d2.Orthogonal();
        int seg = 18;
        var beamA = new Vector2[seg + 1]; var beamB = new Vector2[seg + 1];
        for (int k = 0; k <= seg; k++)
        {
            float u = k / (float)seg;
            float amp = 5f * Mathf.Sin(u * Mathf.Pi);
            var c0 = a + d2 * L * u;
            beamA[k] = c0 + n2 * amp * Mathf.Sin(u * 12f - time * 9f);
            beamB[k] = c0 - n2 * amp * Mathf.Sin(u * 12f - time * 9f);
        }
        DrawPolyline(beamA, new Color(ore.Lerp(new Color(0.5f, 0.9f, 1f), 0.5f), 0.35f), 1.4f, true);
        DrawPolyline(beamB, new Color(ore.Lerp(new Color(0.5f, 0.9f, 1f), 0.5f), 0.22f), 1.1f, true);
        // dönen cevher parçaları: yavaş başlar, ambara doğru hızlanır (ease-in), küçülür
        for (int k = 0; k < 7; k++)
        {
            float ph = Mathf.PosMod(time * 0.9f + k / 7f, 1f);
            float u = ph * ph;
            var cp = a + d2 * L * u + n2 * Mathf.Sin(u * 12f - time * 9f + k) * 4f * Mathf.Sin(u * Mathf.Pi);
            float sz = 3.2f * (1f - 0.55f * u);
            float r0 = time * 5f + k * 1.7f;
            var tri = new[] { cp + Vector2.FromAngle(r0) * sz, cp + Vector2.FromAngle(r0 + 2.2f) * sz * 0.8f, cp + Vector2.FromAngle(r0 + 4.2f) * sz * 0.7f };
            DrawColoredPolygon(tri, ore.Darkened(0.15f));
            DrawPolyline(new[] { tri[0], tri[1], tri[2], tri[0] }, new Color(0, 0, 0, 0.6f), 1f, true);
            Glow.Disc(this, cp, sz * 2.4f, new Color(ore, 0.35f), Glow.Hot);
        }
        // ambara giriş parıltısı (parça vardıkça nabız)
        float arrive = Mathf.PosMod(time * 0.9f * 7f, 1f);
        Glow.Disc(this, hold, 9f + 6f * (1f - arrive), new Color(hot, 0.45f * (1f - arrive)), Glow.Hot);
        DrawArc(hold, 6f + 10f * arrive, 0, Mathf.Tau, 20, new Color(ore.Lerp(Colors.White, 0.4f), 0.6f * (1f - arrive)), 1.5f, true);

        // rafineri: işleme ışığı, kıvılcım, buhar
        if (refinery >= 0)
        {
            var rp = PartPx(refinery);
            float pul = 0.6f + 0.4f * Mathf.Sin(time * 6f);
            Glow.Disc(this, rp, 14f * pul, Gfx.Hot(new Color(1f, 0.55f, 0.2f, 0.6f), 1.8f), Glow.Hot);
            Glow.Disc(this, rp, 6f, Gfx.Hot(new Color(ore.Lerp(Colors.White, 0.5f), 0.9f), 2.2f), Glow.Hot);
            for (int k = 0; k < 6; k++)
            {
                float ph = Mathf.PosMod(time * 1.7f + k / 6f, 1f);
                var sp = rp + Vector2.FromAngle(k * 1.05f + time * 2f) * (4f + 16f * ph);
                DrawCircle(sp, 1.4f * (1f - ph), Gfx.Hot(new Color(1f, 0.8f, 0.4f, 1f - ph), 2.5f));
            }
            for (int k = 0; k < 3; k++)
            {
                float ph = Mathf.PosMod(time * 0.5f + k / 3f, 1f);
                Glow.Disc(this, rp + new Vector2(0, -1).Rotated(ang + 0.5f * k) * (6f + 22f * ph), 6f + 12f * ph, new Color(0.8f, 0.82f, 0.85f, 0.25f * (1f - ph)));
            }
            Gfx.Director?.Lights.Steady(rp, new Color(1f, 0.6f, 0.3f), 0.5f * pul, 90f);
        }
    }
}
