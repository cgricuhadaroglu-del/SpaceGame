using Godot;
using Uzay.Sim.Data;
using Uzay.Sim.Combat;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;

namespace Uzay.Game;

/// <summary>
/// Gemiyi çizer. Çizimi olan gövde/parça sprite (normal map + kontur shader) ile, olmayan yer tutucu
/// kutu ile çizilir. Işıklı pencereler ve motor alevi ayrı, ışıktan etkilenmeyen katmanda (EmitView).
/// Konum/dönüş her karede ara değerli simülasyon durumundan atanır.
/// </summary>
public partial class ShipView : Node2D
{
    private const float U = Units.PixelsPerUnit;

    /// <summary>F3: hız vektörü (yeşil) ve hedef yön (sarı) çizgileri.</summary>
    public static bool ShowDebug;

    private static Shader? _outlineShader;
    private ShaderMaterial _material = null!;
    private ShaderMaterial _roomMaterial = null!;
    private static Shader? _paintShader;
    private float _paintK = -1f;
    private static readonly bool NoPaint = System.Linq.Enumerable.Contains(OS.GetCmdlineUserArgs(), "--no-paint");   // önce/sonra karşılaştırması

    /// <summary>Boya dokusu gücü (v0.70, shaders/paint.gdshaderinc): ırkın malzemesine göre. Kehribar boyalı metal ve Korsan
    /// pası en fırçalı, Mavi sırlı seramik yumuşak, Sayıcılar mat panel neredeyse düz.</summary>
    internal static float PaintK(string look) => RaceKind(look) switch { 1 => 0.5f, 2 => 1f, 3 => 0.7f, 4 => 0.85f, 5 => 0.25f, _ => 0.9f };
    private EmitView? _emit;

    public Ship? Ship { get; private set; }
    public bool IsPlayer { get; set; }
    /// <summary>Filo gemisi: yeşil kesikli halka + görev harfi (karar 312).</summary>
    public bool IsWingman { get; set; }
    /// <summary>Düşman (karar 239): halka rengi + şekil ipucu; renk körü kipinde turuncu, yüksek kontrastta kalın.</summary>
    public bool IsHostile { get; set; }
    /// <summary>Oyuncu boyası (karar 370): gövdeyi bu renge çalar, oyuncu halkası da bu renkte olur.</summary>
    public Color? Paint { get; set; }
    /// <summary>Amblem biçimi (0-7), -1 yok.</summary>
    public int Emblem { get; set; } = -1;
    /// <summary>Geminin altında görünen ad (karar 309).</summary>
    public string? NameLabel { get; set; }

    /// <summary>İsabet titreşimi (0..1); MainGfx olaylardan verir, kendiliğinden söner.</summary>
    public float Jolt;
    /// <summary>14.12 kapı atlaması: dünya içi giriş/çıkış efekti. Ofset (px, dünya), boyuna gerilme (0 = yok), görünürlük.</summary>
    public Vector2 WarpOffset;
    public float WarpStretch;
    public float WarpAlpha = 1f;
    public float? WarpAngle;

