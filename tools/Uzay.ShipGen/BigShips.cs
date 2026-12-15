namespace Uzay.ShipGen;

/// <summary>
/// Elle çizilmiş büyük gemiler (v0.69): firkateyn (2), kruvazör (3), savaş gemisi (4), dretnot (5).
/// Küçük sınıflardaki <see cref="Silhouette"/>.Hand yöntemiyle aynı işaretler ('#' düz kare, 'o' ırkın biçimine dönen köşe, '.' boş),
/// iki kolaylıkla: (1) simetrik ırklarda yalnız ÜST YARI yazılır (ilk satır dış kenar, son satır eksene bitişik), alt yarı aynalanır;
/// böylece boy hep çift olur (2×2 parça eksene oturur). (2) satırlar sağdan '.' ile kendiliğinden doldurulur.
/// Çapalar (elle yerleşim): gövde satırlarındaki harf/rakam = o parçanın SOL ÜST karesi (gövde karesi sayılır; 'o' ve '#' dışındaki
/// her işaret). Simetrik gemide eşi eksenin karşısına kendiliğinden konur. <c>Axis</c> satırındaki harf = tam eksene ortalanan parça
/// (sol kenarı o sütunda; boyu çift olmalı). Açıklama "harf=parça" çiftleri, sonda '^' = 90° dönük. Çapalanmayan her şey
/// (kalan donanım, koridor, zırh, radyatör) <see cref="Fitter"/> ile otomatik ve simetrik gelir; çapalanan parça sayısı donanım
/// tablosundan (<see cref="Kits"/>) düşülür (yaşam odası ve Sayıcı köprü düğümü dahil).
/// Aile benzerliği: her ırkın büyük gemisi korvetindeki imzayı büyütür (aşağıda ırk başlıkları).
/// </summary>
public static class BigShips
{
    public sealed record Def(bool Mirror, string[] Rows, string Axis = "", string Legend = "");

    public static bool Has(string key) => All.ContainsKey(key);

    /// <summary>Tam ızgara: '#', 'o', '.' (çapalar '#' olur).</summary>
    public static string[] Shape(string key)
    {
        var d = All[key];
        return Full(d).Select(r => new string(r.Select(c => c is '.' or 'o' ? c : '#').ToArray())).ToArray();
    }

    /// <summary>Çapalar: (parça, sol üst x, sol üst y, dönüş). Eksen parçaları ve aynalar dahil.</summary>
    public static List<(string Id, int X, int Y, int Rot)> Anchors(string key, Func<string, int, (int w, int h)> size)
    {
        var d = All[key];
        var list = new List<(string, int, int, int)>();
        if (d.Legend.Length == 0) return list;
        var map = d.Legend.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToDictionary(t => t[0], t => t[2..]);
        int len = d.Rows.Max(r => r.Length), hh = d.Rows.Length, H = d.Mirror ? hh * 2 : hh;
        for (int y = 0; y < hh; y++)
            for (int x = 0; x < d.Rows[y].Length; x++)
            {
                if (!map.TryGetValue(d.Rows[y][x], out var raw)) continue;
                int rot = raw.EndsWith('^') ? 90 : 0; string id = raw.TrimEnd('^');
                var (_, h) = size(id, rot);
                list.Add((id, x, y, rot));
                if (!d.Mirror) continue;
                if (y + h > hh) throw new InvalidOperationException($"{key}: {id} ({x},{y}) ekseni aşıyor; Axis satırına yaz");
                list.Add((id, x, H - y - h, rot));
            }
        for (int x = 0; x < d.Axis.Length; x++)
        {
            if (!map.TryGetValue(d.Axis[x], out var raw)) continue;
            int rot = raw.EndsWith('^') ? 90 : 0; string id = raw.TrimEnd('^');
            var (_, h) = size(id, rot);
            if ((H - h) % 2 != 0) throw new InvalidOperationException($"{key}: {id} eksene oturmuyor (boy {h}, gövde {H})");
            list.Add((id, x, (H - h) / 2, rot));
        }
        return list;
    }

