using Godot;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;

namespace Uzay.Game;

/// <summary>
/// v0.63 gemi içi odalar: köprü, ambar, cevher ambarı, cephanelik, kaçakçı bölmesi, kondansatör, rafineri, üretici, onarım atölyesi,
/// ikmal, laboratuvar ve küçük konsollar yakın zumda simge sprite'ı yerine kodla çizilen oda olarak görünür (zemin, tezgâh, ekran,
/// boru, sandık). Palet simgesi ve uzak görünüm sprite'ta kalır. Önbellekli katman: <see cref="DrawRoomPart"/>; canlı katman
/// (yalnız işlevi olan hareket): <see cref="DrawRoomLife"/>. Doluluk gerçek durumdan gelir (yük, füze, kondansatör şarjı).
/// KURAL: yeni odaya animasyon eklemeden önce "bu hareket oyuncuya bir durum söylüyor mu" diye sor; söylemiyorsa sabit bırak.
/// </summary>
public partial class ShipView
{
    internal enum Room { None, Bridge, Cargo, Ore, Magazine, Smuggler, Capacitor, Refinery, Fabricator, RepairBay, Supply, Lab, Decoder, Market, Dig, Sensor, Shield, Hangar, Radiator, Beam, Probe }

    internal static Room RoomOf(PartDef d)
    {
        if (d.Category == PartCategory.Bridge) return Room.Bridge;
        if (d.Category == PartCategory.Cargo)
            return d.HasTag("missile_store") ? Room.Magazine : d.HasTag("smuggler") ? Room.Smuggler : d.Id.Contains("ore") ? Room.Ore : Room.Cargo;
        // v0.65: tarayıcı, kalkan, hangar, radyatör ve ışın/sonda odaları da kodla
        if (d.Category == PartCategory.Scanner) return Room.Sensor;
        if (d.Category == PartCategory.Shield) return Room.Shield;
        if (d.Category == PartCategory.Hangar) return Room.Hangar;
        if (d.Category != PartCategory.Utility) return Room.None;
        if (d.Capacity > 0) return Room.Capacitor;
        if (d.HasTag("radiator")) return Room.Radiator;
        if (d.HasTag("repair") || d.HasTag("tractor")) return Room.Beam;
        if (d.HasTag("probe")) return Room.Probe;
        if (d.HasTag("refinery")) return Room.Refinery;
        if (d.HasTag("fabricator")) return Room.Fabricator;
        if (d.HasTag("repair_bay")) return Room.RepairBay;
        if (d.HasTag("supply")) return Room.Supply;
        if (d.HasTag("lab")) return Room.Lab;
        if (d.HasTag("xeno")) return Room.Decoder;
        if (d.HasTag("market")) return Room.Market;
        if (d.HasTag("archaeology")) return Room.Dig;
        return Room.None;
    }

    /// <summary>Atölye önizlemesi: gerçek yük yokken ambar ve cephanelik dolu gösterilir (boş oda tasarımda anlamsız durur).</summary>
    internal bool Showcase { get; set; }

    private float CargoFill => Showcase || Ship is null ? 0.7f : Ship.CargoCapacity > 0 ? Mathf.Clamp(Ship.CargoUsed / Ship.CargoCapacity, 0f, 1f) : 0f;
    private float AmmoFill => Showcase || Ship is null ? 1f : Ship.MissileMax > 0 ? Mathf.Clamp((float)Ship.Missiles / Ship.MissileMax, 0f, 1f)
        : Ship.AmmoMax > 0 ? Mathf.Clamp((float)Ship.Ammo / Ship.AmmoMax, 0f, 1f) : 1f;

    /// <summary>Önbellek imzasına girer: sandık ve füze sayısı değişince odalar yeniden çizilir (16 ve 12 basamak).</summary>
    private long InteriorSig() => (long)(CargoFill * 16f) * 13 + (long)(AmmoFill * 12f);

