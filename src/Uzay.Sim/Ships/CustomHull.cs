using Uzay.Sim.Data;

namespace Uzay.Sim.Ships;

/// <summary>
/// Serbest gövde çizimi (Cosmoteer kararı C13, görev 653-668). Oyuncu bir şablon gövdeden başlar ve hücre ekleyip
/// çıkararak kendi şeklini çizer. Kurallar özgür ama sınırsız değil:
/// hücre sayısı 4 ile 520 arasında, en çok 56×40 (14.12: sınırlar şablondan ayrıldı),
/// tek parça (4-komşu bağlı). Değerler hücre oranıyla ölçeklenir; fiyat %15 ısmarlama farkı alır.
/// Kademe, teknoloji kilidi ve tersane sınıfı şablon gövdeden gelir (boyut sınıfı yeni hücre sayısından).
/// Bilinen sınır: sprite gövdeler oyma ile kesilemez; çizilmiş gövde sprite yerine karo (düz/köşe/kenar) ile çizilir.
/// </summary>
public static class CustomHull
{
    public const float Premium = 1.15f;
    /// <summary>Kare kare gemi (kullanıcı 14.12 19:02Z: "her bir kare kullanıcı kontrolünde"): sınırlar şablona bağlı değil.
    /// Şablon yalnız başlangıç biçimi ve hücre başına değerleri (can, kütle bütçesi, fiyat) verir; büyüklüğü para ve tersane sınıfı sınırlar.</summary>
    public const int MaxCellCount = 520, MinCellCount = 4, MaxSpanW = 56, MaxSpanH = 40, Pad = 4;

    public static int Cells(string[] shape) => shape.Sum(r => r.Count(CellShapes.IsCell));
    public static float Area(string[] shape) => shape.Sum(r => r.Sum(CellShapes.Area));
    public static char At(string[] shape, int x, int y) => y >= 0 && y < shape.Length && x >= 0 && x < shape[y].Length ? shape[y][x] : '.';
    public static int Width(string[] shape) => shape.Length == 0 ? 0 : shape.Max(r => r.Length);

    public static bool Filled(string[] shape, int x, int y) => y >= 0 && y < shape.Length && x >= 0 && x < shape[y].Length && shape[y][x] != '.';

    public static int MaxWidth(HullDef t) => Math.Max(MaxSpanW, t.Width);
    public static int MaxHeight(HullDef t) => Math.Max(MaxSpanH, t.Height);
    public static int MaxCells(HullDef t) => Math.Max(MaxCellCount, t.Cells);
    public static int MinCells(HullDef t) => MinCellCount;
    /// <summary>Bir karenin fiyatı (şablonun hücre başı fiyatı + ısmarlama farkı).</summary>
    public static float CellPrice(HullDef t) => t.Price * Premium / Math.Max(1, t.Cells);

    /// <summary>Kurala uymayan ilk durumun strings.csv anahtarı; uygunsa null.</summary>
    public static string? Check(HullDef template, string[] shape)
    {
        if (shape.Any(r => r.Any(c => c != '.' && !CellShapes.IsCell(c)))) return "SHAPE_ERR_CHARS";
        var (t, _, _) = Trim(shape);
        int cells = Cells(t);
        if (cells < MinCells(template)) return "SHAPE_ERR_SMALL";
        if (cells > MaxCells(template)) return "SHAPE_ERR_BIG";
        if (Width(t) > MaxWidth(template) || t.Length > MaxHeight(template)) return "SHAPE_ERR_SPAN";
        if (!Connected(t)) return "SHAPE_ERR_SPLIT";
        return null;
    }

    public static bool Connected(string[] shape)
    {
        int total = Cells(shape);
        if (total == 0) return false;
        int sy = Array.FindIndex(shape, r => r.Any(CellShapes.IsCell));
        int sx = Array.FindIndex(shape[sy].ToCharArray(), CellShapes.IsCell);
        var seen = new HashSet<(int, int)> { (sx, sy) };
        var q = new Queue<(int, int)>();
        q.Enqueue((sx, sy));
        while (q.Count > 0)
        {
            var (x, y) = q.Dequeue();
            for (int s = 0; s < 4; s++)
            {
                if (!Joined(shape, x, y, s)) continue;
                int nx = x + (s == 1 ? 1 : s == 3 ? -1 : 0), ny = y + (s == 2 ? 1 : s == 0 ? -1 : 0);
                if (seen.Add((nx, ny))) q.Enqueue((nx, ny));
            }
        }
        return seen.Count == total;
    }

    /// <summary>Kare, <paramref name="side"/> yönündeki (0 üst, 1 sağ, 2 alt, 3 sol) komşusuna dolu kenarla bağlı mı.</summary>
    public static bool Joined(string[] shape, int x, int y, int side)
    {
        int nx = x + (side == 1 ? 1 : side == 3 ? -1 : 0), ny = y + (side == 2 ? 1 : side == 0 ? -1 : 0);
        return (CellShapes.Edges(At(shape, x, y)) & (1 << side)) != 0 && (CellShapes.Edges(At(shape, nx, ny)) & (1 << ((side + 2) & 3))) != 0;
    }

