using System.Text.Json;
using Uzay.Sim.Data;

namespace Uzay.Sim.Ships;

/// <summary>
/// Gemi planı paylaşımı (karar 338: dosya ile içe/dışa aktarma, Workshop sonra). Dosya biçimi: {"format":"uzay-ship",
/// "version":1,"blueprint":{...}}; çıplak plan JSON'u da kabul edilir. İçe aktarılan plan doğrulanır: gövde ve tüm
/// parçalar bu sürümde var olmalı, gemi kurulabilmeli; kimlik çakışırsa sonuna sayı eklenir.
/// </summary>
public static class BlueprintShare
{
    public const string Format = "uzay-ship";
    public const int Version = 1;
    public const int MaxParts = 200;
    public const string Extension = ".uzay-ship.json";

    private sealed record Envelope(string Format, int Version, Blueprint Blueprint);

    public static string Export(Blueprint bp) => GameCatalog.ToJson(new Envelope(Format, Version, bp));

    public sealed record ImportResult(Blueprint? Blueprint, string? ErrorKey, string? Detail = null);

    public static ImportResult Import(string text, GameCatalog cat, IEnumerable<string> existingIds)
    {
        Blueprint? bp;
        try
        {
            using var doc = JsonDocument.Parse(text);
            if (doc.RootElement.TryGetProperty("format", out var f))
            {
                if (f.GetString() != Format) return new(null, "SHARE_ERR_FORMAT");
                if (doc.RootElement.TryGetProperty("version", out var v) && v.GetInt32() > Version) return new(null, "SHARE_ERR_VERSION");
                bp = doc.RootElement.GetProperty("blueprint").Deserialize<Blueprint>(GameCatalog.JsonOptions);
            }
            else bp = doc.RootElement.Deserialize<Blueprint>(GameCatalog.JsonOptions);
        }
        catch (Exception e) when (e is JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
        {
            return new(null, "SHARE_ERR_PARSE");
        }
        if (bp is null || string.IsNullOrWhiteSpace(bp.Hull)) return new(null, "SHARE_ERR_PARSE");
        if (bp.Parts.Count > MaxParts) return new(null, "SHARE_ERR_TOO_BIG");
        if (!cat.Hulls.ContainsKey(bp.Hull) || cat.Hulls[bp.Hull].NpcOnly) return new(null, "SHARE_ERR_HULL", bp.Hull);
        if (bp.Parts.FirstOrDefault(p => !cat.Parts.ContainsKey(p.Part)) is { } bad) return new(null, "SHARE_ERR_PART", bad.Part);
        var build = ShipBuilder.Build(bp, cat);
        if (build.Design is null) return new(null, "SHARE_ERR_BUILD");

        string id = Sanitize(bp.Id);
        var taken = existingIds.ToHashSet();
        string unique = id;
        for (int n = 2; taken.Contains(unique); n++) unique = $"{id}_{n}";
        string name = string.IsNullOrWhiteSpace(bp.NameKey) ? unique : bp.NameKey.Trim();
        if (name.Length > 40) name = name[..40];
        return new(bp with { Id = unique, NameKey = name }, null);
    }

    /// <summary>Dosya adına ve kimliğe uygun: küçük harf, rakam, alt çizgi; "user_" ile başlar.</summary>
    public static string Sanitize(string id)
    {
        var chars = (id ?? "").ToLowerInvariant().Select(c => (c >= 'a' && c <= 'z') || (c >= '0' && c <= '9') || c == '_' ? c : '_').ToArray();
        var s = new string(chars).Trim('_');
        if (s.Length > 40) s = s[..40];
        if (s.Length == 0) s = "ship";
        return s.StartsWith("user_") ? s : "user_" + s;
    }
}