    /// <summary>Oda çizim kalemi: parça yerel çerçevesinde (hücre birimi, sol üst 0,0; +X pruva) çizer.</summary>
    private sealed class Pen
    {
        public CanvasItem T = null!;
        public float W, H, Dim = 1f;
        public Color Floor, Trim, Ink = new(0.055f, 0.06f, 0.075f);
        public int Seed;
        public Vector2 P(float x, float y) => new((x - W * 0.5f) * U, (y - H * 0.5f) * U);
        public Color C(float r, float g, float b, float a = 1f) => new(r * Dim, g * Dim, b * Dim, a);
        public Color C(Color c, float a = 1f) => new(c.R * Dim, c.G * Dim, c.B * Dim, c.A * a);
        public float R(int k) { unchecked { uint h = (uint)(Seed * 374761393 + k * 668265263); h = (h ^ (h >> 13)) * 1274126177u; h ^= h >> 16; return (h & 0xFFFF) / 65535f; } }
        public void Rect(float x, float y, float w, float h, Color c) => T.DrawRect(new Rect2(P(x, y), new Vector2(w, h) * U), c);
        public void Line(float x0, float y0, float x1, float y1, Color c, float lw) => T.DrawLine(P(x0, y0), P(x1, y1), c, lw * U);
        public void Disc(float x, float y, float r, Color c) => T.DrawCircle(P(x, y), r * U, c);
        public void Ring(float x, float y, float r, Color c, float lw, float a0 = 0f, float a1 = Mathf.Tau) => T.DrawArc(P(x, y), r * U, a0, a1, 22, c, lw * U);
        public void Lum(float x, float y, float r, Color c) => Glow.Disc(T, P(x, y), r * U, c);
        public void Poly(Color c, params float[] xy)
        {
            var pts = new Vector2[xy.Length / 2];
            for (int i = 0; i < pts.Length; i++) pts[i] = P(xy[2 * i], xy[2 * i + 1]);
            T.DrawColoredPolygon(pts, c);
        }
        // ---- v0.65 ırk biçim dili: aynı oda, ırka göre başka eşya. 0 Kehribar (pahlı çelik), 1 Mavi (yuvarlak, açık), 2 korsan (yamalı, paslı),
        // 3 Orun (organik kabuk, düz kenar yok), 4 Kül (bazalt blok, kor damarı), 5 Sayıcılar (keskin, soğuk, kırmızı LED; koltuk yerine şarj yuvası)
        public int Race;
        public readonly System.Collections.Generic.List<Vector3> Seats = new();
        public void Ellipse(float cx, float cy, float rx, float ry, Color c)
        {
            var pts = new Vector2[14];
            for (int i = 0; i < 14; i++) { float a = i * Mathf.Tau / 14f; pts[i] = P(cx + Mathf.Cos(a) * rx, cy + Mathf.Sin(a) * ry); }
            T.DrawColoredPolygon(pts, c);
        }
        /// <summary>Eşya gövde rengi ırk malzemesine çekilir.</summary>
        public Color Mat(Color c) => Race switch
        {
            1 => c.Lerp(new Color(0.74f, 0.8f, 0.88f), 0.42f),
            2 => c.Lerp(new Color(0.42f, 0.27f, 0.2f), 0.4f),
            3 => c.Lerp(new Color(0.2f, 0.47f, 0.43f), 0.55f),
            4 => c.Lerp(new Color(0.17f, 0.15f, 0.17f), 0.6f),
            5 => c.Lerp(new Color(0.8f, 0.81f, 0.83f), 0.5f),
            _ => c,
        };
        /// <summary>Gölgeli kutu (sandık, tezgâh, dolap); biçimi ırka göre.</summary>
        public void Box(float x, float y, float w, float h, Color body)
        {
            body = Mat(body);
            float e = Mathf.Min(0.03f, h * 0.25f);
            switch (Race)
            {
                case 1:
                {
                    // Mavi Birlik: uçları yuvarlak kapsül, üstte uzun parlak şerit
                    bool wide = w >= h; float r = Mathf.Min(w, h) * 0.5f;
                    void Cap(float g, Color c)
                    {
                        if (wide) { Rect(x + r, y - g, w - 2 * r, h + 2 * g, c); Disc(x + r, y + h / 2f, r + g, c); Disc(x + w - r, y + h / 2f, r + g, c); }
                        else { Rect(x - g, y + r, w + 2 * g, h - 2 * r, c); Disc(x + w / 2f, y + r, r + g, c); Disc(x + w / 2f, y + h - r, r + g, c); }
                    }
                    Cap(0.04f, new Color(0, 0, 0, 0.24f)); Cap(0.015f, C(Ink)); Cap(0f, C(body));
                    if (wide) Line(x + r, y + h * 0.26f, x + w - r, y + h * 0.26f, C(body.Lightened(0.35f), 0.8f), Mathf.Min(0.03f, h * 0.2f));
                    else Line(x + w * 0.3f, y + r, x + w * 0.3f, y + h - r, C(body.Lightened(0.35f), 0.8f), Mathf.Min(0.03f, w * 0.2f));
                    return;
                }
                case 3:
                {
                    // Orun: kabuk. Yumuşak oval gövde, zar kenarı, tek damar
                    Ellipse(x + w / 2f, y + h / 2f, w * 0.54f + 0.03f, h * 0.54f + 0.03f, new Color(0, 0, 0, 0.26f));
                    Ellipse(x + w / 2f, y + h / 2f, w * 0.54f, h * 0.54f, C(Ink));
                    Ellipse(x + w / 2f, y + h / 2f, w * 0.52f - 0.012f, h * 0.52f - 0.012f, C(body));
                    Ellipse(x + w * 0.46f, y + h * 0.42f, w * 0.34f, h * 0.3f, C(body.Lightened(0.14f)));
                    Line(x + w * 0.2f, y + h * 0.62f, x + w * 0.8f, y + h * 0.5f, C(Trim, 0.5f), 0.014f);
                    return;
                }
            }
            Rect(x - 0.04f, y - 0.04f, w + 0.08f, h + 0.08f, new Color(0, 0, 0, 0.26f));
            Rect(x - 0.015f, y - 0.015f, w + 0.03f, h + 0.03f, C(Ink));
            Rect(x, y, w, h, C(body));
            switch (Race)
            {
                case 2:
                    // korsan: farklı tonda yama levhası, perçinler, pas akıntısı
                    Rect(x, y, w, e, C(body.Lightened(0.14f)));
                    Rect(x + w * 0.55f, y + h * 0.15f, w * 0.38f, h * 0.6f, C(body.Darkened(0.22f)));
                    Disc(x + w * 0.6f, y + h * 0.24f, 0.011f, C(0.75f, 0.7f, 0.62f)); Disc(x + w * 0.88f, y + h * 0.66f, 0.011f, C(0.75f, 0.7f, 0.62f));
                    Line(x + w * 0.2f, y + e, x + w * 0.2f, y + h * 0.7f, C(0.5f, 0.24f, 0.12f, 0.55f), 0.014f);
                    break;
                case 4:
                    // Kül: mat bazalt blok, içinden geçen kor damarı
                    Rect(x, y, w, e, C(body.Lightened(0.1f)));
                    Line(x + w * 0.12f, y + h * 0.7f, x + w * 0.45f, y + h * 0.45f, C(1f, 0.5f, 0.32f, 0.75f), 0.012f);
                    Line(x + w * 0.45f, y + h * 0.45f, x + w * 0.9f, y + h * 0.55f, C(1f, 0.5f, 0.32f, 0.55f), 0.012f);
                    break;
                case 5:
                    // Sayıcılar: pah yok, ince çerçeve çizgisi, köşede kırmızı LED
                    Rect(x, y, w, 0.012f, C(body.Lightened(0.25f)));
                    Rect(x, y + h - 0.02f, w, 0.02f, C(body.Darkened(0.35f)));
                    Disc(x + w - 0.03f, y + 0.03f, 0.011f, C(1f, 0.25f, 0.2f));
                    break;
                default:
                    Rect(x, y, w, e, C(body.Lightened(0.22f)));
                    Rect(x, y + h - e, w, e, C(body.Darkened(0.3f)));
                    break;
            }
        }
        public void Pipe(float x0, float y0, float x1, float y1, float lw, Color c)
        {
            c = Mat(c);
            Line(x0, y0, x1, y1, C(Ink), lw + 0.035f);
            Line(x0, y0, x1, y1, C(c), lw);
            Line(x0, y0, x1, y1, C(c.Lightened(0.35f), 0.6f), lw * 0.3f);
        }
        public void Screen(float x, float y, float w, float h, Color g)
        {
            switch (Race)
            {
                case 1:
                    // yuvarlak köşeli cam ekran
                    Ellipse(x + w / 2f, y + h / 2f, w * 0.56f + 0.018f, h * 0.62f + 0.018f, C(Ink));
                    Ellipse(x + w / 2f, y + h / 2f, w * 0.56f, h * 0.62f, C(g.Darkened(0.55f)));
                    Line(x + w * 0.2f, y + h * 0.4f, x + w * 0.7f, y + h * 0.4f, C(g, 0.9f), h * 0.16f);
                    Line(x + w * 0.2f, y + h * 0.68f, x + w * 0.55f, y + h * 0.68f, C(g, 0.55f), h * 0.13f);
                    return;
                case 3:
                    // ışıyan zar: ekran değil, renk değiştiren kese
                    g = g.Lerp(Trim, 0.5f);
                    Ellipse(x + w / 2f, y + h / 2f, w * 0.5f + 0.02f, h * 0.6f + 0.02f, C(Ink));
                    Ellipse(x + w / 2f, y + h / 2f, w * 0.5f, h * 0.6f, C(g.Darkened(0.45f)));
                    Ellipse(x + w * 0.45f, y + h * 0.45f, w * 0.28f, h * 0.32f, C(g, 0.85f));
                    Disc(x + w * 0.62f, y + h * 0.6f, Mathf.Min(w, h) * 0.1f, C(g.Lightened(0.4f)));
                    return;
                case 4:
                    // kor yazılı taş levha
                    g = new Color(1f, 0.52f, 0.3f);
                    Rect(x - 0.018f, y - 0.018f, w + 0.036f, h + 0.036f, C(Ink));
                    Rect(x, y, w, h, C(0.13f, 0.11f, 0.12f));
                    for (int k = 0; k < 4; k++) Line(x + w * (0.14f + 0.22f * k), y + h * (0.25f + 0.2f * (k % 2)), x + w * (0.22f + 0.22f * k), y + h * (0.6f + 0.15f * (k % 2)), C(g, 0.85f), 0.012f);
                    return;
                case 5:
                    // kırmızı nokta matris
                    Rect(x - 0.018f, y - 0.018f, w + 0.036f, h + 0.036f, C(Ink));
                    Rect(x, y, w, h, C(0.1f, 0.03f, 0.03f));
                    int nx = Mathf.Max(2, (int)(w / 0.035f)), ny = Mathf.Max(2, (int)(h / 0.035f));
                    for (int j = 0; j < ny; j++) for (int i = 0; i < nx; i++)
                        if (R(i * 17 + j * 5 + (int)(x * 100)) < 0.55f) Rect(x + (i + 0.25f) * w / nx, y + (j + 0.25f) * h / ny, w / nx * 0.5f, h / ny * 0.5f, C(1f, 0.25f, 0.2f));
                    return;
                case 2: g = g.Lerp(new Color(1f, 0.7f, 0.3f), 0.6f); break;
            }
            Rect(x - 0.018f, y - 0.018f, w + 0.036f, h + 0.036f, C(Ink));
            Rect(x, y, w, h, C(g.Darkened(0.62f)));
            Rect(x + w * 0.1f, y + h * 0.2f, w * 0.55f, h * 0.18f, C(g, 0.9f));
            Rect(x + w * 0.1f, y + h * 0.58f, w * 0.8f, h * 0.16f, C(g, 0.55f));
            if (Race == 2) Line(x + w * 0.62f, y, x + w * 0.8f, y + h, C(Ink, 0.8f), 0.01f);   // çatlak cam
        }
        /// <summary>Oturma yeri; konumu kaydedilir (canlı katman buraya tayfa oturtur). back = sırtlığın baktığı yön.</summary>
        public void Seat(float x, float y, float back)
        {
            Seats.Add(new Vector3(x, y, back));
            switch (Race)
            {
                case 3:   // yuva: iç içe iki halka
                    Disc(x, y, 0.09f, C(Ink)); Disc(x, y, 0.075f, C(0.16f, 0.36f, 0.34f)); Ring(x, y, 0.05f, C(Trim, 0.7f), 0.014f);
                    return;
                case 4:   // taş kürsü: altıgen
                {
                    var hx = new float[12];
                    for (int pass = 0; pass < 2; pass++)
                    {
                        float r = pass == 0 ? 0.09f : 0.072f;
                        for (int k = 0; k < 6; k++) { hx[2 * k] = x + Mathf.Cos(k * Mathf.Tau / 6f) * r; hx[2 * k + 1] = y + Mathf.Sin(k * Mathf.Tau / 6f) * r; }
                        Poly(pass == 0 ? C(Ink) : C(0.24f, 0.21f, 0.23f), hx);
                    }
                    return;
                }
                case 5:   // şarj yuvası: kare taban, dört temas pimi
                    Rect(x - 0.085f, y - 0.085f, 0.17f, 0.17f, C(Ink)); Rect(x - 0.07f, y - 0.07f, 0.14f, 0.14f, C(0.62f, 0.63f, 0.66f));
                    for (int k = 0; k < 4; k++) Disc(x + (k % 2 == 0 ? -0.045f : 0.045f), y + (k < 2 ? -0.045f : 0.045f), 0.012f, C(1f, 0.3f, 0.25f));
                    return;
                case 2:   // devrik sandıktan tabure
                    Rect(x - 0.08f, y - 0.08f, 0.16f, 0.16f, C(Ink)); Rect(x - 0.066f, y - 0.066f, 0.132f, 0.132f, C(0.45f, 0.32f, 0.2f));
                    Line(x - 0.06f, y - 0.06f, x + 0.06f, y + 0.06f, C(0.28f, 0.19f, 0.12f), 0.016f);
                    return;
            }
            Disc(x, y, 0.085f, C(Ink));
            Disc(x, y, 0.066f, Race == 1 ? C(0.62f, 0.7f, 0.8f) : C(0.3f, 0.33f, 0.4f));
            Ring(x, y, 0.075f, Race == 1 ? C(Trim.Lightened(0.2f)) : C(0.46f, 0.5f, 0.58f), 0.035f, back - 0.9f, back + 0.9f);
        }
        public void Tank(float x, float y, float r, Color band)
        {
            Disc(x, y, r + 0.04f, new Color(0, 0, 0, 0.26f));
            Disc(x, y, r + 0.015f, C(Ink));
            if (Race == 3)
            {
                // sıvı kesesi: yarı saydam zar, içinde çekirdek
                Disc(x, y, r, C(0.2f, 0.45f, 0.42f)); Disc(x - r * 0.15f, y - r * 0.15f, r * 0.7f, C(band.Lerp(new Color(0.3f, 0.7f, 0.6f), 0.5f), 0.8f));
                Disc(x + r * 0.2f, y + r * 0.2f, r * 0.25f, C(band.Lightened(0.3f)));
                return;
            }
            if (Race == 4)
            {
                // kor küpü: koyu taş, ağzında kor
                Disc(x, y, r, C(0.2f, 0.18f, 0.2f)); Ring(x, y, r * 0.7f, C(0.3f, 0.27f, 0.3f), r * 0.14f);
                Disc(x, y, r * 0.36f, C(0.9f, 0.4f, 0.22f)); Disc(x, y, r * 0.18f, C(1f, 0.75f, 0.5f));
                return;
            }
            Disc(x, y, r, C(Mat(new Color(0.5f, 0.53f, 0.58f))));
            Ring(x, y, r * 0.72f, C(band), r * 0.2f);
            Ring(x, y, r * 0.86f, C(0.85f, 0.88f, 0.92f, 0.55f), 0.02f, 3.5f, 4.7f);
            Disc(x, y, r * 0.3f, C(0.25f, 0.27f, 0.31f));
            Disc(x, y, r * 0.14f, C(0.62f, 0.65f, 0.7f));
        }
        /// <summary>Oda zemini: duvar, döşeme levhaları, duvar dibinde yumuşak gölge.</summary>
        public void FloorBase(float seam = 0.5f)
        {
            Rect(0, 0, W, H, C(Ink));
            const float m = 0.06f;
            Rect(m, m, W - 2 * m, H - 2 * m, C(Floor));
            var sc = new Color(0, 0, 0, 0.16f);
            for (float x = seam; x < W - 0.01f; x += seam) Line(x, m, x, H - m, sc, 0.018f);
            for (float y = seam; y < H - 0.01f; y += seam) Line(m, y, W - m, y, sc, 0.018f);
            var hi = new Color(1, 1, 1, 0.05f);
            for (float x = seam; x < W - 0.01f; x += seam) Line(x + 0.02f, m, x + 0.02f, H - m, hi, 0.012f);
            // v0.65 ırk zemini
            switch (Race)
            {
                case 2:   // korsan: yağ lekeleri, yamalı sac
                    for (int k = 0; k < (int)(W * H) + 1; k++)
                    {
                        float lx = 0.25f + R(70 + k) * (W - 0.5f), ly = 0.25f + R(80 + k) * (H - 0.5f);
                        Lum(lx, ly, 0.16f + 0.1f * R(90 + k), new Color(0, 0, 0, 0.3f));
                        if (k % 2 == 0) Rect(lx - 0.1f, ly - 0.06f, 0.2f, 0.12f, C(Floor.Lightened(0.06f), 0.6f));
                    }
                    break;
                case 3:   // Orun: damarlı zar zemin
                    for (int k = 0; k < (int)(W + H); k++)
                    {
                        float y0 = m + R(40 + k) * (H - 2 * m), y1 = m + R(50 + k) * (H - 2 * m);
                        Line(m, y0, W * 0.5f, (y0 + y1) / 2f + 0.1f, C(Trim, 0.16f), 0.016f); Line(W * 0.5f, (y0 + y1) / 2f + 0.1f, W - m, y1, C(Trim, 0.16f), 0.016f);
                    }
                    break;
                case 4:   // Kül: zeminde ince kor çatlağı
                    for (int k = 0; k < Mathf.Max(1, (int)(W * H / 2f)); k++)
                    {
                        float cx = 0.2f + R(60 + k) * (W - 0.4f), cy = 0.2f + R(65 + k) * (H - 0.4f);
                        Line(cx - 0.12f, cy - 0.04f, cx, cy + 0.03f, C(1f, 0.45f, 0.3f, 0.4f), 0.012f); Line(cx, cy + 0.03f, cx + 0.1f, cy - 0.06f, C(1f, 0.45f, 0.3f, 0.3f), 0.012f);
                    }
                    break;
                case 5:   // Sayıcılar: köşelerde kırmızı konum işareti
                    foreach (var (qx, qy) in new[] { (m + 0.04f, m + 0.04f), (W - m - 0.04f, m + 0.04f), (m + 0.04f, H - m - 0.04f), (W - m - 0.04f, H - m - 0.04f) })
                    { Line(qx - 0.03f, qy, qx + 0.03f, qy, C(1f, 0.25f, 0.2f, 0.7f), 0.01f); Line(qx, qy - 0.03f, qx, qy + 0.03f, C(1f, 0.25f, 0.2f, 0.7f), 0.01f); }
                    break;
            }
            // tavan lambasının ışık havuzu (sabit): oda ortası aydınlık, köşeler loş
            var lamp = Race switch { 1 => new Color(0.75f, 0.9f, 1f), 3 => new Color(0.5f, 1f, 0.85f), 4 => new Color(1f, 0.6f, 0.45f), 5 => new Color(1f, 0.82f, 0.8f), 2 => new Color(1f, 0.75f, 0.5f), _ => new Color(1f, 0.9f, 0.72f) };
            Lum(W / 2f, H / 2f, Mathf.Max(W, H) * 0.62f, new Color(lamp, 0.085f * Dim));
            const float s = 0.17f;
            var a = new Color(0, 0, 0, 0.36f); var z = new Color(0, 0, 0, 0f);
            void Q(float x0, float y0, float x1, float y1, float x2, float y2, float x3, float y3) =>
                T.DrawPolygon(new[] { P(x0, y0), P(x1, y1), P(x2, y2), P(x3, y3) }, new[] { a, a, z, z });
            Q(m, m, W - m, m, W - m - s, m + s, m + s, m + s);
            Q(W - m, H - m, m, H - m, m + s, H - m - s, W - m - s, H - m - s);
            Q(m, H - m, m, m, m + s, m + s, m + s, H - m - s);
            Q(W - m, m, W - m, H - m, W - m - s, H - m - s, W - m - s, m + s);
        }
        public void Bolts()
        {
            var c = C(0.6f, 0.63f, 0.68f, 0.7f);
            Disc(0.13f, 0.13f, 0.018f, c); Disc(W - 0.13f, 0.13f, 0.018f, c); Disc(0.13f, H - 0.13f, 0.018f, c); Disc(W - 0.13f, H - 0.13f, 0.018f, c);
        }
    }

    private readonly Pen _pen = new();
    /// <summary>Sahne ışığı (yıldız + HDR) kodla çizilen düz renkleri belirgin açıyor; oda paleti bu çarpanla koyulaştırılır ki sprite'larla aynı tonda dursun.</summary>
    private const float Lit = 0.86f;   // v0.65: oda katmanı ışıksız; ton sahne ışığına ve HDR'ye bağlı değil

    private Pen PenFor(CanvasItem target, ShipDesign design, PlacedPart p, float dim)
    {
        var pen = _pen;
        pen.T = target; pen.W = p.Def.Width; pen.H = p.Def.Height; pen.Dim = dim * Lit;
        pen.Seed = (int)(p.CX * 7919f) + (int)(p.CY * 104729f) + p.Def.Width * 31;
        var tp = TilePalette(design.Blueprint.Look ?? Ship?.Style ?? "");
        pen.Trim = tp.Trim;
        string look = design.Blueprint.Look ?? Ship?.Style ?? "";
        pen.Race = look switch { "mavi" or "yolcu" => 1, "korsan" => 2, "orun" => 3, "kul" or "kor" => 4, "orgu" => 5, _ => 0 };
        pen.Floor = pen.Race switch
        {
            1 => new Color(0.3f, 0.34f, 0.4f), 2 => new Color(0.19f, 0.17f, 0.16f), 3 => new Color(0.12f, 0.24f, 0.24f),
            4 => new Color(0.15f, 0.14f, 0.16f), 5 => new Color(0.36f, 0.37f, 0.39f), _ => new Color(0.2f, 0.22f, 0.26f).Lerp(tp.Deck, 0.2f),
        };
        pen.Seats.Clear();
        return pen;
    }

