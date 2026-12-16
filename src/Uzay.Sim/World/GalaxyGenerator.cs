using System.Numerics;
using Uzay.Sim.Data;

namespace Uzay.Sim.World;

/// <summary>
/// Seed'den galaksi üretir (karar 28, 354, 362-363, 105). Aynı seed + aynı GalaxyDef + aynı
/// GeneratorVersion hep aynı galaksiyi verir; kayıt bu yüzden yalnız seed ve değişen durumu tutar.
/// Başlangıç sistemi dilimdeki el yapımı sistemdir (economy.json), üretici onu bir cumhuriyet başkentine koyar.
/// </summary>
public static class GalaxyGenerator
{
    /// <summary>Güncel dünya düzeltme adımı (yeni oyunlar bununla kurulur; eski kayıt kendi adımıyla).</summary>
    public const int CurrentRev = 3;

    public static Galaxy Generate(GalaxyDef def, EconomyDef start, int seed, int rev = CurrentRev)
    {
        var rng = new Random(unchecked(seed * 7919 + def.GeneratorVersion * 104729));
        int n = Math.Max(2, def.SystemCount);
        var galaxy = new Galaxy { Seed = seed, GeneratorVersion = def.GeneratorVersion, WorldRev = rev, Def = def };

        // --- 1. harita konumları: diskte, aralıklı ---
        float radius = def.MapRadius * MathF.Sqrt(n / 24f) / MathF.Sqrt(MathF.Max(def.Density, 0.1f));
        float minD = radius * 1.7f / MathF.Sqrt(n);
        var pts = new List<Vector2>();
        for (int tries = 0; pts.Count < n; tries++)
        {
            if (tries > 0 && tries % 3000 == 0) minD *= 0.9f;
            float a = (float)(rng.NextDouble() * MathF.Tau);
            float r = MathF.Sqrt((float)rng.NextDouble()) * radius;
            var p = new Vector2(MathF.Cos(a) * r, MathF.Sin(a) * r);
            if (pts.All(q => Vector2.Distance(p, q) >= minD)) pts.Add(p);
        }

        // --- 2. kapı ağı: kesişmeyen, bağlı, sistem başına en çok MaxGates ---
        var edges = BuildEdges(pts, def, rng, minD);

        // --- 3. sahipler ve tehlike ---
        var adj = Enumerable.Range(0, n).Select(_ => new List<int>()).ToArray();
        foreach (var (a, b) in edges) { adj[a].Add(b); adj[b].Add(a); }
        var owners = AssignOwners(def, adj, rng, out int startSystem);

        // --- 4. sistemler ---
        var usedNames = new HashSet<string>();
        int asteroidId = 1;
        for (int i = 0; i < n; i++)
        {
            var owner = owners[i];
            var kind = owner is null ? FactionKind.None : def.Factions.First(f => f.Id == owner).Kind;
            int danger = kind switch { FactionKind.Republic => 0, FactionKind.Pirate => 2, _ => 1 };
            bool isStart = i == startSystem;
            var sys = new StarSystem
            {
                Id = i,
                Name = MakeName(def, rng, usedNames),
                MapPosition = pts[i],
                StarType = Pick(rng, def.StarTypes, s => s.Weight)?.Id ?? "yellow",
                StarPosition = isStart ? new Vector2(150, -170) : Vector2.Zero,
                Owner = owner ?? "none",
                Danger = danger,
            };
            galaxy.Systems.Add(sys);

            foreach (int nb in adj[i].OrderBy(x => x))
            {
                var dir = Vector2.Normalize(pts[nb] - pts[i]);
                sys.Gates.Add(new Gate { Id = $"g{i}_{nb}", System = i, ToSystem = nb, Position = dir * def.GateDistance });
            }

            int planets = rng.Next(def.PlanetsMin, def.PlanetsMax + 1);
            float orbit = 45;
            for (int k = 0; k < planets; k++)
            {
                orbit += 18 + (float)rng.NextDouble() * 22;
                string ptype = Pick(rng, def.PlanetTypes, p => p.Weight)?.Id ?? "rock";
                float pang = (float)(rng.NextDouble() * MathF.Tau);
                // 14.12 ölçek: boyut türe göre (gaz devi en iri, kayalık/lav küçük); rastgele sayı akışı değişmez, eski kayıtlar aynı yerde kalır
                float u = (float)rng.NextDouble();
                float psize = ptype switch { "gas" => 10f + u * 4f, "ice" or "ocean" => 5.5f + u * 4.5f, _ => 4f + u * 5f };
                sys.Planets.Add(new Planet(ptype, orbit, pang, psize));
            }

            if (isStart)
            {
                sys.Stations.AddRange(start.Stations.Select(d => new Station(d)));
                foreach (var f in start.Fields) FillField(sys.Asteroids, f, rng, ref asteroidId);
            }
            else
            {
                GenerateStations(def, sys, kind, rng);
                GenerateFields(def, sys, kind, rng, ref asteroidId);
            }
        }
        galaxy.StartSystem = startSystem;
        PlaceNests(galaxy, seed);
        PlaceRareZone(galaxy, adj, seed);
        Nebulae.Place(galaxy, seed);
        Lore.Place(galaxy, seed);
        Hazards.Place(galaxy, seed);
        if (rev >= 1) PlaceElders(galaxy, adj, seed, rev);
        if (rev >= 3) SpaceWeather.Place(galaxy);
        return galaxy;
    }

