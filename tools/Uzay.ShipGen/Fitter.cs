using System.Numerics;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;

namespace Uzay.ShipGen;

/// <summary>Bir siluete ırk donanımını yerleştirir. Parçalar yalnız tam karelere ('#') tam destekle konur.</summary>
public sealed class Fitter
{
    readonly Blueprint _bp;
    readonly HullDef _hull;
    readonly string _race;
    readonly int _k;
    readonly Random _rng;
    readonly int _w, _h;
    readonly bool[,] _occ;
    readonly List<PartPlacement> _parts = new();
    readonly bool _sym;
    readonly float _cy;
    GameCatalog Cat => Program.Cat;

    public Fitter(Blueprint bp, HullDef hull, string race, int k, Random rng)
    {
        _bp = bp; _hull = hull; _race = race; _k = k; _rng = rng;
        _w = hull.Width; _h = hull.Height;
        _occ = new bool[_w, _h];
        _cy = _h / 2f;
        bool sym = true;
        for (int y = 0; y < _h && sym; y++) for (int x = 0; x < _w; x++) if (hull.IsCell(x, y) != hull.IsCell(x, _h - 1 - y)) { sym = false; break; }
        _sym = sym; // korsan ve Sayıcı yük gemisi asimetrik: orada parçalar tek tek, puana göre konur
    }

    bool Mount(int x, int y) => _hull.IsMountCell(x, y);
    bool Cell(int x, int y) => _hull.IsCell(x, y);
    bool FreeAt(int x0, int y0, int w, int h)
    {
        for (int y = y0; y < y0 + h; y++) for (int x = x0; x < x0 + w; x++) if (!Mount(x, y) || _occ[x, y]) return false;
        return true;
    }

    (int w, int h) Size(string id, int rot)
    {
        var d = Cat.Parts[id];
        return rot is 90 or 270 ? (d.Height, d.Width) : (d.Width, d.Height);
    }

    void Put(string id, int x0, int y0, int rot = 0)
    {
        var (w, h) = Size(id, rot);
        _parts.Add(new PartPlacement(id, x0 + w / 2f, y0 + h / 2f, rot));
        for (int y = y0; y < y0 + h; y++) for (int x = x0; x < x0 + w; x++) _occ[x, y] = true;
        if (_stern) for (int y = y0; y < y0 + h; y++) for (int x = 0; x < x0; x++) _occ[x, y] = true; // egzoz boşluğu
    }
    bool _stern;
    /// <summary>Müdahale süresi tutmazsa üretici bunu artırıp yeniden dener.</summary>
    public int ExtraHomes;
    /// <summary>Köprünün boyca yeri (0 kıç, 1 burun). Üretici boyun ölçüsü kötüyse başka yerleri dener (v0.70).</summary>
    public double BridgeAt = 0.64;
    /// <summary>Köprü çapası atlanır (çapalı yer gövdeyi ince boyundan tutuyorsa üretici başka yer dener).</summary>
    public bool FreeBridge;

    /// <summary>Üst yarıdaki yerin eksene göre eşi (aynı x, yansımış y).</summary>
    int MirrorY(int y0, int h) => _h - y0 - h;

    (int x, int y)? Best(string id, int rot, Func<int, int, int, int, double?> score, Func<int, int, int, int, bool> ok)
    {
        var (w, h) = Size(id, rot);
        (int x, int y)? best = null; double bs = double.MaxValue;
        for (int y = 0; y + h <= _h; y++)
            for (int x = 0; x + w <= _w; x++)
            {
                if (!FreeAt(x, y, w, h) || !ok(x, y, w, h)) continue;
                if (score(x, y, w, h) is not { } s) continue;
                s += 0.001 * y; // eşitlikte üstten başla (belirleyici)
                if (s < bs) { bs = s; best = (x, y); }
            }
        return best;
    }

    bool Known(string id) => Cat.Parts.TryGetValue(id, out var def) && def.MinClass <= _hull.SizeClass;

    /// <summary>Eksenin iki yanına yansımış çift. Dönen: konan adet (0 ya da 2).</summary>
    int PlacePair(string id, Func<int, int, int, int, double?> score, int rot = 0)
    {
        if (!Known(id)) return 0;
        var (w, h) = Size(id, rot);
        if (Best(id, rot, score, (x, y, pw, ph) => 2 * y + 2 * ph <= _h && FreeAt(x, MirrorY(y, ph), pw, ph)) is not { } b) return 0;
        Put(id, b.x, b.y, rot); Put(id, b.x, MirrorY(b.y, h), rot);
        return 2;
    }

