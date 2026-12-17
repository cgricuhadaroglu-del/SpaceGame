using System.Numerics;
using System.Runtime.CompilerServices;
using Uzay.Sim.AI;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;

namespace Uzay.Sim.World;

/// <summary>Gemi içi mürettebat durumu (C11/C12): silah tamponları, yangınlar, yırtılmalar. Yalnız yakın (tam) simde kullanılır.</summary>
public sealed class CrewState
{
    public float[]? Prepared;
    public float[] Buffer = Array.Empty<float>();
    /// <summary>Parça başına yangın: 0 yok, &gt;0 söndürmeye kalan iş (sn).</summary>
    public float[] Fire = Array.Empty<float>();
    public int Breaches;
    /// <summary>Yırtıkların gövde ızgarasındaki yeri (hücre, görsel için); ilk açılan ilk yamanır.</summary>
    public List<Vector2> Holes = new();
    public float BreachWork;
    public float SinceHit = 99f;
    /// <summary>Yoldaki teslimat sayısı (fiziksel tayfa, tur 33).</summary>
    public float[]? Incoming;
    public float SpreadTimer;
    /// <summary>Kayıp mürettebat (yangın ve yırtılmada); savaştan sonra istasyonda tamamlanır.</summary>
    public int Lost;
}

/// <summary>
/// Mürettebat lojistiği (Cosmoteer kararı C11, görev 627-640).
/// Silahın mermisi ya da enerjisi kaynaktan (enerji: reaktör; mermi: reaktör, ambar, ikmal bölmesi) mürettebatla taşınır.
/// Yol gemi ızgarasında aranır: koridor hücresi hızlı (0,4), boş hücre 1, dolu hücre 1,6. Koşucu kapasitesi gövde büyüklüğü
/// ve yaşam odası (quarters) ile artar. Yakındaki gemilerde tampon tam simüle edilir (ilk yaylım hızlı, sonra taşıma hızı),
/// uzak / kalabalık savaşta tasarım başına bir kez hesaplanan soyut çarpan kullanılır (200+ gemi bütçesi).
/// </summary>
public static class Logistics
{
    public const float Speed = 6f, Load = 3f, CorridorCost = 0.4f, FreeCost = 1f, PartCost = 1.6f, BufferShots = 4f;
    /// <summary>Kapı hücresi (zırhtan geçiş) ve zırh: zırh tayfayı keser (Cosmoteer), yürüyüş yalnız kapıdan.</summary>
    public const float DoorCost = 1f, Blocked = -2f, ArmorDetour = 10f, OutsideDetour = 100000f, BlockedPenalty = 1.5f;
    public const int QuartersCrew = 6, BridgeCrew = 2, CellsPerCrew = 6;
    /// <summary>Standart yaşam odası alanı (2×2); büyük oda alanı oranında çok tayfa barındırır.</summary>
    public const float QuartersArea = 4f;

    public sealed record Info(float[] Distance, float Runners, float Demand, float Factor, int Quarters, int Corridors, int Blocked = 0);

    private static readonly ConditionalWeakTable<ShipDesign, Info> Cache = new();

    public static bool IsCorridor(PartDef d) => d.HasTag("corridor");
    public static bool IsQuarters(PartDef d) => d.HasTag("quarters");
    public static bool IsDoor(PartDef d) => d.HasTag("door");
    /// <summary>Tayfanın içinden yürüyemediği parça: kapısız zırh.</summary>
    public static bool BlocksCrew(PartDef d) => d.Category == PartCategory.Armor && !IsDoor(d);

    /// <summary>Yaşam odası başına tayfa: oda alanıyla büyür (2×2 = 6, 3×3 = 13).</summary>
    public static float QuartersCrewOf(PartDef d) => IsQuarters(d) ? MathF.Floor(QuartersCrew * d.Width * d.Height / QuartersArea) : 0f;

