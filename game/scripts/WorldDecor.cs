using System.Collections.Generic;
using System.Linq;
using Godot;
using Uzay.Sim;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>
/// Sistem zemini: soluk ızgara, yıldız ve gezegen yörüngeleri, kapılar (karar 435), asteroitler
/// (madene göre renk, kazıldıkça küçülür) ve istasyonlar.
/// Yer tutucu çizim (karar 440): gerçek asteroit/istasyon sanatı sonra; veriler Uzay.Sim'den.
/// </summary>
public partial class WorldDecor : Node2D
{
    private const float U = Units.PixelsPerUnit;
    private Simulation? _sim;
    private readonly Dictionary<int, Vector2[]> _shapes = new();
    private readonly Dictionary<string, Color> _goodColors = new();
    private Font _font = null!;

    /// <summary>Oyuncunun kenetlenebileceği istasyon (halkası parlar).</summary>
    public string? HighlightStation { get; set; }
    /// <summary>Oyuncunun kullanabildiği kapı (halkası parlar).</summary>
    public string? HighlightGate { get; set; }
    /// <summary>Oyuncu gemisinin konumu (kapı aktif/pasif durumu için).</summary>
    public System.Numerics.Vector2? PlayerPos { get; set; }
    /// <summary>Kamera yakınlık kademesi (0 yakın … 3 taktik). Etiketler kademeye göre seçilir (karar 452).</summary>
    public int ZoomTier { get; set; } = 1;
    /// <summary>Sürekli kademe (yumuşak zum): etiketler eşikte çapraz solar.</summary>
    public float TierF { get; set; } = 1f;
    /// <summary>14.12 atlama: yüklenen kapı ve yükleme oranı 0..1 (girdap hızlanır, halka alevlenir).</summary>
    public string? ChargeGate { get; set; }
    public float Charge { get; set; }
    /// <summary>Varış kapısı tepkisi: halka dalgası 1 → 0 söner.</summary>
    public string? PulseGate { get; set; }
    public float Pulse { get; set; }

    public override void _Ready()
    {
        _font = ThemeDB.FallbackFont;
        // sanat turu 7: yıldız yüzeyi gölgelendiricide (konveksiyon, kenar kararması, lekeler). Kalite düşükse gizlenir.
        var img = Image.CreateEmpty(8, 8, false, Image.Format.Rgba8); img.Fill(Colors.White);
        _starSurface = new Sprite2D
        {
            Texture = ImageTexture.CreateFromImage(img), Visible = false,
            Material = new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/star_surface.gdshader") },
        };
        AddChild(_starSurface);
    }

    private Sprite2D _starSurface = null!;

    public void Sync(Simulation sim)
    {
        _sim = sim;
        QueueRedraw();
    }

    private Color GoodColor(string good)
    {
        if (!_goodColors.TryGetValue(good, out var c))
        {
            c = Color.FromString(_sim!.Good(good).Color, new Color(0.7f, 0.7f, 0.7f));
            _goodColors[good] = c;
        }
        return c;
    }

    private Vector2[] Shape(Asteroid a)
    {
        if (_shapes.TryGetValue(a.Id, out var pts)) return pts;
        // Taş biçimi: kimlikten tohumlanmış düzensiz çokgen (her açılışta aynı)
        var rng = new RandomNumberGenerator { Seed = (ulong)(a.Id * 7919 + 13) };
        int n = 9 + a.Variant % 4;
        pts = new Vector2[n];
        for (int i = 0; i < n; i++)
        {
            float ang = Mathf.Tau * i / n + rng.RandfRange(-0.18f, 0.18f);
            pts[i] = Vector2.FromAngle(ang) * rng.RandfRange(0.72f, 1.08f);
        }
        _shapes[a.Id] = pts;
        return pts;
    }

    public override void _Draw()
    {
        QuadsBegin();
        var grid = new Color(1, 1, 1, 0.022f);
        float step = 25 * U, ext = 600 * U;
        for (float v = -ext; v <= ext; v += step)
        {
            DrawLine(new Vector2(v, -ext), new Vector2(v, ext), grid);
            DrawLine(new Vector2(-ext, v), new Vector2(ext, v), grid);
        }
        if (_sim?.CurrentSystem.Nebula is { } neb) DrawNebula(neb);
        if (_sim?.CurrentSystem.Hazard is { } hz) DrawHazard(hz);
        if (_sim is null) return;

        DrawStarAndPlanets(_sim.CurrentSystem);
        DrawMegaBack(_sim.CurrentSystem);
        foreach (var gate in _sim.CurrentSystem.Gates) DrawGate(gate);

        var outline = new Color(0.08f, 0.07f, 0.08f);
        AsteroidsBegin();
        foreach (var a in _sim.Asteroids)
        {
            if (a.Amount <= 0) continue;
            if (a.Good == "gas") { DrawGasCloud(a); continue; }
            float k = 0.45f + 0.55f * Mathf.Sqrt(a.Amount / Mathf.Max(a.StartAmount, 0.01f));
            float r = a.Radius * U * k;
            var center = Units.ToPixels(a.Position);
            var unit = Shape(a);
            var poly = new Vector2[unit.Length + 1];
            for (int i = 0; i < unit.Length; i++) poly[i] = center + unit[i] * r;
            poly[^1] = poly[0];

            var ore = GoodColor(a.Good);
            // 14.12 gerçekçi asteroit (WorldDecor.Asteroids.cs): doku hazırsa eski çokgen çizimin yerine
            if (DrawRealAsteroid(a, r, center, ore)) continue;
            var baseCol = new Color(0.33f, 0.3f, 0.28f).Lerp(ore, 0.14f);
            // sanat turu v0.44: yıldızdan gelen ışık (aydınlık yüz, gölgeli yüz), kraterler, parlayan cevher kristalleri
            var light = (Units.ToPixels(_sim.CurrentSystem.StarPosition) - center).Normalized();
            DrawColoredPolygon(poly[..^1], baseCol.Darkened(0.35f));
            var lit = new Vector2[unit.Length];
            for (int i = 0; i < unit.Length; i++) lit[i] = center + light * r * 0.16f + unit[i] * r * 0.8f;
            DrawColoredPolygon(lit, baseCol);
            for (int i = 0; i < unit.Length; i++) lit[i] = center + light * r * 0.36f + unit[i] * r * 0.48f;
            DrawColoredPolygon(lit, baseCol.Lightened(0.14f));
            for (int i = 0; i < 2 + a.Variant % 2; i++)
            {
                var cp = center + unit[(i * 4 + a.Variant + 1) % unit.Length] * r * 0.38f;
                float cr = r * (0.1f + 0.04f * i);
                DrawCircle(cp, cr, baseCol.Darkened(0.3f));
                DrawArc(cp, cr, light.Angle() + Mathf.Pi - 1.2f, light.Angle() + Mathf.Pi + 1.2f, 8, baseCol.Lightened(0.25f), 1.2f, true);
            }
            for (int i = 0; i < 3; i++)
            {
                var op = center + unit[(i * 3 + a.Variant) % unit.Length] * r * 0.5f;
                float os = r * (0.13f + 0.03f * i);
                var dir = unit[(i * 3 + a.Variant) % unit.Length].Normalized(); var sd = dir.Orthogonal();
                DrawColoredPolygon(new[] { op + dir * os * 1.5f, op + sd * os * 0.7f, op - dir * os * 0.8f, op - sd * os * 0.7f }, ore);
                DrawColoredPolygon(new[] { op + dir * os * 1.5f, op + sd * os * 0.7f, op }, ore.Lightened(0.35f));
                Glow.Disc(this, op, os * 2.4f, new Color(ore.Lightened(0.2f), 0.3f + 0.12f * Mathf.Sin((float)Time.GetTicksMsec() / 600f + a.Id + i)));
            }
            DrawPolyline(poly, outline, 2.5f, true);
        }

        AsteroidsEnd();
        foreach (var st in _sim.Stations) DrawStation(st);
        DrawHulks((float)Time.GetTicksMsec() / 1000f);
        foreach (var w in _sim.CurrentSystem.Wrecks) DrawWreck(w);
        foreach (var b in _sim.Beacons.Where(b => b.System == _sim.CurrentSystem.Id)) DrawBeacon(b);
        DrawLoreSites(_sim.CurrentSystem);
        DrawSignals();
        DrawAnomalies();
        DrawDerelicts();
        DrawCastaways();
        DrawMerchant();
        DrawUniques();
        DrawTierLabels();
    }