    /// <summary>Tek boya göre yazılmış odaların yazıldığı boy (kare); veri başka boy verirse çizim o boya ölçeklenir, taşmaz.</summary>
    private static (float W, float H)? Authored(Room k) => k switch
    {
        Room.Refinery or Room.Fabricator or Room.RepairBay => (2f, 2f),
        Room.Decoder or Room.Market => (1f, 1f),
        Room.Dig => (2f, 1f),
        _ => null,
    };

    private readonly System.Collections.Generic.Dictionary<PlacedPart, Vector3[]> _seats = new();

    internal static bool InRoomLayer(PartDef d) => RoomOf(d) != Room.None || Uzay.Sim.World.Logistics.IsCorridor(d) || Uzay.Sim.World.Logistics.IsQuarters(d);

    /// <summary>Oda çizimi için dönüşüm: parça merkezi + dönüş; tek boylu oda başka boyda ise ölçek. Kalemin W,H'si yazım boyuna çekilir.</summary>
    private static void RoomXf(CanvasItem t, Pen pen, Room kind, ShipDesign design, PlacedPart p)
    {
        var sc = Vector2.One;
        if (Authored(kind) is { } a && (!Mathf.IsEqualApprox(a.W, pen.W) || !Mathf.IsEqualApprox(a.H, pen.H))) { sc = new Vector2(pen.W / a.W, pen.H / a.H); pen.W = a.W; pen.H = a.H; }
        t.DrawSetTransform(PartRect(design, p).GetCenter(), Mathf.DegToRad(p.Rot), sc);
    }

    /// <summary>Oda katmanı (ışıksız, önbellekli): oda parçasını kodla çizer. Oda olmayan parçada false döner.</summary>
    internal bool DrawRoomPart(CanvasItem target, ShipDesign design, PlacedPart p, float hpRatio)
    {
        var kind = RoomOf(p.Def);
        if (kind == Room.None || _lod) return false;
        var pen = PenFor(target, design, p, hpRatio <= 0f ? 0.36f : hpRatio < 0.5f ? 0.74f : 1f);
        RoomXf(target, pen, kind, design, p);
        switch (kind)
        {
            case Room.Bridge: RoomBridge(pen, p.Def.Id.Contains("admiral")); break;
            case Room.Cargo: RoomCargo(pen, CargoFill, p.Def.Tier); break;
            case Room.Ore: RoomOre(pen, CargoFill); break;
            case Room.Magazine: RoomMagazine(pen, AmmoFill); break;
            case Room.Smuggler: RoomSmuggler(pen); break;
            case Room.Capacitor: RoomCapacitor(pen); break;
            case Room.Refinery: RoomRefinery(pen); break;
            case Room.Fabricator: RoomFabricator(pen); break;
            case Room.RepairBay: RoomRepair(pen); break;
            case Room.Supply: RoomSupply(pen); break;
            case Room.Lab: RoomLab(pen); break;
            case Room.Decoder: RoomDecoder(pen); break;
            case Room.Market: RoomMarket(pen); break;
            case Room.Dig: RoomDig(pen); break;
            case Room.Sensor: RoomSensor(pen, p.Def); break;
            case Room.Shield: RoomShield(pen); break;
            case Room.Hangar: RoomHangar(pen); break;
            case Room.Radiator: RoomRadiator(pen); break;
            case Room.Beam: RoomBeam(pen, p.Def.HasTag("tractor")); break;
            case Room.Probe: RoomProbe(pen); break;
        }
        _seats[p] = pen.Seats.ToArray();
        if (hpRatio < 0.5f)
        {
            // hasar: is lekeleri ve çatlak (yok olduysa daha çok)
            int n = hpRatio <= 0f ? 5 : 2;
            for (int k = 0; k < n; k++)
            {
                float x = 0.2f + pen.R(900 + k) * (pen.W - 0.4f), y = 0.2f + pen.R(910 + k) * (pen.H - 0.4f);
                pen.Lum(x, y, 0.3f + 0.2f * pen.R(920 + k), new Color(0, 0, 0, 0.55f));
                pen.Line(x - 0.14f, y - 0.05f, x + 0.02f, y + 0.03f, new Color(0, 0, 0, 0.7f), 0.02f);
                pen.Line(x + 0.02f, y + 0.03f, x + 0.12f, y - 0.08f, new Color(0, 0, 0, 0.7f), 0.02f);
            }
        }
        target.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
        return true;
    }

    // ------------------------------------------------------------------ köprü
    private static void RoomBridge(Pen n, bool admiral)
    {
        float W = n.W, H = n.H, my = H / 2f;
        n.Floor = n.Floor.Lerp(new Color(0.16f, 0.2f, 0.3f), 0.5f);
        n.FloorBase(0.25f);
        // pruva camı: öne doğru daralan cam şerit, kayıtlar ve yansıma
        n.Poly(n.C(n.Ink), W - 0.4f, 0.08f, W - 0.17f, 0.08f, W - 0.05f, 0.3f, W - 0.05f, H - 0.3f, W - 0.17f, H - 0.08f, W - 0.4f, H - 0.08f);
        n.Poly(n.C(0.3f, 0.56f, 0.78f), W - 0.36f, 0.12f, W - 0.19f, 0.12f, W - 0.09f, 0.32f, W - 0.09f, H - 0.32f, W - 0.19f, H - 0.12f, W - 0.36f, H - 0.12f);
        n.Poly(n.C(0.55f, 0.82f, 0.98f), W - 0.36f, 0.12f, W - 0.27f, 0.12f, W - 0.2f, my, W - 0.27f, H - 0.12f, W - 0.36f, H - 0.12f);
        n.Line(W - 0.36f, my - 0.14f, W - 0.09f, my - 0.14f, n.C(n.Ink), 0.022f);
        n.Line(W - 0.36f, my + 0.14f, W - 0.09f, my + 0.14f, n.C(n.Ink), 0.022f);
        n.Line(W - 0.33f, 0.17f, W - 0.25f, 0.32f, new Color(1, 1, 1, 0.5f * n.Dim), 0.022f);
        // ana konsol: camın önünde üç ekranlı kavisli masa
        n.Box(W - 0.62f, 0.2f, 0.17f, H - 0.4f, new Color(0.34f, 0.37f, 0.43f));
        n.Screen(W - 0.59f, 0.24f, 0.11f, 0.14f, new Color(0.4f, 0.9f, 1f));
        n.Screen(W - 0.59f, my - 0.08f, 0.11f, 0.16f, n.Trim.Lightened(0.15f));
        n.Screen(W - 0.59f, H - 0.38f, 0.11f, 0.14f, new Color(0.5f, 1f, 0.6f));
        // kaptan koltuğu: zeminde halka, kolçaklı koltuk
        float cx = W - 0.95f;
        n.Ring(cx, my, 0.2f, n.C(n.Trim, 0.5f), 0.02f);
        n.Rect(cx - 0.1f, my - 0.15f, 0.16f, 0.04f, n.C(0.24f, 0.26f, 0.31f));
        n.Rect(cx - 0.1f, my + 0.11f, 0.16f, 0.04f, n.C(0.24f, 0.26f, 0.31f));
        n.Seat(cx, my, Mathf.Pi);
        // yan istasyonlar: duvar konsolu + tabure
        for (int s = 0; s < 2; s++)
        {
            float y0 = s == 0 ? 0.1f : H - 0.24f, ys = s == 0 ? 0.37f : H - 0.37f;
            float x0 = admiral ? 0.62f : 0.3f;
            n.Box(x0, y0, 0.46f, 0.14f, new Color(0.34f, 0.37f, 0.43f));
            n.Screen(x0 + 0.04f, y0 + 0.03f, 0.16f, 0.08f, s == 0 ? new Color(0.45f, 0.85f, 1f) : new Color(1f, 0.8f, 0.4f));
            for (int k = 0; k < 4; k++) n.Disc(x0 + 0.27f + k * 0.045f, y0 + 0.07f, 0.012f, n.C(k == 1 ? new Color(1f, 0.45f, 0.35f) : new Color(0.7f, 0.75f, 0.8f)));
            n.Seat(x0 + 0.23f, ys, s == 0 ? Mathf.Pi / 2f : -Mathf.Pi / 2f);
        }
        if (admiral)
        {
            // amiral köprüsü: harita masası (ışığı canlı katmanda) ve duvar boyunca şerit
            n.Disc(0.34f, my, 0.21f, n.C(n.Ink));
            n.Disc(0.34f, my, 0.185f, n.C(0.12f, 0.17f, 0.24f));
            n.Ring(0.34f, my, 0.185f, n.C(n.Trim), 0.022f);
            n.Ring(0.34f, my, 0.11f, n.C(0.45f, 0.8f, 1f, 0.5f), 0.012f);
            n.Line(0.12f, 0.1f, W - 0.45f, 0.1f, n.C(n.Trim, 0.8f), 0.02f);
            n.Line(0.12f, H - 0.1f, W - 0.45f, H - 0.1f, n.C(n.Trim, 0.8f), 0.02f);
        }
        else
        {
            // arka duvar: sigorta dolabı ve zemin ızgarası
            n.Box(0.1f, my - 0.16f, 0.1f, 0.32f, new Color(0.3f, 0.32f, 0.37f));
            for (int k = 0; k < 3; k++) n.Disc(0.15f, my - 0.1f + k * 0.1f, 0.014f, n.C(k == 0 ? new Color(0.5f, 1f, 0.6f) : new Color(0.75f, 0.78f, 0.82f)));
            for (int k = 0; k < 4; k++) n.Line(0.34f + k * 0.045f, my - 0.1f, 0.34f + k * 0.045f, my + 0.1f, new Color(0, 0, 0, 0.35f), 0.018f);
        }
    }

    // ------------------------------------------------------------------ ambar
    private static void Crate(Pen n, float x, float y, float w, float h, int kind, int k)
    {
        switch (kind)
        {
            case 0: // ahşap sandık: çapraz destek, köşe demiri
            {
                var c = new Color(0.56f, 0.39f, 0.22f).Lerp(new Color(0.46f, 0.33f, 0.2f), n.R(k + 3));
                n.Box(x, y, w, h, c);
                n.Rect(x + 0.03f, y + 0.03f, w - 0.06f, h - 0.06f, n.C(c.Lightened(0.08f)));
                var d = n.C(c.Darkened(0.35f));
                n.Line(x + 0.035f, y + 0.035f, x + w - 0.035f, y + h - 0.035f, d, 0.022f);
                n.Line(x + w - 0.035f, y + 0.035f, x + 0.035f, y + h - 0.035f, d, 0.022f);
                break;
            }
            case 1: // çelik konteyner: nervür ve etiket
            {
                var c = new Color(0.34f, 0.43f, 0.52f);
                n.Box(x, y, w, h, c);
                for (float rx = x + 0.07f; rx < x + w - 0.04f; rx += 0.07f) n.Line(rx, y + 0.03f, rx, y + h - 0.03f, n.C(c.Darkened(0.3f)), 0.014f);
                n.Rect(x + w * 0.5f - 0.06f, y + h * 0.5f - 0.035f, 0.12f, 0.07f, n.C(0.86f, 0.87f, 0.84f));
                n.Line(x + w * 0.5f - 0.04f, y + h * 0.5f, x + w * 0.5f + 0.04f, y + h * 0.5f, n.C(0.2f, 0.22f, 0.25f), 0.012f);
                break;
            }
            case 2: // ırk renginde konteyner: kuşak ve kilit
            {
                var c = n.Trim.Darkened(0.28f);
                n.Box(x, y, w, h, c);
                n.Rect(x, y + h * 0.5f - 0.03f, w, 0.06f, n.C(c.Darkened(0.4f)));
                n.Disc(x + w * 0.5f, y + h * 0.5f, 0.03f, n.C(0.8f, 0.8f, 0.76f));
                break;
            }
            default: // varil çifti
            {
                var c = n.R(k + 5) < 0.5f ? new Color(0.36f, 0.46f, 0.36f) : new Color(0.5f, 0.42f, 0.3f);
                float r = Mathf.Min(w, h) * 0.24f;
                for (int b = 0; b < 2; b++)
                {
                    float bx = x + w * (0.27f + 0.46f * b), by = y + h * (b == 0 ? 0.35f : 0.65f);
                    n.Disc(bx, by, r + 0.03f, new Color(0, 0, 0, 0.26f));
                    n.Disc(bx, by, r + 0.012f, n.C(n.Ink));
                    n.Disc(bx, by, r, n.C(c));
                    n.Ring(bx, by, r * 0.7f, n.C(c.Lightened(0.25f)), 0.014f);
                    n.Disc(bx + r * 0.35f, by - r * 0.3f, 0.016f, n.C(0.15f, 0.16f, 0.18f));
                }
                break;
            }
        }
    }

