using System.Globalization;
using System.Text;
using Uzay.Sim;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;

namespace Uzay.Balance;

/// <summary>
/// 14.12 sistem çeşitliliği ölçümü (kullanıcı: "her bir yıldız sistemi aynı olmamalı, varyantı olmalı").
/// `--variety [tohumlar] [sistem]`. Yeni oyunda (hiç oynanmadan) her sistemin içerik profilini çıkarır:
/// sinyal türleri + görülecek yer türleri + kamp sayısı (+ varsa sistem karakteri ve adlı yerler).
/// Ölçüler: ayrı profil sayısı, bir komşusuyla aynı profili taşıyan sistem oranı, hiç sinyali olmayan sistem.
/// Sistem karakteri yansıma ile okunur ki aynı dosya eski sürümde de derlensin (önce/sonra karşılaştırması).
/// </summary>
public static class Variety
{
    public static int Main(string[] args, string root, string data, GameCatalog cat, Uzay.Sim.Flight.FlightSettings flight, Uzay.Sim.Combat.CombatSettings combat,
        GalaxyDef gdef, EconomyDef eco, Func<string, ShipDesign?> design)
    {
        var inv = CultureInfo.InvariantCulture;
        var seeds = args.Length > 1 ? args[1].Split(',').Select(x => int.Parse(x, inv)).ToArray() : new[] { 1, 2, 3, 4 };
        int systems = args.Length > 2 ? int.Parse(args[2], inv) : 200;
        var traits = typeof(Simulation).Assembly.GetType("Uzay.Sim.World.SystemTraits");
        var sigM = traits?.GetMethod("Signature");
        var sb = new StringBuilder();
        sb.AppendLine($"Sistem karakteri: {(traits is null ? "yok (eski sürüm)" : "var")}. {systems} sistem, yeni oyun.");
        sb.AppendLine();
        sb.AppendLine("| Tohum | Ayrı içerik profili | Komşusuyla aynı profil | Sinyalsiz sistem | Hiçbir şeyi olmayan | Ayrı tam imza | Komşusuyla aynı tam imza | Sinyal türü |");
        sb.AppendLine("|---|---|---|---|---|---|---|---|");
        foreach (int seed in seeds)
        {
            var sim = Measure.NewGame(data, cat, flight, combat, gdef, eco, design, seed, systems, startStory: true);
            sim.Mech.ResearchAll = false;
            var g = sim.Galaxy;
            var prof = new string[g.Systems.Count]; var full = new string[g.Systems.Count];
            int noSignal = 0, nothing = 0; var kinds = new HashSet<string>();
            foreach (var s in g.Systems)
            {
                var sig = Signals.Of(sim, s); var sights = Sights.For(sim, s); int camps = Camps.Sites(sim, s).Count;
                foreach (var x in sig) kinds.Add(x.Kind);
                if (sig.Count == 0) noSignal++;
                bool story = sim.MainStory.Arcs.Any(a => a.Anchor == s.Id && a.Id != MainStory.MainId);
                bool uniq = sim.Mech.Uniques.Any(u => u.System == s.Id);
                if (sig.Count == 0 && !story && !uniq && !Lore.Sites(sim, s).Any() && s.Stations.Count == 0) nothing++;
                prof[s.Id] = string.Join("+", sig.Select(x => x.Kind).OrderBy(x => x)) + "/" + string.Join("+", sights.Select(x => x.Kind).OrderBy(x => x)) + "/" + camps;
                full[s.Id] = prof[s.Id] + "/" + s.StarType + "/" + s.Planets.Count + "/" + s.Stations.Count + (sigM is null ? "" : "/" + sigM.Invoke(null, new object[] { g, s }));
            }
            int same(string[] a) => g.Systems.Count(s => g.Neighbors(s.Id).Any(n => a[n] == a[s.Id]));
            sb.AppendLine($"| {seed} | {prof.Distinct().Count()} | {same(prof)} (%{100.0 * same(prof) / systems:0}) | {noSignal} | {nothing} | {full.Distinct().Count()} | {same(full)} (%{100.0 * same(full) / systems:0}) | {kinds.Count} |");
        }
        Console.WriteLine(sb.ToString());
        Directory.CreateDirectory(Path.Combine(root, "docs"));
        File.WriteAllText(Path.Combine(root, "docs", "denge-cesitlilik" + (traits is null ? "-once" : "") + ".md"), sb.ToString());
        return 0;
    }
}
