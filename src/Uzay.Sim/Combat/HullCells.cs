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
    /// <summary>Kare alanı (tam kare 1, biçimli kare daha az): can payı bununla ölçeklenir.</summary>
    public readonly float[] Area;
    /// <summary>Komşuya bağlanan kenarlar (1 üst, 2 sağ, 4 alt, 8 sol); tam kare 15.</summary>
    public readonly byte[] Edges;
    public readonly float AreaSum;
    /// <summary>Parça başına: merkezi parçanın altında kalan gövde kareleri.</summary>
    public readonly int[][] PartCells;
    /// <summary>Kare başına: üstündeki parçalar (yoksa null).</summary>
    public readonly int[]?[] CellParts;
    /// <summary>Köprünün karesi (bölünmede gemi sayılan yan); köprü yoksa -1.</summary>
    public readonly int Anchor = -1;
    /// <summary>Çekirdek: köprülerin altındaki kareler. Zırhlıdır; yarısı koparsa gemi ölür.</summary>
    public readonly bool[] Core;
    public readonly int CoreCount;
    /// <summary>Çekirdek karesinin can katsayısı: çekirdek toplam gövde canının <see cref="HullDamage.CoreShare"/> kadarını taşır.</summary>
    public readonly float CoreArmor = 1f;
    /// <summary>
    /// Omurga katsayısı (v0.70): yan yana 1-3 kare kopunca gövdenin büyük kısmı köprüden ayrılıyorsa o kareler güçlendirilmiş sayılır
    /// (ince boyun tek zayıf nokta olmasın). 1 = sıradan kare; en çok <see cref="HullDamage.KeelMax"/>.
    /// </summary>
    public readonly float[] Keel;
    /// <summary>Yan yana en çok 3 kare kopunca köprüden ayrılan en büyük gövde payı (0-1): tasarımın boyun ölçüsü.</summary>
    public readonly float NeckLoss;

    private DesignCells(ShipDesign d)
    {
        var hull = d.Hull;
        W = hull.Width; H = hull.Height;
        Hull = new bool[W * H]; Area = new float[W * H]; Edges = new byte[W * H];
        for (int y = 0; y < H; y++)
            for (int x = 0; x < hull.Layout[y].Length; x++)
            {
                char ch = hull.Layout[y][x];
                if (ch == '.') continue;
                int i = y * W + x;
                Hull[i] = true; Count++;
                Area[i] = MathF.Max(0.05f, CellShapes.Area(ch)); Edges[i] = (byte)CellShapes.Edges(ch);
                AreaSum += Area[i];
            }
        Core = new bool[W * H];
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
            if (d.Parts[i].Def.Category == PartCategory.Bridge && tmp.Count > 0)
            {
                if (Anchor < 0) Anchor = tmp[tmp.Count / 2];
                foreach (int c in tmp) if (!Core[c]) { Core[c] = true; CoreCount++; }
            }
        }
        CellParts = per.Select(l => l?.ToArray()).ToArray();
        Keel = new float[W * H]; Array.Fill(Keel, 1f);
        if (Anchor >= 0 && Count >= 12) NeckLoss = FindKeel();
        if (CoreCount > 0 && CoreCount < Count)
            {
            float coreArea = 0; for (int i = 0; i < Core.Length; i++) if (Core[i]) coreArea += Area[i];
            CoreArmor = MathF.Max(1f, HullDamage.CoreShare / (1f - HullDamage.CoreShare) * (AreaSum - coreArea) / MathF.Max(0.05f, coreArea));
        }
    }

    /// <summary>
    /// Her yatay/dikey 1-3 karelik kesiği dener: kesik gövdenin en az <see cref="HullDamage.KeelLoss"/> kadarını köprüden ayırıyorsa
    /// kesikteki karelerin toplam canı, ayrılan payın <see cref="HullDamage.KeelCost"/> katı kadar gövde canına denk gelecek biçimde artar.
    /// Küçük gövdede (60 kareden az) 3 karelik kesik sayılmaz (zaten geminin eni kadardır).
    /// </summary>
    private float FindKeel()
    {
        float worst = 0;
        var seen = new bool[Hull.Length]; var cut = new bool[Hull.Length]; var q = new Queue<int>(); var cells = new int[3];
        int maxLen = Count >= 60 ? 3 : 2;
        for (int at = 0; at < Hull.Length; at++)
        {
            if (!Hull[at] || Core[at]) continue;
            for (int dir = 0; dir < 2; dir++)
                for (int len = 1; len <= maxLen; len++)
                {
                    if (len == 1 && dir == 1) continue;
                    int x0 = at % W, y0 = at / W; bool ok = true;
                    for (int k = 0; k < len && ok; k++)
                    {
                        int x = x0 + (dir == 0 ? k : 0), y = y0 + (dir == 1 ? k : 0);
                        if (x >= W || y >= H || !Hull[y * W + x] || Core[y * W + x]) ok = false; else cells[k] = y * W + x;
                    }
                    if (!ok) continue;
                    for (int k = 0; k < len; k++) cut[cells[k]] = true;
                    Array.Clear(seen); q.Clear(); q.Enqueue(Anchor); seen[Anchor] = true; int n = 1;
                    while (q.Count > 0)
                    {
                        int i = q.Dequeue(); int x = i % W, y = i / W;
                        for (int e = 0; e < 4; e++)
                        {
                            int nx = x + (e == 1 ? 1 : e == 3 ? -1 : 0), ny = y + (e == 0 ? -1 : e == 2 ? 1 : 0);
                            if (nx < 0 || ny < 0 || nx >= W || ny >= H) continue;
                            int j = ny * W + nx;
                            if (seen[j] || cut[j] || !Hull[j] || (Edges[i] & (1 << e)) == 0 || (Edges[j] & (1 << ((e + 2) & 3))) == 0) continue;
                            seen[j] = true; n++; q.Enqueue(j);
                        }
                    }
                    for (int k = 0; k < len; k++) cut[cells[k]] = false;
                    float loss = (Count - len - n) / (float)Count;
                    if (loss > worst) worst = loss;
                    if (loss < HullDamage.KeelLoss) continue;
                    float w = Math.Clamp(HullDamage.KeelCost * loss * Count / len, 1f, HullDamage.KeelMax);
                    for (int k = 0; k < len; k++) if (Keel[cells[k]] < w) Keel[cells[k]] = w;
                }
        }
        return worst;
    }
}