    /// <summary>Tam eksen üstüne tek parça (boyu gövde boyuyla aynı teklikte olmalı; değilse ve dönebiliyorsa çevrilir).</summary>
    int PlaceAxis(string id, Func<int, int, int, int, double?> score, bool turn = false)
    {
        if (!Known(id)) return 0;
        foreach (int rot in turn ? new[] { 0, 90 } : new[] { 0 })
        {
            var (_, h) = Size(id, rot);
            if ((_h - h) % 2 != 0) continue;
            if (Best(id, rot, score, (x, y, pw, ph) => y == (_h - ph) / 2) is not { } b) continue;
            Put(id, b.x, b.y, rot);
            return 1;
        }
        return 0;
    }

    /// <summary>Tek parça, neresi olursa (asimetrik gövde ya da son çare).</summary>
    int PlaceAny(string id, Func<int, int, int, int, double?> score)
    {
        if (!Known(id)) return 0;
        if (Best(id, 0, score, (_, _, _, _) => true) is not { } b) return 0;
        Put(id, b.x, b.y);
        return 1;
    }

    /// <summary>
    /// Simetrik yerleşim: çiftler eksenin iki yanına, tek kalan tam eksene. Tek kalan eksene oturmuyorsa (teklik uymuyor)
    /// <paramref name="even"/> ile bir fazlası konup çift yapılır; o da olmazsa eksene en yakın boş yere tek konur.
    /// Asimetrik gövdede (korsan) hepsi tek tek, puana göre. Dönen: konan adet.
    /// </summary>
    int PlaceN(string id, int count, Func<int, int, int, int, double?> score, Func<int, int, int, int, double?>? fallback = null, bool even = false, bool turn = false, bool orphan = true)
    {
        int n = 0;
        if (!Known(id)) return 0;
        if (!_sym)
        {
            for (; n < count; n++)
                if (PlaceAny(id, score) == 0 && (fallback is null || PlaceAny(id, fallback) == 0)) break;
            return n;
        }
        while (count - n >= 2)
        {
            int got = PlacePair(id, score);
            if (got == 0 && fallback is not null) got = PlacePair(id, fallback);
            if (got == 0) break;
            n += got;
        }
        while (n < count)
        {
            int got = PlaceAxis(id, score, turn);
            if (got == 0 && fallback is not null) got = PlaceAxis(id, fallback, turn);
            if (got == 0 && even && count - n == 1) { got = PlacePair(id, score); if (got == 0 && fallback is not null) got = PlacePair(id, fallback); }
            if (got == 0 && orphan) got = PlaceOrphan(id, score);
            if (got == 0) break;
            n += got;
        }
        return n;
    }

    readonly List<(int x, int y, int w, int h)> _pending = new();

    /// <summary>Eksene oturmayan tek parça: önce daha önce konan bir tekin karşısındaki boş eşe (aynı ayak izi), yoksa üst yarıya
    /// konur ve karşısı sıradaki tek için ayrılır. Böylece farklı iki parça (kalkan ile sığa gibi) birbirinin aynası olur.</summary>
    int PlaceOrphan(string id, Func<int, int, int, int, double?> score)
    {
        var (w, h) = Size(id, 0);
        for (int i = 0; i < _pending.Count; i++)
        {
            var s = _pending[i];
            if (s.w != w || s.h != h || !FreeAt(s.x, s.y, w, h)) continue;
            _pending.RemoveAt(i);
            Put(id, s.x, s.y);
            return 1;
        }
        var b = Best(id, 0, score, (x, y, pw, ph) => 2 * y + 2 * ph <= _h && FreeAt(x, MirrorY(y, ph), pw, ph));
        if (b is { } u) { Put(id, u.x, u.y); _pending.Add((u.x, MirrorY(u.y, h), w, h)); return 1; }
        return PlaceAny(id, score);
    }

    int Place(string id, Func<int, int, int, int, double?> score, bool pair = true, int rot = 0) => PlaceN(id, 1, score);

