using System.Collections.Generic;
using Godot;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;

namespace Uzay.Game;

/// <summary>
/// v0.62 ateş etme animasyonları (kullanıcı 15.12: "tüm silahlarda ateş ederken ateş etme animasyonu"; "mermi daha dünyadaki
/// mermiler gibi, lazer ise daha enerji atımı gibi"). Hepsi kodla (karar 385), yeni doku yok.
///  - KİNETİK (dünyevi): namlu geri teper ve yerine döner (parça çiziminin ön dilimi kayar), kovan fırlar, namlu dumanı, namlu kızarır;
///    gatling namlusu döner, keskin nişancı mekanizması gecikmeli kovan atar ve yandan buhar verir, saçma pompalanır.
///  - ENERJİ (atım): geri tepme yok; kondansatör dolar, mercek parlar, halka açılır, soğutma kanatları kızarır; darbe lazerinde
///    atım lambaları, bozucu/iyonda çatal arası ark, plazmada büyüyen küre, mızrakta boydan boya yürüyen ışık ve daralan odak halkası.
///  - PATLAYICI: kapak açılır/kapanır, tüp içi kor, geri püskürme; salvoda dolu/boş tüpler; siloda üst kapaklar.
///  - Taretler aynı aileleri dönen kafayla oynatır (kafa geri tepmesi atış olayından).
/// Atış anı Fired olayından gelir (MainGfx → NoteFired); bekleme süresinden türetilmez (çarpanlar süreyi oynatıyordu).
/// Maliyet: kayan namlu ayrı katmanda ve yalnız animasyon sürerken yeniden çizilir; ince ayrıntı uzak zumda ve düşük kalitede kesilir.
/// </summary>
public partial class ShipView
{
    internal enum FireKind { Cannon, Heavy, Gatling, Sniper, Rail, Scatter, Laser, Pulse, Arc, Plasma, Thrower, Lance, Missile, Salvo, Silo, Pd }

    /// <summary>Recoil: kare cinsinden geri kayma. Return: yerine dönme süresi (sn). Split: çizimin kayan ön diliminin başladığı oran.</summary>
    internal readonly record struct FireProfile(FireKind Kind, float Recoil, float Return, float Split, float HeatShot, float Cool, Color Col, bool Energy);

    private static readonly Dictionary<string, FireProfile> _profiles = new();

    /// <summary>Sim saati (sn, ara değerli); Main her karede verir. Duraklatınca animasyon da durur.</summary>
    public static float SimTime;

    internal static FireProfile ProfileOf(PartDef d)
    {
        if (_profiles.TryGetValue(d.Id, out var f)) return f;
        float period = 1f / Mathf.Max(d.FireRate, 0.1f);
        bool energy = d.DamageType == DamageType.Energy;
        var col = energy ? CombatFx.WeaponColor(d.Id) : new Color(1f, 0.72f, 0.35f);
        bool turret = d.Category == PartCategory.Turret;
        if (d.HasTag("pd")) f = new(FireKind.Pd, 0f, 0.08f, 1f, 0.1f, 1f, col, true);
        else if (d.DamageType == DamageType.Explosive && !d.HasTag("kor"))
        {
            var k = d.HasTag("salvo") || d.Id == "rocket_pod" ? FireKind.Salvo : d.Width >= 3 && d.Height >= 3 ? FireKind.Silo : FireKind.Missile;
            f = new(k, 0f, 0.9f, 1f, 0.3f, 0.6f, new Color(1f, 0.6f, 0.25f), false);
        }
        else if (!energy)
        {
            var rail = new Color(0.6f, 0.85f, 1f);
            if (d.HasTag("gatling")) f = new(FireKind.Gatling, 0.05f, Mathf.Min(0.05f, period * 0.7f), 0.42f, 0.05f, 0.3f, col, false);
            else if (d.HasTag("scatter")) f = new(FireKind.Scatter, 0.3f, 0.3f, 0.45f, 0.4f, 0.5f, col, false);
            else if (d.HasTag("sniper") && !d.HasTag("rail")) f = new(FireKind.Sniper, 0.42f, 0.9f, 0.4f, 0.8f, 0.35f, col, false);
            else if (d.HasTag("rail")) f = new(FireKind.Rail, d.HasTag("heavy") ? 0.4f : 0.26f, Mathf.Clamp(period * 0.6f, 0.15f, 0.7f), 0.42f, 0.5f, 0.5f, rail, false);
            else if (d.HasTag("heavy") || d.HasTag("kor") || d.Width >= 3) f = new(FireKind.Heavy, 0.36f, Mathf.Clamp(period * 0.6f, 0.2f, 0.7f), 0.45f, 0.5f, 0.4f, col, false);
            else f = new(FireKind.Cannon, 0.22f, Mathf.Clamp(period * 0.6f, 0.06f, 0.3f), 0.48f, 0.22f, 0.5f, col, false);
        }
        else
        {
            if (d.HasTag("pulse")) f = new(FireKind.Pulse, 0f, 0.1f, 1f, 0.12f, 0.5f, col, true);
            else if (d.HasTag("thrower")) f = new(FireKind.Thrower, 0f, 0.1f, 1f, 0.06f, 0.3f, col, true);
            else if (d.HasTag("plasma") || d.HasTag("nova") || d.HasTag("thermal")) f = new(FireKind.Plasma, turret ? 0f : 0.08f, 0.35f, 0.5f, 0.3f, 0.35f, col, true);
            else if (d.HasTag("disruptor") || d.HasTag("ion") || d.HasTag("resonance") || d.HasTag("dust")) f = new(FireKind.Arc, 0f, 0.2f, 1f, 0.2f, 0.5f, col, true);
            else if (d.Width >= 3 || d.Id is "void_lance" or "warden_lance") f = new(FireKind.Lance, 0f, 0.4f, 1f, 0.3f, 0.4f, col, true);
            else f = new(FireKind.Laser, 0f, 0.15f, 1f, 0.16f, 0.5f, col, true);
        }
        // taret: kayan dilim yok (kafa kodla çizilir); kinetikte kafa tam teper, enerjide hafif titrer
        if (turret) f = f with { Return = energy ? 0.12f : Mathf.Clamp(period * 0.5f, 0.06f, 0.5f), Split = 1f };
        _profiles[d.Id] = f;
        return f;
    }

