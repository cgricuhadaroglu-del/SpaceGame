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
/// v0.70: 24 geminin hepsinde ana donanım (motor, reaktör, köprü, silah, taret, kalkan, ek modül) çapalıdır. Biçimli ('o') kareye
/// oturan parça ve itici (thruster) çapalanmaz: Fitter onları kendisi koyar (motor çapası solundaki satırı egzoz boşluğu sayar,
/// bu yüzden gövde ortasındaki itici çapalanırsa arkasındaki her şeyi kapatır).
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
            "oB#...o##o",
            "#A#..oC##..o#o",
            "#############F#o",
            ".#############E#",
        }, Axis: "...C.C....DG", Legend: "A=engine_heavy B=engine_small C=reactor_small D=bridge^ E=cannon_t2 F=missile_rack G=missile_magazine"),
        // Kruvazör "Örs": iki motor kulesi, büyük yan batarya çıkıntısı, ön omuz, basamaklı kama
        ["kehribar/3"] = new(true, new[]
        {
            "o##....o#H#o",
            "A##....#####.o##o",
            "###.o#C######J#G###o",
            "###########I######F#o",
            "..#################E#",
        }, Axis: "..B.B........D", Legend: "A=engine_large B=engine_medium C=reactor_large D=bridge^ E=cannon_t3 F=flak_cannon G=turret_heavy H=turret I=shield_t3 J=missile_magazine"),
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
            "..oB###o",
            "..######",
            "....##...o#F##o",
            "...o####C######F#o...oG#o",
            ".oA########H######o.oJ#E#o",
            "o#######################E#",
        }, Axis: "....A.I......H..K.K...D", Legend: "A=engine_mavi B=engine_ion C=reactor_large D=bridge^ E=laser_t3 F=turret_t4 G=pd_heavy H=shield_t3 I=capacitor_large J=scanner_long K=reactor_small"),
        // Savaş gemisi: üç gövdeli (iki payandalı yan gövde), boyun ve baş diski
        ["mavi/4"] = new(true, new[]
        {
            "....oB#####o",
            "...o#########o",
            "......##....##",
            "....o##J##G##I##F##o",
            "..o#################G#o....oH##o",
            ".oA#####################o.o#####o",
            "o#########################.#####E#",
            "o###########################K###E#",
        }, Axis: "........L.C.....C.....L.......D", Legend: "A=engine_fusion B=engine_mavi C=reactor_capital D=admiral_bridge^ E=laser_t4 F=turret_nova G=turret_t4 H=pd_battery I=shield_capital J=capacitor_bank K=scanner_long L=reactor_small"),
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
            ".........oG#C##E#o",
            "......oBH######E#",
            "..o##C######E#",
            "..#########D##o",
            "oA#I#C##HC#F#",
            "#######..##F#o",
            "oB###....o##o",
        }, Legend: "A=engine_afterburner B=engine_small C=reactor_small D=bridge E=missile_rack F=flak_cannon G=turret H=turret_light I=missile_magazine"),
        // Kruvazör: iki uyumsuz gövde yan yana kaynaklı; uzun ince olan öne kaymış, kısa şişman olan geride
        ["korsan/3"] = new(false, new[]
        {
            "..........o##I#######F#o",
            "........o#############E##o",
            "........##H###########E##",
            "........o#####..o##F#o",
            "..........###",
            "..o#L#K#C#######o",
            "..#############D#o",
            "..B##C########I#G#o",
            "..######L#J######F#",
            "oA##########I##G#o",
            "######....o###o",
            "o####",
        }, Legend: "A=engine_afterburner B=engine_medium C=reactor_large D=bridge E=torpedo_launcher F=missile_t3 G=cannon_t2 H=turret_heavy I=turret J=shield_t2 K=hangar L=missile_magazine"),
        // Savaş gemisi: üç gövde; üstte uzun silah kolu, ortada ana gövde, altta geride motor gövdesi ve yan ambar
        ["korsan/4"] = new(false, new[]
        {
            "..............o#I####J#####G#o",
            "............o################F##o",
            "............##N###############F##",
            "............o######o...o####F##o",
            "...............I##",
            "....o########J#######J##H#o",
            "....A#####D##############H#o",
            "....#########K######E#D####G#",
            "....###############D########G#o",
            "....#####M#L###K#M##########G#o",
            "..oB#####################o",
            "..#####....###",
            "oA######..o###N#I####o",
            "########..##J#########",
            "########...o########o",
            "oC#####",
        }, Legend: "A=engine_large B=engine_afterburner C=engine_small D=reactor_large E=bridge F=torpedo_launcher G=missile_t4 H=cannon_t3 I=turret_heavy J=turret K=shield_t3 L=missile_silo M=hangar N=missile_magazine"),
        // Dretnot "Hurda kale": kaçık çekirdek, üstte uzun çatal kol, altta iki ayrı motor gövdesi, karında asılı bölmeler
        ["korsan/5"] = new(false, new[]
        {
            "....................oJ####I##J##D####o",
            "..................o###################G#o",
            "..................#B##################F##o",
            "..................o######o.....o######F##o",
            "....................N###",
            "......oB###J#J#M#I####L###I##J#####o",
            "......##############K##############G#o",
            "......A######D#########################o",
            "......###########I####K#N#############F##o",
            "......####################E###########F##o",
            "......################M##############G#",
            "....o####L######M#K##############H#o",
            "....########....#####......o#H#o",
            "..o##########..oI##N#J#######o",
            "..######D####..###############",
            "o############..o###L#########o",
            "#############......####",
            "oC##########.....o######o",
            ".................o######o",
        }, Legend: "A=engine_titan B=engine_afterburner C=engine_small D=reactor_capital E=bridge F=torpedo_launcher G=missile_t4 H=cannon_t3 I=turret_heavy J=turret K=shield_t3 L=missile_silo M=hangar N=missile_magazine"),

        // ================= ORUN: hilal; öne uzanan boynuzlar, arada oyuk, yuvarlak köşe =================
        // Firkateyn: korvetin orağı; oyuğun dibinden öne uzanan dil
        ["orun/2"] = new(true, new[]
        {
            "........o#####o",
            "...o###E##D#o",
            ".o###B###o",
            "oA#F###o",
            "o##########o",
        }, Axis: "....B....C", Legend: "A=engine_orun B=reactor_small C=bridge^ D=orun_chime E=turret_t4 F=repair_beam"),
        // Kruvazör: çift hilal; dış boynuzların içinde ikinci, kısa boynuz çifti, eksende yarık
        ["orun/3"] = new(true, new[]
        {
            "..........o#D##C#o",
            "......oD#G########o",
            "...o#########o",
            "oA###B##F#E##o",
            "o###############o",
            "o#########o",
        }, Axis: ".A", Legend: "A=engine_orun B=reactor_large C=void_lance D=turret_t4 E=shield_t4 F=repair_beam_t4 G=reactor_small"),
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
            "A##o",
            "####o",
            ".o###E#o",
            "...o#####D#o",
            "..#################D#o",
        }, Axis: "..A..B.B....F.CB.B", Legend: "A=engine_kul B=reactor_small C=bridge^ D=kul_dust E=turret_t4 F=shield_t2"),
        // Kruvazör: çift delta; ana kanadın önünde ayrı ön bıçak, eksenin yanında kor yarığı
        ["kul/3"] = new(true, new[]
        {
            "A##o",
            "####o",
            ".o#####o",
            "...o#####F#o......oE#o",
            ".....o#####B###o.oF##o",
            "...#A##....##############D#o",
            "....#######################D#o",
        }, Axis: "......A..H....G....CI", Legend: "A=engine_kul B=reactor_large C=bridge^ D=kul_dust E=plasma_t4 F=turret_t4 G=shield_t3 H=capacitor_large I=reactor_small"),
        // Savaş gemisi "Üç dişli": ortada uzun iğne, iki yanda önü açık yarıkla ayrılmış bıçak
        ["kul/4"] = new(true, new[]
        {
            "A###o",
            "##A##o",
            ".o######o",
            "...o######E#o",
            ".....o########E#o",
            "......A#...o##F########F#D#o",
            "......######################D#o",
            "....#######B##",
            "...A##########H#G######D#o",
            "..##################################D#o",
        }, Axis: ".....I...I..............CI.I....I.I", Legend: "A=engine_kul B=reactor_large C=bridge^ D=kul_dust E=plasma_t4 F=turret_t4 G=shield_t4 H=capacitor_large I=reactor_small"),
        // Dretnot "Beş bıçak": iğne, iç bıçaklar, dış kanatlar; iğnenin dibinde kapalı kor yarığı
        ["kul/5"] = new(true, new[]
        {
            "B###o",
            "##B###o",
            ".o##B####o",
            "...o##B###J##o",
            ".....o#########F#o",
            ".......o########G##E#o",
            "........B#....o#####K##H#K##E#o",
            "........####K#H#################E#o",
            "......###########F#",
            "....A#####K#....###G######G##E#o",
            "...#####################I#######H######E#o",
            "..##########################################E#o",
        }, Axis: "...........K.I.C..............D...K....K.K", Legend: "A=engine_fusion B=engine_kul C=reactor_capital D=bridge^ E=kul_dust F=plasma_t4 G=turret_plasma H=turret_t4 I=shield_t4 J=capacitor_bank K=reactor_small"),

        // ================= SAYICILAR: köprülerle bağlı küpler, biçimli kare yok; korvetin diyapazonu büyür =================
        // Firkateyn: kıç küpü, orta küp, iki yanda dörtlük küp ve öne uzanan üçlük çatal dişi
        ["orgu/2"] = new(true, new[]
        {
            ".....#E##.##D",
            ".....#######D",
            ".....AB#####D",
            ".....A###",
            "......F#",
            "A###.####",
            "A##########",
        }, Axis: "..B.B.C.CB", Legend: "A=engine_orgu B=reactor_small C=bridge^ D=orgu_pulse E=orgu_lance F=shield_t3"),
        // Kruvazör: üç küplük omurga, iki yanda üçer küplük sıra; yan sıralar omurgadan öne taşar (çatal)
        ["orgu/3"] = new(true, new[]
        {
            ".....A###.#F##.##E",
            ".....AB##########E",
            ".....A###.I###.##E",
            ".....A###.####",
            "......A#...H#",
            "A#F#.#G##.###E",
            "A#######D####E",
        }, Axis: "....G......C", Legend: "A=engine_orgu B=reactor_large C=bridge^ D=bridge E=orgu_pulse F=orgu_lance G=shield_t3 H=capacitor_large I=reactor_small"),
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
