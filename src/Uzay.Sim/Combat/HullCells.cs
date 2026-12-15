using System.Numerics;
using System.Runtime.CompilerServices;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;

namespace Uzay.Sim.Combat;

/// <summary>Tasarım başına bir kez hesaplanan kare haritası (aynı tasarımı kullanan bütün gemiler paylaşır).</summary>
public sealed class DesignCells
{
    private static readonly ConditionalWeakTable<ShipDesign, DesignCells> Cache = new();
    public static DesignCells For(ShipDesign d) => Cache.GetValue(d, x => new DesignCells(x));

    public readonly int W, H, Count;
    /// <summary>Gövde karesi var mı (satır × W + sütun).</summary>
    public readonly bool[] Hull;
    /// <summary>Parça başına: merkezi parçanın altında kalan gövde kareleri.</summary>
    public readonly int[][] PartCells;
    /// <summary>Kare başına: üstündeki parçalar (yoksa null).</summary>
    public readonly int[]?[] CellParts;
    /// <summary>Köprünün karesi (bölünmede gemi sayılan yan); köprü yoksa -1.</summary>
    public readonly int Anchor = -1;

    private DesignCells(ShipDesign d)
    {
        var hull = d.Hull;
        W = hull.Width; H = hull.Height;
        Hull = new bool[W * H];
        for (int y = 0; y < H; y++)
            for (int x = 0; x < hull.Layout[y].Length; x++)
                if (hull.Layout[y][x] != '.') { Hull[y * W + x] = true; Count++; }
        PartCells = new int[d.Parts.Count][];
        var per = new List<int>?[W * H];
        var tmp = new List<int>();
        for (int i = 0; i < d.Parts.Count; i++)
        {
            tmp.Clear();
            var r = d.Parts[i].Rect;
            int x0 = Math.Max(0, (int)MathF.Floor(r.X)), x1 = Math.Min(W - 1, (int)MathF.Ceiling(r.Right));
            int y0 = Math.Max(0, (int)MathF.Floor(r.Y)), y1 = Math.Min(H - 1, (int)MathF.Ceiling(r.Bottom));
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                    if (Hull[y * W + x] && r.Contains(new Vector2(x + 0.5f, y + 0.5f))) { tmp.Add(y * W + x); (per[y * W + x] ??= new()).Add(i); }
            PartCells[i] = tmp.ToArray();
            if (Anchor < 0 && d.Parts[i].Def.Category == PartCategory.Bridge && tmp.Count > 0) Anchor = tmp[tmp.Count / 2];
        }
        CellParts = per.Select(l => l?.ToArray()).ToArray();
    }
}

/// <summary>Bir geminin kare kare gövde canı. İlk gövde hasarında kurulur (hasarsız gemide yer tutmaz).</summary>
public sealed class HullCells
{
    public readonly DesignCells D;
    /// <summary>Kare canı; 0 = kopmuş (ya da hiç yok).</summary>
    public readonly float[] Hp;
    public readonly float MaxHp;
    public int Alive;

    internal HullCells(DesignCells d, float maxHp, float startHp)
    {
        D = d; MaxHp = maxHp; Alive = d.Count;
        Hp = new float[d.W * d.H];
        for (int i = 0; i < Hp.Length; i++) if (d.Hull[i]) Hp[i] = startHp;
    }

    public bool IsAlive(int x, int y) => x >= 0 && y >= 0 && x < D.W && y < D.H && Hp[y * D.W + x] > 0;
    /// <summary>Gövde karesi var ama kopmuş.</summary>
    public bool IsLost(int x, int y) => x >= 0 && y >= 0 && x < D.W && y < D.H && D.Hull[y * D.W + x] && Hp[y * D.W + x] <= 0;
    /// <summary>Görsel durum: 0 kopmuş, 1 ağır hasarlı (yarı canın altı), 2 sağlam.</summary>
    public int State(int i) => Hp[i] <= 0 ? 0 : Hp[i] < MaxHp * 0.5f ? 1 : 2;
    public float Share => D.Count == 0 ? 1f : Alive / (float)D.Count;
}

