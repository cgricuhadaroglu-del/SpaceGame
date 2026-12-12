namespace Uzay.Sim.World;

/// <summary>
/// Kariyer sayaçları (karar 401 kariyer özeti, karar 390 savaş özeti). Kayıtta sözlük olarak tutulur; yeni sayaç
/// eklemek eski kayıtları bozmaz. Anahtarlar: play_time,
/// trade_income, mined, jumps, battles, damage_dealt, damage_taken, ships_lost, fleet_lost, prizes, scans.
/// </summary>
public static class Career
{
    public static void Add(Simulation sim, string key, float v = 1) =>
        sim.CareerStats[key] = sim.CareerStats.GetValueOrDefault(key) + v;

    public static float Get(Simulation sim, string key) => sim.CareerStats.GetValueOrDefault(key);
}