    private static void RoomCargo(Pen n, float fill, int tier)
    {
        float W = n.W, H = n.H;
        n.FloorBase();
        int cols = Mathf.RoundToInt(W * 2), rows = Mathf.RoundToInt(H * 2), total = cols * rows;
        int filled = Mathf.RoundToInt(fill * total);
        // yuva sırası: kıçtan pruvaya dolar, içinde küçük karışıklık
        for (int ry = 0; ry < rows; ry++)
            for (int cx = 0; cx < cols; cx++)
            {
                int k = ry * cols + cx;
                float x = cx * 0.5f + 0.08f, y = ry * 0.5f + 0.08f, s = 0.34f;
                if (cx == 0) x += 0.03f; if (cx == cols - 1) x -= 0.03f; if (ry == 0) y += 0.03f; if (ry == rows - 1) y -= 0.03f;
                float order = (cx + n.R(k) * 1.6f) / (cols + 1.6f);
                bool on = order * total < filled;
                if (!on)
                {
                    // boş yuva: boyalı köşe işaretleri ve bağlama halkası
                    var m = n.C(n.Trim, 0.4f);
                    n.Line(x, y, x + 0.09f, y, m, 0.018f); n.Line(x, y, x, y + 0.09f, m, 0.018f);
                    n.Line(x + s, y + s, x + s - 0.09f, y + s, m, 0.018f); n.Line(x + s, y + s, x + s, y + s - 0.09f, m, 0.018f);
                    n.Ring(x + s / 2f, y + s / 2f, 0.025f, n.C(0.5f, 0.53f, 0.58f, 0.6f), 0.01f);
                    continue;
                }
                float jx = (n.R(k + 40) - 0.5f) * 0.03f, jy = (n.R(k + 60) - 0.5f) * 0.03f;
                float q = n.R(k + 20);
                int kind = tier >= 3 ? (q < 0.45f ? 1 : q < 0.75f ? 2 : q < 0.9f ? 0 : 3) : (q < 0.42f ? 0 : q < 0.67f ? 1 : q < 0.85f ? 2 : 3);
                Crate(n, x + jx, y + jy, s, s, kind, k);
            }
        if (W >= 3f)
        {
            // büyük ambar: tavan vinci (iki ray, köprü kiriş, araba)
            var rail = n.C(0.62f, 0.65f, 0.7f);
            n.Line(0.1f, 0.16f, W - 0.1f, 0.16f, n.C(n.Ink), 0.055f); n.Line(0.1f, 0.16f, W - 0.1f, 0.16f, rail, 0.025f);
            n.Line(0.1f, H - 0.16f, W - 0.1f, H - 0.16f, n.C(n.Ink), 0.055f); n.Line(0.1f, H - 0.16f, W - 0.1f, H - 0.16f, rail, 0.025f);
            float bx = W * 0.62f;
            n.Rect(bx - 0.06f, 0.1f, 0.12f, H - 0.2f, new Color(0, 0, 0, 0.3f));
            n.Rect(bx - 0.045f, 0.11f, 0.09f, H - 0.22f, n.C(n.Trim.Darkened(0.15f)));
            for (float y = 0.2f; y < H - 0.2f; y += 0.18f) n.Line(bx - 0.045f, y, bx + 0.045f, y + 0.09f, n.C(n.Ink, 0.7f), 0.02f);
            n.Box(bx - 0.1f, H * 0.4f, 0.2f, 0.2f, new Color(0.3f, 0.32f, 0.36f));
            n.Disc(bx, H * 0.4f + 0.1f, 0.04f, n.C(0.75f, 0.77f, 0.8f));
        }
        n.Bolts();
    }

    private static void RoomOre(Pen n, float fill)
    {
        float W = n.W, H = n.H;
        n.FloorBase();
        // hazne: çukur zemin, çapraz ızgara
        n.Rect(0.14f, 0.14f, W - 0.28f, H - 0.52f, n.C(n.Ink));
        n.Rect(0.17f, 0.17f, W - 0.34f, H - 0.58f, n.C(0.13f, 0.13f, 0.14f));
        for (float x = 0.3f; x < W - 0.2f; x += 0.22f) n.Line(x, 0.17f, x, H - 0.41f, new Color(1, 1, 1, 0.045f), 0.014f);
        int count = Mathf.RoundToInt(fill * W * H * 13f);
        var pts = new Vector2[6];
        for (int k = 0; k < count; k++)
        {
            float x = 0.27f + n.R(k * 3) * (W - 0.54f), y = 0.27f + n.R(k * 3 + 1) * (H - 0.78f), r = 0.05f + 0.07f * n.R(k * 3 + 2);
            float tone = n.R(k + 500);
            var c = tone < 0.14f ? n.Trim.Lerp(new Color(0.8f, 0.75f, 0.6f), 0.4f) : tone < 0.24f ? new Color(0.45f, 0.75f, 0.8f)
                : new Color(0.42f, 0.36f, 0.31f).Lerp(new Color(0.3f, 0.3f, 0.33f), n.R(k + 700));
            for (int pass = 0; pass < 2; pass++)
            {
                float rr = pass == 0 ? r + 0.018f : r;
                for (int v = 0; v < 6; v++)
                {
                    float a = v * Mathf.Tau / 6f + n.R(k) * 3f, rv = rr * (0.72f + 0.28f * n.R(k * 7 + v));
                    pts[v] = n.P(x + Mathf.Cos(a) * rv, y + Mathf.Sin(a) * rv);
                }
                n.T.DrawColoredPolygon(pts, pass == 0 ? n.C(n.Ink) : n.C(c));
            }
            n.Line(x - r * 0.4f, y - r * 0.35f, x + r * 0.15f, y - r * 0.45f, n.C(c.Lightened(0.3f), 0.8f), 0.014f);
        }
        // taşıma bandı: makaralar ve pruva ucunda boşaltma ağzı
        n.Rect(0.14f, H - 0.31f, W - 0.28f, 0.19f, n.C(n.Ink));
        n.Rect(0.16f, H - 0.29f, W - 0.32f, 0.15f, n.C(0.2f, 0.2f, 0.22f));
        for (float x = 0.22f; x < W - 0.2f; x += 0.11f) n.Line(x, H - 0.28f, x, H - 0.15f, n.C(0.36f, 0.37f, 0.4f), 0.018f);
        n.Box(W - 0.4f, H - 0.34f, 0.24f, 0.25f, n.Trim.Darkened(0.2f));
        n.Rect(W - 0.34f, H - 0.28f, 0.12f, 0.13f, n.C(n.Ink));
        n.Bolts();
    }

    private static void RoomMagazine(Pen n, float fill)
    {
        float W = n.W, H = n.H;
        n.Floor = n.Floor.Darkened(0.12f);
        n.FloorBase();
        // tehlike şeridi: iç kenar boyunca sarı-siyah kesik çizgi
        for (float x = 0.12f; x < W - 0.16f; x += 0.14f)
        {
            n.Line(x, 0.1f, x + 0.07f, 0.1f, n.C(0.95f, 0.78f, 0.2f, 0.75f), 0.024f);
            n.Line(x, H - 0.1f, x + 0.07f, H - 0.1f, n.C(0.95f, 0.78f, 0.2f, 0.75f), 0.024f);
        }
        int cols = Mathf.RoundToInt(W * 2), rows = Mathf.RoundToInt((H - 0.3f) / 0.2f), total = cols * rows;
        int have = Mathf.RoundToInt(fill * total);
        float y0 = 0.15f + (H - 0.3f - rows * 0.2f) / 2f + 0.1f;
        // raf dikmeleri
        for (int c = 0; c <= cols; c++)
        {
            float x = Mathf.Clamp(c * 0.5f, 0.14f, W - 0.14f);
            n.Line(x, 0.17f, x, H - 0.17f, n.C(n.Ink), 0.05f); n.Line(x, 0.17f, x, H - 0.17f, n.C(0.42f, 0.45f, 0.5f), 0.022f);
        }
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
            {
                int k = r * cols + c;
                float x = c * 0.5f + 0.09f, y = y0 + r * 0.2f, len = 0.32f;
                if (c == 0) x += 0.07f; if (c == cols - 1) x -= 0.07f;
                // beşik
                n.Rect(x + 0.02f, y - 0.065f, 0.035f, 0.13f, n.C(0.16f, 0.17f, 0.2f));
                n.Rect(x + len - 0.085f, y - 0.065f, 0.035f, 0.13f, n.C(0.16f, 0.17f, 0.2f));
                if ((k * 7 + 3) % total >= have) continue;
                n.Rect(x - 0.012f, y - 0.052f, len - 0.06f, 0.104f, n.C(n.Ink));
                n.Rect(x, y - 0.04f, len - 0.085f, 0.08f, n.C(0.74f, 0.76f, 0.78f));
                n.Rect(x, y - 0.04f, len - 0.085f, 0.022f, n.C(0.92f, 0.93f, 0.94f));
                n.Rect(x + 0.07f, y - 0.04f, 0.03f, 0.08f, n.C(n.Trim));
                n.Poly(n.C(n.Ink), x + len - 0.09f, y - 0.052f, x + len + 0.012f, y, x + len - 0.09f, y + 0.052f);
                n.Poly(n.C(0.82f, 0.22f, 0.18f), x + len - 0.085f, y - 0.04f, x + len - 0.005f, y, x + len - 0.085f, y + 0.04f);
                n.Rect(x - 0.012f, y - 0.065f, 0.035f, 0.13f, n.C(0.22f, 0.23f, 0.27f));
            }
    }

    private static void RoomSmuggler(Pen n)
    {
        float W = n.W, H = n.H;
        n.Floor = n.Floor.Darkened(0.2f);
        n.FloorBase(0.333f);
        // sahte zemin: bir levha kaydırılmış, altında gizli bölme
        n.Rect(W * 0.42f, 0.2f, 0.56f, H - 0.4f, n.C(n.Ink));
        n.Rect(W * 0.42f + 0.025f, 0.225f, 0.51f, H - 0.45f, n.C(0.05f, 0.05f, 0.06f));
        Crate(n, W * 0.42f + 0.06f, 0.27f, 0.2f, 0.2f, 0, 1);
        Crate(n, W * 0.42f + 0.29f, 0.3f, 0.2f, 0.2f, 2, 2);
        Crate(n, W * 0.42f + 0.12f, H - 0.5f, 0.2f, 0.2f, 3, 3);
        n.Box(W * 0.42f - 0.42f, 0.16f, 0.5f, H - 0.48f, n.Floor.Lightened(0.06f));
        n.Line(W * 0.42f - 0.36f, 0.24f, W * 0.42f + 0.02f, 0.24f, new Color(0, 0, 0, 0.3f), 0.014f);
        n.Disc(W * 0.42f - 0.34f, H - 0.4f, 0.022f, n.C(0.6f, 0.62f, 0.66f));
        // loş lamba ve terazi
        n.Box(W - 0.38f, H - 0.36f, 0.24f, 0.2f, new Color(0.3f, 0.28f, 0.26f));
        n.Disc(W - 0.26f, H - 0.26f, 0.05f, n.C(0.7f, 0.66f, 0.5f));
        n.Lum(0.3f, H - 0.24f, 0.3f, new Color(1f, 0.7f, 0.4f, 0.12f * n.Dim));
        n.Disc(0.3f, H - 0.24f, 0.03f, n.C(1f, 0.82f, 0.55f));
    }

    // ------------------------------------------------------------------ kondansatör
    private static (int Rows, int Cols) CapGrid(Pen n) => (Mathf.RoundToInt(n.H * 2), Mathf.RoundToInt(n.W));
    private static (float X0, float X1, float Y) CapCell(int r, int c) => (c + 0.27f, c + 0.93f, r * 0.5f + 0.25f);

    private static void RoomCapacitor(Pen n)
    {
        float W = n.W, H = n.H;
        n.Floor = n.Floor.Darkened(0.15f);
        n.FloorBase();
        var copper = new Color(0.78f, 0.5f, 0.24f);
        // ana bara: kıç duvarında dikey bakır çubuk, izolatör ayaklar
        n.Rect(0.085f, 0.12f, 0.09f, H - 0.24f, n.C(n.Ink));
        n.Rect(0.1f, 0.135f, 0.06f, H - 0.27f, n.C(copper));
        n.Rect(0.1f, 0.135f, 0.02f, H - 0.27f, n.C(copper.Lightened(0.3f)));
        var (rows, cols) = CapGrid(n);
        for (int r = 0; r < rows; r++)
            for (int c = 0; c < cols; c++)
            {
                var (x0, x1, y) = CapCell(r, c);
                n.Pipe(c == 0 ? 0.16f : c - 0.07f, y, x0, y, 0.035f, copper);
                n.Disc(c == 0 ? 0.13f : c - 0.07f, y, 0.03f, n.C(0.85f, 0.86f, 0.82f));
                // hücre: yatay silindir, uç kapakları, ortada şarj penceresi
                float hh = 0.15f;
                n.Rect(x0 - 0.03f, y - hh - 0.03f, x1 - x0 + 0.06f, 2 * hh + 0.06f, new Color(0, 0, 0, 0.26f));
                n.Rect(x0 - 0.012f, y - hh - 0.012f, x1 - x0 + 0.024f, 2 * hh + 0.024f, n.C(n.Ink));
                n.Rect(x0, y - hh, x1 - x0, 2 * hh, n.C(0.23f, 0.27f, 0.33f));
                n.Rect(x0, y - hh, x1 - x0, 0.045f, n.C(0.42f, 0.47f, 0.54f));
                n.Rect(x0, y + hh - 0.05f, x1 - x0, 0.05f, n.C(0.14f, 0.16f, 0.2f));
                n.Rect(x0, y - hh, 0.07f, 2 * hh, n.C(0.6f, 0.63f, 0.68f));
                n.Rect(x1 - 0.07f, y - hh, 0.07f, 2 * hh, n.C(0.6f, 0.63f, 0.68f));
                n.Rect(x0 + 0.02f, y - hh, 0.012f, 2 * hh, n.C(n.Ink, 0.6f));
                n.Rect(x1 - 0.032f, y - hh, 0.012f, 2 * hh, n.C(n.Ink, 0.6f));
                n.Rect(x0 + 0.13f, y - 0.055f, x1 - x0 - 0.26f, 0.11f, n.C(n.Ink));
                n.Rect(x0 + 0.145f, y - 0.04f, x1 - x0 - 0.29f, 0.08f, n.C(0.07f, 0.12f, 0.16f));
            }
    }

