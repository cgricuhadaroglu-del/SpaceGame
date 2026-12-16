using System.Numerics;
using Uzay.Sim.Data;

namespace Uzay.Sim.Ships;

/// <summary>
/// Editör geri al / yinele yığını (görev 155). Değişiklikten ÖNCEKİ durum Push edilir.
/// </summary>
public sealed class EditHistory<T>
{
    private readonly List<T> _undo = new();
    private readonly List<T> _redo = new();
    public int Limit { get; init; } = 100;

    public int UndoCount => _undo.Count;
    public int RedoCount => _redo.Count;
    public bool CanUndo => _undo.Count > 0;
    public bool CanRedo => _redo.Count > 0;

    public void Push(T before)
    {
        _undo.Add(before);
        if (_undo.Count > Limit) _undo.RemoveAt(0);
        _redo.Clear();
    }

    /// <returns>Geri dönülecek durum; yoksa default.</returns>
    public T? Undo(T current)
    {
        if (_undo.Count == 0) return default;
        var s = _undo[^1];
        _undo.RemoveAt(_undo.Count - 1);
        _redo.Add(current);
        return s;
    }

    public T? Redo(T current)
    {
        if (_redo.Count == 0) return default;
        var s = _redo[^1];
        _redo.RemoveAt(_redo.Count - 1);
        _undo.Add(current);
        return s;
    }

    public void Clear() { _undo.Clear(); _redo.Clear(); }
}

/// <summary>Editör kolaylıkları (görev 156-161): ayna, rol, eksik tamamlama, hata çözüm ipucu.</summary>
public static class DesignTools
{
    /// <summary>Gövdenin yatay eksenine göre ayna (burun +X, ayna Y'de). Saat yönü dönüş 90↔270.</summary>
    /// <summary>Aynalanan parçanın dönüşü: sıradan parça eksenine göre, biçimli zırh kendi geometrisine göre.</summary>
    public static int FlipRot(PartPlacement p, bool vertical) => FlipRot(p.Part, p.Rot, vertical);
    public static int FlipRot(string part, int rot, bool vertical)
    {
        if (CellShapes.PartFamily.TryGetValue(part, out var fam)) return CellShapes.FlipRot(fam, rot, vertical);
        return vertical ? rot switch { 90 => 270, 270 => 90, _ => rot } : rot switch { 0 => 180, 180 => 0, _ => rot };
    }

    public static PartPlacement Mirror(PartPlacement p, HullDef hull) =>
        p with { Y = hull.Height - p.Y, Rot = FlipRot(p, vertical: true) };

    /// <summary>Parça ayna ekseni üstünde mi (aynası kendisiyle çakışır).</summary>
    public static bool OnAxis(PartPlacement p, HullDef hull) => MathF.Abs(p.Y - hull.Height / 2f) < 0.26f;

    /// <summary>Baş/kıç aynası (atölye v2): X çevrilir, 0↔180.</summary>
    public static PartPlacement MirrorX(PartPlacement p, HullDef hull) =>
        p with { X = hull.Width - p.X, Rot = FlipRot(p, vertical: false) };

    public static bool OnAxisX(PartPlacement p, HullDef hull) => MathF.Abs(p.X - hull.Width / 2f) < 0.26f;

    /// <summary>
    /// Ayna kipi (atölye v2): 0 kapalı, 1 borda (üst/alt), 2 baş/kıç, 3 dört yön. Parçanın ayna eşlerini verir (kendisi hariç,
    /// eksen üstündeki parçanın kendisiyle çakışan eşi atlanır).
    /// </summary>
    public static List<PartPlacement> Mirrors(PartPlacement p, HullDef hull, int mode)
    {
        var list = new List<PartPlacement>();
        void Add(PartPlacement m)
        {
            if (MathF.Abs(m.X - p.X) < 0.26f && MathF.Abs(m.Y - p.Y) < 0.26f) return;
            if (list.Any(o => MathF.Abs(o.X - m.X) < 0.26f && MathF.Abs(o.Y - m.Y) < 0.26f)) return;
            list.Add(m);
        }
        if (mode is 1 or 3) Add(Mirror(p, hull));
        if (mode is 2 or 3) Add(MirrorX(p, hull));
        if (mode == 3) Add(MirrorX(Mirror(p, hull), hull));
        return list;
    }

