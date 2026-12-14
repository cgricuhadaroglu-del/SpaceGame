namespace Uzay.Sim.World;

/// <summary>Zorluk çarpanları (karar 334: ekonomi çarpanlarla, dinamik zorluk yok; karar 393: hazır + özel).</summary>
public sealed record DifficultyData(
    float EnemyDamage = 1f, float PirateFrequency = 1f, float Income = 1f, float RebuildShare = 0.5f, float StartCredits = 1f, float EventFrequency = 1f);

/// <summary>Hazır zorluklar ve çarpanların uygulandığı yerler: korsan hasarı, korsan sıklığı, satış ve ödül
/// geliri, gemi kaybında yeniden yapım payı, başlangıç kredisi.</summary>
public static class Difficulty
{
    public static readonly (string Key, DifficultyData Data)[] Presets =
    {
        ("DIFF_EASY", new DifficultyData(0.7f, 0.7f, 1.25f, 0.3f, 2f)),
        ("DIFF_NORMAL", new DifficultyData()),
        ("DIFF_HARD", new DifficultyData(1.3f, 1.35f, 0.85f, 0.75f, 0.5f)),
    };

    public static DifficultyData Normal => Presets[1].Data;

    /// <summary>Özel değerleri makul aralığa çeker.</summary>
    public static DifficultyData Clamp(DifficultyData d) => new(
        Math.Clamp(d.EnemyDamage, 0.25f, 3f), Math.Clamp(d.PirateFrequency, 0.25f, 3f), Math.Clamp(d.Income, 0.25f, 3f),
        Math.Clamp(d.RebuildShare, 0f, 1f), Math.Clamp(d.StartCredits, 0f, 10f), Math.Clamp(d.EventFrequency, 0.25f, 3f));

    /// <summary>Hazır ayarlardan biriyle aynıysa anahtarı, değilse DIFF_CUSTOM.</summary>
    public static string KeyOf(DifficultyData d) => Presets.FirstOrDefault(p => p.Data == d).Key ?? "DIFF_CUSTOM";

    /// <summary>Yeni oyunda uygula: çarpanlar + başlangıç kredisi.</summary>
    public static void Apply(Simulation sim, DifficultyData d)
    {
        sim.Difficulty = Clamp(d);
        sim.Credits = MathF.Round(sim.Economy.StartCredits * sim.Difficulty.StartCredits);
    }
}
