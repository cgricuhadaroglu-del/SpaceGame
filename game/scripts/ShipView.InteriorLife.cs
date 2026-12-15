using Godot;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;

namespace Uzay.Game;

/// <summary>
/// v0.65 (kullanıcı 15.12: "gemi içi elemanların çizimleri detaylansın, gemi yakınlaşınca yaşıyor olmalı").
///  - Oda katmanı: bütün odalar, kamara ve koridor ışıktan etkilenmeyen `Rooms` katmanında (<see cref="DrawRooms"/>). Sahne ışığı ve
///    HDR 2B tonu değiştirmez; iç mekân kendi tavan lambasıyla aydınlanır. Çatı kapanırken katman solar.
///  - v0.63'te simge kalan parçalar artık oda: tarayıcı/karıştırıcı, kalkan jeneratörü, hangar, radyatör, onarım/çekici ışın, sonda.
///  - Canlılık `RoomLife` katmanında (<see cref="DrawInteriorLive"/>): oda durumu (v0.63 kuralı: yalnız durum anlatan hareket),
///    kapılar (ShipView.Doors.cs) ve koltuklarda oturan tayfa (sabit durur; arada bir başını çevirir).
/// KURAL değişmedi: pasif oda sabit. Yeni hareketler: tarayıcı çanağı (tarıyor), radyatör kanadı (ısı), kalkan bobini (doluluk),
/// hangar pist ışığı (yalnız dron kalkışında), kapı (tayfa geçerken).
/// </summary>
public partial class ShipView
{
    private void SyncRoomLayers()
    {
        if (_rooms is null || _ilive is null) return;
        bool show = !_lod && _roof < 0.999f && Ship is not null;
        _rooms.Visible = show;
        if (show) _rooms.Modulate = new Color(1, 1, 1, 1f - _roof);
        bool live = show && _roof < 0.75f;
        _ilive.Visible = live;
        if (live) _ilive.Modulate = new Color(1, 1, 1, Mathf.Clamp((0.75f - _roof) * 4f, 0f, 1f));
    }

    /// <summary>Oda katmanı (önbellekli): koridor, kamara, odalar, sonra kapı çerçeveleri.</summary>
    internal void DrawRooms(CanvasItem target)
    {
        if (Ship is null || _lod) return;
        var design = Ship.Design;
        bool lost = HasLostCells;
        _seats.Clear();
        for (int pass = 0; pass < 2; pass++)   // önce koridor (duvarı odanın altında kalsın), sonra odalar
            for (int i = 0; i < design.Parts.Count; i++)
            {
                var p = design.Parts[i];
                if (!InRoomLayer(p.Def) || (lost && Gone(design, i))) continue;
                bool corr = Uzay.Sim.World.Logistics.IsCorridor(p.Def);
                if (corr != (pass == 0)) continue;
                float hp = p.Def.Hp > 0 ? Ship.PartHp[i] / p.Def.Hp : 1f;
                if (!DrawCrewPart(design, p, hp, target)) DrawRoomPart(target, design, p, hp);
            }
        DrawDoorFrames(target, design);
    }

    /// <summary>Canlı iç katman (her kare, ışıksız): oda durumu, oturan tayfa, kapı kanatları.</summary>
    internal void DrawInteriorLive(CanvasItem target)
    {
        if (Ship is null || _lod) return;
        var design = Ship.Design;
        _t = target;
        float t = Time.GetTicksMsec() * 0.001f;
        bool lost = HasLostCells;
        if (!Ship.Disabled)
            for (int i = 0; i < design.Parts.Count; i++)
            {
                var p = design.Parts[i];
                if (!Ship.IsPartAlive(i) || (lost && Gone(design, i))) continue;
                var room = RoomOf(p.Def);
                bool quarters = Uzay.Sim.World.Logistics.IsQuarters(p.Def);
                if (room == Room.None && !quarters) continue;
                float hp = p.Def.Hp > 0 ? Ship.PartHp[i] / p.Def.Hp : 1f;
                float flick = hp < 0.5f ? 0.55f + 0.45f * Mathf.Sin(t * 23f + i * 1.7f) * Mathf.Sin(t * 7.3f + i) : 1f;
                if (room != Room.None) DrawRoomLife(design, p, room, t, t + i * 0.73f, flick);
                if (CrewDetail && _seats.TryGetValue(p, out var seats) && seats.Length > 0) DrawSitters(design, p, room, seats, t, i);
            }
        DrawDoorLeaves(design, t);
        _ilifeT = t;
        _t = this;
    }

