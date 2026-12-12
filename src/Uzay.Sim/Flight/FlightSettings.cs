namespace Uzay.Sim.Flight;

/// <summary>
/// Uçuş hissi ayarları. Dosya: game/data/flight.json. Kod değiştirmeden ayarlanır
/// (plan riski "uçuş hissi tutmaz" için önlem).
/// </summary>
public sealed record FlightSettings
{
    /// <summary>
    /// Uçuş desteği sönümü (1/sn). Gemi itki kesilince hızının bu oranda azalmasıyla
    /// "hafif atalet" verir. 0 = tam Newton, büyük = arcade. Son hız ≈ ivme / sönüm.
    /// </summary>
    public float LinearDamping { get; init; } = 0.6f;

    /// <summary>Güvenlik tavanı (birim/sn).</summary>
    public float MaxSpeed { get; init; } = 60f;

    /// <summary>En yüksek dönüş hızı (radyan/sn).</summary>
    public float MaxTurnRate { get; init; } = 3.5f;

    /// <summary>Hedef açıya bu kadar yakınsa (radyan) dönüş tamam sayılır.</summary>
    public float HeadingTolerance { get; init; } = 0.002f;

    public static FlightSettings Default { get; } = new();
}