    // ---- puanlar ----
    double? Stern(int x, int y, int w, int h)
    {
        // kıça açık: her satırında arkasında en çok iki gövde karesi (ince kenar şeridi) var ve orası boş; o kareler egzoz boşluğu kalır
        int worst = 0;
        for (int j = 0; j < h; j++)
        {
            int behind = 0;
            for (int i = x - 1; i >= 0; i--)
            {
                if (!Cell(i, y + j)) continue;
                if (Mount(i, y + j) && _occ[i, y + j]) return null;
                behind++;
            }
            worst = Math.Max(worst, behind);
        }
        if (worst > 2) return null;
        return x * 10 + worst * 6 + Math.Abs(y + h / 2.0 - _cy) * 0.5;
    }
    double? SternLoose(int x, int y, int w, int h) => x * 10 + Math.Abs(y + h / 2.0 - _cy) * 0.5;
    double? Bow(int x, int y, int w, int h)
    {
        for (int j = 0; j < h; j++) if (Mount(x + w, y + j)) return null;
        return -x * 10 + Math.Abs(y + h / 2.0 - _cy) * 0.5;
    }
    double? BowLoose(int x, int y, int w, int h)
    {
        // önü boşluğa kadar başka silahla dolu olabilir: en öndeki boş yer
        return -x * 10 + Math.Abs(y + h / 2.0 - _cy) * 0.5;
    }
    Func<int, int, int, int, double?> Near(double tx, double ty) => (x, y, w, h) =>
        Math.Abs(x + w / 2.0 - tx) + Math.Abs(y + h / 2.0 - ty) * 1.2;
    /// <summary>Üst/alt kenara yakın, boyca tx'e yakın (taret).</summary>
    Func<int, int, int, int, double?> Edge(double tx) => (x, y, w, h) =>
    {
        int gap = 0;
        for (int i = 0; i < w; i++)
        {
            int up = 0; while (Cell(x + i, y - 1 - up)) up++;
            int dn = 0; while (Cell(x + i, y + h + dn)) dn++;
            gap += Math.Min(up, dn);
        }
        return gap / (double)w * 3 + Math.Abs(x + w / 2.0 - tx) * 0.6;
    };

    Blueprint Bp() => _bp with { Parts = _parts.ToList() };
    BuildResult Build() => ShipBuilder.Build(Bp(), Cat);

    static readonly Dictionary<string, string[]> Smaller = new()
    {
        ["engine_colossus"] = new[] { "engine_titan", "engine_large", "engine_medium", "engine_small" },
        ["engine_titan"] = new[] { "engine_large", "engine_medium", "engine_small" },
        ["engine_large"] = new[] { "engine_medium", "engine_small" },
        ["engine_fusion"] = new[] { "engine_medium", "engine_small" },
        ["engine_heavy"] = new[] { "engine_medium", "engine_small" },
        ["engine_medium"] = new[] { "engine_small" },
        ["engine_afterburner"] = new[] { "engine_small" },
        ["engine_mavi"] = new[] { "engine_ion" },
        ["engine_nuclear"] = new[] { "engine_pulse", "engine_medium", "engine_small" },
        ["engine_pulse"] = new[] { "engine_small" },
        ["engine_ion_array"] = new[] { "engine_ion" },
        ["engine_torch"] = new[] { "engine_plasma", "engine_small_t3" },
        ["engine_plasma"] = new[] { "engine_small_t3" },
    };
    static readonly Dictionary<string, string> HalfReactor = new()
    {
        ["reactor_core"] = "reactor_capital", ["reactor_capital"] = "reactor_large", ["reactor_large"] = "reactor_small", ["reactor_small"] = "reactor_small",
    };

    /// <summary>Motor yalnız kıça açık yere konur; sığmayan büyük motorun yerine aynı ailenin küçüğü denenir.</summary>
    void Engines(string id, int n)
    {
        _stern = true;
        int left = n - PlaceN(id, n, Stern, orphan: false);
        if (left > 0 && Smaller.TryGetValue(id, out var chain))
            foreach (var alt in chain)
            {
                if (left <= 0) break;
                left -= PlaceN(alt, left, Stern, orphan: false);
            }
        _stern = false;
        if (left > 0) PlaceN(id, left, SternNear, orphan: false);
    }
    double? SternNear(int x, int y, int w, int h) => x + w <= _w * 0.4 ? x * 10 + Math.Abs(y + h / 2.0 - _cy) * 0.5 : null;