/// <summary>Bir geminin kare kare gövde canı. İlk gövde hasarında kurulur (hasarsız gemide yer tutmaz).</summary>
public sealed class HullCells
{
    public readonly DesignCells D;
    /// <summary>Kare canı; 0 = kopmuş (ya da hiç yok).</summary>
    public readonly float[] Hp;
    /// <summary>Sıradan karenin tam canı; çekirdek karesi DesignCells.CoreArmor katı.</summary>
    public readonly float MaxHp;
    public readonly float TotalMax;
    public int Alive;
    /// <summary>Kalan karelerin toplam canı (Recount ile güncellenir).</summary>
    public float Sum;
    /// <summary>Vuruş dışı hasarla kare koptu; bağlantı ve parçalar bir sonraki adımda çözülür.</summary>
    public bool Dirty;

    internal HullCells(DesignCells d, float maxHp, float fraction)
    {
        D = d; MaxHp = maxHp;
        Hp = new float[d.W * d.H];
        float total = 0;
        for (int i = 0; i < Hp.Length; i++) if (d.Hull[i]) total += MaxOf(i);
        TotalMax = total;
        for (int i = 0; i < Hp.Length; i++) if (d.Hull[i]) Hp[i] = fraction * MaxOf(i);
        Recount();
    }

    public float MaxOf(int i) => (D.Core[i] ? MaxHp * D.CoreArmor : MaxHp * D.Keel[i]) * D.Area[i];
    public bool IsAlive(int x, int y) => x >= 0 && y >= 0 && x < D.W && y < D.H && Hp[y * D.W + x] > 0;
    /// <summary>Gövde karesi var ama kopmuş.</summary>
    public bool IsLost(int x, int y) => x >= 0 && y >= 0 && x < D.W && y < D.H && D.Hull[y * D.W + x] && Hp[y * D.W + x] <= 0;
    /// <summary>Görsel durum: 0 kopmuş, 1 ağır hasarlı (yarı canın altı), 2 sağlam.</summary>
    public int State(int i) => Hp[i] <= 0 ? 0 : Hp[i] < MaxOf(i) * 0.5f ? 1 : 2;
    public float Share => D.Count == 0 ? 1f : Alive / (float)D.Count;
    /// <summary>Çekirdek karelerinin hepsi kopmuş mu (köprüsüz tasarımda hep false).</summary>
    public bool CoreLost
    {
        get
        {
            if (D.CoreCount == 0) return false;
            int dead = 0;
            for (int i = 0; i < Hp.Length; i++) if (D.Core[i] && Hp[i] <= 0) dead++;
            return dead >= D.CoreCount;
        }
    }