/// <summary>Gemiden kopan gövde parçası: kendi başına süzülen enkaz (görsel + küçük ganimet). Kayda yazılmaz.</summary>
public sealed class HullPiece
{
    public int Id { get; init; }
    public required ShipDesign Design { get; init; }
    public string Style { get; init; } = "";
    public int Faction { get; init; }
    /// <summary>Kopan kareler (satır × W + sütun) ve bu karelerle birlikte giden parçalar.</summary>
    public required int[] Cells { get; init; }
    public required int[] Parts { get; init; }
    /// <summary>Dönme merkezi: parçanın ağırlık merkezi, gövde ızgarası koordinatında.</summary>
    public Vector2 Pivot { get; init; }
    public Vector2 Position { get; set; }
    public Vector2 PrevPosition { get; set; }
    public Vector2 Velocity { get; set; }
    public float Angle { get; set; }
    public float PrevAngle { get; set; }
    public float Spin { get; set; }
    public float Life { get; set; }
    public float MaxLife { get; init; }
}

/// <summary>
/// Kare kare savaş hasarı (kullanıcı 15.12: "her kare kendi canına sahip, yok olan kare kopsun, bölünen gövde ayrı enkaz olsun").
/// Gövde havuzu (Ship.HullHp) eskisi gibi geminin ölümünü belirler; aynı hasar vurulan kareye de işlenir.
/// Kare biterse kopar, artan hasar yakındaki açık karelere geçer. Köprüyle bağı kesilen kareler topluca kopar ve enkaz olur;
/// karelerinin yarısını yitiren parça da gider. Kütle (dolayısıyla hız ve dönüş) ve güç kalan kısımdan yeniden hesaplanır.
/// </summary>
public static class HullDamage
{
    /// <summary>Kare canı = gövde canının kare payı × bu katsayı (kareler havuzdan biraz dayanıklı: gemi delik deşik olmadan ölmesin).</summary>
    public const float Toughness = 1.25f;
    /// <summary>Kopan parça havuzu en çok bu orana kadar indirir; son darbe yine vuruştan gelir.</summary>
    public const float ChunkFloor = 0.05f;
    /// <summary>Bundan küçük gövdeler (dron, kule) tek havuzla kalır.</summary>
    public const int MinCells = 6;
    public const float ChunkLife = 45f;
    public const int MaxChunks = 48;
    private const int SpreadSteps = 5, SpreadRadius = 2;

    public static bool Applies(Ship s) => s.TowerOf is null && s.Ai is not (AI.AiKind.Nest or AI.AiKind.Tower) && s.Design.Hull.Cells >= MinCells;

    public static HullCells Ensure(Ship ship)
    {
        if (ship.Cells is { } c) return c;
        var d = DesignCells.For(ship.Design);
        float max = ship.HullMax / Math.Max(1, d.Count) * Toughness;
        float start = Math.Clamp(ship.HullHp / Math.Max(1f, ship.HullMax), 0.05f, 1f) * max;
        return ship.Cells = new HullCells(d, max, start);
    }

    /// <summary>Mermi bu noktada gemiye çarpar mı? Kopmuş karenin üstünden geçer (sağlam parça yine tutar).</summary>
    public static bool Solid(Ship ship, Vector2 local, int part)
    {
        if (ship.Cells is not { } hc) return true;
        var c = ship.Design.LocalToCell(local);
        if (hc.IsAlive((int)MathF.Floor(c.X), (int)MathF.Floor(c.Y))) return true;
        return part >= 0 && ship.IsPartAlive(part);
    }

