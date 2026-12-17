namespace Uzay.Sim.Data;

/// <summary>
/// Gövde kaydı. Dosya: game/data/hulls/&lt;id&gt;.json.
/// <see cref="Layout"/>: satır satır yerleşim ızgarası; '#' parça takılabilir hücre, '.' boş.
/// Burun SAĞDADIR (+X ileri), satır 0 en üst (Godot gibi +Y aşağı).
/// </summary>
public sealed record HullDef
{
    // Editor snapshots hold the current layer data without changing the catalog.
    [System.Text.Json.Serialization.JsonIgnore] public DeckPlan? DraftDeck { get; init; }
    public required string Id { get; init; }
    /// <summary>Teknoloji kademesi 1-5.</summary>
    public int Tier { get; init; } = 1;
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
    /// <summary>Oyuncunun çizdiği gövde (Cosmoteer C13): şablon gövdeden türetilir, sprite yerine karo ile çizilir.</summary>
    public bool Custom { get; init; }

    public int Width
    {
        get
        {
            int width = 0;
            foreach (string row in Layout) width = Math.Max(width, row.Length);
            return width;
        }
    }
    public int Height => Layout.Length;
    /// <summary>Dolu hücre sayısı (docs/gemi-olcegi.md).</summary>
    public int Cells
    {
        get
        {
            int cells = 0;
            foreach (string row in Layout) cells += row.Length - row.AsSpan().Count('.');
            return cells;
        }
    }
    /// <summary>Boyut sınıfı 0 S, 1 M, 2 L, 3 XL, 4 XXL (hücre: 30 / 60 / 100 / 200).</summary>
    public int SizeClass => Cells switch { < 30 => 0, < 60 => 1, < 100 => 2, < 200 => 3, _ => 4 };

    /// <summary>Karenin harfi: '#' tam, '.' boş (ya da ızgara dışı), 'a'..'p' biçimli (<see cref="Ships.CellShapes"/>).</summary>
    public char CellAt(int x, int y) => y >= 0 && y < Layout.Length && x >= 0 && x < Layout[y].Length ? Layout[y][x] : '.';
    public bool IsCell(int x, int y) => CellAt(x, y) != '.';
    /// <summary>Kare alanları toplamı: biçimli kare alanı kadar sayılır (can, kütle, fiyat bununla ölçeklenir).</summary>
    public float Area => Layout.Sum(r => r.Sum(Ships.CellShapes.Area));
    public bool HasShapes => Layout.Any(r => r.Any(Ships.CellShapes.IsShaped));
    /// <summary>Izgara noktasında (hücre birimi) gövde var mı: biçimli karede yalnız çokgenin içi.</summary>
    public bool Solid(System.Numerics.Vector2 c)
    {
        int x = (int)MathF.Floor(c.X), y = (int)MathF.Floor(c.Y);
        char ch = CellAt(x, y);
        return ch == '#' || ch != '.' && Ships.CellShapes.Contains(ch, c.X - x, c.Y - y);
    }

    /// <summary>Parça takılabilir tam kare ('#'). Biçimli kareye yalnız aynı biçimli zırh konur.</summary>
    public bool IsMountCell(int x, int y) =>
        y >= 0 && y < Layout.Length && x >= 0 && x < Layout[y].Length && Layout[y][x] == '#';

    public int MountCellCount => Layout.Sum(r => r.Count(c => c == '#'));
}
