namespace Uzay.Sim.World;

/// <summary>Bir istasyonun seviye atlaması (arayüz bildirimi okuyup sıfırlar).</summary>
public sealed record StationLevelUp(string StationKey, string? StationArg, int Level);

/// <summary>
/// İstasyon seviyeleri (karar 322: seviye başına görünüm, 3-4 seviye). Oyuncunun bir istasyonla yaptığı ticaret
/// (alınan + satılan birim) istasyonu büyütür: 150 / 500 / 1.200 birimde seviye 2 / 3 / 4. Her seviye üretimi ve
/// tüketimi %25 hızlandırır (stok daha çabuk toparlanır). Görünüm: seviye başına ek halka, iskele kolları, fener.
/// </summary>
public static class StationGrowth
{
    public const int MaxLevel = 4;
    public static readonly float[] Thresholds = { 150f, 500f, 1200f };
    public const float RatePerLevel = 0.25f;

    public static float Trade(Simulation sim, string stationId) => sim.StationTrade.TryGetValue(stationId, out var v) ? v : 0f;

    public static int LevelFor(float trade)
    {
        int level = 1;
        foreach (var t in Thresholds) if (trade >= t) level++;
        return level;
    }

    /// <summary>Sonraki seviyeye kalan birim (en üst seviyede 0).</summary>
    public static float ToNext(Simulation sim, Station st)
    {
        float t = Trade(sim, st.Id);
        foreach (var th in Thresholds) if (t < th) return th - t;
        return 0;
    }

    public static float RateFactor(Station st) => 1f + RatePerLevel * (st.Level - 1);

    /// <summary>Ticaretten sonra: sayaç + seviye.</summary>
    public static void OnTrade(Simulation sim, Station st, float units)
    {
        sim.StationTrade[st.Id] = Trade(sim, st.Id) + units;
        int lv = LevelFor(sim.StationTrade[st.Id]);
        if (lv > st.Level)
        {
            st.Level = lv;
            sim.LastStationLevel = new StationLevelUp(st.Def.NameKey, st.Def.NameArg, lv);
            Career.Add(sim, "station_levels");
        }
    }

    /// <summary>Yüklemede: bütün istasyonların seviyesi sayaçtan.</summary>
    public static void Sync(Simulation sim)
    {
        foreach (var st in sim.Galaxy.Systems.SelectMany(s => s.Stations)) st.Level = LevelFor(Trade(sim, st.Id));
    }
}
