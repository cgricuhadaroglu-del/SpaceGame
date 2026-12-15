namespace Uzay.Sim.Data;

/// <summary>
/// Parça varyantı (Cosmoteer kararı C7, görev 669-684): veriden üretilen çeşitler. Dosya: game/data/variants.json.
/// Her varyant uygun temel parçalardan "&lt;temel&gt;@&lt;varyant&gt;" kimlikli yeni parça üretir; sanatı temelden alır.
/// Çarpanlar sıfır olmayan değerlere uygulanır (ör. "damage" yalnız silahta etkilidir).
/// Tech: açan teknoloji (null = kilitsiz). Relic: dükkânda ve dönüşümde yok; yalnız anomali/terk edilmiş gemi ödülü.
/// </summary>
public sealed record VariantDef
{
    public required string Id { get; init; }
    public string? Tech { get; init; }
    public bool Relic { get; init; }
    public List<PartCategory> Categories { get; init; } = new();
    public int MaxTier { get; init; } = 4;
    public Dictionary<string, float> Mods { get; init; } = new();
}

public static class Variants
{
    public const char Sep = '@';
    public static readonly string[] Excluded = { "corridor", "quarters", "quarters_large", "bunk", "door", "radiator" };

    public static bool IsVariant(string id) => id.IndexOf(Sep) >= 0;
    public static string BaseOf(string id) => id.IndexOf(Sep) is var i and >= 0 ? id[..i] : id;
    public static string? VariantOf(string id) => id.IndexOf(Sep) is var i and >= 0 ? id[(i + 1)..] : null;
    public static string IdFor(string baseId, string variant) => baseId + Sep + variant;

    /// <summary>Kataloğa yüklü varyant tanımları (kilit ve ad için).</summary>
    public static IReadOnlyDictionary<string, VariantDef> Defs => _defs;
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, VariantDef> _defs = new();

    public static bool Eligible(PartDef p, VariantDef v) =>
        !p.Unique && !IsVariant(p.Id) && p.Tier <= v.MaxTier && v.Categories.Contains(p.Category) && !Excluded.Any(p.HasTag);

    public static PartDef Make(PartDef p, VariantDef v)
    {
        float M(string k) => v.Mods.TryGetValue(k, out var f) ? f : 1f;
        var tags = p.Tags.Concat(new[] { "variant", "v_" + v.Id }).Concat(v.Relic ? new[] { "relic" } : Array.Empty<string>()).Distinct().ToArray();
        return p with
        {
            Id = IdFor(p.Id, v.Id), Sprite = p.Art, Tags = tags,
            Hp = p.Hp * M("hp"), Mass = p.Mass * M("mass"), Price = MathF.Round(p.Price * M("price")),
            Damage = p.Damage * M("damage"), FireRate = p.FireRate * M("fireRate"), Range = p.Range * M("range"),
            ProjectileSpeed = p.ProjectileSpeed * M("projectileSpeed"), PowerDraw = p.PowerDraw * M("powerDraw"),
            PowerOutput = p.PowerOutput * M("powerOutput"), Thrust = p.Thrust * M("thrust"),
            ShieldCapacity = p.ShieldCapacity * M("shieldCapacity"), ShieldRegen = p.ShieldRegen * M("shieldRegen"),
        };
    }

    /// <summary>Tüm uygun parçalar için varyantları kataloğa ekler; eklenen sayıyı döndürür.</summary>
    public static int Expand(GameCatalog cat, IEnumerable<VariantDef> defs)
    {
        int n = 0;
        foreach (var v in defs)
        {
            _defs[v.Id] = v;
            foreach (var p in cat.Parts.Values.Where(p => Eligible(p, v)).ToList())
            {
                if (cat.Parts.ContainsKey(IdFor(p.Id, v.Id))) continue;
                cat.AddPart(Make(p, v));
                n++;
            }
        }
        return n;
    }

    public static int ExpandJson(GameCatalog cat, string json, string source = "variants.json") =>
        Expand(cat, GameCatalog.Parse<List<VariantDef>>(json, source));
}