    /// <summary>Benzersiz olay yeri: dönen çift halka, pembe-beyaz sekiz köşeli yıldız, ad ve adım ipucu.</summary>
    private void DrawUniques()
    {
        float t = Time.GetTicksMsec() / 1000f;
        foreach (var u in Uzay.Sim.World.Uniques.Here(_sim!))
        {
            var p = Units.ToPixels(new System.Numerics.Vector2(u.X, u.Y));
            var c = new Color(1f, 0.45f, 0.85f);
            float r = Uzay.Sim.World.Uniques.Reach * U;
            DrawCircle(p, r, new Color(c, 0.05f));
            for (int k = 0; k < 2; k++)
            {
                float rot = t * (k == 0 ? 0.4f : -0.25f);
                float rr = r * (k == 0 ? 0.55f : 0.85f);
                for (int q = 0; q < 6; q++) DrawArc(p, rr, rot + q * Mathf.Tau / 6, rot + q * Mathf.Tau / 6 + 0.6f, 8, new Color(c, 0.7f - 0.25f * k), 2.5f, true);
            }
            var pts = new Vector2[16];
            float pulse = 1f + 0.12f * Mathf.Sin(t * 3f);
            for (int q = 0; q < 16; q++) pts[q] = p + Vector2.FromAngle(t * 0.2f + q * Mathf.Pi / 8) * (q % 2 == 0 ? 44f : 16f) * pulse;
            DrawColoredPolygon(pts, new Color(1f, 0.8f, 0.95f, 0.9f));
            DrawCircle(p, 9f, Colors.White);
            string name = TranslationServer.Translate("UNIQUE_" + u.Id.ToUpperInvariant());
            DrawString(_font, p + new Vector2(-250, -r - 16), name, HorizontalAlignment.Center, 500, 30, c);
        }
    }

    /// <summary>Gezgin tüccar (görev 239): yavaş dönen kargo gemisi, altın halka ve ad.</summary>
    private void DrawMerchant()
    {
        if (_sim!.Mech.Merchant is not { } m || m.System != _sim.CurrentSystem.Id || m.Sold >= 2) return;
        float t = Time.GetTicksMsec() / 1000f;
        var p = Units.ToPixels(new System.Numerics.Vector2(m.X, m.Y));
        DrawSetTransform(p, t * 0.05f, Vector2.One);
        DrawRect(new Rect2(-30, -12, 46, 24), new Color(0.62f, 0.5f, 0.32f));
        DrawRect(new Rect2(-30, -12, 46, 24), new Color(0.12f, 0.1f, 0.08f), false, 2f);
        for (int i = 0; i < 3; i++) DrawRect(new Rect2(-26 + i * 14, -9, 11, 18), new Color(0.78f, 0.62f, 0.36f));
        DrawColoredPolygon(new[] { new Vector2(16, -12), new Vector2(30, 0), new Vector2(16, 12) }, new Color(0.55f, 0.45f, 0.3f));
        DrawCircle(new Vector2(-34, 0), 4f, new Color(1f, 0.75f, 0.35f));
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
        float k = (t * 0.6f) % 1f;
        DrawArc(p, 40f + 10f * k, 0, Mathf.Tau, 40, new Color(1f, 0.82f, 0.35f, 0.55f * (1 - k)), 2f, true);
        DrawString(_font, p + new Vector2(-110, -30), TranslationServer.Translate("MERCHANT_LABEL"), HorizontalAlignment.Center, 220, 14, new Color(1f, 0.85f, 0.45f));
    }

    /// <summary>Kayıp koloni gemisi (görev 216): küçük kapsül, yeşil yardım ışığı, yanıp sönen halka.</summary>
    private void DrawCastaways()
    {
        float t = Time.GetTicksMsec() / 1000f;
        foreach (var c in _sim!.Mech.Castaways)
        {
            if (c.Done || c.System != _sim.CurrentSystem.Id) continue;
            var p = Units.ToPixels(new System.Numerics.Vector2(c.X, c.Y));
            DrawSetTransform(p, t * 0.15f, Vector2.One);
            DrawRect(new Rect2(-16, -7, 32, 14), new Color(0.55f, 0.55f, 0.5f));
            DrawRect(new Rect2(-16, -7, 32, 14), new Color(0.1f, 0.1f, 0.1f), false, 2f);
            DrawRect(new Rect2(-22, -4, 6, 8), new Color(0.4f, 0.4f, 0.38f));
            DrawCircle(new Vector2(6, 0), 3f, new Color(0.6f, 0.85f, 1f));
            DrawSetTransform(Vector2.Zero, 0, Vector2.One);
            float blink = Mathf.Sin(t * 4f) > 0 ? 1f : 0.2f;
            DrawCircle(p + new Vector2(0, -12), 3.5f, new Color(0.4f, 1f, 0.5f, blink));
            DrawArc(p, 30f + 8f * ((t * 0.8f) % 1f), 0, Mathf.Tau, 40, new Color(0.4f, 1f, 0.5f, 0.5f * (1 - (t * 0.8f) % 1f)), 2f, true);
            DrawString(_font, p + new Vector2(-90, -26), TranslationServer.Translate("CASTAWAY_LABEL"), HorizontalAlignment.Center, 180, 14, new Color(0.6f, 1f, 0.65f));
        }
    }

    /// <summary>Terk edilmiş dev gemiler (görev 177): soluk, karartılmış gövde çizimi + yanıp sönen işaret ışığı ve ad.</summary>
    private void DrawDerelicts()
    {
        float t = Time.GetTicksMsec() / 1000f;
        foreach (var d in Uzay.Sim.World.Derelicts.Here(_sim!))
        {
            if (d.Done) continue;
            var design = Uzay.Sim.World.Fleet.FindDesign(_sim!, d.Design);
            if (design is null) continue;
            var c = Units.ToPixels(new System.Numerics.Vector2(d.X, d.Y));
            float r = design.Radius * U;
            if (!design.Hull.Custom && ShipArt.Hull(design.Hull.Id) is not null)
                DrawHulkArt(design.Hull.Id, "", c, r, d.Angle + t * 0.01f, (uint)(d.X * 13 + d.Y * 7), 999f, 1f, false, 2, 0.12f, 0f); // terk edilmiş: soğuk, hafif çatlak
            else if (false && !design.Hull.Custom && ShipArt.Hull(design.Hull.Id) is { } art)
            {
                var sz = art.Lit.GetSize();
                float k = r * 2.1f / Mathf.Max(sz.X, sz.Y);
                DrawSetTransform(c, d.Angle + t * 0.01f, Vector2.One * k);
                DrawTextureRect(art.Lit, new Rect2(-sz / 2, sz), false, new Color(0.42f, 0.42f, 0.48f, 0.9f));
                DrawSetTransform(Vector2.Zero, 0, Vector2.One);
            }
            else DrawCircle(c, r * 0.6f, new Color(0.3f, 0.3f, 0.35f, 0.7f));
            float blink = (Mathf.Sin(t * 2.5f) > 0.6f) ? 1f : 0.25f;
            DrawCircle(c + new Vector2(r * 0.3f, -r * 0.2f), 4f, new Color(1f, 0.35f, 0.25f, blink));
            DrawArc(c, r * 1.15f, t * 0.2f, t * 0.2f + Mathf.Tau, 48, new Color(0.7f, 0.75f, 0.85f, 0.25f), 2f, true);
            DrawString(_font, c + new Vector2(-100, -r * 1.2f - 8), TranslationServer.Translate("DERELICT_LABEL") + ": " + TranslationServer.Translate(design.Blueprint.NameKey),
                HorizontalAlignment.Center, 200, 14, new Color(0.75f, 0.8f, 0.9f));
        }
    }

    /// <summary>Anomaliler (görev 149): türe göre renkli, dönen kesikli halka; taranınca soluk.</summary>
    private void DrawAnomalies()
    {
        float t = Time.GetTicksMsec() / 1000f;
        foreach (var a in Uzay.Sim.World.Anomalies.Here(_sim!))
        {
            var c = Units.ToPixels(new System.Numerics.Vector2(a.X, a.Y));
            float r = Uzay.Sim.World.Anomalies.Radius * U;
            var col = a.Kind switch
            {
                "gravity" => new Color(0.75f, 0.5f, 1f),
                "wormhole" => new Color(1f, 0.45f, 0.85f),
                "ion_storm" => new Color(0.4f, 0.85f, 1f),
                _ => new Color(0.6f, 1f, 0.7f),
            };
            if (a.Scanned) col.A = 0.25f;
            DrawCircle(c, r, new Color(col.R, col.G, col.B, a.Scanned ? 0.03f : 0.07f));
            for (int i = 0; i < 3; i++)
            {
                float rr = r * (0.35f + 0.3f * i) + Mathf.Sin(t * 1.5f + i) * 4f;
                float rot = t * (0.3f + 0.15f * i) * (i % 2 == 0 ? 1 : -1);
                for (int k = 0; k < 8; k++)
                    DrawArc(c, rr, rot + k * Mathf.Tau / 8, rot + k * Mathf.Tau / 8 + 0.45f, 6, col, 2f, true);
            }
            if (!a.Scanned)
                DrawString(_font, c + new Vector2(-60, -r - 8), TranslationServer.Translate("ANOMALY_" + a.Kind.ToUpperInvariant()),
                    HorizontalAlignment.Center, 120, 14, col);
        }
    }