    /// <summary>
    /// Koltuktaki tayfa: gövde koltuğa oturur, baş konsola bakar. Hareket yalnız arada bir başın yana dönmesi (10-16 sn'de bir, 2 sn).
    /// Köprü koltukları hep dolu; diğer odalarda koltukların yaklaşık üçte ikisi. Sayıcılar'da şarj yuvasında duran gövde, tek kırmızı göz.
    /// </summary>
    private void DrawSitters(ShipDesign design, PlacedPart p, Room room, Vector3[] seats, float t, int part)
    {
        var n = PenFor(_t, design, p, 1f);
        RoomXf(_t, n, room, design, p);
        var role = room switch { Room.Bridge => RoleColors[0], Room.Lab or Room.Sensor or Room.Decoder or Room.Market or Room.Dig => RoleColors[1], Room.None => new Color(0.7f, 0.72f, 0.78f), _ => RoleColors[0] };
        for (int k = 0; k < seats.Length; k++)
        {
            int seed = part * 31 + k * 7;
            if (room != Room.Bridge && Hash(seed, 11) > (room == Room.None ? 0.35f : 0.66f)) continue;
            float x = seats[k].X, y = seats[k].Y, face = seats[k].Z + Mathf.Pi;
            float period = 10f + 6f * Hash(seed, 13), ph = (t + Hash(seed, 17) * period) % period;
            float turn = ph < 2f ? Mathf.Sin(ph / 2f * Mathf.Pi) * (Hash(seed, 19) < 0.5f ? 0.9f : -0.9f) : 0f;
            var f = Vector2.FromAngle(face); var hd = Vector2.FromAngle(face + turn);
            if (n.Race == 5)
            {
                n.Rect(x - 0.06f, y - 0.06f, 0.12f, 0.12f, n.C(n.Ink)); n.Rect(x - 0.048f, y - 0.048f, 0.096f, 0.096f, n.C(0.78f, 0.79f, 0.82f));
                n.Disc(x + hd.X * 0.03f, y + hd.Y * 0.03f, 0.016f, new Color(1f, 0.25f, 0.2f));
                continue;
            }
            // kollar konsola uzanır
            n.Disc(x + f.X * 0.07f - f.Y * 0.055f, y + f.Y * 0.07f + f.X * 0.055f, 0.022f, n.C(role.Darkened(0.2f)));
            n.Disc(x + f.X * 0.07f + f.Y * 0.055f, y + f.Y * 0.07f - f.X * 0.055f, 0.022f, n.C(role.Darkened(0.2f)));
            n.Disc(x, y, 0.07f, n.C(n.Ink)); n.Disc(x, y, 0.057f, n.C(role));
            n.Disc(x - f.X * 0.02f - 0.015f, y - f.Y * 0.02f - 0.02f, 0.026f, n.C(role.Lightened(0.28f)));
            n.Disc(x + hd.X * 0.02f, y + hd.Y * 0.02f, 0.04f, n.C(n.Ink));
            n.Disc(x + hd.X * 0.02f, y + hd.Y * 0.02f, 0.031f, n.C(0.95f, 0.8f, 0.66f));
            n.Disc(x + hd.X * 0.006f, y + hd.Y * 0.006f, 0.027f, n.C(Hash(seed, 23) < 0.5f ? new Color(0.26f, 0.19f, 0.14f) : new Color(0.5f, 0.36f, 0.2f)));
        }
        _t.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
    }

    // ------------------------------------------------------------------ tarayıcı / karıştırıcı
    private static (float X, float Y, float R) DishOf(Pen n) => (n.W >= 2f ? 0.62f : n.W * 0.5f, n.W >= 2f ? n.H * 0.5f : n.H * 0.42f, Mathf.Min(n.H, n.W) * 0.27f);