    /// <summary>Tek sistemlik "galaksi": dilim ve eski testler için (kapı yok).</summary>
    public static Galaxy SingleSystem(EconomyDef eco)
    {
        var galaxy = new Galaxy { Seed = eco.Seed, Def = new GalaxyDef { SystemCount = 1 } };
        var sys = new StarSystem { Id = 0, Name = "Uzay", StarType = "yellow", Owner = "none", StarPosition = new Vector2(150, -170) };
        sys.Stations.AddRange(eco.Stations.Select(d => new Station(d)));
        var rng = new Random(eco.Seed);
        int id = 1;
        foreach (var f in eco.Fields) FillField(sys.Asteroids, f, rng, ref id);
        galaxy.Systems.Add(sys);
        return galaxy;
    }

    public static void FillField(List<Asteroid> into, AsteroidFieldDef f, Random rng, ref int nextId)
    {
        float totalW = f.Goods.Sum(g => g.Weight);
        for (int i = 0; i < f.Count; i++)
        {
            float ang = (float)(rng.NextDouble() * MathF.Tau);
            float dist = MathF.Sqrt((float)rng.NextDouble()) * f.Radius;
            float pick = (float)rng.NextDouble() * totalW;
            string good = f.Goods[^1].Good;
            foreach (var g in f.Goods) { if (pick < g.Weight) { good = g.Good; break; } pick -= g.Weight; }
            float amount = f.MinAmount + (float)rng.NextDouble() * (f.MaxAmount - f.MinAmount);
            into.Add(new Asteroid
            {
                Id = nextId++,
                Position = new Vector2(f.X + MathF.Cos(ang) * dist, f.Y + MathF.Sin(ang) * dist),
                Radius = 1.2f + amount / f.MaxAmount * 2.6f,
                Good = good,
                Amount = amount,
                StartAmount = amount,
                Variant = rng.Next(3),
            });
        }
    }

    // ------------------------------------------------------------------ ağ