    private float[] _shotT = System.Array.Empty<float>(), _heat = System.Array.Empty<float>(), _spinPh = System.Array.Empty<float>();
    private int[] _shotN = System.Array.Empty<int>(), _guns = System.Array.Empty<int>();
    private Layer? _gunLayer;
    private bool _gunsBusy;
    private float _lastSim, _zoom = 1f;

    private void BindFire()
    {
        int n = Ship?.Design.Parts.Count ?? 0;
        _shotT = new float[n]; _heat = new float[n]; _spinPh = new float[n]; _shotN = new int[n];
        System.Array.Fill(_shotT, -100f);
        var g = new List<int>();
        for (int i = 0; i < n; i++) if (Ship!.Design.Parts[i].Def is { IsGun: true, FireRate: > 0 }) g.Add(i);
        _guns = g.ToArray();
        _gunsBusy = true;
    }

    /// <summary>Bu parça şimdi ateş etti (Fired olayı).</summary>
    public void NoteFired(int part)
    {
        if (Ship is null || part < 0 || part >= _shotT.Length) return;
        var p = Ship.Design.Parts[part];
        var f = ProfileOf(p.Def);
        _shotT[part] = SimTime; _shotN[part]++;
        _heat[part] = Mathf.Min(1f, _heat[part] + f.HeatShot);
        _gunsBusy = true;
    }

    /// <summary>Her kare (görünür gemide): ısı söner, gatling namlusu döner, kayan namlu katmanı gerekiyorsa yeniden çizilir.</summary>
    private void StepFire()
    {
        float dt = Mathf.Clamp(SimTime - _lastSim, 0f, 0.1f);
        _lastSim = SimTime;
        if (Ship is null || _guns.Length == 0) return;
        if (_shotT.Length != Ship.Design.Parts.Count) BindFire();
        bool busy = false;
        foreach (int i in _guns)
        {
            var d = Ship.Design.Parts[i].Def;
            var f = ProfileOf(d);
            if (_heat[i] > 0f) _heat[i] = Mathf.Max(0f, _heat[i] - f.Cool * dt);
            if (d.SpinUp > 0 && Ship.Spin[i] > 0.01f) { _spinPh[i] += dt * (6f + 34f * Ship.Spin[i]); busy = true; }
            if (SimTime - _shotT[i] < f.Return + 0.6f) busy = true;
        }
        if ((busy || _gunsBusy) && !_lod && _zoom >= 0.3f) _gunLayer?.QueueRedraw();
        _gunsBusy = busy;
    }

    /// <summary>Geri tepme 0..1: 30 ms'de geri, Return süresinde yumuşak dönüş. Saçmada ikinci küçük vuruş = pompa.</summary>
    private float Kick(int i, in FireProfile f, PartDef d)
    {
        float t = SimTime - _shotT[i];
        if (t < 0f || t > 4f) return 0f;
        float k = t < 0.03f ? t / 0.03f : t - 0.03f < f.Return ? Mathf.Pow(1f - (t - 0.03f) / f.Return, 2f) : 0f;
        if (f.Kind == FireKind.Scatter)
        {
            float tp = t - 0.4f / Mathf.Max(d.FireRate, 0.1f);
            if (tp > 0f && tp < 0.24f) k = Mathf.Max(k, 0.6f * Mathf.Sin(tp / 0.24f * Mathf.Pi));
        }
        return k;
    }

    /// <summary>Sabit silahın çizimi iki dilim mi (arka sabit, ön kayar)?</summary>
    private bool SplitGun(PlacedPart p) => !_lod && p.Def.Category == PartCategory.Weapon && p.Def.FireRate > 0 && ProfileOf(p.Def).Recoil > 0f;

    /// <summary>Parça dokusunun boyuna [from, to] dilimini çizer; shift px kadar geri kaydırır.</summary>
    private void DrawPartSlice(CanvasItem target, ShipDesign design, PlacedPart p, Texture2D tex, float from, float to, float shift, Color modulate)
    {
        var size = new Vector2(p.Def.Width * U, p.Def.Height * U);
        var full = new Rect2(-size / 2f, size).Grow(ShipArt.PadPx);
        var ts = tex.GetSize();
        target.DrawSetTransform(PartRect(design, p).GetCenter(), Mathf.DegToRad(p.Rot), Vector2.One);
        target.DrawTextureRectRegion(tex, new Rect2(full.Position.X + full.Size.X * from - shift, full.Position.Y, full.Size.X * (to - from), full.Size.Y),
            new Rect2(ts.X * from, 0, ts.X * (to - from), ts.Y), modulate);
        target.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
    }