    /// <summary>Algılayıcı odası: döner çanak kaidesi (çanak canlı katmanda), dalga kılavuzu, operatör konsolu. Karıştırıcıda çanak yerine verici dikmeleri.</summary>
    private static void RoomSensor(Pen n, PartDef d)
    {
        float W = n.W, H = n.H;
        n.Floor = n.Floor.Darkened(0.08f);
        n.FloorBase();
        bool ecm = d.HasTag("ecm") && !d.HasTag("longscan"), cloak = d.HasTag("cloak");
        var tone = ecm ? new Color(0.85f, 0.5f, 1f) : new Color(0.45f, 1f, 0.82f);
        var (dx, dy, dr) = DishOf(n);
        // kaide: dişli halka, yatak
        n.Disc(dx, dy, dr + 0.07f, new Color(0, 0, 0, 0.26f));
        n.Disc(dx, dy, dr + 0.045f, n.C(n.Ink));
        n.Disc(dx, dy, dr + 0.03f, n.C(n.Mat(new Color(0.36f, 0.39f, 0.45f))));
        for (int k = 0; k < 12; k++) { float a = k * Mathf.Tau / 12f; n.Disc(dx + Mathf.Cos(a) * (dr + 0.005f), dy + Mathf.Sin(a) * (dr + 0.005f), 0.012f, n.C(n.Ink, 0.8f)); }
        n.Disc(dx, dy, dr - 0.03f, n.C(0.09f, 0.12f, 0.14f));
        n.Ring(dx, dy, dr - 0.03f, n.C(tone, 0.5f), 0.014f);
        if (ecm)
        {
            // karıştırıcı: üç verici dikmesi ve aralarında bobin
            for (int k = 0; k < 3; k++)
            {
                float a = k * Mathf.Tau / 3f - 1.57f, ex = dx + Mathf.Cos(a) * dr * 0.55f, ey = dy + Mathf.Sin(a) * dr * 0.55f;
                n.Line(dx, dy, ex, ey, n.C(0.72f, 0.5f, 0.28f), 0.025f);
                n.Disc(ex, ey, 0.05f, n.C(n.Ink)); n.Disc(ex, ey, 0.038f, n.C(0.62f, 0.64f, 0.7f)); n.Disc(ex, ey, 0.016f, n.C(tone));
            }
            n.Disc(dx, dy, 0.05f, n.C(n.Ink)); n.Disc(dx, dy, 0.035f, n.C(cloak ? new Color(0.5f, 0.6f, 0.9f) : tone.Darkened(0.2f)));
        }
        // dalga kılavuzu ve konsol
        if (W >= 2f)
        {
            n.Pipe(dx + dr + 0.03f, dy, W - 0.62f, dy, 0.045f, new Color(0.72f, 0.5f, 0.28f));
            n.Box(W - 0.6f, 0.14f, 0.2f, H - 0.28f, new Color(0.34f, 0.37f, 0.43f));
            n.Screen(W - 0.57f, 0.19f, 0.14f, 0.22f, tone);
            n.Screen(W - 0.57f, H - 0.41f, 0.14f, 0.22f, new Color(1f, 0.8f, 0.4f));
            for (int k = 0; k < 3; k++) n.Disc(W - 0.5f, H * 0.5f - 0.05f + k * 0.05f, 0.012f, n.C(k == 0 ? tone : new Color(0.75f, 0.78f, 0.82f)));
            n.Seat(W - 0.78f, H * 0.5f, Mathf.Pi);
            n.Box(W - 0.28f, 0.14f, 0.15f, H - 0.28f, new Color(0.26f, 0.28f, 0.33f));   // kayıt dolabı
            for (int k = 0; k < 4; k++) n.Line(W - 0.25f, 0.22f + k * (H - 0.44f) / 3f, W - 0.16f, 0.22f + k * (H - 0.44f) / 3f, n.C(tone, 0.7f), 0.012f);
        }
        else
        {
            n.Pipe(dx, dy + dr + 0.03f, dx, H - 0.27f, 0.04f, new Color(0.72f, 0.5f, 0.28f));
            n.Box(0.14f, H - 0.27f, W - 0.28f, 0.16f, new Color(0.34f, 0.37f, 0.43f));
            n.Screen(0.19f, H - 0.245f, 0.3f, 0.11f, tone);
            for (int k = 0; k < 3; k++) n.Disc(0.6f + k * 0.07f, H - 0.19f, 0.014f, n.C(k == 0 ? tone : new Color(0.75f, 0.78f, 0.82f)));
        }
        n.Bolts();
    }

