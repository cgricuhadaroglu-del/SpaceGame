using Uzay.Sim.Ships;

namespace Uzay.ShipGen;

/// <summary>
/// Irk siluetleri. Gemi +x'e bakar (burun sağda). u = 0 kıç .. 1 burun, v = -1 üst .. +1 alt.
/// Kehribar: açılı, endüstriyel (motor bloğu, bel çentiği, yan çıkıntılar, pahlı köşe, kama burun).
/// Mavi: yuvarlak, zarif (damla gövde, kıçta ince kanatçıklar, yuvarlak köşe).
/// Korsan: asimetrik, yamalı (üstte öne taşan silah kolu, altta geride motor kolu, ısırıklar, karışık köşe).
/// Orun: organik, kıvrık (öne açılan hilal, iki boynuz, yuvarlak köşe).
/// Kül: sivri (ok ucu, kırlangıç kuyruk, ortada yarık, kama ve üçgen uç).
/// Sayıcılar (orgu): kare, ızgara (köprülerle bağlı küp kümesi, biçimli kare yok).
/// </summary>
public static class Silhouette
{
    static readonly double[] Aspect = { 2.1, 2.5, 1.8, 1.45, 1.9 }; // kehribar, mavi, korsan, orun, kul (boy / en)

    public static string[] Make(string race, int k, int target, int min, int max, Random rng)
    {
        if (BigShips.Has(race + "/" + k) || Hand.ContainsKey(race + "/" + k))
        {
            var hand = BigShips.Has(race + "/" + k) ? BigShips.Shape(race + "/" + k) : Hand[race + "/" + k];
            int hh = hand.Length, hl = hand[0].Length;
            var hm = new bool[hh, hl];
            var soft = new bool[hh, hl];
            for (int y = 0; y < hh; y++) for (int x = 0; x < hl; x++) { hm[y, x] = hand[y][x] != '.'; soft[y, x] = hand[y][x] == 'o'; }
            return Shape(race, hm, new Random(hl * 977 + hh), soft);
        }
        if (race == "orgu") return Lattice(k);
        int ri = Array.IndexOf(Kits.Races, race);
        string[]? best = null; int bestDiff = int.MaxValue;
        // en küçükten büyüğe boyut dene, hedef kare sayısına en yakın olanı al
        for (int h = 4; h <= 38; h++)
        {
            int l = (int)Math.Round(h * Aspect[ri] * (k == 0 ? 0.85 : 1.0));
            if (l > 54) break;
            var m = Mask(race, k, l, h, new Random(rng.Next(1) + l * 131 + h));
            var s = Shape(race, m, new Random(l * 977 + h));
            int cells = CustomHull.Cells(s);
            if (cells < min || cells > max) continue;
            int diff = Math.Abs(cells - target);
            if (diff < bestDiff) { bestDiff = diff; best = s; }
        }
        return best ?? throw new InvalidOperationException($"{race}/{k}: hedef aralıkta siluet yok");
    }

