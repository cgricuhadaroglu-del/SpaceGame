using System.Numerics;
using System.Runtime.CompilerServices;
using Uzay.Sim.Data;

namespace Uzay.Sim.World;

/// <summary>Sistem karakteri: içerik karışımını eğen küçük farklar. Signal/Sight = öne çıkan tür ("" = karışık).</summary>
public sealed record TraitDef(string Id, int SignalDelta = 0, string Signal = "", int SightDelta = 0, string Sight = "", int CampDelta = 0,
    float Mine = 1f, string[]? Marks = null);

/// <summary>Adlı yer: türü (ad kalıbı LANDMARK_KIND_x "{0} Geçidi"), özel adı ve yeri.</summary>
public sealed record Landmark(int Index, string Kind, string Name, Vector2 Pos);

/// <summary>
/// Sistem çeşitliliği (kullanıcı 14.12 06:28Z: "her bir yıldız sistemi aynı olmamalı, varyantı olmalı").
/// Her sisteme tohumdan bir KARAKTER verilir (24 tür; 2 atlama içindeki iki sistem aynı karakteri almaz) ve 1-2 ADLI YER
/// (galakside her ad bir kez). Karakter yeni kural eklemez; mevcut içeriğin karışımını eğer: sinyal sayısı ve türü,
/// görülecek yer sayısı ve türü, kamp sayısı, kazı verimi. Adlı yere ilk kez yaklaşmak küçük bir keşif ödülü verir.
/// Tohumdan türer, kayıt gerektirmez (yalnız keşfedilen adlı yerler Mech.LandmarksSeen'de).
/// </summary>
public static class SystemTraits
{
    public const float MarkReach = 34f;
    public const float MarkResearch = 4f;

    public static readonly TraitDef Plain = new("plain");

    public static readonly TraitDef[] Defs =
    {
        new("graveyard", SignalDelta: 1, Signal: "derelict", Sight: "wreckfield", Marks: new[] { "grave", "drift", "tooth" }),
        new("crossroads", SightDelta: 1, Sight: "skirmish", Marks: new[] { "span", "pass", "anchor" }),
        new("quiet", Signal: "stash", CampDelta: -1, Marks: new[] { "garden", "cradle", "lantern" }),
        new("smugglers", SignalDelta: 1, Signal: "cache", Marks: new[] { "hollow", "veil", "shelf" }),
        new("listening", SignalDelta: 1, Signal: "data", Marks: new[] { "choir", "watch", "lantern" }),
        new("rich_belt", Sight: "depot", Mine: 1.3f, Marks: new[] { "reef", "shelf", "forge" }),
        new("picked_clean", SignalDelta: 1, Signal: "relic", Mine: 0.75f, Marks: new[] { "hollow", "tooth", "well" }),
        new("old_front", SightDelta: 1, Sight: "wreckfield", Signal: "survivors", Marks: new[] { "grave", "watch", "span" }),
        new("pilgrim", Signal: "relic", SignalDelta: 1, Marks: new[] { "choir", "crown", "well" }),
        new("storm", Signal: "ambush", Sight: "wreckfield", Marks: new[] { "veil", "tooth", "reef" }),
        new("dead_end", SignalDelta: 2, Signal: "cache", CampDelta: 1, Marks: new[] { "cradle", "hollow", "anchor" }),
        new("hunting_ground", Signal: "ambush", Sight: "skirmish", CampDelta: 1, Marks: new[] { "tooth", "watch", "grave" }),
        new("beacon", Signal: "data", SightDelta: 1, Sight: "depot", Marks: new[] { "lantern", "crown", "span" }),
        new("scrapyard", SignalDelta: 1, Signal: "derelict", Sight: "depot", Marks: new[] { "forge", "drift", "shelf" }),
        new("frontier", Signal: "survivors", SightDelta: 1, CampDelta: 1, Marks: new[] { "watch", "pass", "anchor" }),
        new("garden", Signal: "stash", CampDelta: -1, Marks: new[] { "garden", "crown", "cradle" }),
        new("ember", Signal: "relic", Mine: 1.15f, Marks: new[] { "forge", "well", "tooth" }),
        new("bright", Signal: "data", SignalDelta: 1, Marks: new[] { "crown", "lantern", "choir" }),
        new("hermit", SignalDelta: 1, Signal: "survivors", CampDelta: -1, Marks: new[] { "cradle", "well", "veil" }),
        new("toll", Sight: "skirmish", Signal: "stash", CampDelta: 1, Marks: new[] { "pass", "span", "anchor" }),
        new("echo", SignalDelta: 2, Signal: "data", Marks: new[] { "choir", "hollow", "veil" }),
        new("drift", SightDelta: 1, Sight: "wreckfield", Signal: "cache", Marks: new[] { "drift", "reef", "shelf" }),
        new("market", Sight: "depot", Signal: "stash", SignalDelta: 1, Marks: new[] { "anchor", "span", "garden" }),
        new("lonely", SignalDelta: 1, Marks: new[] { "lantern", "well", "pass" }),
    };