    /// <summary>Gövde hasarını vurulan kareye işler. <paramref name="amount"/> havuzdan düşülen miktarla aynıdır.</summary>
    public static void Apply(Simulation sim, Ship ship, Vector2 worldPoint, float amount, DamageType type = DamageType.Kinetic, string weaponId = "")
    {
        if (amount <= 0 || !Applies(ship)) return;
        var hc = Ensure(ship);
        var d = hc.D;
        var cell = ship.Design.LocalToCell(FlightModel.Rotate(worldPoint - ship.Position, -ship.Angle));
        int cx = (int)MathF.Floor(cell.X), cy = (int)MathF.Floor(cell.Y);
        int target = hc.IsAlive(cx, cy) ? cy * d.W + cx : Nearest(hc, cell, ship, exposedOnly: false, radius: int.MaxValue);
        if (target < 0) return;
        cx = target % d.W; cy = target / d.W;

        bool lost = false, changed = false;
        float left = amount;
        for (int step = 0; step <= SpreadSteps && target >= 0 && left > 0.001f; step++)
        {
            int before = hc.State(target);
            float take = MathF.Min(hc.Hp[target], left);
            hc.Hp[target] -= take; left -= take;
            if (hc.Hp[target] <= 0.001f)
            {
                hc.Hp[target] = 0; hc.Alive--; lost = true;
                if (step < 3) sim.Emit(new CombatEvent(CombatEventKind.HullBreak, CellWorld(ship, target), ship.Id, -1, type, weaponId));
            }
            if (hc.State(target) != before) changed = true;
            // artan hasar: yakındaki açık (üstünde sağlam parça olmayan) kareye
            target = left > 0.001f ? Nearest(hc, new Vector2(cx + 0.5f, cy + 0.5f), ship, exposedOnly: true, radius: SpreadRadius) : -1;
        }
        if (changed) ship.CellVersion++;
        if (lost) Resolve(sim, ship, type, weaponId);
    }

    /// <summary>Kareyi doğrudan koparır (deneme ve gösterim).</summary>
    public static void DestroyCell(Simulation sim, Ship ship, int x, int y)
    {
        if (!Applies(ship)) return;
        var hc = Ensure(ship);
        if (!hc.IsAlive(x, y)) return;
        hc.Hp[y * hc.D.W + x] = 0; hc.Alive--; ship.CellVersion++;
        sim.Emit(new CombatEvent(CombatEventKind.HullBreak, CellWorld(ship, y * hc.D.W + x), ship.Id));
        Resolve(sim, ship, DamageType.Kinetic, "");
    }

    public static Vector2 CellWorld(Ship ship, int index)
    {
        int w = ship.Design.Hull.Width;
        return ship.Position + FlightModel.Rotate(ship.Design.CellToLocal(new Vector2(index % w + 0.5f, index / w + 0.5f)), ship.Angle);
    }

    private static bool Exposed(HullCells hc, Ship ship, int i)
    {
        if (hc.D.CellParts[i] is not { } ps) return true;
        foreach (int p in ps) if (ship.IsPartAlive(p)) return false;
        return true;
    }

    private static int Nearest(HullCells hc, Vector2 from, Ship ship, bool exposedOnly, int radius)
    {
        var d = hc.D;
        int fx = (int)MathF.Floor(from.X), fy = (int)MathF.Floor(from.Y);
        int x0 = 0, x1 = d.W - 1, y0 = 0, y1 = d.H - 1;
        if (radius != int.MaxValue) { x0 = Math.Max(0, fx - radius); x1 = Math.Min(d.W - 1, fx + radius); y0 = Math.Max(0, fy - radius); y1 = Math.Min(d.H - 1, fy + radius); }
        int best = -1; float bd = float.MaxValue;
        for (int y = y0; y <= y1; y++)
            for (int x = x0; x <= x1; x++)
            {
                int i = y * d.W + x;
                if (hc.Hp[i] <= 0) continue;
                float dd = (x + 0.5f - from.X) * (x + 0.5f - from.X) + (y + 0.5f - from.Y) * (y + 0.5f - from.Y);
                if (dd >= bd || exposedOnly && !Exposed(hc, ship, i)) continue;
                bd = dd; best = i;
            }
        return best;
    }

    [ThreadStatic] private static int[]? _label;
    [ThreadStatic] private static int[]? _queue;