    /// <summary>Kayan namlu katmanı (kontur gölgelendiricisini devralır): sabit silahların ön dilimi.</summary>
    internal void DrawGuns(CanvasItem target)
    {
        if (Ship is null || _lod) return;
        var design = Ship.Design;
        bool lost = HasLostCells;
        foreach (int i in _guns)
        {
            if (i >= design.Parts.Count) return;
            var p = design.Parts[i];
            if (!SplitGun(p) || (lost && Gone(design, i))) continue;
            float hp = p.Def.Hp > 0 ? Ship.PartHp[i] / p.Def.Hp : 1f;
            if (hp <= 0f) continue;
            if (ShipArt.Part(p.Def.Art, Ship.Style ?? "") is not { } art) continue;
            var f = ProfileOf(p.Def);
            float shift = Kick(i, f, p.Def) * f.Recoil * U;
            if (f.Kind == FireKind.Gatling && Ship.Spin[i] > 0.05f) shift += 0.4f * Mathf.Sin(SimTime * 90f + i);
            DrawPartSlice(target, design, p, hp < 0.5f && art.Damaged is not null ? art.Damaged : art.Lit, f.Split, 1f, shift, Colors.White);
        }
    }

    private static float Hash(int a, int b)
    {
        uint h = (uint)(a * 73856093) ^ (uint)(b * 19349663);
        h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
        return (h & 0xFFFF) / 65535f;
    }

    private static readonly Color Brass = new(0.92f, 0.66f, 0.2f), InkC = new(0.07f, 0.06f, 0.06f);

    /// <summary>Fırlayan kovan: mekanizmadan yana savrulur, döner, söner.</summary>
    private void Casing(Vector2 from, Vector2 fwd, Vector2 side, float t, float life, float len, Color col, int seed)
    {
        if (t < 0f || t >= life) return;
        float q = t / life;
        var pos = from + side * U * (0.25f + (1.2f + 0.5f * Hash(seed, 3)) * q) - fwd * U * (0.25f + 0.5f * Hash(seed, 5)) * q * q;
        var d = Vector2.FromAngle(t * (11f + 8f * Hash(seed, 7)) + seed) * len * 0.5f;
        _t.DrawLine(pos - d, pos + d, new Color(InkC, 0.7f * (1f - q)), Mathf.Max(1.6f, len * 0.55f));
        _t.DrawLine(pos - d * 0.85f, pos + d * 0.85f, new Color(col, 1f - q * q), Mathf.Max(1f, len * 0.36f));
    }

    /// <summary>Namlu dumanı: ileri süzülüp dağılan gri topaklar (kinetik).</summary>
    private void MuzzleSmoke(Vector2 muzzle, Vector2 fwd, Vector2 side, float t, float life, float size, int n, int seed)
    {
        if (t < 0.04f || t >= life) return;
        float q = t / life;
        for (int k = 0; k < n; k++)
        {
            float o = Hash(seed, k) - 0.5f;
            Glow.Disc(_t, muzzle + fwd * size * (0.6f + (1.1f + k * 0.6f) * q) + side * size * o * (0.6f + 2.2f * q), size * (0.9f + 1.5f * q), new Color(0.74f, 0.72f, 0.68f, 0.4f * (1f - q) * (1f - q)));
        }
    }

    /// <summary>Mekanizmadan iki yana kısa buhar (ağır kinetik): gemiyle birlikte kalır, 0,7 sn'de dağılır.</summary>
    private void VentSteam(Vector2 at, Vector2 side, float half, float t, Color col)
    {
        if (t < 0.05f || t > 0.7f) return;
        float q = t / 0.7f;
        foreach (float s in new[] { 1f, -1f })
            for (int k = 0; k < 2; k++)
                Glow.Disc(_t, at + side * s * (half + U * (0.3f + 1.1f * q) * (1f - 0.35f * k)), U * (0.28f + 0.5f * q) * (1f - 0.25f * k), new Color(col, 0.42f * (1f - q) * (1f - q)));
    }

    private void Jag(Vector2 a, Vector2 b, float amp, int seed, Color col, float w)
    {
        var n = (b - a).Orthogonal().Normalized();
        var pts = new Vector2[5];
        for (int k = 0; k < 5; k++) pts[k] = a.Lerp(b, k / 4f) + (k is 0 or 4 ? Vector2.Zero : n * amp * (Hash(seed, k) - 0.5f) * 2f);
        _t.DrawPolyline(pts, col, w, true);
    }