    /// <summary>Yürüme hızı çarpanı (hücre maliyetinin tersi): koridorda 2,5 kat, parça içinde 0,6 kat.</summary>
    public static float WalkFactor(ShipDesign d, Vector2 cell)
    {
        var cost = Costs(d);
        int x = (int)cell.X, y = (int)cell.Y;
        if (x < 0 || y < 0 || x >= cost.GetLength(0) || y >= cost.GetLength(1)) return 1f;
        float c = cost[x, y];
        return c <= 0 ? 0.5f : 1f / c;
    }
    public static bool IsAmmoSource(PartDef d) => d.Category is PartCategory.Reactor or PartCategory.Cargo || d.HasTag("supply") || d.HasTag("ammo");

    public static Info For(ShipDesign d) => Cache.GetValue(d, Compute);

    /// <summary>Mürettebatın beslediği silah (nokta savunması kendi hücresinden beslenir).</summary>
    public static bool IsSupplied(PartDef d) => d.IsGun && d.FireRate > 0 && !d.HasTag("pd");

    /// <summary>Koşucu sayısı: gövde hücresi / 6 + köprü 2 + yaşam odası başına 6.</summary>
    public static float Runners(ShipDesign d) =>
        MathF.Max(1, d.Hull.Cells / (float)CellsPerCrew) + BridgeCrew * d.Parts.Count(p => p.Def.Category == PartCategory.Bridge)
        + d.Parts.Sum(p => QuartersCrewOf(p.Def));

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<ShipDesign, float[,]> CostCache = new();

    /// <summary>Yürüme maliyeti ızgarası: koridor ucuz, boş zemin orta, parça içi pahalı, gövde dışı -1.</summary>
    public static float[,] Costs(ShipDesign d) => CostCache.GetValue(d, BuildCosts);

    private static float[,] BuildCosts(ShipDesign d)
    {
        var hull = d.Hull;
        int w = hull.Width, h = hull.Height;
        var cost = new float[w, h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++) cost[x, y] = hull.IsMountCell(x, y) || (y < hull.Layout.Length && x < hull.Layout[y].Length && hull.Layout[y][x] != '.') ? FreeCost : -1;
        foreach (var p in d.Parts)
            foreach (var (x, y) in Cells(p, w, h))
                if (cost[x, y] > 0) cost[x, y] = IsCorridor(p.Def) ? CorridorCost : IsDoor(p.Def) ? DoorCost : BlocksCrew(p.Def) ? Blocked : PartCost;
        return cost;
    }

    // Door layout construction can itself call Path. Acquire scratch only after
    // Doors.For returns. No route or design survives here, only numeric buffers.
    [ThreadStatic] private static SearchBuffers? search;
    private sealed class SearchBuffers
    {
        internal float[] Distance = [];
        internal int[] Previous = [];
        internal readonly PriorityQueue<(int, int), float> Frontier = new();

        internal void Reset(int count)
        {
            if (Distance.Length < count)
            {
                Distance = new float[count];
                Previous = new int[count];
            }
            Frontier.Clear();
            Array.Fill(Distance, float.PositiveInfinity, 0, count);
        }
    }

