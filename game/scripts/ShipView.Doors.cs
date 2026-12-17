using System.Collections.Generic;
using Godot;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using NVec = System.Numerics.Vector2;

namespace Uzay.Game;

/// <summary>Kapılar tayfanın kullandığı geçişleri ve oda tehlikelerini gösterir.</summary>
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

    private static readonly Color DoorClosed = new("70d7ff");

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
            DeckHatch.Draw(_t, (s.A + s.B) * .5f, (s.B - s.A).Angle(),
                U * (s.Gate ? .96f : DeckHatch.Width), s.Open, locked, DoorClosed, s.Gate);
        }
    }
}