    public static readonly string[] MarkKinds =
    {
        "pass", "reef", "drift", "watch", "grave", "well", "lantern", "shelf", "crown", "hollow", "anchor", "choir", "tooth", "span", "garden", "forge", "cradle", "veil",
    };

    /// <summary>
    /// Karakter kümesi (14.12): harita rengi/simgesi ve sözleşme türü aynı kümeden okunur.
    /// wreck = enkaz ve eski savaş, danger = silahlı ve riskli, calm = sakin, signal = sinyal ve bilgi, riches = maden ve ticaret, ancient = kadim iz.
    /// </summary>
    public static readonly string[] Groups = { "wreck", "danger", "calm", "signal", "riches", "ancient" };

    public static string Group(string trait) => trait switch
    {
        "graveyard" or "scrapyard" or "drift" or "old_front" => "wreck",
        "hunting_ground" or "storm" or "toll" or "smugglers" or "frontier" or "dead_end" => "danger",
        "quiet" or "garden" or "hermit" or "lonely" or "plain" => "calm",
        "listening" or "beacon" or "bright" or "echo" => "signal",
        "rich_belt" or "market" or "crossroads" => "riches",
        _ => "ancient", // pilgrim, picked_clean, ember
    };

    /// <summary>Karakter haritada biliniyor mu: sistem gezildiyse ya da hakkında söylenti/sonda/harita bilgisi varsa (ipucu).</summary>
    public static bool Revealed(Simulation sim, StarSystem sys) => sys.Visited || (sys.Known && sim.Mech.Rumors.Contains(sys.Id));

    private sealed class Table
    {
        public TraitDef[] Traits = Array.Empty<TraitDef>();
        public List<Landmark>[] Marks = Array.Empty<List<Landmark>>();
    }

    // Galaksiden türeyen değişmez tablo (kural durumu değil; aynı galaksi nesnesi = aynı tablo)
    private static readonly ConditionalWeakTable<Galaxy, Table> Cache = new();

