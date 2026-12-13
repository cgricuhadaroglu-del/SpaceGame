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
    public static PartPlacement Mirror(PartPlacement p, HullDef hull) =>
        p with { Y = hull.Height - p.Y, Rot = p.Rot switch { 90 => 270, 270 => 90, _ => p.Rot } };

    /// <summary>Parça ayna ekseni üstünde mi (aynası kendisiyle çakışır).</summary>
    public static bool OnAxis(PartPlacement p, HullDef hull) => MathF.Abs(p.Y - hull.Height / 2f) < 0.26f;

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
        if (!catalog.Hulls.TryGetValue(bp.Hull, out var hull)) return (parts, added);

        bool Has(PartCategory c) => parts.Any(p => catalog.Parts.TryGetValue(p.Part, out var d) && d.Category == c);
        // aday sırası: en iyi puanlı önce; sığmazsa sıradaki (küçük gövdeye büyük reaktör sığmaz)
        List<PartDef> Pick(PartCategory c, Func<PartDef, float> score) => catalog.Parts.Values
            .Where(d => d.Category == c && !d.Unique && (available?.Invoke(d.Id) ?? true))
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
