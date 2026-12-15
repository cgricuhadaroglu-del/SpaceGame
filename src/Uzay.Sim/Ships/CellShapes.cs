using System.Numerics;

namespace Uzay.Sim.Ships;

/// <summary>
/// Kare içine sığan gövde/zırh geometrileri (kullanıcı 15.12: "üçgen, dik üçgen vb. bir kare içine sığan farklı geometriler").
/// Gövde yerleşiminde '#' tam kare, '.' boş, 'a'..'p' biçimli karedir: dört aile × dört yön.
///   wedge (dik üçgen)  a b c d   dik köşe: sol alt, sol üst, sağ üst, sağ alt
///   tri   (ikizkenar)  e f g h   tepe: üst, sağ, alt, sol
///   bevel (pahlı kare) i j k l   kesik köşe: sağ üst, sağ alt, sol alt, sol üst
///   round (çeyrek daire) m n o p dolu köşe wedge ile aynı sırada
/// Yön dizini = saat yönünde 90° adım (parça dönüşü Rot / 90 ile aynı). Biçimli kare ızgarada tam bir karedir (kendi canı,
/// kopması, kaydı aynı); farkı: vuruş yalnız çokgenin içine isabet eder, can/kütle/fiyat alanı kadardır, komşuya yalnız
/// dolu kenarından bağlanır ve üstüne yalnız aynı biçimli zırh konur.
/// </summary>
public static class CellShapes
{
    public const char Full = '#', Empty = '.';
    public static readonly string[] Families = { "wedge", "tri", "bevel", "round" };
    public const int Count = 16;

    private static readonly Vector2[][] Polys = new Vector2[Count][];
    private static readonly float[] Areas = new float[Count];
    private static readonly int[] EdgeBits = new int[Count];

    static CellShapes()
    {
        var round = new List<Vector2> { new(0, 0) };
        for (int k = 1; k <= 6; k++) { float t = k * MathF.PI / 12f; round.Add(new(MathF.Sin(t), 1f - MathF.Cos(t))); }
        round.Add(new(0, 1));
        var bases = new[]
        {
            new Vector2[] { new(0, 0), new(1, 1), new(0, 1) },
            new Vector2[] { new(0.5f, 0), new(1, 1), new(0, 1) },
            new Vector2[] { new(0, 0), new(0.5f, 0), new(1, 0.5f), new(1, 1), new(0, 1) },
            round.ToArray(),
        };
        int[] baseEdges = { 12, 4, 15, 12 };
        for (int f = 0; f < 4; f++)
        {
            var poly = bases[f]; int e = baseEdges[f];
            for (int o = 0; o < 4; o++)
            {
                int i = f * 4 + o;
                Polys[i] = poly; EdgeBits[i] = e;
                float a = 0;
                for (int k = 0; k < poly.Length; k++) { var p = poly[k]; var q = poly[(k + 1) % poly.Length]; a += p.X * q.Y - q.X * p.Y; }
                Areas[i] = MathF.Abs(a) / 2f;
                poly = poly.Select(p => new Vector2(1f - p.Y, p.X)).ToArray(); // saat yönünde 90°
                e = ((e << 1) | (e >> 3)) & 15;
            }
        }
    }

    public static bool IsShaped(char c) => c >= 'a' && c <= 'p';
    public static bool IsCell(char c) => c == Full || IsShaped(c);
    public static int Family(char c) => (c - 'a') / 4;
    public static int Orient(char c) => (c - 'a') % 4;
    public static char Char(int family, int orient) => (char)('a' + family * 4 + (orient & 3));
    /// <summary>Aile adı + parça dönüşü (derece) → kare harfi; bilinmeyen aile tam kare.</summary>
    public static char Char(string? family, int rot)
    {
        int f = Array.IndexOf(Families, family);
        return f < 0 ? Full : Char(f, ((rot % 360 + 360) % 360) / 90);
    }

    /// <summary>Karenin alanı (tam kare 1).</summary>
    public static float Area(char c) => c == Full ? 1f : IsShaped(c) ? Areas[c - 'a'] : 0f;
    /// <summary>Komşuya bağlanan kenarlar (1 üst, 2 sağ, 4 alt, 8 sol).</summary>
    public static int Edges(char c) => c == Full ? 15 : IsShaped(c) ? EdgeBits[c - 'a'] : 0;
    /// <summary>Çokgen köşeleri, kare içi 0-1 koordinatında (y aşağı). Tam kare için dört köşe.</summary>
    public static IReadOnlyList<Vector2> Polygon(char c) => IsShaped(c) ? Polys[c - 'a'] : Square;
    private static readonly Vector2[] Square = { new(0, 0), new(1, 0), new(1, 1), new(0, 1) };

    /// <summary>Kare içi nokta (0-1) biçimin içinde mi.</summary>
    public static bool Contains(char c, float fx, float fy)
    {
        if (c == Full) return true;
        if (!IsShaped(c)) return false;
        var poly = Polys[c - 'a'];
        for (int k = 0; k < poly.Length; k++)
        {
            var p = poly[k]; var q = poly[(k + 1) % poly.Length];
            if ((q.X - p.X) * (fy - p.Y) - (q.Y - p.Y) * (fx - p.X) < -1e-5f) return false; // köşeler saat yönünde (y aşağı)
        }
        return true;
    }

    public static char Rotate(char c, int steps) => IsShaped(c) ? Char(Family(c), Orient(c) + steps) : c;
    /// <summary>Üst ↔ alt ayna (borda aynası).</summary>
    public static char FlipY(char c) => IsShaped(c) ? Char(Family(c), FlipOrient(Family(c), Orient(c), vertical: true)) : c;
    /// <summary>Sol ↔ sağ ayna (baş/kıç aynası).</summary>
    public static char FlipX(char c) => IsShaped(c) ? Char(Family(c), FlipOrient(Family(c), Orient(c), vertical: false)) : c;

    private static int FlipOrient(int family, int o, bool vertical)
    {
        if (family == 1) return vertical ? (o % 2 == 0 ? (o + 2) % 4 : o) : (o % 2 == 1 ? (o + 2) % 4 : o); // tepe yönü
        // köşe aileleri: 0 sol alt, 1 sol üst, 2 sağ üst, 3 sağ alt (bevel'de kesik köşe 2,3,0,1 ama eşleme aynı)
        return vertical ? o ^ 1 : 3 - o;
    }

    /// <summary>Biçimli parçanın dönüşünün aynası (derece).</summary>
    public static int FlipRot(string family, int rot, bool vertical)
    {
        int f = Array.IndexOf(Families, family);
        return f < 0 ? rot : FlipOrient(f, ((rot % 360 + 360) % 360) / 90, vertical) * 90;
    }

    /// <summary>Biçimli parça kimlikleri → aile (katalog yüklenirken dolar; ayna araçları katalogsuz çalışır).</summary>
    public static readonly System.Collections.Concurrent.ConcurrentDictionary<string, string> PartFamily = new();
}