    // ------------------------------------------------------------------ rafineri
    private static void RoomRefinery(Pen n)
    {
        float W = n.W, H = n.H;
        n.FloorBase();
        var hot = new Color(0.8f, 0.42f, 0.2f);
        // borular (önce, makinelerin altında kalsın)
        n.Pipe(0.7f, 0.44f, 1.02f, 0.44f, 0.07f, new Color(0.5f, 0.52f, 0.56f));
        n.Pipe(1.42f, 1.0f, 1.42f, 1.5f, 0.06f, hot);
        n.Pipe(0.42f, 1.02f, 0.42f, 1.26f, 0.05f, new Color(0.4f, 0.6f, 0.7f));
        n.Pipe(0.66f, 1.5f, 0.78f, 1.5f, 0.05f, new Color(0.4f, 0.6f, 0.7f));
        n.Pipe(0.42f, 1.02f, 1.1f, 1.02f, 0.05f, new Color(0.4f, 0.6f, 0.7f));
        // besleme hunisi: içe eğimli dört yüz, dipte cevher
        n.Box(0.13f, 0.13f, 0.6f, 0.6f, new Color(0.36f, 0.38f, 0.42f));
        n.Rect(0.2f, 0.2f, 0.46f, 0.46f, n.C(0.2f, 0.21f, 0.24f));
        n.Rect(0.3f, 0.3f, 0.26f, 0.26f, n.C(0.1f, 0.1f, 0.11f));
        n.Line(0.2f, 0.2f, 0.3f, 0.3f, n.C(n.Ink), 0.016f); n.Line(0.66f, 0.2f, 0.56f, 0.3f, n.C(n.Ink), 0.016f);
        n.Line(0.2f, 0.66f, 0.3f, 0.56f, n.C(n.Ink), 0.016f); n.Line(0.66f, 0.66f, 0.56f, 0.56f, n.C(n.Ink), 0.016f);
        for (int k = 0; k < 5; k++) n.Disc(0.35f + n.R(k) * 0.16f, 0.35f + n.R(k + 9) * 0.16f, 0.035f, n.C(0.4f, 0.34f, 0.3f));
        // pota: çelik gömlek, ateş tuğlası halka, sönük çekirdek (erimiş ışık canlı katmanda)
        const float fx = 1.42f, fy = 0.6f;
        n.Disc(fx, fy, 0.47f, new Color(0, 0, 0, 0.28f));
        n.Disc(fx, fy, 0.44f, n.C(n.Ink));
        n.Disc(fx, fy, 0.42f, n.C(0.42f, 0.44f, 0.49f));
        n.Ring(fx, fy, 0.39f, n.C(0.62f, 0.65f, 0.7f, 0.7f), 0.02f, 3.4f, 4.9f);
        n.Disc(fx, fy, 0.31f, n.C(0.2f, 0.16f, 0.14f));
        for (int k = 0; k < 10; k++) { float a = k * Mathf.Tau / 10f; n.Line(fx + Mathf.Cos(a) * 0.23f, fy + Mathf.Sin(a) * 0.23f, fx + Mathf.Cos(a) * 0.31f, fy + Mathf.Sin(a) * 0.31f, n.C(n.Ink, 0.8f), 0.014f); }
        n.Disc(fx, fy, 0.22f, n.C(0.32f, 0.15f, 0.08f));
        for (int k = 0; k < 4; k++) { float a = k * Mathf.Tau / 4f + 0.78f; n.Disc(fx + Mathf.Cos(a) * 0.4f, fy + Mathf.Sin(a) * 0.4f, 0.022f, n.C(0.75f, 0.77f, 0.8f)); }
        // tanklar
        n.Tank(0.42f, 1.5f, 0.24f, new Color(0.4f, 0.6f, 0.7f));
        n.Tank(1.0f, 1.5f, 0.22f, n.Trim);
        // vana çarkı
        n.Ring(0.86f, 1.02f, 0.055f, n.C(0.8f, 0.25f, 0.2f), 0.02f);
        n.Line(0.81f, 1.02f, 0.91f, 1.02f, n.C(0.8f, 0.25f, 0.2f), 0.016f); n.Line(0.86f, 0.97f, 0.86f, 1.07f, n.C(0.8f, 0.25f, 0.2f), 0.016f);
        // külçe teknesi
        n.Box(1.24f, 1.36f, 0.6f, 0.46f, new Color(0.24f, 0.25f, 0.28f));
        for (int k = 0; k < 3; k++)
        {
            n.Rect(1.29f, 1.41f + k * 0.13f, 0.5f, 0.09f, n.C(n.Ink));
            n.Rect(1.3f, 1.42f + k * 0.13f, 0.48f, 0.07f, n.C(0.78f, 0.74f, 0.62f));
            n.Rect(1.3f, 1.42f + k * 0.13f, 0.48f, 0.022f, n.C(0.95f, 0.93f, 0.84f));
        }
    }

    // ------------------------------------------------------------------ üretici
    private static void RoomFabricator(Pen n)
    {
        float W = n.W, H = n.H;
        n.FloorBase();
        // tabla: ince ızgaralı çalışma yatağı, üstünde yarım iş parçası
        n.Rect(0.26f, 0.3f, 1.12f, 1.12f, new Color(0, 0, 0, 0.26f));
        n.Rect(0.29f, 0.33f, 1.06f, 1.06f, n.C(n.Ink));
        n.Rect(0.31f, 0.35f, 1.02f, 1.02f, n.C(0.14f, 0.16f, 0.19f));
        for (float g = 0.44f; g < 1.3f; g += 0.127f)
        {
            n.Line(g, 0.35f, g, 1.37f, n.C(n.Trim, 0.16f), 0.01f);
            n.Line(0.31f, g + 0.04f, 1.33f, g + 0.04f, n.C(n.Trim, 0.16f), 0.01f);
        }
        n.Poly(n.C(n.Ink), 0.53f, 0.6f, 1.05f, 0.6f, 1.05f, 0.82f, 0.8f, 0.82f, 0.8f, 1.16f, 0.53f, 1.16f);
        n.Poly(n.C(0.6f, 0.63f, 0.68f), 0.55f, 0.62f, 1.03f, 0.62f, 1.03f, 0.8f, 0.78f, 0.8f, 0.78f, 1.14f, 0.55f, 1.14f);
        n.Line(0.55f, 0.63f, 1.03f, 0.63f, n.C(0.9f, 0.92f, 0.95f), 0.016f);
        n.Disc(0.66f, 0.72f, 0.03f, n.C(n.Ink)); n.Disc(0.66f, 1.03f, 0.03f, n.C(n.Ink)); n.Disc(0.93f, 0.71f, 0.03f, n.C(n.Ink));
        // köprü rayları (köprü ve kafa canlı katmanda hareket eder)
        for (int s = 0; s < 2; s++)
        {
            float y = s == 0 ? 0.22f : 1.5f;
            n.Line(0.2f, y, 1.44f, y, n.C(n.Ink), 0.06f); n.Line(0.2f, y, 1.44f, y, n.C(0.58f, 0.61f, 0.66f), 0.028f);
            n.Disc(0.2f, y, 0.03f, n.C(0.3f, 0.32f, 0.36f)); n.Disc(1.44f, y, 0.03f, n.C(0.3f, 0.32f, 0.36f));
        }
        // malzeme makaraları
        for (int s = 0; s < 2; s++)
        {
            float y = 0.36f + s * 0.44f;
            n.Disc(1.7f, y, 0.19f, new Color(0, 0, 0, 0.26f));
            n.Disc(1.7f, y, 0.165f, n.C(n.Ink));
            n.Disc(1.7f, y, 0.15f, n.C(s == 0 ? n.Trim.Darkened(0.1f) : new Color(0.6f, 0.62f, 0.66f)));
            n.Ring(1.7f, y, 0.11f, n.C(0, 0, 0, 0.22f), 0.012f); n.Ring(1.7f, y, 0.075f, n.C(0, 0, 0, 0.22f), 0.012f);
            n.Disc(1.7f, y, 0.045f, n.C(0.2f, 0.21f, 0.24f));
            n.Line(1.56f, y, 1.44f, y - 0.1f + s * 0.2f, n.C(s == 0 ? n.Trim : new Color(0.7f, 0.72f, 0.76f), 0.8f), 0.012f);
        }
        // çıkış kasası: mermi kovanları
        n.Box(1.5f, 1.22f, 0.38f, 0.62f, new Color(0.26f, 0.28f, 0.31f));
        n.Rect(1.53f, 1.25f, 0.32f, 0.56f, n.C(0.1f, 0.1f, 0.12f));
        for (int k = 0; k < 15; k++) n.Disc(1.58f + (k % 3) * 0.11f, 1.31f + (k / 3) * 0.11f, 0.036f, n.C(k % 4 == 3 ? new Color(0.5f, 0.38f, 0.16f) : new Color(0.86f, 0.68f, 0.3f)));
        // kumanda masası
        n.Box(0.12f, 1.62f, 0.5f, 0.24f, new Color(0.34f, 0.37f, 0.43f));
        n.Screen(0.16f, 1.66f, 0.22f, 0.15f, new Color(0.45f, 0.9f, 1f));
        for (int k = 0; k < 3; k++) n.Disc(0.45f + k * 0.055f, 1.74f, 0.016f, n.C(k == 0 ? new Color(0.5f, 1f, 0.6f) : new Color(0.75f, 0.78f, 0.82f)));
        n.Seat(0.82f, 1.76f, 0f);
    }

    // ------------------------------------------------------------------ onarım atölyesi
    private static void RoomRepair(Pen n)
    {
        float W = n.W, H = n.H;
        n.FloorBase();
        var green = new Color(0.36f, 0.85f, 0.5f);
        // zemin işareti: boyalı onarım halkası ve artı
        n.Ring(1f, 1.02f, 0.4f, n.C(green, 0.42f), 0.03f);
        n.Rect(0.96f, 0.76f, 0.08f, 0.52f, n.C(green, 0.36f)); n.Rect(0.74f, 0.98f, 0.52f, 0.08f, n.C(green, 0.36f));
        // tezgâh: mengene, anahtar, parça kutuları
        n.Box(0.12f, 0.12f, 1.14f, 0.3f, new Color(0.45f, 0.4f, 0.33f));
        n.Rect(0.18f, 0.17f, 0.14f, 0.2f, n.C(0.24f, 0.26f, 0.3f)); n.Rect(0.21f, 0.2f, 0.08f, 0.14f, n.C(0.55f, 0.58f, 0.63f));
        n.Line(0.42f, 0.2f, 0.62f, 0.34f, n.C(0.75f, 0.77f, 0.8f), 0.028f); n.Ring(0.63f, 0.35f, 0.03f, n.C(0.75f, 0.77f, 0.8f), 0.018f, 0.3f, 5f);
        n.Line(0.7f, 0.2f, 0.7f, 0.36f, n.C(0.85f, 0.3f, 0.22f), 0.03f); n.Line(0.7f, 0.2f, 0.7f, 0.25f, n.C(0.8f, 0.82f, 0.85f), 0.016f);
        for (int k = 0; k < 3; k++) n.Rect(0.84f + k * 0.13f, 0.18f, 0.1f, 0.1f, n.C(k == 1 ? n.Trim.Darkened(0.2f) : new Color(0.3f, 0.36f, 0.44f)));
        n.Disc(1.02f, 0.34f, 0.025f, n.C(0.7f, 0.72f, 0.75f)); n.Disc(0.92f, 0.35f, 0.018f, n.C(0.7f, 0.72f, 0.75f));
        // yedek zırh levhaları: üst üste kaymış yığın
        for (int k = 0; k < 4; k++) n.Box(1.42f + k * 0.03f, 0.14f + k * 0.045f, 0.36f, 0.28f, new Color(0.4f, 0.42f, 0.47f).Lerp(new Color(0.52f, 0.5f, 0.46f), k / 4f));
        n.Disc(1.57f, 0.34f, 0.016f, n.C(n.Ink)); n.Disc(1.8f, 0.34f, 0.016f, n.C(n.Ink));
        // onarım dronları: beşikte bekleyen iki dron
        for (int s = 0; s < 2; s++)
        {
            float x = 0.42f + s * 0.62f, y = 1.62f;
            n.Rect(x - 0.2f, y - 0.2f, 0.4f, 0.4f, n.C(0.14f, 0.15f, 0.18f));
            n.Line(x - 0.2f, y - 0.2f, x - 0.2f, y + 0.2f, n.C(0.95f, 0.78f, 0.2f, 0.7f), 0.02f); n.Line(x + 0.2f, y - 0.2f, x + 0.2f, y + 0.2f, n.C(0.95f, 0.78f, 0.2f, 0.7f), 0.02f);
            for (int k = 0; k < 4; k++)
            {
                float a = k * Mathf.Tau / 4f + 0.785f;
                n.Line(x, y, x + Mathf.Cos(a) * 0.14f, y + Mathf.Sin(a) * 0.14f, n.C(0.3f, 0.32f, 0.36f), 0.026f);
                n.Disc(x + Mathf.Cos(a) * 0.14f, y + Mathf.Sin(a) * 0.14f, 0.045f, n.C(0.5f, 0.53f, 0.58f, 0.75f));
                n.Disc(x + Mathf.Cos(a) * 0.14f, y + Mathf.Sin(a) * 0.14f, 0.014f, n.C(n.Ink));
            }
            n.Disc(x, y, 0.085f, n.C(n.Ink)); n.Disc(x, y, 0.07f, n.C(0.82f, 0.84f, 0.86f));
            n.Disc(x, y, 0.028f, n.C(green));
        }
        // kaynak tüpleri
        n.Tank(1.72f, 1.5f, 0.1f, new Color(0.8f, 0.25f, 0.2f));
        n.Tank(1.72f, 1.76f, 0.1f, new Color(0.3f, 0.5f, 0.85f));
        n.Line(1.62f, 1.5f, 1.4f, 1.3f, n.C(n.Ink, 0.8f), 0.014f);
    }