    // ------------------------------------------------------------------ kalkan jeneratörü
    private static void RoomShield(Pen n)
    {
        float W = n.W, H = n.H, cx = W / 2f, cy = H / 2f, r = Mathf.Min(W, H) * 0.3f;
        n.Floor = n.Floor.Lerp(new Color(0.12f, 0.2f, 0.28f), 0.4f);
        n.FloorBase();
        var blue = new Color(0.45f, 0.85f, 1f);
        // soğutma hatları köşelerden merkeze
        foreach (var (qx, qy) in new[] { (0.2f, 0.2f), (W - 0.2f, 0.2f), (0.2f, H - 0.2f), (W - 0.2f, H - 0.2f) })
        {
            n.Pipe(qx, qy, cx + (qx - cx) * 0.55f, cy + (qy - cy) * 0.55f, 0.04f, new Color(0.4f, 0.6f, 0.7f));
            n.Tank(qx, qy, 0.1f, blue.Darkened(0.2f));
        }
        // jeneratör: kaide, sekiz alan bobini, çekirdek kuyusu (ışığı canlı katmanda)
        n.Disc(cx, cy, r + 0.07f, new Color(0, 0, 0, 0.28f));
        n.Disc(cx, cy, r + 0.04f, n.C(n.Ink));
        n.Disc(cx, cy, r + 0.025f, n.C(n.Mat(new Color(0.4f, 0.43f, 0.49f))));
        n.Ring(cx, cy, r - 0.02f, n.C(0.62f, 0.66f, 0.72f, 0.6f), 0.02f, 3.4f, 4.9f);
        for (int k = 0; k < 8; k++)
        {
            float a = k * Mathf.Tau / 8f + 0.39f, bx = cx + Mathf.Cos(a) * r * 0.72f, by = cy + Mathf.Sin(a) * r * 0.72f;
            n.Disc(bx, by, r * 0.19f + 0.012f, n.C(n.Ink));
            n.Disc(bx, by, r * 0.19f, n.C(0.72f, 0.5f, 0.28f));
            n.Ring(bx, by, r * 0.11f, n.C(0.45f, 0.3f, 0.16f), 0.012f);
            n.Disc(bx, by, r * 0.06f, n.C(0.2f, 0.22f, 0.26f));
        }
        n.Disc(cx, cy, r * 0.42f, n.C(n.Ink));
        n.Disc(cx, cy, r * 0.37f, n.C(0.08f, 0.14f, 0.2f));
        n.Ring(cx, cy, r * 0.37f, n.C(n.Trim), 0.018f);
        // kumanda sütunu
        n.Box(cx - 0.16f, H - 0.25f, 0.32f, 0.13f, new Color(0.34f, 0.37f, 0.43f));
        n.Screen(cx - 0.12f, H - 0.225f, 0.14f, 0.08f, blue);
        n.Disc(cx + 0.09f, H - 0.185f, 0.014f, n.C(0.5f, 1f, 0.6f));
        n.Bolts();
    }

    // ------------------------------------------------------------------ hangar
    private static int HangarPads(Pen n) => n.W >= 4f ? 4 : 2;
    private static (float X, float Y, float S) HangarPad(Pen n, int k)
    {
        if (n.W >= 4f) return (1.05f + (k % 2) * 1.9f, 1.05f + (k / 2) * 1.9f, 0.62f);
        return (n.W * 0.5f, n.H * (0.28f + 0.44f * k), n.H * 0.17f);
    }