    /// <summary>Kare koptuktan sonra: bağlantı, kopan parçalar, enkaz, kütle ve güç.</summary>
    private static void Resolve(Simulation sim, Ship ship, DamageType type, string weaponId)
    {
        var hc = ship.Cells!;
        var d = hc.D;
        int n = d.W * d.H;
        var label = _label is { } l && l.Length >= n ? l : _label = new int[Math.Max(n, 256)];
        var queue = _queue is { } q && q.Length >= n ? q : _queue = new int[Math.Max(n, 256)];
        Array.Clear(label, 0, n);

        // 4-komşu bileşenler
        int comps = 0, keep = 0, keepSize = 0;
        int anchor = d.Anchor >= 0 && hc.Hp[d.Anchor] > 0 ? d.Anchor : -1;
        for (int s = 0; s < n; s++)
        {
            if (hc.Hp[s] <= 0 || label[s] != 0) continue;
            comps++;
            int head = 0, tail = 0, size = 0;
            queue[tail++] = s; label[s] = comps;
            while (head < tail)
            {
                int i = queue[head++]; size++;
                int x = i % d.W, y = i / d.W;
                if (x > 0 && hc.Hp[i - 1] > 0 && label[i - 1] == 0) { label[i - 1] = comps; queue[tail++] = i - 1; }
                if (x < d.W - 1 && hc.Hp[i + 1] > 0 && label[i + 1] == 0) { label[i + 1] = comps; queue[tail++] = i + 1; }
                if (y > 0 && hc.Hp[i - d.W] > 0 && label[i - d.W] == 0) { label[i - d.W] = comps; queue[tail++] = i - d.W; }
                if (y < d.H - 1 && hc.Hp[i + d.W] > 0 && label[i + d.W] == 0) { label[i + d.W] = comps; queue[tail++] = i + d.W; }
            }
            if (anchor < 0 && size > keepSize) { keep = comps; keepSize = size; }
        }
        if (anchor >= 0) keep = label[anchor];

        // köprüden kopan bileşenler: enkaz
        float lostHp = 0;
        if (comps > 1)
        {
            for (int c = 1; c <= comps; c++)
            {
                if (c == keep) continue;
                var cells = new List<int>();
                for (int i = 0; i < n; i++) if (label[i] == c && hc.Hp[i] > 0) cells.Add(i);
                foreach (int i in cells) { lostHp += hc.Hp[i]; hc.Hp[i] = 0; }
                hc.Alive -= cells.Count;
                SpawnChunk(sim, ship, cells, label, c);
            }
            ship.CellVersion++;
        }

        // karelerinin yarısını yitiren parça gider
        int killed = 0;
        for (int p = 0; p < d.PartCells.Length; p++)
        {
            var pc = d.PartCells[p];
            if (pc.Length == 0 || !ship.IsPartAlive(p)) continue;
            int dead = 0;
            foreach (int i in pc) if (hc.Hp[i] <= 0) dead++;
            if (dead * 2 < pc.Length) continue;
            ship.PartHp[p] = 0;
            World.Roster.OnPartDestroyed(sim, ship, p);
            if (killed++ < 4) sim.Emit(new CombatEvent(CombatEventKind.PartDestroyed, ship.Position + FlightModel.Rotate(ship.Design.PartCenterLocal(p), ship.Angle), ship.Id, p, type, weaponId));
        }
        ship.RecomputeStats(); // kütle, itki, güç, kalkan: kalan kare ve parçalardan

        // kopan kısmın canı havuzdan düşer ama tek başına öldürmez (etkisiz kalma ve ele geçirme eşiği atlanmasın)
        if (lostHp > 0) ship.HullHp = MathF.Min(ship.HullHp, MathF.Max(ship.HullHp - lostHp / Toughness, ship.HullMax * ChunkFloor));
        if (hc.Alive <= 0) ship.HullHp = MathF.Min(ship.HullHp, 0);
    }