    /// <summary>Hücreden hücreye en ucuz yürüyüş yolu. Geçiş yoksa fiziksel rota boştur.</summary>
    /// <param name="doors">Fiziksel hareket yalnız kapılardan geçer. İlk otomatik kapı planı duvarsız hesaplanır.</param>
    public static List<Vector2> Path(ShipDesign d, Vector2 from, Vector2 to, bool doors = false)
    {
        var cost = Costs(d);
        var walls = doors ? World.Doors.For(d) : null;
        int w = cost.GetLength(0), h = cost.GetLength(1);
        int sx = Math.Clamp((int)from.X, 0, w - 1), sy = Math.Clamp((int)from.Y, 0, h - 1);
        int tx = Math.Clamp((int)to.X, 0, w - 1), ty = Math.Clamp((int)to.Y, 0, h - 1);
        var path = new List<Vector2>();
        if (walls != null && !walls.Connected(from,to)) return path;
        if (sx == tx && sy == ty) { path.Add(to); return path; }
        var work = search ??= new();
        work.Reset(w * h);
        var dist = work.Distance;
        var prev = work.Previous;
        var pq = work.Frontier;
        int start = sx + sy * w, goal = tx + ty * w;
        dist[start] = 0;
        pq.Enqueue((sx, sy), 0);
        Span<(int, int)> dirs = stackalloc (int, int)[] { (1, 0), (-1, 0), (0, 1), (0, -1) };
        while (pq.TryDequeue(out var c, out var dc))
        {
            if (c.Item1 == tx && c.Item2 == ty) break;
            int current = c.Item1 + c.Item2 * w;
            if (dc > dist[current]) continue;
            foreach (var (dx, dy) in dirs)
            {
                int nx = c.Item1 + dx, ny = c.Item2 + dy;
                if (nx < 0 || ny < 0 || nx >= w || ny >= h) continue;
                float step = cost[nx, ny] == Blocked ? ArmorDetour : cost[nx, ny] < 0 ? OutsideDetour : cost[nx, ny]; // zırh / gövde dışı: son çare
                if (walls != null && (cost[nx,ny]<=0 || walls.Wall(c.Item1,c.Item2,nx,ny))) continue;
                float nd = dc + step;
                int next = nx + ny * w;
                if (nd < dist[next]) { dist[next] = nd; prev[next] = current; pq.Enqueue((nx, ny), nd); }
            }
        }
        // Only discovered cells have a current predecessor. Stop at the source.
        if (float.IsPositiveInfinity(dist[goal])) return path;
        path.Add(to);
        // Hücre dışına çapraz çıkma. Oda içindeki serbest konumlardan bile
        // ilk ve son kapının tam ortasından geç.
        var exit = new Vector2(tx+.5f,ty+.5f);
        if (walls!=null && exit!=to) path.Add(exit);
        for (int at = prev[goal]; at != start; at = prev[at])
            path.Add(new Vector2(at % w + 0.5f, at / w + 0.5f));
        var entry = new Vector2(sx+.5f,sy+.5f);
        if (walls!=null && entry!=from) path.Add(entry);
        path.Reverse();
        return path;
    }

    public static float TravelSeconds(ShipDesign design,Vector2 from,IReadOnlyList<Vector2> path)
    {
        if(path.Count==0)return float.PositiveInfinity;
        float seconds=0;
        for(int i=0;i<path.Count;i++)
        {
            var to=path[i];
            float distance=Vector2.Distance(from,to);
            seconds+=distance*.5f*(1/WalkFactor(design,from)+1/WalkFactor(design,to))/Speed;
            from=to;
        }
        return seconds;
    }

    private static Info Compute(ShipDesign d)
    {
        var hull = d.Hull;
        int w = hull.Width, h = hull.Height;
        var cost = Costs(d);
        var energy = Bfs(d, cost, p => p.Def.Category == PartCategory.Reactor);
        var ammo = Bfs(d, cost, p => IsAmmoSource(p.Def));
        int n = d.Parts.Count;
        var dist = new float[n];
        float demand = 0;
        int blocked = 0;
        bool anyEnergy = d.Parts.Any(p => p.Def.Category == PartCategory.Reactor), anyAmmo = d.Parts.Any(p => IsAmmoSource(p.Def));
        for (int i = 0; i < n; i++)
        {
            var p = d.Parts[i];
            if (!p.Def.IsGun || p.Def.FireRate <= 0 || p.Def.HasTag("pd")) continue;
            bool en = p.Def.DamageType == DamageType.Energy;
            var field = en ? energy : ammo;
            float best = float.PositiveInfinity;
            foreach (var (x, y) in Cells(p, w, h))
            {
                best = MathF.Min(best, field[x, y]);
                // silah zırh gibi yürünmez hücrede olabilir: komşu hücreden beslenir
                foreach (var (nx, ny) in Around(x, y, w, h)) best = MathF.Min(best, field[nx, ny] + 0.5f);
            }
            if (float.IsInfinity(best))
            {
                bool hasSource = en ? anyEnergy : anyAmmo;
                if (hasSource) blocked++; // kaynak var ama zırh duvarı yolu kesiyor: tayfa dışarıdan dolaşır
                best = (w + h) * (hasSource ? BlockedPenalty : 0.5f); // kaynak yok: gövde boyunca taşınır
            }
            dist[i] = best;
            demand += p.Def.SustainedRate * p.Def.ShotLoad * (2 * best + 1) / Load;
        }
        float runners = Runners(d);
        float factor = demand <= 0 ? 1f : MathF.Min(1f, runners * Speed / demand);
        return new Info(dist, runners, demand, factor, d.Parts.Count(p => IsQuarters(p.Def)), d.Parts.Count(p => IsCorridor(p.Def)), blocked);
    }