    /// <summary>Reaktör eksene; boyu eksene oturmuyorsa, açık büyükse aynısından, değilse bir küçüğünden yansımış çift.
    /// Dönen: eklenen güç (0 = yer yok).</summary>
    float Reactor(string id, double tx, float deficit)
    {
        float Out(string r) => Cat.Parts[r].PowerOutput;
        if (!_sym) return PlaceAny(id, Near(tx, _cy)) * Out(id);
        var sc = Near(tx, _cy);
        string half = HalfReactor.GetValueOrDefault(id, "reactor_small");
        if (deficit <= Out(half) && PlaceAxis(half, sc) > 0) return Out(half);
        if (PlaceAxis(id, sc) > 0) return Out(id);
        if (deficit > Out(id) * 1.2f && PlacePair(id, sc) > 0) return 2 * Out(id);
        if (PlaceAxis(half, sc) > 0) return Out(half);
        if (PlacePair(half, sc) > 0) return 2 * Out(half);
        if (PlaceAxis("reactor_small", sc) > 0) return Out("reactor_small");
        if (PlacePair("reactor_small", sc) > 0) return 2 * Out("reactor_small");
        return 0;
    }

    public Blueprint Run()
    {
        var kit = Kits.Of(_race, _k);
        bool hand = Silhouette.Layouts.TryGetValue(_race + "/" + _k, out var lay);
        if (hand) PlaceHand(lay.Grid, lay.Legend);
        else
        {
            // büyük gemi (v0.69): elle çapalanan ana parçalar önce, kalan donanım otomatik
            if (BigShips.Has(_race + "/" + _k)) kit = Anchor(kit);
            Auto(kit);
            Balance(kit, margin: 6f);
            Refit(Kits.Of(_race, _k));
        }
        // 7. güç dengesi: açık kapanana kadar reaktör ekle (yer kalmazsa silah sök)
        Balance(kit, margin: hand ? 0f : 6f);
        // 8. soğutma (koridorlar boş yeri doldurmadan), sonra iç düzen: koridor, kapı (yaşam odaları yukarıda kondu)
        Cooling(strip: false);
        Furnish();
        Balance(kit, margin: 0f);
        // 9. zırh: biçimli kareler + dış kenar
        Armor(kit);
        Furnish();
        Trim(kit);
        Cooling();
        // yaşam odası olan gemide en az bir koridor (test kuralı): boş kareye, yoksa düz zırhın yerine
        if (_parts.Any(p => p.Part == "quarters") && !_parts.Any(p => p.Part == InteriorFit.Corridor))
        {
            var q = _parts.First(p => p.Part == "quarters");
            if (PlaceN(InteriorFit.Corridor, 2, Near(q.X, q.Y), orphan: false) == 0 && PlaceAny(InteriorFit.Corridor, Near(q.X, q.Y)) == 0 && PickArmor() is >= 0 and var ai)
            {
                var a = _parts[ai];
                Remove(ai);
                Put(InteriorFit.Corridor, (int)MathF.Floor(a.X), (int)MathF.Floor(a.Y));
            }
        }
        return Bp();
    }

    /// <summary>Elle yerleşim ızgarasını uygular (<see cref="Silhouette.Layouts"/>).</summary>
    void PlaceHand(string[] grid, string legend)
    {
        if (grid.Length != _h || grid.Any(r => r.Length != _w)) throw new InvalidOperationException($"{_bp.Id}: yerleşim ızgarası {_w}x{_h} değil");
        var map = legend.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToDictionary(t => t[0], t => t[2..]);
        for (int y = 0; y < _h; y++)
            for (int x = 0; x < _w; x++)
            {
                if (!map.TryGetValue(grid[y][x], out var id) || _occ[x, y]) continue;
                int rot = id.EndsWith('^') ? 90 : 0;
                id = id.TrimEnd('^');
                var (w, h) = Size(id, rot);
                if (!FreeAt(x, y, w, h))
            {
                string why = "";
                for (int yy = y; yy < y + h && why.Length == 0; yy++) for (int xx = x; xx < x + w; xx++)
                    if (!Mount(xx, yy)) { why = $" ({xx},{yy}) gövde karesi değil"; break; } else if (_occ[xx, yy]) { why = $" ({xx},{yy}) dolu"; break; }
                throw new InvalidOperationException($"{_bp.Id}: {id} ({x},{y}) sığmıyor:{why}");
            }
                _stern = Cat.Parts[id].Category == PartCategory.Engine;
                Put(id, x, y, rot);
                _stern = false;
            }
    }

    bool _handReactor, _handBridge; int _handHomes;