    /// <summary>Canlı katman: bütün silah ve taretlerin ateş animasyonu katmanları.</summary>
    private void DrawFireFx(ShipDesign design)
    {
        bool fine = _zoom >= 0.6f && Gfx.Q >= 1 && Settings.VfxScale > 0.3f;
        bool basic = _zoom >= 0.3f;
        if (!basic) return;
        foreach (int i in _guns)
        {
            if (i >= design.Parts.Count || i >= _shotT.Length) return;
            if (!Ship!.IsPartAlive(i)) continue;
            var p = design.Parts[i];
            var d = p.Def;
            var f = ProfileOf(d);
            float t = SimTime - _shotT[i]; if (t < 0f) t = 99f;
            float period = 1f / Mathf.Max(d.FireRate, 0.1f);
            float ready = Mathf.Clamp(1f - Ship.Cooldown[i] / period, 0f, 1f);
            float heat = _heat[i];
            var c = PartRect(design, p).GetCenter();
            if (d.Category == PartCategory.Turret) { TurretFire(i, d, f, c, t, ready, heat, fine); continue; }

            var fwd = Vector2.FromAngle(Mathf.DegToRad(p.Rot));
            var side = fwd.Orthogonal();
            float hl = d.Width * U * 0.5f, hh = d.Height * U;
            float shift = Kick(i, f, d) * f.Recoil * U;
            var muzzle = c + fwd * (hl - 1.5f - shift);
            var breech = c - fwd * hl * 0.2f;
            var col = f.Col;
            float sg = (i & 1) == 0 ? 1f : -1f;
            int seed = i * 31 + _shotN[i];

            switch (f.Kind)
            {
                case FireKind.Cannon:
                case FireKind.Heavy:
                {
                    bool heavy = f.Kind == FireKind.Heavy;
                    if (heat > 0.03f) Glow.Disc(_t, muzzle - fwd * U * 0.2f, U * (0.22f + 0.25f * heat), new Color(1f, 0.42f, 0.12f, 0.55f * heat));
                    if (!fine) break;
                    Casing(breech + side * sg * hh * 0.3f, fwd, side * sg, t, heavy ? 0.7f : 0.5f, U * (heavy ? 0.36f : 0.26f), Brass, seed);
                    MuzzleSmoke(muzzle, fwd, side, t, heavy ? 0.9f : 0.55f, U * (heavy ? 0.42f : 0.28f), heavy ? 3 : 2, seed);
                    if (heavy) VentSteam(breech, side, hh * 0.4f, t, new Color(0.92f, 0.92f, 0.9f));
                    break;
                }
                case FireKind.Gatling:
                {
                    float spin = Ship.Spin[i];
                    var b0 = c + fwd * hl * 0.02f - fwd * shift; float w = hh * 0.2f;
                    // dönen namlu demeti: yanal konumu sinüsle kayan dört çizgi (öne gelen parlak, arkaya geçen görünmez)
                    for (int k = 0; k < 4; k++)
                    {
                        float a = _spinPh[i] + k * Mathf.Pi * 0.5f; float depth = Mathf.Cos(a);
                        if (depth <= 0.05f) continue;
                        var o = side * Mathf.Sin(a) * w;
                        _t.DrawLine(b0 + o, muzzle + o, new Color(InkC, 0.65f * depth), Mathf.Max(1f, w * 0.45f));
                        _t.DrawLine(b0 + o - side * 0.4f, muzzle + o - side * 0.4f, new Color(0.9f, 0.88f, 0.8f, 0.5f * depth), Mathf.Max(0.8f, w * 0.18f));
                    }
                    if (spin > 0.6f) _t.DrawLine(b0, muzzle, new Color(0.8f, 0.8f, 0.8f, 0.16f * spin), w * 2.2f);   // hız bulanıklığı
                    if (heat > 0.03f)
                    {
                        _t.DrawLine(c + fwd * hl * 0.35f - fwd * shift, muzzle, new Color(1f, 0.38f, 0.1f, 0.5f * heat), w * 1.8f);
                        Glow.Disc(_t, muzzle - fwd * U * 0.15f, U * (0.2f + 0.3f * heat), new Color(1f, 0.45f, 0.12f, 0.6f * heat));
                    }
                    if (!fine) break;
                    // kovan seli: atış sürerken sürekli akış
                    if (t < 0.25f)
                        for (int k = 0; k < 3; k++)
                        {
                            float ph = (SimTime * 5f + k / 3f) % 1f;
                            Casing(breech + side * sg * hh * 0.3f, fwd, side * sg, ph * 0.4f, 0.4f, U * 0.14f, Brass, i * 7 + k + (int)(SimTime * 5f + k / 3f));
                        }
                    if (t < 0.5f && heat > 0.5f) MuzzleSmoke(muzzle, fwd, side, 0.05f + (SimTime * 2f % 1f) * 0.5f, 0.6f, U * 0.3f, 2, i + (int)(SimTime * 2f));
                    break;
                }
                case FireKind.Sniper:
                {
                    if (heat > 0.03f) Glow.Disc(_t, muzzle - fwd * U * 0.25f, U * (0.25f + 0.3f * heat), new Color(1f, 0.45f, 0.14f, 0.6f * heat));
                    if (!fine) break;
                    // dürbün camı: hazırken soluk parıltı
                    if (ready >= 1f) _t.DrawCircle(c - fwd * hl * 0.35f + side * sg * hh * 0.22f, 1.1f, new Color(0.6f, 0.95f, 1f, 0.55f + 0.35f * Mathf.Sin(SimTime * 3f + i)));
                    // sürgü: 0,3 sn sonra iri kovan
                    Casing(breech + side * sg * hh * 0.3f, fwd, side * sg, t - 0.3f, 0.8f, U * 0.36f, Brass, seed);
                    MuzzleSmoke(muzzle, fwd, side, t, 1.1f, U * 0.4f, 3, seed);
                    VentSteam(breech, side, hh * 0.4f, t - 0.1f, new Color(0.92f, 0.92f, 0.9f));
                    // namlu freninden yan püskürme
                    if (t < 0.18f)
                        foreach (float s in new[] { 1f, -1f })
                            Glow.Streak(_t, muzzle - fwd * U * 0.2f + side * s * U * (0.3f + 1.2f * t / 0.18f), side * s, U * 1.3f, U * 0.35f, new Color(1f, 0.9f, 0.7f, 0.8f * (1f - t / 0.18f)), Glow.Hot);
                    break;
                }
                case FireKind.Rail:
                {
                    // bobinler: bekleme dolarken arkadan öne sırayla yanar; atışta hepsi birden boşalır
                    int n = d.Width * 3;
                    for (int k = 0; k < n; k++)
                    {
                        var q = c + fwd * (-hl * 0.5f + (hl * 1.35f) * k / (n - 1f)) - fwd * (k > n / 2 ? shift : 0f);
                        bool lit = ready * n > k + 0.5f;
                        float a = lit ? 0.9f : 0.12f;
                        if (t < 0.12f) a = 1f;
                        _t.DrawLine(q - side * hh * 0.2f, q + side * hh * 0.2f, lit || t < 0.12f ? Gfx.Hot(new Color(col, a), 1.5f) : new Color(col, a), Mathf.Max(1f, U * 0.08f));
                    }
                    if (ready > 0.5f) Glow.Disc(_t, muzzle, U * (0.18f + 0.2f * ready), new Color(col, 0.35f * ready));
                    if (heat > 0.03f) Glow.Disc(_t, muzzle - fwd * U * 0.2f, U * (0.25f + 0.25f * heat), new Color(col.Lightened(0.3f), 0.45f * heat));
                    if (!fine) break;
                    VentSteam(breech, side, hh * 0.4f, t, new Color(0.75f, 0.9f, 1f));
                    // atış sonrası raylarda gezinen arklar
                    if (t < 0.35f)
                        for (int k = 0; k < 3; k++)
                        {
                            int sd = (int)(SimTime * 30f) * 13 + k + i;
                            var a0 = c + fwd * hl * (Hash(sd, 1) * 1.6f - 0.7f) + side * hh * 0.22f * (k - 1);
                            Jag(a0, a0 + fwd * U * 0.6f + side * hh * 0.2f * (Hash(sd, 2) - 0.5f), U * 0.16f, sd, new Color(0.85f, 0.95f, 1f, 0.9f * (1f - t / 0.35f)), 1.1f);
                        }
                    break;
                }
                case FireKind.Scatter:
                {
                    if (heat > 0.03f) Glow.Disc(_t, muzzle - fwd * U * 0.15f, U * (0.3f + 0.25f * heat), new Color(1f, 0.42f, 0.12f, 0.5f * heat));
                    if (!fine) break;
                    Casing(breech + side * sg * hh * 0.3f, fwd, side * sg, t - 0.4f * period - 0.1f, 0.6f, U * 0.28f, new Color(0.85f, 0.22f, 0.16f), seed);   // kırmızı kartuş, pompayla
                    MuzzleSmoke(muzzle, fwd, side, t, 0.7f, U * 0.42f, 4, seed);
                    break;
                }
                case FireKind.Laser:
                case FireKind.Pulse:
                {
                    // kondansatör hattı: gövde boyunca dolan ışık
                    var l0 = c - fwd * hl * 0.6f; var l1 = c + fwd * hl * 0.55f;
                    float lw = Mathf.Max(1f, hh * 0.08f);
                    _t.DrawLine(l0, l1, new Color(col, 0.16f), lw);
                    if (f.Kind == FireKind.Pulse && d.Burst > 1)
                    {
                        // atım lambaları: kalan atım kadar yanar, arada sırayla dolar
                        int n = d.Burst; int left = n - Ship.BurstShots[i];
                        if (Ship.BurstShots[i] == 0 && Ship.Cooldown[i] > 1.5f * period) left = (int)(n * Mathf.Clamp(1f - Ship.Cooldown[i] / Mathf.Max(d.BurstPause, 0.01f), 0f, 1f));
                        for (int k = 0; k < n; k++)
                        {
                            var q = l0.Lerp(l1, (k + 0.5f) / n);
                            bool lit = k < left;
                            _t.DrawCircle(q, Mathf.Max(1f, U * 0.075f), lit ? Gfx.Hot(col, 1.6f) : new Color(col.Darkened(0.6f), 0.7f));
                        }
                    }
                    else _t.DrawLine(l0, l0.Lerp(l1, ready), Gfx.Hot(new Color(col, 0.85f), 1.4f), lw);
                    // mercek: dolarken büyüyen ışık, atışta beyaz patlama + açılan halka
                    Glow.Disc(_t, muzzle, U * (0.16f + 0.12f * ready), new Color(col, 0.2f + 0.4f * ready));
                    if (t < 0.14f)
                    {
                        float a = 1f - t / 0.14f;
                        Glow.Disc(_t, muzzle + fwd * U * 0.1f, U * 0.7f, Gfx.Hot(new Color(1f, 1f, 1f, a), 1.6f), Glow.Hot);
                        Glow.Streak(_t, muzzle + side * U * 0.9f, side, U * 1.8f, U * 0.12f, new Color(col.Lightened(0.5f), 0.8f * a), Glow.Hot);   // mercek parlaması çizgisi
                    }
                    if (!fine) break;
                    if (t < 0.3f) Glow.Shock(_t, muzzle + fwd * U * 0.2f, U * (0.3f + 1.6f * t / 0.3f), new Color(col, 0.6f * (1f - t / 0.3f)));
                    // soğutma kanatları
                    if (heat > 0.03f)
                        for (int k = 0; k < 3; k++)
                        {
                            var q = c - fwd * hl * (0.1f + 0.2f * k);
                            _t.DrawLine(q - side * hh * 0.34f, q + side * hh * 0.34f, new Color(1f, 0.42f, 0.15f, 0.75f * heat * (1f - 0.2f * k)), Mathf.Max(1f, U * 0.07f));
                        }
                    break;
                }
                case FireKind.Arc:
                {
                    // çatal uçları arasında ark: dolarken sıklaşır, atışta halka olup çıkar
                    var p0 = muzzle - side * hh * 0.28f; var p1 = muzzle + side * hh * 0.28f;
                    Glow.Disc(_t, muzzle, U * (0.2f + 0.16f * ready), new Color(col, 0.2f + 0.3f * ready));
                    int arcs = t < 0.1f ? 0 : ready > 0.6f ? 2 : 1;
                    for (int k = 0; k < arcs; k++)
                        Jag(p0, p1, hh * 0.2f, (int)(SimTime * 24f) * 17 + i + k * 5, Gfx.Hot(new Color(col.Lightened(0.4f), 0.35f + 0.6f * ready), 1.5f), 1.1f);
                    _t.DrawCircle(p0, 1.1f, new Color(col.Lightened(0.5f), 0.4f + 0.6f * ready));
                    _t.DrawCircle(p1, 1.1f, new Color(col.Lightened(0.5f), 0.4f + 0.6f * ready));
                    if (t < 0.22f)
                    {
                        float a = 1f - t / 0.22f;
                        Glow.Disc(_t, muzzle, U * 0.6f, Gfx.Hot(new Color(1f, 1f, 1f, a * a), 1.5f), Glow.Hot);
                        Glow.Shock(_t, muzzle + fwd * U * (0.2f + 1.2f * (1f - a)), U * (0.35f + 0.9f * (1f - a)), new Color(col.Lightened(0.2f), 0.8f * a));
                    }
                    break;
                }
                case FireKind.Plasma:
                case FireKind.Thrower:
                {
                    bool thr = f.Kind == FireKind.Thrower;
                    // akkor namlu + arkada kızaran tahliye ızgaraları
                    if (heat > 0.03f)
                    {
                        _t.DrawLine(c + fwd * hl * 0.1f, muzzle, new Color(1f, 0.55f, 0.22f, 0.5f * heat), hh * 0.3f);
                        _t.DrawLine(c + fwd * hl * 0.45f, muzzle, new Color(1f, 0.9f, 0.7f, 0.5f * heat * heat), hh * 0.16f);
                        foreach (float s in new[] { 1f, -1f })
                            Glow.Disc(_t, c - fwd * hl * 0.5f + side * s * hh * 0.36f, U * 0.26f, new Color(1f, 0.5f, 0.18f, 0.7f * heat));
                    }
                    if (thr)
                    {
                        // pilot alevi: atmıyorken de namlu ağzında titrek küçük dil
                        float fl = 0.7f + 0.3f * Mathf.Sin(SimTime * 31f + i);
                        float big = t < 0.2f ? 1.8f : 1f;
                        _t.DrawColoredPolygon(new[] { muzzle - side * hh * 0.12f, muzzle + side * hh * 0.12f, muzzle + fwd * U * 0.45f * fl * big }, Gfx.Hot(new Color(col, 0.85f), 1.5f));
                        Glow.Disc(_t, muzzle + fwd * U * 0.1f, U * 0.3f * big, new Color(col, 0.5f));
                    }
                    else
                    {
                        // büyüyen plazma küresi: atışta çöker
                        float r = U * (0.08f + 0.24f * ready) * (0.9f + 0.1f * Mathf.Sin(SimTime * 27f + i));
                        var o = muzzle + fwd * U * 0.12f;
                        Glow.Disc(_t, o, r * 2.6f, new Color(col, 0.45f * (0.3f + 0.7f * ready)));
                        _t.DrawCircle(o, r, Gfx.Hot(new Color(col, 0.9f), 1.4f));
                        _t.DrawCircle(o, r * 0.45f, new Color(1f, 1f, 0.95f, 0.95f));
                        if (t < 0.12f) Glow.Disc(_t, o, U * 0.9f, Gfx.Hot(new Color(1f, 1f, 1f, 1f - t / 0.12f), 1.6f), Glow.Hot);
                    }
                    if (!fine) break;
                    // ısı birikince ateş kesilince yandan buhar
                    if (heat > 0.35f && t > 0.35f)
                        foreach (float s in new[] { 1f, -1f })
                        {
                            float ph = (SimTime * 1.6f + (s > 0 ? 0f : 0.5f) + i * 0.3f) % 1f;
                            Glow.Disc(_t, c - fwd * hl * 0.5f + side * s * (hh * 0.4f + U * 0.9f * ph), U * (0.2f + 0.4f * ph), new Color(0.9f, 0.92f, 0.95f, 0.4f * heat * (1f - ph)));
                        }
                    break;
                }
                case FireKind.Lance:
                {
                    // boydan boya ışık düğümleri: şarj arkadan öne yürür; atışta geri tepen parlak dalga
                    int n = d.Width * 2 + 1;
                    for (int k = 0; k < n; k++)
                    {
                        float u = k / (n - 1f);
                        var q = c + fwd * hl * (-0.8f + 1.6f * u);
                        bool lit = u <= ready;
                        foreach (float s in new[] { 1f, -1f })
                            _t.DrawCircle(q + side * s * hh * 0.3f, Mathf.Max(0.9f, U * 0.06f), lit ? Gfx.Hot(col, 1.6f) : new Color(col.Darkened(0.65f), 0.7f));
                    }
                    _t.DrawLine(c - fwd * hl * 0.8f, c + fwd * hl * (-0.8f + 1.6f * ready), new Color(col, 0.35f), Mathf.Max(1f, hh * 0.07f));
                    // daralan odak halkası
                    if (ready > 0.3f && ready < 1f) Glow.Shock(_t, muzzle + fwd * U * 0.15f, U * (1.1f - 0.8f * ready), new Color(col, 0.7f * ready));
                    Glow.Disc(_t, muzzle, U * (0.18f + 0.22f * ready), new Color(col, 0.25f + 0.45f * ready));
                    if (t < 0.4f)
                    {
                        float a = 1f - t / 0.4f;
                        Glow.Disc(_t, c + fwd * hl * (0.9f - 1.8f * (1f - a)), U * (0.5f + 0.3f * d.Height), Gfx.Hot(new Color(col.Lightened(0.5f), 0.9f * a), 1.5f), Glow.Hot);
                        if (t < 0.15f) Glow.Disc(_t, muzzle + fwd * U * 0.2f, U * (0.9f + 0.3f * d.Height), Gfx.Hot(new Color(1f, 1f, 1f, 1f - t / 0.15f), 1.7f), Glow.Hot);
                    }
                    break;
                }
                case FireKind.Missile:
                {
                    // öndeki tüp kapakları: atan tüpün kapağı açılır, içi kor gibi parlar, sonra kapanır
                    int n = d.Width >= 3 ? 1 : Mathf.Clamp(d.Height * 2, 2, 4);
                    int cur = (_shotN[i] + n - 1) % n;
                    float open = t < 0.08f ? t / 0.08f : t < 0.45f ? 1f : t < 0.9f ? 1f - (t - 0.45f) / 0.45f : 0f;
                    if (open > 0f)
                    {
                        float tw = hh * (n == 1 ? 0.5f : 0.8f / n);
                        var tc = c + fwd * (hl - U * 0.32f) + side * (n == 1 ? 0f : (cur - (n - 1) * 0.5f) * hh * 0.8f / n);
                        float tl = U * 0.42f;
                        _t.DrawLine(tc - fwd * tl * 0.5f, tc + fwd * tl * 0.5f, InkC, tw);
                        _t.DrawLine(tc - fwd * tl * 0.4f, tc + fwd * tl * 0.4f, new Color(1f, 0.55f, 0.2f, Mathf.Clamp(1f - t / 0.5f, 0f, 1f)), tw * 0.6f);
                        // iki kanat yana kayar
                        foreach (float s in new[] { 1f, -1f })
                        {
                            var lc = tc + side * s * tw * (0.25f + 0.42f * open);
                            _t.DrawLine(lc - fwd * tl * 0.5f, lc + fwd * tl * 0.5f, new Color(0.62f, 0.62f, 0.6f), Mathf.Max(1f, tw * 0.32f));
                        }
                    }
                    // geri püskürme: arkadan çıkan sıcak dil + duman
                    if (t < 0.4f)
                    {
                        float q = t / 0.4f; var rear = c - fwd * (hl + U * 0.1f);
                        Glow.Streak(_t, rear - fwd * U * (0.6f + 1.4f * q), fwd, U * (1f + 1.6f * q), hh * 0.5f, new Color(1f, 0.72f, 0.4f, 0.7f * (1f - q)), Glow.Hot);
                        if (fine) MuzzleSmoke(rear, -fwd, side, t + 0.05f, 0.5f, U * 0.35f, 2, seed);
                    }
                    break;
                }
                case FireKind.Salvo:
                {
                    // tüp ızgarası: dolu tüpte kırmızı başlık, boşta karanlık delik; son atan tüp korlaşır
                    int n = d.Burst > 1 ? d.Burst : 4;
                    int cols = n >= 6 ? 3 : 2, rows = (n + cols - 1) / cols;
                    int fired = d.Burst > 1 ? Ship.BurstShots[i] : _shotN[i] % n;
                    if (d.Burst > 1 && fired == 0 && Ship.Cooldown[i] > 1.5f * period) fired = n - (int)(n * Mathf.Clamp(1f - Ship.Cooldown[i] / Mathf.Max(d.BurstPause, 0.01f), 0f, 1f));
                    float span = Mathf.Min(hl * 2f, hh) * 0.62f;
                    var gc = c + fwd * (hl - span * 0.62f);
                    float r = Mathf.Max(1.1f, span / (cols * 2.6f));
                    for (int k = 0; k < n; k++)
                    {
                        var q = gc + side * ((k % cols) - (cols - 1) * 0.5f) * span / cols * 1.1f + fwd * ((k / cols) - (rows - 1) * 0.5f) * span / rows * 0.9f;
                        bool loaded = k >= fired;
                        _t.DrawCircle(q, r + 0.7f, InkC);
                        if (loaded) _t.DrawCircle(q, r, new Color(0.82f, 0.26f, 0.2f));
                        else if (k == fired - 1 && t < 0.35f) _t.DrawCircle(q, r, Gfx.Hot(new Color(1f, 0.7f, 0.3f, 1f - t / 0.35f), 1.5f));
                    }
                    if (t < 0.3f)
                    {
                        float q = t / 0.3f; var rear = c - fwd * (hl + U * 0.05f);
                        Glow.Streak(_t, rear - fwd * U * (0.4f + 1.1f * q), fwd, U * (0.8f + 1.2f * q), hh * 0.45f, new Color(1f, 0.72f, 0.4f, 0.65f * (1f - q)), Glow.Hot);
                    }
                    break;
                }
                case FireKind.Silo:
                {
                    // üstten atan silo: dört kapaktan sıradaki iki kanat açar, içinden ışık ve duman halkası çıkar
                    int cur = (_shotN[i] + 3) % 4;
                    float open = t < 0.1f ? t / 0.1f : t < 0.5f ? 1f : t < 1f ? 1f - (t - 0.5f) / 0.5f : 0f;
                    if (open <= 0f) break;
                    float cell = Mathf.Min(hl * 2f, hh) * 0.25f;
                    var q = c + fwd * ((cur % 2) - 0.5f) * cell * 1.5f + side * ((cur / 2) - 0.5f) * cell * 1.5f;
                    _t.DrawRect(new Rect2(q - Vector2.One * cell * 0.5f, Vector2.One * cell), InkC);
                    Glow.Disc(_t, q, cell * 0.9f, new Color(1f, 0.6f, 0.25f, 0.9f * Mathf.Clamp(1f - t / 0.6f, 0f, 1f)));
                    foreach (float s in new[] { 1f, -1f })
                    {
                        var lc = q + side * s * cell * (0.25f + 0.4f * open);
                        _t.DrawLine(lc - fwd * cell * 0.5f, lc + fwd * cell * 0.5f, new Color(0.6f, 0.6f, 0.58f), cell * 0.4f);
                        _t.DrawLine(lc - fwd * cell * 0.5f, lc + fwd * cell * 0.5f, InkC, 1f);
                    }
                    if (fine && t < 0.6f) Glow.Shock(_t, q, cell * (0.6f + 2.2f * t / 0.6f), new Color(0.8f, 0.78f, 0.74f, 0.5f * (1f - t / 0.6f)));
                    break;
                }
                case FireKind.Pd:
                    if (t < 0.08f) Glow.Disc(_t, muzzle, U * 0.4f, new Color(col, 1f - t / 0.08f), Glow.Hot);
                    break;
            }
        }
    }