    /// <summary>Hp dizisi doğrudan değiştirildikten sonra sayaçları tazeler.</summary>
    public void Recount()
    {
        int alive = 0; float sum = 0;
        for (int i = 0; i < Hp.Length; i++) if (Hp[i] > 0) { alive++; sum += Hp[i]; }
        Alive = alive; Sum = sum;
    }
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
/// v0.52 (kullanıcı: "gemi hasarı ve ölümü kareye bağlı olsa"): ayrı gövde havuzu yok. Ship.HullHp karelerin toplam canından türer.
/// Vuruş isabet ettiği kareye işler; kare biterse kopar, artan hasar yakındaki açık karelere geçer. Köprüyle bağı kesilen kareler
/// topluca kopar ve enkaz olur; karelerinin yarısını yitiren parça da gider. Kütle ve güç kalan kısımdan yeniden hesaplanır.
/// ÖLÜM KURALI (<see cref="Fate"/>): (1) çekirdek, yani köprülerin altındaki zırhlı karelerin hepsi koparsa; (2) kalan kare oranı
/// <see cref="MinShare"/> altına inerse; (3) hiç kare canı kalmazsa. Ele geçirilebilir korsan çekirdeğini yitirince önce etkisiz kalır.
/// Yangın, radyasyon, sızıntı gibi vuruş dışı hasar (HullHp'nin doğrudan azaltılması) bütün karelere eşit dağılır; zayıf kare önce kopar.
/// </summary>
public static class HullDamage
{
    /// <summary>Yapı dayanımı: vuruşun gövdeye işleyen kısmı bu sayıya bölünür (kare kuralı gemiyi eskisinden çabuk öldürmesin diye).</summary>
    public const float Toughness = 1.4f;
    /// <summary>Kalan kare oranı bunun altına inerse gemi dağılır.</summary>
    public const float MinShare = 0.1f;
    /// <summary>Çekirdeğin (köprü altı kareler) toplam gövde canındaki payı.</summary>
    public const float CoreShare = 0.3f;
    /// <summary>Bundan küçük gövdeler (dron, kule) tek havuzla kalır.</summary>
    public const int MinCells = 6;
    /// <summary>Omurga kuralı (v0.70): kesiğin ayırdığı pay bu eşiği geçerse kesikteki kareler güçlenir.</summary>
    public const float KeelLoss = 0.15f;
    /// <summary>Boynu kesmenin bedeli: ayrılan payın bu katı kadar (sıradan kare canı cinsinden) dayanır.</summary>
    public const float KeelCost = 0.5f;
    public const float KeelMax = 6f;
    public const float ChunkLife = 45f;
    public const int MaxChunks = 48;
    private const int SpreadRadius = 2;
    /// <summary>Patlayıcı hasarın çevre karelere dağılan payı.</summary>
    public const float BlastShare = 0.4f;

    public static bool Applies(Ship s) => s.TowerOf is null && s.Ai is not (AI.AiKind.Nest or AI.AiKind.Tower) && s.Design.Hull.Cells >= MinCells;

    public static HullCells Ensure(Ship ship)
    {
        if (ship.Cells is { } c) return c;
        var d = DesignCells.For(ship.Design);
        float max = ship.HullMax / MathF.Max(0.5f, d.AreaSum);
        float frac = Math.Clamp(ship.HullHp / Math.Max(1f, ship.HullMax), 0f, 1f);
        return ship.Cells = new HullCells(d, max, frac);
    }

    /// <summary>Mermi bu noktada gemiye çarpar mı? Kopmuş karenin üstünden geçer (sağlam parça yine tutar).</summary>
    public static bool Solid(Ship ship, Vector2 local, int part)
    {
        if (ship.Cells is not { } hc) return true;
        var c = ship.Design.LocalToCell(local);
        if (hc.IsAlive((int)MathF.Floor(c.X), (int)MathF.Floor(c.Y)) && (part >= 0 || ship.Design.Hull.Solid(c))) return true;
        return part >= 0 && ship.IsPartAlive(part);
    }

