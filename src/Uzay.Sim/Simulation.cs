namespace Uzay.Sim;

/// <summary>
/// Oyun dünyasının motordan bağımsız kökü. Godot katmanı yalnızca
/// <see cref="Update"/> çağırır ve durumu okuyup çizer.
/// Adım 2'de gemiler, parça kayıtları ve uçuş buraya eklenecek.
/// </summary>
public sealed class Simulation
{
    public SimClock Clock { get; } = new();

    /// <summary>Her sabit adımda bir kez tetiklenir (test ve hata ayıklama için).</summary>
    public event Action<long>? Stepped;

    /// <summary>Gerçek kare süresiyle çağrılır; gereken sayıda sabit adım koşar.</summary>
    public int Update(double realDeltaSeconds)
    {
        int steps = Clock.Advance(realDeltaSeconds);
        long firstTick = Clock.Tick - steps;
        for (int i = 1; i <= steps; i++)
            Step(firstTick + i);
        return steps;
    }

    private void Step(long tick)
    {
        // Adım 2: sistemler (uçuş, enerji, çarpışma) burada sırayla koşacak.
        Stepped?.Invoke(tick);
    }
}
