using System.Text.RegularExpressions;
using Xunit;

namespace Uzay.Sim.Tests;

/// <summary>TR + EN (karar 373): her metin anahtarı iki dilde dolu; koddaki ve verideki anahtarlar tabloda var.</summary>
public class LocaleTests
{
    private static string Game => Path.GetFullPath(Path.Combine(TestData.DataDir, ".."));

    /// <summary>Basit CSV okuyucu (tırnaklı alanlar, "" kaçışı).</summary>
    private static List<string[]> ReadCsv(string path)
    {
        var rows = new List<string[]>();
        foreach (var line in File.ReadAllLines(path))
        {
            if (line.Length == 0) continue;
            var cells = new List<string>();
            var cur = new System.Text.StringBuilder();
            bool q = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (q)
                {
                    if (c == '"' && i + 1 < line.Length && line[i + 1] == '"') { cur.Append('"'); i++; }
                    else if (c == '"') q = false;
                    else cur.Append(c);
                }
                else if (c == '"') q = true;
                else if (c == ',') { cells.Add(cur.ToString()); cur.Clear(); }
                else cur.Append(c);
            }
            cells.Add(cur.ToString());
            rows.Add(cells.ToArray());
        }
        return rows;
    }

    private static Dictionary<string, string[]> Table()
    {
        var rows = ReadCsv(Path.Combine(Game, "locale", "strings.csv"));
        return rows.Skip(1).GroupBy(r => r[0]).ToDictionary(g => g.Key, g => g.First());
    }

    [Fact]
    public void EveryRow_HasBothLanguages_AndNoDuplicates()
    {
        var rows = ReadCsv(Path.Combine(Game, "locale", "strings.csv"));
        Assert.Equal("keys", rows[0][0]);
        var bad = rows.Where(r => r.Length != 3 || r.Any(string.IsNullOrWhiteSpace)).Select(r => r[0]).ToList();
        Assert.True(bad.Count == 0, "eksik/bozuk satır: " + string.Join(", ", bad));
        var dup = rows.GroupBy(r => r[0]).Where(g => g.Count() > 1).Select(g => g.Key).ToList();
        Assert.True(dup.Count == 0, "çift anahtar: " + string.Join(", ", dup));
    }

    [Fact]
    public void KeysUsedInScripts_Exist()
    {
        var table = Table();
        var rx = new Regex("Tr\\(\"([A-Z0-9_]+)\"\\)");
        var missing = new SortedSet<string>();
        foreach (var f in Directory.GetFiles(Path.Combine(Game, "scripts"), "*.cs"))
            foreach (Match m in rx.Matches(File.ReadAllText(f)))
                if (!table.ContainsKey(m.Groups[1].Value)) missing.Add(m.Groups[1].Value + " (" + Path.GetFileName(f) + ")");
        Assert.True(missing.Count == 0, "tabloda yok: " + string.Join(", ", missing));
    }

    [Fact]
    public void NameKeysInData_Exist()
    {
        var table = Table();
        var rx = new Regex("\"nameKey\"\\s*:\\s*\"([A-Z0-9_]+)\"");
        var missing = new SortedSet<string>();
        foreach (var f in Directory.GetFiles(TestData.DataDir, "*.json", SearchOption.AllDirectories))
            foreach (Match m in rx.Matches(File.ReadAllText(f)))
                if (!table.ContainsKey(m.Groups[1].Value)) missing.Add(m.Groups[1].Value);
        Assert.True(missing.Count == 0, "tabloda yok: " + string.Join(", ", missing));
    }
}