    /// <summary>Grubu eksen noktası etrafında saat yönünde 90° döndürür (steps: 1 = 90°, -1 = -90°). Eksen hücre merkezi olmalı ki ızgara hizası korunsun.</summary>
    public static List<PartPlacement> RotateGroup(IEnumerable<PartPlacement> parts, Vector2 pivot, int steps)
    {
        steps = ((steps % 4) + 4) % 4;
        var list = new List<PartPlacement>();
        foreach (var p in parts)
        {
            float dx = p.X - pivot.X, dy = p.Y - pivot.Y;
            for (int k = 0; k < steps; k++) (dx, dy) = (-dy, dx);
            list.Add(p with { X = pivot.X + dx, Y = pivot.Y + dy, Rot = (p.Rot + 90 * steps) % 360 });
        }
        return list;
    }

    /// <summary>Grubu eksen noktasından geçen yatay çizgiye göre çevirir (borda aynası).</summary>
    public static List<PartPlacement> FlipGroup(IEnumerable<PartPlacement> parts, Vector2 pivot) =>
        parts.Select(p => p with { Y = 2 * pivot.Y - p.Y, Rot = FlipRot(p, vertical: true) }).ToList();

    /// <summary>Sorunun nasıl çözüleceğini anlatan strings.csv anahtarı (görev 158).</summary>
    public static string FixKey(BuildIssue issue) => issue.TextKey + "_FIX";

    /// <summary>Şablonun rol etiketi (görev 157): DESIGN_ROLE_* anahtarı için sonek.</summary>
    public static string Role(ShipDesign d)
    {
        var parts = d.Parts;
        int support = parts.Count(p => p.Def.Drones > 0 || p.Def.RepairRate > 0);
        int guns = parts.Count(p => p.Def.IsGun && !p.Def.HasTag("pd"));
        if (support > 0 && support * 2 >= guns) return "SUPPORT";
        if (parts.Any(p => p.Def.MineRate > 0)) return "MINING";
        var s = d.Stats;
        if (parts.Count(p => p.Def.Category == PartCategory.Cargo) >= 3 || (s.Cargo >= 40 && s.Dps < 15)) return "CARGO";
        if (s.Dps >= 8) return "COMBAT";
        if (parts.Any(p => p.Def.Category == PartCategory.Scanner)) return "SCOUT";
        return s.Mass < 40 ? "SCOUT" : "GENERAL";
    }

    /// <summary>
    /// Eksikleri tamamla (görev 161): köprü, motor ve enerji açığı varsa reaktör ekler.
    /// Motor geriye (küçük X), köprü öne (büyük X), reaktör ortaya yakın konur. Sığmayan eklenmez.
    /// </summary>
    /// <param name="available">Parça kimliği eklenebilir mi (kariyerde envanter); null = hepsi.</param>
    /// <returns>Yeni parça listesi ve eklenen parça kimlikleri.</returns>
    public static (List<PartPlacement> Parts, List<string> Added) Complete(Blueprint bp, GameCatalog catalog,
        BuildSettings? settings = null, Func<string, bool>? available = null)
    {
        settings ??= BuildSettings.Default;
        var parts = bp.Parts.ToList();
        var added = new List<string>();
        if (CustomHull.Resolve(catalog, bp) is not { } hull) return (parts, added);

        bool Has(PartCategory c) => parts.Any(p => catalog.Parts.TryGetValue(p.Part, out var d) && d.Category == c);
        // aday sırası: en iyi puanlı önce; sığmazsa sıradaki (küçük gövdeye büyük reaktör sığmaz)
        List<PartDef> Pick(PartCategory c, Func<PartDef, float> score) => catalog.Parts.Values
            .Where(d => d.Category == c && !d.Unique && !Variants.IsVariant(d.Id) && (available?.Invoke(d.Id) ?? true))
            .OrderBy(score).ThenBy(d => d.Id).ToList();

        bool TryAdd(List<PartDef> defs, int prefer)
        {
            foreach (var def in defs)
            {
                var spot = FindSpot(hull, Placed(parts, catalog), def, prefer, settings);
                if (spot is null) continue;
                parts.Add(new PartPlacement(def.Id, spot.Value.X, spot.Value.Y, 0));
                added.Add(def.Id);
                return true;
            }
            return false;
        }

        if (!Has(PartCategory.Bridge)) TryAdd(Pick(PartCategory.Bridge, d => d.Mass), +1);
        if (!Has(PartCategory.Engine)) TryAdd(Pick(PartCategory.Engine, d => d.Tier * 10f + d.Mass / MathF.Max(d.Thrust, 0.1f)), -1); // temel kademe önce (güç dengesi)
        for (int guard = 0; guard < 3; guard++)
        {
            var stats = ShipBuilder.ComputeStats(hull, Placed(parts, catalog));
            if (stats.PowerBalance >= 0) break;
            if (!TryAdd(Pick(PartCategory.Reactor, d => -d.PowerOutput / MathF.Max(d.Mass, 0.1f)), 0)) break;
        }
        return (parts, added);
    }

