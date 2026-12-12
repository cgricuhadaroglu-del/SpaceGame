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

    public float PowerBalance => PowerOutput - PowerDraw;
}

public sealed class ShipDesign
{
    public ShipDesign(Blueprint blueprint, HullDef hull, IReadOnlyList<PlacedPart> parts, ShipStats stats)
    {
        Blueprint = blueprint;
        Hull = hull;
        Parts = parts;
        Stats = stats;
    }

    public Blueprint Blueprint { get; }
    public HullDef Hull { get; }
    public IReadOnlyList<PlacedPart> Parts { get; }
    public ShipStats Stats { get; }

    /// <summary>Hücre koordinatını gemi yerel koordinatına çevirir (kütle merkezi = 0,0).</summary>
    public Vector2 CellToLocal(Vector2 cell) =>
        cell - new Vector2(Hull.Width / 2f, Hull.Height / 2f) - Stats.CenterOfMass;
}
