namespace Uzay.Sim;

/// <summary>
/// Sabit adımlı saat. Görüntü kare süresini (gerçek zaman) biriktirir ve
/// simülasyonun kaç sabit adım ilerlemesi gerektiğini söyler.
/// Duraklatma ve oyun hızı (0,5x–4x) burada uygulanır; simülasyon kodu
/// her zaman aynı <see cref="StepSeconds"/> ile çalışır, böylece sonuç
/// kare hızından bağımsız ve tekrarlanabilir olur.
/// </summary>
public sealed class SimClock
{
    public const int TicksPerSecond = 60;
    public const double StepSeconds = 1.0 / TicksPerSecond;

    /// <summary>Tek karede en fazla bu kadar adım koşulur (yavaş makinede sarmal donmayı önler).</summary>
    public const int MaxStepsPerFrame = 16;

    public static readonly double[] AllowedSpeeds = { 0.5, 1.0, 2.0, 4.0 };

    private double _accumulator;
    private double _speed = 1.0;

    public bool Paused { get; set; }

    public double Speed
    {
        get => _speed;
        set
        {
            if (Array.IndexOf(AllowedSpeeds, value) < 0)
                throw new ArgumentOutOfRangeException(nameof(value), value, "İzin verilen hızlar: 0.5, 1, 2, 4");
            _speed = value;
        }
    }

    /// <summary>Başlangıçtan beri koşulan toplam adım.</summary>
    public long Tick { get; private set; }

    /// <summary>Simülasyon zamanı (saniye).</summary>
    public double SimSeconds => Tick * StepSeconds;

    /// <summary>
    /// Son adım ile bir sonraki adım arasındaki oran (0..1). Görüntü katmanı
    /// konumları bu oranla ara değerler (interpolasyon).
    /// </summary>
    public double Alpha => _accumulator / StepSeconds;

    /// <summary>Gerçek kare süresini ekler, koşulması gereken adım sayısını döndürür.</summary>
    public int Advance(double realDeltaSeconds)
    {
        if (realDeltaSeconds < 0) throw new ArgumentOutOfRangeException(nameof(realDeltaSeconds));
        if (Paused) return 0;

        _accumulator += realDeltaSeconds * _speed;
        int steps = (int)(_accumulator / StepSeconds);
        if (steps > MaxStepsPerFrame)
        {
            steps = MaxStepsPerFrame;
            _accumulator = 0; // geride kalan zamanı at, yakalamaya çalışma
        }
        else
        {
            _accumulator -= steps * StepSeconds;
        }
        Tick += steps;
        return steps;
    }
}