    private static bool Fits(Galaxy g, StarSystem s, string id)
    {
        bool station = s.Stations.Count > 0 && !Elders.Closed(g, s);
        bool border = g.Neighbors(s.Id).Any(n => g[n].Owner != s.Owner);
        bool pirate = g.Faction(s.Owner).Kind == FactionKind.Pirate;
        return id switch
        {
            "graveyard" => s.Danger >= 1,
            "crossroads" => s.Gates.Count >= 3,
            "quiet" => s.Danger == 0 && station,
            "smugglers" => s.Danger >= 1 || pirate,
            "listening" => !station || s.Gates.Count <= 2,
            "rich_belt" => s.Asteroids.Count >= 6,
            "picked_clean" => s.Asteroids.Count is > 0 and < 6,
            "old_front" => border,
            "pilgrim" => s.Ruin is not null || s.InscribedGate is not null || s.Mega is not null,
            "storm" => s.Nebula is not null || s.Hazard is not null,
            "dead_end" => s.Gates.Count == 1,
            "hunting_ground" => s.Danger >= 2 || pirate,
            "beacon" => station,
            "scrapyard" => station && s.Danger >= 1,
            "frontier" => !station || border,
            "garden" => s.Danger == 0 && s.Planets.Count >= 5,
            "ember" => s.StarType is "red" or "orange",
            "bright" => s.StarType is "blue" or "white",
            "hermit" => !station && s.Danger <= 1,
            "toll" => s.Gates.Count >= 2 && s.Danger >= 1,
            "market" => s.Stations.Count >= 2,
            _ => true, // echo, drift, lonely: her yere uyar
        };
    }

    private static Table Build(Galaxy g)
    {
        int n = g.Systems.Count;
        var t = new Table { Traits = new TraitDef[n], Marks = new List<Landmark>[n] };
        var rng = new Random(unchecked(g.Seed * 9973 + 41));
        var used = new int[Defs.Length];
        var index = Defs.Select((d, i) => (d.Id, i)).ToDictionary(x => x.Id, x => x.i);
        // rastgele sırayla dolaş: düşük numaralı sistemler hep ilk seçeneği almasın
        var order = Enumerable.Range(0, n).OrderBy(_ => rng.Next()).ToList();
        foreach (int id in order)
        {
            var sys = g[id];
            if (id == g.StartSystem) { t.Traits[id] = Defs.First(d => d.Id == "quiet"); used[index["quiet"]]++; continue; }
            var near = new HashSet<string>();
            foreach (int a in g.Neighbors(id))
            {
                if (t.Traits[a] is { } ta) near.Add(ta.Id);
                foreach (int b in g.Neighbors(a)) if (b != id && t.Traits[b] is { } tb) near.Add(tb.Id);
            }
            var fits = Defs.Where(d => Fits(g, sys, d.Id)).ToList();
            var free = fits.Where(d => !near.Contains(d.Id)).ToList();
            if (free.Count == 0) free = Defs.Where(d => !near.Contains(d.Id)).ToList(); // koşulu gevşet, mesafeyi koru
            if (free.Count == 0) free = fits;
            // en az kullanılan karakterler öne (galakside dengeli dağılım), eşitlikte tohum
            int min = free.Min(d => used[index[d.Id]]);
            var pool = free.Where(d => used[index[d.Id]] <= min + 1).ToList();
            var pick = pool[rng.Next(pool.Count)];
            t.Traits[id] = pick;
            used[index[pick.Id]]++;
        }
        var names = new HashSet<string>();
        for (int id = 0; id < n; id++)
        {
            var sys = g[id];
            var r = new Random(unchecked(g.Seed * 4271 + id * 137 + 7));
            var list = new List<Landmark>();
            var kinds = t.Traits[id].Marks ?? MarkKinds;
            int count = id == g.StartSystem ? 1 : 1 + (r.NextDouble() < 0.45 ? 1 : 0);
            for (int i = 0; i < count; i++)
            {
                // ilk yer karakterin kendi türlerinden, ikincisi tüm havuzdan (aynı karakterli iki sistem de ayrışsın)
                string kind = i == 0 ? kinds[r.Next(kinds.Length)] : MarkKinds[r.Next(MarkKinds.Length)];
                if (list.Any(l => l.Kind == kind)) kind = MarkKinds[(Array.IndexOf(MarkKinds, kind) + 5) % MarkKinds.Length];
                string name = "";
                for (int k = 0; k < 40; k++) { name = Name(r); if (names.Add(name)) break; }
                Vector2 pos = default;
                for (int k = 0; k < 16; k++)
                {
                    float a = (float)(r.NextDouble() * MathF.Tau), d = 140f + (float)r.NextDouble() * 260f;
                    pos = sys.StarPosition + new Vector2(MathF.Cos(a), MathF.Sin(a)) * d;
                    if (sys.Gates.All(x => Vector2.Distance(x.Position, pos) > 60f) && sys.Stations.All(x => Vector2.Distance(x.Position, pos) > 70f)
                        && list.All(x => Vector2.Distance(x.Pos, pos) > 120f)) break;
                }
                list.Add(new Landmark(i, kind, name, pos));
            }
            t.Marks[id] = list;
        }
        return t;
    }

