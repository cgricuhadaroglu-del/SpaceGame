namespace Uzay.Sim.Ships;

/// <summary>Gemi kurma ve editör kuralları. Dosya: game/data/editor.json.</summary>
public sealed record BuildSettings
{
    /// <summary>Parça alanının en az bu oranı gövdenin üstünde olmalı (gövde desteği, karar 89). Varsayım.</summary>
    public float MinSupport { get; init; } = 0.6f;
    /// <summary>Bu alandan (hücre²) küçük üst üste binmeler yok sayılır (kenar teması serbest).</summary>
    public float OverlapTolerance { get; init; } = 0.02f;
    /// <summary>Parça kenarlarının birbirine yapışma uzaklığı (hücre), mıknatıs (karar 247).</summary>
    public float SnapDistance { get; init; } = 0.45f;
    /// <summary>Gövde ızgara çizgilerine zayıf yapışma uzaklığı (hücre).</summary>
    public float GridSnapDistance { get; init; } = 0.2f;

    public static BuildSettings Default { get; } = new();
}