    public override void _Ready()
    {
        _outlineShader ??= GD.Load<Shader>("res://shaders/ship_outline.gdshader");
        _material = new ShaderMaterial { Shader = _outlineShader };
        Material = _material;

        // v0.65: iç odalar ışıktan etkilenmeyen kendi katmanında (HDR'li ve HDR'siz aynı ton; iç mekân kendi ışığıyla aydınlanır)
        _paintShader ??= GD.Load<Shader>("res://shaders/ship_paint.gdshader");
        _roomMaterial = new ShaderMaterial { Shader = _paintShader };   // v0.70: ışıksız + boya dokusu
        _rooms = new Layer { Paint = DrawRooms, Name = "Rooms", Material = _roomMaterial };
        AddChild(_rooms);
        _ilive = new Layer { Paint = DrawInteriorLive, Name = "RoomLife", Material = new CanvasItemMaterial { LightMode = CanvasItemMaterial.LightModeEnum.Unshaded } };
        AddChild(_ilive);
        _gunLayer = new Layer { Paint = DrawGuns, Name = "Guns", UseParentMaterial = true };   // v0.62: geri tepen namlu dilimleri
        AddChild(_gunLayer);
        _live = new Layer { Paint = DrawLive, Name = "Live" };
        AddChild(_live);
        _lamps = new Layer { Paint = DrawLamps, Name = "Lamps", Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.Add, LightMode = CanvasItemMaterial.LightModeEnum.Unshaded } };
        AddChild(_lamps);
        _emit = new EmitView { Source = this, Name = "Emit" };
        AddChild(_emit);
        _marks = new Layer { Paint = DrawMarks, Name = "Marks", Material = new CanvasItemMaterial { LightMode = CanvasItemMaterial.LightModeEnum.Unshaded } };
        AddChild(_marks);
    }

    /// <summary>Alt çizim katmanı: kendi _Draw'unda verilen yöntemi çağırır.</summary>
    internal sealed partial class Layer : Node2D
    {
        public System.Action<CanvasItem> Paint = null!;
        public override void _Draw() => Paint(this);
    }

    private CanvasItem _t = null!;
    private Layer? _live, _marks, _lamps, _rooms, _ilive;
    private long _sig = long.MinValue, _marksSig = long.MinValue;

    /// <summary>
    /// Önbellek imzası (14.12 performans): gövde+parça çizimi yalnız bu değişince yeniden kurulur. Konum ve dönüş düğüm dönüşümüyle
    /// gelir, yeniden çizim gerektirmez. Parça başına 3 kova (sağlam, hasarlı, yok) + zum katmanı + boya/amblem.
    /// </summary>
    private long Signature()
    {
        if (Ship is null) return 0;
        long h = 17;
        var d = Ship.Design;
        for (int i = 0; i < d.Parts.Count; i++)
        {
            float hp = d.Parts[i].Def.Hp > 0 ? Ship.PartHp[i] / d.Parts[i].Def.Hp : 1f;
            h = h * 31 + (hp <= 0f ? 0 : hp < 0.5f ? 1 : 2);
        }
        h = h * 31 + (long)(_roof * 24) + (_lod ? 7 : 0);
        h = h * 31 + Ship.CellVersion;
        h = h * 31 + InteriorSig();
        h = h * 31 + (Paint?.ToRgba32() ?? 0) + Emblem * 101;
        h = h * 31 + System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(d);
        return h;
    }

    /// <summary>Canlı katmanda her kare çizilecek bir şey var mı (taret, görünür tayfa, yangın/yırtık, kapı, şarjör uyarısı)?</summary>
    private bool HasLive()
    {
        if (Ship is null) return false;
        if (ShowDebug) return true;
        if (_lod) return false;
        if (HasLostCells) return true;
        foreach (var p in Ship.Design.Parts) if (p.Def.Category == PartCategory.Turret) return true;
        if (_roof < 0.75f) return true;   // v0.63: iç görünüm açıkken oda canlılığı (kondansatör, üretici) her gemide
        if (Ship.CrewLog is { } c) { foreach (var f in c.Fire) if (f > 0) return true; if (c.Holes.Count > 0) return true; }
        return Ship.CrewLog is not null; // kapı ve şarjör uyarısı tayfalı gemide
    }

    public void Bind(Ship ship)
    {
        Ship = ship;
        _sig = long.MinValue; _marksSig = long.MinValue;
        BindFire();
        _gunLayer?.QueueRedraw();
        QueueRedraw();
        _rooms?.QueueRedraw(); _ilive?.QueueRedraw();
        _live?.QueueRedraw();
        _lamps?.QueueRedraw();
        _marks?.QueueRedraw();
        _emit?.QueueRedraw();
    }

    /// <summary>Kontur kalınlığını yakınlaştırmaya göre ayarlar (ekranda ~2,5 px kalsın).</summary>
    internal bool _lod;
    private float _roof;
    /// <summary>Çatı kapanma oranı (0 iç düzen görünür, 1 kapalı). EmitView iç parçaların ışığını buna göre kısar.</summary>
    internal float Roof => _roof;
    internal static bool IsExterior(PlacedPart p) => Exterior(p);

    private LightOccluder2D? _occ; private ShipDesign? _occFor;
    /// <summary>Işık kesici (yalnız yüksek kalite): gövde ana hattından elips. Büyük patlama ışığı geminin arkasına gölge düşürür.</summary>
    private void EnsureOccluder()
    {
        if (Gfx.Q < 2 || Ship is not { } sh) { if (_occ is not null) _occ.Visible = false; return; }
        if (_occ is not null && ReferenceEquals(_occFor, sh.Design)) { _occ.Visible = true; return; }
        _occ?.QueueFree();
        var r = HullRect(sh.Design);
        var c = r.GetCenter(); var hx = r.Size.X * 0.42f; var hy = r.Size.Y * 0.42f;
        var pts = new Vector2[12];
        for (int i = 0; i < 12; i++) { float a = i * Mathf.Tau / 12f; pts[i] = c + new Vector2(Mathf.Cos(a) * hx, Mathf.Sin(a) * hy); }
        _occ = new LightOccluder2D { Occluder = new OccluderPolygon2D { Polygon = pts, Closed = true, CullMode = OccluderPolygon2D.CullModeEnum.Clockwise } };
        AddChild(_occ); _occFor = sh.Design;
    }

    public void SetZoom(float zoom)
    {
        EnsureOccluder();
        _zoom = zoom;
        // @2x doku pikseli → ekran pikseli = zoom × 0.5
        float px = Mathf.Clamp(2.5f / (zoom * 0.5f), 1.5f, 8f);
        _material?.SetShaderParameter("outline_px", px);
        float pk = Gfx.Q <= 0 || Ship is null || NoPaint ? 0f : PaintK(Ship.Design.Blueprint.Look ?? Ship.Style ?? "");
        if (pk != _paintK && _material is not null)
        {
            _paintK = pk;
            _material.SetShaderParameter("paint_k", pk); _material.SetShaderParameter("paint_unit", U);
            _roomMaterial.SetShaderParameter("paint_k", pk); _roomMaterial.SetShaderParameter("paint_unit", U);
        }
        // uzak zum ayrıntı düzeyi (görev 175): çok parçalı gemide ekranda seçilemeyen ayrıntıları atla
        // kullanıcı 14.12: uzaklaşınca gemi içi görünmesin. Yakın/orta zumda iç düzen, uzak zumda dış kaplama (çatı) yumuşakça kapanır
        float roof = Mathf.Round(Mathf.SmoothStep(1.1f, 0.82f, zoom) * 24f) / 24f;   // 14.12 yumuşak zum: 24 basamak (kademe görünmez)
        if (!Mathf.IsEqualApprox(roof, _roof)) { _roof = roof; QueueRedraw(); }
        SyncRoomLayers();
        bool lod = zoom < 0.4f && Ship is { } sh && sh.Design.Parts.Count > 30;
        if (lod != _lod) { _lod = lod; QueueRedraw(); _rooms?.QueueRedraw(); SyncRoomLayers(); }
    }

    public void Sync(float alpha) => Sync(alpha, null);

    /// <summary>cull verilirse dışında kalan gemi gizlenir ve yeniden çizilmez (görev 89).</summary>
    public void Sync(float alpha, Rect2? cull)
    {
        if (Ship is null) return;
        Position = Units.ToPixels(Ship.InterpolatedPosition(alpha));
        if (Jolt > 0.01f)
        {
            // madde 4: isabette hafif titreşim (büyük gemide daha az)
            float amp = Jolt * 2.2f / Mathf.Max(1f, Ship.Design.Hull.SizeClass);
            Position += new Vector2(Mathf.Sin(Time.GetTicksMsec() * 0.09f), Mathf.Cos(Time.GetTicksMsec() * 0.113f)) * amp;
            Jolt = Mathf.MoveToward(Jolt, 0f, (float)GetProcessDeltaTime() * 4f);
        }
        if (cull is { } c && !c.HasPoint(Position)) { Visible = false; return; }
        Visible = true;
        EnsureRaceForm();   // 14.12 eleştiri 6: ırk biçim eklentileri
        AnimateRaceForm();
        Rotation = Ship.InterpolatedAngle(alpha);
        // etkisiz gemi (karar 408): soluk + yavaş yanıp sönen
        Modulate = Ship.Disabled ? new Color(0.55f, 0.55f, 0.6f, 0.75f + 0.25f * Mathf.Sin(Time.GetTicksMsec() / 250f)) : Colors.White;
        if (WarpStretch > 0.001f || WarpAlpha < 0.999f || WarpOffset != Vector2.Zero || WarpAngle.HasValue)
        {
            Position += WarpOffset;
            if (WarpAngle is { } wa) Rotation = wa;
            Scale = new Vector2(1f + WarpStretch, 1f / (1f + WarpStretch * 0.35f));
            Modulate = new Color(1f + WarpStretch * 0.6f, 1f + WarpStretch * 0.8f, 1f + WarpStretch, WarpAlpha);
        }
        else if (Scale != Vector2.One) Scale = Vector2.One;
        long sig = Signature();
        if (sig != _sig) { _sig = sig; QueueRedraw(); _lamps?.QueueRedraw(); _gunLayer?.QueueRedraw(); _rooms?.QueueRedraw(); }
        if (_ilive is { Visible: true }) _ilive.QueueRedraw();
        StepFire();
        if (_live is not null && HasLive()) _live.QueueRedraw();
        if (_marks is not null)
        {
            _marks.Rotation = -Rotation; // işaretler ekranda sabit durur, dönüşle yeniden çizilmez
            float z = GetViewport().GetCamera2D()?.Zoom.X ?? 1f;
            long ms = (IsPlayer ? 1 : 0) + (IsWingman ? 2 : 0) + (IsHostile ? 4 : 0) + (Ship.Leader ? 16 : 0) + (Ship.Elite ? 32 : 0) + Settings.AccessMode * 64 + (long)(z * 100) * 256 + (NameLabel?.GetHashCode() ?? 0) * 7919L + (Paint?.ToRgba32() ?? 0);
            if (ms != _marksSig) { _marksSig = ms; _marks.QueueRedraw(); }
        }
        _emit?.QueueRedraw(); // motor alevi girdiye göre değişir
    }

    public override void _Draw()
    {
        if (Ship is null) return;
        var design = Ship.Design;
        var hull = design.Hull;

        // Gövde
        var hullArt = ShipArt.Hull(hull.Id, Ship.Style);
        var cells = HasLostCells ? Ship.Cells : null;
        if (hull.Custom) DrawTileHull(this, design, Paint, Ship?.Style ?? "", cells);
        else if (hullArt is not null && cells is not null)
            DrawHullCarved(this, design, hullArt.Lit, Paint is { } cpaint ? Colors.White.Lerp(cpaint, 0.45f) : Colors.White, cells.IsAlive);
        else if (hullArt is not null)
        {
            DrawTextureRect(hullArt.Lit, HullRect(design).Grow(ShipArt.PadPx), false, Paint is { } paint ? Colors.White.Lerp(paint, 0.45f) : Colors.White);
        }
        else
        {
            var hullFill = new Color(0.30f, 0.34f, 0.40f);
            var hullEdge = new Color(0.12f, 0.13f, 0.16f);
            for (int y = 0; y < hull.Height; y++)
                for (int x = 0; x < hull.Width; x++)
                    if (hull.IsMountCell(x, y) && (cells is null || cells.IsAlive(x, y)))
                    {
                        var rect = CellRect(design, x, y, 1, 1);
                        DrawRect(rect, hullFill);
                        DrawRect(rect, hullEdge, false, 1f);
                    }
        }

        // Parçalar: yarı canın altında hasarlı sprite (karar 429), yok olunca kararmış ve yarı saydam
        for (int i = 0; i < design.Parts.Count; i++)
        {
            var p = design.Parts[i];
            float hpRatio = p.Def.Hp > 0 ? Ship.PartHp[i] / p.Def.Hp : 1f;
            if (cells is not null && Gone(design, i)) continue; // kopan karelerle birlikte gitti
            if (!_lod && InRoomLayer(p.Def))
            {
                // v0.65: oda, kamara ve koridor ışıksız Rooms katmanında çizilir; burada yalnız çatı solarken alttan gövde görünmesin diye koyu zemin
                DrawRect(PartRect(design, p), new Color(0.05f, 0.055f, 0.07f));
                continue;
            }
            if (DrawCrewPart(design, p, hpRatio)) continue;
            if (p.Def.Shape is not null)
            {
                // biçimli zırh kodla çizilir (dosyasız): yarı canın altında koyulaşır, yok olunca kararır
                DrawShapedArmor(this, PartRect(design, p), p.ShapeChar, design.Blueprint.Look ?? Ship?.Style ?? "", p.Def.Tier,
                    hpRatio <= 0f ? new Color(0.35f, 0.3f, 0.3f, 0.6f) : hpRatio < 0.5f ? new Color(0.72f, 0.66f, 0.62f) : null);
                continue;
            }
            if (CodeMaterial(p.Def, design.Blueprint.Look ?? Ship?.Style ?? "") is { } mat)
            {
                // malzeme zırhı (v0.61) kodla çizilir: parça birden çok kareyse kare kare
                var pr = PartRect(design, p);
                Color? mm = hpRatio <= 0f ? new Color(0.35f, 0.3f, 0.3f, 0.6f) : hpRatio < 0.5f ? new Color(0.72f, 0.66f, 0.62f) : null;
                for (float yy = pr.Position.Y; yy < pr.End.Y - 1f; yy += U)
                    for (float xx = pr.Position.X; xx < pr.End.X - 1f; xx += U)
                        DrawMaterialArmor(this, new Rect2(xx, yy, U, U), mat, mm);
                continue;
            }
            if (p.Def.Category == PartCategory.Turret && Ship is not null && !_lod && hpRatio > 0f)
            {
                // v0.59: uçuşta taretin sabit namlulu sprite'ı çizilmez (dönen kod kafasının altında ikinci bir namlu kalıyordu);
                // yerine yalnız taban levhası ve yatak halkası. Sprite atölye paletinde, uzak görünümde ve enkazda kullanılır.
                DrawTurretBase(PartRect(design, p), p.Def.Width, design.Blueprint.Look ?? Ship.Style ?? "", hpRatio < 0.5f);
                continue;
            }
            var art = ShipArt.Part(p.Def.Art, Ship?.Style ?? "");
            if (art is not null)
            {
                Texture2D tex = hpRatio < 0.5f && art.Damaged is not null ? art.Damaged : art.Lit;
                if (hpRatio <= 0f) tex = art.Damaged ?? art.Lit;
                if (hpRatio > 0f && !_lod)
                {
                    // sanat turu 6: temas gölgesi. Parça güverteye yapışık etiket gibi durmasın; sağ alta düşen yumuşak gölge + dipte koyu oturma çizgisi
                    var sr = PartRect(design, p);
                    // 14.12: gölge yönsüz (ortam kapanması). Önbellekli çizim geminin dönüşünden bağımsız; yönlü gölgeyi ışık verir.
                    _ = sr; // v0.48: temas gölgesi artık parça çiziminin içinde (polish.py), kare gölge çift koyuluk yapıyordu
                }
                // v0.62: geri tepen silahın ön dilimi ayrı katmanda kayar (DrawGuns); burada yalnız sabit arka dilim
                if (hpRatio > 0f && Ship is not null && SplitGun(p)) DrawGunBody(this, design, p, tex, CutOf(p.Def, Ship.Style ?? "", tex.GetSize()), Colors.White);
                else
                DrawPartTexture(design, p, tex, null, hpRatio <= 0f ? new Color(0.35f, 0.3f, 0.3f, 0.6f) : Colors.White);
            }
            else
            {
                var rect = PartRect(design, p).Grow(-2f);
                var col = ColorOf(p.Def.Category);
                if (hpRatio <= 0f) col = col.Darkened(0.7f);
                DrawRect(rect, col);
                DrawRect(rect, new Color(0.05f, 0.05f, 0.07f), false, 2f);
            }
        }

        if (!_lod) DrawScorch(design);
        if (!_lod) DrawRoleMarks(design);
        if (!_lod && _roof < 1f) DrawWalls(design);
        if (_roof > 0f) DrawRoof(design, _roof);
        if (_roof > 0.3f && !_lod && cells is null) DrawSpineMotif(design, _roof);
        if (_roof > 0.3f && !_lod && cells is null) DrawSuperstructure(design, _roof);
        if (design.Blueprint.Race == "kul") DrawEmberCracks(design);
        if (Ship.Cells is not null) DrawCellDamage(design); else _torn.Clear();
        if (Emblem >= 0) DrawLivery(design);
    }

    /// <summary>Canlı katman (14.12 performans): taret, tayfa, yangın, kapı, şarjör uyarısı her karede; gövde ve parçalar önbellekte kalır.</summary>
    internal void DrawLive(CanvasItem target)
    {
        if (Ship is null) return;
        _t = target;
        var design = Ship.Design;
        // Taret namluları (dünya açısına göre döner)
        for (int i = 0; i < design.Parts.Count; i++)
        {
            var p = design.Parts[i];
            if (_lod || p.Def.Category != PartCategory.Turret || !Ship.IsPartAlive(i)) continue;
            var c = PartRect(design, p).GetCenter();
            var dir = Vector2.FromAngle(Ship.TurretAngle[i] - Rotation);
            // sanat turu 6: geri tepme. Atıştan hemen sonra namlu geri kaçar, bekleme süresinin ilk dörtte birinde yerine döner.
            // v0.62: geri tepme atış olayından (ShipView.Fire.cs); enerji tareti yalnız hafifçe titrer
            var fp = ProfileOf(p.Def);
            float kick = i < _shotT.Length ? Kick(i, fp, p.Def) * (fp.Energy ? 0.35f : 1f) : 0f;
            // v0.55: kafa ve namlu ırka göre ayrı biçim (ShipView.Turret.cs)
            DrawTurretHead(c, dir, p.Def.Width, kick, design.Blueprint.Look ?? Ship.Style ?? "");
        }

        if (!_lod) DrawPartLife(design);
        if (!_lod) DrawFireFx(design);
        if (!_lod) DrawCellEmbers();
        if (!_lod && _roof < 0.75f) DrawCrew(design);
        if (!_lod) DrawStarved(design);
        if (ShowDebug) DrawDebug();
        _t = this;
    }

    /// <summary>
    /// Parça canlılığı (v0.49): reaktör nabzı, kalkan halkası, tarayıcı süpürmesi, radyatör kızarması, hangar yol ışıkları,
    /// hazır silahta namlu ışığı ve her parçada durum lambası. Canlı katmanda her kare çizilir; hasarlı parçada ışık titrer.
    /// </summary>
    private void DrawPartLife(ShipDesign design)
    {
        float t = Time.GetTicksMsec() / 1000f;
        float heat = Ship.Heat;
        // v0.63: motor ısısı gazı izler (1 sn'de ısınır, 3 sn'de soğur); etkisiz gemide hiçbir parça canlı değil
        float thr = Ship.Disabled ? 0f : Ship.SpoolTime > 0.01f && Ship.Control.Thrust > 0 ? Mathf.Clamp(Ship.Throttle, 0f, 1f) : Mathf.Clamp(Ship.Control.Thrust, 0f, 1f);
        float ldt = Mathf.Clamp(t - _lifeT, 0f, 0.1f);
        _engHeat = Mathf.MoveToward(_engHeat, thr, ldt * (thr > _engHeat ? 1f : 0.33f));
        for (int i = 0; i < design.Parts.Count; i++)
        {
            if (Ship.Disabled) break;
            var p = design.Parts[i];
            if (!Ship.IsPartAlive(i) || Uzay.Sim.World.Logistics.IsCorridor(p.Def) || Uzay.Sim.World.Logistics.IsQuarters(p.Def)) continue;
            var r = PartRect(design, p);
            var c = r.GetCenter();
            float m = Mathf.Min(r.Size.X, r.Size.Y);
            float hp = p.Def.Hp > 0 ? Ship.PartHp[i] / p.Def.Hp : 1f;
            float flick = hp < 0.5f ? 0.55f + 0.45f * Mathf.Sin(t * 23f + i * 1.7f) * Mathf.Sin(t * 7.3f + i) : 1f; // hasarlıysa titrer
            float ph = t + i * 0.73f;
            var fwd = Vector2.FromAngle(Mathf.DegToRad(p.Rot));
            var room = _roof < 0.75f ? RoomOf(p.Def) : Room.None;
            if (room != Room.None) { if (hp > 0.66f) continue; }   // v0.65: oda canlılığı ışıksız RoomLife katmanında (DrawInteriorLive)
            else switch (p.Def.Category)
            {
                case PartCategory.Engine:
                    DrawEngineHeat(p, r, ph, flick);
                    break;
                case PartCategory.Reactor:
                {
                    float k = 0.5f + 0.5f * Mathf.Sin(ph * 2.6f);
                    Glow.Disc(_t, c, m * (0.34f + 0.1f * k), new Color(0.75f, 1f, 0.45f, (0.3f + 0.3f * k) * flick));
                    _t.DrawArc(c, m * 0.2f, ph * 1.4f, ph * 1.4f + 2.2f, 10, new Color(0.95f, 1f, 0.75f, 0.55f * flick), 1.4f, true);
                    _t.DrawArc(c, m * 0.2f, ph * 1.4f + Mathf.Pi, ph * 1.4f + Mathf.Pi + 2.2f, 10, new Color(0.95f, 1f, 0.75f, 0.55f * flick), 1.4f, true);
                    break;
                }
                case PartCategory.Shield:
                {
                    // v0.63: nabız kalkan doluluğuna bağlı; kalkan çökmüşse jeneratör sönük ve yay dönmez
                    float sf = Ship.ShieldMax > 0 ? Mathf.Clamp(Ship.Shield / Ship.ShieldMax, 0f, 1f) : 0f;
                    if (sf <= 0.01f) { Glow.Disc(_t, c, m * 0.26f, new Color(0.5f, 0.9f, 1f, 0.06f)); break; }
                    float k = 0.5f + 0.5f * Mathf.Sin(ph * 1.8f);
                    Glow.Disc(_t, c, m * (0.3f + 0.06f * k), new Color(0.5f, 0.9f, 1f, (0.12f + 0.1f * sf + 0.2f * k * sf) * flick));
                    _t.DrawArc(c, m * 0.33f, -ph * 0.9f, -ph * 0.9f + 0.5f + 1.1f * sf, 10, new Color(0.7f, 0.97f, 1f, 0.6f * flick), 1.3f, true);
                    break;
                }
                case PartCategory.Scanner:
                {
                    float a = ph * 1.5f;
                    var d = Vector2.FromAngle(a);
                    _t.DrawPolygon(new[] { c, c + d.Rotated(-0.3f) * m * 0.42f, c + d * m * 0.44f },
                        new[] { new Color(0.5f, 1f, 0.85f, 0.5f * flick), new Color(0.5f, 1f, 0.85f, 0f), new Color(0.5f, 1f, 0.85f, 0.35f * flick) });
                    _t.DrawLine(c, c + d * m * 0.44f, new Color(0.7f, 1f, 0.9f, 0.75f * flick), 1.2f, true);
                    break;
                }
                case PartCategory.Weapon:
                case PartCategory.MiningLaser:
                {
                    if (p.Def.Category == PartCategory.Weapon) break;   // v0.62: silahın şarj/atış ışığı DrawFireFx'te
                    // hazır ışığı: bekleme bitince namlu ağzında yumuşak ışık, dolarken soluk
                    float period = p.Def.FireRate > 0 ? 1f / p.Def.FireRate : 1f;
                    float ready = Mathf.Clamp(1f - Ship.Cooldown[i] / period, 0f, 1f);
                    var tip = c + fwd * (p.Def.Width * U * 0.5f - 3f);
                    var wc = p.Def.Category == PartCategory.MiningLaser ? new Color(0.85f, 0.6f, 1f) : p.Def.DamageType == Uzay.Sim.Data.DamageType.Energy ? new Color(1f, 0.5f, 0.45f) : new Color(1f, 0.8f, 0.4f);
                    Glow.Disc(_t, tip, U * (0.16f + 0.1f * ready), new Color(wc, (0.15f + 0.4f * ready * (0.8f + 0.2f * Mathf.Sin(ph * 5f))) * flick));
                    break;
                }
                case PartCategory.Hangar:
                    for (int k = 0; k < 3; k++)
                    {
                        float q = (ph * 0.8f + k / 3f) % 1f;
                        var lp = c + fwd * (q - 0.5f) * r.Size.X * 0.7f;
                        _t.DrawCircle(lp + fwd.Orthogonal() * m * 0.3f, 1.3f, new Color(1f, 0.85f, 0.35f, (1f - q) * flick));
                        _t.DrawCircle(lp - fwd.Orthogonal() * m * 0.3f, 1.3f, new Color(1f, 0.85f, 0.35f, (1f - q) * flick));
                    }
                    break;
                case PartCategory.Bridge:
                {
                    float k = 0.5f + 0.5f * Mathf.Sin(ph * 1.2f);
                    Glow.Disc(_t, c + fwd * r.Size.X * 0.18f, m * 0.3f, new Color(0.6f, 0.85f, 1f, (0.12f + 0.12f * k) * flick));
                    break;
                }
                default:
                    if (Uzay.Sim.World.Layout.IsRadiator(p.Def) && heat > 0.05f)
                        Glow.Disc(_t, c, m * 0.45f, new Color(1f, 0.45f, 0.2f, Mathf.Clamp(heat, 0f, 1f) * (0.35f + 0.1f * Mathf.Sin(ph * 4f))));
                    break;
            }
            // durum lambası: sağlam yeşil yavaş, hasarlı kehribar hızlı, ağır hasarlı kırmızı
            if (p.Def.Category is not (PartCategory.Armor or PartCategory.Engine) && m >= U * 0.9f)
            {
                var lamp = hp > 0.66f ? new Color(0.45f, 1f, 0.6f) : hp > 0.33f ? new Color(1f, 0.78f, 0.3f) : new Color(1f, 0.35f, 0.3f);
                // v0.63: sağlam parçanın lambası sabit ve soluk yanar (her parçada yanıp sönme disko etkisi yapıyordu); yalnız hasarlı parça yanıp söner
                float blink = hp > 0.66f ? 0.45f : 0.5f + 0.5f * Mathf.Sign(Mathf.Sin(ph * (hp > 0.33f ? 5f : 9f)));
                var lp = r.Position + new Vector2(U * 0.2f, U * 0.2f);
                _t.DrawCircle(lp, 1.5f, new Color(0, 0, 0, 0.6f));
                _t.DrawCircle(lp, 1f, new Color(lamp, 0.35f + 0.65f * blink));
            }
        }
        _lifeT = t;
    }

    /// <summary>İşaret katmanı (gemiyle dönmez): oyuncu/filo halkası, düşman köşeleri, ad etiketi.</summary>
    internal void DrawMarks(CanvasItem target)
    {
        if (Ship is null) return;
        _t = target;
        var design = Ship.Design;
        var hull = design.Hull;
        // Oyuncu halkası (karar 309, yer tutucu)
        if (IsPlayer)
        {
            float r = Mathf.Max(hull.Width, hull.Height) * U * 0.62f;
            _t.DrawArc(Vector2.Zero, r, 0, Mathf.Tau, 64, Paint is { } pc ? new Color(pc.Lightened(0.2f), 0.6f) : new Color(0.3f, 0.85f, 1f, 0.35f), 2.5f, true);
        }

        int mode = Settings.AccessMode;
        float lw = mode == 2 ? 4f : 2f;
        if (IsWingman)
        {
            // dost: kesikli halka (renk körü kipinde mavi)
            float r = Mathf.Max(hull.Width, hull.Height) * U * 0.62f;
            var col = mode == 1 ? new Color(0.25f, 0.6f, 1f, 0.75f) : mode == 2 ? new Color(1, 1, 1, 0.95f) : new Color(0.45f, 0.95f, 0.5f, 0.55f);
            for (int k = 0; k < 16; k += 2) _t.DrawArc(Vector2.Zero, r, k * Mathf.Tau / 16, (k + 1) * Mathf.Tau / 16, 6, col, lw, true);
        }
        if (IsHostile && mode > 0)
        {
            // düşman: dört köşeli işaret (şekil ipucu), renk körü kipinde turuncu, yüksek kontrastta sarı-siyah
            float r = Mathf.Max(hull.Width, hull.Height) * U * 0.66f;
            var col = mode == 1 ? new Color(1f, 0.6f, 0.1f, 0.9f) : new Color(1f, 0.95f, 0.1f, 1f);
            for (int k = 0; k < 4; k++)
            {
                var dir = Vector2.FromAngle(k * Mathf.Pi / 2 + Mathf.Pi / 4);
                var tip = dir * r;
                var a1 = tip + dir.Rotated(2.5f) * 9;
                var a2 = tip + dir.Rotated(-2.5f) * 9;
                if (mode == 2) _t.DrawPolyline(new[] { a1, tip, a2 }, Colors.Black, lw + 3, true);
                _t.DrawPolyline(new[] { a1, tip, a2 }, col, lw, true);
            }
        }

        // madde 13: uzak zumda takım rengi halkası (yakında gemi kendini anlatır, uzakta renk anlatır)
        float cz = GetViewport().GetCamera2D()?.Zoom.X ?? 1f;
        if (cz < 0.7f && !IsPlayer && Ship.Ai is not (Uzay.Sim.AI.AiKind.Nest or Uzay.Sim.AI.AiKind.Tower))
        {
            float r = Mathf.Max(hull.Width, hull.Height) * U * 0.58f + 3f / cz;
            var team = IsHostile ? (mode == 1 ? new Color(1f, 0.6f, 0.1f) : new Color(1f, 0.3f, 0.25f))
                : IsWingman ? (mode == 1 ? new Color(0.3f, 0.6f, 1f) : new Color(0.45f, 0.95f, 0.5f))
                : new Color(0.8f, 0.82f, 0.85f);
            float k = Mathf.Clamp((0.7f - cz) / 0.3f, 0f, 1f);
            _t.DrawArc(Vector2.Zero, r, 0, Mathf.Tau, 40, new Color(team, (IsHostile || IsWingman ? 0.55f : 0.25f) * k), 1.5f / cz, true);
        }
        // rütbe işareti (madde 5): akın lideri iki köşeli, seçkin yıldız; gemiyle dönmez, gövdenin üstünde
        if (Ship.Leader || Ship.Elite)
        {
            float r = Mathf.Max(hull.Width, hull.Height) * U * 0.5f;
            float sc = Mathf.Clamp(1f / cz, 1f, 3f);
            var rc = IsHostile ? new Color(1f, 0.75f, 0.3f) : new Color(0.75f, 1f, 0.8f);
            var top = new Vector2(0, -r - 22f * sc);
            int n = Ship.Leader ? 2 : 1;
            for (int k = 0; k < n; k++)
            {
                var o = top + new Vector2(0, k * 5f * sc);
                var pts = new[] { o + new Vector2(-6, 0) * sc, o + new Vector2(0, -4) * sc, o + new Vector2(6, 0) * sc };
                _t.DrawPolyline(pts, Colors.Black, 4.5f * sc, true);
                _t.DrawPolyline(pts, rc, 2f * sc, true);
            }
            if (Ship.Elite) _t.DrawCircle(top + new Vector2(0, -8f * sc), 2.6f * sc, rc);
        }
        DrawNameLabel(design);
        _t = this;
    }

    /// <summary>
    /// Çizilmiş gövde (C13) karo ile: iç karo düz, açık kenarlar turuncu şerit, dış köşeler pahlı.
    /// Hücre başına bir çokgen; kenar ve köşe türü <see cref="Uzay.Sim.Ships.CustomHull.OpenEdges"/>'den.
    /// </summary>
    /// <summary>Karo gövde paleti: (dış kaplama, ikinci kaplama, iç güverte, şerit). Irk stili ya da benzersiz gemi görünümü.</summary>
    public static (Color Fill, Color Plate, Color Deck, Color Trim) TilePalette(string look) => look switch
    {
        "mavi" => (new(0.74f, 0.75f, 0.76f), new(0.66f, 0.68f, 0.7f), new(0.84f, 0.86f, 0.88f), new(0.29f, 0.56f, 0.85f)),
        "korsan" => (new(0.27f, 0.23f, 0.21f), new(0.21f, 0.18f, 0.17f), new(0.36f, 0.3f, 0.27f), new(0.78f, 0.24f, 0.18f)),
        "orun" => (new(0.2f, 0.46f, 0.42f), new(0.16f, 0.38f, 0.36f), new(0.3f, 0.58f, 0.52f), new(0.6f, 0.45f, 0.85f)),
        "kul" => (new(0.29f, 0.27f, 0.29f), new(0.22f, 0.2f, 0.22f), new(0.38f, 0.35f, 0.38f), new(0.85f, 0.4f, 0.6f)),
        "kor" => (new(0.22f, 0.18f, 0.16f), new(0.17f, 0.14f, 0.13f), new(0.33f, 0.26f, 0.2f), new(1f, 0.6f, 0.16f)),
        "yolcu" => (new(0.8f, 0.84f, 0.9f), new(0.7f, 0.75f, 0.83f), new(0.9f, 0.93f, 0.97f), new(0.3f, 0.8f, 0.95f)),
        "filiz" => (new(0.3f, 0.46f, 0.26f), new(0.24f, 0.38f, 0.22f), new(0.42f, 0.58f, 0.34f), new(0.75f, 1f, 0.5f)),
        "sur" => (new(0.62f, 0.55f, 0.42f), new(0.54f, 0.47f, 0.36f), new(0.72f, 0.65f, 0.5f), new(1f, 0.82f, 0.35f)),
        "orgu" => (new(0.88f, 0.88f, 0.85f), new(0.1f, 0.1f, 0.12f), new(0.065f, 0.068f, 0.08f), new(0.88f, 0.23f, 0.18f)),
        "gri" => (new(0.34f, 0.34f, 0.37f), new(0.27f, 0.27f, 0.3f), new(0.44f, 0.43f, 0.46f), new(0.75f, 0.62f, 0.72f)),
        _ => (new(0.42f, 0.39f, 0.36f), new(0.36f, 0.33f, 0.31f), new(0.5f, 0.47f, 0.43f), new(0.92f, 0.52f, 0.16f)),
    };

    /// <summary>
    /// Karo gövde (kare kare çizilen gemiler; sanat turu v0.44): dış kaplama + iç güverte zemini, üstten ışık (açık üst/sol kenar,
    /// gölgeli alt/sağ), panel derzleri, perçinler ve dış kenarda stil şeridi. Cosmoteer gibi modüler, kendi stilimizde.
    /// </summary>
    internal static void DrawTileHull(CanvasItem target, ShipDesign design, Color? paint, string style = "", HullCells? cells = null)
    {
        var hull = design.Hull;
        var shape = hull.Layout;
        if (cells is not null)
        {
            // kopmuş kareler şekilden düşer: kenarlar ve pahlar kalan gövdeye göre çizilir
            shape = (string[])shape.Clone();
            for (int yy = 0; yy < shape.Length; yy++)
            {
                var row = shape[yy].ToCharArray();
                for (int xx = 0; xx < row.Length; xx++) if (row[xx] != '.' && !cells.IsAlive(xx, yy)) row[xx] = '.';
                shape[yy] = new string(row);
            }
        }
        var pal = TilePalette(design.Blueprint.Look ?? style);
        var fill = pal.Fill; var plate = pal.Plate;
        var trim = design.Blueprint.Look is null && paint is { } pc ? pc : pal.Trim;
        var dark = new Color(0.1f, 0.09f, 0.09f);
        var lite = new Color(1f, 1f, 1f, 0.16f); var shade = new Color(0f, 0f, 0f, 0.22f);
        float ch = U * 0.38f;
        bool machine = (design.Blueprint.Look ?? style) == "orgu";
        var plateTex = ShipArt.Tile(ShipArt.TileKind(design.Blueprint.Look ?? style));
        var deckTex = machine ? null : ShipArt.Tile("deck");
        var origin = CellRect(design, 0, 0, 1, 1).Position;
        for (int y = 0; y < hull.Height; y++)
            for (int x = 0; x < hull.Width; x++)
            {
                if (!Uzay.Sim.Ships.CustomHull.Filled(shape, x, y)) continue;
                int open = Uzay.Sim.Ships.CustomHull.OpenEdges(shape, x, y);
                var r = CellRect(design, x, y, 1, 1);
                var p0 = r.Position; var p1 = r.Position + new Vector2(r.Size.X, 0); var p2 = r.End; var p3 = r.Position + new Vector2(0, r.Size.Y);
                var pts = new System.Collections.Generic.List<Vector2>();
                // köşe sırası: sol üst (üst+sol açık), sağ üst (üst+sağ), sağ alt (alt+sağ), sol alt (alt+sol)
                void Corner(Vector2 c, Vector2 a, Vector2 b, bool cut) { if (cut) { pts.Add(c + (a - c).Normalized() * ch); pts.Add(c + (b - c).Normalized() * ch); } else pts.Add(c); }
                char cellCh = Uzay.Sim.Ships.CustomHull.At(shape, x, y);
                bool shaped = Uzay.Sim.Ships.CellShapes.IsShaped(cellCh);
                if (shaped) pts.AddRange(ShapePoly(cellCh, r)); // üçgen, pah, yuvarlak köşe: biçimin kendi çokgeni
                else
                {
                Corner(p0, p3, p1, (open & 9) == 9);
                Corner(p1, p0, p2, (open & 3) == 3);
                Corner(p2, p1, p3, (open & 6) == 6);
                Corner(p3, p2, p0, (open & 12) == 12);
                }
                var poly = pts.ToArray();
                bool inner = open == 0 && !shaped;
                // v0.53: dokulu kaplama (derz, perçin, kapak; normal haritalı). Doku gövde ızgarasına oturur, kareler arası süreklidir.
                var sheet = inner ? deckTex : plateTex;
                if (sheet is not null)
                {
                    var uvs = new Vector2[poly.Length];
                    for (int k = 0; k < poly.Length; k++) uvs[k] = (poly[k] - origin) / (U * ShipArt.TileCells);
                    var tint = inner ? pal.Deck.Darkened(0.12f) : fill.Lerp(plate, 0.35f);
                    target.DrawPolygon(poly, new[] { ShipArt.TileTint(tint) }, uvs, sheet);
                }
                else target.DrawColoredPolygon(poly, inner ? pal.Deck.Darkened(((x + y) & 1) * 0.06f) : ((x + y) & 1) == 0 ? fill : plate);
                if (sheet is not null || shaped) { }
                else if (inner)
                {
                    // iç güverte: ızgara zemin (tayfanın yürüdüğü yer), ince derz ve köşe cıvataları
                    target.DrawRect(r.Grow(-0.5f), new Color(0f, 0f, 0f, 0.28f), false, 1f);
                    if (machine)
                    {
                        // Sayıcılar: siyah cam güverte, hücreler arası kırmızı veri izi ve düğüm noktası (tayfa yok, devre var)
                        var cc = r.GetCenter(); var tr = new Color(pal.Trim, 0.5f);
                        if (((x + y) & 1) == 0) { target.DrawLine(new Vector2(p0.X, cc.Y), new Vector2(p1.X, cc.Y), tr, 1f); target.DrawRect(new Rect2(cc - new Vector2(1.5f, 1.5f), new Vector2(3, 3)), pal.Trim); }
                        else target.DrawLine(new Vector2(cc.X, p0.Y), new Vector2(cc.X, p3.Y), tr, 1f);
                    }
                    else
                    {
                    target.DrawLine(p0 + new Vector2(2, 2), p1 + new Vector2(-2, 2), lite, 1f);
                    target.DrawLine(p0 + new Vector2(2, 2), p3 + new Vector2(2, -2), lite, 1f);
                    }
                    float q = U * 0.2f;
                    target.DrawCircle(p0 + new Vector2(q, q), 1f, shade); target.DrawCircle(p2 - new Vector2(q, q), 1f, shade);
                }
                else
                {
                    // kaplama: üstten ışık + panel derzi
                    var c = r.GetCenter();
                    target.DrawLine(new Vector2(p0.X + 3, c.Y), new Vector2(p1.X - 3, c.Y), new Color(0f, 0f, 0f, 0.18f), 1f);
                    target.DrawRect(new Rect2(p0 + new Vector2(2, 2), new Vector2(r.Size.X - 4, r.Size.Y * 0.22f)), lite);
                    target.DrawRect(new Rect2(new Vector2(p0.X + 2, p2.Y - r.Size.Y * 0.2f - 2), new Vector2(r.Size.X - 4, r.Size.Y * 0.2f)), shade);
                    target.DrawCircle(p0 + new Vector2(4, 4), 1.1f, new Color(0f, 0f, 0f, 0.4f)); target.DrawCircle(p1 + new Vector2(-4, 4), 1.1f, new Color(0f, 0f, 0f, 0.4f));
                }
                // açık kenarlar: koyu dış çizgi + iç stil şeridi
                for (int k = 0; k < poly.Length; k++)
                {
                    var a = poly[k]; var b = poly[(k + 1) % poly.Length];
                    var mid = (a + b) / 2f;
                    bool edge = (open & 1) != 0 && Mathf.IsEqualApprox(mid.Y, p0.Y) || (open & 4) != 0 && Mathf.IsEqualApprox(mid.Y, p2.Y)
                        || (open & 8) != 0 && Mathf.IsEqualApprox(mid.X, p0.X) || (open & 2) != 0 && Mathf.IsEqualApprox(mid.X, p2.X)
                        || !Mathf.IsEqualApprox(a.X, b.X) && !Mathf.IsEqualApprox(a.Y, b.Y); // pah
                    if (!edge) continue;
                    target.DrawLine(a, b, dark, 3.4f, true);
                    var inward = (r.GetCenter() - mid).Normalized() * 2.8f;
                    target.DrawLine(a + inward, b + inward, trim.Lerp(fill, 0.35f).Darkened(0.12f), 1.6f, true);
                    target.DrawLine(a + inward * 1.9f, b + inward * 1.9f, new Color(0f, 0f, 0f, 0.3f), 1f, true);
                    if (plateTex is not null) target.DrawLine(a + inward * 0.55f, b + inward * 0.55f, new Color(1f, 1f, 1f, 0.22f), 0.8f, true);
                }
            }
    }

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<ShipDesign, System.Collections.Generic.List<(Vector2 A, Vector2 B)>> DoorCache = new();

    /// <summary>İç parçaların koridor ya da yatakhaneye değdiği ortak kenarların orta noktasında birer kapı (yerel koordinat).</summary>
    private static System.Collections.Generic.List<(Vector2 A, Vector2 B)> Doors(ShipDesign d) => DoorCache.GetValue(d, dd =>
    {
        var list = new System.Collections.Generic.List<(Vector2, Vector2)>();
        const float e = 0.02f;
        // v0.49: koridora açılan kapıları koridor kendi çizer (DrawCrewPart); burada yalnız koridorsuz geçişler kalır
        // tayfa yollarının parça sınırını geçtiği yerler (iç düzen, koridorsuz tasarımlarda da kapı)
        var dk = Deck(dd);
        foreach (var (a, b) in Uzay.Sim.World.Interior.For(dd).Doors)
        {
            var mid = (a + b) / 2f;
            bool nearCorr = false;
            for (int oy = -1; oy <= 0 && !nearCorr; oy++) for (int ox = -1; ox <= 0; ox++) if (dk.Corridor.Contains((Mathf.FloorToInt(mid.X + 0.5f) + ox, Mathf.FloorToInt(mid.Y + 0.5f) + oy))) { nearCorr = true; break; }
            if (!nearCorr) list.Add((CellRect(dd, a.X, a.Y, 0, 0).Position, CellRect(dd, b.X, b.Y, 0, 0).Position));
        }
        return list;
    });

    /// <summary>
    /// Beslenmeyen silah (savaşta görünür fark): tayfa mermi/enerjiyi yetiştiremezse silahın üstünde kırmızı yanıp sönen
    /// boş şarjör işareti. Editördeki tayfa yolu kararının savaştaki karşılığı.
    /// </summary>
    private void DrawStarved(ShipDesign design)
    {
        if (Ship.CrewLog is not { } c || c.Buffer.Length != design.Parts.Count) return;
        float blink = 0.55f + 0.45f * Mathf.Sin(Time.GetTicksMsec() * 0.012f);
        for (int i = 0; i < design.Parts.Count; i++)
        {
            var p = design.Parts[i];
            if (!Uzay.Sim.World.Logistics.IsSupplied(p.Def) || c.Buffer[i] >= 1f || !Ship.IsPartAlive(i)) continue;
            var pr = PartRect(design, p);
            float k = Mathf.Max(5f, U * 0.42f);
            var ctr = new Vector2(pr.End.X - k * 0.9f, pr.Position.Y + k * 0.9f);
            _t.DrawCircle(ctr, k * 1.15f, new Color(0.05f, 0.04f, 0.04f, 0.9f));
            _t.DrawArc(ctr, k * 1.15f, 0, Mathf.Tau, 20, new Color(1f, 0.82f, 0.2f, blink), 2.2f);
            for (int b = 0; b < 3; b++) // üç boş mermi çubuğu: dolu olan sarı, boş olan soluk kırmızı
            {
                var x = ctr + new Vector2((b - 1) * k * 0.55f, 0);
                bool full = c.Buffer[i] > (b + 1) * 0.33f;
                _t.DrawLine(x + new Vector2(0, -k * 0.55f), x + new Vector2(0, k * 0.55f), full ? new Color(1f, 0.85f, 0.3f) : new Color(1f, 0.3f, 0.25f, 0.5f + 0.5f * blink), 2.4f);
            }
        }
    }

    /// <summary>
    /// Cosmoteer iç görünümü: her iç parça duvarla çevrili bir odadır, koridora açılan yerde kapı eşiği vardır.
    /// Duvar koyu kalın çizgi + içte ince ışık; kapı duvarı keser, kehribar eşik ve iki koyu kasa.
    /// </summary>
    private void DrawWalls(ShipDesign design)
    {
        float a = 1f - _roof;
        var wall = new Color(0.07f, 0.07f, 0.09f, 0.95f * a);
        for (int i = 0; i < design.Parts.Count; i++)
        {
            var p = design.Parts[i];
            if (Exterior(p) || Uzay.Sim.World.Logistics.IsCorridor(p.Def) || Gone(design, i)) continue;
            var r = PartRect(design, p);
            DrawRect(r.Grow(-0.8f), new Color(wall, 0.7f * a), false, 1.6f);
        }
        // v0.65: kapılar ShipView.Doors.cs'te (çerçeve Rooms katmanında, kanat ve durum ışığı canlı katmanda)
    }

    /// <summary>
    /// Irk şekil dili omurgada (madde 1): büyük gemide çatının orta hattı boyunca ırk imzası. Kehribar ileri bakan köşeli şeritler,
    /// Mavi Birlik uzun yuvarlak ışık şeridi, korsan çapraz tehlike bantları, Orun dalgalı damar, Kül kor çatlağı, Sayıcı kırmızı tarama.
    /// Küçük gemide çizilmez (orada siluet sprite'tan okunur).
    /// </summary>
    private void DrawSpineMotif(ShipDesign design, float a)
    {
        if (design.Hull.SizeClass < 2 || Ship is null) return;
        string look = design.Blueprint.Look ?? Ship.Style ?? "";
        var pal = TilePalette(look);
        var hr = HullRect(design);
        float y = hr.GetCenter().Y, x0 = hr.Position.X + hr.Size.X * 0.12f, x1 = hr.End.X - hr.Size.X * 0.1f;
        float w = Mathf.Clamp(hr.Size.Y * 0.05f, 2f, 7f);
        var trim = new Color(pal.Trim, 0.85f * a);
        var ink = new Color(0.05f, 0.05f, 0.06f, 0.7f * a);
        switch (look)
        {
            case "mavi":
                DrawLine(new Vector2(x0, y), new Vector2(x1, y), ink, w * 1.6f, true);
                DrawLine(new Vector2(x0, y), new Vector2(x1, y), new Color(pal.Trim.Lightened(0.25f), 0.75f * a), w * 0.8f, true);
                break;
            case "korsan":
                for (float x = x0; x < x1; x += w * 7f)
                    for (int k = 0; k < 3; k++)
                    {
                        float xx = x + k * w * 1.6f;
                        DrawLine(new Vector2(xx, y - w * 1.4f), new Vector2(xx + w * 1.4f, y + w * 1.4f), k % 2 == 0 ? new Color(0.95f, 0.75f, 0.2f, 0.7f * a) : ink, w * 0.7f);
                    }
                break;
            case "orun":
            {
                var pts = new Vector2[24];
                for (int i = 0; i < pts.Length; i++) { float u = i / (pts.Length - 1f); pts[i] = new Vector2(Mathf.Lerp(x0, x1, u), y + Mathf.Sin(u * 14f) * w * 1.3f); }
                DrawPolyline(pts, ink, w * 1.2f, true);
                DrawPolyline(pts, trim, w * 0.5f, true);
                break;
            }
            case "kul":
            {
                var pts = new System.Collections.Generic.List<Vector2>();
                uint h = (uint)Ship.Id * 2654435761u;
                for (float x = x0; x <= x1; x += w * 2.5f) { h ^= h >> 13; h *= 0x5bd1e995; pts.Add(new Vector2(x, y + ((h & 255) / 255f - 0.5f) * w * 3f)); }
                if (pts.Count > 1) { DrawPolyline(pts.ToArray(), ink, w * 1.1f, true); DrawPolyline(pts.ToArray(), new Color(1f, 0.45f, 0.25f, 0.8f * a), w * 0.4f, true); }
                break;
            }
            case "orgu":
                DrawRect(new Rect2(x0, y - w * 0.5f, x1 - x0, w), ink);
                DrawRect(new Rect2(x0, y - w * 0.18f, x1 - x0, w * 0.36f), new Color(0.95f, 0.22f, 0.18f, 0.85f * a));
                break;
            default: // Kehribar: ileri bakan köşeli şeritler (ok başı), ırkın açılı şekil dili
                for (float x = x0 + w * 4f; x < x1; x += w * 6f)
                {
                    var tip = new Vector2(x + w * 2.2f, y);
                    DrawPolyline(new[] { new Vector2(x, y - w * 2f), tip, new Vector2(x, y + w * 2f) }, ink, w * 1.3f, true);
                    DrawPolyline(new[] { new Vector2(x, y - w * 2f), tip, new Vector2(x, y + w * 2f) }, trim, w * 0.6f, true);
                }
                break;
        }
    }

    /// <summary>
    /// Ölçek hissi (madde 6): büyük gemide (L ve üstü) çatının üstünde kademeli köprü kulesi, sensör direkleri ve anten.
    /// Kule katları yukarı çıktıkça açılır (üstten ışık), dibinde yönsüz gölge; böylece düz çatı yükseklik kazanır.
    /// </summary>
    private void DrawSuperstructure(ShipDesign design, float a)
    {
        int cls = design.Hull.SizeClass;
        if (cls < 2 || Ship is null) return;
        string look = design.Blueprint.Look ?? Ship.Style ?? "";
        var pal = TilePalette(look);
        var hr = HullRect(design);
        PlacedPart? bridge = null;
        foreach (var p in design.Parts) if (p.Def.Category == PartCategory.Bridge) { bridge = p; break; }
        var c = bridge is { } bp ? PartRect(design, bp).GetCenter() : hr.GetCenter() - new Vector2(hr.Size.X * 0.12f, 0);
        float baseW = Mathf.Clamp(hr.Size.Y * 0.22f, U * 1.1f, U * 3.2f);
        int levels = cls >= 4 ? 4 : 3;
        var ink = new Color(0.06f, 0.06f, 0.07f, a);
        // dip gölgesi (ortam kapanması)
        DrawRect(new Rect2(c - new Vector2(baseW * 0.8f, baseW * 0.55f), new Vector2(baseW * 1.6f, baseW * 1.1f)).Grow(3f), new Color(0, 0, 0, 0.28f * a));
        for (int k = 0; k < levels; k++)
        {
            float t = k / (float)levels;
            var size = new Vector2(baseW * (1.6f - 0.95f * t), baseW * (1.1f - 0.6f * t));
            var ctr = c + new Vector2(-baseW * 0.12f * k, 0); // kat kat kıça kayar: köprü öne bakar
            var r = new Rect2(ctr - size / 2, size);
            var col = pal.Fill.Lightened(0.06f + 0.1f * t);
            DrawRect(r.Grow(1.2f), ink);
            DrawRect(r, new Color(col, a));
            DrawRect(new Rect2(r.Position, new Vector2(r.Size.X, r.Size.Y * 0.3f)), new Color(1, 1, 1, 0.12f * a));
            DrawRect(new Rect2(r.Position.X, r.End.Y - r.Size.Y * 0.25f, r.Size.X, r.Size.Y * 0.25f), new Color(0, 0, 0, 0.18f * a));
        }
        // sensör direkleri: kuleden yanlara iki ince direk, uçta küçük çanak
        var top = c + new Vector2(-baseW * 0.12f * (levels - 1), 0);
        foreach (int side in new[] { -1, 1 })
        {
            var tip = top + new Vector2(-baseW * 0.9f, side * baseW * 0.95f);
            DrawLine(top, tip, ink, 2.4f, true);
            DrawLine(top, tip, new Color(pal.Fill.Lightened(0.25f), a), 1.1f, true);
            DrawCircle(tip, 2.6f, ink);
            DrawCircle(tip, 1.7f, new Color(pal.Plate.Lightened(0.3f), a));
        }
        // uzun anten: kuleden kıça doğru
        var ant = top + new Vector2(-baseW * 1.8f, 0);
        DrawLine(top, ant, ink, 2f, true);
        DrawLine(top, ant, new Color(0.75f, 0.75f, 0.78f, a), 0.9f, true);
        if (cls >= 3)
        {
            // dev gemide ikinci kule (atış kontrol) ön üçte birde
            var c2 = hr.GetCenter() + new Vector2(hr.Size.X * 0.22f, 0);
            var r2 = new Rect2(c2 - new Vector2(baseW * 0.5f, baseW * 0.4f), new Vector2(baseW, baseW * 0.8f));
            DrawRect(r2.Grow(3f), new Color(0, 0, 0, 0.25f * a));
            DrawRect(r2.Grow(1.2f), ink);
            DrawRect(r2, new Color(pal.Fill.Lightened(0.1f), a));
            DrawRect(new Rect2(r2.Position, new Vector2(r2.Size.X, r2.Size.Y * 0.3f)), new Color(1, 1, 1, 0.12f * a));
        }
    }

    /// <summary>
    /// Lamba katmanı (madde 2/6, önbellekli, toplamalı): çatıdaki ışıklı pencere sıraları, köprü camı, seyir lambaları (iskele kırmızı,
    /// sancak yeşil, kıç beyaz), anten ucu. Büyük gemide pencere sırası sıklaşır; ölçek pencere boyuyla okunur (pencere hep insan boyu).
    /// Irk ışık rengi: insanlar sıcak sarı, Orun turkuaz, Kül pembe, Sayıcılar kırmızı tarama yarığı.
    /// </summary>
    internal void DrawLamps(CanvasItem t)
    {
        if (Ship is null || _lod && Ship.Design.Hull.SizeClass < 3) return;
        var design = Ship.Design;
        float a = _roof;
        string look = design.Blueprint.Look ?? Ship.Style ?? "";
        var win = look switch
        {
            "orun" => new Color(0.45f, 1f, 0.9f), "kul" => new Color(1f, 0.55f, 0.75f), "orgu" => new Color(1f, 0.25f, 0.2f),
            "korsan" => new Color(1f, 0.6f, 0.3f), "mavi" => new Color(0.75f, 0.9f, 1f), _ => new Color(1f, 0.82f, 0.5f),
        };
        int cls = design.Hull.SizeClass;
        uint seed = (uint)(Ship.Id * 2654435761u);
        if (a > 0.05f)
        {
            float ws = U * 0.16f; // pencere: insan ölçeği, gemi büyüdükçe sayısı artar, boyu değil
            for (int i = 0; i < design.Parts.Count; i++)
            {
                var p = design.Parts[i];
                if (Exterior(p) || !Ship.IsPartAlive(i)) continue;
                var r = PartRect(design, p).Grow(-U * 0.22f);
                if (r.Size.X < U * 0.5f || r.Size.Y < U * 0.5f) continue;
                bool horiz = r.Size.X >= r.Size.Y;
                float len = horiz ? r.Size.X : r.Size.Y;
                int count = Mathf.Max(1, (int)(len / (U * (cls >= 3 ? 0.3f : 0.55f))));
                int rows = cls >= 2 && (horiz ? r.Size.Y : r.Size.X) > U * 1.2f ? 2 : 1;
                for (int row = 0; row < rows; row++)
                    for (int k = 0; k < count; k++)
                    {
                        uint h = (uint)(seed ^ (uint)(i * 7919 + row * 104729 + k * 31337)); h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
                        if (h % 7 < 2) continue; // bazı pencereler karanlık
                        float u = (k + 0.5f) / count;
                        float side = rows == 1 ? 0.5f : row == 0 ? 0.12f : 0.88f;
                        var pos = horiz ? new Vector2(r.Position.X + r.Size.X * u, r.Position.Y + r.Size.Y * side) : new Vector2(r.Position.X + r.Size.X * side, r.Position.Y + r.Size.Y * u);
                        float dim = 0.55f + (h % 5) * 0.1f;
                        var wc = new Color(win * dim, 0.85f * a);
                        if (look == "orgu") t.DrawRect(new Rect2(pos - new Vector2(ws * 1.4f, ws * 0.25f), new Vector2(ws * 2.8f, ws * 0.5f)), wc); // tarama yarığı
                        else t.DrawRect(new Rect2(pos - new Vector2(ws * 0.5f, ws * 0.5f), new Vector2(ws, ws)), wc);
                    }
                if (p.Def.Category == PartCategory.Bridge)
                {
                    var c = PartRect(design, p).GetCenter();
                    Glow.Disc(t, c, U * 0.9f, new Color(win, 0.18f * a));
                }
            }
            if (cls >= 2) Glow.Disc(t, HullRect(design).GetCenter(), HullRect(design).Size.Length() * 0.35f, new Color(win, 0.03f * a)); // pencerelerin toplu ışığı
        }
        // seyir lambaları (her zumda; uzakta geminin yönünü okutur)
        var hr = HullRect(design);
        float lr = Mathf.Clamp(hr.Size.Y * 0.06f, 2f, 6f);
        var port = new Vector2(hr.GetCenter().X - hr.Size.X * 0.05f, hr.Position.Y + 2f);
        var star = new Vector2(port.X, hr.End.Y - 2f);
        var stern = new Vector2(hr.Position.X + 2f, hr.GetCenter().Y);
        foreach (var (pos, col) in new[] { (port, new Color(1f, 0.2f, 0.15f)), (star, new Color(0.25f, 1f, 0.4f)), (stern, new Color(1f, 1f, 0.95f)) })
        {
            Glow.Disc(t, pos, lr * 3f, new Color(col, 0.35f));
            t.DrawCircle(pos, lr * 0.45f, Gfx.Hot(col, 1.6f));
        }
    }

    /// <summary>Rol ek işaretleri (madde 5): maden lazerinin çevresinde sarı-siyah tehlike çerçevesi (madencilik gemisi uzaktan okunur).</summary>
    private void DrawRoleMarks(ShipDesign design)
    {
        for (int i = 0; i < design.Parts.Count; i++)
        {
            var p = design.Parts[i];
            if (p.Def.Category != PartCategory.MiningLaser || !Ship!.IsPartAlive(i)) continue;
            var r = PartRect(design, p).Grow(1.5f);
            float st = Mathf.Max(3f, U * 0.22f);
            DrawRect(r, new Color(0.08f, 0.07f, 0.05f), false, st);
            int n = Mathf.Max(4, (int)((r.Size.X + r.Size.Y) * 2f / (st * 2.2f)));
            var per = new[] { r.Position, new Vector2(r.End.X, r.Position.Y), r.End, new Vector2(r.Position.X, r.End.Y), r.Position };
            for (int e = 0; e < 4; e++)
            {
                var a0 = per[e]; var a1 = per[e + 1]; int m = Mathf.Max(2, (int)(a0.DistanceTo(a1) / (st * 2.2f)));
                for (int k = 0; k < m; k += 2) DrawLine(a0.Lerp(a1, k / (float)m), a0.Lerp(a1, (k + 1) / (float)m), new Color(0.95f, 0.78f, 0.15f), st * 0.7f);
            }
        }
    }

    /// <summary>
    /// Hasar hikâyesi (madde 3, önbellekli): yarı canın altındaki parçanın çevresinde is lekesi, yok olan parçada yanık delik,
    /// kenarları kıvrılmış kopuk levha parçaları ve içeride sönmekte olan kor. Biçim parça sırasından türetilir (her gemide aynı kalır).
    /// </summary>
    private void DrawScorch(ShipDesign design)
    {
        for (int i = 0; i < design.Parts.Count; i++)
        {
            var p = design.Parts[i];
            float hp = p.Def.Hp > 0 ? Ship!.PartHp[i] / p.Def.Hp : 1f;
            if (hp >= 0.5f || Gone(design, i)) continue;
            var r = PartRect(design, p);
            var c = r.GetCenter();
            float m = Mathf.Max(r.Size.X, r.Size.Y);
            uint h = (uint)(i * 2654435761u ^ (uint)Ship!.Id * 40503u);
            float Rand(int k) { uint x = h ^ (uint)(k * 0x9E3779B9u); x ^= x >> 15; x *= 0x2c1b3c6du; x ^= x >> 12; return (x & 0xffff) / 65535f; }
            // is: düzensiz, merkezden kaymış iki leke
            Glow.Disc(this, c + new Vector2(Rand(1) - 0.5f, Rand(2) - 0.5f) * m * 0.3f, m * (0.55f + 0.2f * Rand(3)), new Color(0.03f, 0.02f, 0.02f, hp <= 0 ? 0.75f : 0.45f));
            Glow.Disc(this, c + new Vector2(Rand(4) - 0.5f, Rand(5) - 0.5f) * m * 0.5f, m * 0.35f, new Color(0.05f, 0.03f, 0.02f, 0.35f));
            if (hp > 0f) continue;
            // yanık delik: kırık kenarlı çokgen, içi koyu, kenarında ince kızgın çizgi
            int n = 9;
            var pts = new Vector2[n];
            for (int k = 0; k < n; k++)
                pts[k] = c + Vector2.FromAngle(k * Mathf.Tau / n + Rand(10 + k) * 0.5f) * m * (0.18f + 0.16f * Rand(30 + k));
            DrawColoredPolygon(pts, new Color(0.02f, 0.015f, 0.015f, 0.95f));
            var ring = new Vector2[n + 1]; pts.CopyTo(ring, 0); ring[n] = pts[0];
            DrawPolyline(ring, new Color(0.95f, 0.42f, 0.12f, 0.7f), 1.2f, true);
            // kopuk levhalar: delikten dışa kıvrılmış 2-3 levha dili (açık üst yüz + koyu alt kenar)
            int flaps = 2 + (int)(Rand(50) * 2);
            for (int k = 0; k < flaps; k++)
            {
                var d = Vector2.FromAngle(Rand(60 + k) * Mathf.Tau);
                var b0 = c + d * m * 0.2f; var side = d.Orthogonal() * m * 0.08f;
                var tip = c + d * m * (0.42f + 0.12f * Rand(70 + k)) + side * (Rand(80 + k) - 0.5f) * 2f;
                DrawColoredPolygon(new[] { b0 - side, b0 + side, tip }, new Color(0.55f, 0.52f, 0.48f, 0.9f));
                DrawLine(b0 + side, tip, new Color(0.08f, 0.07f, 0.07f, 0.9f), 1.2f, true);
            }
        }
    }

    /// <summary>Dışta duran donanım (silah, taret, motor, zırh, maden lazeri) çatının üstünde kalır; gerisi iç hacimdir.</summary>
    private static bool Exterior(PlacedPart p) => p.Def.Category is PartCategory.Weapon or PartCategory.Turret or PartCategory.Engine or PartCategory.Armor or PartCategory.MiningLaser;

    /// <summary>
    /// Dış kaplama: iç hacimli parçaların (reaktör, ambar, köprü, koridor, yatakhane...) üstünü ırk renginde zırh levhası örter.
    /// Her oda türünün çatıda küçük bir işareti var (reaktör bacası, köprü camı, ambar kapağı, kalkan kubbesi) ki uzaktan da gemi okunabilsin.
    /// </summary>
    private void DrawRoof(ShipDesign design, float a)
    {
        string look = design.Blueprint.Look ?? Ship?.Style ?? "";
        var pal = TilePalette(look);
        // çizilmiş gövdelerde çatı gövde kabuğuyla aynı malzemeden olmalı (gen.py hullpal ile eş)
        if (!design.Hull.Custom && design.Blueprint.Look is null)
            pal = look switch
            {
                "mavi" => (new(0.68f, 0.74f, 0.8f), new(0.6f, 0.66f, 0.73f), pal.Deck, pal.Trim),
                "korsan" => (new(0.31f, 0.24f, 0.21f), new(0.25f, 0.19f, 0.16f), pal.Deck, pal.Trim),
                "orun" => (new(0.17f, 0.42f, 0.4f), new(0.14f, 0.35f, 0.34f), pal.Deck, pal.Trim),
                "kul" => (new(0.21f, 0.19f, 0.2f), new(0.16f, 0.14f, 0.16f), pal.Deck, pal.Trim),
                "orgu" => pal,
                _ => (new(0.56f, 0.5f, 0.41f), new(0.49f, 0.43f, 0.35f), pal.Deck, new(0.95f, 0.72f, 0.3f)),
            };
        var hull = design.Hull;
        var seam = new Color(0f, 0f, 0f, 0.3f * a); var lite = new Color(1f, 1f, 1f, 0.14f * a); var shade = new Color(0f, 0f, 0f, 0.2f * a);
        // v0.53: çatı levhaları dokulu kaplamadan kesilir (ırk rengiyle çarpılır, normal haritalı)
        var roofTex = ShipArt.Tile(ShipArt.TileKind(look));
        var roofOrigin = CellRect(design, 0, 0, 1, 1).Position; float roofPx = 64f / U;
        // karo gövdede boş iç güverte hücreleri de kapanır
        if (hull.Custom)
        {
            var ext = new bool[hull.Width, hull.Height];
            foreach (var p in design.Parts)
                if (Exterior(p))
                {
                    var pr = p.Rect;
                    for (int yy = (int)System.MathF.Floor(pr.Y); yy < (int)System.MathF.Ceiling(pr.Y + pr.H); yy++) for (int xx = (int)System.MathF.Floor(pr.X); xx < (int)System.MathF.Ceiling(pr.X + pr.W); xx++)
                        if (xx >= 0 && yy >= 0 && xx < hull.Width && yy < hull.Height) ext[xx, yy] = true;
                }
            for (int y = 0; y < hull.Height; y++)
                for (int x = 0; x < hull.Width; x++)
                {
                    if (ext[x, y] || !Uzay.Sim.Ships.CustomHull.Filled(hull.Layout, x, y) || Uzay.Sim.Ships.CustomHull.OpenEdges(hull.Layout, x, y) != 0) continue;
                    if (Ship?.Cells is { } rc && !rc.IsAlive(x, y)) continue;
                    var r = CellRect(design, x, y, 1, 1);
                    if (roofTex is not null) DrawTextureRectRegion(roofTex, r, new Rect2((r.Position - roofOrigin) * roofPx, r.Size * roofPx), ShipArt.TileTint(pal.Fill.Lerp(pal.Plate, 0.35f), a));
                    else
                    {
                    DrawRect(r, new Color(((x + y) & 1) == 0 ? pal.Fill : pal.Plate, a));
                    DrawRect(new Rect2(r.Position, new Vector2(r.Size.X, 1.5f)), lite);
                    }
                    DrawRect(r, seam, false, 1f);
                }
        }
        for (int i = 0; i < design.Parts.Count; i++)
        {
            var p = design.Parts[i];
            if (Exterior(p) || Gone(design, i)) continue;
            bool alive = Ship is null || Ship.IsPartAlive(i);
            var r = PartRect(design, p);
            var c = r.GetCenter(); float m = Mathf.Min(r.Size.X, r.Size.Y);
            var baseCol = (((int)p.CX + (int)p.CY) & 1) == 0 ? pal.Fill : pal.Plate;
            if (hull.SizeClass >= 2)
            {
                // madde 1: büyük gemide ana kütle okunsun. Omurga (orta şerit) açık ve yüksek, yan gövde koyu ve geride: değer hiyerarşisi
                var hrr = HullRect(design);
                float v = Mathf.Abs(c.Y - hrr.GetCenter().Y) / (hrr.Size.Y * 0.5f);
                float spine = 1f - Mathf.SmoothStep(0.18f, 0.6f, v);
                baseCol = baseCol.Lightened(0.1f * spine).Darkened(0.14f * (1f - spine));
            }
            if (!alive) baseCol = baseCol.Darkened(0.55f);
            if (roofTex is not null)
            {
                // dokulu levha: derz ve perçin dokudan gelir; parça sınırında ince koyu derz + iç kenar ışığı (levha kabarık durur)
                DrawTextureRectRegion(roofTex, r, new Rect2((r.Position - roofOrigin) * roofPx, r.Size * roofPx), ShipArt.TileTint(baseCol, a));
                DrawRect(r.Grow(-0.4f), new Color(0f, 0f, 0f, 0.42f * a), false, 1f);
                DrawRect(r.Grow(-1.5f), new Color(1f, 1f, 1f, 0.10f * a), false, 0.8f);
            }
            else
            {
            DrawRect(r, new Color(baseCol, a));
            // levha: üst ışık, alt gölge, derz, köşe cıvataları
            DrawRect(new Rect2(r.Position + new Vector2(1.5f, 1.5f), new Vector2(r.Size.X - 3f, r.Size.Y * 0.16f)), lite);
            DrawRect(new Rect2(r.Position.X + 1.5f, r.End.Y - r.Size.Y * 0.14f - 1.5f, r.Size.X - 3f, r.Size.Y * 0.14f), shade);
            DrawRect(r.Grow(-0.5f), seam, false, 1.2f);
            float q = 3.5f;
            foreach (var cp in new[] { r.Position + new Vector2(q, q), new Vector2(r.End.X - q, r.Position.Y + q), r.End - new Vector2(q, q), new Vector2(r.Position.X + q, r.End.Y - q) })
                DrawCircle(cp, 1f, new Color(0f, 0f, 0f, 0.35f * a));
            }
            if (!alive) { DrawLine(r.Position + new Vector2(3, 3), r.End - new Vector2(3, 3), new Color(0.05f, 0.04f, 0.04f, 0.7f * a), 2f); continue; }
            var trim = new Color(pal.Trim, a);
            switch (p.Def.Category)
            {
                case PartCategory.Reactor:
                    RoofReactor(c, m, trim, a, look);
                    break;
                case PartCategory.Bridge:
                    RoofBridge(r, c, m, trim, a, look);
                    break;
                case PartCategory.Shield:
                    DrawArc(c, m * 0.3f, 0, Mathf.Tau, 24, new Color(0.45f, 0.8f, 1f, 0.9f * a), 2f, true);
                    Glow.Disc(this, c, m * 0.34f, new Color(0.45f, 0.8f, 1f, 0.4f * a));
                    DrawCircle(c, m * 0.1f, new Color(0.85f, 0.95f, 1f, a));
                    break;
                case PartCategory.Cargo:
                {
                    // madde 5: nakliye rolü uzaktan okunsun. Çatıda renkli yük konteynerleri (pas kırmızı, mavi, sarı, yeşil)
                    var box = r.Grow(-m * 0.12f);
                    bool horiz = box.Size.X >= box.Size.Y;
                    int nbox = Mathf.Clamp((int)((horiz ? box.Size.X : box.Size.Y) / (m * 0.42f)), 1, 6);
                    var cols = new[] { new Color(0.62f, 0.27f, 0.18f), new Color(0.22f, 0.38f, 0.58f), new Color(0.78f, 0.6f, 0.18f), new Color(0.3f, 0.48f, 0.3f) };
                    for (int k = 0; k < nbox; k++)
                    {
                        var cb = horiz ? new Rect2(box.Position.X + box.Size.X * k / nbox, box.Position.Y, box.Size.X / nbox, box.Size.Y)
                                       : new Rect2(box.Position.X, box.Position.Y + box.Size.Y * k / nbox, box.Size.X, box.Size.Y / nbox);
                        cb = cb.Grow(-1.2f);
                        var cc = cols[(int)((uint)(i * 7 + k * 13) % 4)];
                        DrawRect(cb, new Color(cc, a));
                        DrawRect(new Rect2(cb.Position, new Vector2(cb.Size.X, cb.Size.Y * 0.25f)), new Color(1, 1, 1, 0.14f * a));
                        for (int g = 1; g < 4; g++) { float gx = horiz ? cb.Position.X + cb.Size.X * g / 4f : 0; if (horiz) DrawLine(new Vector2(gx, cb.Position.Y + 1), new Vector2(gx, cb.End.Y - 1), new Color(0, 0, 0, 0.25f * a), 1f); }
                        DrawRect(cb, new Color(0, 0, 0, 0.5f * a), false, 1f);
                    }
                    break;
                }
                case (PartCategory)(-1):
                    var hatch = r.Grow(-m * 0.2f);
                    DrawRect(hatch, new Color(0f, 0f, 0f, 0.16f * a));
                    DrawRect(hatch, seam, false, 1.5f);
                    DrawLine(new Vector2(c.X, hatch.Position.Y), new Vector2(c.X, hatch.End.Y), seam, 1.5f);
                    break;
                case PartCategory.Hangar:
                    for (int k = 0; k < 4; k++) { float yy = r.Position.Y + r.Size.Y * (0.2f + k * 0.2f); DrawLine(new Vector2(r.Position.X + 4, yy), new Vector2(r.End.X - 4, yy), new Color(0.95f, 0.8f, 0.25f, 0.8f * a), 2f); }
                    break;
                case PartCategory.Scanner:
                    DrawArc(c, m * 0.26f, -1.2f, 1.2f, 12, trim, 2f, true); DrawCircle(c, m * 0.08f, trim);
                    break;
                default:
                    if (Uzay.Sim.World.Logistics.IsCorridor(p.Def)) break; // koridor: düz levha, omurga gibi süreklidir
                    DrawRect(new Rect2(c - new Vector2(m * 0.14f, m * 0.14f), new Vector2(m * 0.28f, m * 0.28f)), new Color(0f, 0f, 0f, 0.2f * a));
                    DrawRect(new Rect2(c - new Vector2(m * 0.14f, m * 0.14f), new Vector2(m * 0.28f, m * 0.28f)), trim, false, 1.4f);
                    break;
            }
        }
    }

    private sealed class DeckMap { public System.Collections.Generic.HashSet<(int, int)> Corridor = new(), Room = new(); }
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<ShipDesign, DeckMap> DeckCache = new();

    /// <summary>Koridor ve oda hücreleri (koridorun hangi kenarına duvar, hangisine kapı geleceği buradan).</summary>
    private static DeckMap Deck(ShipDesign d) => DeckCache.GetValue(d, dd =>
    {
        var m = new DeckMap();
        foreach (var p in dd.Parts)
        {
            bool corr = Uzay.Sim.World.Logistics.IsCorridor(p.Def);
            if (!corr && (Exterior(p) || Uzay.Sim.World.Logistics.IsDoor(p.Def))) continue;
            var r = p.Rect;
            for (int y = Mathf.FloorToInt(r.Y + 0.01f); y < Mathf.CeilToInt(r.Y + r.H - 0.01f); y++)
                for (int x = Mathf.FloorToInt(r.X + 0.01f); x < Mathf.CeilToInt(r.X + r.W - 0.01f); x++)
                    (corr ? m.Corridor : m.Room).Add((x, y));
        }
        return m;
    });

    /// <summary>
    /// Koridor ve yaşam odası kendi çizimiyle (C11; v0.49 gerçek koridor). Koridor kareleri birbirine kaynar: kesintisiz ızgara zemin,
    /// ortada yürüme şeridi, yalnız dış kenarda duvar; bir odaya değen kenarda duvar yerine sürgülü kapı. Yaşam odası ranzalı kamara.
    /// </summary>
    internal bool DrawCrewPart(ShipDesign design, PlacedPart p, float hpRatio, CanvasItem? target = null)
    {
        target ??= this;
        bool corr = Uzay.Sim.World.Logistics.IsCorridor(p.Def), quarters = Uzay.Sim.World.Logistics.IsQuarters(p.Def);
        if (!corr && !quarters) return false;
        var rect = PartRect(design, p);
        float dim = hpRatio <= 0f ? 0.4f : 1f;
        Color D(float r, float g, float b, float a = 1f) => new(r * dim, g * dim, b * dim, a);
        if (corr)
        {
            var deck = Deck(design);
            var pr = p.Rect;
            for (int cy = Mathf.FloorToInt(pr.Y + 0.01f); cy < Mathf.CeilToInt(pr.Y + pr.H - 0.01f); cy++)
                for (int cx = Mathf.FloorToInt(pr.X + 0.01f); cx < Mathf.CeilToInt(pr.X + pr.W - 0.01f); cx++)
                {
                    var r = CellRect(design, cx, cy, 1, 1);
                    var c = r.GetCenter();
                    bool L = deck.Corridor.Contains((cx - 1, cy)), R = deck.Corridor.Contains((cx + 1, cy)), T = deck.Corridor.Contains((cx, cy - 1)), B = deck.Corridor.Contains((cx, cy + 1));
                    // zemin: koyu çelik ızgara, hücreler arası ince derz
                    target.DrawRect(r, D(0.115f, 0.125f, 0.15f));
                    target.DrawRect(r.Grow(-U * 0.16f), D(0.15f, 0.165f, 0.195f));
                    // v0.63: baklava desenli yürüme sacı (küçük çapraz kabartmalar)
                    for (int ty = 0; ty < 3; ty++)
                        for (int tx = 0; tx < 3; tx++)
                        {
                            var tc = r.Position + new Vector2(U * (0.26f + tx * 0.24f), U * (0.26f + ty * 0.24f));
                            float sg = (tx + ty) % 2 == 0 ? 1f : -1f;
                            target.DrawLine(tc + new Vector2(-U * 0.04f, -U * 0.04f * sg), tc + new Vector2(U * 0.04f, U * 0.04f * sg), new Color(1, 1, 1, 0.07f), U * 0.022f);
                        }
                    for (int k = 1; k < 4; k++)
                    {
                        float t = k / 4f;
                        if (L || R || !(T || B)) target.DrawLine(new Vector2(r.Position.X + U * t, r.Position.Y + U * 0.2f), new Vector2(r.Position.X + U * t, r.End.Y - U * 0.2f), new Color(0, 0, 0, 0.16f), 1f);
                        else target.DrawLine(new Vector2(r.Position.X + U * 0.2f, r.Position.Y + U * t), new Vector2(r.End.X - U * 0.2f, r.Position.Y + U * t), new Color(0, 0, 0, 0.16f), 1f);
                    }
                    // yürüme şeridi: komşu koridora doğru uzanan kehribar çizgi (kavşakta birleşir)
                    var lane = D(0.95f, 0.7f, 0.28f, 0.75f);
                    float h = U * 0.5f, w = Mathf.Max(1f, U * 0.07f);
                    if (L) target.DrawLine(c, c - new Vector2(h, 0), lane, w);
                    if (R) target.DrawLine(c, c + new Vector2(h, 0), lane, w);
                    if (T) target.DrawLine(c, c - new Vector2(0, h), lane, w);
                    if (B) target.DrawLine(c, c + new Vector2(0, h), lane, w);
                    target.DrawCircle(c, U * 0.07f, D(1f, 0.86f, 0.5f));
                    // kenarlar: komşu koridor değilse duvar; komşu oda ise ortasında kapı
                    void Side(bool joined, int nx, int ny, Vector2 a, Vector2 b)
                    {
                        if (joined) return;
                        var inward = (c - (a + b) / 2f).Normalized();
                        var wa = a + inward * U * 0.06f; var wb = b + inward * U * 0.06f;
                        var wallCol = D(0.07f, 0.075f, 0.09f); var rim = D(0.5f, 0.55f, 0.62f, 0.55f);
                        {
                            target.DrawLine(wa, wb, wallCol, U * 0.14f);
                            target.DrawLine(wa + inward * U * 0.09f, wb + inward * U * 0.09f, rim, 1f);
                            // v0.63: duvar dibinde boru hattı (kelepçeli) ve zemin ışığı
                            var dir = (b - a).Normalized();
                            bool warm = ((cx + cy) & 1) == 0;
                            target.DrawLine(wa + inward * U * 0.15f, wb + inward * U * 0.15f, D(0.03f, 0.03f, 0.04f), U * 0.055f);
                            target.DrawLine(wa + inward * U * 0.15f, wb + inward * U * 0.15f, warm ? D(0.42f, 0.27f, 0.16f) : D(0.24f, 0.32f, 0.38f), U * 0.03f);
                            target.DrawLine(wa + dir * U * 0.5f + inward * U * 0.12f, wa + dir * U * 0.5f + inward * U * 0.185f, D(0.5f, 0.52f, 0.56f), U * 0.03f);
                            target.DrawCircle(wa + dir * U * 0.2f + inward * U * 0.235f, U * 0.018f, D(0.7f, 0.9f, 1f, 0.8f));
                        }
                    }
                    Side(L, cx - 1, cy, r.Position, r.Position + new Vector2(0, U));
                    Side(R, cx + 1, cy, r.Position + new Vector2(U, 0), r.End);
                    Side(T, cx, cy - 1, r.Position, r.Position + new Vector2(U, 0));
                    Side(B, cx, cy + 1, r.Position + new Vector2(0, U), r.End);
                }
        }
        else
        {
            // kamara (v0.63): yerel çerçevede ayrıntılı oda (ShipView.Interior.cs)
            if (!_lod)
            {
                var pen = PenFor(target, design, p, dim);
                target.DrawSetTransform(rect.GetCenter(), Mathf.DegToRad(p.Rot), Vector2.One);
                RoomQuarters(pen, Mathf.Max(2, (int)Uzay.Sim.World.Logistics.QuartersCrewOf(p.Def)));
                target.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
                _seats[p] = pen.Seats.ToArray();
                return true;
            }
            target.DrawRect(rect.Grow(-1f), D(0.17f, 0.2f, 0.27f));
            target.DrawRect(rect.Grow(-U * 0.14f), D(0.22f, 0.26f, 0.34f));
            target.DrawRect(rect.Grow(-1f), D(0.06f, 0.065f, 0.08f), false, U * 0.12f);
        }
        return true;
    }

    private static Vector2? _nearestSource(ShipDesign d, int gun)
    {
        bool energy = d.Parts[gun].Def.DamageType == Uzay.Sim.Data.DamageType.Energy;
        var g = PartRect(d, d.Parts[gun]).GetCenter();
        Vector2? best = null; float bd = float.MaxValue;
        foreach (var p in d.Parts)
        {
            bool ok = energy ? p.Def.Category == PartCategory.Reactor : Uzay.Sim.World.Logistics.IsAmmoSource(p.Def);
            if (!ok) continue;
            var c = PartRect(d, p).GetCenter();
            float dist = c.DistanceSquaredTo(g);
            if (dist < bd) { bd = dist; best = c; }
        }
        return best;
    }

    /// <summary>Mürettebat koşucuları (mermi/enerji taşıyan noktalar), yangınlar ve gövde yırtıkları (C11/C12).</summary>
    private void DrawCrew(ShipDesign design)
    {
        if (Ship?.CrewLog is not { } c) return;
        double t = Time.GetTicksMsec() / 1000.0;
        if (Ship.Agents is { } agents) DrawAgents(design, agents, (float)t);
        else foreach (var (part, phase) in Uzay.Sim.World.Logistics.Runners(Ship, t))
        {
            if (_nearestSource(design, part) is not { } src) continue;
            var dst = PartRect(design, design.Parts[part]).GetCenter();
            var pos = src.Lerp(dst, phase);
            bool energy = design.Parts[part].Def.DamageType == Uzay.Sim.Data.DamageType.Energy;
            _t.DrawCircle(pos, U * 0.2f, new Color(0.02f, 0.02f, 0.03f));
            _t.DrawCircle(pos, U * 0.14f, energy ? new Color(0.45f, 0.85f, 1f) : new Color(1f, 0.82f, 0.35f));
        }
        float flick = 0.75f + 0.25f * Mathf.Sin((float)t * 17f);
        for (int i = 0; i < c.Fire.Length && i < design.Parts.Count; i++)
        {
            if (c.Fire[i] <= 0) continue;
            var r = PartRect(design, design.Parts[i]);
            var ctr = r.GetCenter();
            float rad = Mathf.Max(U * 0.45f, Mathf.Min(r.Size.X, r.Size.Y) * 0.45f);
            // yanan parça (sanat turu v0.44): sert çerçeve ve yıldız yerine sıcak ışık havuzu, kıpırdayan alev kümeleri,
            // savrulan korlar ve duman; yalnız köşelerde ince uyarı parantezi kalır (hangi parça yanıyor okunur)
            var warn = new Color(1f, 0.35f, 0.1f, 0.5f + 0.4f * flick);
            float cl = Mathf.Min(r.Size.X, r.Size.Y) * 0.22f;
            foreach (var (cx, cy, dx, dy) in new[] { (r.Position.X, r.Position.Y, 1, 1), (r.End.X, r.Position.Y, -1, 1), (r.End.X, r.End.Y, -1, -1), (r.Position.X, r.End.Y, 1, -1) })
            {
                _t.DrawLine(new Vector2(cx, cy), new Vector2(cx + dx * cl, cy), warn, 2f);
                _t.DrawLine(new Vector2(cx, cy), new Vector2(cx, cy + dy * cl), warn, 2f);
            }
            for (int k = 0; k < 3; k++)
            {
                float ph = (float)((t * 0.6 + k / 3.0 + i * 0.13) % 1.0);
                var sp = ctr + new Vector2((k - 1) * rad * 0.4f + Mathf.Sin((float)t + k) * rad * 0.2f, -ph * rad * 2.2f);
                _t.DrawCircle(sp, rad * (0.3f + ph * 0.6f), new Color(0.1f, 0.09f, 0.09f, 0.4f * (1 - ph)));
            }
            Glow.Disc(_t, ctr, rad * 2.1f, new Color(1f, 0.4f, 0.1f, 0.35f * flick));
            for (int k = 0; k < 4; k++)
            {
                // alev kümesi: parça içinde gezinen, büyüyüp sönen sıcak lob
                float ph = (float)((t * (1.3 + k * 0.23) + k * 0.31 + i * 0.17) % 1.0);
                var off = new Vector2(Mathf.Sin(k * 2.4f + i) * rad * 0.45f, Mathf.Cos(k * 1.7f + i * 0.5f) * rad * 0.35f - ph * rad * 0.7f);
                float fr = rad * (0.75f - 0.45f * ph);
                Glow.Disc(_t, ctr + off, fr, new Color(1f, 0.28f + 0.2f * (1 - ph), 0.05f, 0.85f * (1 - ph * 0.6f)));
                Glow.Disc(_t, ctr + off, fr * 0.3f, new Color(1f, 0.85f, 0.4f, 0.85f * (1 - ph)), Glow.Hot);
            }
            for (int k = 0; k < 4; k++)
            {
                float ph = (float)((t * 1.1 + k * 0.27 + i * 0.4) % 1.0);
                var ep = ctr + new Vector2(Mathf.Sin(k * 3.3f + i + ph * 2f) * rad * 0.9f, -ph * rad * 1.9f);
                _t.DrawCircle(ep, 1.4f * (1.2f - ph), new Color(1f, 0.8f - 0.4f * ph, 0.3f, 1 - ph));
            }
        }
        foreach (var h in c.Holes)
        {
            var p = Units.ToPixels(design.CellToLocal(new System.Numerics.Vector2(h.X, h.Y)));
            float s = U * 0.9f;
            var pts = new[] { p + new Vector2(-s, -s * 0.3f), p + new Vector2(-s * 0.2f, s * 0.2f), p + new Vector2(s * 0.1f, -s * 0.5f), p + new Vector2(s * 0.6f, s * 0.4f) };
            _t.DrawPolyline(pts, new Color(0.02f, 0.02f, 0.03f), 7f, true);
            _t.DrawPolyline(pts, new Color(0.55f, 0.85f, 1f, 0.6f + 0.4f * Mathf.Sin((float)t * 9f + h.X)), 2f, true);
            // kaçan hava: yırtıktan dışarı uçuşan beyaz zerreler
            for (int k = 0; k < 4; k++)
            {
                float ph = (float)((t * 1.5 + k * 0.25) % 1.0);
                _t.DrawCircle(p + new Vector2(s * (0.2f + ph * 1.6f), -s * ph * 0.8f + k * 2), 1.5f + ph * 2.5f, new Color(0.85f, 0.95f, 1f, 0.7f * (1 - ph)));
            }
        }
    }

    /// <summary>Yakın görünümde tayfa ayrıntılı çizilir (Main kamera kademesinden ayarlar).</summary>
    public static bool CrewDetail = true;
    public static readonly Color[] RoleColors = { new(0.96f, 0.78f, 0.3f), new(0.38f, 0.8f, 1f), new(1f, 0.45f, 0.36f) };

    /// <summary>
    /// Tek tek tayfa (tur 33): koridordan yürüyen küçük figürler. Rol rengi gövdede, taşıdığı yük önünde
    /// (mermi sandığı sarı, enerji hücresi camgöbeği, füze kırmızı), çalışırken kıvılcım/sprey.
    /// </summary>
    private void DrawAgents(ShipDesign design, System.Collections.Generic.List<Uzay.Sim.World.CrewAgent> agents, float t)
    {
        var outline = new Color(0.03f, 0.03f, 0.04f);
        const float U = ShipView.U * 0.95f; // 14.12 kullanıcı: "dev gibi insanlar" -> insan ölçeği: omuz ~0,3 hücre, koridora rahat sığar (v0.44te 2.5 idi)
        foreach (var a in agents)
        {
            var pos = Units.ToPixels(design.CellToLocal(a.Pos));
            var col = RoleColors[(int)a.Role];
            if (!CrewDetail) { _t.DrawCircle(pos, U * 0.12f, outline); _t.DrawCircle(pos, U * 0.085f, col); continue; }
            var f = new Vector2(a.Facing.X, a.Facing.Y);
            if (f.LengthSquared() < 0.01f) f = Vector2.Right;
            var side = f.Orthogonal();
            bool moving = a.Path is not null;
            float swing = moving ? Mathf.Sin(a.Walk * 9f) : 0f;
            // v0.49: sade figür. Yumuşak gölge, rol renginde yuvarlak tulum, sırt çantası, baş. Yürürken iki ayak sırayla öne çıkar.
            _t.DrawCircle(pos + new Vector2(U * 0.03f, U * 0.05f), U * 0.2f, new Color(0f, 0f, 0f, 0.3f));
            if (moving)
            {
                _t.DrawCircle(pos + side * U * 0.08f + f * U * 0.12f * swing, U * 0.055f, outline);
                _t.DrawCircle(pos - side * U * 0.08f - f * U * 0.12f * swing, U * 0.055f, outline);
            }
            _t.DrawCircle(pos, U * 0.17f, outline);
            _t.DrawCircle(pos, U * 0.14f, col);
            _t.DrawCircle(pos - f * U * 0.03f + new Vector2(-U * 0.04f, -U * 0.05f), U * 0.07f, col.Lightened(0.3f));   // omuz parlaması
            _t.DrawCircle(pos - f * U * 0.1f, U * 0.065f, col.Darkened(0.5f));                                      // sırt çantası
            _t.DrawCircle(pos + f * U * 0.04f, U * 0.09f, outline);
            _t.DrawCircle(pos + f * U * 0.04f, U * 0.072f, new Color(0.95f, 0.8f, 0.66f));                          // yüz
            _t.DrawCircle(pos + f * U * 0.015f, U * 0.062f, new Color(0.26f, 0.19f, 0.14f));                        // saç (arkada)
            // yük: önde taşınır
            if (a.Carry != 0)
            {
                var c = pos + f * U * 0.24f;
                if (a.Carry == 2)
                {
                    _t.DrawCircle(c, U * 0.13f, new Color(0.3f, 0.9f, 1f, 0.35f));
                    _t.DrawCircle(c, U * 0.08f, new Color(0.6f, 0.97f, 1f));
                }
                else
                {
                    var boxCol = a.Carry == 3 ? new Color(0.85f, 0.25f, 0.2f) : new Color(0.85f, 0.68f, 0.28f);
                    var h1 = f * U * (a.Carry == 3 ? 0.15f : 0.09f); var h2 = side * U * 0.09f;
                    _t.DrawColoredPolygon(new[] { c - h1 - h2, c + h1 - h2, c + h1 + h2, c - h1 + h2 }, outline);
                    h1 *= 0.75f; h2 *= 0.7f;
                    _t.DrawColoredPolygon(new[] { c - h1 - h2, c + h1 - h2, c + h1 + h2, c - h1 + h2 }, boxCol);
                }
            }
            // iş başında: kaynak kıvılcımı / söndürme spreyi
            if (a.Task == 3 && a.Wait > 0)
            {
                for (int k = 0; k < 3; k++)
                {
                    float ph = (t * 3f + k * 0.33f) % 1f;
                    var sp = pos + f * U * (0.2f + ph * 0.35f) + side * U * 0.12f * Mathf.Sin(t * 20f + k * 2f);
                    _t.DrawCircle(sp, U * 0.05f * (1.2f - ph), a.Part == -2 ? new Color(0.7f, 0.9f, 1f, 1 - ph) : new Color(1f, 0.9f, 0.5f, 1 - ph));
                }
            }
            // silah başında: küçük hedef halkası
            if (a.Task == 4 && !moving) _t.DrawArc(pos, U * 0.26f, 0, Mathf.Tau, 12, new Color(col.R, col.G, col.B, 0.5f), 1f, true);
        }
    }

    /// <summary>Parça dokusunu döndürmesiyle birlikte çizer (doku döndürülmemiş haliyle çizilmiştir).</summary>
    internal void DrawPartTexture(ShipDesign design, PlacedPart p, Texture2D tex, CanvasItem? target = null, Color? modulate = null)
    {
        target ??= this;
        var placed = PartRect(design, p);
        var size = new Vector2(p.Def.Width * U, p.Def.Height * U);
        target.DrawSetTransform(placed.GetCenter(), Mathf.DegToRad(p.Rot), Vector2.One);
        target.DrawTextureRect(tex, new Rect2(-size / 2f, size).Grow(ShipArt.PadPx), false, modulate);
        target.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
    }

    internal static Rect2 CellRect(ShipDesign d, float x, float y, float w, float h)
    {
        var topLeft = Units.ToPixels(d.CellToLocal(new System.Numerics.Vector2(x, y)));
        return new Rect2(topLeft, new Vector2(w * U, h * U));
    }

    internal static Rect2 PartRect(ShipDesign d, PlacedPart p)
    {
        var r = p.Rect;
        return CellRect(d, r.X, r.Y, r.W, r.H);
    }

    internal static Rect2 HullRect(ShipDesign d) => CellRect(d, 0, 0, d.Hull.Width, d.Hull.Height);

    private void DrawDebug()
    {
        if (Ship is null) return;
        // Düğüm döndürülmüş; dünya yönlerini yerel çizime çevir.
        var vel = Units.ToPixels(Ship.Velocity).Rotated(-Rotation);
        _t.DrawLine(Vector2.Zero, vel, new Color(0.3f, 1f, 0.4f), 2f);
        if (Ship.Control.TargetAngle is float t)
            _t.DrawLine(Vector2.Zero, Vector2.FromAngle(t - Rotation) * 90f, new Color(1f, 0.9f, 0.2f, 0.8f), 2f);
        _t.DrawLine(Vector2.Zero, Vector2.Right * 70f, new Color(1f, 1f, 1f, 0.5f), 1f);
    }

    /// <summary>Amblem (gövdenin üst kenarında, gemiyle döner) ve ad etiketi (dönmez, ekranda sabit boy).</summary>
    private void DrawLivery(Uzay.Sim.Ships.ShipDesign design)
    {
        if (Emblem >= 0)
        {
            var hr = HullRect(design);
            var c = new Vector2(hr.Position.X + hr.Size.X * 0.35f, hr.Position.Y + U * 0.75f);
            DrawEmblem(this, c, U * 0.55f, Emblem, Paint ?? new Color(0.95f, 0.9f, 0.8f));
        }
    }

    private void DrawNameLabel(Uzay.Sim.Ships.ShipDesign design)
    {
        if (string.IsNullOrEmpty(NameLabel)) return;
        float z = GetViewport().GetCamera2D()?.Zoom.X ?? 1f;
        float s = Mathf.Clamp(1f / Mathf.Max(z, 0.05f), 0.6f, 4f);
        float r = Mathf.Max(design.Hull.Width, design.Hull.Height) * U * 0.62f;
        var font = ThemeDB.FallbackFont;
        var size = font.GetStringSize(NameLabel, HorizontalAlignment.Left, -1, 20);
        _t.DrawSetTransform(Vector2.Zero, 0, new Vector2(s, s));
        var pos = new Vector2(-size.X / 2, r / s + 18);
        _t.DrawStringOutline(font, pos, NameLabel, HorizontalAlignment.Left, -1, 20, 5, Colors.Black);
        _t.DrawString(font, pos, NameLabel, HorizontalAlignment.Left, -1, 20, Paint is { } pc ? pc.Lightened(0.35f) : new Color(0.6f, 0.9f, 1f));
        _t.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    /// <summary>8 basit amblem biçimi (karar 370): yıldız, halka, şerit, üçgen, elmas, haç, hilal, kanat.</summary>
    public static void DrawEmblem(CanvasItem ci, Vector2 c, float r, int kind, Color col)
    {
        var ink = new Color(0.08f, 0.07f, 0.08f);
        Vector2[] Poly(int n, float rot, float k = 1f) { var p = new Vector2[n]; for (int i = 0; i < n; i++) p[i] = c + Vector2.FromAngle(rot + i * Mathf.Tau / n) * r * k; return p; }
        void Fill(Vector2[] p) { ci.DrawColoredPolygon(p, col); var cl = new Vector2[p.Length + 1]; p.CopyTo(cl, 0); cl[^1] = p[0]; ci.DrawPolyline(cl, ink, 1.5f, true); }
        switch (kind)
        {
            case 0: // yıldız
                var st = new Vector2[10];
                for (int i = 0; i < 10; i++) st[i] = c + Vector2.FromAngle(-Mathf.Pi / 2 + i * Mathf.Pi / 5) * r * (i % 2 == 0 ? 1f : 0.45f);
                Fill(st); break;
            case 1: // halka
                ci.DrawArc(c, r * 0.75f, 0, Mathf.Tau, 24, ink, r * 0.55f, true);
                ci.DrawArc(c, r * 0.75f, 0, Mathf.Tau, 24, col, r * 0.35f, true); break;
            case 2: // şerit (çift ok)
                Fill(new[] { c + new Vector2(-r, -r * 0.2f), c + new Vector2(0, -r), c + new Vector2(r, -r * 0.2f), c + new Vector2(r, r * 0.3f), c + new Vector2(0, -r * 0.5f), c + new Vector2(-r, r * 0.3f) });
                break;
            case 3: Fill(Poly(3, -Mathf.Pi / 2)); break; // üçgen
            case 4: Fill(Poly(4, 0)); break; // elmas
            case 5: // haç
                Fill(new[] { c + new Vector2(-r * 0.3f, -r), c + new Vector2(r * 0.3f, -r), c + new Vector2(r * 0.3f, -r * 0.3f), c + new Vector2(r, -r * 0.3f), c + new Vector2(r, r * 0.3f), c + new Vector2(r * 0.3f, r * 0.3f), c + new Vector2(r * 0.3f, r), c + new Vector2(-r * 0.3f, r), c + new Vector2(-r * 0.3f, r * 0.3f), c + new Vector2(-r, r * 0.3f), c + new Vector2(-r, -r * 0.3f), c + new Vector2(-r * 0.3f, -r * 0.3f) });
                break;
            case 6: // hilal: dış yay sola, iç yay sağa kaymış
                var cr = new System.Collections.Generic.List<Vector2>();
                for (int i = 0; i <= 12; i++) cr.Add(c + Vector2.FromAngle(Mathf.Lerp(0.8f, Mathf.Tau - 0.8f, i / 12f)) * r);
                for (int i = 12; i >= 0; i--) cr.Add(c + new Vector2(r * 0.4f, 0) + Vector2.FromAngle(Mathf.Lerp(1.15f, Mathf.Tau - 1.15f, i / 12f)) * r * 0.72f);
                Fill(cr.ToArray()); break;
            default: // kanat
                Fill(new[] { c + new Vector2(0, -r * 0.3f), c + new Vector2(r, -r * 0.7f), c + new Vector2(r * 0.7f, r * 0.2f), c + new Vector2(0, r * 0.6f), c + new Vector2(-r * 0.7f, r * 0.2f), c + new Vector2(-r, -r * 0.7f) });
                break;
        }
    }

    public static Color ColorOf(PartCategory c) => c switch
    {
        PartCategory.Reactor => new Color(0.75f, 0.85f, 0.3f),
        PartCategory.Engine => new Color(0.95f, 0.55f, 0.2f),
        PartCategory.Weapon => new Color(0.85f, 0.25f, 0.25f),
        PartCategory.Turret => new Color(0.6f, 0.15f, 0.2f),
        PartCategory.Shield => new Color(0.3f, 0.8f, 0.95f),
        PartCategory.Armor => new Color(0.62f, 0.64f, 0.66f),
        PartCategory.Cargo => new Color(0.6f, 0.45f, 0.3f),
        PartCategory.MiningLaser => new Color(0.65f, 0.4f, 0.9f),
        PartCategory.Bridge => new Color(0.35f, 0.55f, 1f),
        PartCategory.Scanner => new Color(0.35f, 0.85f, 0.72f),
        _ => Colors.Magenta,
    };
}