    private int _pingSeen;
    private double _pingStart = -10;

    /// <summary>Sinyaller (görev 107-108): titreşen camgöbeği eşkenar dörtgen; ping dalgası oyuncudan genişler.</summary>
    private void DrawSignals()
    {
        if (_sim is null) return;
        double now = Time.GetTicksMsec() / 1000.0;
        if (_sim.Mech.PingFlash != _pingSeen) { _pingSeen = _sim.Mech.PingFlash; _pingStart = now; }
        float t = (float)(now - _pingStart);
        if (t < 1.4f && PlayerPos is { } pp)
        {
            float range = Uzay.Sim.World.Signals.PingRange * U * Mathf.Min(t / 1.2f, 1f);
            if (_sim.PlayerShip is { } ps) range = Uzay.Sim.World.Signals.Range(ps) * Uzay.Sim.World.Research.PingRange(_sim) * U * Mathf.Min(t / 1.2f, 1f);
            DrawArc(Units.ToPixels(pp), range, 0, Mathf.Tau, 96, new Color(0.45f, 0.95f, 1f, 0.6f * (1 - t / 1.4f)), 4f, true);
        }
        float pulse = 0.55f + 0.45f * Mathf.Sin((float)now * 4f);
        foreach (var sg in Uzay.Sim.World.Signals.Visible(_sim))
        {
            var c = Units.ToPixels(new System.Numerics.Vector2(sg.X, sg.Y));
            float r = 9f;
            var col = new Color(0.45f, 0.95f, 1f, pulse);
            DrawColoredPolygon(new[] { c + new Vector2(0, -r), c + new Vector2(r, 0), c + new Vector2(0, r), c + new Vector2(-r, 0) }, col);
            DrawArc(c, Uzay.Sim.World.Signals.ResolveRange * U, 0, Mathf.Tau, 48, new Color(0.45f, 0.95f, 1f, 0.25f), 2f, true);
            if (ZoomTier <= 2) DrawString(_font, c + new Vector2(14, 5), TranslationServer.Translate("SIGNAL_LABEL"), HorizontalAlignment.Left, -1, 15, col);
        }
    }

    /// <summary>
    /// Yakınlığa göre etiket (karar 452): istasyon ve kapı adları her kademede; ortadan itibaren maden alanlarının
    /// malları; uzak/taktik kademede yıldızın üstünde sistem adı. Yazı ekranda hep aynı boyda kalır.
    /// </summary>
    private void DrawTierLabels()
    {
        if (_sim is null) return;
        float fa1 = CameraRig.FadeIn(TierF, 1f), fa2 = CameraRig.FadeIn(TierF, 2f);
        if (fa1 > 0.02f)
        {
            // maden alanları: yakın kayaları kümele, kümedeki malları say
            var clusters = new List<(Vector2 Sum, int N, List<string> Goods)>();
            foreach (var a in _sim.Asteroids)
            {
                if (a.Amount <= 0) continue;
                var p = Units.ToPixels(a.Position);
                int idx = clusters.FindIndex(c => (c.Sum / c.N).DistanceTo(p) < 70 * U);
                if (idx < 0) clusters.Add((p, 1, new List<string> { a.Good }));
                else
                {
                    var c = clusters[idx];
                    if (!c.Goods.Contains(a.Good)) c.Goods.Add(a.Good);
                    clusters[idx] = (c.Sum + p, c.N + 1, c.Goods);
                }
            }
            foreach (var c in clusters.Where(c => c.N >= 2))
                WorldLabel(c.Sum / c.N, string.Join(" + ", c.Goods.Select(g => Tr("GOOD_" + g.ToUpperInvariant()))),
                    new Color(c.Goods.Count == 1 ? GoodColor(c.Goods[0]).Lightened(0.35f) : new Color(0.9f, 0.85f, 0.75f), fa1), 18);
        }
        if (fa2 > 0.02f)
        {
            var sys = _sim.CurrentSystem;
            WorldLabel(Units.ToPixels(sys.StarPosition) + new Vector2(0, -16 * U), sys.Name, new Color(1f, 0.88f, 0.6f, fa2), 26);
        }
    }

