namespace Uzay.Sim.Data;

/// <summary>
/// Gövde kaydı. Dosya: game/data/hulls/&lt;id&gt;.json.
/// <see cref="Layout"/>: satır satır yerleşim ızgarası; '#' parça takılabilir hücre, '.' boş.
/// Burun SAĞDADIR (+X ileri), satır 0 en üst (Godot gibi +Y aşağı).
/// </summary>
public sealed record HullDef
{
    public required string Id { get; init; }
    public float Mass { get; init; }
    public float Hp { get; init; }
    /// <summary>Kütle bütçesi: gövde + parçalar bunu aşamaz (karar 65).</summary>
    public float MassLimit { get; init; }
    public float ManeuverThrust { get; init; }
    public float Torque { get; init; }
    /// <summary>Gövdenin kendi küçük ambarı (kargo bölmesi olmadan da biraz kazılabilsin).</summary>
    public float Cargo { get; init; }
    public float Price { get; init; }
    /// <summary>Yalnız NPC gövdesi (ör. korsan yuvası): atölyede seçilemez.</summary>
    public bool NpcOnly { get; init; }
    public required string[] Layout { get; init; }

    public int Width => Layout.Length == 0 ? 0 : Layout.Max(r => r.Length);
    public int Height => Layout.Length;

    public bool IsMountCell(int x, int y) =>
        y >= 0 && y < Layout.Length && x >= 0 && x < Layout[y].Length && Layout[y][x] == '#';

    public int MountCellCount => Layout.Sum(r => r.Count(c => c == '#'));
}
