using Uzay.Sim.World;

namespace Uzay.Sim.Platform;

/// <summary>
/// Mağaza/platform katmanı (karar 353: yalnız Steam başarımları + istatistikler; karar 394: Steam Cloud).
/// Oyun kodu Steam'i doğrudan çağırmaz: bu arayüzü çağırır. Varsayılan NullPlatform hiçbir yere bağlanmaz
/// (Steam'siz derleme, demo ve testler); oyun tarafındaki GodotSteamPlatform, GodotSteam eklentisi
/// kuruluysa onun "Steam" tekilini kullanır. Bulut kaydı için kod gerekmez: Steamworks "Auto-Cloud"
/// user://saves klasörünü eşitleyecek şekilde ayarlanır (docs/kalan-mvp.md, görev 71).
/// </summary>
public interface IPlatform
{
    string Name { get; }
    bool Available { get; }
    void UnlockAchievement(string apiName);
    void SetStat(string apiName, int value);
    /// <summary>Biriken değişiklikleri sunucuya gönderir (Steam: StoreStats).</summary>
    void Store();
}

/// <summary>Bağlantısız platform: çağrıları yalnız sayar/hatırlar (test ve Steam'siz sürüm).</summary>
public sealed class NullPlatform : IPlatform
{
    public string Name => "none";
    public bool Available => false;
    public HashSet<string> Unlocked { get; } = new();
    public Dictionary<string, int> Stats { get; } = new();
    public int StoreCount { get; private set; }
    public void UnlockAchievement(string apiName) => Unlocked.Add(apiName);
    public void SetStat(string apiName, int value) => Stats[apiName] = value;
    public void Store() => StoreCount++;
}

/// <summary>
/// Simülasyon → platform eşitleme. Açılmış başarımları ve izlenen istatistikleri yalnız değiştiklerinde
/// gönderir; böylece her birkaç saniyede çağrılabilir. Eski kayıttan yüklenen başarımlar da ilk eşitlemede gider.
/// </summary>
public sealed class PlatformSync
{
    /// <summary>Steamworks'te tanımlanacak istatistikler (API adı, kariyer/başarım sayacı).</summary>
    public static readonly (string Api, string Stat)[] Stats =
    {
        ("STAT_PIRATES", "pirates"), ("STAT_JUMPS", "jumps"), ("STAT_MINED", "mined"),
        ("STAT_TRADE_INCOME", "trade_income"), ("STAT_CONTRACTS", "contracts"), ("STAT_VISITED", "visited"),
        ("STAT_BATTLES", "battles"), ("STAT_LORE", "lore"), ("STAT_DAYS", "day"),
    };

    private readonly IPlatform _platform;
    private readonly HashSet<string> _sent = new();
    private readonly Dictionary<string, int> _stats = new();

    public PlatformSync(IPlatform platform) => _platform = platform;
    public IPlatform Platform => _platform;

    /// <summary>Yeni kariyerde (ya da kayıt yüklenince) gönderilmiş kümesini sıfırla; Steam tarafı zaten tekrarı yok sayar.</summary>
    public void Reset() { _sent.Clear(); _stats.Clear(); }

    /// <summary>Değişen her şeyi gönderir; bir şey gönderildiyse Store çağırır. Gönderilen öğe sayısını döndürür.</summary>
    public int Sync(Simulation sim)
    {
        int n = 0;
        foreach (var a in Achievements.All)
        {
            if (!sim.Achievements.Contains(a.Id) || !_sent.Add(a.Id)) continue;
            _platform.UnlockAchievement(Achievements.SteamName(a));
            n++;
        }
        foreach (var (api, stat) in Stats)
        {
            int v = (int)MathF.Floor(Achievements.Value(sim, stat));
            // Steam istatistikleri yalnız artar: daha küçük değer (yeni kariyer) gönderilmez.
            if (_stats.TryGetValue(api, out int old) && v <= old) continue;
            _stats[api] = v;
            _platform.SetStat(api, v);
            n++;
        }
        if (n > 0) _platform.Store();
        return n;
    }

    /// <summary>Steamworks'e girilecek başarım listesi (API adı, gizli mi, yerelleştirme anahtarları) CSV olarak.</summary>
    public static string AchievementTable()
    {
        var sb = new System.Text.StringBuilder("api_name,hidden,name_key,desc_key\n");
        foreach (var a in Achievements.All)
            sb.Append(Achievements.SteamName(a)).Append(',').Append(a.Hidden ? 1 : 0)
              .Append(",ACH_").Append(a.Id.ToUpperInvariant()).Append("_NAME,ACH_").Append(a.Id.ToUpperInvariant()).Append("_DESC\n");
        return sb.ToString();
    }
}