    /// <summary>Gövde hasarını vurulan kareye işler.</summary>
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
        float left = amount / Toughness * hc.TotalMax / MathF.Max(1f, ship.HullMax); // gövde canı birimi → kare canı
        if (type == DamageType.Explosive)
        {
            // patlama: hasarın bir kısmı vurulan karenin çevresindeki açık karelere dağılır
            float share = left * BlastShare; int nb = 0;
            for (int pass = 0; pass < 2; pass++)
                for (int y = Math.Max(0, cy - 1); y <= Math.Min(d.H - 1, cy + 1); y++)
                    for (int x = Math.Max(0, cx - 1); x <= Math.Min(d.W - 1, cx + 1); x++)
                    {
                        int i = y * d.W + x;
                        if (i == target || hc.Hp[i] <= 0 || !Exposed(hc, ship, i)) continue;
                        if (pass == 0) { nb++; continue; }
                        int before = hc.State(i);
                        float take = MathF.Min(hc.Hp[i], share / nb);
                        hc.Hp[i] -= take; left -= take;
                        if (hc.Hp[i] <= 0.001f) { hc.Hp[i] = 0; lost = true; }
                        if (hc.State(i) != before) changed = true;
                    }
        }
        for (int step = 0; step <= d.Count && target >= 0 && left > 0.001f; step++)
        {
            int before = hc.State(target);
            float take = MathF.Min(hc.Hp[target], left);
            hc.Hp[target] -= take; left -= take;
            if (hc.Hp[target] <= 0.001f)
            {
                hc.Hp[target] = 0; lost = true;
                if (step < 3) sim.Emit(new CombatEvent(CombatEventKind.HullBreak, CellWorld(ship, target), ship.Id, -1, type, weaponId));
            }
            if (hc.State(target) != before) changed = true;
            // artan hasar: yakındaki açık (üstünde sağlam parça olmayan) kareye
            // (önce yakın çevre, yoksa en yakın açık kare, o da yoksa en yakın herhangi bir kare: hasar boşa gitmez, hep kareye işler)
            if (left <= 0.001f) break;
            var from = new Vector2(cx + 0.5f, cy + 0.5f);
            target = Nearest(hc, from, ship, exposedOnly: true, radius: SpreadRadius);
            if (target < 0) target = Nearest(hc, from, ship, exposedOnly: true, radius: int.MaxValue);
            if (target < 0) target = Nearest(hc, from, ship, exposedOnly: false, radius: int.MaxValue);
        }
        hc.Recount();
        if (changed) ship.CellVersion++;
        if (lost) Resolve(sim, ship, type, weaponId);
    }

    /// <summary>
    /// Geminin akıbeti (kare kuralı). Ölürse Destroyed + patlama olayı; ele geçirilebilir korsan çekirdeğini yitirince etkisiz kalır.
    /// Ölmediyse teslim olma ve etkisiz kalma eşikleri denenir.
    /// </summary>
    public static void Fate(Simulation sim, Ship ship)
    {
        if (ship.Destroyed) return;
        bool dead = ship.HullHp <= 0;
        if (!dead && ship.Cells is { } hc)
        {
            if (hc.Share < MinShare) dead = true;
            else if (hc.CoreLost)
            {
                if (!ship.Disabled) World.Prize.CheckDisable(sim, ship, force: true);
                if (!ship.Disabled) dead = true;
            }
        }
        if (dead)
        {
            ship.Destroyed = true;
            sim.Emit(new CombatEvent(CombatEventKind.ShipDestroyed, ship.Position, ship.Id, Radius: ship.Design.Radius, SizeClass: ship.Design.Hull.SizeClass));
            return;
        }
        World.Prize.CheckSurrender(sim, ship); World.Prize.CheckDisable(sim, ship);
        // v0.72 çaresiz gemi: hiç silahı ve hiç motoru kalmayan korsan can eşiğini beklemeden etkisiz kalır (ele geçirilebilir, 120 sn'de
        // batar); ele geçirilemeyen Kül gemisi dağılır. Önceden böyle bir enkaz sürüklenip gider, savaş hiç bitmezdi (ölçüm: 80 dk'lık "savaş").
        if (!ship.Disabled && ship.Ai == AI.AiKind.Pirate && Helpless(ship))
        {
            World.Prize.CheckDisable(sim, ship, force: true);
            if (!ship.Disabled)
            {
                ship.Destroyed = true;
                sim.Emit(new CombatEvent(CombatEventKind.ShipDestroyed, ship.Position, ship.Id, Radius: ship.Design.Radius, SizeClass: ship.Design.Hull.SizeClass));
            }
        }
    }

