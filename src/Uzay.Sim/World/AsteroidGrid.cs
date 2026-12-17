namespace Uzay.Sim.World;

/// <summary>
/// Sabit kaya hücreleri. Kazı ve yenilenme miktarı aynı haritanın kaç hücresinin
/// kaldığını belirler. Galaksi üretimi, menzil ve kayıt biçimi değişmez.
/// </summary>
public static class AsteroidGrid
{
    public const int Size = 7;
    public readonly record struct Cell(int X, int Y, bool Deposit, float Light);

    // + aydınlık yüz, # ana kütle, - gölge, V damar, P cevher cebi, . boşluk
    private static readonly Cell[][] Layouts =
    [
        Read("..++...", ".++V+#.", "++#VV##", "+#PV#--", "##VV.-.", ".#V#--.", "...--.."),
        Read(".++....", ".+V++..", "++VV#--", "P#.VV#-", "V##V#..", ".VV#--.", ".#-..-."),
        Read("...++#.", ".++V+#.", "+#VV.#-", "+VVV##-", ".#PVVV-", "..#-.#.", "...--.."),
        Read("..++...", "+++#.#.", "+PVV+#-", "##.VV#-", ".#+#V#-", ".#..V-.", "....-..")
    ];

    // Her hücre kendinden önce eklenen bir komşuya bağlıdır. Dıştan kazıldığında
    // son kareye kadar hiçbir parça boşlukta asılı kalmaz.
    private static Cell[] Read(params string[] rows)
    {
        var order = new List<Cell>();
        var frontier = new Queue<(int X, int Y)>();
        var used = new bool[Size, Size];
        void Add(int x, int y)
        {
            if ((uint)x >= Size || (uint)y >= Size || used[x, y] || rows[y][x] == '.') return;
            used[x, y] = true;
            frontier.Enqueue((x, y));
        }
        Add(Size / 2, Size / 2);
        while (frontier.TryDequeue(out var p))
        {
            char key = rows[p.Y][p.X];
            float light = key switch
            {
                '+' => 1.18f, '#' => .91f, '-' => .58f, 'V' => 1f, 'P' => .73f,
                _ => throw new InvalidDataException("Invalid asteroid cell")
            };
            order.Add(new(p.X - Size / 2, p.Y - Size / 2, key is 'V' or 'P', light));
            Add(p.X, p.Y - 1);
            Add(p.X + 1, p.Y);
            Add(p.X, p.Y + 1);
            Add(p.X - 1, p.Y);
        }
        if (order.Count != rows.Sum(row => row.Count(key => key != '.')))
            throw new InvalidDataException("Disconnected asteroid layout");
        return order.ToArray();
    }

    private static ReadOnlySpan<Cell> Full(Asteroid rock)
    {
        uint key = unchecked((uint)rock.Id * 2654435761u + (uint)rock.Variant);
        return Layouts[key % (uint)Layouts.Length];
    }

    // The beam, the final cell and the ejected material use the same anchor.
    public static System.Numerics.Vector2 Contact(Asteroid rock, ReadOnlySpan<Cell> cells)
    {
        if (cells.IsEmpty) return rock.Position;
        var face = cells[^1];
        return rock.Position + new System.Numerics.Vector2(face.X, face.Y) * (2 * rock.Radius / Size);
    }

    public static float Progress(Asteroid rock)
    {
        if (rock.Good == "gas" || rock.StartAmount <= 0 || rock.Amount <= 0 || rock.Amount >= rock.StartAmount) return 0;
        double remaining = (double)rock.Amount * Full(rock).Length / rock.StartAmount;
        return (float)(Math.Ceiling(remaining) - remaining);
    }

    public static ReadOnlySpan<Cell> Remaining(Asteroid rock)
    {
        if (rock.Good == "gas" || !(rock.Amount > 0)) return [];
        var layout = Full(rock);
        if (!(rock.StartAmount > rock.Amount)) return layout;
        int count = (int)Math.Ceiling((double)rock.Amount * layout.Length / rock.StartAmount);
        return layout.Slice(0, Math.Clamp(count, 1, layout.Length));
    }
}