    private static List<(int a, int b)> BuildEdges(List<Vector2> pts, GalaxyDef def, Random rng, float minD)
    {
        int n = pts.Count;
        var cands = new List<(int a, int b, float d)>();
        for (int i = 0; i < n; i++)
            for (int j = i + 1; j < n; j++)
                cands.Add((i, j, Vector2.Distance(pts[i], pts[j])));
        cands.Sort((x, y) => x.d.CompareTo(y.d));

        var parent = Enumerable.Range(0, n).ToArray();
        int Find(int x) { while (parent[x] != x) x = parent[x] = parent[parent[x]]; return x; }
        var deg = new int[n];
        var edges = new List<(int a, int b)>();

        bool Ok((int a, int b, float d) c, bool limitDegree)
        {
            if (limitDegree && (deg[c.a] >= def.MaxGates || deg[c.b] >= def.MaxGates)) return false;
            if (edges.Any(e => (e.a == c.a && e.b == c.b) || (e.a == c.b && e.b == c.a))) return false;
            if (edges.Any(e => Crosses(pts[c.a], pts[c.b], pts[e.a], pts[e.b], c.a, c.b, e.a, e.b))) return false;
            // hat başka bir yıldızın üstünden geçmesin
            for (int k = 0; k < n; k++)
                if (k != c.a && k != c.b && SegDist(pts[k], pts[c.a], pts[c.b]) < minD * 0.35f) return false;
            return true;
        }
        void Add(int a, int b) { edges.Add((a, b)); deg[a]++; deg[b]++; parent[Find(a)] = Find(b); }

        // ağaç (Kruskal), önce derece sınırıyla; bağlanmayan kalırsa sınırsız
        foreach (bool limit in new[] { true, false })
            foreach (var c in cands)
                if (Find(c.a) != Find(c.b) && Ok(c, limit)) Add(c.a, c.b);
        // son çare: yıldız üstü kuralını da gevşet (çok sık galakside)
        foreach (var c in cands)
            if (Find(c.a) != Find(c.b) && !edges.Any(e => Crosses(pts[c.a], pts[c.b], pts[e.a], pts[e.b], c.a, c.b, e.a, e.b)))
                Add(c.a, c.b);

        // ek hatlar: kısa, kesişmeyen; döngü ve alternatif rota
        foreach (var c in cands)
        {
            if (c.d > minD * 2.4f) break;
            if (Find(c.a) == Find(c.b) && rng.NextDouble() < def.ExtraGateChance && Ok(c, true))
                Add(c.a, c.b);
        }
        return edges;
    }

    private static bool Crosses(Vector2 p1, Vector2 p2, Vector2 q1, Vector2 q2, int a1, int a2, int b1, int b2)
    {
        if (a1 == b1 || a1 == b2 || a2 == b1 || a2 == b2) return false; // ortak uç
        static float Cross(Vector2 o, Vector2 a, Vector2 b) => (a.X - o.X) * (b.Y - o.Y) - (a.Y - o.Y) * (b.X - o.X);
        float d1 = Cross(q1, q2, p1), d2 = Cross(q1, q2, p2), d3 = Cross(p1, p2, q1), d4 = Cross(p1, p2, q2);
        return ((d1 > 0) != (d2 > 0)) && ((d3 > 0) != (d4 > 0));
    }

    private static float SegDist(Vector2 p, Vector2 a, Vector2 b)
    {
        var ab = b - a;
        float t = Math.Clamp(Vector2.Dot(p - a, ab) / MathF.Max(ab.LengthSquared(), 1e-6f), 0, 1);
        return Vector2.Distance(p, a + ab * t);
    }

    // ------------------------------------------------------------------ sahipler

    private static int[] Bfs(List<int>[] adj, int from)
    {
        var d = Enumerable.Repeat(int.MaxValue, adj.Length).ToArray();
        d[from] = 0;
        var q = new Queue<int>();
        q.Enqueue(from);
        while (q.Count > 0)
        {
            int c = q.Dequeue();
            foreach (var x in adj[c])
                if (d[x] == int.MaxValue) { d[x] = d[c] + 1; q.Enqueue(x); }
        }
        return d;
    }