    /// <summary>Taret: aynı aileler dönen kafanın namlu ucunda ve kafasında.</summary>
    private void TurretFire(int i, PartDef d, in FireProfile f, Vector2 c, float t, float ready, float heat, bool fine)
    {
        var dir = Vector2.FromAngle(Ship!.TurretAngle[i] - Rotation);
        var side = dir.Orthogonal();
        float W = d.Width * U;
        float kick = Kick(i, f, d) * (f.Energy ? 0.35f : 1f);
        var tip = c + dir * W * (0.62f - 0.2f * kick);
        float dr = W * 0.25f;
        var col = f.Col;
        float sg = (_shotN[i] & 1) == 0 ? 1f : -1f;
        int seed = i * 31 + _shotN[i];
        if (f.Kind == FireKind.Pd)
        {
            if (t < 0.08f) Glow.Disc(_t, tip, U * 0.4f, new Color(col, 1f - t / 0.08f), Glow.Hot);
            return;
        }
        if (!f.Energy)
        {
            if (f.Kind == FireKind.Gatling)
            {
                // dönen demet: namlu(lar) üstünde kayan çizgiler
                float w = Mathf.Max(1.4f, W * 0.05f);
                int nb = d.Width >= 2 ? 2 : 1;
                for (int b = 0; b < nb; b++)
                {
                    var off = nb == 1 ? Vector2.Zero : side * (b == 0 ? -1f : 1f) * dr * 0.42f;
                    for (int k = 0; k < 3; k++)
                    {
                        float a = _spinPh[i] + k * Mathf.Tau / 3f + b; float depth = Mathf.Cos(a);
                        if (depth <= 0.05f) continue;
                        var o = off + side * Mathf.Sin(a) * w;
                        _t.DrawLine(c + o + dir * dr * 1.1f, tip + o, new Color(InkC, 0.6f * depth), Mathf.Max(1f, w * 0.5f));
                    }
                    if (heat > 0.03f) _t.DrawLine(c + off + dir * W * 0.4f, tip + off, new Color(1f, 0.38f, 0.1f, 0.5f * heat), w * 2f);
                }
                if (fine && t < 0.25f)
                    for (int k = 0; k < 2; k++)
                    {
                        float ph = (SimTime * 5f + k / 2f) % 1f;
                        Casing(c - dir * dr * 0.3f, dir, side, ph * 0.4f, 0.4f, U * 0.14f, Brass, i * 7 + k + (int)(SimTime * 5f + k / 2f));
                    }
            }
            else if (fine)
            {
                bool heavy = d.Width >= 3;
                Casing(c - dir * dr * 0.4f, dir, side * sg, t, heavy ? 0.7f : 0.5f, U * (heavy ? 0.32f : 0.2f) * Mathf.Min(d.Width, 2), Brass, seed);
                MuzzleSmoke(tip, dir, side, t, heavy ? 0.9f : 0.55f, U * 0.26f * Mathf.Min(d.Width, 3), heavy ? 3 : 2, seed);
            }
            if (heat > 0.03f) Glow.Disc(_t, tip - dir * U * 0.2f, U * (0.2f + 0.14f * d.Width) * (0.6f + 0.6f * heat), new Color(1f, 0.42f, 0.12f, 0.55f * heat));
            return;
        }
        // enerji tareti: namlu ucunda dolan ışık, atışta beyaz patlama + halka; plazma/novada büyüyen küre; kafada kızaran soğutucu yay
        bool orb = f.Kind is FireKind.Plasma or FireKind.Thrower;
        float r0 = U * (0.1f + 0.07f * d.Width);
        if (orb)
        {
            float r = r0 * (0.5f + 1.3f * ready) * (0.9f + 0.1f * Mathf.Sin(SimTime * 27f + i));
            Glow.Disc(_t, tip, r * 2.6f, new Color(col, 0.45f * (0.3f + 0.7f * ready)));
            _t.DrawCircle(tip, r, Gfx.Hot(new Color(col, 0.9f), 1.4f));
            _t.DrawCircle(tip, r * 0.45f, new Color(1f, 1f, 0.95f, 0.95f));
        }
        else Glow.Disc(_t, tip, r0 * (1.2f + 1.2f * ready), new Color(col, 0.2f + 0.45f * ready));
        if (t < 0.14f)
        {
            float a = 1f - t / 0.14f;
            Glow.Disc(_t, tip + dir * U * 0.1f, r0 * 5f, Gfx.Hot(new Color(1f, 1f, 1f, a), 1.6f), Glow.Hot);
            Glow.Streak(_t, tip + side * r0 * 6f, side, r0 * 12f, U * 0.12f, new Color(col.Lightened(0.5f), 0.8f * a), Glow.Hot);
        }
        if (fine && t < 0.3f) Glow.Shock(_t, tip + dir * U * 0.2f, r0 * (2f + 9f * t / 0.3f), new Color(col, 0.6f * (1f - t / 0.3f)));
        if (heat > 0.03f) _t.DrawArc(c, dr * 0.9f, dir.Angle() + Mathf.Pi * 0.7f, dir.Angle() + Mathf.Pi * 1.3f, 8, new Color(1f, 0.42f, 0.15f, 0.8f * heat), Mathf.Max(1.4f, dr * 0.18f), true);
    }
}
