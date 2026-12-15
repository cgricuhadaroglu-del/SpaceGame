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
        _sym = race != "korsan";
        _cy = _h / 2f;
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
    }

    /// <summary>En düşük puanlı boş yere koyar; simetrik ırkta eksenin karşısına eşini de koyar. Dönen: konan adet.</summary>
    int Place(string id, Func<int, int, int, int, double?> score, bool pair = true, int rot = 0)
    {
        if (!Cat.Parts.TryGetValue(id, out var def) || def.MinClass > _hull.SizeClass) return 0;
        var (w, h) = Size(id, rot);
        (int x, int y)? best = null; double bs = double.MaxValue;
        for (int y = 0; y + h <= _h; y++)
            for (int x = 0; x + w <= _w; x++)
            {
                if (!FreeAt(x, y, w, h)) continue;
                if (score(x, y, w, h) is not { } s) continue;
                s += 0.001 * y; // eşitlikte üstten başla (belirleyici)
                if (s < bs) { bs = s; best = (x, y); }
            }
        if (best is not { } b) return 0;
        Put(id, b.x, b.y, rot);
        int n = 1;
        if (_sym && pair)
        {
            int my = _h - b.y - h;
            if (my != b.y && FreeAt(b.x, my, w, h)) { Put(id, b.x, my, rot); n++; }
        }
        return n;
    }

    void PlaceN(string id, int count, Func<int, int, int, int, double?> score, Func<int, int, int, int, double?>? fallback = null)
    {
        int n = 0, guard = 0;
        while (n < count && guard++ < 64)
        {
            int got = Place(id, score, pair: count - n >= 2);
            if (got == 0 && fallback is not null) got = Place(id, fallback, pair: count - n >= 2);
            if (got == 0) break;
            n += got;
        }
    }

    // ---- puanlar ----
    double? Stern(int x, int y, int w, int h)
    {
        // kıça açık: solundaki kareler takılabilir kare değil
        for (int j = 0; j < h; j++) if (Mount(x - 1, y + j)) return null;
        return x * 10 + Math.Abs(y + h / 2.0 - _cy) * 0.5;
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

    public Blueprint Run()
    {
        var kit = Kits.Of(_race, _k);
        // 1. motorlar (kıçta)
        foreach (var (id, n) in kit.Engines) PlaceN(id, n, Stern, SternLoose);
        // 2. köprü, reaktör
        if (Place(kit.Bridge, Near(_w * 0.62, _cy), pair: false) == 0) Place("bridge", Near(_w * 0.62, _cy), pair: false);
        Place(kit.Reactor, Near(_w * 0.38, _cy), pair: false);
        // 3. ev: tayfalı gemide yaşam odaları boya yayılır (müdahale süresi), tayfasız Sayıcılarda ek köprü düğümleri
        bool crewless = InteriorFit.Crewless(_bp);
        int homes = _k switch { <= 1 => crewless ? 0 : 1, 2 => 1, 3 => 2, 4 => 4, _ => 6 };
        for (int i = 0; i < homes; i++)
        {
            double t = homes == 1 ? 0.5 : 0.18 + 0.64 * i / (homes - 1.0);
            double ty = _cy + (i % 2 == 0 ? -1 : 1) * _h * 0.18 * (homes > 2 ? 1 : 0);
            if (crewless) Place(kit.Bridge, Near(_w * t, ty), pair: false);
            else Place("quarters", Near(_w * t, ty), pair: false);
        }
        // 4. sabit silahlar (burunda), kalkan
        foreach (var (id, n) in kit.Guns) PlaceN(id, n, Bow, BowLoose);
        int si = 0;
        foreach (var (id, n) in kit.Shields)
            for (int i = 0; i < n; i++) { Place(id, Near(_w * (0.3 + 0.4 * ((si % 3) / 2.0)), _cy), pair: false); si++; }
        // 5. taretler: boya yayılmış, kenarda
        foreach (var (id, n) in kit.Turrets)
        {
            int placed = 0, slot = 0, slots = Math.Max(1, (n + 1) / 2);
            while (placed < n && slot < slots * 3)
            {
                double t = 0.22 + 0.6 * ((slot % slots) + 0.5) / slots;
                int got = Place(id, Edge(_w * t), pair: n - placed >= 2);
                if (got == 0) break;
                placed += got; slot++;
            }
        }
        // 6. ekler
        foreach (var (id, n) in kit.Extras)
        {
            bool thr = id.StartsWith("thruster");
            for (int i = 0; i < n; i++)
                if (thr) Place(id, Edge(_w * (i % 2 == 0 ? 0.75 : 0.3)), pair: n - i >= 2);
                else Place(id, Near(_w * (0.35 + 0.1 * i), _cy), pair: false);
        }
        // 7. güç dengesi: açık kapanana kadar reaktör ekle (yer kalmazsa küçük reaktör, o da yoksa silah sök)
        Balance(kit, margin: 6f);
        // 8. iç düzen: yaşam odası, koridor, kapı
        Furnish();
        Balance(kit, margin: 0f);
        // 9. zırh: biçimli kareler + dış kenar
        Armor(kit);
        Furnish();
        Trim(kit);
        Cooling();
        return Bp();
    }

    void Balance(Kits.Kit kit, float margin)
    {
        for (int guard = 0; guard < 40; guard++)
        {
            var st = Build().Design!.Stats;
            if (st.PowerBalance >= margin) return;
            if (Place(kit.Reactor, Near(_w * 0.45, _cy), pair: false) > 0) continue;
            if (kit.Reactor != "reactor_large" && Place("reactor_large", Near(_w * 0.45, _cy), pair: false) > 0) continue;
            if (Place("reactor_small", Near(_w * 0.45, _cy), pair: false) > 0) continue;
            // yer yok: en çok güç çeken silahı sök
            int gi = -1; float worst = 0;
            for (int i = 0; i < _parts.Count; i++)
            {
                var d = Cat.Parts[_parts[i].Part];
                if ((d.IsGun || d.Category == PartCategory.Shield) && d.PowerDraw > worst) { worst = d.PowerDraw; gi = i; }
            }
            if (gi < 0) return;
            Remove(gi);
        }
    }

    void Remove(int i)
    {
        var p = _parts[i];
        var (w, h) = Size(p.Part, p.Rot);
        int x0 = (int)MathF.Round(p.X - w / 2f), y0 = (int)MathF.Round(p.Y - h / 2f);
        for (int y = y0; y < y0 + h; y++) for (int x = x0; x < x0 + w; x++) _occ[x, y] = false;
        _parts.RemoveAt(i);
    }

    void Furnish()
    {
        var (parts, _, _, _) = InteriorFit.Furnish(Bp(), Cat);
        for (int i = _parts.Count; i < parts.Count; i++)
        {
            var p = parts[i];
            var (w, h) = Size(p.Part, p.Rot);
            int x0 = (int)MathF.Round(p.X - w / 2f), y0 = (int)MathF.Round(p.Y - h / 2f);
            for (int y = y0; y < y0 + h; y++) for (int x = x0; x < x0 + w; x++) if (x >= 0 && y >= 0 && x < _w && y < _h) _occ[x, y] = true;
        }
        // Furnish zırhı kapıya çevirebilir: listeyi olduğu gibi al
        _parts.Clear(); _parts.AddRange(parts);
    }

    readonly List<int> _armorIdx = new();

    void Armor(Kits.Kit kit)
    {
        string suffix = _k >= 3 ? "_t4" : "";
        bool patchy = _race == "korsan";
        for (int y = 0; y < _h; y++)
            for (int x = 0; x < _w; x++)
            {
                char c = _hull.CellAt(x, y);
                if (CellShapes.IsShaped(c))
                {
                    if (patchy && _rng.Next(3) == 0) continue; // yamalı: bazı köşeler çıplak
                    string id = "armor_" + CellShapes.Families[CellShapes.Family(c)] + suffix;
                    _parts.Add(new PartPlacement(id, x + 0.5f, y + 0.5f, CellShapes.Orient(c) * 90));
                    continue;
                }
                if (c != '#' || _occ[x, y]) continue;
                bool edge = !Cell(x - 1, y) || !Cell(x + 1, y) || !Cell(x, y - 1) || !Cell(x, y + 1);
                if (!edge) continue;
                // motorun arkası (egzoz) ve sabit silahın önü açık kalır
                if (BehindEngine(x, y) || FrontOfGun(x, y)) continue;
                if (_rng.NextDouble() > kit.ArmorCover) continue;
                string a = patchy && _rng.Next(3) == 0 ? "armor_plate" : kit.Armor;
                _parts.Add(new PartPlacement(a, x + 0.5f, y + 0.5f, 0));
                _occ[x, y] = true;
            }
    }

    bool BehindEngine(int x, int y) => _parts.Any(p => Cat.Parts[p.Part].Category == PartCategory.Engine && p.X > x && p.X - x < 4 && Math.Abs(p.Y - (y + 0.5f)) < Size(p.Part, p.Rot).h / 2f);
    bool FrontOfGun(int x, int y) => _parts.Any(p => Cat.Parts[p.Part].Category == PartCategory.Weapon && p.X < x && Math.Abs(p.Y - (y + 0.5f)) < Size(p.Part, p.Rot).h / 2f);

    /// <summary>Kütle sınırı aşılırsa: önce düz zırh, sonra ek parça, en son taret sökülür. İkmal yolu kesilirse zırh açılır.</summary>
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
    void Cooling()
    {
        for (int guard = 0; guard < 80; guard++)
        {
            var d = Build().Design!;
            if (Heat.TimeToOverheat(d) >= 45f && d.Stats.Mass <= d.Stats.MassLimit) return;
            if (d.Stats.Mass <= d.Stats.MassLimit && Place("radiator", Edge(_w * (0.25 + 0.5 * (guard % 3) / 2.0)), pair: true) > 0) continue;
            int a = PickArmor();
            if (a >= 0)
            {
                var p = _parts[a];
                Remove(a);
                if (d.Stats.Mass <= d.Stats.MassLimit) Put("radiator", (int)MathF.Floor(p.X), (int)MathF.Floor(p.Y));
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
