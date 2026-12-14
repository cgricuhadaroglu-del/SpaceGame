namespace Uzay.Sim.World;

/// <summary>
/// Maden yatakları yavaşça yenilenir (karar Q56, MVP boşluk raporu madde 6, 14.12): her oyun günü her asteroit
/// başlangıç miktarının <see cref="DailyShare"/> kadarını geri kazanır (başlangıç miktarını aşmaz).
/// Tükenen alan yaklaşık <c>1 / DailyShare</c> günde (25 gün ≈ 2 saat) dolar; kazıp geçen oyuncuya sonsuz kaynak olmaz.
/// </summary>
public static class Deposits
{
    public const float DailyShare = 0.04f;

    public static void OnNewDay(Simulation sim)
    {
        foreach (var sys in sim.Galaxy.Systems)
            foreach (var a in sys.Asteroids)
                if (a.Amount < a.StartAmount) a.Amount = MathF.Min(a.StartAmount, a.Amount + a.StartAmount * DailyShare);
    }
}