    /// <summary>Hangar: pist işaretli güverte, beşiklerinde dronlar, yakıt hortumu, alet arabası. Pist ışıkları canlı katmanda (yalnız kalkışta koşar).</summary>
    private static void RoomHangar(Pen n)
    {
        float W = n.W, H = n.H;
        n.Floor = n.Floor.Darkened(0.14f);
        n.FloorBase();
        var yel = n.C(0.95f, 0.78f, 0.2f, 0.75f);
        // pruva kapısı: tehlike şeritli eşik
        n.Rect(W - 0.2f, 0.12f, 0.12f, H - 0.24f, n.C(n.Ink));
        for (float y = 0.16f; y < H - 0.2f; y += 0.16f) n.Poly(yel, W - 0.19f, y, W - 0.09f, y + 0.06f, W - 0.09f, y + 0.12f, W - 0.19f, y + 0.06f);
        // pist ekseni
        for (float x = 0.3f; x < W - 0.35f; x += 0.24f) n.Line(x, H / 2f, x + 0.12f, H / 2f, n.C(0.9f, 0.9f, 0.86f, 0.4f), 0.02f);
        for (int k = 0; k < HangarPads(n); k++)
        {
            var (px, py, s) = HangarPad(n, k);
            // beşik: köşe işaretleri ve halka
            n.Ring(px, py, s, n.C(n.Trim, 0.45f), 0.02f);
            foreach (float sg in new[] { -1f, 1f }) { n.Line(px - s, py + sg * s, px - s * 0.6f, py + sg * s, yel, 0.022f); n.Line(px + s, py + sg * s, px + s * 0.6f, py + sg * s, yel, 0.022f); }
            // dron: ok gövde, iki kanat, kokpit camı, motor
            var body = n.Mat(new Color(0.55f, 0.58f, 0.64f));
            n.Poly(new Color(0, 0, 0, 0.3f), px - s * 0.74f, py - s * 0.6f, px + s * 0.95f, py + 0.02f, px - s * 0.74f, py + s * 0.66f);
            n.Poly(n.C(n.Ink), px - s * 0.78f, py - s * 0.62f, px + s * 0.9f, py, px - s * 0.78f, py + s * 0.62f, px - s * 0.5f, py);
            n.Poly(n.C(body), px - s * 0.66f, py - s * 0.5f, px + s * 0.8f, py, px - s * 0.66f, py + s * 0.5f, px - s * 0.4f, py);
            n.Poly(n.C(body.Lightened(0.2f)), px - s * 0.66f, py - s * 0.5f, px + s * 0.8f, py, px - s * 0.4f, py);
            n.Poly(n.C(n.Trim), px - s * 0.6f, py - s * 0.42f, px - s * 0.2f, py - s * 0.26f, px - s * 0.42f, py - s * 0.12f);
            n.Poly(n.C(n.Trim.Darkened(0.25f)), px - s * 0.6f, py + s * 0.42f, px - s * 0.2f, py + s * 0.26f, px - s * 0.42f, py + s * 0.12f);
            n.Poly(n.C(0.25f, 0.5f, 0.7f), px + s * 0.1f, py - s * 0.1f, px + s * 0.48f, py, px + s * 0.1f, py + s * 0.1f);
            n.Disc(px - s * 0.42f, py, s * 0.11f, n.C(n.Ink)); n.Disc(px - s * 0.42f, py, s * 0.07f, n.C(0.3f, 0.32f, 0.36f));
        }
        // yakıt hortumu ve alet arabası (kıç duvarı)
        n.Tank(0.24f, 0.26f, 0.11f, new Color(0.85f, 0.55f, 0.2f));
        n.Line(0.3f, 0.34f, 0.44f, 0.5f, n.C(n.Ink), 0.03f); n.Line(0.44f, 0.5f, 0.38f, 0.66f, n.C(n.Ink), 0.03f);
        n.Box(0.14f, H - 0.4f, 0.24f, 0.22f, new Color(0.7f, 0.3f, 0.24f));
        n.Line(0.18f, H - 0.33f, 0.34f, H - 0.33f, n.C(0.8f, 0.82f, 0.85f), 0.016f); n.Line(0.18f, H - 0.26f, 0.3f, H - 0.26f, n.C(0.8f, 0.82f, 0.85f), 0.016f);
        n.Bolts();
    }

    // ------------------------------------------------------------------ radyatör
    private static int RadFins(Pen n) => Mathf.RoundToInt(n.W * 7f);

