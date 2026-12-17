namespace Uzay.Sim.World;

/// <summary>
/// Ticaret eğilimi (karar Q276-277, MVP boşluk raporu madde 10, 14.12): her oyun günü bulunulan sistem ve komşularındaki
/// istasyonların satış fiyatı kaydedilir (istasyon|mal başına son <see cref="Days"/> gün). Ticaret ekranı küçük grafik çizer.
/// Kayıt boyutu küçük kalsın diye yalnız yakın çevre yazılır ve <see cref="MaxKeys"/> anahtarı aşınca en eskiler atılır.
/// </summary>
public static class PriceTrend
{
    public const int Days = 12, MaxKeys = 600;

    public static string Key(string station, string good) => station + "|" + good;

    public static IReadOnlyList<float> Of(Simulation sim, string station, string good) =>
        sim.Mech.Trend.TryGetValue(Key(station, good), out var l) ? l : Array.Empty<float>();

    /// <summary>Eğilim: son değerin ilk değere oranı − 1 (en az 2 nokta yoksa 0).</summary>
    public static float Change(IReadOnlyList<float> l) => l.Count < 2 || l[0] <= 0 ? 0 : l[^1] / l[0] - 1f;

    public static void OnNewDay(Simulation sim)
    {
        var t = sim.Mech.Trend;
        var here = sim.CurrentSystem.Id;
        foreach (var sid in sim.Galaxy.Neighbors(here).Prepend(here))
            foreach (var st in sim.Galaxy[sid].Stations)
                foreach (var m in st.Market)
                {
                    float price = Economy.UnitPrice(sim, sim.Galaxy[sid], m, false);
                    if (!float.IsFinite(price) || price <= 0) continue;
                    var k = Key(st.Id, m.Good);
                    if (!t.TryGetValue(k, out var l)) { t[k] = l = new List<float>(); sim.Mech.TrendOrder.Add(k); }
                    l.Add(MathF.Round(price, 1));
                    if (l.Count > Days) l.RemoveAt(0);
                }
        while (sim.Mech.TrendOrder.Count > MaxKeys) { t.Remove(sim.Mech.TrendOrder[0]); sim.Mech.TrendOrder.RemoveAt(0); }
    }
}