    /// <summary>Otomatik tasarım rolleri (görev 521-524).</summary>
    public static readonly string[] AutoRoles = { "gunship", "carrier", "supply", "tank" };

    /// <summary>
    /// Boş yerleri role göre doldurur (görev 521): önce eksikler (köprü, motor, reaktör), sonra rolün parçaları,
    /// her eklemeden sonra güç açığı olursa reaktör eklenir, olmazsa son parça geri alınır. Kütle sınırı aşılmaz.
    /// </summary>
    public static (List<PartPlacement> Parts, List<string> Added) AutoFill(Blueprint bp, GameCatalog catalog, string role,
        BuildSettings? settings = null, Func<string, bool>? available = null, int maxParts = 80)
    {
        settings ??= BuildSettings.Default;
        var (parts, added) = Complete(bp, catalog, settings, available);
        if (CustomHull.Resolve(catalog, bp) is not { } hull) return (parts, added);
        bool Ok(PartDef d) => !d.Unique && !Variants.IsVariant(d.Id) && (available?.Invoke(d.Id) ?? true);
        float Dps(PartDef d) => d.Damage * d.SustainedRate * Math.Max(1, d.Pellets);
        PartDef? Best(Func<PartDef, bool> f, Func<PartDef, float> score) => catalog.Parts.Values.Where(d => Ok(d) && f(d)).OrderByDescending(score).ThenBy(d => d.Id).FirstOrDefault();
        var gun = Best(d => d.IsGun && d.Damage > 0 && d.Category == PartCategory.Weapon, d => Dps(d) / (d.Width * d.Height));
        var turret = Best(d => d.IsGun && d.Damage > 0 && d.Category == PartCategory.Turret, d => Dps(d) / (d.Width * d.Height));
        var shield = Best(d => d.Category == PartCategory.Shield, d => d.ShieldCapacity / (d.Width * d.Height));
        var armor = Best(d => d.Category == PartCategory.Armor, d => d.Hp / (d.Width * d.Height));
        var reactor = Best(d => d.Category == PartCategory.Reactor, d => d.PowerOutput / (d.Width * d.Height));
        var hangar = Best(d => d.Category == PartCategory.Hangar, d => d.Drones);
        var supply = Best(d => d.HasTag("supply"), d => -d.Price);
        var pd = Best(d => d.HasTag("pd"), d => d.FireRate);
        // rol sırası: (parça, adet sınırı, tercih yönü). Önce motorlar: itki/kütle ≈ 6 hedefi (hazır savaş gemileri 6-9).
        int cells = hull.Cells;
        var plan = new List<(PartDef? Def, int Max, int Prefer)>();
        var engine = Best(d => d.Category == PartCategory.Engine, d => cells >= 100 ? d.Thrust : d.Thrust / (d.Width * d.Height)); // büyük gövdeye büyük motor
        if (engine is not null)
        {
            float target = 6f * (hull.Mass + hull.MassLimit * 0.45f);
            float have = Placed(parts, catalog).Sum(pp => pp.Def.Thrust);
            plan.Add((engine, (int)MathF.Ceiling(MathF.Max(0, target - have) / MathF.Max(1, engine.Thrust)), -1));
        }
        switch (role)
        {
            case "carrier": plan.Add((hangar, Math.Max(1, cells / 35), 0)); plan.Add((shield, Math.Max(1, cells / 80), 0)); plan.Add((pd, 2, 1)); plan.Add((turret, Math.Max(1, cells / 80), 1)); plan.Add((armor, cells / 12, 1)); break;
            case "supply": plan.Add((supply, Math.Max(2, cells / 30), 0)); plan.Add((shield, Math.Max(1, cells / 60), 0)); plan.Add((turret, Math.Max(1, cells / 60), 1)); plan.Add((armor, cells / 10, 1)); break;
            case "tank": plan.Add((shield, Math.Max(1, cells / 40), 0)); plan.Add((armor, cells / 4, 1)); plan.Add((turret, Math.Max(1, cells / 80), 1)); break;
            default: plan.Add((gun, Math.Max(2, cells / 40), 1)); plan.Add((turret, Math.Max(1, cells / 120), 1)); plan.Add((shield, Math.Max(1, cells / 70), 0)); plan.Add((pd, cells >= 60 ? 2 : 0, 1)); plan.Add((armor, cells / 10, 1)); break;
        }
        foreach (var (def, max, prefer) in plan)
        {
            if (def is null) continue;
            for (int n = 0; n < max && parts.Count < maxParts; n++)
            {
                var spot = FindSpot(hull, Placed(parts, catalog), def, prefer, settings);
                if (spot is null) break;
                parts.Add(new PartPlacement(def.Id, spot.Value.X, spot.Value.Y, 0));
                var stats = ShipBuilder.ComputeStats(hull, Placed(parts, catalog));
                bool fixedOk = stats.Mass <= stats.MassLimit;
                if (fixedOk && stats.PowerBalance < 0 && reactor is not null)
                {
                    var rs = FindSpot(hull, Placed(parts, catalog), reactor, 0, settings);
                    if (rs is not null)
                    {
                        parts.Add(new PartPlacement(reactor.Id, rs.Value.X, rs.Value.Y, 0));
                        stats = ShipBuilder.ComputeStats(hull, Placed(parts, catalog));
                        if (stats.PowerBalance >= 0 && stats.Mass <= stats.MassLimit) { added.Add(def.Id); added.Add(reactor.Id); continue; }
                        parts.RemoveAt(parts.Count - 1);
                    }
                }
                if (fixedOk && stats.PowerBalance >= 0) { added.Add(def.Id); continue; }
                parts.RemoveAt(parts.Count - 1);
                break;
            }
        }
        return (parts, added);
    }