    static string[] Full(Def d)
    {
        int len = d.Rows.Max(r => r.Length);
        var top = d.Rows.Select(r => r.PadRight(len, '.')).ToList();
        if (d.Mirror) top.AddRange(Enumerable.Reverse(top).ToList());
        return top.ToArray();
    }

    static readonly Dictionary<string, Def> All = new()
    {
        // ================= KEHRİBAR: çekiç. Tam enli motor kuleleri, bel çentiği, yan silah çıkıntıları, kama burun =================
        // Firkateyn "Çekiç": korvetin uzunu; burunda ikinci, küçük çekiç başı; kıç ortasında motor yarığı
        ["kehribar/2"] = new(true, new[]
        {
            "o##...o##o",
            "###..o###..o#o",
            "###############o",
            ".###############",
        }),
        // Kruvazör "Örs": iki motor kulesi, büyük yan batarya çıkıntısı, ön omuz, basamaklı kama
        ["kehribar/3"] = new(true, new[]
        {
            "o##....o###o",
            "###....#####.o##o",
            "###.o##############o",
            "####################o",
            "..###################",
        }),
        // Savaş gemisi "Kale": geniş orta hisar, iki kat çıkıntı, çatal koçbaşı (eksende kuşatma topu yarığı)
        ["kehribar/4"] = new(true, new[]
        {
            "o###......o####o",
            "####......######....o##o",
            "####..o#..######..o#####o",
            "####.o####################o",
            "#########################S###o",
            "..#############################o",
            "..##########################",
        }, Legend: "S=siege_cannon"),
        // Dretnot "Dökümhane": tarak gibi üç çift çıkıntı (yük gemisinin omurgası), basamaklı motor koyu, çatal koçbaşı
        ["kehribar/5"] = new(true, new[]
        {
            "#####......o###o....o###o",
            "#####......#####....#####....o##o",
            "#####..o#..#####....#####...o####o",
            "#####.o##########################o",
            "#################################S###o",
            "..###################################",
            "..#################################",
            "....##############################",
        }, Legend: "S=siege_cannon"),

        // ================= MAVİ: damla gövde, payandayla bağlı motor kanatçıkları, yuvarlak köşe =================
        // Firkateyn: korvetin uzunu; gövde üstünde küçük yüzgeç
        ["mavi/2"] = new(true, new[]
        {
            ".o###o",
            ".#####",
            "...##.....oT#o",
            "..o###########o",
            "o###############o",
        }, Legend: "T=turret_t4"),
        // Kruvazör "Kuğu": geniş kıç gövde, ince boyun, önde ayrı baş diski
        ["mavi/3"] = new(true, new[]
        {
            "..o####o",
            "..######",
            "....##...o####o",
            "...o#############o...o##o",
            ".o################o.o####o",
            "o#########################",
        }),
        // Savaş gemisi: üç gövdeli (iki payandalı yan gövde), boyun ve baş diski
        ["mavi/4"] = new(true, new[]
        {
            "....o######o",
            "...o#########o",
            "......##....##",
            "....o##############o",
            "..o###################o....o###o",
            ".o######################o.o#####o",
            "o#########################.#######",
            "o#################################",
        }),
        // Dretnot: üç gövde büyür, baş diski sekiz kare; filonun en zarif büyük gemisi
        ["mavi/5"] = new(true, new[]
        {
            "......oM#######o",
            "....o#############o",
            "........##......##",
            ".....oF##################o",
            "..o###########################o..o######o",
            ".o#############################o.o#######o",
            "o################################.#########o",
            "o##########################################o",
        }, Legend: "M=engine_mavi F=engine_fusion"),

        // ================= KORSAN: asimetrik, kaynakla birleştirilmiş gövdeler (aynalanmaz) =================
        // Firkateyn: korvetin baltası; üstte öne uzanan silah kolu, altta geride motor bölmesi, karına asılı çalıntı bölme
        ["korsan/2"] = new(false, new[]
        {
            ".........o#######o.",
            "......o##########..",
            "..o###########.....",
            "..############o....",
            "o############......",
            "#######..####o.....",
            "o####....o##o......",
        }),
        // Kruvazör: iki uyumsuz gövde yan yana kaynaklı; uzun ince olan öne kaymış, kısa şişman olan geride
        ["korsan/3"] = new(false, new[]
        {
            "..........o############o..",
            "........o################o",
            "........#################.",
            "........o#####..o####o....",
            "..........###.............",
            "..o#############o.........",
            "..###############o........",
            "..################o.......",
            "..#################.......",
            "o################o........",
            "######....o###o...........",
            "o####.....................",
        }),
        // Savaş gemisi: üç gövde; üstte uzun silah kolu, ortada ana gövde, altta geride motor gövdesi ve yan ambar
        ["korsan/4"] = new(false, new[]
        {
            "..............o##############o....",
            "............o###################o.",
            "............#####################.",
            "............o######o...o#######o..",
            "...............###................",
            "....o#####################o.......",
            "....#######################o......",
            "....#########################.....",
            "....##########################o...",
            "....##########################o...",
            "..o######################o........",
            "..#####....###....................",
            "o#######..o##########o............",
            "########..############............",
            "########...o########o.............",
            "o######...........................",
        }),
        // Dretnot "Hurda kale": kaçık çekirdek, üstte uzun çatal kol, altta iki ayrı motor gövdesi, karında asılı bölmeler
        ["korsan/5"] = new(false, new[]
        {
            "....................o################o......",
            "..................o#####################o...",
            "..................#######################o..",
            "..................o######o.....o#########o..",
            "....................####....................",
            "......o############################o........",
            "......###############################o......",
            "......#################################o....",
            "......###################################o..",
            "......###################################o..",
            "......#################################.....",
            "....o##############################o........",
            "....########....#####......o###o............",
            "..o##########..o#############o..............",
            "..###########..###############..............",
            "o############..o#############o..............",
            "#############......####.....................",
            "o###########.....o######o...................",
            ".................o######o...................",
        }),

        // ================= ORUN: hilal; öne uzanan boynuzlar, arada oyuk, yuvarlak köşe =================
        // Firkateyn: korvetin orağı; oyuğun dibinden öne uzanan dil
        ["orun/2"] = new(true, new[]
        {
            "........o#####o",
            "...o########o",
            ".o#######o",
            "o######o",
            "o##########o",
        }),
        // Kruvazör: çift hilal; dış boynuzların içinde ikinci, kısa boynuz çifti, eksende yarık
        ["orun/3"] = new(true, new[]
        {
            "..........o######o",
            "......o###########o",
            "...o#########o",
            "o############o",
            "o###############o",
            "o#########o",
        }),
        // Savaş gemisi: içe kıvrılan kıskaç boynuzlar, oyukta sapla bağlı tohum kesesi
        ["orun/4"] = new(true, new[]
        {
            "...........o#########o",
            ".......o#Q##############o",
            "..o##########o.....o##Q###o",
            ".o########o..........o#####o",
            "o##Q#####o.............o###o",
            "o#######o",
            "o#######o....o######o",
            "o########..o##########o",
            "o#####################o",
        }, Legend: "Q=quarters"),
        // Dretnot: kıskaç + iç boynuz + tohum kesesi, kıçta çatal kuyruk
        ["orun/5"] = new(true, new[]
        {
            "..............o##########o",
            ".........o#Q############Q####o",
            "......o########o.....o#####R####o",
            "....o#######o............o####Q###o",
            "..o#Q#####o.................o#####o",
            ".o#######o....................o##o",
            "o########o....o##Q######o",
            "o#####################o",
            "o#############o",
            ".o###########o......o#######o",
            "..o##########....o###########o",
            "...o#########################o",
        }, Legend: "Q=quarters R=reactor_small"),

        // ================= KÜL: iğne gövde, geriye yatık kanat, kanat ucunda motor, kırlangıç kuyruk, kama köşe =================
        // Firkateyn: korvetin uzunu, kanat iki kademe
        ["kul/2"] = new(true, new[]
        {
            "###o",
            "####o",
            ".o#####o",
            "...o#######o",
            "..###################o",
        }),
        // Kruvazör: çift delta; ana kanadın önünde ayrı ön bıçak, eksenin yanında kor yarığı
        ["kul/3"] = new(true, new[]
        {
            "###o",
            "####o",
            ".o#####o",
            "...o#######o......o##o",
            ".....o#########o.o###o",
            "...####....################o",
            "....#########################o",
        }),
        // Savaş gemisi "Üç dişli": ortada uzun iğne, iki yanda önü açık yarıkla ayrılmış bıçak
        ["kul/4"] = new(true, new[]
        {
            "####o",
            "#####o",
            ".o######o",
            "...o########o",
            ".....o##########o",
            "......##...o###############o",
            "......########################o",
            "....##########",
            "...######################o",
            "..####################################o",
        }),
        // Dretnot "Beş bıçak": iğne, iç bıçaklar, dış kanatlar; iğnenin dibinde kapalı kor yarığı
        ["kul/5"] = new(true, new[]
        {
            "####o",
            "######o",
            ".o#######o",
            "...o#########o",
            ".....o###########o",
            ".......o#############o",
            "........##....o###############o",
            "........##########################o",
            "......#############",
            "....########....###############o",
            "...######################################o",
            "..############################################o",
        }),

        // ================= SAYICILAR: köprülerle bağlı küpler, biçimli kare yok; korvetin diyapazonu büyür =================
        // Firkateyn: kıç küpü, orta küp, iki yanda dörtlük küp ve öne uzanan üçlük çatal dişi
        ["orgu/2"] = new(true, new[]
        {
            ".....####.###",
            ".....########",
            ".....########",
            ".....####",
            "......##",
            "####.####",
            "###########",
        }),
        // Kruvazör: üç küplük omurga, iki yanda üçer küplük sıra; yan sıralar omurgadan öne taşar (çatal)
        ["orgu/3"] = new(true, new[]
        {
            ".....####.####.###",
            ".....#############",
            ".....####.####.###",
            ".....####.####",
            "......##...##",
            "####.####.####",
            "##############",
        }),
        // Savaş gemisi: altılık omurga küpleri, beşlik yan küpler, kademeli çatal dişleri, kıçta motor küpü
        ["orgu/4"] = new(true, new[]
        {
            ".......#B###.#B###.#B##.###",
            "...###.#####.##########.###",
            "...########################",
            "...###.#####.#####.####",
            ".......#####.#####",
            ".........##...##",
            "######.######.######",
            "######.######.######",
            "####################",
        }, Axis: "................b", Legend: "B=bridge b=bridge^"),
        // Dretnot: üç katlı kafes; dörtlük dış sıra, beşlik orta sıra, altılık omurga
        ["orgu/5"] = new(true, new[]
        {
            "..............#B##.#B##",
            "..............#########",
            "..............####.####",
            "..............####.####",
            "...............##",
            "..#B##.#####.#B###.#####.#B##.###",
            "..####.#####.#####.#####.####.###",
            "..###############################",
            "..####.C####.#####.#####.####",
            ".......#####.#####.#####",
            ".........##....##....##",
            "######.C#####.######.######",
            "######.######.######.######",
            "#############################",
        }, Axis: "................b", Legend: "B=bridge b=bridge^ C=cargo_bay_t3"),
    };
}
