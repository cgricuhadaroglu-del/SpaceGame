using System;
using System.Collections.Concurrent;
using System.IO;
using System.Linq;
using Godot;
using Uzay.Sim;

namespace Uzay.Game;

/// <summary>
/// İsteğe bağlı hata raporu (karar 380: yalnız izinle, kullanım verisi yok). Godot'un hata akışını dinler; ayar açıkken
/// bir C# istisnası görünce user://reports/error-*.txt yazar (en çok 30 sn'de bir). Hiçbir şey ağa gitmez: oyuncu dosyayı
/// isterse forum/Discord'a ekler. Son 60 günlük satırı da rapora koyar. Kaydedilen dosyalar sonraki açılışta bildirilir.
/// </summary>
public partial class CrashReporter : Logger
{
    public const string Dir = "user://reports";
    private static CrashReporter? _instance;
    private static string _dirAbs = "";
    private readonly ConcurrentQueue<string> _recent = new();
    private DateTime _lastWrite = DateTime.MinValue;
    public static Func<Simulation?>? SimSource;
    public static string? LastWritten { get; private set; }

    public static void Install()
    {
        if (_instance is not null) return;
        DirAccess.MakeDirRecursiveAbsolute(Dir);
        _dirAbs = ProjectSettings.GlobalizePath(Dir);
        _instance = new CrashReporter();
        OS.AddLogger(_instance);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => _instance.Report(e.ExceptionObject?.ToString() ?? "unknown");
    }

    public static string DirPath => _dirAbs;

    private void Remember(string line)
    {
        _recent.Enqueue(line.TrimEnd());
        while (_recent.Count > 60) _recent.TryDequeue(out _);
    }

    public override void _LogMessage(string message, bool error) => Remember(message);

    public override void _LogError(string function, string file, int line, string code, string rationale, bool editorNotify, int errorType, Godot.Collections.Array<ScriptBacktrace> scriptBacktraces)
    {
        string text = $"[{(errorType == 1 ? "WARN" : "ERROR")}] {function} {file}:{line} {code} {rationale}";
        Remember(text);
        if (errorType != 1 && (code + rationale).Contains("Exception")) Report(text);
    }

    private void Report(string error)
    {
        if (!Settings.CrashReports) return;
        var now = DateTime.Now;
        if ((now - _lastWrite).TotalSeconds < 30) return;
        _lastWrite = now;
        try
        {
            Simulation? sim = null;
            try { sim = SimSource?.Invoke(); } catch { }
            string body = Uzay.Sim.World.Reports.Crash(error, _recent.ToArray(), Main.Version, OS.GetName(), now.ToString("yyyy-MM-dd HH:mm:ss"), sim);
            string path = Path.Combine(_dirAbs, $"error-{Uzay.Sim.World.Reports.Stamp(now)}.txt");
            File.WriteAllText(path, body);
            LastWritten = path;
        }
        catch { /* rapor yazılamazsa oyunu etkilemesin */ }
    }

    /// <summary>Önceki oturumlarda yazılmış, henüz bildirilmemiş hata raporları.</summary>
    public static string[] Unseen(string lastSeen)
    {
        if (!Directory.Exists(_dirAbs)) return Array.Empty<string>();
        return Directory.GetFiles(_dirAbs, "error-*.txt").Select(Path.GetFileName).Where(f => string.CompareOrdinal(f, lastSeen) > 0).OrderBy(f => f).ToArray()!;
    }
}