    /// <summary>
    /// İki (ya da daha çok) cumhuriyet başkenti (küçük güçler dahil, onların kotası küçük) birbirinden uzağa, korsan çekirdeği ikisinden de uzağa.
    /// Cumhuriyet başkentine yakın sistemler onundur; ortada kalanlar sahipsiz sınır.
    /// </summary>
    private static string?[] AssignOwners(GalaxyDef def, List<int>[] adj, Random rng, out int startSystem)
    {
        int n = adj.Length;
        var owners = new string?[n];
        var republics = def.Factions.Where(f => f.Kind == FactionKind.Republic && !f.Minor && !f.Elder).ToList();
        var minors = def.Factions.Where(f => f.Kind == FactionKind.Republic && f.Minor && !f.Elder).ToList();
        var pirate = def.Factions.FirstOrDefault(f => f.Kind == FactionKind.Pirate);
        startSystem = rng.Next(n);
        if (republics.Count == 0) return owners;

        var capitals = new List<int> { startSystem };
        var dists = new List<int[]> { Bfs(adj, startSystem) };
        while (capitals.Count < republics.Count && capitals.Count < n)
        {
            int best = Enumerable.Range(0, n).Where(i => !capitals.Contains(i))
                .OrderByDescending(i => dists.Min(d => d[i])).ThenBy(i => i).First();
            capitals.Add(best);
            dists.Add(Bfs(adj, best));
        }
        int reach = Math.Max(2, n / 8);
        int[]? pd = null;
        if (pirate is not null && n >= 6)
        {
            int core = Enumerable.Range(0, n).Where(i => !capitals.Contains(i))
                .OrderByDescending(i => dists.Min(d => d[i])).ThenBy(i => i).First();
            pd = Bfs(adj, core);
        }
        // korsan bölgesi: çekirdek + komşuları
        for (int i = 0; i < n; i++)
            if (pd is not null && pd[i] <= 1 && !capitals.Contains(i)) owners[i] = pirate!.Id;
        // cumhuriyetler: yakından uzağa, her biri en çok kota kadar sistem alır; eşit uzaklık sınır olur
        int quota = Math.Max(2, (int)MathF.Round(n * 0.3f));
        int minorQuota = Math.Max(1, (int)MathF.Round(n * 0.08f));
        var counts = new int[capitals.Count];
        var order = Enumerable.Range(0, n).Where(i => owners[i] is null)
            .OrderBy(i => dists.Min(d => d[i])).ThenBy(i => i);
        foreach (int i in order)
        {
            int bestR = -1, bestD = int.MaxValue;
            bool tie = false;
            for (int r = 0; r < capitals.Count; r++)
            {
                int d = dists[r][i];
                if (d < bestD) { bestD = d; bestR = r; tie = false; }
                else if (d == bestD) tie = true;
            }
            if (bestD > reach || tie || counts[bestR] >= quota) continue;
            owners[i] = republics[bestR].Id;
            counts[bestR]++;
        }
        // küçük güçler: büyüklerden sonra, sahipsiz sınırda; başkent büyük başkentlere en uzak sahipsiz sistem
        foreach (var m in minors)
        {
            var free = Enumerable.Range(0, n).Where(i => owners[i] is null).ToList();
            if (free.Count == 0) break;
            int cap = free.OrderByDescending(i => dists.Min(d => d[i])).ThenBy(i => i).First();
            var md = Bfs(adj, cap);
            int got = 0;
            foreach (int i in free.OrderBy(i => md[i]).ThenBy(i => i))
            {
                if (got >= minorQuota || md[i] > 1) break;
                owners[i] = m.Id;
                got++;
            }
            dists.Add(md); // sonraki küçük güç bundan da uzak dursun
        }
        return owners;
    }

    // ------------------------------------------------------------------ içerik

