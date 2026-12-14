namespace Uzay.Sim.World;

/// <summary>
/// Takvim (karar 360: takvim olayları, krizleri ve zamanlı görevleri hafifçe yönlendirir; katı son tarih yok).
/// Bir gün = Crew.DaySeconds (5 dk oyun zamanı), yıl 100 gün, takvim Kapı Takvimi'nin 412. yılında başlar.
/// Teslimat sözleşmeleri kabulde bir "hızlı teslim" günü alır (1 + atlama sayısı gün). O güne kadar teslim edilirse
/// ödül %25 artar; sonra da teslim edilebilir, yalnız prim yoktur (katı son tarih yok).
/// </summary>
public static class Calendar
{
    public const int YearLength = 100;
    public const int StartYear = 412;
    public const float RushShare = 0.25f;

    public static int Year(int day) => StartYear + day / YearLength;
    public static int DayOfYear(int day) => day % YearLength + 1;

    public static int RushDays(Contract c) => 1 + c.Jumps;

    /// <summary>Kabul anında son prim günü yazılmış sözleşme.</summary>
    public static Contract Stamp(Simulation sim, Contract c) => c.Kind.Length > 0 ? c : c with { BonusDay = sim.Day + RushDays(c) };

    public static bool InRush(Simulation sim, Contract c) => c.BonusDay >= 0 && sim.Day <= c.BonusDay;

    public static float RushBonus(Simulation sim, Contract c) => InRush(sim, c) ? MathF.Round(c.Reward * RushShare) : 0f;
}