    private static IEnumerable<(int x, int y)> Around(int x, int y, int w, int h)
    {
        if (x > 0) yield return (x - 1, y);
        if (y > 0) yield return (x, y - 1);
        if (x < w - 1) yield return (x + 1, y);
        if (y < h - 1) yield return (x, y + 1);
    }

    /// <summary>Hücreler (Interior için).</summary>
    public static IEnumerable<(int x, int y)> CellsOf(PlacedPart p, int w, int h) => Cells(p, w, h);

    /// <summary>Çok kaynaklı yürüme mesafesi alanı (Interior için).</summary>
    internal static float[,] Field(ShipDesign d, Func<PlacedPart, bool> source) => Bfs(d, Costs(d), source);

    private static IEnumerable<(int x, int y)> Cells(PlacedPart p, int w, int h)
    {
        var r = p.Rect;
        for (int y = (int)MathF.Floor(r.Y + 0.01f); y < (int)MathF.Ceiling(r.Bottom - 0.01f); y++)
            for (int x = (int)MathF.Floor(r.X + 0.01f); x < (int)MathF.Ceiling(r.Right - 0.01f); x++)
                if (x >= 0 && y >= 0 && x < w && y < h) yield return (x, y);
    }

    /// <summary>Kaynak hücrelerinden çok kaynaklı en kısa yol (Dijkstra, küçük ızgara).</summary>
    private static float[,] Bfs(ShipDesign d, float[,] cost, Func<PlacedPart, bool> source)
    {
        int w = cost.GetLength(0), h = cost.GetLength(1);
        var dist = new float[w, h];
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) dist[x, y] = float.PositiveInfinity;
        var pq = new PriorityQueue<(int, int), float>();
        foreach (var p in d.Parts.Where(source))
            foreach (var (x, y) in Cells(p, w, h)) { dist[x, y] = 0; pq.Enqueue((x, y), 0); }
        Span<(int, int)> dirs = stackalloc (int, int)[] { (1, 0), (-1, 0), (0, 1), (0, -1) };
        while (pq.TryDequeue(out var c, out var dc))
        {
            if (dc > dist[c.Item1, c.Item2]) continue;
            foreach (var (dx, dy) in dirs)
            {
                int nx = c.Item1 + dx, ny = c.Item2 + dy;
                if (nx < 0 || ny < 0 || nx >= w || ny >= h || cost[nx, ny] < 0) continue;
                float nd = dc + cost[nx, ny];
                if (nd < dist[nx, ny]) { dist[nx, ny] = nd; pq.Enqueue((nx, ny), nd); }
            }
        }
        return dist;
    }

    /// <summary>Yakın (tam) simülasyon mu: kalabalık değilse ya da oyuncuya yakınsa.</summary>
    public static bool Physical(Simulation sim, Ship s)
    {
        if (s.Ai == AiKind.Drone) return false;
        if (sim.Ships.Count <= SimLod.FullSimCap) return true;
        var f = sim.PlayerShip?.Position ?? Vector2.Zero;
        return Vector2.DistanceSquared(s.Position, f) < SimLod.NearRange * SimLod.NearRange;
    }

    /// <summary>Kayıp ve yırtılma koşucu kapasitesini düşürür; yangın söndürenler taşımadan çekilir.</summary>
    public static float Capacity(Ship s)
    {
        var info = For(s.Design);
        float r = info.Runners;
        if (s.CrewLog is { } c)
        {
            r = MathF.Max(1, r - c.Lost);
            int fires = 0;
            foreach (var f in c.Fire) if (f > 0) fires++;
            r = MathF.Max(0.5f, r - MathF.Min(r * 0.5f, fires) - (c.Breaches > 0 ? 1 : 0));
            r *= 1f - 0.12f * c.Breaches;
        }
        return MathF.Max(0.5f, r) * Speed * s.CrewFactor;
    }

    /// <summary>Soyut çarpan (uzak gemi): taşıma kapasitesi / silah talebi.</summary>
    public static float AbstractFactor(Ship s)
    {
        var info = For(s.Design);
        return info.Demand <= 0 ? 1f : MathF.Min(1f, Capacity(s) / info.Demand);
    }

    public static CrewState State(Ship s)
    {
        if (s.CrewLog is { } c) return c;
        int n = s.Design.Parts.Count;
        c = new CrewState { Buffer = new float[n], Fire = new float[n] };
        for (int i = 0; i < n; i++) c.Buffer[i] = BufferShots;
        s.CrewLog = c;
        return c;
    }

    /// <summary>Atıştan önce: tampon boşsa ateş yok (yakın), uzakta her zaman var.</summary>
    public static bool CanFire(Simulation sim, Ship s, int part)
    {
        if (!IsSupplied(s.Design.Parts[part].Def) || !Physical(sim, s)) return true;
        return State(s).Buffer[part] >= s.Design.Parts[part].Def.ShotLoad;
    }

    /// <summary>Atış bekleme çarpanı: uzakta soyut çarpana bölünür, yakında 1 (tampon belirler).</summary>
    public static float FireFactor(Simulation sim, Ship s) => Physical(sim, s) ? 1f : AbstractFactor(s);

    public static void OnShot(Simulation sim, Ship s, int part)
    {
        if (!IsSupplied(s.Design.Parts[part].Def) || !Physical(sim, s)) return;
        var c = State(s);
        c.Buffer[part] = MathF.Max(0, c.Buffer[part] - s.Design.Parts[part].Def.ShotLoad);
    }

    /// <summary>Tamponları taşıma kapasitesine göre doldur: kapasite eksik silahlar arasında yol uzunluğuyla paylaşılır,
    /// her eksik silah saniyede kapasite / toplam yol kadar atış alır.</summary>
    public static void Supply(Ship s, CrewState c, float dt)
    {
        var info = For(s.Design);
        var parts = s.Design.Parts;
        float need = 0;
        for (int i = 0; i < c.Buffer.Length; i++)
            if (IsSupplied(parts[i].Def) && c.Buffer[i] < BufferShots && s.IsPartAlive(i)) need += 2 * info.Distance[i] + 1;
        if (need <= 0) return;
        float shots = Capacity(s) * dt / need * Load;
        for (int i = 0; i < c.Buffer.Length; i++)
            if (IsSupplied(parts[i].Def) && c.Buffer[i] < BufferShots && s.IsPartAlive(i)) c.Buffer[i] = MathF.Min(BufferShots, c.Buffer[i] + shots);
    }

    /// <summary>Arayüz için koşucu noktaları: (kaynak→silah, 0..1 ilerleme). Yalnız tampon dolmayan silahlar.</summary>
    public static IEnumerable<(int Part, float Phase)> Runners(Ship s, double time)
    {
        if (s.CrewLog is not { } c) yield break;
        for (int i = 0; i < c.Buffer.Length; i++)
            if (IsSupplied(s.Design.Parts[i].Def) && c.Buffer[i] < BufferShots - 0.05f && s.IsPartAlive(i))
            {
                float d = MathF.Max(0.5f, For(s.Design).Distance[i]);
                float period = 2 * d / Speed;
                float ph = (float)((time + i * 0.37) % period / period);
                yield return (i, ph < 0.5f ? ph * 2 : 2 - ph * 2); // gidip gelir
            }
    }
}