    private static void GenerateStations(GalaxyDef def, StarSystem sys, FactionKind kind, Random rng)
    {
        int count = kind switch { FactionKind.Republic => rng.Next(1, 4), FactionKind.Pirate => 0, _ => rng.Next(0, 3) };
        var allowed = def.Archetypes.Where(a => a.Owners.Contains(kind)).ToList();
        if (allowed.Count == 0) return;
        for (int k = 0; k < count && allowed.Count > 0; k++)
        {
            var arch = Pick(rng, allowed, a => a.Weight)!;
            allowed.Remove(arch); // aynı sistemde iki aynı tür istasyon olmasın
            if (!TryPlace(rng, sys, 70, 190, p =>
                    sys.Stations.All(s => Vector2.Distance(s.Position, p) > 70) &&
                    sys.Gates.All(g => Vector2.Distance(g.Position, p) > 60), out var pos))
                continue;
            sys.Stations.Add(new Station(new StationDef
            {
                Id = $"s{sys.Id}_{k}",
                NameKey = arch.NameKey,
                NameArg = sys.Name,
                Kind = arch.Id,
                X = MathF.Round(pos.X), Y = MathF.Round(pos.Y),
                Radius = arch.Radius,
                Market = arch.Market.Select(m => m with { Stock = MathF.Round(m.Stock * (0.7f + 0.6f * (float)rng.NextDouble())) }).Concat(arch.ExtraMarket).ToList(),
                SellsParts = arch.SellsParts.ToList(),
                Recipes = arch.Recipes,
            }));
        }
    }

    private static void GenerateFields(GalaxyDef def, StarSystem sys, FactionKind kind, Random rng, ref int asteroidId)
    {
        int count = kind == FactionKind.Republic ? rng.Next(0, 3) : rng.Next(1, 3);
        for (int k = 0; k < count && def.FieldTypes.Count > 0; k++)
        {
            var arch = Pick(rng, def.FieldTypes, f => f.Weight)!;
            float fr = 22 + (float)rng.NextDouble() * 18;
            if (!TryPlace(rng, sys, 90, 220, p =>
                    sys.Stations.All(s => Vector2.Distance(s.Position, p) > fr + 30) &&
                    sys.Gates.All(g => Vector2.Distance(g.Position, p) > fr + 30) &&
                    sys.Asteroids.All(a => Vector2.Distance(a.Position, p) > fr + 25), out var pos))
                continue;
            var field = new AsteroidFieldDef
            {
                X = pos.X, Y = pos.Y, Radius = fr,
                Count = 12 + rng.Next(0, 20) + (kind == FactionKind.Pirate ? 10 : 0),
                Goods = arch.Goods, MinAmount = arch.MinAmount, MaxAmount = arch.MaxAmount,
            };
            FillField(sys.Asteroids, field, rng, ref asteroidId);
        }
    }

    private static bool TryPlace(Random rng, StarSystem sys, float rMin, float rMax, Func<Vector2, bool> ok, out Vector2 pos)
    {
        for (int t = 0; t < 40; t++)
        {
            float a = (float)(rng.NextDouble() * MathF.Tau);
            float r = rMin + (float)rng.NextDouble() * (rMax - rMin);
            pos = sys.StarPosition + new Vector2(MathF.Cos(a) * r, MathF.Sin(a) * r);
            if (ok(pos)) return true;
        }
        pos = default;
        return false;
    }

    private static string MakeName(GalaxyDef def, Random rng, HashSet<string> used)
    {
        if (def.NameStarts.Count == 0 || def.NameEnds.Count == 0) return $"S-{used.Count + 1}";
        for (int t = 0; ; t++)
        {
            string name = def.NameStarts[rng.Next(def.NameStarts.Count)] + def.NameEnds[rng.Next(def.NameEnds.Count)];
            if (t > 20) name += " " + (t - 19);
            if (used.Add(name)) return name;
        }
    }

    private static T? Pick<T>(Random rng, IReadOnlyList<T> items, Func<T, float> weight) where T : class
    {
        float total = items.Sum(weight);
        if (items.Count == 0 || total <= 0) return items.FirstOrDefault();
        float x = (float)rng.NextDouble() * total;
        foreach (var it in items) { x -= weight(it); if (x < 0) return it; }
        return items[^1];
    }