    /// <summary>
    /// Elle çizilmiş küçük sınıf siluetleri (v0.59). ~55 karede kural tabanlı siluet ırkı taşımıyordu (Kehribar kutu, Mavi hap gibi
    /// çıkıyor, ikisi uzaktan yalnız renkle ayrılıyordu). Burada ırkın büyük gemilerdeki imzası abartılarak elle çizildi; 'o' ile işaretli köşeler
    /// <see cref="Shape"/> ile ırkın biçimine döner, '#' düz kare kalır (parça takılabilsin). Anahtar: ırk/sınıf (0 yük gemisi, 1 korvet). Üst-alt simetrik çizilmeli.
    /// </summary>
    static readonly Dictionary<string, string[]> Hand = new()
    {
        // Kehribar korvet: tam enli motor bloğu, bel çentiği, iki yanda silah çıkıntısı, uzun kama burun (çekiç)
        ["kehribar/1"] = new[]
        {
            "o#....##.....",
            "###..o##o....",
            "##########o..",
            "############o",
            "##########o..",
            "###..o##o....",
            "o#....##.....",
        },
        // Kehribar yük gemisi: omurgaya dizili konteyner blokları, önde küt kabin (tarak)
        ["kehribar/0"] = new[]
        {
            "###.###.....",
            "###.###.oo..",
            "###########o",
            "###########o",
            "###.###.oo..",
            "###.###.....",
        },
        // Mavi korvet: ince damla gövde, kıçta tek payandayla bağlı iki motor kanatçığı
        ["mavi/1"] = new[]
        {
            "..##o.......",
            ".####.......",
            "..##........",
            "..o######o..",
            "o##########o",
            "o##########o",
            "..o######o..",
            "..##........",
            ".####.......",
            "..##o.......",
        },
        // Mavi yük gemisi: ince omurgaya dizili iki yuvarlak ambar balonu
        ["mavi/0"] = new[]
        {
            "..o#o..o#o...",
            ".o########o..",
            "o###########o",
            "o###########o",
            ".o########o..",
            "..o#o..o#o...",
        },
        // ---- v0.66: öteki dört ırkın küçük sınıfları da elle ----
        // Korsan korvet: satır (balta) gibi yamuk; üstte öne uzanan silah kolu, altta geride sarkan motor bölmesi
        ["korsan/1"] = new[]
        {
            "......o######o",
            "...o#########.",
            "..##########..",
            "..########....",
            "o#########o...",
            "####o.........",
            "o##...........",
        },
        // Korsan yük gemisi: kaçık ambar sandığı, üstte öne kaymış kabin, altta yandan asılı motor bölmesi, yama dişi
        ["korsan/0"] = new[]
        {
            ".....o####..",
            "..#########o",
            "..##########",
            "..########o.",
            "o########...",
            "####..##....",
            "o##.........",
        },
        // Orun korvet: ince orak; iki uzun boynuz öne uzanır, arada derin oyuk
        ["orun/1"] = new[]
        {
            "......o####o",
            "..o######o..",
            ".o#####o....",
            "o######.....",
            "o######.....",
            ".o#####o....",
            "..o######o..",
            "......o####o",
        },
        // Orun yük gemisi: tombul tohum; burunda sığ yarık
        ["orun/0"] = new[]
        {
            "...o##o...",
            "..o####o..",
            "o########o",
            "o#######..",
            "o#######..",
            "o########o",
            "..o####o..",
            "...o##o...",
        },
        // Kül korvet: iğne gövde, geriye yatık kanat, kanat ucunda motor, kırlangıç kuyruk
        ["kul/1"] = new[]
        {
            "##o.............",
            "###o............",
            ".o####o.........",
            "..#############o",
            "..#############o",
            ".o####o.........",
            "###o............",
            "##o.............",
        },
        // Kül yük gemisi: çatal; kıçta birleşen iki bıçak, arada öne açık uzun yarık
        ["kul/0"] = new[]
        {
            "...######o.",
            ".o########o",
            "o#####.....",
            ".o####.....",
            ".o####.....",
            "o#####.....",
            ".o########o",
            "...######o.",
        },
        // Sayıcı korvet: diyapazon; kıç küpü, orta küp, iki yanda öne uzanan ikişer küp
        ["orgu/1"] = new[]
        {
            "....###.##.",
            "....#######",
            "....###.###",
            "....##.....",
            "###.###....",
            "#######....",
            "###.###....",
            "....##.....",
            "....###.###",
            "....#######",
            "....###.##.",
        },
        // Sayıcı yük gemisi: içi boş halka dizilmiş dört yük küpü, önde komuta levhası
        ["orgu/0"] = new[]
        {
            "###.###...",
            "##########",
            "###.###.##",
            ".#...#..##",
            "###.###.##",
            "##########",
            "###.###...",
        },
    };