/// <summary>
/// Işıktan etkilenmeyen, toplamalı (additive) katman: emisyon maskeleri (karar 453) ve motor alevi.
/// </summary>
public partial class EmitView : Node2D
{
    public ShipView Source = null!;

    public override void _Ready()
    {
        Material = new CanvasItemMaterial
        {
            BlendMode = CanvasItemMaterial.BlendModeEnum.Add,
            LightMode = CanvasItemMaterial.LightModeEnum.Unshaded,
        };
    }

    public override void _Draw()
    {
        var ship = Source.Ship;
        if (ship is null) return;
        var design = ship.Design;

        var hullArt = design.Hull.Custom ? null : ShipArt.Hull(design.Hull.Id, ship.Style);
        if (hullArt?.Emit is { } he)
            DrawTextureRect(he, ShipView.HullRect(design).Grow(ShipArt.PadPx), false);

        // Kalkan balonu: hasar alınca parlar, yavaşça söner
        if (ship.ShieldMax > 0 && ship.Shield > 0)
        {
            float recent = Mathf.Clamp(ship.ShieldRegenTimer / 3f, 0f, 1f);
            float fill = ship.Shield / ship.ShieldMax;
            float r = design.Radius * Units.PixelsPerUnit + 6f;
            // sanat turu v0.44: kalkan düz çizgi değil balon. İç yumuşak dolgu, parlak kenar, yavaş dönen enerji yayları; renk ırka göre.
            var sc = (ship.Style ?? "") switch
            {
                "orun" => new Color(0.7f, 0.55f, 1f), "kul" => new Color(1f, 0.55f, 0.75f), "korsan" => new Color(1f, 0.6f, 0.4f),
                "orgu" => new Color(1f, 0.9f, 0.88f), _ => new Color(0.4f, 0.85f, 1f),
            };
            float st = Time.GetTicksMsec() * 0.001f;
            float glowA = 0.035f + 0.3f * recent * fill;   // 14.12: boşta kalkan neredeyse görünmez; isabet alınca parlar (gemi okunur kalsın)
            if (Settings.VfxScale > 0.3f)
            {
                Glow.Disc(this, Vector2.Zero, r * 1.02f, new Color(sc, 0.012f + 0.09f * recent));
                Glow.Shock(this, Vector2.Zero, r * 1.08f, new Color(sc, 0.02f + 0.08f * recent * fill));
            }
            DrawArc(Vector2.Zero, r, 0, Mathf.Tau, 64, new Color(sc, glowA), 1.4f, true);
            // enerji yayları: kalkan doluluğu kadar yay görünür (zayıf kalkan seyrek ve kesik görünür)
            int arcs = Mathf.Max(2, Mathf.RoundToInt(6 * fill));
            for (int k = 0; k < arcs; k++)
            {
                float a0 = st * 0.35f + k * Mathf.Tau / 6f + ship.Id * 0.7f;
                DrawArc(Vector2.Zero, r, a0, a0 + 0.5f, 10, new Color(sc.Lightened(0.35f), 0.07f + 0.5f * recent), 1.8f, true);
            }
        }

        // v0.61: toparlanan motorlarda (iyon, nükleer) alev gaz düzeyini izler, anında tam boya çıkmaz
        float thrust = ship.SpoolTime > 0.01f && ship.Control.Thrust > 0 ? Mathf.Clamp(ship.Throttle, 0f, 1f) : Mathf.Clamp(ship.Control.Thrust, 0f, 1f);
        for (int i = 0; i < design.Parts.Count; i++)
        {
            var p = design.Parts[i];
            if (!ship.IsPartAlive(i)) continue;
            // 14.12: çatı kapalıyken iç parçaların (reaktör, kalkan, köprü) ışık maskesi çatının üstünden parlamasın
            bool inner = !ShipView.IsExterior(p);
            bool room = inner && !Source._lod && (ShipView.RoomOf(p.Def) != ShipView.Room.None || Uzay.Sim.World.Logistics.IsQuarters(p.Def));   // v0.63: kodla çizilen odada simge ışık maskesi yok
            if (ShipView.CodeMaterial(p.Def, design.Blueprint.Look ?? ship.Style ?? "") == "lattice") room = true; // v0.70: kodla çizilen Sayıcı zırhında sprite ışığı yok
            if (!room && ShipArt.Part(p.Def.Art, ship.Style)?.Emit is { } pe && Source.SplitGun(p))
            {
                // v0.65: geri tepen silahın ışık maskesi de iki dilim; namlu bandındaki ışık namluyla birlikte kayar
                var cut = ShipView.CutOf(p.Def, ship.Style ?? "", pe.GetSize());
                var fp = ShipView.ProfileOf(p.Def);
                Source.DrawGunBody(this, design, p, pe, cut, Colors.White);
                Source.DrawGunBarrel(this, design, p, pe, cut, Source.GunShift(i, fp, p.Def), Colors.White);
            }
            else if (!room && ShipArt.Part(p.Def.Art, ship.Style)?.Emit is { } pe2 && (!inner || Source.Roof < 0.5f))
                Source.DrawPartTexture(design, p, pe2, this, p.Def.Category == PartCategory.Reactor ? new Color(0.45f, 0.45f, 0.45f, 1f - Source.Roof * 2f) : inner ? new Color(1, 1, 1, 1f - Source.Roof * 2f) : null);
            if (p.Def.Category == PartCategory.Engine && thrust > 0.01f)
                DrawFlame(ShipView.PartRect(design, p), thrust, FlameStyle(p.Def, ship.Style ?? ""), EngineFx.Of(p.Def));
        }
    }

