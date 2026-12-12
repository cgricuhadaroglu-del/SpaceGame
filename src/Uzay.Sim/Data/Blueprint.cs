namespace Uzay.Sim.Data;

/// <summary>
/// Gemi şablonu: gövde + yerleştirilmiş parçalar. Editör bunu JSON olarak kaydeder.
/// Dosya: game/data/ships/&lt;id&gt;.json (hazır şablonlar).
/// </summary>
public sealed record Blueprint
{
    public required string Id { get; init; }
    /// <summary>strings.csv anahtarı (ör. SHIP_LIGHT_SCOUT).</summary>
    public string NameKey { get; init; } = "";
    public required string Hull { get; init; }
    public List<PartPlacement> Parts { get; init; } = new();
}

/// <param name="Part">Parça kimliği.</param>
/// <param name="X">Sol üst hücre sütunu (gövde ızgarasında).</param>
/// <param name="Y">Sol üst hücre satırı.</param>
/// <param name="Rot">Saat yönünde 0, 90, 180, 270 derece.</param>
public sealed record PartPlacement(string Part, int X, int Y, int Rot = 0);
