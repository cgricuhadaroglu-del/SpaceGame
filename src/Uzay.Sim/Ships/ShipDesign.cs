using System.Numerics;
using Uzay.Sim.Data;

namespace Uzay.Sim.Ships;

/// <summary>Gövdeye yerleştirilmiş bir parça (hücreler döndürme sonrası).</summary>
public sealed record PlacedPart(PartDef Def, int X, int Y, int Rot, int W, int H)
{
    /// <summary>Hücre koordinatında merkez (sol üst köşe 0,0).</summary>
    public Vector2 CellCenter => new(X + W / 2f, Y + H / 2f);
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

    public float PowerBalance => PowerOutput - PowerDraw;
}

public sealed class ShipDesign
{
    private readonly int[,] _occupancy;

    public ShipDesign(Blueprint blueprint, HullDef hull, IReadOnlyList<PlacedPart> parts, ShipStats stats)
    {
        Blueprint = blueprint;
        Hull = hull;
        Parts = parts;
        Stats = stats;

        _occupancy = new int[hull.Width, hull.Height];
        for (int x = 0; x < hull.Width; x++)
            for (int y = 0; y < hull.Height; y++)
                _occupancy[x, y] = -1;
        for (int i = 0; i < parts.Count; i++)
        {
            var p = parts[i];
            for (int x = p.X; x < p.X + p.W; x++)
                for (int y = p.Y; y < p.Y + p.H; y++)
                    _occupancy[x, y] = i;
        }
        Radius = new Vector2(hull.Width, hull.Height).Length() / 2f + Stats.CenterOfMass.Length();
    }

    /// <summary>Kütle merkezinden en uzak noktanın yaklaşık uzaklığı (kaba çarpışma testi).</summary>
    public float Radius { get; }

    public Blueprint Blueprint { get; }
    public HullDef Hull { get; }
    public IReadOnlyList<PlacedPart> Parts { get; }
    public ShipStats Stats { get; }

    /// <summary>Hücre koordinatını gemi yerel koordinatına çevirir (kütle merkezi = 0,0).</summary>
    public Vector2 CellToLocal(Vector2 cell) =>
        cell - new Vector2(Hull.Width / 2f, Hull.Height / 2f) - Stats.CenterOfMass;

    public Vector2 LocalToCell(Vector2 local) =>
        local + Stats.CenterOfMass + new Vector2(Hull.Width / 2f, Hull.Height / 2f);

    /// <summary>Yerel noktadaki hücre: gövde dışıysa false; parça varsa partIndex ≥ 0.</summary>
    public bool TryGetCell(Vector2 local, out int x, out int y, out int partIndex)
    {
        var c = LocalToCell(local);
        x = (int)MathF.Floor(c.X);
        y = (int)MathF.Floor(c.Y);
        partIndex = -1;
        if (!Hull.IsMountCell(x, y)) return false;
        partIndex = _occupancy[x, y];
        return true;
    }

    /// <summary>Parçanın merkezi, gemi yerel koordinatında.</summary>
    public Vector2 PartCenterLocal(int i) => CellToLocal(Parts[i].CellCenter);
}