/// <summary>
/// Hasar derinliği (Cosmoteer kararı C12, görev 641-652): yangın ve gövde yırtılması, mürettebat müdahalesi.
/// Yalnız yakın gemilerde. Yangın parçayı yakar ve komşuya sıçrar; mürettebat söndürür (o sırada taşıma yavaşlar).
/// Büyük isabet gövdeyi yırtar: hava kaçar (yavaş gövde kaybı) ve mürettebat verimi düşer, ekip yamar.
/// Savaş bitince (5 sn isabetsiz) ekip hasarlı parçaları onarır.
/// </summary>
public static class DamageControl
{
    public const float BurnRate = 0.04f, FireWork = 3f, SpreadEvery = 3f, SpreadChance = 0.25f, MaxFireChance = 0.45f;
    public const float BreachAt = 0.06f, BreachWork = 6f, LeakRate = 0.002f, RepairRate = 0.03f, QuietTime = 5f;
    public const int MaxBreaches = 4;

    public static float FireK(DamageType t) => t switch { DamageType.Explosive => 0.6f, DamageType.Energy => 0.35f, _ => 0.2f };

    private static double Roll(Simulation sim, Ship s, int salt) =>
        new Random(unchecked((int)(sim.Clock.Tick * 31 + s.Id * 7919 + salt * 131))).NextDouble();