    private static void SpawnChunk(Simulation sim, Ship ship, List<int> cells, int[] label, int comp)
    {
        var d = ship.Cells!.D;
        var sum = Vector2.Zero;
        foreach (int i in cells) sum += new Vector2(i % d.W + 0.5f, i / d.W + 0.5f);
        var pivot = sum / cells.Count;
        var parts = new List<int>();
        for (int p = 0; p < d.PartCells.Length; p++)
        {
            var pc = d.PartCells[p];
            if (pc.Length == 0) continue;
            int inside = 0;
            foreach (int i in pc) if (label[i] == comp) inside++;
            if (inside * 2 >= pc.Length) parts.Add(p);
        }
        var local = ship.Design.CellToLocal(pivot);
        var arm = FlightModel.Rotate(local, ship.Angle);
        var pos = ship.Position + arm;
        // itme: gemiden dışa doğru, belirlenimci (gemi kimliği ve kare sayısından)
        uint h = (uint)(ship.Id * 73856093 ^ cells[0] * 19349663 ^ cells.Count * 83492791);
        float r1 = (h & 0xffff) / 65535f, r2 = ((h >> 16) & 0xffff) / 65535f;
        var outDir = arm.LengthSquared() > 0.01f ? Vector2.Normalize(arm) : new Vector2(MathF.Cos(r1 * MathF.Tau), MathF.Sin(r1 * MathF.Tau));
        var tangent = new Vector2(-arm.Y, arm.X) * ship.AngularVelocity;
        var chunk = new HullPiece
        {
            Id = sim.NextChunkId++, Design = ship.Design, Style = ship.Style, Faction = ship.Faction,
            Cells = cells.ToArray(), Parts = parts.ToArray(), Pivot = pivot,
            Position = pos, PrevPosition = pos, Angle = ship.Angle, PrevAngle = ship.Angle,
            Velocity = ship.Velocity + tangent + outDir * (0.8f + 1.4f * r1),
            Spin = ship.AngularVelocity + (r2 - 0.5f) * 0.9f,
            Life = ChunkLife, MaxLife = ChunkLife,
        };
        var list = sim.ChunkList;
        if (list.Count >= MaxChunks) list.RemoveAt(0);
        list.Add(chunk);
        sim.Emit(new CombatEvent(CombatEventKind.ChunkLost, pos, ship.Id, -1, DamageType.Kinetic, "", MathF.Sqrt(cells.Count)));
        // düşman gemisinden kopan büyükçe parça: toplanabilir hurda
        if (ship.Faction != 0 && cells.Count >= 4 && sim.CurrentSystem is { } sys)
            sys.Wrecks.Add(new World.Wreck { Id = sim.NextWreckId++, Position = pos + outDir * 2f, Cargo = new() { ["alloy"] = 1 + cells.Count / 12 }, Life = 120f, Fragment = true });
    }

    public static void StepChunks(Simulation sim, float dt)
    {
        var list = sim.ChunkList;
        for (int i = list.Count - 1; i >= 0; i--)
        {
            var c = list[i];
            c.PrevPosition = c.Position; c.PrevAngle = c.Angle;
            c.Position += c.Velocity * dt;
            c.Angle += c.Spin * dt;
            c.Velocity *= 1f - 0.08f * dt; // çok hafif sürüklenme: sonsuza kaçmasın
            c.Life -= dt;
            if (c.Life <= 0) list.RemoveAt(i);
        }
    }

    /// <summary>Onarım: havuza eklenen can hasarlı (kopmamış) karelere dağılır.</summary>
    internal static void Heal(Ship ship, float amount)
    {
        var hc = ship.Cells!;
        bool changed = false;
        for (int i = 0; i < hc.Hp.Length && amount > 0; i++)
        {
            float hp = hc.Hp[i];
            if (hp <= 0 || hp >= hc.MaxHp) continue;
            int before = hc.State(i);
            float add = MathF.Min(hc.MaxHp - hp, amount);
            hc.Hp[i] = hp + add; amount -= add;
            if (hc.State(i) != before) changed = true;
        }
        if (changed) ship.CellVersion++;
    }

    /// <summary>Yeniden kurulan parçanın altındaki kopmuş kareleri de geri getirir (sahada onarım, parça yeniden kurma).</summary>
    internal static void RestoreUnder(Ship ship, int part)
    {
        if (ship.Cells is not { } hc || part < 0 || part >= hc.D.PartCells.Length) return;
        foreach (int i in hc.D.PartCells[part])
            if (hc.Hp[i] <= 0) { hc.Hp[i] = hc.MaxHp * 0.5f; hc.Alive++; ship.CellVersion++; }
    }
}