    /// <summary>Şablondan türetilmiş gövde (Id aynı kalır: kilit, kademe, sanat dışı her şey şablondan).</summary>
    public static HullDef Make(HullDef template, string[] shape)
    {
        var (t, _, _) = Trim(shape);
        int w = Width(t);
        var layout = t.Select(r => r.PadRight(w, '.')).ToArray();
        float r = Area(layout) / Math.Max(1, template.Cells); // biçimli kare alanı kadar sayılır
        return template with
        {
            Layout = layout, Custom = true,
            Mass = template.Mass * r, Hp = template.Hp * r, MassLimit = template.MassLimit * r, Cargo = template.Cargo * r,
            ManeuverThrust = template.ManeuverThrust * r, Torque = template.Torque * r, Price = template.Price * r * Premium,
        };
    }

    /// <summary>Boş kenar satır/sütunlarını atar; (yeni şekil, kesilen sol sütun, kesilen üst satır).</summary>
    public static (string[] Shape, int Dx, int Dy) Trim(string[] shape)
    {
        static bool Any(string r) => r.Any(CellShapes.IsCell);
        int top = Array.FindIndex(shape, Any);
        if (top < 0) return (Array.Empty<string>(), 0, 0);
        int bottom = Array.FindLastIndex(shape, Any);
        int left = shape.Where(Any).Min(r => Array.FindIndex(r.ToCharArray(), CellShapes.IsCell));
        int right = shape.Where(Any).Max(r => Array.FindLastIndex(r.ToCharArray(), CellShapes.IsCell));
        var res = new string[bottom - top + 1];
        for (int y = top; y <= bottom; y++)
        {
            var row = shape[y].PadRight(right + 1, '.');
            res[y - top] = row.Substring(left, right - left + 1);
        }
        return (res, left, top);
    }

    /// <summary>Çizim tuvali: şekil her yandan <see cref="Pad"/> hücre boşlukla çevrilir (parçalar da kaydırılmalı).</summary>
    public static string[] Padded(string[] shape)
    {
        int w = Width(shape) + Pad * 2;
        var res = new List<string>();
        for (int i = 0; i < Pad; i++) res.Add(new string('.', w));
        foreach (var r in shape) res.Add(new string('.', Pad) + r.PadRight(w - Pad * 2, '.') + new string('.', Pad));
        for (int i = 0; i < Pad; i++) res.Add(new string('.', w));
        return res.ToArray();
    }

    /// <summary>Hücreyi aç/kapat (tuvalin içinde). Değişen yeni dizi döner.</summary>
    public static string[] Set(string[] shape, int x, int y, bool on) => Set(shape, x, y, on ? '#' : '.');

    /// <summary>Kareye harf yazar ('#' tam, '.' boş, 'a'..'p' biçimli).</summary>
    public static string[] Set(string[] shape, int x, int y, char ch)
    {
        if (y < 0 || y >= shape.Length || x < 0) return shape;
        var res = (string[])shape.Clone();
        var row = res[y].PadRight(x + 1, '.').ToCharArray();
        row[x] = ch;
        res[y] = new string(row);
        return res;
    }

    /// <summary>
    /// Tuvaldeki şekli ve parçaları kaydedilebilir hale getirir: boş kenarlar kesilir, parçalar aynı miktar kaydırılır.
    /// </summary>
    public static (string[] Shape, List<PartPlacement> Parts) Normalize(string[] canvas, IEnumerable<PartPlacement> parts)
    {
        var (t, dx, dy) = Trim(canvas);
        return (t, parts.Select(p => p with { X = p.X - dx, Y = p.Y - dy }).ToList());
    }

    /// <summary>Şablonun gerçek gövdesi: geçerli çizilmiş şekil varsa ondan türetilmiş gövde, yoksa katalog gövdesi.</summary>
    public static HullDef? Resolve(GameCatalog cat, Blueprint bp)
    {
        if (!cat.Hulls.TryGetValue(bp.Hull, out var hull)) return null;
        return bp.Shape is { Length: > 0 } s && Check(hull, s) is null ? Make(hull, s) : hull;
    }

    /// <summary>Şablon gövdenin şekli (çizime başlangıç).</summary>
    public static string[] FromTemplate(HullDef t) => t.Layout.Select(r => new string(r.Select(c => c == '.' ? '.' : CellShapes.IsShaped(c) ? c : '#').ToArray()).PadRight(t.Width, '.')).ToArray();

    /// <summary>Karo türü (çizim): komşulara göre 0 iç, 1 kenar, 2 dış köşe. Köşe yönü için açık kenar bitleri (1 üst, 2 sağ, 4 alt, 8 sol).</summary>
    public static int OpenEdges(string[] shape, int x, int y) =>
        (Joined(shape, x, y, 0) ? 0 : 1) | (Joined(shape, x, y, 1) ? 0 : 2) | (Joined(shape, x, y, 2) ? 0 : 4) | (Joined(shape, x, y, 3) ? 0 : 8);
}
