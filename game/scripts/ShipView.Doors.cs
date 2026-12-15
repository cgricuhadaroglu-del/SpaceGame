using System.Collections.Generic;
using Godot;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using NVec = System.Numerics.Vector2;

namespace Uzay.Game;

/// <summary>
/// v0.65 kapılar (kullanıcı 15.12: "koridor kapılarını gözle görünür hâle getirelim").
/// Kapı yerleri: tayfa yollarının parça sınırını geçtiği kenarlar (<see cref="Uzay.Sim.World.Interior.Report.Doors"/>, kural değişmedi)
/// + hiçbir yol geçmeyen iç odaya tek kapı (yalnız görüntü; tercihen koridora açılır). Önceki çizimde koridorun odaya değen HER kenarı
/// kapıydı ve duvar renginde ince bir çizgiydi; artık koridor kenarı duvardır, kapı yalnız geçiş olan yerdedir.
/// Çizim: çerçeve (eşik, iki söve, iki yanda eşik levhası) önbellekli Rooms katmanında; iki sürgülü kanat ve durum ışığı canlı katmanda.
/// DURUM: kapalı = sakin buz mavisi (sabit), açık = yeşil (tayfa yaklaşınca kanatlar sövelere kayar, geçince kapanır),
/// kilitli = kırmızı (arkasındaki bölmede yangın, gövde yırtığı ya da yok olmuş parça var; gemi etkisizse hepsi). Işık yanıp sönmez.
/// Zırh kapısı parçası (Logistics.IsDoor) aynı dili kullanır, tam kare boyunda.
/// </summary>
public partial class ShipView
{
    private sealed class DoorSite
    {
        public Vector2 A, B;          // gemi yerel pikseli: açıklığın iki ucu
        public NVec Mid;              // hücre koordinatı (tayfa konumuyla aynı uzay)
        public int Pa = -1, Pb = -1;  // iki yandaki parça (yoksa -1)
        public float Open;            // 0 kapalı .. 1 açık (görünüm durumu)
        public bool Gate;             // zırh kapısı parçası (tam kare)
    }

    /// <summary>Bulut gösterimi (--interior-demo): kapılar sırayla açılır, birkaçı kilitli görünür (üç durum tek karede).</summary>
    public static bool DoorDemo;

    private DoorSite[] _doors = System.Array.Empty<DoorSite>();
    private ShipDesign? _doorsFor;

    private static readonly Color DoorClosed = new(0.45f, 0.74f, 0.92f), DoorOpen = new(0.4f, 1f, 0.6f), DoorLocked = new(1f, 0.3f, 0.25f);

    private DoorSite[] DoorSites(ShipDesign d)
    {
        if (ReferenceEquals(_doorsFor, d)) return _doors;
        _doorsFor = d;
        // v0.70: kapı yerleri simülasyonda (Uzay.Sim.World.Doors): tayfa da aynı kapılardan yürür
        var map = Uzay.Sim.World.Doors.For(d);
        int w = d.Hull.Width, h = d.Hull.Height;
        int At(int x, int y) => x >= 0 && y >= 0 && x < w && y < h ? map.Owner[x, y] : -1;
        var list = new List<DoorSite>();
        foreach (var st in map.Sites)
        {
            // komşu iki hücrenin ortak kenarının ortasında 0,6 hücrelik açıklık
            NVec a, b;
            if (st.Ax != st.Bx) { float ex = Mathf.Max(st.Ax, st.Bx); a = new NVec(ex, st.Ay + 0.2f); b = new NVec(ex, st.Ay + 0.8f); }
            else { float ey = Mathf.Max(st.Ay, st.By); a = new NVec(st.Ax + 0.2f, ey); b = new NVec(st.Ax + 0.8f, ey); }
            list.Add(new DoorSite { A = CellRect(d, a.X, a.Y, 0, 0).Position, B = CellRect(d, b.X, b.Y, 0, 0).Position, Mid = (a + b) / 2f, Pa = st.Pa, Pb = st.Pb });
        }
        // zırh kapısı parçaları
        for (int i = 0; i < d.Parts.Count; i++)
        {
            var p = d.Parts[i];
            if (!Uzay.Sim.World.Logistics.IsDoor(p.Def)) continue;
            var r = PartRect(d, p);
            var c = r.GetCenter();
            // geçit yönü: yanında zırh olmayan eksen (zırh sırasının içinden geçer)
            int cx = Mathf.FloorToInt(p.CX), cy = Mathf.FloorToInt(p.CY);
            bool armorLR = IsArmorAt(d, At(cx - 1, cy)) || IsArmorAt(d, At(cx + 1, cy));
            var along = armorLR ? new Vector2(U * 0.36f, 0) : new Vector2(0, U * 0.36f);
            list.Add(new DoorSite { A = c - along, B = c + along, Mid = new NVec(p.CX, p.CY), Pa = i, Gate = true });
        }
        _doors = list.ToArray();
        return _doors;
    }

