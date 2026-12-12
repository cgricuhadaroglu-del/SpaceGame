namespace Uzay.Sim.World;

/// <summary>
/// Dönen otomatik yedekler (karar 394; Steam Cloud yayında). Kayıt yazılmadan önce eski dosya yedeklenir:
/// elle kayıt her seferinde, otomatik kayıt en çok MinAutoInterval'de bir (sık kenetlenme yedekleri silip süpürmesin).
/// Her türden en yeni Keep yedek kalır. Dosya işlemleri oyun tarafında; kural burada, test edilebilir.
/// </summary>
public static class Backups
{
    public const int Keep = 5;
    public static readonly TimeSpan MinAutoInterval = TimeSpan.FromMinutes(10);

    public sealed record Entry(string Name, DateTime Time);

    public static string Prefix(string slot) => slot + "-";

    public static string NameFor(string slot, DateTime now) => $"{Prefix(slot)}{now:yyyyMMdd-HHmmss}";

    /// <summary>Bu yazımda eski kaydın yedeklenip yedeklenmeyeceği ve silinecek eski yedekler.</summary>
    public static (bool Backup, List<string> Delete) Plan(string slot, IEnumerable<Entry> existing, DateTime now, bool manual)
    {
        var mine = existing.Where(e => e.Name.StartsWith(Prefix(slot), StringComparison.Ordinal)).OrderByDescending(e => e.Time).ToList();
        bool backup = manual || mine.Count == 0 || now - mine[0].Time >= MinAutoInterval;
        int keepOld = backup ? Keep - 1 : Keep;
        var delete = mine.Skip(keepOld).Select(e => e.Name).ToList();
        return (backup, delete);
    }
}