    bool Wanted(Kits.Kit kit, string id, int already)
    {
        var cat = Cat.Parts[id].Category;
        if (cat == PartCategory.Bridge && FreeBridge) return false;
        if (cat == PartCategory.Bridge || cat == PartCategory.Reactor || id == "quarters" || id == "corridor") return true;
        int n = kit.Engines.Concat(kit.Guns).Concat(kit.Turrets).Concat(kit.Shields).Concat(kit.Extras).Where(t => t.Id == id).Sum(t => t.N);
        return already < n;
    }

    /// <summary>Elle çapaları (<see cref="BigShips"/>) koyar ve donanım tablosundan düşer.</summary>
    Kits.Kit Anchor(Kits.Kit kit)
    {
        var placed = new Dictionary<string, int>();
        foreach (var (id, x, y, rot) in BigShips.Anchors(_race + "/" + _k, Size))
        {
            // Donanımı tablo belirler, çapa yalnız yerini: tabloda kalmayan (ya da sayısı dolan) parçanın çapası atlanır.
            if (!Wanted(kit, id, placed.GetValueOrDefault(id))) continue;
            var (w, h) = Size(id, rot);
            if (!Known(id)) throw new InvalidOperationException($"{_bp.Id}: {id} bu sınıfa konamaz");
            if (!FreeAt(x, y, w, h))
            {
                string why = "";
                for (int yy = y; yy < y + h && why.Length == 0; yy++) for (int xx = x; xx < x + w; xx++)
                    if (!Mount(xx, yy)) { why = $" ({xx},{yy}) gövde karesi değil"; break; } else if (_occ[xx, yy]) { why = $" ({xx},{yy}) dolu"; break; }
                throw new InvalidOperationException($"{_bp.Id}: {id} ({x},{y}) sığmıyor:{why}");
            }
            var cat = Cat.Parts[id].Category;
            _stern = cat == PartCategory.Engine;
            Put(id, x, y, rot);
            _stern = false;
            placed[id] = placed.GetValueOrDefault(id) + 1;
            _handReactor |= id == kit.Reactor;
            _handBridge |= cat == PartCategory.Bridge;
            if (id == "quarters" || (cat == PartCategory.Bridge && InteriorFit.Crewless(_bp))) _handHomes++;
        }
        (string, int)[] Less((string Id, int N)[] a) => a.Select(t => (t.Id, Math.Max(0, t.N - placed.GetValueOrDefault(t.Id)))).Where(t => t.Item2 > 0).ToArray();
        return kit with
        {
            Engines = Less(kit.Engines),
            Guns = Less(kit.Guns), Turrets = Less(kit.Turrets), Shields = Less(kit.Shields), Extras = Less(kit.Extras),
        };
    }