    private static bool IsArmorAt(ShipDesign d, int part) => part >= 0 && d.Parts[part].Def.Category == PartCategory.Armor;

    private bool DoorGone(ShipDesign d, DoorSite s)
    {
        if (Ship?.Cells is not { } cells) return false;
        var m = d.LocalToCell(new NVec((s.A.X + s.B.X) / 2f / U, (s.A.Y + s.B.Y) / 2f / U));
        var n = (s.B - s.A).Orthogonal().Normalized() * 0.3f;
        return cells.IsLost(Mathf.FloorToInt(m.X + n.X), Mathf.FloorToInt(m.Y + n.Y)) || cells.IsLost(Mathf.FloorToInt(m.X - n.X), Mathf.FloorToInt(m.Y - n.Y));
    }

    /// <summary>Kapı çerçevesi (önbellekli Rooms katmanı): duvarı kesen eşik, eşik levhaları, söveler.</summary>
    private void DrawDoorFrames(CanvasItem t, ShipDesign design)
    {
        var trim = TilePalette(design.Blueprint.Look ?? Ship?.Style ?? "").Trim;
        foreach (var s in DoorSites(design))
        {
            if (DoorGone(design, s)) continue;
            var dir = (s.B - s.A).Normalized(); var nrm = dir.Orthogonal();
            var a = s.A - dir * U * 0.06f; var b = s.B + dir * U * 0.06f;
            float th = s.Gate ? U * 0.8f : U * 0.26f;
            // eşik levhası: iki yanda açık renk basamak + sarı uyarı çentikleri (kapının yerini zeminden de okutur)
            if (!s.Gate)
            {
                t.DrawLine(s.A + dir * U * 0.04f, s.B - dir * U * 0.04f, new Color(0.24f, 0.26f, 0.31f), U * 0.52f);
                foreach (float sg in new[] { -1f, 1f })
                    for (int k = 0; k < 2; k++)
                    {
                        var q = s.A.Lerp(s.B, 0.3f + 0.4f * k) + nrm * sg * U * 0.215f;
                        t.DrawLine(q - dir * U * 0.06f, q + dir * U * 0.06f, new Color(0.95f, 0.78f, 0.2f, 0.7f), U * 0.03f);
                    }
            }
            // eşik: duvarı kesen koyu yuva
            t.DrawLine(a, b, new Color(0.03f, 0.03f, 0.04f), th);
            t.DrawLine(s.A, s.B, new Color(0.1f, 0.11f, 0.13f), th * 0.7f);
            // söveler: açık çelik blok, ırk renginde başlık
            foreach (var e in new[] { a, b })
            {
                t.DrawLine(e - dir * U * 0.06f, e + dir * U * 0.06f, new Color(0.03f, 0.03f, 0.04f), th + U * 0.12f);
                t.DrawLine(e - dir * U * 0.045f, e + dir * U * 0.045f, new Color(0.5f, 0.54f, 0.6f), th + U * 0.08f);
                t.DrawLine(e - dir * U * 0.045f, e + dir * U * 0.045f, new Color(trim, 0.95f), th * 0.35f);
            }
        }
    }