    /// <summary>Ekranda sabit boyda kalan dünya etiketi: kamera yakınlığına göre ters ölçeklenir.</summary>
    private void WorldLabel(Vector2 anchor, string text, Color col, int size = 22)
    {
        float z = GetViewport().GetCamera2D()?.Zoom.X ?? 1f;
        float s = Mathf.Clamp(1f / Mathf.Max(z, 0.05f), 0.6f, 4f);
        var sz = _font.GetStringSize(text, HorizontalAlignment.Left, -1, size);
        DrawSetTransform(anchor, 0, new Vector2(s, s));
        var pos = new Vector2(-sz.X / 2, 0);
        DrawStringOutline(_font, pos, text, HorizontalAlignment.Left, -1, size, 6, new Color(0, 0, 0, col.A));
        DrawString(_font, pos, text, HorizontalAlignment.Left, -1, size, col);
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    /// <summary>Gaz bulutu (GDD MVP: 1 gaz bulutu): üst üste binen yarı saydam yuvarlaklar, yavaş nefes alır.</summary>
    private void DrawGasCloud(Uzay.Sim.World.Asteroid a)
    {
        float k = 0.5f + 0.5f * Mathf.Sqrt(a.Amount / Mathf.Max(a.StartAmount, 0.01f));
        float r = a.Radius * U * k * 1.3f;
        var c = Units.ToPixels(a.Position);
        float t = (float)Time.GetTicksMsec() / 1000f;
        var col = GoodColor(a.Good);
        var unit = Shape(a);
        for (int i = 0; i < unit.Length; i++)
        {
            float br = 1f + 0.06f * Mathf.Sin(t * 0.7f + i + a.Id);
            Glow.Disc(this, c + unit[i] * r * 0.75f, r * 0.9f * br, new Color(col, 0.22f));
        }
        Glow.Disc(this, c, r * 1.1f, new Color(col.Lightened(0.3f), 0.35f));
        DrawArc(c, r * 1.2f, 0, Mathf.Tau, 40, new Color(col, 0.12f), 2f, true);
    }

    /// <summary>Enkaz/ganimet (karar 326, 330): hurda parçaları + kargo ikonu + nabız halkası; oyuncu enkazı amber.</summary>
    /// <summary>
    /// Bulutsu (görev 46): üst üste binen yumuşak lekeler, yavaşça kayar. Seed sistemden gelir, her açılışta aynı şekil.
    /// İyon mavi, toz kehribar; sınır ince kesik halkayla belirtilir (oyun etkisi olduğu için okunur olmalı).
    /// </summary>
    private void DrawNebula(Uzay.Sim.World.Nebula n)
    {
        var c = Units.ToPixels(n.Center);
        float r = n.Radius * U;
        bool ion = n.Kind == "ion";
        var col = ion ? new Color(0.35f, 0.6f, 1f) : new Color(1f, 0.52f, 0.22f);
        var rng = new RandomNumberGenerator { Seed = (ulong)(_sim!.CurrentSystem.Id * 7919 + 3) };
        float t = (float)Time.GetTicksMsec() / 1000f;
        if (ShaderFx) NebulaZone(c, r, col, ion ? new Color(0.5f, 0.35f, 1f) : new Color(1f, 0.3f, 0.2f), _sim.CurrentSystem.Id);
        else for (int i = 0; i < 26; i++)
        {
            float a = rng.Randf() * Mathf.Tau + t * 0.01f * (i % 3 - 1);
            float d = Mathf.Sqrt(rng.Randf()) * r * 0.8f;
            float br = r * rng.RandfRange(0.25f, 0.5f);
            var p = c + Vector2.FromAngle(a) * d;
            Glow.Disc(this, p, br * 1.5f, new Color(i % 4 == 0 ? col.Lightened(0.25f) : col, 0.09f));
        }
        for (int i = 0; i < 40; i++)
        {
            var p = c + Vector2.FromAngle(rng.Randf() * Mathf.Tau) * Mathf.Sqrt(rng.Randf()) * r;
            DrawCircle(p, rng.RandfRange(1f, 2.5f), new Color(col.Lightened(0.4f), 0.35f));
        }
        float seg = Mathf.Tau / 48;
        for (int i = 0; i < 48; i += 2) DrawArc(c, r, i * seg + t * 0.02f, (i + 1) * seg + t * 0.02f, 4, new Color(col, 0.35f), 2f, true);
        WorldLabel(c + new Vector2(0, -r - 14), Tr(ion ? "NEBULA_ION" : "NEBULA_DUST"), new Color(col.Lightened(0.3f), 0.9f), 20);
    }

    /// <summary>Kurtarma kapsülü: küçük kapsül + yayılan sinyal halkaları (görev 39).</summary>
    private void DrawBeacon(Uzay.Sim.World.RescueBeacon b)
    {
        var c = Units.ToPixels(b.Position);
        float t = (float)Time.GetTicksMsec() / 1000f;
        for (int i = 0; i < 3; i++)
        {
            float k = (t * 0.6f + i / 3f) % 1f;
            DrawArc(c, U * (1.5f + k * 9f), 0, Mathf.Tau, 48, new Color(0.4f, 1f, 0.55f, (1 - k) * 0.6f), 2f, true);
        }
        DrawCircle(c, U * 1.1f, new Color(0.08f, 0.07f, 0.08f));
        DrawCircle(c, U * 0.9f, new Color(0.85f, 0.8f, 0.7f));
        DrawCircle(c, U * 0.35f, new Color(0.4f, 1f, 0.55f, 0.6f + 0.4f * Mathf.Sin(t * 6)));
        WorldLabel(c + new Vector2(0, -3 * U), string.Format(Tr("WORLD_BEACON"), b.Officers.Count, b.Crew), new Color(0.6f, 1f, 0.7f), 20);
    }

    private void DrawWreck(Uzay.Sim.World.Wreck w)
    {
        var c = Units.ToPixels(w.Position);
        float t = (float)Time.GetTicksMsec() / 1000f;
        if (w.Fragment) { DrawFragment(w, c, t); return; }
        {
            // 14.12 eleştiri 4: gerçek gemi parçalarından enkaz (WorldDecor.Wrecks.cs)
            uint seed = (uint)(w.Id * 7919 + 13);
            string hull = w.Hull ?? WreckHulls[seed % WreckHulls.Length];
            string style = w.Style ?? (w.Cargo.ContainsKey("iron_ore") ? "korsan" : "");
            float rad = (w.Radius > 0 ? w.Radius : 3.2f + seed % 3) * U;
            float age = (w.FromPlayer ? Uzay.Sim.World.Salvage.PlayerWreckLife : Uzay.Sim.World.Salvage.LootLife) - w.Life;
            if (ShipArt.Hull(hull, style) is not null || ShipArt.Hull(hull) is not null)
            {
                DrawHulkArt(hull, style, c, rad, w.Angle + seed % 7, seed, Mathf.Max(0, age), 1f, true, rad > 6 * U ? 3 : 2);
                var good0 = w.Cargo.Count > 0 ? w.Cargo.Keys.First() : "";
                if (ShipArt.Icon("goods_" + good0) is { } icon0)
                {
                    float bob = Mathf.Sin(t * 2f + w.Id) * 3f;
                    var ip = c + new Vector2(-12, -rad * 1.5f - 30 + bob);
                    DrawCircle(ip + new Vector2(12, 12), 16, new Color(0.03f, 0.05f, 0.08f, 0.65f));
                    DrawArc(ip + new Vector2(12, 12), 16, 0, Mathf.Tau, 24, w.FromPlayer ? new Color(1f, 0.7f, 0.25f, 0.8f) : new Color(0.6f, 0.9f, 1f, 0.8f), 1.5f, true);
                    DrawTextureRect(icon0, new Rect2(ip, new Vector2(24, 24)), false);
                }
                return;
            }
        }
        var rng = new RandomNumberGenerator { Seed = (ulong)(w.Id * 7919 + 13) };
        var ink = new Color(0.08f, 0.07f, 0.08f);
        for (int i = 0; i < 4; i++)
        {
            var o = new Vector2(rng.RandfRange(-1.5f, 1.5f), rng.RandfRange(-1.5f, 1.5f)) * U;
            float a = rng.Randf() * Mathf.Tau + t * (0.2f + i * 0.05f);
            float sz = rng.RandfRange(0.6f, 1.1f) * U;
            var pts = new Vector2[4];
            for (int k = 0; k < 4; k++) pts[k] = c + o + Vector2.FromAngle(a + k * Mathf.Tau / 4 + (k % 2) * 0.4f) * sz;
            DrawColoredPolygon(pts, new Color(0.42f, 0.4f, 0.38f));
            DrawPolyline(new[] { pts[0], pts[1], pts[2], pts[3], pts[0] }, ink, 1.5f, true);
        }
        float pulse = 0.5f + 0.5f * Mathf.Sin(t * 3f + w.Id);
        var ring = w.FromPlayer ? new Color(1f, 0.7f, 0.25f) : new Color(0.6f, 0.9f, 1f);
        DrawArc(c, 2.6f * U + pulse * 4, 0, Mathf.Tau, 32, new Color(ring, 0.45f + 0.45f * pulse), 3f, true);
        var good = w.Cargo.Count > 0 ? w.Cargo.Keys.First() : "";
        if (ShipArt.Icon("goods_" + good) is { } icon)
            DrawTextureRect(icon, new Rect2(c + new Vector2(-14, -2.6f * U - 34), new Vector2(28, 28)), false);
    }

    /// <summary>Kazıda kopan parça: dönen küçük kaya, mal renginde parıltı; ömrü bitmeye yakın söner.</summary>
    private void DrawFragment(Uzay.Sim.World.Wreck w, Vector2 c, float t)
    {
        var rng = new RandomNumberGenerator { Seed = (ulong)(w.Id * 104729 + 7) };
        var ink = new Color(0.08f, 0.07f, 0.08f);
        string good = w.Cargo.Count > 0 ? w.Cargo.Keys.First() : "";
        var glint = good == "crystal" ? new Color(0.55f, 0.9f, 1f) : new Color(1f, 0.72f, 0.4f);
        float fade = Mathf.Clamp(w.Life / 8f, 0.25f, 1f);
        float a = rng.Randf() * Mathf.Tau + t * 0.8f;
        float sz = 0.9f * U;
        var pts = new Vector2[6];
        for (int k = 0; k < 6; k++) pts[k] = c + Vector2.FromAngle(a + k * Mathf.Tau / 6) * sz * rng.RandfRange(0.7f, 1.15f);
        DrawCircle(c, sz * 2.2f, new Color(glint, 0.12f * fade));
        DrawColoredPolygon(pts, new Color(0.5f, 0.45f, 0.4f, fade));
        DrawPolyline(new[] { pts[0], pts[1], pts[2], pts[3], pts[4], pts[5], pts[0] }, new Color(ink, fade), 1.5f, true);
        float pulse = 0.5f + 0.5f * Mathf.Sin(t * 5f + w.Id);
        DrawCircle(c + Vector2.FromAngle(a) * sz * 0.3f, 2.5f + pulse * 1.5f, new Color(glint, fade));
    }

    private void DrawStation(Station st)
    {
        var c = Units.ToPixels(st.Position);
        float r = st.Def.Radius * U;
        if (DemoStationGrid > 0)
        {
            if (st == _sim!.Stations.FirstOrDefault()) DrawStationGrid(st, c, r, (float)Time.GetTicksMsec() / 1000f);
            return;
        }
        var ink = new Color(0.08f, 0.07f, 0.08f);
        var metal = new Color(0.55f, 0.52f, 0.5f);
        var warm = new Color(0.86f, 0.55f, 0.3f);

        // kenetlenme halkası (kesikli)
        bool hi = HighlightStation == st.Id;
        var ringCol = hi ? new Color(0.5f, 1f, 0.6f, 0.9f) : new Color(1f, 1f, 1f, 0.1f);
        int seg = 48;
        for (int i = 0; i < seg; i += 2)
            DrawArc(c, r, Mathf.Tau * i / seg, Mathf.Tau * (i + 1) / seg, 4, ringCol, hi ? 3f : 2f, true);

        float t = (float)Time.GetTicksMsec() / 1000f;
        if (Gfx.Q >= 1 || ZoomTier <= 1) DrawStationRich(st, c, r, t); // 14.12: ayrıntılı katmanlı istasyon
        else
        {
            var art = ShipArt.World("stations", "station_" + StationArtKind(st));
            var lvArt = StationLevelArt(st); // Blender seviye sprite'ı: kodla seviye süsü yerine
            if (lvArt is not null) DrawStationSprite(lvArt, c, r, t * 0.012f + st.Id.Length * 0.9f);
            else DrawStationLevel(st, c, r, t, ink, metal);
            if (art is not null && lvArt is null)
            {
                float sz = r * 1.9f;
                DrawSetTransform(c, t * 0.05f + st.Id.Length * 0.9f, Vector2.One);
                var rect = new Rect2(-sz / 2, -sz / 2, sz, sz);
                DrawTextureRect(art.Lit, rect, false);
                if (art.Emit is not null) DrawTextureRect(art.Emit, rect, false, new Color(1, 1, 1, 0.9f));
                DrawSetTransform(Vector2.Zero, 0, Vector2.One);
            }
        }

        WorldLabel(c + new Vector2(0, -r - 12), StationName(st) + (st.Level > 1 ? "  " + new string('◆', st.Level - 1) : ""), hi ? new Color(0.6f, 1f, 0.7f) : new Color(1f, 0.92f, 0.8f));
        if (st.Level >= 4 && Gfx.Q < 1) // fener: tepede yanıp sönen ışık
        {
            var top = c + new Vector2(0, -r * 1.02f);
            DrawCircle(top, U * 0.6f, ink);
            DrawCircle(top, U * 0.42f, new Color(1f, 0.85f, 0.4f, 0.6f + 0.4f * Mathf.Sin(t * 3f)));
            DrawCircle(top, U * 1.6f, new Color(1f, 0.85f, 0.4f, 0.12f));
        }
    }

    /// <summary>
    /// İstasyon seviyesi (karar 322): 2. seviye dış yaşam halkası, 3. seviye dört iskele kolu ve ışıkları,
    /// 4. seviye ikinci halka ve fener. Sprite'ın altına çizilir, istasyon büyümüş görünür.
    /// </summary>
    private void DrawStationLevel(Station st, Vector2 c, float r, float t, Color ink, Color metal)
    {
        if (st.Level < 2) return;
        float spin = -t * 0.03f + st.Id.Length;
        float hr = r * 0.88f;
        for (int i = 0; i < 6; i++)
        {
            float a0 = spin + Mathf.Tau * i / 6f;
            DrawArc(c, hr, a0, a0 + Mathf.Tau / 6f * 0.78f, 16, ink, U * 1.5f, true);
            DrawArc(c, hr, a0, a0 + Mathf.Tau / 6f * 0.78f, 16, metal, U * 1.05f, true);
            DrawCircle(c + Vector2.FromAngle(a0 + 0.3f) * hr, U * 0.18f, new Color(1f, 0.85f, 0.55f, 0.8f));
        }
        if (st.Level >= 3)
            for (int i = 0; i < 4; i++)
            {
                var dir = Vector2.FromAngle(spin * 0.5f + Mathf.Pi / 4 + i * Mathf.Pi / 2);
                var a = c + dir * r * 0.55f; var b = c + dir * r * 1.12f;
                DrawLine(a, b, ink, U * 0.9f); DrawLine(a, b, metal.Lightened(0.1f), U * 0.55f);
                DrawCircle(b, U * 0.55f, ink); DrawCircle(b, U * 0.38f, new Color(0.45f, 1f, 0.6f, 0.6f + 0.4f * Mathf.Sin(t * 2 + i)));
            }
        if (st.Level >= 4)
            DrawArc(c, r * 1.12f, 0, Mathf.Tau, 64, new Color(metal, 0.7f), U * 0.4f, true);
    }

    /// <summary>Çizim türü: arketip (galaksi istasyonları) ya da başlangıç istasyonları için kimlikten.</summary>
    public static string StationArtKind(Station st)
    {
        if (DemoStationKind is not null) return DemoStationKind; // bulutta görsel kontrol: --station-kind=mining
        var k = st.Def.Kind;
        if (!string.IsNullOrEmpty(k)) return k;
        return st.Def.Id.Contains("forge") ? "forge" : st.Def.Id.Contains("mining") ? "mining" : "trade";
    }

    public static string StationName(Station st) => string.Format(TranslationServer.Translate(st.Def.NameKey), st.Def.NameArg);

    private Color Col(string hex, Color fallback) => Color.FromString(hex, fallback);

    /// <summary>Yıldız (türüne göre renk, katmanlı parıltı; karar 269) ve gezegenler (karar 362-363, yer tutucu).</summary>
    private void DrawStarAndPlanets(StarSystem sys)
    {
        var g = _sim!.Galaxy;
        var starDef = g.Def.StarTypes.FirstOrDefault(t => t.Id == sys.StarType);
        var sc = Col(starDef?.Color ?? "#ffd76a", new Color(1, 0.85f, 0.4f));
        float sr = (starDef?.Size ?? 26) * U;
        var c = Units.ToPixels(sys.StarPosition);
        float t = (float)Time.GetTicksMsec() / 1000f;

        foreach (var p in sys.Planets)
        {
            DrawArc(c, p.Orbit * U, 0, Mathf.Tau, 128, new Color(1, 1, 1, 0.05f), 2f, true);
        }
        // sanat turu v0.44: taç (geniş yumuşak ışık), dönen ışınlar, yüzey lekeleri, kenar parlaması
        Glow.Disc(this, c, sr * 6f, new Color(sc, 0.16f));
        Glow.Disc(this, c, sr * 3.2f, new Color(sc, 0.3f));
        for (int k = 0; k < 10; k++)
        {
            float ra = k * Mathf.Tau / 10 + t * 0.03f + Mathf.Sin(k * 2.1f) * 0.2f;
            float rl = sr * (2.2f + 0.7f * Mathf.Sin(t * 0.5f + k * 1.7f));
            var rd = Vector2.FromAngle(ra);
            Glow.Streak(this, c + rd * (sr * 0.8f + rl), rd, rl, sr * 0.5f, new Color(sc.Lightened(0.2f), 0.2f));
        }
        Glow.Disc(this, c, sr * 1.5f + Mathf.Sin(t * 1.3f) * 3f, new Color(sc.Lightened(0.25f), 0.75f), Glow.Hot);
        DrawCircle(c, sr, sc);
        for (int k = 0; k < 7; k++)
        {
            float ga = k * 0.9f + t * 0.02f; float gd = sr * (0.25f + 0.08f * (k % 4));
            Glow.Disc(this, c + Vector2.FromAngle(ga) * gd, sr * (0.3f + 0.05f * (k % 3)), new Color(k % 3 == 0 ? sc.Darkened(0.18f) : sc.Lightened(0.35f), 0.5f));
        }
        Glow.Disc(this, c, sr * 0.75f, new Color(sc.Lightened(0.6f), 0.85f), Glow.Hot);
        _starSurface.Visible = Settings.VfxScale > 0.3f;
        if (_starSurface.Visible)
        {
            _starSurface.Position = c;
            _starSurface.Scale = Vector2.One * (sr * 2.02f / 8f);
            var sm = (ShaderMaterial)_starSurface.Material;
            sm.SetShaderParameter("base_col", sc);
            sm.SetShaderParameter("seed", (float)(sys.Name.GetHashCode() % 97));
        }
        if (Settings.VfxScale > 0.3f)
        {
            // taç püskürmeleri: yüzeyden yükselip sönen yaylar (her biri kendi döngüsünde)
            for (int k = 0; k < 4; k++)
            {
                float period = 7f + k * 2.3f;
                float ph = Mathf.PosMod(t + k * 3.1f, period) / period;           // 0..1
                int turn = (int)((t + k * 3.1f) / period);
                float ang = (turn * 2.399f + k * 1.7f) % Mathf.Tau;
                float grow = Mathf.Sin(ph * Mathf.Pi);                              // yüksel, sön
                var bp = c + Vector2.FromAngle(ang) * sr * 0.98f;
                DrawSetTransform(bp, ang + Mathf.Pi / 2, new Vector2(1f, 0.6f + grow));
                DrawArc(Vector2.Zero, sr * 0.22f, Mathf.Pi, Mathf.Tau, 14, new Color(sc.Lightened(0.45f), 0.75f * grow), 2.5f + 2f * grow, true);
                DrawSetTransform(Vector2.Zero, 0, Vector2.One);
                Glow.Disc(this, bp + Vector2.FromAngle(ang) * sr * 0.2f * grow, sr * 0.5f, new Color(sc.Lightened(0.3f), 0.35f * grow), Glow.Hot);
            }
            // kullanıcı 14.12 "yıldızlar yansın": kenar boyunca dalgalanan alev dilleri (iki frekanslı titreşim) + yavaş dönen taç ışınları
            int tongues = 26;
            for (int k = 0; k < tongues; k++)
            {
                float ang = k * Mathf.Tau / tongues + t * 0.035f + 0.2f * Mathf.Sin(t * 0.7f + k * 1.9f);
                float lick = 0.5f + 0.3f * Mathf.Sin(t * 2.3f + k * 2.7f) + 0.2f * Mathf.Sin(t * 5.1f + k * 4.3f);
                var d = Vector2.FromAngle(ang);
                float len = sr * (0.16f + 0.26f * lick);
                Glow.Streak(this, c + d * (sr * 0.9f + len), d, len * 1.25f, sr * 0.2f, new Color(sc.Lerp(new Color(1f, 0.45f, 0.15f), 0.3f), 0.42f + 0.25f * lick), Glow.Hot);
                if (k % 2 == 0) Glow.Streak(this, c + d * (sr * 0.88f + len * 0.6f), d, len * 0.7f, sr * 0.1f, new Color(1f, 0.98f, 0.85f, 0.5f * lick), Glow.Hot);
            }
            for (int k = 0; k < 8; k++)
            {
                var d = Vector2.FromAngle(k * Mathf.Tau / 8 - t * 0.012f);
                float pul = 0.6f + 0.4f * Mathf.Sin(t * 0.5f + k * 1.3f);
                Glow.Streak(this, c + d * sr * (1.6f + 1.2f * pul), d, sr * (1.2f + 1.2f * pul), sr * 0.34f, new Color(sc.Lightened(0.2f), 0.1f + 0.08f * pul));
            }
            // yüzey kaynaması: hızlı yanıp sönen parlak granüller
            for (int k = 0; k < 14; k++)
            {
                float ga2 = k * 2.399f + t * 0.02f, gd2 = sr * 0.62f * Mathf.Sqrt((k + 0.5f) / 14f);
                float fl = 0.5f + 0.5f * Mathf.Sin(t * (1.6f + 0.23f * k) + k * 3.1f);
                Glow.Disc(this, c + Vector2.FromAngle(ga2) * gd2, sr * 0.13f, new Color(1f, 0.97f, 0.85f, 0.4f * fl), Glow.Hot);
            }
            // yüzeyde gezen sıcak hücreler
            for (int k = 0; k < 5; k++)
            {
                float a = t * (0.05f + 0.01f * k) + k * 1.26f;
                Glow.Disc(this, c + Vector2.FromAngle(a) * sr * (0.35f + 0.1f * Mathf.Sin(t * 0.3f + k)), sr * 0.22f, new Color(sc.Lightened(0.7f), 0.35f));
            }
        }

        MoonsBegin(sys, c, sc);
        foreach (var p in sys.Planets)
        {
            var pt = g.Def.PlanetTypes.FirstOrDefault(x => x.Id == p.Type);
            var pc = Col(pt?.Color ?? "#888888", Colors.Gray);
            var pos = c + Vector2.FromAngle(p.Angle) * p.Orbit * U;
            float r = p.Size * U;
            var toStar = (c - pos).Normalized();
            var pArt = ShipArt.World("planets", "planet_" + p.Type);
            int pIndex = sys.Planets.IndexOf(p);
            var look = Uzay.Sim.World.Celestials.PlanetLook(g.Seed, sys.Id, pIndex, p.Type);
            // atmosfer ışıması + halkanın arka yarısı
            if (ShaderFx) { Glow.Disc(this, pos, r * 1.3f, new Color(pc.Lightened(0.3f), 0.1f)); Atmosphere(pos, r, toStar, p.Type, pc); }
            else Glow.Disc(this, pos, r * 1.45f, new Color(pc.Lightened(0.3f), 0.35f));
            float ringTilt = 0.32f + 0.1f * (pIndex % 3), ringRot = 0.4f + pIndex * 0.7f;
            _ringToStar = toStar;
            if (look.Ring) DrawRing(pos, r, ringRot, ringTilt, pc, true);
            DrawMoons(pIndex, pos, r, toStar, ringRot, ringTilt, back: true);
            // 14.12 gerçekçi yüzey (PlanetArt): hazırsa eski çizimin yerine; gaz devinin bantları halka düzlemine paralel
            _wxAxis = p.Type == "gas" ? ringRot : 0f; _wxSeed = (g.Seed * 131 + sys.Id * 31 + pIndex) % 997; _wxRingTilt = look.Ring ? ringTilt : 0f; _wxRingRot = ringRot;
            var real = PlanetArt.Get(p.Type, g.Seed * 131 + sys.Id * 31 + pIndex, r > 120f ? 512 : 256, ref _moonBudget);
            if (real is not null)
            {
                // gölgelendirici yüzeyi çizerken alttaki doku çizilmez (kenarda ince parlak yay olarak sızıyordu)
                if (!(ShaderFx && Settings.VfxScale > 0.3f))
                {
                    DrawSetTransform(pos, p.Type == "gas" ? ringRot : toStar.Angle(), Vector2.One);
                    DrawTextureRect(real.Albedo, new Rect2(-r, -r, r * 2f, r * 2f), false);
                    DrawSetTransform(Vector2.Zero, 0, Vector2.One);
                }
                _realSurface = true;
                PlanetWeather(pos, r, toStar, pc, p.Type, pIndex, t);
                _realSurface = false;
                _nightEmit = real.Emit; _nightEmitAngle = toStar.Angle();
                PlanetExtras(pos, r, toStar, pc, look.Ring, look.Moons, ringRot, ringTilt, pIndex, t);
                _nightEmit = null;
                continue;
            }
            if (pArt is not null)
            {
                // çizimin ışıklı yüzü +X: yıldıza döndür (176 px disk / 192 px kare)
                float size = r * 2f * 192f / 176f;
                DrawSetTransform(pos, toStar.Angle(), Vector2.One);
                var rect = new Rect2(-size / 2, -size / 2, size, size);
                DrawTextureRect(pArt.Lit, rect, false);
                if (pArt.Emit is not null) DrawTextureRect(pArt.Emit, rect, false);
                DrawSetTransform(Vector2.Zero, 0, Vector2.One);
                PlanetWeather(pos, r, toStar, pc, p.Type, pIndex, t);
                PlanetExtras(pos, r, toStar, pc, look.Ring, look.Moons, ringRot, ringTilt, pIndex, t);
                continue;
            }
            DrawCircle(pos, r, pc.Darkened(0.35f));
            DrawCircle(pos + toStar * r * 0.22f, r * 0.78f, pc);
            DrawArc(pos, r, 0, Mathf.Tau, 48, new Color(0.08f, 0.07f, 0.08f), 3f, true);
            PlanetExtras(pos, r, toStar, pc, look.Ring, look.Moons, ringRot, ringTilt, pIndex, t);
        }
        MoonsEnd();
    }

    /// <summary>
    /// Gezegen havası (v0.44 animasyon): disk üstünde kayan bulut şeritleri (diskin içinde kalır), gaz devinde hızlı bantlar ve
    /// fırtına lekesi, lavda nabız atan çatlak ışığı, buzda kutup ışığı, okyanusta güneş parıltısı; hepsinin üstünde gece yüzü gölgesi.
    /// </summary>
    private void PlanetWeather(Vector2 pos, float r, Vector2 toStar, Color pc, string type, int index, float t)
    {
        if (Settings.VfxScale <= 0.3f) return;
        bool gas = type == "gas";
        // 14.12 eleştiri 3: gölgelendirici hava katmanı (bulut, fırtına, şimşek, aurora, kum/kül) eski çizimlerin yerine
        bool wx = ShaderFx;   // 14.12: kayalık gezegen de gölgelendiricide (kraterler)
        if (wx) PlanetClouds(pos, r, toStar, pc, type, index, t);
        int bands = wx ? 0 : gas ? 6 : type is "ocean" or "rock" or "desert" ? 4 : type == "ice" ? 3 : 0;
        // 14.12 gerçekçi yüzey: bantlar dokuda; havasız kayalık gezegende bulut yok
        if (_realSurface && (gas || type == "rock")) bands = 0;
        if (_realSurface && type is "desert" or "ice") bands = 1;
        if (_realSurface && type == "ocean") bands = 2;
        var cloud = type switch { "gas" => pc.Lightened(0.35f), "desert" => new Color(0.95f, 0.85f, 0.65f), _ => new Color(1f, 1f, 1f) };
        for (int b = 0; b < bands; b++)
        {
            float lat = ((b + 0.5f) / bands * 2f - 1f) * 0.82f;                   // -1..1
            float half = Mathf.Sqrt(Mathf.Max(0f, 1f - lat * lat)) * r * 0.96f;   // o enlemde diskin yarı genişliği
            float speed = (gas ? 0.09f : 0.035f) * (b % 2 == 0 ? 1f : -0.7f);
            for (int k = 0; k < (gas ? 2 : 3); k++)
            {
                float u = Mathf.PosMod(t * speed + k * 0.37f + b * 0.21f + index * 0.13f, 1f);   // 0..1 boyunca kayar
                float x = (u * 2f - 1f) * half;
                float len = half * (gas ? 0.9f : 0.42f) * (0.7f + 0.3f * Mathf.Sin(b * 2.1f + k));
                float fade = Mathf.Sin(u * Mathf.Pi);                                // kenarda incelip kaybolur
                float l = Mathf.Min(len, (half - Mathf.Abs(x)) * 1.6f);
                if (l < 2f) continue;
                Glow.Streak(this, pos + new Vector2(x + l * 0.5f, lat * r), Vector2.Right, l, r * (gas ? 0.13f : 0.09f), new Color(cloud, (gas ? 0.22f : 0.3f) * fade));
            }
        }
        if (wx) { }
        else if (gas)
        {
            float u = Mathf.PosMod(t * 0.02f + index * 0.3f, 1f);
            Glow.Disc(this, pos + new Vector2((u * 2f - 1f) * r * 0.6f, r * 0.28f), r * 0.2f, new Color(pc.Darkened(0.3f), 0.55f * Mathf.Sin(u * Mathf.Pi)));
        }
        else if (type == "lava")
        {
            for (int k = 0; k < 5; k++)
            {
                var lp = pos + Vector2.FromAngle(k * 1.9f + index) * r * (0.25f + 0.11f * k);
                Glow.Disc(this, lp, r * 0.2f, new Color(1f, 0.5f, 0.15f, 0.25f + 0.22f * Mathf.Sin(t * 1.1f + k * 1.3f)), Glow.Hot);
            }
        }
        else if (type == "ice")
        {
            for (int k = 0; k < 2; k++)
                DrawArc(pos, r * (0.86f - 0.1f * k), -Mathf.Pi / 2 - 0.7f + 0.2f * Mathf.Sin(t * 0.4f + k), -Mathf.Pi / 2 + 0.7f + 0.2f * Mathf.Cos(t * 0.3f + k), 14,
                    new Color(0.4f, 1f, 0.75f, 0.2f + 0.12f * Mathf.Sin(t * 0.9f + k * 2f)), r * 0.06f, true);
        }
        if (type == "ocean")
            Glow.Disc(this, pos + toStar * r * 0.45f, r * 0.22f, new Color(1f, 1f, 0.95f, 0.3f + 0.08f * Mathf.Sin(t * 1.7f)), Glow.Hot);
        // kullanıcı 14.12: bazı gezegenler kendi ekseninde dönsün. Yüzey lekeleri bir yönde kayar, kenara yaklaşınca daralıp arkaya geçer (küre hissi).
        if (!wx && index % 3 != 2 && !(_realSurface && type == "rock"))
        {
            float rotSpeed = (gas ? 0.11f : 0.05f) * (index % 2 == 0 ? 1f : -1f) * (1f + 0.3f * (index % 4));
            var spot = type switch { "gas" => pc.Darkened(0.28f), "lava" => new Color(0.12f, 0.06f, 0.05f), "ice" => new Color(0.75f, 0.9f, 1f), "ocean" => new Color(0.25f, 0.55f, 0.3f), "desert" => pc.Darkened(0.3f), _ => pc.Darkened(0.35f) };
            for (int k = 0; k < 6; k++)
            {
                float lon = t * rotSpeed + k * 1.047f + index * 0.7f;
                float cz = Mathf.Cos(lon); if (cz <= 0.05f) continue;                 // arka yüz
                float lat = Mathf.Sin(k * 2.3f + index) * 0.6f;
                float cl = Mathf.Sqrt(1f - lat * lat);
                var sp = pos + new Vector2(Mathf.Sin(lon) * cl, lat) * r * 0.9f;
                float w = r * (0.16f + 0.07f * (k % 3));
                DrawSetTransform(sp, 0, new Vector2(Mathf.Max(0.15f, cz), 1f));       // kenarda yatayda daralır
                float sa = _realSurface ? 0.45f : 1f;
                Glow.Disc(this, Vector2.Zero, w, new Color(spot, 0.5f * cz * sa), Glow.Hot);
                Glow.Disc(this, new Vector2(w * 0.7f, w * 0.3f), w * 0.6f, new Color(spot, 0.4f * cz * sa), Glow.Hot);
                DrawSetTransform(Vector2.Zero, 0, Vector2.One);
            }
        }
        // atmosfer olayları: siklon (dönen sarmal), gece yüzünde şimşek, lav püskürmesi, toz fırtınası
        if (wx && type != "lava") { }
        else if (type is "ocean" or "gas" or "desert" || type == "rock" && !_realSurface)
        {
            float cu = Mathf.PosMod(t * 0.012f + index * 0.37f, 1f);
            var cp = pos + new Vector2((cu * 2f - 1f) * r * 0.55f, -r * 0.3f + r * 0.12f * Mathf.Sin(index * 1.7f));
            float ca = Mathf.Sin(cu * Mathf.Pi), cr = r * 0.2f;
            var cc = type == "desert" ? new Color(0.9f, 0.75f, 0.5f) : type == "gas" ? pc.Lightened(0.5f) : new Color(1f, 1f, 1f);
            for (int arm = 0; arm < 3; arm++)
            {
                float a0 = -t * 0.5f + arm * Mathf.Tau / 3f;
                var pts = new Vector2[9];
                for (int q = 0; q < 9; q++) { float f = q / 8f; pts[q] = cp + Vector2.FromAngle(a0 + f * 2.6f) * cr * (0.15f + 0.85f * f); }
                DrawPolyline(pts, new Color(cc, 0.5f * ca), r * 0.035f, true);
            }
            DrawCircle(cp, cr * 0.12f, new Color(0f, 0f, 0f, 0.4f * ca));
            // şimşek: gece yüzünde kısa, düzensiz parlamalar
            for (int k = 0; k < 3; k++)
            {
                float cyc = t * (0.9f + 0.37f * k) + index * 2.1f + k * 5.3f;
                int tick = (int)cyc; float fr = cyc - tick;
                uint hsh = (uint)(tick * 2654435761u + (uint)(k * 97 + index * 131));
                if (hsh % 5 != 0 || fr > 0.22f) continue;
                float la = (hsh >> 4) % 628 / 100f, ld = 0.2f + (hsh >> 12) % 40 / 100f;
                var lp = pos - toStar * r * 0.45f + Vector2.FromAngle(la) * r * ld * 0.6f;
                if (lp.DistanceTo(pos) > r * 0.9f) continue;
                float fa = fr < 0.06f || fr > 0.12f && fr < 0.18f ? 1f : 0.3f;
                Glow.Disc(this, lp, r * 0.16f, new Color(0.8f, 0.9f, 1f, 0.75f * fa), Glow.Hot);
            }
        }
        else if (type == "lava")
        {
            // püskürme: kenardan yükselen kor yayı, birkaç saniyede bir
            float period = 9f + index * 1.7f, ph = Mathf.PosMod(t + index * 3f, period) / period;
            if (ph < 0.35f)
            {
                float g2 = Mathf.Sin(ph / 0.35f * Mathf.Pi);
                float ea = ((int)((t + index * 3f) / period) * 2.4f + index) % Mathf.Tau;
                var ep = pos + Vector2.FromAngle(ea) * r * 0.97f;
                DrawSetTransform(ep, ea + Mathf.Pi / 2, new Vector2(1f, 0.5f + 1.2f * g2));
                DrawArc(Vector2.Zero, r * 0.16f, Mathf.Pi, Mathf.Tau, 12, new Color(1f, 0.6f, 0.2f, 0.9f * g2), 2f + 2f * g2, true);
                DrawSetTransform(Vector2.Zero, 0, Vector2.One);
                Glow.Disc(this, ep, r * 0.3f, new Color(1f, 0.5f, 0.15f, 0.6f * g2), Glow.Hot);
            }
        }
        // gece yüzü: PlanetNight (WorldDecor.Moons.cs) küre gölgesiyle çizer
    }

    /// <summary>Halka: eğik elips, iki bant; arka yarı gezegenden önce, ön yarı sonra çizilir.</summary>
    private Vector2 _ringToStar;
    private void DrawRing(Vector2 pos, float r, float rot, float tilt, Color pc, bool back)
    {
        DrawSetTransform(pos, rot, new Vector2(1f, tilt));
        float a0 = back ? Mathf.Pi : 0f, a1 = back ? Mathf.Tau : Mathf.Pi;
        // 14.12: halka mikro yapısı. Tek kalın bant yerine onlarca ince halkacık; parlaklık ve saydamlık halkacıktan halkacığa değişir,
        // arada koyu boşluklar (bölünme) var. Renk dışa doğru soğur.
        const int N = 26;
        for (int i = 0; i < N; i++)
        {
            float u = i / (float)(N - 1);
            float rr = r * (1.32f + 0.78f * u);
            uint h = (uint)(i * 2654435761u + 77u); h ^= h >> 13; h *= 1274126177u; float rnd = ((h >> 8) & 0xffff) / 65535f;
            float gap = u > 0.56f && u < 0.63f ? 0.08f : u > 0.86f && u < 0.89f ? 0.2f : 1f;     // ana bölünme + dış ince boşluk
            float dens = (0.35f + 0.65f * rnd) * gap * (u < 0.12f ? 0.35f + u * 5f : 1f) * (u > 0.9f ? 0.5f : 1f);
            var c = pc.Lightened(0.25f + 0.3f * rnd).Lerp(new Color(0.8f, 0.82f, 0.88f), u * 0.35f);
            DrawArc(Vector2.Zero, rr, a0, a1, 56, new Color(c, 0.7f * dens), r * 0.78f / N * 1.08f, true);
            // v0.69: gezegenin gölgesi halkaya düşer (yıldızın tersi yönde, gezegen eninde şerit); halkacık başına tek koyu yay
            if (_ringToStar == Vector2.Zero) continue;
            var away = (-_ringToStar).Normalized().Rotated(-rot);
            const int S = 40; int first = -1, last = -1;
            for (int k = 0; k <= S; k++)
            {
                float a = a0 + (a1 - a0) * k / S;
                var p = new Vector2(rr * Mathf.Cos(a), rr * tilt * Mathf.Sin(a));
                if (p.Dot(away) > 0f && Mathf.Abs(p.Cross(away)) < r * 0.97f) { if (first < 0) first = k; last = k; }
            }
            if (first >= 0 && last > first)
                DrawArc(Vector2.Zero, rr, a0 + (a1 - a0) * first / S, a0 + (a1 - a0) * last / S, 14, new Color(0f, 0f, 0.02f, 0.78f), r * 0.78f / N * 1.12f, true);
        }
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    /// <summary>Gece yüzü gölgesi, kenar ışığı, halkanın ön yarısı ve yörüngedeki aylar.</summary>
    private void PlanetExtras(Vector2 pos, float r, Vector2 toStar, Color pc, bool ring, int moons, float ringRot, float ringTilt, int index, float t)
    {
        PlanetNight(pos, r, toStar, pc);
        // yıldıza bakan kenarda ince ışık yayı
        if (!ShaderFx) DrawArc(pos, r * 0.985f, toStar.Angle() - 1.1f, toStar.Angle() + 1.1f, 24, new Color(1f, 1f, 1f, 0.22f), 2f, true);
        if (ring) DrawRing(pos, r, ringRot, ringTilt, pc, false);
        // aylar (14.12): WorldDecor.Moons.cs; sayı Moons.For'dan gelir, PlanetLook.Moons artık kullanılmaz
        DrawMoons(index, pos, r, toStar, ringRot, ringTilt, back: false);
    }

    /// <summary>Kapı (karar 264, 435): sahip renginde dönen parçalı halka; oyuncu yakınsa aktif (parlak, hızlı).</summary>
    private void DrawGate(Gate gate)
    {
        var g = _sim!.Galaxy;
        var c = Units.ToPixels(gate.Position);
        float r = g.Def.GateRadius * U;
        var dest = g[gate.ToSystem];
        var owner = g.Faction(_sim.CurrentSystem.Owner);
        var col = Uzay.Sim.World.AncientGates.IsAncient(gate) ? new Color(0.35f, 0.95f, 1f) : Col(owner.Color, Colors.Gray); // kadim kapı turkuaz (görev 180)
        bool near = PlayerPos is { } pp && System.Numerics.Vector2.Distance(pp, gate.Position) < 60f;
        bool usable = HighlightGate == gate.Id;
        float t = (float)Time.GetTicksMsec() / 1000f;
        float ch = ChargeGate == gate.Id ? Charge : 0f;
        float pu = PulseGate == gate.Id ? Pulse : 0f;
        if (ch > 0 || pu > 0) { usable = true; near = true; }
        float spin = t * (usable ? 2.4f : near ? 1.0f : 0.25f) + ch * ch * t * 6f;
        var ink = new Color(0.08f, 0.07f, 0.08f);

        // iç alan
        DrawCircle(c, r * 0.92f, new Color(usable ? new Color(0.5f, 0.95f, 1f) : col, usable ? 0.28f : near ? 0.14f : 0.06f));
        if (Settings.VfxScale > 0.3f)
        {
            // girdap: içeri doğru kıvrılan ışık kolları + nabız; yaklaşınca hızlanır ve parlar
            var vcol = usable ? new Color(0.6f, 1f, 1f) : col.Lightened(0.35f);
            float power = (usable ? 1f : near ? 0.6f : 0.28f) + ch * 1.6f + pu * 1.2f;
            Glow.Disc(this, c, r * (0.75f + 0.05f * Mathf.Sin(t * 2f)), new Color(vcol, 0.22f * power));
            if (ShaderFx) GateVortex(c, r, vcol, power, spin * 1.6f);
            else for (int arm = 0; arm < 3; arm++)
                for (int k = 0; k < 9; k++)
                {
                    float f = k / 9f;                                              // 0 kenar, 1 merkez
                    float a = spin * 0.8f + arm * Mathf.Tau / 3 + f * 2.6f;
                    var vp = c + Vector2.FromAngle(a) * r * 0.86f * (1f - f);
                    Glow.Disc(this, vp, r * (0.16f - 0.1f * f), new Color(vcol, (0.5f - 0.3f * f) * power), Glow.Hot);
                }
            Glow.Disc(this, c, r * 0.2f, new Color(1f, 1f, 1f, 0.5f * power), Glow.Hot);
            // içeri çekilen zerreler
            for (int k = 0; k < 10; k++)
            {
                float u = Mathf.PosMod(t * (0.25f + 0.5f * power) + k * 0.1f, 1f);
                var vp = c + Vector2.FromAngle(k * 2.4f + u * 1.5f) * r * 1.05f * (1f - u);
                DrawCircle(vp, 1.6f, new Color(vcol, (1f - u) * power));
            }
        }
        // dış gövde halkası: çizim varsa kadim taş-metal çerçeve (halka yarıçapı 122/320 px)
        var gArt = ShipArt.World("gates", "gate_ring");
        if (gArt is not null)
        {
            float sz = r * 1.15f * 320f / 122f;
            DrawSetTransform(c, -spin * 0.1f, Vector2.One);
            var rect = new Rect2(-sz / 2, -sz / 2, sz, sz);
            DrawTextureRect(gArt.Lit, rect, false);
            if (gArt.Emit is not null) DrawTextureRect(gArt.Emit, rect, false, new Color(1, 1, 1, usable ? 1f : near ? 0.7f : 0.35f));
            DrawSetTransform(Vector2.Zero, 0, Vector2.One);
        }
        else
        {
            DrawArc(c, r * 1.15f, 0, Mathf.Tau, 64, ink, r * 0.34f, true);
            DrawArc(c, r * 1.15f, 0, Mathf.Tau, 64, new Color(0.45f, 0.43f, 0.42f), r * 0.24f, true);
        }
        // dönen parçalar (sahip rengi)
        int seg = 8;
        for (int i = 0; i < seg; i++)
        {
            float a0 = spin + Mathf.Tau * i / seg;
            DrawArc(c, r * 1.15f, a0, a0 + Mathf.Tau / seg * 0.55f, 8, near || usable ? col.Lightened(0.25f) : col.Darkened(0.2f), r * 0.14f, true);
        }
        // ışık noktaları
        for (int i = 0; i < 4; i++)
        {
            var lp = c + Vector2.FromAngle(-spin * 0.5f + i * Mathf.Pi / 2) * r * 1.42f;
            DrawCircle(lp, r * 0.07f, usable ? new Color(0.6f, 1f, 1f) : new Color(1f, 0.85f, 0.5f, near ? 1f : 0.5f));
        }

        if (ch > 0 || pu > 0) DrawGateSurge(c, r, ch, pu, t);
        string label = (Uzay.Sim.World.AncientGates.IsAncient(gate) ? "◈ " : "→ ") + (dest.Visited ? dest.Name : "?");
        if (Uzay.Sim.World.GateClosure.IsClosed(_sim, gate))
        {
            // kapalı kapı (görev 40): kırmızı mühür çaprazı + kalan süre
            bool pass = !Uzay.Sim.World.GateClosure.Blocks(_sim, gate);
            var red = pass ? new Color(1f, 0.8f, 0.3f, 0.8f) : new Color(1f, 0.3f, 0.25f, 0.85f);
            DrawArc(c, r * 0.95f, 0, Mathf.Tau, 48, red, r * 0.08f, true);
            DrawLine(c + new Vector2(-r, -r) * 0.6f, c + new Vector2(r, r) * 0.6f, red, r * 0.1f, true);
            DrawLine(c + new Vector2(-r, r) * 0.6f, c + new Vector2(r, -r) * 0.6f, red, r * 0.1f, true);
            label += "  " + string.Format(Tr(pass ? "GATE_CLOSED_PASS" : "GATE_CLOSED"), _sim.ClosedGates[gate.Id] / 60f);
            WorldLabel(c + new Vector2(0, -r * 1.6f - 10), label, red);
            return;
        }
        WorldLabel(c + new Vector2(0, -r * 1.6f - 10), label, usable ? new Color(0.6f, 1f, 1f) : new Color(1f, 0.92f, 0.8f));
    }
}