    /// <summary>
    /// Nadir bölge (GDD MVP): başlangıca en uzak, korsan olmayan sistem. Uzaylı karakolu + boşluk kırığı alanı.
    /// Ayrı rastgele akış: galaksinin geri kalanı aynı kalır.
    /// </summary>
    private static void PlaceRareZone(Galaxy galaxy, List<int>[] adj, int seed)
    {
        var def = galaxy.Def;
        var arch = def.Archetypes.FirstOrDefault(a => a.Id == def.RareArchetype);
        var fieldType = def.FieldTypes.FirstOrDefault(f => f.Id == def.RareField);
        if (arch is null || fieldType is null || galaxy.Systems.Count < 4) return;
        var d = Bfs(adj, galaxy.StartSystem);
        // tercihen sahipsiz sınır sistemi (başlangıçtan en az 2 kapı), yoksa korsan olmayan en uzak sistem
        var cands = galaxy.Systems.Where(s => galaxy.Faction(s.Owner).Kind != FactionKind.Pirate && s.Id != galaxy.StartSystem).ToList();
        var free = cands.Where(s => galaxy.Faction(s.Owner).Kind == FactionKind.None && d[s.Id] >= 2).ToList();
        var sys = (free.Count > 0 ? free : cands).OrderByDescending(s => d[s.Id]).ThenBy(s => s.Id).FirstOrDefault();
        if (sys is null) return;
        var rng = new Random(unchecked(seed * 17 + 4049));
        sys.RareZone = true;
        if (TryPlace(rng, sys, 80, 170, p => sys.Stations.All(s => Vector2.Distance(s.Position, p) > 70) && sys.Gates.All(g => Vector2.Distance(g.Position, p) > 60), out var pos))
            sys.Stations.Add(new Station(new StationDef
            {
                Id = $"s{sys.Id}_alien", NameKey = arch.NameKey, NameArg = sys.Name, Kind = arch.Id,
                X = MathF.Round(pos.X), Y = MathF.Round(pos.Y), Radius = arch.Radius,
                Market = arch.Market.ToList(), SellsParts = arch.SellsParts.ToList(), Recipes = arch.Recipes,
            }));
        int nextId = galaxy.Systems.SelectMany(s => s.Asteroids).Select(a => a.Id).DefaultIfEmpty(0).Max() + 1;
        if (TryPlace(rng, sys, 110, 220, p => sys.Stations.All(s => Vector2.Distance(s.Position, p) > 60) && sys.Gates.All(g => Vector2.Distance(g.Position, p) > 60), out var fp))
            FillField(sys.Asteroids, new AsteroidFieldDef
            {
                X = fp.X, Y = fp.Y, Radius = 30, Count = 18,
                Goods = fieldType.Goods, MinAmount = fieldType.MinAmount, MaxAmount = fieldType.MaxAmount,
            }, rng, ref nextId);
    }