    private static readonly string[] A = { "Va", "Ke", "Or", "Sa", "Ti", "Mu", "El", "Ha", "Yu", "Do", "Zi", "Be", "Ra", "No", "Ka", "Il", "Te", "Su", "Ar", "Me", "Go", "Ne", "Pa", "Ul", "Ce", "Di", "Ev", "Fa" };
    private static readonly string[] B = { "rek", "lan", "men", "ris", "dor", "zan", "vir", "tun", "sel", "kar", "nem", "bas", "yel", "gur", "han", "tay", "mir", "sul", "dem", "koz", "ral", "ven" };
    private static readonly string[] C = { "", "", "", "a", "i", "on", "et", "ur" };

    private static string Name(Random r) => A[r.Next(A.Length)] + B[r.Next(B.Length)] + C[r.Next(C.Length)];

    private static Table Get(Galaxy g) => Cache.GetValue(g, Build);

    /// <summary>Sistemin karakteri.</summary>
    public static TraitDef Of(Galaxy g, StarSystem sys) => sys.Id >= 0 && sys.Id < g.Systems.Count ? Get(g).Traits[sys.Id] : Plain;

    /// <summary>Sistemin adlı yerleri (1-2).</summary>
    public static IReadOnlyList<Landmark> Marks(Galaxy g, StarSystem sys) => sys.Id >= 0 && sys.Id < g.Systems.Count ? Get(g).Marks[sys.Id] : Array.Empty<Landmark>();

    private static string Key(int sys, int idx) => sys + ":" + idx;

    public static bool Seen(Simulation sim, StarSystem sys, int idx) => sim.Mech.LandmarksSeen.Contains(Key(sys.Id, idx));

    /// <summary>Henüz yaklaşılmamış adlı yerler.</summary>
    public static List<Landmark> Unseen(Simulation sim, StarSystem sys) => Marks(sim.Galaxy, sys).Where(l => !Seen(sim, sys, l.Index)).ToList();

    public static float MineFactor(Simulation sim) => Of(sim.Galaxy, sim.CurrentSystem).Mine;

    /// <summary>Adlı yere ilk yaklaşma: keşif kaydı, küçük araştırma puanı (karakterli sistemlerin görülmeye değer noktası).</summary>
    public static void Step(Simulation sim)
    {
        if (sim.PlayerShip is not { } p) return;
        var sys = sim.CurrentSystem;
        foreach (var l in Marks(sim.Galaxy, sys))
        {
            if (Vector2.Distance(l.Pos, p.Position) > MarkReach + p.Design.Radius || Seen(sim, sys, l.Index)) continue;
            sim.Mech.LandmarksSeen.Add(Key(sys.Id, l.Index));
            sim.Mech.ResearchBonus += MarkResearch;
            Career.Add(sim, "landmarks");
            sim.Mech.LastLandmark = l.Kind + "|" + l.Name;
            Contracts.Advance(sim, Contracts.Chart, sys.Id);
        }
    }

    /// <summary>Sistemin içerik imzası (ölçüm: iki sistem aynı mı). Karakter + adlı yer türleri + yıldız + gezegen sayısı.</summary>
    public static string Signature(Galaxy g, StarSystem sys) =>
        Of(g, sys).Id + "/" + string.Join("+", Marks(g, sys).Select(l => l.Kind).OrderBy(x => x)) + "/" + sys.StarType + "/" + sys.Planets.Count;
}