    /// <summary>
    /// Elle yerleşim (v0.66): küçük sınıfta otomatik yerleştirici dağınık kalıyordu ve yük gemileri silahsız çıkıyordu.
    /// Izgara <see cref="Hand"/> ile aynı boyda; harf = parçanın kapladığı kareler (sol üst karede konur), öteki her şey boş kalır
    /// (koridor, zırh, radyatör oraya otomatik gelir). Açıklama: "harf=parça" çiftleri; parça adının sonunda '^' = 90° dönük.
    /// </summary>
    public static readonly Dictionary<string, (string[] Grid, string Legend)> Layouts = new()
    {
        ["korsan/1"] = (new[]
        {
            "......oT...GGo",
            "...o...QQ..GG.",
            "..eRRRRQQ.gg..",
            "..eRRRR.BB....",
            "oEE..CC..To...",
            ".EE.o.........",
            "o.............",
        }, "E=engine_afterburner e=engine_small R=reactor_small Q=quarters B=bridge G=rocket_pod g=scatter_cannon T=turret_light C=smuggler_hold"),
        ["korsan/0"] = (new[]
        {
            ".....oT.BB..",
            ".......QQCCo",
            "..eRRRRQQCCG",
            "..eRRRRCCGo.",
            "oEEccccCC...",
            ".EE....T....",
            "o...........",
        }, "E=engine_medium e=engine_small R=reactor_small Q=quarters B=bridge G=rocket_pod T=turret_light C=cargo_bay c=smuggler_hold"),
        ["orun/1"] = (new[]
        {
            "......oQQGGo",
            "..oTRR.QQo..",
            ".oEERR.o....",
            "o.EESSb.....",
            "o.EESSb.....",
            ".oEERR.o....",
            "..oTRR.QQo..",
            "......oQQGGo",
        }, "E=engine_orun R=reactor_small S=shield_t3 b=bridge^ Q=quarters G=orun_chime T=point_defense"),
        ["orun/0"] = (new[]
        {
            "...o..o...",
            "..oCCCCo..",
            "oEECCCCGGo",
            "oEERRQQb..",
            "oEERRQQb..",
            "oEECCCCGGo",
            "..oCCCCo..",
            "...o..o...",
        }, "E=engine_ion_array R=reactor_small b=bridge^ Q=quarters G=orun_chime C=cargo_bay_t3"),
        ["kul/1"] = (new[]
        {
            "EEo.............",
            "EE.o............",
            ".o..GGo.........",
            "...RRbRRQQCC.GGo",
            "...RRbRRQQCC.GGo",
            ".o..GGo.........",
            "EE.o............",
            "EEo.............",
        }, "E=engine_kul R=reactor_small b=bridge^ Q=quarters G=kul_dust C=capacitor"),
        ["kul/0"] = (new[]
        {
            "....RRCC.o.",
            ".oEERRCCGGo",
            "o.EE.......",
            ".oQQb......",
            ".oQQb......",
            "o.EE.......",
            ".oEERRCCGGo",
            "....RRCC.o.",
        }, "E=engine_ion_array R=reactor_small b=bridge^ Q=quarters G=kul_dust C=cargo_bay_t3"),
        ["orgu/1"] = (new[]
        {
            "....RR..TT.",
            "....RR..TT.",
            "....E.....G",
            "...........",
            "E.....G....",
            "....BB.....",
            "E.....G....",
            "...........",
            "....E.....G",
            "....RR..TT.",
            "....RR..TT.",
        }, "E=engine_orgu R=reactor_small B=bridge G=orgu_pulse T=orgu_lance"),
        ["orgu/0"] = (new[]
        {
            "ECC.CCG...",
            ".CC.CC..RR",
            "....BBG.RR",
            "..........",
            "....BBG.RR",
            ".CC.CC..RR",
            "ECC.CCG...",
        }, "E=engine_orgu R=reactor_small B=bridge G=orgu_pulse C=cargo_bay_t3"),
        ["kehribar/0"] = (new[]
        {
            "EE..CCT.....",
            "EE..CC......",
            "RRRRbQQCCCC.",
            "RRRRbQQCCCC.",
            "EE..CC......",
            "EE..CCT.....",
        }, "E=engine_medium R=reactor_small b=bridge^ Q=quarters T=turret_light C=cargo_bay"),
        ["mavi/0"] = (new[]
        {
            "...T....T....",
            "..EERRCCQQ...",
            "o.EERRCCQQb..",
            "o.EERRCCSSb..",
            "..EERRCCSS...",
            "...T....T....",
        }, "E=engine_mavi R=reactor_small b=bridge^ Q=quarters S=shield_t2 T=turret_light C=cargo_bay"),
    };