    /// <summary>
    /// Kadim ırk bölgeleri (v0.57: Kül, Sayıcılar). Galaksinin geri kalanı kurulduktan SONRA, ayrı rastgele akışla çalışır:
    /// aynı seed'in sistemleri, kapıları ve var olan istasyonları değişmez. Her kadim ırk sahipsiz sınırdan bir başkent
    /// (başlangıca ve öteki kadim başkente en uzak) ve büyük galakside birkaç komşu sistem alır; başkentte en az iki,
    /// öteki sistemlerinde en az bir istasyonu olur. 12 sistemden küçük galakside (demo, deneme) çalışmaz.
    /// Kül kapalı güçtür (FactionKind.Closed, World/Elders.cs): rev 2'den beri istasyonlarının pazarı boştur.
    /// </summary>
    private static void PlaceElders(Galaxy galaxy, List<int>[] adj, int seed, int rev)
    {
        var def = galaxy.Def;
        var elders = def.Factions.Where(f => f.Elder).ToList();
        int n = galaxy.Systems.Count;
        if (elders.Count == 0 || n < 12) return;
        bool Free(StarSystem s) => galaxy.Faction(s.Owner).Kind == FactionKind.None && !s.RareZone && !s.HasNest && s.Id != galaxy.StartSystem;
        var dists = new List<int[]> { Bfs(adj, galaxy.StartSystem) };
        int extra = Math.Min(3, (int)MathF.Round(n * 0.04f));
        var allowed = def.Archetypes.Where(a => a.Owners.Contains(FactionKind.Republic)).ToList();
        foreach (var e in elders)
        {
            var cap = galaxy.Systems.Where(Free).OrderByDescending(s => dists.Min(d => d[s.Id])).ThenBy(s => s.Id).FirstOrDefault();
            if (cap is null) break;
            var cd = Bfs(adj, cap.Id);
            dists.Add(cd);
            var own = new List<StarSystem> { cap };
            own.AddRange(galaxy.Systems.Where(s => s != cap && Free(s) && cd[s.Id] == 1).OrderBy(s => s.Id).Take(extra));
            foreach (var sys in own)
            {
                sys.Owner = e.Id;
                sys.Danger = Math.Min(sys.Danger, 1);
                var rng = new Random(unchecked(seed * 53 + sys.Id * 131 + 9));
                int want = sys == cap ? 2 : 1;
                var pool = allowed.Where(a => sys.Stations.All(s => s.Def.Kind != a.Id)).ToList();
                for (int k = 0; sys.Stations.Count < want && pool.Count > 0 && k < 4; k++)
                {
                    var arch = Pick(rng, pool, a => a.Weight)!;
                    pool.Remove(arch);
                    if (!TryPlace(rng, sys, 70, 190, p =>
                            sys.Stations.All(s => Vector2.Distance(s.Position, p) > 70) &&
                            sys.Gates.All(g => Vector2.Distance(g.Position, p) > 60) &&
                            (!sys.HasNest || Vector2.Distance(sys.NestPosition, p) > 80), out var pos))
                        continue;
                    sys.Stations.Add(new Station(new StationDef
                    {
                        Id = $"s{sys.Id}_e{k}", NameKey = arch.NameKey, NameArg = sys.Name, Kind = arch.Id,
                        X = MathF.Round(pos.X), Y = MathF.Round(pos.Y), Radius = arch.Radius,
                        Market = arch.Market.Select(m => m with { Stock = MathF.Round(m.Stock * (0.7f + 0.6f * (float)rng.NextDouble())) }).Concat(arch.ExtraMarket).ToList(),
                        SellsParts = arch.SellsParts.ToList(), Recipes = arch.Recipes,
                    }));
                }
                // rev 2 (v0.59): kapalı gücün (Kül) istasyonları yanıt vermez: pazar, parça, üretim yok (eskiden duran istasyon da susar)
                if (rev >= 2 && e.Kind == FactionKind.Closed)
                    for (int i = 0; i < sys.Stations.Count; i++)
                        sys.Stations[i] = new Station(sys.Stations[i].Def with { Market = new(), SellsParts = new(), Recipes = new() });
            }
        }
    }

    /// <summary>
    /// Korsan yuvaları: korsan bölgesindeki her sistemde bir yuva. Ayrı rastgele akışla yerleşir,
    /// böylece aynı seed'in galaksisi (sistemler, kapılar, istasyonlar) değişmez.
    /// </summary>
    private static void PlaceNests(Galaxy galaxy, int seed)
    {
        foreach (var sys in galaxy.Systems)
        {
            if (galaxy.Faction(sys.Owner).Kind != FactionKind.Pirate) continue;
            var rng = new Random(unchecked(seed * 31 + sys.Id * 977 + 5));
            float ang = (float)(rng.NextDouble() * MathF.Tau);
            float dist = 120f + (float)rng.NextDouble() * 60f;
            sys.HasNest = true;
            sys.NestPosition = new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * dist;
        }
    }
}