    void Auto(Kits.Kit kit)
    {
        // 1. motorlar: kıçta küme
        foreach (var (id, n) in kit.Engines) Engines(id, n);
        // 2. reaktör motorların önünde eksende, köprü öne yakın eksende
        float need = 4f;
        foreach (var (id, n) in kit.Engines.Concat(kit.Guns).Concat(kit.Turrets).Concat(kit.Shields).Concat(kit.Extras))
            if (Known(id)) need += Cat.Parts[id].PowerDraw * n;
        // küçük gemide yer dar: gücün tamamı baştan ayrılır; büyükte ilk reaktör konur, kalanı silahlardan sonra (Balance)
        for (int guard = 0; guard < (_k == 1 ? 3 : 1) && need > 0 && !_handReactor; guard++)
        {
            float got = Reactor(kit.Reactor, _w * 0.36, need);
            if (got <= 0) break;
            need -= got;
        }
        if (!_handBridge && PlaceN(kit.Bridge, 1, Near(_w * BridgeAt, _cy), turn: true) == 0) PlaceN("bridge", 1, Near(_w * BridgeAt, _cy), turn: true);
        // 3. ev: tayfalı gemide yaşam odaları eksenin iki yanında boya yayılır (müdahale süresi), tayfasız Sayıcılarda ek köprü düğümleri
        bool crewless = InteriorFit.Crewless(_bp);
        int homes = _k switch { <= 1 => crewless ? 0 : 1, 2 => 1, 3 => 2, 4 => 4, _ => 6 };
        if (!crewless) homes = Math.Max(homes, InteriorFit.WantedQuarters(_hull));
        homes = Math.Max(0, homes - _handHomes) + ExtraHomes;
        string home = crewless ? kit.Bridge : "quarters";
        int groups = (homes + 1) / 2;
        for (int i = 0, left = homes; i < groups; i++)
        {
            double t = groups == 1 ? 0.5 : 0.2 + 0.6 * i / (groups - 1.0);
            left -= Math.Max(1, PlaceN(home, Math.Min(2, left), Near(_w * t, _cy), turn: crewless));
        }
        // yük gemisinde ambar silahtan önce gelir (yer kalmazsa silah azalır, ambar değil)
        if (_k == 0) foreach (var (id, n) in kit.Extras) PlaceN(id, n, Near(_w * 0.42, _cy));
        // 4. sabit silahlar burunda (ilk tür en önde)
        foreach (var (id, n) in kit.Guns) PlaceN(id, n, Bow, BowLoose, even: true);
        // 5. taretler: iki bordada karşılıklı, boya eşit aralıkla (büyükler önce); nokta savunma baş ve kıç omuzlarda
        foreach (var (id, n) in kit.Turrets.OrderByDescending(t => Known(t.Id) ? Cat.Parts[t.Id].Width : 0))
        {
            bool pd = Cat.Parts.TryGetValue(id, out var td) && td.HasTag("pd");
            int pairs = n / 2;
            for (int i = 0; i < pairs; i++)
            {
                double t = pd ? (i % 2 == 0 ? 0.82 - 0.1 * (i / 2) : 0.2 + 0.1 * (i / 2)) : 0.24 + 0.56 * (i + 0.5) / pairs;
                if (PlaceN(id, 2, Edge(_w * t)) == 0) break;
            }
            if (n % 2 == 1) PlaceN(id, 1, Near(_w * 0.5, _cy));
        }
        // 6. kalkanlar gövde ortasında; ekler: manevra iticileri bordada, ötekiler ortada
        foreach (var (id, n) in kit.Shields) PlaceN(id, n, Near(_w * 0.48, _cy));
        if (_k != 0) foreach (var (id, n) in kit.Extras)
            PlaceN(id, n, id.StartsWith("thruster") ? Edge(_w * 0.7) : Near(_w * 0.42, _cy));
        // karşılığı boş kalan tek parçanın eşine küçük ambar: iki yan aynı görünsün
        foreach (var sl in _pending) if (sl.w == 2 && sl.h == 2 && FreeAt(sl.x, sl.y, 2, 2)) Put("cargo_bay", sl.x, sl.y);
        _pending.Clear();
    }

    /// <summary>
    /// v0.70: ilk yerleşimde güç baştan ayrıldığı için dar gövdede reaktör fazlası kalıyor, kalkan ve taret sığmıyordu.
    /// Fazla reaktör sökülür (güç payı 6 kalacak kadar), sonra donanım tablosundan eksik kalanlar yeniden denenir.
    /// </summary>
    void Refit(Kits.Kit full)
    {
        float Power() => Build().Design!.Stats.PowerBalance;
        for (int idx = _parts.Count - 1; idx >= 0; idx--)
        {
            if (idx >= _parts.Count || Cat.Parts[_parts[idx].Part].Category != PartCategory.Reactor) continue;
            var keep = _parts.ToList(); var occ = (bool[,])_occ.Clone();
            Remove(idx);
            if (Power() >= 6f && _parts.Any(p => Cat.Parts[p.Part].Category == PartCategory.Reactor)) continue;
            _parts.Clear(); _parts.AddRange(keep); Array.Copy(occ, _occ, occ.Length);
        }
        int Have(string id) => _parts.Count(p => p.Part == id);
        foreach (var (id, n) in full.Shields) if (Known(id) && n > Have(id)) PlaceN(id, n - Have(id), Near(_w * 0.48, _cy));
        foreach (var (id, n) in full.Turrets.OrderByDescending(t => Known(t.Id) ? Cat.Parts[t.Id].Width : 0))
        {
            if (!Known(id)) continue;
            for (int i = 0; i < 6 && n - Have(id) >= 2; i++)
                if (PlaceN(id, 2, Edge(_w * (0.3 + 0.1 * i))) == 0 && i >= 5) break;
            if (n - Have(id) == 1) PlaceN(id, 1, Near(_w * 0.5, _cy));
        }
        foreach (var (id, n) in full.Guns) if (Known(id) && n > Have(id)) PlaceN(id, n - Have(id), Bow, BowLoose, even: true);
        if (_k != 0) foreach (var (id, n) in full.Extras) if (Known(id) && n > Have(id))
            PlaceN(id, n - Have(id), id.StartsWith("thruster") ? Edge(_w * 0.7) : Near(_w * 0.42, _cy));
        _pending.Clear();
    }