    private static void RoomSupply(Pen n)
    {
        float W = n.W, H = n.H;
        n.FloorBase();
        Color[] cols = { new(0.56f, 0.39f, 0.22f), new(0.34f, 0.43f, 0.52f), n.Trim.Darkened(0.25f), new(0.4f, 0.48f, 0.36f) };
        for (int s = 0; s < 2; s++)
        {
            float y = s == 0 ? 0.1f : H - 0.36f;
            n.Box(0.1f, y, W - 0.2f, 0.26f, new Color(0.3f, 0.32f, 0.36f));
            int nb = Mathf.RoundToInt((W - 0.28f) / 0.19f);
            for (int k = 0; k < nb; k++)
            {
                float x = 0.14f + k * 0.19f;
                if (s == 1 && k == nb - 1)
                {
                    // ilk yardım kutusu
                    n.Rect(x, y + 0.04f, 0.16f, 0.18f, n.C(0.9f, 0.91f, 0.9f));
                    n.Rect(x + 0.06f, y + 0.07f, 0.04f, 0.12f, n.C(0.3f, 0.75f, 0.42f)); n.Rect(x + 0.02f, y + 0.11f, 0.12f, 0.04f, n.C(0.3f, 0.75f, 0.42f));
                    continue;
                }
                var c = cols[(int)(n.R(k + s * 9) * 3.99f)];
                n.Rect(x, y + 0.04f, 0.16f, 0.18f, n.C(c));
                n.Rect(x, y + 0.04f, 0.16f, 0.03f, n.C(c.Lightened(0.2f)));
                n.Line(x + 0.08f, y + 0.04f, x + 0.08f, y + 0.22f, n.C(c.Darkened(0.35f)), 0.014f);
            }
        }
        // el arabası
        n.Rect(W / 2f - 0.13f, H / 2f - 0.07f, 0.26f, 0.14f, n.C(0.36f, 0.38f, 0.42f));
        n.Line(W / 2f - 0.13f, H / 2f - 0.07f, W / 2f - 0.21f, H / 2f - 0.07f, n.C(0.7f, 0.72f, 0.75f), 0.016f);
        n.Line(W / 2f - 0.13f, H / 2f + 0.07f, W / 2f - 0.21f, H / 2f + 0.07f, n.C(0.7f, 0.72f, 0.75f), 0.016f);
        n.Rect(W / 2f - 0.06f, H / 2f - 0.045f, 0.13f, 0.09f, n.C(cols[0]));
    }

    // ------------------------------------------------------------------ laboratuvar
    private static readonly Color[] LabTones = { new(0.4f, 0.9f, 0.85f), new(1f, 0.75f, 0.3f), new(0.75f, 0.55f, 1f), new(1f, 0.55f, 0.8f) };
    private static (float X, float Y, float W, float H) LabScreen(Pen n) => n.H >= 2f ? (0.3f, n.H - 0.3f, 0.4f, 0.14f) : (n.W - 0.74f, n.H - 0.27f, 0.36f, 0.12f);

    private static void RoomLab(Pen n)
    {
        float W = n.W, H = n.H;
        n.Floor = n.Floor.Lerp(new Color(0.36f, 0.4f, 0.44f), 0.45f);
        n.FloorBase(0.25f);
        var top = new Color(0.6f, 0.63f, 0.67f);
        // üst tezgâh: numune tüpleri, mikroskop, lavabo
        n.Box(0.11f, 0.11f, W - 0.22f, 0.24f, top);
        n.Rect(0.17f, 0.16f, 0.36f, 0.14f, n.C(0.3f, 0.32f, 0.36f));
        for (int k = 0; k < 4; k++) { n.Disc(0.22f + k * 0.087f, 0.23f, 0.034f, n.C(n.Ink)); n.Disc(0.22f + k * 0.087f, 0.23f, 0.026f, n.C(LabTones[k])); }
        n.Disc(0.72f, 0.23f, 0.06f, n.C(0.2f, 0.21f, 0.25f)); n.Disc(0.72f, 0.23f, 0.03f, n.C(0.6f, 0.85f, 1f));
        n.Line(0.72f, 0.23f, 0.84f, 0.17f, n.C(0.2f, 0.21f, 0.25f), 0.03f);
        if (W >= 2f)
        {
            n.Rect(W - 0.62f, 0.15f, 0.26f, 0.16f, n.C(0.55f, 0.58f, 0.62f)); n.Rect(W - 0.6f, 0.17f, 0.22f, 0.12f, n.C(0.35f, 0.42f, 0.48f));
            n.Disc(W - 0.49f, 0.23f, 0.016f, n.C(n.Ink));
            n.Rect(W - 0.3f, 0.15f, 0.12f, 0.16f, n.C(0.92f, 0.93f, 0.9f)); n.Line(W - 0.28f, 0.19f, W - 0.2f, 0.19f, n.C(0.3f, 0.32f, 0.36f), 0.01f); n.Line(W - 0.28f, 0.23f, W - 0.22f, 0.23f, n.C(0.3f, 0.32f, 0.36f), 0.01f);
        }
        var (sx, sy, sw, sh) = LabScreen(n);
        if (H >= 2f)
        {
            // analiz odası: ortada numune kabini (ışığı canlı katmanda), alt duvarda ekranlı konsol
            const float cx = 1f, cy = 1.02f;
            n.Disc(cx, cy, 0.4f, new Color(0, 0, 0, 0.26f));
            n.Disc(cx, cy, 0.37f, n.C(n.Ink));
            n.Disc(cx, cy, 0.35f, n.C(0.4f, 0.43f, 0.48f));
            n.Disc(cx, cy, 0.28f, n.C(0.1f, 0.13f, 0.17f));
            n.Ring(cx, cy, 0.28f, n.C(n.Trim), 0.02f);
            for (int k = 0; k < 6; k++) { float a = k * Mathf.Tau / 6f; n.Disc(cx + Mathf.Cos(a) * 0.315f, cy + Mathf.Sin(a) * 0.315f, 0.016f, n.C(0.8f, 0.82f, 0.85f)); }
            n.Poly(n.C(0.5f, 0.36f, 0.62f), cx - 0.09f, cy - 0.03f, cx - 0.02f, cy - 0.11f, cx + 0.09f, cy - 0.06f, cx + 0.07f, cy + 0.07f, cx - 0.04f, cy + 0.1f);
            n.Poly(n.C(0.7f, 0.55f, 0.85f), cx - 0.05f, cy - 0.03f, cx - 0.01f, cy - 0.08f, cx + 0.05f, cy - 0.04f, cx, cy + 0.02f);
            n.Ring(cx, cy, 0.24f, n.C(0.7f, 0.9f, 1f, 0.35f), 0.014f, 3.6f, 4.8f);
            n.Pipe(cx + 0.35f, cy, W - 0.2f, cy, 0.04f, new Color(0.45f, 0.48f, 0.53f));
            n.Box(W - 0.3f, cy - 0.2f, 0.18f, 0.4f, new Color(0.34f, 0.37f, 0.43f));
            for (int k = 0; k < 3; k++) n.Disc(W - 0.21f, cy - 0.12f + k * 0.12f, 0.022f, n.C(LabTones[k]));
            n.Box(0.11f, H - 0.35f, W - 0.22f, 0.24f, top);
            n.Screen(sx, sy, sw, sh, new Color(0.4f, 0.95f, 0.8f));
            n.Screen(sx + 0.52f, sy, 0.3f, sh, new Color(0.75f, 0.6f, 1f));
            for (int k = 0; k < 6; k++) n.Rect(sx + 0.95f + (k % 3) * 0.07f, sy + 0.01f + (k / 3) * 0.07f, 0.05f, 0.05f, n.C(0.3f, 0.32f, 0.36f));
            n.Seat(sx + 0.2f, H - 0.52f, -Mathf.Pi / 2f);
            n.Seat(sx + 0.7f, H - 0.52f, -Mathf.Pi / 2f);
        }
        else
        {
            // araştırma odası: alt duvarda çözümleyici ve ekranlı masa
            n.Box(0.13f, H - 0.34f, 0.5f, 0.23f, new Color(0.34f, 0.37f, 0.43f));
            n.Disc(0.28f, H - 0.225f, 0.07f, n.C(0.14f, 0.16f, 0.2f)); n.Ring(0.28f, H - 0.225f, 0.07f, n.C(LabTones[0]), 0.016f);
            for (int k = 0; k < 3; k++) n.Disc(0.44f + k * 0.055f, H - 0.225f, 0.016f, n.C(LabTones[k + 1]));
            n.Box(W - 0.8f, H - 0.32f, 0.66f, 0.21f, top);
            n.Screen(sx, sy, sw, sh, new Color(0.4f, 0.95f, 0.8f));
            for (int k = 0; k < 3; k++) n.Rect(sx + 0.42f + k * 0.07f, sy + 0.03f, 0.05f, 0.05f, n.C(0.3f, 0.32f, 0.36f));
            n.Seat(sx + 0.18f, H - 0.46f, -Mathf.Pi / 2f);
        }
    }

    // ------------------------------------------------------------------ küçük konsollar
    private static void RoomDecoder(Pen n)
    {
        float W = n.W, H = n.H;
        n.Floor = n.Floor.Darkened(0.1f);
        n.FloorBase();
        var teal = new Color(0.3f, 0.85f, 0.75f);
        // kaide üstünde kelepçeli yabancı kristal
        n.Disc(0.5f, 0.4f, 0.27f, new Color(0, 0, 0, 0.26f));
        n.Disc(0.5f, 0.4f, 0.24f, n.C(n.Ink)); n.Disc(0.5f, 0.4f, 0.22f, n.C(0.36f, 0.39f, 0.44f));
        n.Disc(0.5f, 0.4f, 0.16f, n.C(0.1f, 0.14f, 0.16f));
        var hex = new float[12];
        for (int pass = 0; pass < 2; pass++)
        {
            float r = pass == 0 ? 0.12f : 0.07f;
            for (int k = 0; k < 6; k++) { float a = k * Mathf.Tau / 6f; hex[2 * k] = 0.5f + Mathf.Cos(a) * r; hex[2 * k + 1] = 0.4f + Mathf.Sin(a) * r; }
            n.Poly(n.C(pass == 0 ? teal.Darkened(0.35f) : teal), hex);
        }
        n.Lum(0.5f, 0.4f, 0.3f, new Color(teal, 0.16f * n.Dim));
        for (int k = 0; k < 3; k++) { float a = k * Mathf.Tau / 3f - 1.57f; n.Line(0.5f + Mathf.Cos(a) * 0.22f, 0.4f + Mathf.Sin(a) * 0.22f, 0.5f + Mathf.Cos(a) * 0.12f, 0.4f + Mathf.Sin(a) * 0.12f, n.C(0.72f, 0.74f, 0.78f), 0.03f); }
        // çözücü masası: simge satırlı ekran, kablo
        n.Pipe(0.5f, 0.62f, 0.5f, 0.74f, 0.03f, new Color(0.25f, 0.27f, 0.3f));
        n.Box(0.14f, H - 0.3f, W - 0.28f, 0.19f, new Color(0.34f, 0.37f, 0.43f));
        n.Rect(0.18f, H - 0.27f, 0.42f, 0.13f, n.C(n.Ink)); n.Rect(0.195f, H - 0.255f, 0.39f, 0.1f, n.C(teal.Darkened(0.65f)));
        for (int k = 0; k < 6; k++) n.Rect(0.22f + k * 0.06f, H - 0.235f + (k % 2) * 0.03f, 0.035f, 0.03f + 0.02f * n.R(k), n.C(teal, 0.9f));
        for (int k = 0; k < 3; k++) n.Disc(0.68f + k * 0.055f, H - 0.205f, 0.015f, n.C(0.75f, 0.78f, 0.82f));
    }