    /// <summary>Tasarımında silah ve motor olup hepsini yitirmiş gemi: ne dövüşebilir ne kaçabilir.</summary>
    public static bool Helpless(Ship ship)
    {
        var parts = ship.Design.Parts;
        bool hadGun = false, hadEngine = false;
        for (int i = 0; i < parts.Count; i++)
        {
            var d = parts[i].Def;
            bool gun = d.IsGun || d.HasTag("hangar"), engine = d.Category == PartCategory.Engine;
            if (!gun && !engine) continue;
            if (ship.IsPartAlive(i)) return false;
            hadGun |= gun; hadEngine |= engine;
        }
        return hadGun && hadEngine;
    }

    /// <summary>Vuruş dışı hasarla (yangın, radyasyon) kopan kareleri çözer; her adım gemi başına bir kez bakılır.</summary>
    public static void StepDirty(Simulation sim, Ship ship)
    {
        if (ship.Cells is not { Dirty: true } hc) return;
        hc.Dirty = false;
        Resolve(sim, ship, DamageType.Energy, "");
        Fate(sim, ship);
    }

    /// <summary>HullHp doğrudan değiştirilince: artış hasarlı kareleri iyileştirir, azalış bütün karelere eşit dağılır.</summary>
    internal static void SetTotal(Ship ship, float value)
    {
        var hc = ship.Cells!;
        float k = hc.TotalMax / MathF.Max(1f, ship.HullMax); // gövde canı → kare canı
        if (value <= 0) { Array.Clear(hc.Hp); hc.Recount(); hc.Dirty = true; ship.CellVersion++; return; }
        float delta = value * k - hc.Sum;
        if (delta > 0.0001f) { Heal(ship, delta); return; }
        float left = -delta;
        if (left <= 0.0001f) return;
        bool changed = false;
        // her kare tam canının aynı oranını yitirir: zaten hasarlı kare önce kopar
        for (int pass = 0; pass < 6 && left > 0.0001f && hc.Alive > 0; pass++)
        {
            float cap = 0;
            for (int i = 0; i < hc.Hp.Length; i++) if (hc.Hp[i] > 0) cap += hc.MaxOf(i);
            float f = left / cap;
            for (int i = 0; i < hc.Hp.Length; i++)
            {
                float hp = hc.Hp[i];
                if (hp <= 0) continue;
                int before = hc.State(i);
                float take = MathF.Min(hp, f * hc.MaxOf(i));
                hc.Hp[i] = hp - take; left -= take;
                if (hc.Hp[i] <= 0.0005f) { hc.Hp[i] = 0; hc.Dirty = true; }
                if (hc.State(i) != before) changed = true;
            }
            hc.Recount();
        }
        if (changed) ship.CellVersion++;
    }

