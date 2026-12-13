using Uzay.Sim.Data;

namespace Uzay.Sim.World;

/// <summary>Sürüm notu (Cosmoteer C8, görev 685-692): oyuncunun gördüğü "Neler yeni" listesi.</summary>
public sealed record ChangelogEntry(string Version, string Date, List<string> Tr, List<string> En);

/// <summary>Sürüm kanalı + değişiklik günlüğü. Dosya: game/data/changelog.json. Kanal: test (Discord test sürümü), demo, release.</summary>
public sealed record ChangelogFile(string Channel, List<ChangelogEntry> Entries)
{
    public static readonly string[] Channels = { "test", "demo", "release" };

    public static ChangelogFile Parse(string json) => GameCatalog.Parse<ChangelogFile>(json, "changelog.json");

    public ChangelogEntry? Latest => Entries.Count > 0 ? Entries[0] : null;

    /// <summary>Dile göre satırlar (Türkçe yoksa İngilizce).</summary>
    public static IReadOnlyList<string> Lines(ChangelogEntry e, string lang) => lang.StartsWith("tr") && e.Tr.Count > 0 ? e.Tr : e.En;

    /// <summary>Son görülen sürümden yeni mi (menüde "yeni" işareti).</summary>
    public bool IsNewerThan(string? seen) => Latest is { } l && l.Version != seen;
}