    private static void RoomMarket(Pen n)
    {
        float W = n.W, H = n.H;
        n.FloorBase();
        var gold = new Color(1f, 0.8f, 0.35f);
        // borsa masası: iki ekran (fiyat çubukları), tabure
        n.Box(0.12f, 0.12f, W - 0.24f, 0.26f, new Color(0.34f, 0.37f, 0.43f));
        n.Rect(0.16f, 0.15f, 0.32f, 0.17f, n.C(n.Ink)); n.Rect(0.175f, 0.165f, 0.29f, 0.14f, n.C(0.1f, 0.12f, 0.1f));
        for (int k = 0; k < 6; k++) { float h = 0.03f + 0.09f * n.R(k); n.Rect(0.19f + k * 0.045f, 0.295f - h, 0.028f, h, n.C(k % 3 == 1 ? new Color(1f, 0.45f, 0.38f) : new Color(0.45f, 0.95f, 0.55f))); }
        n.Rect(0.54f, 0.15f, 0.3f, 0.17f, n.C(n.Ink)); n.Rect(0.555f, 0.165f, 0.27f, 0.14f, n.C(0.14f, 0.11f, 0.06f));
        for (int k = 0; k < 4; k++) n.Line(0.57f, 0.19f + k * 0.03f, 0.57f + 0.1f + 0.14f * n.R(k + 20), 0.19f + k * 0.03f, n.C(gold, 0.85f), 0.012f);
        n.Seat(0.44f, 0.54f, Mathf.Pi / 2f);
        // kasa ve bağlantı çanağı
        n.Box(0.13f, H - 0.34f, 0.26f, 0.22f, new Color(0.28f, 0.3f, 0.34f));
        n.Ring(0.26f, H - 0.23f, 0.05f, n.C(gold), 0.016f); n.Line(0.26f, H - 0.23f, 0.29f, H - 0.26f, n.C(gold), 0.014f);
        n.Disc(W - 0.27f, H - 0.27f, 0.17f, new Color(0, 0, 0, 0.26f));
        n.Disc(W - 0.27f, H - 0.27f, 0.145f, n.C(n.Ink)); n.Disc(W - 0.27f, H - 0.27f, 0.13f, n.C(0.72f, 0.74f, 0.77f));
        n.Ring(W - 0.27f, H - 0.27f, 0.085f, n.C(0.5f, 0.52f, 0.56f), 0.012f);
        n.Line(W - 0.27f, H - 0.27f, W - 0.19f, H - 0.35f, n.C(0.25f, 0.27f, 0.3f), 0.02f); n.Disc(W - 0.19f, H - 0.35f, 0.022f, n.C(gold));
    }

    private static void RoomDig(Pen n)
    {
        float W = n.W, H = n.H;
        n.FloorBase();
        var sand = new Color(0.78f, 0.66f, 0.46f);
        // kazı masası: kum tepsisi, buluntular, ölçek cetveli
        n.Box(0.14f, 0.14f, 1.0f, H - 0.28f, new Color(0.42f, 0.36f, 0.3f));
        n.Rect(0.19f, 0.19f, 0.9f, H - 0.38f, n.C(sand.Darkened(0.2f)));
        for (int k = 0; k < 14; k++) n.Disc(0.24f + n.R(k) * 0.8f, 0.24f + n.R(k + 30) * (H - 0.48f), 0.012f + 0.012f * n.R(k + 60), n.C(sand.Lightened(0.15f), 0.8f));
        n.Poly(n.C(n.Ink), 0.3f, 0.3f, 0.5f, 0.26f, 0.56f, 0.44f, 0.4f, 0.52f, 0.28f, 0.44f);
        n.Poly(n.C(0.36f, 0.62f, 0.6f), 0.32f, 0.32f, 0.49f, 0.285f, 0.54f, 0.43f, 0.4f, 0.495f, 0.3f, 0.43f);
        n.Line(0.34f, 0.36f, 0.5f, 0.4f, n.C(0.75f, 0.95f, 0.9f, 0.8f), 0.014f);
        n.Ring(0.82f, H - 0.4f, 0.1f, n.C(n.Ink), 0.07f, 0.4f, 4.6f); n.Ring(0.82f, H - 0.4f, 0.1f, n.C(0.72f, 0.5f, 0.3f), 0.04f, 0.45f, 4.55f);
        for (int k = 0; k < 9; k++) n.Line(0.22f + k * 0.1f, H - 0.21f, 0.22f + k * 0.1f, H - 0.21f - (k % 2 == 0 ? 0.04f : 0.025f), n.C(n.Ink, 0.7f), 0.012f);
        // alet tezgâhı: fırça, mala, lamba; taşıma sandığı
        n.Box(1.24f, 0.13f, 0.62f, 0.22f, new Color(0.34f, 0.37f, 0.43f));
        n.Line(1.3f, 0.2f, 1.46f, 0.28f, n.C(0.6f, 0.42f, 0.24f), 0.026f); n.Line(1.46f, 0.28f, 1.51f, 0.305f, n.C(0.9f, 0.86f, 0.7f), 0.04f);
        n.Poly(n.C(0.75f, 0.77f, 0.8f), 1.6f, 0.18f, 1.7f, 0.24f, 1.6f, 0.3f); n.Line(1.6f, 0.24f, 1.54f, 0.24f, n.C(0.6f, 0.42f, 0.24f), 0.024f);
        n.Disc(1.79f, 0.24f, 0.035f, n.C(1f, 0.9f, 0.65f)); n.Lum(1.79f, 0.24f, 0.22f, new Color(1f, 0.85f, 0.55f, 0.14f * n.Dim));
        Crate(n, 1.3f, H - 0.44f, 0.3f, 0.3f, 0, 7);
        n.Line(1.34f, H - 0.4f, 1.56f, H - 0.4f, n.C(0.9f, 0.82f, 0.5f, 0.7f), 0.03f);
        n.Seat(1.76f, H - 0.3f, Mathf.Pi);
    }

    // ------------------------------------------------------------------ ranza bölmesi
    /// <summary>Ranza bölmesi (v0.72, küçük gövde): dar kamara. Uzun kenar boyunca alt alta ranzalar, uçta dolap ve askı; masa yok.</summary>
    private static void RoomBunk(Pen n, int beds)
    {
        float W = n.W, H = n.H;
        bool tall = H >= W;
        float L = tall ? H : W, S = tall ? W : H;   // uzun ve kısa kenar
        void R(float u, float v, float lu, float lv, Color c) { if (tall) n.Rect(v, u, lv, lu, c); else n.Rect(u, v, lu, lv, c); }
        void B(float u, float v, float lu, float lv, Color c) { if (tall) n.Box(v, u, lv, lu, c); else n.Box(u, v, lu, lv, c); }
        n.Floor = new Color(0.2f, 0.19f, 0.24f);
        n.FloorBase(0.25f);
        R(0.1f, 0.1f, L - 0.2f, S - 0.2f, n.C(0.27f, 0.22f, 0.25f));                                  // yolluk halı
        beds = Mathf.Clamp(beds, 2, 4);
        float locker = 0.3f, span = (L - 0.2f - locker) / beds, bw = S - 0.24f;
        Color[] blankets = { new(0.62f, 0.33f, 0.24f), new(0.28f, 0.42f, 0.52f), new(0.4f, 0.46f, 0.3f) };
        for (int k = 0; k < beds; k++)
        {
            float u = 0.1f + k * span + 0.03f, bl = span - 0.06f;
            B(u, 0.12f, bl, bw, new Color(0.3f, 0.32f, 0.37f));                                        // ranza kasası
            R(u + 0.02f, 0.14f, bl - 0.04f, bw - 0.04f, n.C(0.82f, 0.8f, 0.74f));                      // çarşaf
            var bc = blankets[k % 3];
            R(u + 0.02f, 0.14f + bw * 0.38f, bl - 0.04f, bw * 0.62f - 0.04f, n.C(bc));                 // battaniye
            R(u + 0.02f, 0.14f + bw * 0.38f, bl - 0.04f, 0.03f, n.C(bc.Lightened(0.3f)));              // kıvrım
            R(u + 0.06f, 0.16f, bl - 0.12f, 0.1f, n.C(0.96f, 0.95f, 0.9f));                            // yastık
            if (n.Race != 5 && n.R(300 + k) < 0.4f)                                                     // vardiya dışı uyuyan tayfa (sabit)
            {
                float hu = u + bl * 0.5f, hv = 0.21f;
                var (hx, hy) = tall ? (hv, hu) : (hu, hv);
                n.Disc(hx, hy, 0.05f, n.C(n.Ink)); n.Disc(hx, hy, 0.04f, n.C(0.9f, 0.76f, 0.62f));
            }
        }
        float lu = L - 0.1f - locker + 0.03f;                                                           // dolap + askıdaki tulum
        B(lu, 0.12f, locker - 0.06f, bw * 0.55f, new Color(0.34f, 0.37f, 0.43f));
        R(lu + 0.04f, 0.12f + bw * 0.62f, locker - 0.14f, bw * 0.3f, n.C(n.Trim.Darkened(0.2f)));
    }

    // ------------------------------------------------------------------ kamara
    /// <summary>Kamara (v0.63): halı, duvar boyunca ranzalar (kapasite kadar yatak, yastık duvar tarafında), dolap, masa ve tabureler, sabit sıcak lamba.</summary>
    private static void RoomQuarters(Pen n, int beds)
    {
        float W = n.W, H = n.H;
        if (Mathf.Min(W, H) < 1.5f) { RoomBunk(n, beds); return; }
        n.Floor = new Color(0.2f, 0.19f, 0.24f);
        n.FloorBase(0.25f);
        // halı
        n.Rect(0.16f, 0.62f, W - 0.32f, H - 1.24f, n.C(n.Trim.Darkened(0.55f).Lerp(new Color(0.25f, 0.2f, 0.22f), 0.5f)));
        n.Rect(0.2f, 0.66f, W - 0.4f, H - 1.32f, n.C(0.3f, 0.24f, 0.27f));
        for (float x = 0.3f; x < W - 0.25f; x += 0.1f) n.Line(x, 0.66f, x, H - 0.66f, new Color(0, 0, 0, 0.07f), 0.012f);
        int perRow = (beds + 1) / 2;
        float bw = (W - 0.24f) / perRow, bl = 0.46f;
        Color[] blankets = { new(0.62f, 0.33f, 0.24f), new(0.28f, 0.42f, 0.52f), new(0.4f, 0.46f, 0.3f) };
        for (int k = 0; k < beds; k++)
        {
            bool top = k < perRow; int col = top ? k : k - perRow;
            float x = 0.12f + col * bw + 0.025f, w = bw - 0.05f, y = top ? 0.11f : H - 0.11f - bl;
            n.Box(x, y, w, bl, new Color(0.3f, 0.32f, 0.37f));                                   // ranza kasası
            n.Rect(x + 0.02f, y + 0.02f, w - 0.04f, bl - 0.04f, n.C(0.82f, 0.8f, 0.74f));        // çarşaf
            var bc = blankets[(k + (top ? 0 : 1)) % 3];
            float by = top ? y + bl * 0.4f : y + 0.02f, bh = bl * 0.6f - 0.02f;
            n.Rect(x + 0.02f, by, w - 0.04f, bh, n.C(bc));                                       // battaniye
            n.Rect(x + 0.02f, top ? by : by + bh - 0.035f, w - 0.04f, 0.035f, n.C(bc.Lightened(0.3f))); // kıvrım
            n.Line(x + w * 0.5f, by + 0.05f, x + w * 0.5f, by + bh - 0.05f, n.C(bc.Darkened(0.25f)), 0.012f);
            float py = top ? y + 0.045f : y + bl - 0.045f - 0.1f;
            n.Rect(x + 0.04f, py, w - 0.08f, 0.1f, n.C(0.96f, 0.95f, 0.9f));                    // yastık
            n.Rect(x + 0.04f, py + 0.07f, w - 0.08f, 0.03f, n.C(0.76f, 0.75f, 0.72f));
            // v0.65: vardiya dışı tayfa uyuyor (sabit): yastıkta baş, battaniye altında omuz kabarıklığı
            if (n.Race != 5 && n.R(300 + k) < 0.4f)
            {
                float hx = x + w * (0.4f + 0.2f * n.R(310 + k)), hy = py + 0.05f;
                n.Disc(hx, hy, 0.05f, n.C(n.Ink)); n.Disc(hx, hy, 0.04f, n.C(0.9f, 0.76f, 0.62f));
                n.Disc(hx + (top ? 0.012f : -0.012f), hy + (top ? -0.012f : 0.012f), 0.034f, n.C(n.R(320 + k) < 0.5f ? new Color(0.25f, 0.18f, 0.13f) : new Color(0.55f, 0.4f, 0.22f)));
                n.Ellipse(hx, top ? by + 0.09f : by + bh - 0.09f, w * 0.26f, 0.07f, n.C(bc.Lightened(0.12f)));
            }
        }
        // orta: masa, kupalar, tabureler
        float cx = W / 2f, cy = H / 2f, tr = 0.17f + 0.03f * (W - 2f);
        n.Disc(cx, cy, tr + 0.04f, new Color(0, 0, 0, 0.26f));
        n.Disc(cx, cy, tr + 0.015f, n.C(n.Ink));
        n.Disc(cx, cy, tr, n.C(0.5f, 0.4f, 0.28f));
        n.Ring(cx, cy, tr * 0.72f, n.C(0.6f, 0.49f, 0.35f), 0.014f);
        n.Disc(cx - tr * 0.4f, cy - tr * 0.2f, 0.03f, n.C(0.9f, 0.9f, 0.86f)); n.Disc(cx - tr * 0.4f, cy - tr * 0.2f, 0.018f, n.C(0.3f, 0.2f, 0.14f));
        n.Disc(cx + tr * 0.35f, cy + tr * 0.35f, 0.03f, n.C(0.9f, 0.9f, 0.86f)); n.Disc(cx + tr * 0.35f, cy + tr * 0.35f, 0.018f, n.C(0.3f, 0.2f, 0.14f));
        n.Rect(cx - 0.02f, cy - tr * 0.55f, 0.09f, 0.06f, n.C(0.85f, 0.84f, 0.8f));
        n.Seat(cx - tr - 0.12f, cy, Mathf.Pi); n.Seat(cx + tr + 0.12f, cy, 0f);
        // kıç duvarında dolaplar, pruva duvarında raf ve saksı
        if (W >= 2.5f) { n.Seat(cx, cy - tr - 0.1f, -Mathf.Pi / 2f); n.Seat(cx, cy + tr + 0.1f, Mathf.Pi / 2f); }
        float ly0 = 0.66f, lh = (H - 1.32f) / 3f;
        for (int k = 0; k < 3 && W >= 2.5f; k++)
        {
            n.Box(0.1f, ly0 + k * lh + 0.02f, 0.15f, lh - 0.04f, new Color(0.36f, 0.4f, 0.46f));
            n.Line(0.2f, ly0 + k * lh + 0.07f, 0.2f, ly0 + (k + 1) * lh - 0.07f, n.C(n.Ink, 0.6f), 0.012f);
            n.Disc(0.22f, ly0 + (k + 0.5f) * lh, 0.012f, n.C(0.85f, 0.86f, 0.88f));
        }
        n.Box(W - 0.24f, cy - 0.16f, 0.13f, 0.32f, new Color(0.42f, 0.36f, 0.3f));
        n.Disc(W - 0.175f, cy - 0.08f, 0.04f, n.C(0.3f, 0.55f, 0.3f)); n.Disc(W - 0.16f, cy - 0.1f, 0.025f, n.C(0.42f, 0.7f, 0.4f));
        n.Rect(W - 0.215f, cy + 0.03f, 0.08f, 0.09f, n.C(0.75f, 0.3f, 0.25f));
        // sabit sıcak lamba
        n.Lum(cx, cy, Mathf.Min(W, H) * 0.55f, new Color(1f, 0.82f, 0.55f, 0.1f * n.Dim / Lit));
    }

