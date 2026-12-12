namespace Uzay.Sim.Data;

public enum PartCategory
{
    Reactor,
    Engine,
    Weapon,
    Turret,
    Shield,
    Armor,
    Cargo,
    MiningLaser,
    Bridge,
}

/// <summary>
/// Tek parça veri kaydı (karar 303). Dosya: game/data/parts/&lt;id&gt;.json.
/// Birimler: kütle ton, itki kN benzeri soyut birim, enerji soyut birim.
/// Boyut hücre cinsinden (1 hücre = 1 dünya birimi).
/// </summary>
public sealed record PartDef
{
    public required string Id { get; init; }
    public required PartCategory Category { get; init; }
    public int Width { get; init; } = 1;
    public int Height { get; init; } = 1;
    public float Mass { get; init; }
    public float Hp { get; init; }
    public float PowerOutput { get; init; }
    public float PowerDraw { get; init; }
    /// <summary>Ana (ileri) itki. Yalnız motorlar.</summary>
    public float Thrust { get; init; }
    /// <summary>Manevra itkisi: geri, yana kayma.</summary>
    public float ManeuverThrust { get; init; }
    /// <summary>Dönüş torku (jiroskop, manevra iticileri).</summary>
    public float Torque { get; init; }
    public float Cargo { get; init; }
    public string[] Tags { get; init; } = Array.Empty<string>();
}