    /// <summary>Soğutma odası: pompa, toplayıcı boru, kanat paketi. Kanatların kızarması canlı katmanda (gemi ısısı).</summary>
    private static void RoomRadiator(Pen n)
    {
        float W = n.W, H = n.H;
        n.Floor = n.Floor.Darkened(0.2f);
        n.FloorBase();
        n.Pipe(0.14f, 0.2f, W - 0.14f, 0.2f, 0.06f, new Color(0.75f, 0.4f, 0.25f));       // sıcak hat
        n.Pipe(0.14f, H - 0.2f, W - 0.14f, H - 0.2f, 0.06f, new Color(0.4f, 0.6f, 0.75f));   // soğuk hat
        int fins = RadFins(n);
        for (int k = 0; k < fins; k++)
        {
            float x = 0.16f + (k + 0.5f) * (W - 0.32f) / fins;
            n.Line(x, 0.22f, x, H - 0.22f, n.C(n.Ink), 0.075f);
            n.Line(x, 0.24f, x, H - 0.24f, n.C(n.Mat(new Color(0.5f, 0.53f, 0.58f))), 0.05f);
            n.Line(x - 0.014f, 0.24f, x - 0.014f, H - 0.24f, n.C(0.78f, 0.8f, 0.84f, 0.7f), 0.012f);
        }
        n.Disc(0.2f, H / 2f, 0.085f, n.C(n.Ink)); n.Disc(0.2f, H / 2f, 0.07f, n.C(0.36f, 0.39f, 0.45f));   // pompa
        n.Disc(0.2f, H / 2f, 0.03f, n.C(0.75f, 0.77f, 0.8f));
    }

    // ------------------------------------------------------------------ ışın (onarım / çekici) ve sonda
    private static void RoomBeam(Pen n, bool tractor)
    {
        float W = n.W, H = n.H, my = H / 2f;
        n.FloorBase();
        var tone = tractor ? new Color(0.6f, 0.7f, 1f) : new Color(0.4f, 1f, 0.6f);
        // yayıcı: pruvaya bakan mercek yuvası, arkasında bobin sırası
        n.Box(W - 0.5f, my - 0.2f, 0.36f, 0.4f, new Color(0.36f, 0.39f, 0.45f));
        n.Disc(W - 0.26f, my, 0.13f, n.C(n.Ink)); n.Disc(W - 0.26f, my, 0.105f, n.C(tone.Darkened(0.5f))); n.Disc(W - 0.26f, my, 0.055f, n.C(tone));
        n.Lum(W - 0.26f, my, 0.26f, new Color(tone, 0.14f * n.Dim));
        for (int k = 0; k < 3; k++)
        {
            float x = W - 0.66f - k * 0.16f;
            n.Line(x, my - 0.17f, x, my + 0.17f, n.C(n.Ink), 0.1f); n.Line(x, my - 0.15f, x, my + 0.15f, n.C(0.72f, 0.5f, 0.28f), 0.07f);
            n.Line(x - 0.02f, my - 0.15f, x - 0.02f, my + 0.15f, n.C(0.9f, 0.7f, 0.45f, 0.7f), 0.014f);
        }
        n.Pipe(0.5f, my, W - 1.05f, my, 0.05f, new Color(0.45f, 0.48f, 0.53f));
        // kıç: güç dolabı + konsol
        n.Box(0.13f, 0.13f, 0.3f, 0.2f, new Color(0.3f, 0.32f, 0.37f));
        for (int k = 0; k < 3; k++) n.Disc(0.2f + k * 0.07f, 0.23f, 0.014f, n.C(k == 0 ? tone : new Color(0.75f, 0.78f, 0.82f)));
        n.Box(0.13f, H - 0.31f, 0.36f, 0.18f, new Color(0.34f, 0.37f, 0.43f));
        n.Screen(0.17f, H - 0.28f, 0.18f, 0.11f, tone);
        n.Seat(0.6f, H - 0.3f, Mathf.Pi);
        if (!tractor) { n.Rect(0.5f, 0.17f, 0.04f, 0.14f, n.C(tone, 0.6f)); n.Rect(0.45f, 0.22f, 0.14f, 0.04f, n.C(tone, 0.6f)); }
        n.Bolts();
    }