    void Balance(Kits.Kit kit, float margin)
    {
        for (int guard = 0; guard < 40; guard++)
        {
            var st = Build().Design!.Stats;
            if (st.PowerBalance >= margin) return;
            if (Reactor(kit.Reactor, _w * 0.45, margin - st.PowerBalance) > 0) continue;
            if (PlaceAny("reactor_small", Near(_w * 0.45, _cy)) > 0) continue;
            // yer yok: en çok güç çeken silahı (eşiyle) sök
            int gi = -1; float worst = 0;
            for (int i = 0; i < _parts.Count; i++)
            {
                var d = Cat.Parts[_parts[i].Part];
                if (d.IsGun && d.PowerDraw > worst) { worst = d.PowerDraw; gi = i; }
            }
            // v0.70: kalkan en son sökülür (önceden en çok güç çeken parça olarak ilk o gidiyordu)
            if (gi < 0) gi = _parts.FindLastIndex(p => Cat.Parts[p.Part].Category == PartCategory.Shield);
            if (gi < 0) return;
            Remove(gi);
        }
    }

    (int x0, int y0, int w, int h) Rect(PartPlacement p)
    {
        var (w, h) = Size(p.Part, p.Rot);
        return ((int)MathF.Round(p.X - w / 2f), (int)MathF.Round(p.Y - h / 2f), w, h);
    }

    /// <summary>Parçayı ve (simetrik gövdede) eksenin karşısındaki eşini söker.</summary>
    void Remove(int i)
    {
        var p = _parts[i];
        int j = -1;
        if (_sym && MathF.Abs(_h - p.Y - p.Y) > 0.01f)
            j = _parts.FindIndex(q => q.Part == p.Part && q.Rot == p.Rot && MathF.Abs(q.X - p.X) < 0.01f && MathF.Abs(q.Y - (_h - p.Y)) < 0.01f);
        foreach (int k in new[] { i, j }.Where(k => k >= 0).OrderByDescending(k => k))
        {
            var (x0, y0, w, h) = Rect(_parts[k]);
            for (int y = y0; y < y0 + h; y++) for (int x = x0; x < x0 + w; x++) _occ[x, y] = false;
            _parts.RemoveAt(k);
        }
    }

    void Furnish()
    {
        var (parts, _, _, _) = InteriorFit.Furnish(Bp(), Cat);
        // Furnish zırhı kapıya çevirebilir: listeyi olduğu gibi al
        _parts.Clear(); _parts.AddRange(parts);
        foreach (var p in _parts)
        {
            var (x0, y0, w, h) = Rect(p);
            for (int y = y0; y < y0 + h; y++) for (int x = x0; x < x0 + w; x++) if (x >= 0 && y >= 0 && x < _w && y < _h) _occ[x, y] = true;
        }
        if (!_sym) return;
        // koridorlar en kısa yolu izler ve tek yana düşer: eksenin karşısındaki boş kareye de aynısı döşenir
        foreach (var p in _parts.Where(p => p.Part == InteriorFit.Corridor).ToList())
        {
            int x = (int)MathF.Floor(p.X), y = (int)MathF.Floor(p.Y), my = _h - 1 - y;
            if (my != y && FreeAt(x, my, 1, 1)) Put(InteriorFit.Corridor, x, my);
        }
    }

    void Armor(Kits.Kit kit)
    {
        string suffix = _k >= 3 ? "_t4" : "";
        bool patchy = _race == "korsan";
        int rows = _sym ? (_h + 1) / 2 : _h;
        for (int y = 0; y < rows; y++)
            for (int x = 0; x < _w; x++)
            {
                int my = _h - 1 - y;
                bool both = _sym && my != y;
                char c = _hull.CellAt(x, y);
                if (CellShapes.IsShaped(c))
                {
                    if (patchy && _rng.Next(3) == 0) continue; // yamalı: bazı köşeler çıplak
                    Shaped(x, y, suffix);
                    if (both) Shaped(x, my, suffix);
                    continue;
                }
                if (c != '#' || _occ[x, y]) continue;
                bool edge = !Cell(x - 1, y) || !Cell(x + 1, y) || !Cell(x, y - 1) || !Cell(x, y + 1);
                if (!edge) continue;
                // motorun arkası (egzoz) ve sabit silahın önü açık kalır
                if (BehindEngine(x, y) || FrontOfGun(x, y)) continue;
                if (_rng.NextDouble() > kit.ArmorCover) continue;
                string a = patchy && _rng.Next(3) == 0 ? "armor_plate" : kit.Armor;
                Put(a, x, y);
                if (both && FreeAt(x, my, 1, 1)) Put(a, x, my);
            }
    }