    /// <summary>
    /// Motor alevi imzası (v0.44): etiket ve ırk stiline göre renk, boy ve en. İyon ince ve uzun mavi, art yakıcı uzun turuncu,
    /// füzyon beyaz-camgöbeği, plazma mor, karşımadde pembe, Orun kısa turkuaz, Kül kısa geniş gri-pembe sis, sıçrama altın.
    /// </summary>
    public static (Color Col, float Len, float Wid) FlameStyle(PartDef def, string style)
    {
        bool T(string t) => System.Array.IndexOf(def.Tags, t) >= 0;
        if (T("silent")) return (new Color(1f, 0.45f, 0.4f), 0.22f, 1.1f); // Sayıcılar: alev yok, yalnız soluk kırmızı parıltı
        if (T("grav")) return (new Color(0.62f, 0.5f, 1f), 0.9f, 1f);
        if (T("torch")) return (new Color(0.62f, 0.9f, 1f), 1.5f, 0.9f);
        if (T("nuclear")) return (new Color(1f, 0.82f, 0.9f), 1.45f, 0.7f);
        if (T("pulse")) return (new Color(1f, 0.7f, 0.28f), 1.15f, 1f);
        if (T("ion")) return (new Color(0.5f, 0.82f, 1f), 1.7f, 0.5f);
        if (T("afterburner")) return (new Color(1f, 0.62f, 0.22f), 1.6f, 0.95f);
        if (T("antimatter")) return (new Color(1f, 0.6f, 0.85f), 1.25f, 1f);
        if (T("plasma")) return (new Color(0.75f, 0.55f, 1f), 1.2f, 1f);
        if (T("fusion")) return (new Color(0.7f, 0.95f, 1f), 1.35f, 1.1f);
        if (T("crystal")) return (new Color(0.45f, 1f, 0.82f), 0.75f, 1.2f);
        if (T("kul")) return (new Color(0.85f, 0.6f, 0.75f), 0.7f, 1.5f);
        if (T("skip")) return (new Color(1f, 0.9f, 0.55f), 1.5f, 0.8f);
        if (T("mavi")) return (new Color(0.5f, 0.78f, 1f), 1f, 0.9f);
        if (T("vector")) return (new Color(1f, 0.85f, 0.5f), 0.6f, 0.8f);
        var c = style switch
        {
            "mavi" => new Color(0.35f, 0.7f, 1f),
            "orun" => new Color(0.4f, 1f, 0.6f),
            "kul" => new Color(0.8f, 0.45f, 1f),
            "korsan" => new Color(1f, 0.35f, 0.22f),
            _ => def.Tier switch { <= 1 => new Color(1f, 0.55f, 0.2f), 2 => new Color(1f, 0.75f, 0.3f), 3 => new Color(0.4f, 0.85f, 1f), 4 => new Color(0.65f, 0.55f, 1f), _ => new Color(1f, 0.92f, 0.6f) },
        };
        return (c, 1f, 1f);
    }