    private static void RoomProbe(Pen n)
    {
        float W = n.W, H = n.H, my = H / 2f;
        n.FloorBase();
        // fırlatma tüpü: pruvaya uzanan ray, içinde bir sonda
        n.Rect(W * 0.45f, my - 0.13f, W * 0.55f - 0.1f, 0.26f, n.C(n.Ink));
        n.Rect(W * 0.45f + 0.02f, my - 0.11f, W * 0.55f - 0.14f, 0.22f, n.C(0.12f, 0.13f, 0.16f));
        n.Line(W * 0.45f + 0.04f, my - 0.075f, W - 0.14f, my - 0.075f, n.C(0.6f, 0.63f, 0.68f), 0.014f);
        n.Line(W * 0.45f + 0.04f, my + 0.075f, W - 0.14f, my + 0.075f, n.C(0.6f, 0.63f, 0.68f), 0.014f);
        void Probe(float x, float y)
        {
            n.Disc(x, y, 0.075f, n.C(n.Ink)); n.Disc(x, y, 0.06f, n.C(0.85f, 0.86f, 0.84f));
            n.Disc(x + 0.015f, y, 0.026f, n.C(0.3f, 0.75f, 0.9f));
            n.Line(x - 0.06f, y - 0.06f, x - 0.1f, y - 0.1f, n.C(0.7f, 0.72f, 0.75f), 0.012f); n.Line(x - 0.06f, y + 0.06f, x - 0.1f, y + 0.1f, n.C(0.7f, 0.72f, 0.75f), 0.012f);
        }
        Probe(W * 0.45f + 0.2f, my);
        // raf: yedek sondalar, kıçta konsol
        n.Box(0.13f, 0.12f, W * 0.45f - 0.2f, 0.24f, new Color(0.3f, 0.32f, 0.37f));
        for (float x = 0.26f; x < W * 0.45f - 0.14f; x += 0.2f) Probe(x, 0.24f);
        n.Box(0.13f, H - 0.3f, 0.4f, 0.18f, new Color(0.34f, 0.37f, 0.43f));
        n.Screen(0.17f, H - 0.27f, 0.2f, 0.11f, new Color(0.45f, 0.9f, 1f));
        n.Bolts();
    }