    private bool PartTrouble(int part)
    {
        if (part < 0 || Ship is null) return false;
        if (!Ship.IsPartAlive(part)) return true;
        return Ship.CrewLog is { } c && part < c.Fire.Length && c.Fire[part] > 0;
    }

    /// <summary>Kapı kanatları ve durum ışığı (canlı katman).</summary>
    private void DrawDoorLeaves(ShipDesign design, float t)
    {
        var sites = DoorSites(design);
        if (sites.Length == 0 || Ship is null) return;
        float dt = Mathf.Clamp(t - _ilifeT, 0f, 0.1f);
        var agents = Ship.Agents;
        var holes = Ship.CrewLog?.Holes;
        int idx = 0;
        foreach (var s in sites)
        {
            idx++;
            if (DoorGone(design, s) || (s.Gate && !Ship.IsPartAlive(s.Pa))) continue;
            bool near = DoorDemo && idx % 5 != 2 && (t * 0.22f + idx * 0.37f) % 1f < 0.3f;
            if (agents is not null && !Ship.Disabled)
                foreach (var ag in agents)
                    if (ag.Path is not null && (ag.Pos - s.Mid).LengthSquared() < 0.72f) { near = true; break; }
            s.Open = Mathf.MoveToward(s.Open, near ? 1f : 0f, dt * (near ? 5f : 2.6f));
            bool locked = Ship.Disabled || (!s.Gate && (PartTrouble(s.Pa) || PartTrouble(s.Pb)));
            if (DoorDemo && idx % 5 == 2) locked = true;
            if (!locked && holes is not null) foreach (var hh in holes) if ((hh - s.Mid).LengthSquared() < 1.6f) { locked = true; break; }
            var col = s.Open > 0.05f ? DoorOpen : locked ? DoorLocked : DoorClosed;

            var dir = (s.B - s.A).Normalized(); var nrm = dir.Orthogonal();
            float half = (s.B - s.A).Length() * 0.5f, th = s.Gate ? U * 0.62f : U * 0.17f;
            float len = half * (1f - 0.86f * s.Open);
            var ink = new Color(0.03f, 0.03f, 0.04f);
            var steel = locked && s.Open < 0.05f ? new Color(0.36f, 0.3f, 0.32f) : new Color(0.4f, 0.44f, 0.5f);
            // açılırken eşikte yumuşak ışık (içerisi görünür)
            if (s.Open > 0.05f) _t.DrawLine(s.A + dir * len, s.B - dir * len, new Color(col, 0.2f * s.Open), th * 0.8f);
            foreach (var (from, sg) in new[] { (s.A, 1f), (s.B, -1f) })
            {
                var tip = from + dir * sg * len;
                _t.DrawLine(from, tip, ink, th + U * 0.05f);
                _t.DrawLine(from, tip - dir * sg * U * 0.015f, steel, th);
                _t.DrawLine(from + nrm * th * 0.3f, tip + nrm * th * 0.3f - dir * sg * U * 0.015f, new Color(1, 1, 1, 0.16f), Mathf.Max(1f, th * 0.12f));   // üst pah parlaması
                // kanat boyunca durum şeridi
                if (len > U * 0.06f) _t.DrawLine(from + dir * sg * U * 0.03f, tip - dir * sg * U * 0.04f, col, Mathf.Max(1.2f, th * 0.2f));
            }
            // söve lambaları + zemine vuran renk (kapının yeri uzaktan da okunur)
            foreach (var e in new[] { s.A - dir * U * 0.06f, s.B + dir * U * 0.06f })
            {
                _t.DrawCircle(e, U * 0.055f, ink);
                _t.DrawCircle(e, U * 0.038f, col);
            }
            Glow.Disc(_t, (s.A + s.B) / 2f, U * (s.Gate ? 0.75f : 0.5f), new Color(col, 0.1f + 0.14f * s.Open));
        }
    }
}