    public static void OnHit(Simulation sim, Ship s, int part, float dealt, float hullDamage, DamageType type)
    {
        if (s.Destroyed || !Logistics.Physical(sim, s)) return;
        var c = Logistics.State(s);
        c.SinceHit = 0;
        if (part >= 0 && part < c.Fire.Length && s.IsPartAlive(part) && c.Fire[part] <= 0 && dealt > 0)
        {
            float hp = MathF.Max(1, s.Design.Parts[part].Def.Hp);
            float chance = MathF.Min(MaxFireChance, dealt / hp * FireK(type));
            if (s.Design.Parts[part].Def.HasTag("radiator") || s.Design.Parts[part].Def.Category == PartCategory.Armor) chance *= 0.3f;
            if (Roll(sim, s, part) < chance) { c.Fire[part] = FireWork; s.FireStarted = true; }
        }
        if (hullDamage > s.HullMax * BreachAt && c.Breaches < MaxBreaches)
        {
            c.Breaches++;
            if (c.Breaches == 1) c.BreachWork = BreachWork;
            c.Holes.Add(HolePos(sim, s, part));
            c.Lost += 1;
            s.BreachOpened = true;
        }
    }

    public static void Step(Simulation sim, Ship s, float dt)
    {
        if (s.CrewLog is not { } c || s.Destroyed) return;
        c.SinceHit += dt;
        bool physical = Logistics.Physical(sim, s);
        if (physical) { if (Roster.Active(sim, s)) Roster.Step(sim, s, c, dt); else Logistics.Supply(s, c, dt); }
        float crew = MathF.Max(0.3f, Logistics.Capacity(s) / Logistics.Speed / 6f);
        var room = Interior.For(s.Design); // yaşam odasına yakın parçaya ekip çabuk yetişir (iç düzen)
        // yangınlar
        int burning = 0;
        for (int i = 0; i < c.Fire.Length; i++)
        {
            if (c.Fire[i] <= 0) continue;
            if (!s.IsPartAlive(i)) { c.Fire[i] = 0; continue; }
            burning++;
            var def = s.Design.Parts[i].Def;
            s.PartHp[i] -= def.Hp * BurnRate * dt;
            if (s.PartHp[i] <= 0)
            {
                s.PartHp[i] = 0; c.Fire[i] = 0; c.Lost += 1;
                s.OnPartDestroyed(i);
                Salvage.Spill(sim,s,i);
                sim.Emit(new CombatEvent(CombatEventKind.PartDestroyed, s.Position, s.Id, i));
                continue;
            }
            c.Fire[i] -= dt * MathF.Min(1.5f, crew) * room.Response[i];
            if (c.Fire[i] <= 0) { c.Fire[i] = 0; s.FiresOut++; if (Ours(sim, s)) Career.Add(sim, "fires_out"); }
        }
        if (burning > 0)
        {
            c.SpreadTimer += dt;
            if (c.SpreadTimer >= SpreadEvery)
            {
                c.SpreadTimer = 0;
                var parts = s.Design.Parts;
                for (int i = 0; i < c.Fire.Length; i++)
                {
                    if (c.Fire[i] <= 0) continue;
                    for (int j = 0; j < parts.Count; j++)
                        if (j != i && c.Fire[j] <= 0 && s.IsPartAlive(j) && parts[j].Def.Category != PartCategory.Armor
                            && Layout.Touches(parts[i], parts[j]) && Roll(sim, s, 1000 + i * 97 + j) < SpreadChance)
                        { c.Fire[j] = FireWork; break; }
                }
            }
        }
        // yırtılma: hava kaçar, ekip yamar
        if (c.Breaches > 0)
        {
            s.HullHp = MathF.Max(1, s.HullHp - s.HullMax * LeakRate * c.Breaches * dt);
            c.BreachWork -= dt * MathF.Min(1.5f, crew) * room.AvgResponse;
            if (c.BreachWork <= 0) { c.Breaches--; if (c.Holes.Count > 0) c.Holes.RemoveAt(0); c.BreachWork = c.Breaches > 0 ? BreachWork : 0; s.BreachesFixed++; if (Ours(sim, s)) Career.Add(sim, "breaches_fixed"); }
        }
        // sessizlikte onarım
        if (c.SinceHit >= QuietTime && burning == 0)
        {
            bool changed = false;
            for (int i = 0; i < s.PartHp.Length; i++)
            {
                float max = s.Design.Parts[i].Def.Hp;
                if (s.PartHp[i] <= 0 || s.PartHp[i] >= max) continue;
                s.PartHp[i] = MathF.Min(max, s.PartHp[i] + max * RepairRate * MathF.Min(1f, crew) * room.Response[i] * dt);
                changed = true;
            }
            _ = changed;
        }
    }