    // ------------------------------------------------------------------ yeni odaların canlılığı (DrawRoomLife çağırır)
    private void NewRoomLife(Pen n, PlacedPart p, Room kind, float t, float ph, float flick)
    {
        float W = n.W, H = n.H;
        switch (kind)
        {
            case Room.Sensor:
            {
                var d = p.Def;
                bool ecm = d.HasTag("ecm") && !d.HasTag("longscan");
                var (dx, dy, dr) = DishOf(n);
                if (ecm)
                {
                    // karıştırıcı dönmez: çekirdekte sakin, sabit ışık
                    n.Lum(dx, dy, dr * 0.9f, new Color(0.85f, 0.5f, 1f, 0.16f * flick));
                    break;
                }
                // çanak yavaş döner (tarama sürüyor): kol, yansıtıcı yay, besleme ucu ve süpürme izi
                float a = ph * 0.7f;
                var c = n.P(dx, dy); var dir = Vector2.FromAngle(a);
                float R = dr * U;
                _t.DrawPolygon(new[] { c, c + dir.Rotated(-0.5f) * R * 0.95f, c + dir * R * 0.95f },
                    new[] { new Color(0.45f, 1f, 0.82f, 0.3f * flick), new Color(0.45f, 1f, 0.82f, 0f), new Color(0.45f, 1f, 0.82f, 0.22f * flick) });
                _t.DrawLine(c - dir * R * 0.3f, c + dir * R * 0.55f, n.C(n.Ink), U * 0.05f);
                _t.DrawLine(c - dir * R * 0.3f, c + dir * R * 0.55f, n.C(0.7f, 0.73f, 0.78f), U * 0.028f);
                _t.DrawArc(c + dir * R * 0.2f, R * 0.62f, a + Mathf.Pi - 0.95f, a + Mathf.Pi + 0.95f, 12, n.C(n.Ink), U * 0.07f);
                _t.DrawArc(c + dir * R * 0.2f, R * 0.62f, a + Mathf.Pi - 0.9f, a + Mathf.Pi + 0.9f, 12, n.C(0.86f, 0.88f, 0.9f), U * 0.04f);
                _t.DrawCircle(c + dir * R * 0.55f, U * 0.03f, new Color(0.6f, 1f, 0.88f, flick));
                _t.DrawCircle(c, U * 0.045f, n.C(0.3f, 0.32f, 0.37f));
                break;
            }
            case Room.Shield:
            {
                // çekirdek ışığı kalkan doluluğu kadar; çökmüş kalkanda bobinler sönük. Yeniden dolarken bobinler sırayla yanar.
                float sf = Ship!.ShieldMax > 0 ? Mathf.Clamp(Ship.Shield / Ship.ShieldMax, 0f, 1f) : 0f;
                float cx = W / 2f, cy = H / 2f, r = Mathf.Min(W, H) * 0.3f;
                if (sf <= 0.01f) { n.Disc(cx, cy, r * 0.2f, new Color(0.3f, 0.45f, 0.55f, 0.5f)); break; }
                float k = 0.5f + 0.5f * Mathf.Sin(ph * 1.8f);
                bool charging = sf < 0.995f && Ship.ShieldRegenTimer <= 0.01f;
                n.Lum(cx, cy, r * (0.9f + 0.1f * k), new Color(0.45f, 0.85f, 1f, (0.12f + 0.2f * sf) * flick));
                n.Disc(cx, cy, r * 0.3f * (0.5f + 0.5f * sf), new Color(0.6f, 0.92f, 1f, (0.55f + 0.25f * k) * flick));
                n.Disc(cx, cy, r * 0.13f, new Color(1f, 1f, 1f, 0.8f * sf * flick));
                int lit = Mathf.CeilToInt(sf * 8f);
                for (int b = 0; b < 8; b++)
                {
                    if (b >= lit) continue;
                    float a = b * Mathf.Tau / 8f + 0.39f;
                    float pa = charging ? 0.45f + 0.55f * Mathf.Max(0f, Mathf.Sin(ph * 4f - b * 0.8f)) : 0.75f;
                    n.Disc(cx + Mathf.Cos(a) * r * 0.72f, cy + Mathf.Sin(a) * r * 0.72f, r * 0.055f, new Color(0.6f, 0.95f, 1f, pa * flick));
                }
                break;
            }
            case Room.Hangar:
            {
                // pist ışıkları yalnız dron kalkış döngüsünde koşar; yoksa sönük sabit
                bool busy = Ship!.DroneTimer > 0.01f;
                int nl = Mathf.Max(4, (int)(W * 3f));
                for (int k = 0; k < nl; k++)
                {
                    float x = 0.3f + k * (W - 0.7f) / (nl - 1f);
                    float a = busy ? Mathf.Max(0.15f, 1f - ((ph * 1.4f - k / (float)nl) % 1f + 1f) % 1f * 1.6f) : 0.22f;
                    foreach (float y in new[] { 0.14f, H - 0.14f }) n.Disc(x, y, 0.02f, new Color(1f, 0.85f, 0.35f, a * flick));
                }
                break;
            }
            case Room.Radiator:
            {
                float heat = Mathf.Clamp(Ship!.Heat, 0f, 1f);
                if (heat < 0.04f) break;
                int fins = RadFins(n);
                for (int k = 0; k < fins; k++)
                {
                    float x = 0.16f + (k + 0.5f) * (W - 0.32f) / fins;
                    float a = heat * (0.55f + 0.25f * Mathf.Sin(ph * 2.2f - k * 0.5f));
                    n.Line(x, 0.25f, x, H - 0.25f, new Color(1f, 0.42f + 0.3f * heat, 0.16f, a * flick), 0.04f);
                }
                n.Lum(W / 2f, H / 2f, Mathf.Max(W, H) * 0.5f, new Color(1f, 0.45f, 0.2f, 0.22f * heat * flick));
                break;
            }
        }
    }
}