    static bool[,] Mask(string race, int k, int l, int h, Random rng)
    {
        var m = new bool[h, l];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < l; x++)
            {
                double u = (x + 0.5) / l, v = (y + 0.5 - h / 2.0) / (h / 2.0);
                m[y, x] = race switch
                {
                    "kehribar" => Kehribar(u, v, k, h),
                    "mavi" => Mavi(u, v, k, h),
                    "korsan" => Korsan(u, v, k, h),
                    "orun" => Orun(u, v, k),
                    "kul" => Kul(u, v, k, h),
                    _ => true,
                };
            }
        if (race == "korsan")
        {
            // yama ve ısırık: kenardan birkaç kare eksik, birkaç kare fazla (kaynakla eklenmiş levha)
            int bites = Math.Max(1, l * h / 60);
            for (int i = 0; i < bites * 3; i++)
            {
                int x = rng.Next(l), y = rng.Next(h);
                bool edge = m[y, x] && Open(m, x, y) is >= 1 and <= 2;
                if (edge && i % 3 != 0) m[y, x] = false;
                else if (!m[y, x] && Open(m, x, y) <= 2 && Neigh(m, x, y) >= 2) m[y, x] = true;
            }
        }
        else
        {
            // simetri: üst yarı alta yansır
            for (int y = 0; y < h / 2; y++) for (int x = 0; x < l; x++) m[h - 1 - y, x] = m[y, x];
        }
        KeepLargest(m);
        return m;
    }

    // ---- ırk kuralları ------------------------------------------------------------------

    static bool Kehribar(double u, double v, int k, int h)
    {
        double a = Math.Abs(v);
        double body = k == 0 ? 0.80 : h >= 9 ? 0.60 : 0.70; // yük gemisi kutu gibi; büyük gemide ince gövde + belirgin çıkıntılar
        double hw;
        if (u < 0.16) hw = 1.0;                       // motor bloğu: tam en
        else if (u < 0.26) hw = h >= 7 ? body - 0.22 : body; // bel çentiği
        else if (u < 0.74) hw = body;                 // ana kutu
        else hw = body - (u - 0.74) / 0.26 * (body - 0.24); // kama burun, küt uç
        if (h >= 6 && u > 0.38 && u < 0.64) hw = 1.0; // yan çıkıntı (silah yuvası)
        if (h >= 12 && u > 0.70 && u < 0.80) hw = Math.Max(hw, 0.82); // büyük gemide ön omuz: çekiç başı
        return a <= hw;
    }

    static bool Mavi(double u, double v, int k, int h)
    {
        double a = Math.Abs(v);
        double c = 0.40;
        double hw = u >= c
            ? Math.Sqrt(Math.Max(0, 1 - Math.Pow((u - c) / (1 - c), 2))) * 0.78
            : 0.78 * (0.55 + 0.45 * Math.Sin(Math.PI / 2 * u / c));
        if (a <= hw) return true;
        // kıçta ince kanatçık (nasel): gövdeye tek payandayla bağlı
        if (h >= 7)
        {
            double band = 2.0 / h;
            if (a > 1 - band && u > 0.04 && u < 0.36) return true;
            if (u > 0.16 && u < 0.16 + Math.Max(0.07, 2.2 / (h * 2.5)) && a <= 1) return true;
        }
        return false;
    }

    static bool Korsan(double u, double v, int k, int h)
    {
        // ana gövde: ortadan kaçık kutu
        if (v > -0.45 && v < 0.55 && u > 0.08 && u < 0.80) return true;
        // üstte öne taşan silah kolu
        if (v <= -0.45 && u > 0.30 && u < 0.99) return v > -1.0 + (u > 0.78 ? 0.28 : 0);
        // altta geriye taşan motor kolu
        if (v >= 0.55 && u < 0.44) return true;
        // küçük burun çıkıntısı altta
        if (v >= 0.1 && v < 0.55 && u >= 0.80 && u < 0.90 && h >= 6) return true;
        return false;
    }

    static bool Orun(double u, double v, int k)
    {
        // dış kabuk: kıça doğru dolgun elips; içten oyuk: buruna açılan hilal
        double ox = (u - 0.52) / 0.52, oy = v / 1.0;
        if (ox * ox + oy * oy > 1.0) return false;
        double cut = k == 0 ? 0.30 : 0.42; // yük gemisinde oyuk sığ (ambar yeri)
        double ix = (u - 1.02) / (cut + 0.12), iy = v / 0.50;
        return ix * ix + iy * iy > 1.0;
    }

    static bool Kul(double u, double v, int k, int h)
    {
        double a = Math.Abs(v);
        // ok ucu: buruna doğru iğne; kanat uçları geride
        double hw = Math.Max(1.2 / h, (1 - u) * 1.12);
        if (a > Math.Min(1.0, hw)) return false;
        // kırlangıç kuyruk: kıç ortası oyuk
        if (u < 0.24 * (1 - a) - 0.5 / (h * 2)) return false;
        // kor yarığı: orta eksenin iki yanında boyuna çatlak (büyük gemide)
        if (h >= 12)
        {
            double band = 1.0 / h;
            if (a > 0.30 && a < 0.30 + 2 * band && u > 0.22 && u < 0.50 && !(u > 0.33 && u < 0.38)) return false;
        }
        return true;
    }

    // ---- Sayıcılar: küp kümesi ----------------------------------------------------------

    static string[] Lattice(int k)
    {
        // (küp kenarı, sütun, satır, köprü eni, desen)
        var (b, nx, ny, cw, pat) = k switch
        {
            0 => (3, 3, 2, 1, new[] { "###", "#.#" }),
            1 => (3, 3, 3, 1, new[] { "#..", "###", "#.." }),
            2 => (4, 3, 3, 2, new[] { ".#.", "###", ".#." }),
            3 => (4, 4, 3, 2, new[] { ".##.", "####", ".##." }),
            4 => (6, 4, 3, 2, new[] { ".##.", "####", ".##." }),
            _ => (6, 5, 3, 2, new[] { ".###.", "#####", ".###." }),
        };
        int l = nx * b + (nx - 1), h = ny * b + (ny - 1);
        var g = new char[h][];
        for (int y = 0; y < h; y++) g[y] = new string('.', l).ToCharArray();
        bool On(int i, int j) => i >= 0 && j >= 0 && i < nx && j < ny && pat[j][i] == '#';
        for (int j = 0; j < ny; j++)
            for (int i = 0; i < nx; i++)
            {
                if (!On(i, j)) continue;
                int x0 = i * (b + 1), y0 = j * (b + 1);
                for (int y = 0; y < b; y++) for (int x = 0; x < b; x++) g[y0 + y][x0 + x] = '#';
                int o = (b - cw) / 2;
                if (On(i + 1, j)) for (int c = 0; c < cw; c++) g[y0 + o + c][x0 + b] = '#';
                if (On(i, j + 1)) for (int c = 0; c < cw; c++) g[y0 + b][x0 + o + c] = '#';
            }
        return g.Select(r => new string(r)).ToArray();
    }

    // ---- köşe biçimleri -----------------------------------------------------------------

    static string[] Shape(string race, bool[,] m, Random rng, bool[,]? soft = null)
    {
        int h = m.GetLength(0), l = m.GetLength(1);
        // tek kareli çıkıntı: yuvarlak ırklarda budanır, sivri ırklarda üçgen uç olur
        if (soft is null && race is "mavi" or "orun")
            for (int pass = 0; pass < 3; pass++)
                for (int y = 0; y < h; y++) for (int x = 0; x < l; x++) if (m[y, x] && Open(m, x, y) >= 3) m[y, x] = false;
        KeepLargest(m);
        var g = new char[h][];
        for (int y = 0; y < h; y++)
        {
            g[y] = new char[l];
            for (int x = 0; x < l; x++)
            {
                g[y][x] = m[y, x] ? '#' : '.';
                if (!m[y, x] || (soft is not null && !soft[y, x])) continue;
                bool U = !At(m, x, y - 1), R = !At(m, x + 1, y), D = !At(m, x, y + 1), L = !At(m, x - 1, y);
                int open = (U ? 1 : 0) + (R ? 1 : 0) + (D ? 1 : 0) + (L ? 1 : 0);
                double u = (x + 0.5) / l;
                if (open == 3)
                {
                    if (race is "kul" or "kehribar" or "korsan")
                    {
                        int o = !D ? 0 : !L ? 1 : !U ? 2 : 3; // taban dolu komşuya bakar, tepe karşıya
                        g[y][x] = CellShapes.Char(1, o);
                    }
                    continue;
                }
                if (open != 2 || (U && D) || (L && R)) continue;
                // köşe yönü: dolu köşe hangi yanda (wedge/round 0. yön: dolu sol-alt; bevel 0. yön: kesik sağ-üst)
                int solid = U && R ? 0 : R && D ? 1 : D && L ? 2 : 3; // boş köşe: sağ-üst, sağ-alt, sol-alt, sol-üst
                int fam = race switch
                {
                    "kehribar" => u > 0.72 ? 0 : 2,              // burunda kama, gövdede pah
                    "mavi" or "orun" => 3,                       // yuvarlak
                    "kul" => 0,                                  // kama
                    "korsan" => rng.Next(5) switch { 0 or 1 => 0, 2 => 2, 3 => 3, _ => -1 }, // karışık, bazısı düz
                    _ => -1,
                };
                if (fam < 0) continue;
                g[y][x] = CellShapes.Char(fam, solid);
            }
        }
        var s = g.Select(r => new string(r)).ToArray();
        return CustomHull.Trim(s).Shape;
    }

    // ---- yardımcılar --------------------------------------------------------------------

    static bool At(bool[,] m, int x, int y) => y >= 0 && x >= 0 && y < m.GetLength(0) && x < m.GetLength(1) && m[y, x];
    static int Open(bool[,] m, int x, int y) => (At(m, x, y - 1) ? 0 : 1) + (At(m, x + 1, y) ? 0 : 1) + (At(m, x, y + 1) ? 0 : 1) + (At(m, x - 1, y) ? 0 : 1);
    static int Neigh(bool[,] m, int x, int y) => 4 - Open(m, x, y);

    static void KeepLargest(bool[,] m)
    {
        int h = m.GetLength(0), l = m.GetLength(1);
        var comp = new int[h, l];
        int best = 0, bestN = 0, id = 0;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < l; x++)
            {
                if (!m[y, x] || comp[y, x] != 0) continue;
                id++;
                int n = 0;
                var q = new Queue<(int, int)>();
                q.Enqueue((x, y)); comp[y, x] = id;
                while (q.Count > 0)
                {
                    var (cx, cy) = q.Dequeue(); n++;
                    foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                    {
                        int nx = cx + dx, ny = cy + dy;
                        if (At(m, nx, ny) && comp[ny, nx] == 0) { comp[ny, nx] = id; q.Enqueue((nx, ny)); }
                    }
                }
                if (n > bestN) { bestN = n; best = id; }
            }
        for (int y = 0; y < h; y++) for (int x = 0; x < l; x++) if (comp[y, x] != best) m[y, x] = false;
    }
}