    private static bool Ours(Simulation sim, Ship s) => sim.PlayerShip is { } p && s.Faction == p.Faction;

    private static Vector2 HolePos(Simulation sim, Ship s, int part)
    {
        if (part >= 0 && part < s.Design.Parts.Count)
        {
            var r = s.Design.Parts[part].Rect;
            return new Vector2(r.X + r.W / 2, r.Y + r.H / 2);
        }
        var hull = s.Design.Hull;
        for (int k = 0; k < 12; k++)
        {
            int x = (int)(Roll(sim, s, 7000 + k) * hull.Width), y = (int)(Roll(sim, s, 8000 + k) * hull.Height);
            if (hull.IsMountCell(x, y)) return new Vector2(x + 0.5f, y + 0.5f);
        }
        return new Vector2(hull.Width / 2f, hull.Height / 2f);
    }

    public static int Fires(Ship s) => s.CrewLog is { } c ? c.Fire.Count(f => f > 0) : 0;
    public static int Breaches(Ship s) => s.CrewLog?.Breaches ?? 0;
}

/// <summary>27-30. tur yardımcıları.</summary>
public static class Round27
{
    /// <summary>Saldırı altındaki üse rota (açık kalan iş): uyarı varsa hedef sistemi rota yapar.</summary>
    public static bool RouteToAlert(Simulation sim) =>
        sim.Mech.SiteAlert is { } a && (a.System == sim.CurrentSystem.Id || Route.Set(sim, a.System));

    /// <summary>Yeni saldırı uyarısında rota boşsa üsse rotayı kendiliğinden çizer (karar 534: uyar + atla).</summary>
    public static bool AutoRoute(Simulation sim) => sim.RouteTarget is null && RouteToAlert(sim);
}