    // ================================================================== canlı katman
    private float _fabX = 0.5f, _fabY = 0.5f, _lifeT, _ilifeT;

    /// <summary>
    /// Oda canlılığı: yalnız durum anlatan hareket. Kondansatör şarj pencereleri (gerçek şarj), rafineri pota ışığı (cevher varsa),
    /// üretici köprüsü (alaşım varsa çalışır, yoksa park), onarım atölyesi kaynak kıvılcımı (gövde hasarlıysa), laboratuvar ekran izi
    /// ve numune ışığı (sakin), amiral harita masası. Ambar, cephanelik, ikmal, konsollar ve kamara sabittir.
    /// </summary>
    private void DrawRoomLife(Ship ship, PlacedPart p, Room kind, float t, float ph, float flick)
    {
        var design = ship.Design;
        var n = PenFor(_t, design, p, 1f);
        RoomXf(_t, n, kind, design, p);
        float W = n.W, H = n.H;
        if (kind >= Room.Sensor) NewRoomLife(n, p, kind, t, ph, flick);
        switch (kind)
        {
            case Room.Capacitor:
            {
                float max = Uzay.Sim.World.Capacitors.Max(ship);
                float q = max > 0 ? Mathf.Clamp(ship.Charge / max, 0f, 1f) : 0f;
                bool feeding = Uzay.Sim.World.Capacitors.Feeding(ship);
                var (rows, cols) = CapGrid(n);
                int total = rows * cols;
                var col = feeding ? new Color(1f, 0.92f, 0.6f) : new Color(0.45f, 0.9f, 1f);
                for (int r = 0; r < rows; r++)
                    for (int c = 0; c < cols; c++)
                    {
                        float f = Mathf.Clamp(q * total - (r * cols + c), 0f, 1f);
                        if (f <= 0.01f) continue;
                        var (x0, x1, y) = CapCell(r, c);
                        float w = (x1 - x0 - 0.29f) * f;
                        // dolan hücre (sınırdaki) yavaşça nabız atar; dolu hücre sabit yanar
                        float a = (f < 0.99f ? 0.6f + 0.3f * Mathf.Sin(t * 4f) : 0.9f) * flick;
                        n.Rect(x0 + 0.145f, y - 0.04f, w, 0.08f, new Color(col, a));
                        n.Rect(x0 + 0.145f, y - 0.04f, w, 0.025f, new Color(1, 1, 1, 0.35f * a));
                    }
                if (feeding) n.Lum(0.13f, H / 2f, H * 0.5f, new Color(1f, 0.85f, 0.5f, (0.18f + 0.1f * Mathf.Sin(t * 31f)) * flick));
                break;
            }
            case Room.Refinery:
            {
                bool on = ship.CargoOf("iron_ore") + ship.CargoOf("copper_ore") > 0.5f;
                if (!on) break;
                float k = 0.5f + 0.5f * Mathf.Sin(ph * 1.3f);
                n.Disc(1.42f, 0.6f, 0.21f, new Color(1f, 0.5f, 0.14f, (0.75f + 0.15f * k) * flick));
                n.Disc(1.42f + 0.04f * Mathf.Sin(ph * 0.7f), 0.6f + 0.03f * Mathf.Cos(ph * 0.9f), 0.11f, new Color(1f, 0.82f, 0.4f, 0.8f * flick));
                n.Lum(1.42f, 0.6f, 0.55f, new Color(1f, 0.5f, 0.15f, (0.2f + 0.08f * k) * flick));
                break;
            }
            case Room.Fabricator:
            {
                bool on = ship.CargoOf("alloy") >= 1f;
                // çalışırken köprü tablayı tarar; boştayken kıç tarafa park eder
                float tx = on ? 0.5f + 0.42f * Mathf.Sin(ph * 0.55f) : 0.04f, ty = on ? 0.5f + 0.4f * Mathf.Sin(ph * 1.9f) : 0.5f;
                float dt = Mathf.Clamp(t - _ilifeT, 0f, 0.1f);
                _fabX = Mathf.MoveToward(_fabX, tx, dt * 0.5f); _fabY = Mathf.MoveToward(_fabY, ty, dt * 1.2f);
                float bx = 0.36f + 0.92f * _fabX, hy = 0.42f + 0.88f * _fabY;
                n.Rect(bx - 0.07f, 0.17f, 0.14f, 1.38f, new Color(0, 0, 0, 0.3f));
                n.Rect(bx - 0.05f, 0.18f, 0.1f, 1.36f, n.C(n.Ink));
                n.Rect(bx - 0.035f, 0.195f, 0.07f, 1.33f, n.C(n.Trim.Darkened(0.12f)));
                n.Rect(bx - 0.035f, 0.195f, 0.02f, 1.33f, n.C(n.Trim.Lightened(0.25f)));
                n.Rect(bx - 0.075f, 0.16f, 0.15f, 0.12f, n.C(0.3f, 0.32f, 0.36f)); n.Rect(bx - 0.075f, 1.44f, 0.15f, 0.12f, n.C(0.3f, 0.32f, 0.36f));
                n.Rect(bx - 0.095f, hy - 0.095f, 0.19f, 0.19f, n.C(n.Ink));
                n.Rect(bx - 0.08f, hy - 0.08f, 0.16f, 0.16f, n.C(0.72f, 0.74f, 0.78f));
                n.Disc(bx, hy, 0.04f, n.C(0.16f, 0.17f, 0.2f));
                if (on)
                {
                    float sp = 0.6f + 0.4f * Mathf.Sin(t * 37f + p.CX) * Mathf.Sin(t * 13f);
                    n.Lum(bx, hy, 0.16f, new Color(0.7f, 0.9f, 1f, 0.55f * sp * flick));
                    n.Disc(bx, hy, 0.022f, new Color(1f, 1f, 1f, 0.9f * sp * flick));
                }
                else n.Disc(bx, hy, 0.02f, new Color(1f, 0.75f, 0.3f, 0.7f));
                break;
            }
            case Room.RepairBay:
            {
                // kaynak yalnız gemi hasarlıyken: 2,6 sn'lik döngünün ilk üçte birinde kıvılcım
                if (ship.HullHp >= ship.HullMax * 0.995f) break;
                float cyc = (ph * 0.38f) % 1f;
                if (cyc > 0.34f) break;
                float sp = 0.5f + 0.5f * Mathf.Sin(t * 41f) * Mathf.Sin(t * 17f + 1f);
                n.Lum(1.6f, 0.36f, 0.3f, new Color(0.65f, 0.85f, 1f, 0.5f * sp));
                n.Disc(1.6f, 0.36f, 0.025f, new Color(1f, 1f, 1f, 0.95f * sp));
                break;
            }
            case Room.Lab:
            {
                // ekran izi: yavaş kayan ölçüm çizgisi; numune kabini sakin soluk alır
                var (sx, sy, sw, sh) = LabScreen(n);
                var prev = Vector2.Zero;
                for (int k = 0; k <= 12; k++)
                {
                    float u = k / 12f, v = 0.5f + 0.34f * Mathf.Sin(u * 9f + ph * 0.9f) * Mathf.Sin(u * 3.1f + ph * 0.37f);
                    var pt = n.P(sx + sw * u, sy + sh * v);
                    if (k > 0) _t.DrawLine(prev, pt, new Color(0.75f, 1f, 0.92f, 0.85f * flick), 0.014f * U);
                    prev = pt;
                }
                if (H >= 2f)
                {
                    float k = 0.5f + 0.5f * Mathf.Sin(ph * 0.8f);
                    n.Lum(1f, 1.02f, 0.38f, new Color(0.75f, 0.6f, 1f, (0.14f + 0.14f * k) * flick));
                }
                break;
            }
            case Room.Bridge:
            {
                // pruva camında sakin ışık; amiral köprüsünde harita masasının yavaş dönen taraması
                float k = 0.5f + 0.5f * Mathf.Sin(ph * 1.1f);
                n.Lum(W - 0.24f, H / 2f, 0.34f, new Color(0.6f, 0.85f, 1f, (0.1f + 0.08f * k) * flick));
                if (p.Def.Id.Contains("admiral"))
                {
                    float a = ph * 0.45f;
                    n.Lum(0.34f, H / 2f, 0.26f, new Color(0.45f, 0.8f, 1f, 0.22f * flick));
                    n.Ring(0.34f, H / 2f, 0.15f, new Color(0.7f, 0.95f, 1f, 0.7f * flick), 0.014f, a, a + 1.5f);
                    n.Disc(0.34f + 0.07f * Mathf.Cos(a * 0.6f), H / 2f + 0.07f * Mathf.Sin(a * 0.6f), 0.014f, new Color(1f, 0.9f, 0.6f, 0.9f * flick));
                }
                break;
            }
        }
        _t.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
    }

    private float _engHeat;

    /// <summary>
    /// Motor ısısı: gaz açıldıkça gövdenin lüle tarafı ısınır (yavaş yükselir, daha yavaş soğur), soğutma kanatları sırayla titreşir.
    /// Soğuk teknolojilerde (iyon, çekim) ışık mavi ve daha soluktur. Gaz kapalıyken hiçbir şey çizilmez.
    /// </summary>
    private void DrawEngineHeat(PlacedPart p, Rect2 r, float ph, float flick)
    {
        if (_engHeat < 0.03f) return;
        bool cool = p.Def.HasTag("cool") || p.Def.HasTag("ion") || p.Def.HasTag("grav");
        var col = cool ? new Color(0.55f, 0.85f, 1f) : new Color(1f, 0.52f, 0.2f);
        float w = p.Def.Width * U, h = p.Def.Height * U, m = Mathf.Min(w, h);
        _t.DrawSetTransform(r.GetCenter(), Mathf.DegToRad(p.Rot), Vector2.One);
        Glow.Disc(_t, new Vector2(-w * 0.2f, 0), m * 0.42f, new Color(col, (cool ? 0.16f : 0.24f) * _engHeat * flick));
        for (int k = 0; k < 3; k++)
        {
            float x = w * (0.02f + 0.12f * k), a = _engHeat * (0.22f + 0.2f * Mathf.Sin(ph * 7f - k * 1.3f)) * flick;
            if (a > 0.02f) _t.DrawLine(new Vector2(x, -h * 0.26f), new Vector2(x, h * 0.26f), new Color(col.Lightened(0.3f), a), Mathf.Max(0.8f, m * 0.035f));
        }
        _t.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
    }
}
