using System.Globalization;
using Uzay.Sim.Data;

namespace Uzay.Sim.World;

/// <summary>Hile sonucu: başarı, strings.csv anahtarı ve biçim argümanları.</summary>
public sealed record CheatResult(bool Ok, string Key, params object[] Args);

/// <summary>
/// Deneme hileleri (kullanıcı oynama notu 13.12 17:56Z; karar 205 uyumu: hile açılan kayıtta başarım ve Steam başarımı kapanır).
/// Konsol satırı: komut + argümanlar, Türkçe ya da İngilizce ad. Her komut belirlenimci ve geri alınamaz; ilk komut kaydı
/// "hileli" işaretler (Mech.Cheated, kayda girer).
/// </summary>
public static class Cheats
{
    /// <summary>Komut adı → (eş adlar). Yardım listesi bu sırayla gösterilir.</summary>
    public static readonly (string Id, string[] Aliases)[] Commands =
    {
        ("credits", new[] { "kredi", "para", "money" }),
        ("cargo", new[] { "mal", "kaynak", "goods" }),
        ("part", new[] { "parca", "parça" }),
        ("tech", new[] { "teknoloji", "arastir", "research" }),
        ("fleet", new[] { "filo", "gemi", "ship" }),
        ("fight", new[] { "savas", "savaş", "battle", "pirates" }),
        ("repair", new[] { "onar", "heal" }),
        ("god", new[] { "tanri", "tanrı", "olumsuz" }),
        ("map", new[] { "harita", "reveal" }),
        ("rep", new[] { "itibar", "reputation" }),
        ("help", new[] { "yardim", "yardım", "?" }),
    };

    public static string? Resolve(string word)
    {
        word = word.Trim().ToLowerInvariant();
        foreach (var (id, al) in Commands) if (id == word || al.Contains(word)) return id;
        return null;
    }

    public static CheatResult Run(Simulation sim, string line, GameCatalog? cat = null)
    {
        var a = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (a.Length == 0) return new(false, "CHEAT_EMPTY");
        var cmd = Resolve(a[0]);
        if (cmd is null) return new(false, "CHEAT_UNKNOWN", a[0]);
        if (cmd == "help") return new(true, "CHEAT_HELP");
        float Num(int i, float def) => a.Length > i && float.TryParse(a[i], NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : def;
        var p = sim.PlayerShip;
        CheatResult r;
        switch (cmd)
        {
            case "credits":
            {
                float n = Num(1, 100000);
                sim.Credits += n;
                r = new(true, "CHEAT_CREDITS", n);
                break;
            }
            case "cargo":
            {
                if (p is null) return new(false, "CHEAT_NO_SHIP");
                string good = a.Length > 1 && sim.Economy.Goods.Any(g => g.Id == a[1]) ? a[1] : sim.Economy.Goods.FirstOrDefault()?.Id ?? "";
                if (good == "") return new(false, "CHEAT_UNKNOWN", a.Length > 1 ? a[1] : "");
                float n = MathF.Min(Num(2, 10), p.CargoFree);
                p.AddCargo(good, n);
                r = new(true, "CHEAT_CARGO", n, good);
                break;
            }
            case "part":
            {
                if (a.Length < 2 || cat is not null && !cat.Parts.ContainsKey(a[1])) return new(false, "CHEAT_UNKNOWN", a.Length > 1 ? a[1] : "");
                int n = (int)Num(2, 1);
                sim.Inventory[a[1]] = sim.Inventory.GetValueOrDefault(a[1]) + n;
                r = new(true, "CHEAT_PART", n, a[1]);
                break;
            }
            case "tech":
            {
                int era = (int)Num(1, 5);
                int added = 0;
                foreach (var t in Research.Techs.Where(t => t.Era <= era))
                    if (!sim.Mech.Techs.Contains(t.Id)) { sim.Mech.Techs.Add(t.Id); added++; }
                r = new(true, "CHEAT_TECH", added, era);
                break;
            }
            case "fleet":
            {
                if (p is null) return new(false, "CHEAT_NO_SHIP");
                var design = a.Length > 1 ? sim.ShipyardDesigns.FirstOrDefault(d => d.Blueprint.Id == a[1]) : sim.ShipyardDesigns.OrderByDescending(Fleet.Price).FirstOrDefault(d => !Research.DesignLocked(sim, d));
                if (design is null) return new(false, "CHEAT_UNKNOWN", a.Length > 1 ? a[1] : "");
                int n = Math.Clamp((int)Num(2, 1), 1, 20);
                for (int i = 0; i < n; i++) Fleet.Add(sim, design, p.Position + new System.Numerics.Vector2(30 + i * 12, (i % 3 - 1) * 20), p.Style);
                r = new(true, "CHEAT_FLEET", n, design.Blueprint.Id);
                break;
            }
            case "fight":
            {
                int n = Warbands.Launch(sim, Math.Clamp((int)Num(1, 8), 1, 60));
                r = new(true, "CHEAT_FIGHT", n);
                break;
            }
            case "repair":
            {
                int n = 0;
                foreach (var s in sim.Ships.Where(s => p is not null && s.Faction == p.Faction && !s.Destroyed)) { s.RepairAll(); s.CrewLog = null; n++; }
                r = new(true, "CHEAT_REPAIR", n);
                break;
            }
            case "god":
                sim.Mech.God = !sim.Mech.God;
                r = new(true, sim.Mech.God ? "CHEAT_GOD_ON" : "CHEAT_GOD_OFF");
                break;
            case "map":
            {
                foreach (var s in sim.Galaxy.Systems) s.Known = true;
                r = new(true, "CHEAT_MAP", sim.Galaxy.Systems.Count);
                break;
            }
            case "rep":
            {
                float v = Num(1, 80);
                foreach (var k in sim.Reputation.Keys.ToList()) sim.Reputation[k] = v;
                foreach (var f in new[] { "republic_a", "republic_b", "minor_league", "minor_guild" }) sim.Reputation[f] = v;
                r = new(true, "CHEAT_REP", v);
                break;
            }
            default: return new(false, "CHEAT_UNKNOWN", a[0]);
        }
        if (!sim.Mech.Cheated) { sim.Mech.Cheated = true; Career.Add(sim, "cheats"); }
        return r;
    }
}