    void Shaped(int x, int y, string suffix)
    {
        char c = _hull.CellAt(x, y);
        if (!CellShapes.IsShaped(c)) return;
        _parts.Add(new PartPlacement("armor_" + CellShapes.Families[CellShapes.Family(c)] + suffix, x + 0.5f, y + 0.5f, CellShapes.Orient(c) * 90));
    }

    bool BehindEngine(int x, int y) => _parts.Any(p => Cat.Parts[p.Part].Category == PartCategory.Engine && p.X > x && p.X - x < 4 && Math.Abs(p.Y - (y + 0.5f)) < Size(p.Part, p.Rot).h / 2f);
    bool FrontOfGun(int x, int y) => _parts.Any(p => Cat.Parts[p.Part].Category == PartCategory.Weapon && p.X < x && Math.Abs(p.Y - (y + 0.5f)) < Size(p.Part, p.Rot).h / 2f);

    /// <summary>Kütle sınırı aşılırsa: önce düz zırh, sonra ek parça, en son taret sökülür (hep eşiyle). İkmal yolu kesilirse zırh açılır.</summary>
    void Trim(Kits.Kit kit)
    {
        for (int guard = 0; guard < 400; guard++)
        {
            var r = Build();
            var st = r.Design!.Stats;
            bool over = st.Mass > st.MassLimit;
            var a = InteriorFit.Audit(Bp(), Cat);
            bool cut = a.Blocked > 0 || a.Unreached > 0;
            if (!over && !cut) break;
            int idx = PickArmor();
            if (idx < 0)
            {
                idx = _parts.FindLastIndex(p => Cat.Parts[p.Part].Category is PartCategory.Cargo or PartCategory.Hangar || Cat.Parts[p.Part].HasTag("capacitor"));
                if (idx < 0) idx = _parts.FindLastIndex(p => Cat.Parts[p.Part].Category == PartCategory.Turret);
                if (idx < 0) break;
            }
            Remove(idx);
        }
        Balance(kit, 0f);
    }

    /// <summary>Isı: silahlar en az 45 sn aşırı ısınmadan ateş edebilsin. Boş yere, yoksa düz zırhın yerine radyatör; o da yoksa silah sökülür.</summary>
    void Cooling(bool strip = true)
    {
        for (int guard = 0; guard < 80; guard++)
        {
            var d = Build().Design!;
            if (Heat.TimeToOverheat(d) >= 45f && d.Stats.Mass <= d.Stats.MassLimit) return;
            if (d.Stats.Mass <= d.Stats.MassLimit && PlaceN("radiator", 2, Edge(_w * (0.25 + 0.5 * (guard % 3) / 2.0)), orphan: false) > 0) continue;
            if (!strip) return;
            int a = PickArmor();
            if (a >= 0)
            {
                var p = _parts[a];
                int x = (int)MathF.Floor(p.X), y = (int)MathF.Floor(p.Y), my = _h - 1 - y;
                Remove(a);
                if (d.Stats.Mass > d.Stats.MassLimit) continue;
                Put("radiator", x, y);
                if (_sym && my != y && FreeAt(x, my, 1, 1)) Put("radiator", x, my);
                continue;
            }
            int g = _parts.FindLastIndex(p => Cat.Parts[p.Part].IsGun && !Cat.Parts[p.Part].HasTag("pd"));
            if (g < 0) return;
            Remove(g);
        }
    }

    int PickArmor()
    {
        var c = new List<int>();
        for (int i = 0; i < _parts.Count; i++)
        {
            var d = Cat.Parts[_parts[i].Part];
            if (d.Category == PartCategory.Armor && d.Shape is null && !d.HasTag("door")) c.Add(i);
        }
        return c.Count == 0 ? -1 : c[_rng.Next(c.Count)];
    }
}