    private void DrawFlame(Rect2 engineRect, float thrust, (Color Col, float Len, float Wid) fs, EngineFx.Kind kind = EngineFx.Kind.Soft)
    {
        var col = fs.Col;
        float time = Time.GetTicksMsec() * 0.001f;
        float seed = engineRect.Position.X * 0.37f + engineRect.Position.Y * 0.11f;
        float flicker = 0.88f + 0.08f * Mathf.Sin(time * 47f + seed) + 0.04f * Mathf.Sin(time * 113f + seed * 2f);
        float h = engineRect.Size.Y * fs.Wid;
        float len = engineRect.Size.Y * (0.9f + 2.2f * thrust) * flicker * fs.Len;
        float x0 = engineRect.Position.X + 1f;
        float yMid = engineRect.Position.Y + engineRect.Size.Y * 0.5f;
        var head = new Vector2(x0, yMid);
        var back = Vector2.Left;
        // geniş soluk hale, renkli gövde, sıcak beyaz çekirdek (yumuşak dokular, toplamalı)
        // sanat turu 6: alev renkli kalsın. Büyük motorlarda boy kısılır, beyaz çekirdek küçük ve kısa; doygun gövde okunur
        len = Mathf.Min(len, 26f + h * 2.6f);
        if (kind is EngineFx.Kind.Ion or EngineFx.Kind.Torch or EngineFx.Kind.Nuclear or EngineFx.Kind.Grav) len /= flicker; // sabit ışınlar titremez
        if (EngineFx.Draw(this, kind, head, engineRect.Size.Y, len, thrust, col, time, seed, ShipView.CrewDetail)) return;
        Glow.Streak(this, head + Vector2.Right * h * 0.2f, Vector2.Right, len * 1.5f, h * 0.95f, new Color(col, 0.1f * thrust + 0.04f));   // 14.12: dar ve uzun hale (koni değil jet)
        Glow.Streak(this, head + Vector2.Right * h * 0.1f, Vector2.Right, len, h * 0.62f, new Color(col.Darkened(0.12f), 0.7f));
        Glow.Streak(this, head, Vector2.Right, len * 0.6f, h * 0.36f, new Color(col.Lightened(0.25f), 0.75f), Glow.Hot);
        Glow.Streak(this, head, Vector2.Right, len * (0.18f + 0.12f * thrust), h * 0.16f, new Color(1f, 0.98f, 0.92f, 0.55f + 0.3f * thrust), Glow.Hot);
        Glow.Disc(this, head, h * 0.34f, new Color(col.Lightened(0.3f), 0.25f + 0.3f * thrust));
        // imza biçimi: uzun ince alevlerde (iyon, art yakıcı, sıçrama) iğne çekirdek; geniş kısa alevlerde (Kül, kristal) yanlara taşan sis lobları
        if (fs.Len >= 1.4f) Glow.Streak(this, head, Vector2.Right, len * 1.25f, h * 0.14f, new Color(1f, 1f, 1f, 0.9f), Glow.Hot);
        if (fs.Wid >= 1.15f)
            for (int k = -1; k <= 1; k += 2)
            {
                float wob = Mathf.Sin(time * 3.1f + seed + k) * 0.15f;
                Glow.Disc(this, head + back * len * (0.45f + wob) + Vector2.Down * k * h * 0.32f, h * 0.5f, new Color(col, 0.35f));
            }
        // şok elmasları: tam itkide alev boyunca kayan parlak boğumlar
        if (thrust > 0.6f && ShipView.CrewDetail)
            for (int k = 0; k < 3; k++)
            {
                float u = ((time * 2.2f + k / 3f + seed) % 1f + 1f) % 1f;
                Glow.Disc(this, head + back * len * (0.15f + 0.55f * u), h * 0.22f * (1f - u), new Color(1f, 1f, 0.95f, 0.8f * (1f - u)), Glow.Hot);
            }
    }
}
