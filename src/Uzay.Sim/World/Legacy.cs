namespace Uzay.Sim.World;

/// <summary>Oyuncunun bütün kariyerlerinin özeti (oyun dışında, user://legacy.json). Kariyer kimliği → ün puanı.</summary>
public sealed record LegacyData(Dictionary<string, float> Scores)
{
    public static LegacyData Empty => new(new Dictionary<string, float>());
}

/// <summary>Bu oyunun başında uygulanan miras (kayıtta).</summary>
public sealed record LegacyBonus(int Careers, float BestScore, string RankKey, float Credits, float Reputation);

/// <summary>
/// Miras aktarımı (karar 352: yeni oyun ün/tasarım/unvanla başlar, tam NG+ yok).
/// - Tasarımlar zaten oyun dışında saklanır (atölye şablonları, user://), her yeni oyunda açıktır.
/// - Ün: her kayıtta bu kariyerin puanı miras dosyasına yazılır (Career.Score). Yeni oyun, önceki kariyerlerin en iyisine
///   göre küçük bir başlangıç kazanır: en iyi puanın 2 katı kadar kredi (en çok 2.000 ¢) ve her güçle itibar
///   (100 puan başına +1, en çok +10). Unvan: en iyi kariyerin rütbesi, "… varisi" olarak kariyer ekranında görünür.
/// Yeni oyun ekranından kapatılabilir.
/// </summary>
public static class Legacy
{
    public const float CreditsPerScore = 2f;
    public const float MaxCredits = 2000f;
    public const float ScorePerRep = 100f;
    public const float MaxRep = 10f;

    /// <summary>Bu kariyerin puanını mirasa yazar (aynı kariyer güncellenir).</summary>
    public static LegacyData Record(LegacyData? old, Simulation sim)
    {
        var scores = new Dictionary<string, float>(old?.Scores ?? new());
        if (string.IsNullOrEmpty(sim.CareerId)) return new LegacyData(scores);
        scores[sim.CareerId] = MathF.Max(scores.GetValueOrDefault(sim.CareerId), Career.Score(sim));
        return new LegacyData(scores);
    }

    /// <summary>Yeni oyunun alacağı miras (önceki kariyerlerden; yoksa null).</summary>
    public static LegacyBonus? BonusFor(LegacyData? data, string? exceptCareer = null)
    {
        var others = (data?.Scores ?? new()).Where(kv => kv.Key != exceptCareer && kv.Value > 0).Select(kv => kv.Value).ToList();
        if (others.Count == 0) return null;
        float best = others.Max();
        string rank = Career.Ranks.Last(r => best >= r.Min).Key;
        return new LegacyBonus(others.Count, best, rank, MathF.Min(MaxCredits, MathF.Round(best * CreditsPerScore)), MathF.Min(MaxRep, MathF.Floor(best / ScorePerRep)));
    }

    public static void Apply(Simulation sim, LegacyBonus bonus)
    {
        sim.Credits += bonus.Credits;
        if (bonus.Reputation > 0) foreach (var f in Reputation.Republics(sim)) Reputation.Add(sim, f, bonus.Reputation);
        sim.Legacy = bonus;
    }
}