    /// <summary>Tek parçayı ilk uygun yere koyar (benzersiz gemi üretimi; prefer -1 kıç, 0 orta, 1 burun). Yer yoksa false.</summary>
    public static bool PlaceOne(Blueprint bp, GameCatalog catalog, List<PartPlacement> parts, string partId, int prefer)
    {
        if (CustomHull.Resolve(catalog, bp) is not { } hull || !catalog.Parts.TryGetValue(partId, out var def)) return false;
        var spot = FindSpot(hull, Placed(parts, catalog), def, prefer, BuildSettings.Default);
        if (spot is null) return false;
        parts.Add(new PartPlacement(def.Id, spot.Value.X, spot.Value.Y, 0));
        return true;
    }

    private static List<PlacedPart> Placed(List<PartPlacement> parts, GameCatalog catalog)
    {
        var list = new List<PlacedPart>();
        foreach (var p in parts)
        {
            if (!catalog.Parts.TryGetValue(p.Part, out var d)) continue;
            var (w, h) = PlacedPart.Footprint(d, p.Rot);
            list.Add(new PlacedPart(d, p.X, p.Y, p.Rot, w, h));
        }
        return list;
    }

    /// <param name="prefer">-1 arka, +1 ön, 0 orta.</param>
    public static Vector2? FindSpot(HullDef hull, IReadOnlyList<PlacedPart> placed, PartDef def, int prefer, BuildSettings settings)
    {
        var (w, h) = PlacedPart.Footprint(def, 0);
        var spots = new List<Vector2>();
        for (float y = h / 2f; y <= hull.Height - h / 2f + 0.01f; y += 0.5f)
            for (float x = w / 2f; x <= hull.Width - w / 2f + 0.01f; x += 0.5f)
                spots.Add(new Vector2(x, y));
        float cy = hull.Height / 2f, cx = hull.Width / 2f;
        // önce hücreye oturan konumlar (yarım hücre kaymaları yer israf eder), sonra yarım adımlar
        bool Aligned(Vector2 s) => MathF.Abs((s.X - w / 2f) % 1f) < 0.01f && MathF.Abs((s.Y - h / 2f) % 1f) < 0.01f;
        foreach (var s in spots.OrderBy(s => Aligned(s) ? 0 : 1).ThenBy(s => prefer switch
                 {
                     < 0 => s.X * 10 + MathF.Abs(s.Y - cy),
                     > 0 => -s.X * 10 + MathF.Abs(s.Y - cy),
                     _ => MathF.Abs(s.X - cx) + MathF.Abs(s.Y - cy) * 1.5f,
                 }))
            if (ShipBuilder.CheckPlacement(hull, placed, def, s, 0, settings) is null) return s;
        return null;
    }
}
