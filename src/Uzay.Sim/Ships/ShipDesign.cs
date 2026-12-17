using System.Numerics;
using Uzay.Sim.Data;

namespace Uzay.Sim.Ships;

/// <summary>Eksene hizalı dikdörtgen (gövde ızgarası koordinatında, hücre birimi).</summary>
public readonly record struct RectF(float X, float Y, float W, float H)
{
    public float Right => X + W;
    public float Bottom => Y + H;
    public Vector2 Center => new(X + W / 2f, Y + H / 2f);

    public static RectF FromCenter(Vector2 c, float w, float h) => new(c.X - w / 2f, c.Y - h / 2f, w, h);

    public bool Contains(Vector2 p) => p.X >= X && p.X < Right && p.Y >= Y && p.Y < Bottom;

    public float OverlapArea(RectF o)
    {
        float w = MathF.Min(Right, o.Right) - MathF.Max(X, o.X);
        float h = MathF.Min(Bottom, o.Bottom) - MathF.Max(Y, o.Y);
        return w > 0 && h > 0 ? w * h : 0f;
    }
}

/// <summary>Gövdeye yerleştirilmiş bir parça. Konum serbest (ondalıklı), merkez gövde ızgarası koordinatında.</summary>
public sealed record PlacedPart(PartDef Def, float CX, float CY, int Rot, float W, float H)
{
    public Vector2 CellCenter => new(CX, CY);
    public RectF Rect => RectF.FromCenter(CellCenter, W, H);

    /// <summary>Biçimli zırhın kare harfi (dönüşe göre); sıradan parçada '#'.</summary>
    public char ShapeChar => Def.Shape is null ? CellShapes.Full : CellShapes.Char(Def.Shape, Rot);
    /// <summary>Izgara noktası parçanın içinde mi (biçimli zırhta yalnız çokgen).</summary>
    public bool Hit(Vector2 c) => Rect.Contains(c) && (Def.Shape is null || CellShapes.Contains(ShapeChar, c.X - (CX - 0.5f), c.Y - (CY - 0.5f)));

    public static (float w, float h) Footprint(PartDef def, int rot) =>
        rot is 90 or 270 ? (def.Height, def.Width) : (def.Width, def.Height);
}

/// <summary>Gemi kurulumundan çıkan toplam değerler. Uçuş bunlardan hesaplanır.</summary>
public sealed record ShipStats
{
    public float Mass { get; init; }
    public float MassLimit { get; init; }
    /// <summary>Kütle merkezi, gövde ızgarasının merkezine göre (dünya birimi).</summary>
    public Vector2 CenterOfMass { get; init; }
    /// <summary>Eylemsizlik momenti (kütle merkezi etrafında).</summary>
    public float Inertia { get; init; }
    public float MainThrust { get; init; }
    public float ManeuverThrust { get; init; }
    public float Torque { get; init; }
    public float PowerOutput { get; init; }
    public float PowerDraw { get; init; }
    public float Cargo { get; init; }
    public float Hp { get; init; }
    public float ShieldCapacity { get; init; }
    public float ShieldRegen { get; init; }
    /// <summary>Saniyedeki toplam silah hasarı (çarpansız).</summary>
    public float Dps { get; init; }

    public float PowerBalance => PowerOutput - PowerDraw;
}

public sealed class ShipDesign
{
    // The build snapshot shares these dimensions across all muzzle and hit queries.
    // Keep the two coordinate additions separate to preserve boundary rounding.
    private readonly Vector2 _halfExtent;

    public ShipDesign(Blueprint blueprint, HullDef hull, IReadOnlyList<PlacedPart> parts, ShipStats stats)
    {
        Blueprint = blueprint;
        Hull = hull;
        SizeClass = hull.SizeClass;
        Parts = parts;
        Stats = stats;

        // Kaba yarıçap: gövde köşeleri ve taşan parçalar dahil
        var dimensions = new Vector2(hull.Width, hull.Height);
        _halfExtent = dimensions / 2f;
        float r = dimensions.Length() / 2f;
        var guns = new List<int>();
        for (int i = 0; i < parts.Count; i++)
        {
            var p = parts[i];
            if (p.Def.IsGun && !p.Def.HasTag("pd")) guns.Add(i);
            CrewRequired += World.Crew.Needed(p.Def);
            var rc = p.Rect;
            foreach (var corner in new[] { new Vector2(rc.X, rc.Y), new Vector2(rc.Right, rc.Y), new Vector2(rc.X, rc.Bottom), new Vector2(rc.Right, rc.Bottom) })
                r = MathF.Max(r, (corner - _halfExtent).Length());
        }
        PrimaryGuns = guns.ToArray();
        Radius = r + Stats.CenterOfMass.Length();
    }

    public Blueprint Blueprint { get; }
    public HullDef Hull { get; }
    internal int SizeClass { get; }
    internal int CrewRequired { get; }
    internal int[] PrimaryGuns { get; }
    public IReadOnlyList<PlacedPart> Parts { get; }
    public ShipStats Stats { get; }

    /// <summary>Kütle merkezinden en uzak noktanın yaklaşık uzaklığı (kaba çarpışma testi).</summary>
    public float Radius { get; }

    /// <summary>Hücre koordinatını gemi yerel koordinatına çevirir (kütle merkezi = 0,0).</summary>
    public Vector2 CellToLocal(Vector2 cell) =>
        cell - _halfExtent - Stats.CenterOfMass;

    public Vector2 LocalToCell(Vector2 local) =>
        local + Stats.CenterOfMass + _halfExtent;

    /// <summary>
    /// Yerel noktada gemi var mı? Önce parçalar (üstteki önce), sonra gövde hücreleri.
    /// partIndex: vurulan parça, gövdeyse -1.
    /// </summary>
    public bool TryHit(Vector2 local, out int partIndex)
    {
        var c = LocalToCell(local);
        for (int i = Parts.Count - 1; i >= 0; i--)
            if (Parts[i].Hit(c)) { partIndex = i; return true; }
        partIndex = -1;
        return Hull.Solid(c);
    }

    /// <summary>Parçanın merkezi, gemi yerel koordinatında.</summary>
    public Vector2 PartCenterLocal(int i) => CellToLocal(Parts[i].CellCenter);
}