    /// <summary>Kareyi doğrudan koparır (deneme ve gösterim).</summary>
    public static void DestroyCell(Simulation sim, Ship ship, int x, int y)
    {
        if (!Applies(ship)) return;
        var hc = Ensure(ship);
        if (!hc.IsAlive(x, y)) return;
        hc.Hp[y * hc.D.W + x] = 0; hc.Recount(); ship.CellVersion++;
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
        hc.Recount();
        if (hc.Alive == 0) return; // gemi tümden gitti: parça parça işlemeye gerek yok (Fate öldürür)
        int n = d.W * d.H;
        var label = _label is { } l && l.Length >= n ? l : _label = new int[Math.Max(n, 256)];
        var queue = _queue is { } q && q.Length >= n ? q : _queue = new int[Math.Max(n, 256)];
        Array.Clear(label, 0, n);

        // 4-komşu bileşenler
        int comps = 0, keep = 0, keepSize = 0;
        int anchor = d.Anchor >= 0 && hc.Hp[d.Anchor] > 0 ? d.Anchor : -1;
        if (anchor < 0 && d.CoreCount > 0) for (int i = 0; i < n; i++) if (d.Core[i] && hc.Hp[i] > 0) { anchor = i; break; }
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
                // biçimli kare yalnız dolu kenarından bağlanır (tam karede bütün kenarlar dolu)
                int e = d.Edges[i];
                if (x > 0 && (e & 8) != 0 && (d.Edges[i - 1] & 2) != 0 && hc.Hp[i - 1] > 0 && label[i - 1] == 0) { label[i - 1] = comps; queue[tail++] = i - 1; }
                if (x < d.W - 1 && (e & 2) != 0 && (d.Edges[i + 1] & 8) != 0 && hc.Hp[i + 1] > 0 && label[i + 1] == 0) { label[i + 1] = comps; queue[tail++] = i + 1; }
                if (y > 0 && (e & 1) != 0 && (d.Edges[i - d.W] & 4) != 0 && hc.Hp[i - d.W] > 0 && label[i - d.W] == 0) { label[i - d.W] = comps; queue[tail++] = i - d.W; }
                if (y < d.H - 1 && (e & 4) != 0 && (d.Edges[i + d.W] & 1) != 0 && hc.Hp[i + d.W] > 0 && label[i + d.W] == 0) { label[i + d.W] = comps; queue[tail++] = i + d.W; }
            }
            if (anchor < 0 && size > keepSize) { keep = comps; keepSize = size; }
        }
        if (anchor >= 0) keep = label[anchor];

        // köprüden kopan bileşenler: enkaz
        if (comps > 1)
        {
            for (int c = 1; c <= comps; c++)
            {
                if (c == keep) continue;
                var cells = new List<int>();
                for (int i = 0; i < n; i++) if (label[i] == c && hc.Hp[i] > 0) cells.Add(i);
                foreach (int i in cells) hc.Hp[i] = 0;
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
        hc.Recount();
        ship.RecomputeStats(); // kütle, itki, güç, kalkan: kalan kare ve parçalardan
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
            float mx = hc.MaxOf(i);
            if (hp <= 0 || hp >= mx) continue;
            int before = hc.State(i);
            float add = MathF.Min(mx - hp, amount);
            hc.Hp[i] = hp + add; amount -= add;
            if (hc.State(i) != before) changed = true;
        }
        hc.Recount();
        if (changed) ship.CellVersion++;
    }

    /// <summary>Kayıttan kare durumunu yükler (boyut uymazsa ya da hiç kare kalmamışsa yok sayılır). Parçalar da buna göre düşer.</summary>
    public static void Load(Ship ship, float[]? saved)
    {
        if (saved is null || !Applies(ship) || saved.Length != ship.Design.Hull.Width * ship.Design.Hull.Height) return;
        if (!saved.Any(v => v > 0)) return;
        var hc = Ensure(ship);
        for (int i = 0; i < saved.Length; i++) hc.Hp[i] = hc.D.Hull[i] ? Math.Clamp(saved[i], 0, hc.MaxOf(i)) : 0;
        hc.Recount();
        if (hc.Share < MinShare || hc.CoreLost) { ship.RepairAll(); return; } // ölü gemi kaydı: sağlam aç
        for (int p = 0; p < hc.D.PartCells.Length; p++)
        {
            var pc = hc.D.PartCells[p];
            if (pc.Length == 0 || !ship.IsPartAlive(p)) continue;
            int dead = 0;
            foreach (int i in pc) if (hc.Hp[i] <= 0) dead++;
            if (dead * 2 >= pc.Length) ship.PartHp[p] = 0;
        }
        ship.CellVersion++;
        ship.RecomputeStats();
    }

    /// <summary>Yeniden kurulan parçanın altındaki kopmuş kareleri de geri getirir (sahada onarım, parça yeniden kurma).</summary>
    internal static void RestoreUnder(Ship ship, int part)
    {
        if (ship.Cells is not { } hc || part < 0 || part >= hc.D.PartCells.Length) return;
        foreach (int i in hc.D.PartCells[part])
            if (hc.Hp[i] <= 0) { hc.Hp[i] = hc.MaxOf(i) * 0.5f; ship.CellVersion++; }
        hc.Recount();
    }
}
