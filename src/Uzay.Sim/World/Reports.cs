using System.Globalization;
using System.Text;

namespace Uzay.Sim.World;

/// <summary>
/// Yerel rapor metinleri: geri bildirim formu (karar 379) ve isteğe bağlı çökme raporu (karar 380). Hiçbiri ağa gönderilmez;
/// oyuncu dosyayı forum/Discord'a kendisi ekler. Kişisel bilgi yazılmaz: yalnız oyun sürümü, işletim sistemi adı ve oyun durumu özeti.
/// </summary>
public static class Reports
{
    public static readonly string[] Categories = { "bug", "balance", "idea", "other" };
    public const int MaxText = 4000;

    /// <summary>Oyun durumu özeti (her iki rapor da kullanır).</summary>
    public static string State(Simulation sim)
    {
        var inv = CultureInfo.InvariantCulture;
        var p = sim.PlayerShip;
        var sb = new StringBuilder();
        sb.AppendLine($"seed: {sim.Galaxy.Seed}");
        sb.AppendLine($"system: {sim.CurrentSystem.Name} (#{sim.CurrentSystem.Id}, danger {sim.CurrentSystem.Danger})");
        sb.AppendLine($"scenario: {(sim.ScenarioId.Length > 0 ? sim.ScenarioId : "-")}  difficulty: {Difficulty.KeyOf(sim.Difficulty)}");
        sb.AppendLine(string.Format(inv, "play_time_min: {0:0.0}  day: {1}", Career.Get(sim, "play_time") / 60f, sim.Day));
        sb.AppendLine(string.Format(inv, "credits: {0:0}  crew: {1}  morale: {2:0}  officers: {3}", sim.Credits, sim.CrewTotal, sim.Morale, sim.Officers.Count));
        sb.AppendLine(p is null ? "ship: (none)" : string.Format(inv, "ship: {0}  hull {1:0}/{2:0}  cargo {3:0}/{4:0}", p.Design.Blueprint.Id, p.HullHp, p.HullMax, p.CargoUsed, p.CargoCapacity));
        sb.AppendLine($"fleet: {Fleet.Count(sim)}  pirates_killed: {sim.PiratesKilled}  achievements: {sim.Achievements.Count}");
        return sb.ToString();
    }

    public static string Feedback(string category, string text, string version, string os, string time, Simulation? sim)
    {
        if (Array.IndexOf(Categories, category) < 0) category = "other";
        text = (text ?? "").Trim();
        if (text.Length > MaxText) text = text[..MaxText];
        var sb = new StringBuilder();
        sb.AppendLine("# Uzay feedback");
        sb.AppendLine($"category: {category}");
        sb.AppendLine($"version: {version}");
        sb.AppendLine($"os: {os}");
        sb.AppendLine($"time: {time}");
        sb.AppendLine();
        sb.AppendLine(text.Length == 0 ? "(empty)" : text);
        if (sim is not null) { sb.AppendLine(); sb.AppendLine("## state"); sb.Append(State(sim)); }
        return sb.ToString();
    }

    public static string Crash(string error, IEnumerable<string> recentLog, string version, string os, string time, Simulation? sim)
    {
        var sb = new StringBuilder();
        sb.AppendLine("# Uzay error report (local only)");
        sb.AppendLine($"version: {version}");
        sb.AppendLine($"os: {os}");
        sb.AppendLine($"time: {time}");
        sb.AppendLine();
        sb.AppendLine("## error");
        sb.AppendLine(error);
        sb.AppendLine();
        sb.AppendLine("## recent log");
        foreach (var l in recentLog.TakeLast(40)) sb.AppendLine(l);
        if (sim is not null) { sb.AppendLine(); sb.AppendLine("## state"); sb.Append(State(sim)); }
        return sb.ToString();
    }

    /// <summary>Dosya adı için zaman damgası.</summary>
    public static string Stamp(DateTime t) => t.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
}
