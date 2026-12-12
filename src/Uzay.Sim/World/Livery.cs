namespace Uzay.Sim.World;

/// <summary>Oyuncu gemisinin adı, boyası ve amblemi (karar 370; karar 309: oyuncuya özgü renk halkası + ad).</summary>
public sealed record LiveryData(string Name, int Paint, int Emblem);

/// <summary>
/// Gemi kişiselleştirme (karar 370: ad + boya + amblem). Boya 8 renklik paletten (-1 = boyasız), amblem 8 biçimden
/// (-1 = yok) seçilir. Değişiklik ücretsiz ve yalnız istasyonda (varsayım). Ad 24 karakterle sınırlı.
/// </summary>
public static class Livery
{
    public static readonly string[] Palette =
    {
        "#d9822b", "#3f7fbf", "#4fa36b", "#b8423c", "#8a5cc2", "#d8c25a", "#e7e2d6", "#3a3d44",
    };
    public const int EmblemCount = 8;
    public const int MaxName = 24;
    public static readonly LiveryData Default = new("", -1, -1);

    public static string CleanName(string? name)
    {
        var s = new string((name ?? "").Where(c => !char.IsControl(c)).ToArray()).Trim();
        return s.Length > MaxName ? s[..MaxName].TrimEnd() : s;
    }

    public static TradeResult Set(Simulation sim, Flight.Ship player, string? name, int paint, int emblem)
    {
        if (sim.DockedStation(player) is null) return TradeResult.NotDocked;
        sim.Livery = new LiveryData(CleanName(name), Math.Clamp(paint, -1, Palette.Length - 1), Math.Clamp(emblem, -1, EmblemCount - 1));
        return TradeResult.Ok;
    }

    /// <summary>Seçili boya (yoksa null: gemi kendi renginde).</summary>
    public static string? PaintHex(Simulation sim) => sim.Livery.Paint >= 0 && sim.Livery.Paint < Palette.Length ? Palette[sim.Livery.Paint] : null;
}
