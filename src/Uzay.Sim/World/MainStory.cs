using System.Numerics;
using System.Text.Json.Serialization;
using Uzay.Sim.AI;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;

namespace Uzay.Sim.World;

// =====================================================================================================================
// Ana hikâye ve bölge hikâyeleri ("yay" motoru). Kullanıcı 13.12 19:27-19:32Z: oyun ana hikâyeye yönlendirmeli,
// hikâye canlı olmalı, oyuncu hemen gelişmemeli, her rol (madenci, tüccar, kâşif, savaşçı) oyunu bitirebilmeli,
// sistemler şablon dolgu değil içine çeken, tekrar etmeyen mini hikâyelerle dolmalı.
//
// Veri: game/data/story/main.json (ana yay) + game/data/story/side.json (bölge yayları); kaynağı tools/storygen/gen.py
// (metinler TR+EN strings.csv'ye oradan yazılır). Her yay adımlardan oluşur; her adımın bir ya da birden çok çözüm yolu
// (Alts) vardır, herhangi biri tamamlanınca adım biter. Böylece savaşmayan oyuncu kaçış/ticaret/keşif yoluyla, savaşçı
// savaşla ilerler. Ana yay çağ kapılarını açar (Research.Era tavanı, EraCap).
// Durum Simulation.MainStory'de (kayıtta "MainStory"); kural durumu static alanda tutulmaz (paralel testler).
// =====================================================================================================================

/// <summary>Diyalog satırı: konuşan (usta, vela, noor, kuzgun, dort_can, whisper, narrator), ifade ve metin anahtarı.</summary>
public sealed record StoryLine(string Who, string Expr, string Key);

/// <summary>Bir adımın çözüm yolu. Type: site, dock, reach, leave, kill, career, sold, lore, lore_read, rep, fleet,
/// credits, cargo, deliver, pay, awake, stage, ending. Role: arayüzde gösterilen yol etiketi (combat, trade, explore,
/// industry, diplomacy, escape, any).</summary>
public sealed record StoryAlt(string Type, string Role = "any", string System = "", float Time = 0, int Count = 0,
    string Faction = "", string Good = "", float Amount = 0, string Key = "", string Station = "", string Gear = "");

/// <summary>Seçim seçeneği: sonuçları (kredi, itibar, bayrak, araştırma puanı, ek satırlar).</summary>
public sealed record StoryOption(string Id, float Credits = 0, Dictionary<string, float>? Rep = null, string Flag = "",
    float Research = 0, float Morale = 0, string Requires = "", List<StoryLine>? Then = null, string Goto = "", string Part = "",
    int Bond = 0, int Hope = 0);

/// <summary>Adım başında doğacak düşmanlar: pirates ya da ash; System'e girince (ya da oradaysa hemen) doğar.</summary>
public sealed record StorySpawn(string Kind, int Count, string System = "", bool Boss = false, float Power = 1f);

/// <summary>Adım ödülü.</summary>
public sealed record StoryReward(float Credits = 0, bool Fragment = false, int Era = 0, Dictionary<string, float>? Rep = null,
    string Flag = "", float Research = 0, string Part = "", string Title = "", string Ship = "", string Codex = "");

public sealed record StoryStep(string Id, int Act = 0, List<StoryLine>? Say = null, List<StoryLine>? Done = null,
    List<StoryAlt>? Alts = null, List<StoryOption>? Choice = null, StorySpawn? Spawn = null, StoryReward? Reward = null,
    string Site = "", bool NearStation = false, string Next = "", string IfFlag = "", string End = "")
{
    [JsonIgnore] public bool IsChoice => Choice is { Count: > 0 };
}

/// <summary>Bölge yayının yeri: sahip taraf, tehlike aralığı, istasyon gereği.
/// Feature: "|" ile VEYA listesi (nebula, hazard, ruin, wrecks, planets4, belt, comet, binary, blackhole, pulsar, star:blue ...).
/// AfterMain: yalnız ana hikâye bitince duyulur (serbest oyun için yol hikâyeleri, kullanıcı 14.12 04:27Z).</summary>
public sealed record StoryWhere(string Owner = "", int MinDanger = 0, int MaxDanger = 9, bool Station = false, string Near = "", int MinEra = 1, string House = "",
    string Feature = "", bool AfterMain = false);

/// <summary>Mood: bölgenin havası (arayüz renk tonu ve kart kenarı: alien, eerie, grief, warm, cold). Atmos: o sisteme her girişte
/// sırayla gösterilen kısa ortam satırları (kullanıcı 13.12 20:24Z: uzaylı bölgelerin atmosferi hissedilsin).
/// Family/Verb: yol hikâyelerinde tekrar önleme (aynı aileden aynı anda tek açık yay, aile çapaları arası en az 4 atlama;
/// arka arkaya aynı ana fiil söylentide geri sıraya düşer).</summary>
public sealed record StoryArc(string Id, string Kind, List<StoryStep> Steps, StoryWhere? Where = null, string Mood = "", List<string>? Atmos = null,
    string Family = "", string Verb = "");

public sealed record StoryBookFile(List<StoryArc> Arcs);

/// <summary>Yayın kayıttaki durumu.</summary>
public sealed class ArcState
{
    public string Id { get; set; } = "";
    public int Step { get; set; }
    public int AtmoIndex { get; set; }
    public bool Known { get; set; }
    public bool Done { get; set; }
    /// <summary>Bölge yayının çapa sistemi (-1 = yerleşmedi).</summary>
    public int Anchor { get; set; } = -1;
    /// <summary>Adım başlarken bulunulan sistem (leave yolu için).</summary>
    public int StepSystem { get; set; } = -1;
    /// <summary>Yol başına ilerleme (site saniyesi, kill sayacı...).</summary>
    public List<float> Progress { get; set; } = new();
    /// <summary>Yol başına taban (sayaç başlangıcı).</summary>
    public List<float> Base { get; set; } = new();
    public bool Spawned { get; set; }
    /// <summary>Seçilen seçenek (seçim adımlarında, yayın sonunda).</summary>
    public string Chosen { get; set; } = "";
}

/// <summary>Ana hikâyenin kayıttaki durumu (Simulation.MainStory).</summary>
public sealed class MainStoryState
{
    public EchoState Echo { get; set; } = new();
    public bool On { get; set; }
    /// <summary>Ana yayın açtığı çağ tavanı (1-5).</summary>
    public int Era { get; set; } = 1;
    /// <summary>Eski kayıtlar için: hikâye başladığında ulaşılmış çağ (geri düşmesin).</summary>
    public int EraFloor { get; set; } = 1;
    public Dictionary<string, int> Refs { get; set; } = new();
    public List<ArcState> Arcs { get; set; } = new();
    public List<string> Flags { get; set; } = new();
    /// <summary>Hikâye sayaçları (yoldaş: "bond" bağ 0-4, "hope" umut 0-3; kullanıcı 14.12 04:31Z).</summary>
    public Dictionary<string, int> Counters { get; set; } = new();
    /// <summary>Arayüzün göstereceği diyalog kuyruğu (arayüz okur ve boşaltır).</summary>
    public List<StoryLine> Lines { get; set; } = new();
    /// <summary>Son tamamlanan adım (bildirim için; arayüz sıfırlar). "arc|step".</summary>
    public string? LastDone { get; set; }
    /// <summary>Son biten yol hikâyesinin ana fiili (söylenti sırası için).</summary>
    public string LastVerb { get; set; } = "";
    public int Fragments { get; set; }
    /// <summary>Ödül anında tasarımı bulunamayan benzersiz gemiler (sonra verilir).</summary>
    public List<string> Owed { get; set; } = new();
    /// <summary>Hane vakayinamesi: hane kimliği → açılan bölüm (KeeperHouses).</summary>
    public Dictionary<string, int> Chronicle { get; set; } = new();
    /// <summary>Son açılan vakayiname bölümü (bildirim; arayüz sıfırlar) "hane|n".</summary>
    public string? LastChronicle { get; set; }

    public MainStoryState Clone() => System.Text.Json.JsonSerializer.Deserialize<MainStoryState>(System.Text.Json.JsonSerializer.Serialize(this))!;
}

/// <summary>Yay tanımları (veri; değişmez). Oyun GameData'dan, testler TestData'dan yükler.</summary>
public static class StoryBook
{
    private static readonly object Gate = new();
    private static List<StoryArc> _arcs = new();

    public static IReadOnlyList<StoryArc> Arcs => _arcs;
    public static StoryArc? Main => _arcs.FirstOrDefault(a => a.Kind == "main");
    public static StoryArc? Get(string id) => _arcs.FirstOrDefault(a => a.Id == id);

    /// <summary>JSON dosyalarını yükler (aynı kimlikli yay yeniden yüklenirse değiştirilir).</summary>
    public static void Load(params string[] jsons)
    {
        var list = new List<StoryArc>();
        foreach (var j in jsons) list.AddRange(GameCatalog.Parse<StoryBookFile>(j, "story").Arcs);
        lock (Gate)
        {
            var merged = _arcs.Where(a => list.All(n => n.Id != a.Id)).ToList();
            merged.AddRange(list);
            _arcs = merged;
        }
    }
}

public static class MainStory
{
    public const float SiteRange = 40f, SiteSpeed = 6f;
    public const string MainId = "main";
    public static readonly string[] Speakers = { "usta", "vela", "noor", "kuzgun", "dort_can", "whisper", "narrator" };

    // ------------------------------------------------------------------ başlatma

    /// <summary>Yeni kariyer (ya da hikâyesiz eski kayıt) için ana hikâyeyi başlatır.</summary>
    public static void Start(Simulation sim, bool oldSave = false)
    {
        var st = sim.MainStory;
        if (st.On || StoryBook.Main is null) return;
        st.On = true;
        st.EraFloor = oldSave ? Research.RawEra(sim) : 1;
        st.Era = 1;
        st.Refs["start"] = sim.CurrentSystem.Id;
        foreach (var arc in StoryBook.Arcs)
            if (st.Arcs.All(a => a.Id != arc.Id)) st.Arcs.Add(new ArcState { Id = arc.Id });
        PlaceSide(sim);
        var main = State(sim, MainId)!;
        if (oldSave && Lore.IsAwake(sim)) { SkipToAwake(sim, main); return; }
        main.Known = true;
        BeginStep(sim, main);
    }

    /// <summary>Hikâye açıldıktan sonra eklenen yaylar (yeni sürüm) eski kayda da yerleşir.</summary>
    public static void Ensure(Simulation sim)
    {
        var st = sim.MainStory;
        if (!st.On) return;
        bool added = false;
        foreach (var arc in StoryBook.Arcs)
            if (st.Arcs.All(a => a.Id != arc.Id)) { st.Arcs.Add(new ArcState { Id = arc.Id }); added = true; }
        if (added) PlaceSide(sim);
    }

    private static void SkipToAwake(Simulation sim, ArcState main)
    {
        var arc = StoryBook.Main!;
        int i = arc.Steps.FindIndex(s => s.Alts?.Any(a => a.Type == "awake") == true);
        main.Known = true;
        main.Step = Math.Max(0, i + 1);
        sim.MainStory.Era = 5;
        if (main.Step >= arc.Steps.Count) main.Done = true; else BeginStep(sim, main);
    }

    public static ArcState? State(Simulation sim, string id) => sim.MainStory.Arcs.FirstOrDefault(a => a.Id == id);

    public static StoryStep? CurrentStep(Simulation sim, ArcState s) =>
        s.Done || StoryBook.Get(s.Id) is not { } arc || s.Step >= arc.Steps.Count ? null : arc.Steps[s.Step];

    public static bool HasFlag(Simulation sim, string flag) => sim.MainStory.Flags.Contains(flag);

    /// <summary>Bayrak uygula: "a,b" birden çok; "-a" bayrağı kaldırır (yoldaş gemiden iner gibi).</summary>
    public static void ApplyFlags(Simulation sim, string flags)
    {
        if (string.IsNullOrEmpty(flags)) return;
        var st = sim.MainStory;
        foreach (var f in flags.Split(','))
        {
            if (f.StartsWith('-')) st.Flags.Remove(f[1..]);
            else if (f.Length > 0 && !st.Flags.Contains(f)) st.Flags.Add(f);
        }
    }

    public static int Count(Simulation sim, string key) => sim.MainStory.Counters.GetValueOrDefault(key);

    /// <summary>"a|b" = biri, "!a" = yok.</summary>
    public static bool FlagMatch(Simulation sim, string expr) =>
        expr.Split('|').Any(f => f.StartsWith('!') ? !HasFlag(sim, f[1..]) : HasFlag(sim, f));

    /// <summary>Çağ tavanı (Research.Era bunu aşmaz). Hikâye kapalıysa sınır yok.</summary>
    public static int EraCap(Simulation sim)
    {
        var st = sim.MainStory;
        if (!st.On || sim.Mech.ResearchAll) return Research.MaxEra;
        return Math.Max(st.Era, st.EraFloor);
    }

    // ------------------------------------------------------------------ sistem referansları

    /// <summary>"start", "pirate_near", "origin", "den", "orun", "border", "silent", "anchor", "anchor_near", "here" → sistem kimliği.</summary>
    public static int Resolve(Simulation sim, ArcState arc, string reference)
    {
        if (string.IsNullOrEmpty(reference)) return -1;
        var st = sim.MainStory;
        switch (reference)
        {
            case "here": return sim.CurrentSystem.Id;
            case "anchor": return arc.Anchor;
            case "orun": return Species.RareSystem(sim)?.Id ?? -1;
            case "silent": return Lore.SilentSystem(sim.Galaxy)?.Id ?? -1;
        }
        string key = reference is "anchor_near" or "anchor_far" or "house_site" ? reference + ":" + arc.Id : reference;
        if (st.Refs.TryGetValue(key, out int id)) return id;
        id = Pick(sim, arc, reference);
        st.Refs[key] = id;
        return id;
    }

    private static int Start0(Simulation sim) => sim.MainStory.Refs.TryGetValue("start", out var s) ? s : sim.Galaxy.StartSystem;

    private static int Hops(Simulation sim, int a, int b) => a == b ? 0 : sim.Galaxy.Path(a, b)?.Count ?? 99;

    private static int Pick(Simulation sim, ArcState arc, string reference)
    {
        var g = sim.Galaxy;
        int start = Start0(sim);
        var used = sim.MainStory.Refs.Values.ToHashSet();
        var all = g.Systems.Where(s => s.Id != start && !Elders.Closed(g, s)).ToList(); // hikâye kapalı (Kül) sisteme göndermez
        if (all.Count == 0) return start;
        var rng = new Random(unchecked(g.Seed * 389 + StableHash(reference) % 10007));
        int Best(IEnumerable<StarSystem> pool, Func<StarSystem, float> score)
        {
            var list = pool.Where(s => !used.Contains(s.Id)).ToList();
            if (list.Count == 0) list = pool.ToList();
            if (list.Count == 0) list = all;
            return list.OrderByDescending(score).ThenBy(s => s.Id).First().Id;
        }
        switch (reference)
        {
            case "pirate_near":
                return Best(all.Where(s => Hops(sim, start, s.Id) is >= 1 and <= 3), s => s.Danger * 10 - Hops(sim, start, s.Id));
            case "origin":
                return Best(all.Where(s => Hops(sim, start, s.Id) is >= 2 and <= 4 && s.Mega is null), s => (float)rng.NextDouble());
            case "den":
                return Best(all.Where(s => Hops(sim, start, s.Id) is >= 2 and <= 5), s => s.Danger * 10 + Hops(sim, start, s.Id));
            case "border":
            {
                var pool = all.Where(s => Reputation.RepublicOf(sim, s) is { } r
                    && g.Neighbors(s.Id).Any(n => Reputation.RepublicOf(sim, g[n]) is { } r2 && r2 != r)).ToList();
                return Best(pool.Count > 0 ? pool : all, s => -Hops(sim, sim.CurrentSystem.Id, s.Id) + (s.Stations.Count > 0 ? 5 : 0));
            }
            case "vault": // Bekçi kasası: başlangıçtan uzak, sakin, megayapısız
                return Best(all.Where(s => Hops(sim, start, s.Id) is >= 5 and <= 9 && s.Mega is null), s => Hops(sim, start, s.Id) - s.Danger * 2 + (float)rng.NextDouble());
            case "ash_nest": // Kül yuvası: uzak ve tehlikeli
                return Best(all.Where(s => Hops(sim, start, s.Id) >= 4), s => s.Danger * 10 + Hops(sim, start, s.Id) + (float)rng.NextDouble());
            case var o when o.StartsWith("port:"): // bir sahibin istasyonlu en yakın sistemi
            {
                string owner = o[5..];
                var pool = all.Where(s => s.Owner == owner && s.Stations.Count > 0).ToList();
                if (g[start].Owner == owner && g[start].Stations.Count > 0) return start;
                return Best(pool.Count > 0 ? pool : all.Where(s => s.Stations.Count > 0), s => -Hops(sim, start, s.Id));
            }
            case "anchor_far": // çapadan 3-6 atlama, aynı Hane bölgesinde değilse de olur
            {
                int a = arc.Anchor < 0 ? start : arc.Anchor;
                return Best(all.Where(s => s.Id != a && Hops(sim, a, s.Id) is >= 3 and <= 6), s => (float)rng.NextDouble());
            }
            case "house_site": // çapanın Hane bölgesinde ikinci bir yer
            {
                int a = arc.Anchor < 0 ? start : arc.Anchor;
                int h = KeeperHouses.Of(g, g[a]);
                return Best(all.Where(s => s.Id != a && KeeperHouses.Of(g, s) == h), s => (float)rng.NextDouble());
            }
            case "anchor_near":
            {
                int a = arc.Anchor < 0 ? start : arc.Anchor;
                return Best(all.Where(s => s.Id != a && Hops(sim, a, s.Id) is >= 1 and <= 3), s => (float)rng.NextDouble());
            }
            default:
                return start;
        }
    }

    /// <summary>Bölge yaylarını tohumdan yerleştirir (başlangıç ve ana hikâye sistemleri dışında, her yay ayrı sistem).</summary>
    public static void PlaceSide(Simulation sim)
    {
        var g = sim.Galaxy;
        var st = sim.MainStory;
        int start = Start0(sim);
        var taken = st.Arcs.Where(a => a.Anchor >= 0).Select(a => a.Anchor).ToHashSet();
        taken.Add(start);
        // oyun sonrası zinciri en sona yerleşir (öbür yayların yerini değiştirmesin), yer kalmazsa dolu sistemi paylaşır
        foreach (var arc in StoryBook.Arcs.Where(a => a.Kind != "main").OrderBy(a => a.Kind == "epilogue" ? 1 : 0))
        {
            var s = st.Arcs.First(a => a.Id == arc.Id);
            if (s.Anchor >= 0) continue;
            var w = arc.Where ?? new StoryWhere();
            var rng = new Random(unchecked(g.Seed * 613 + StableHash(arc.Id)));
            var nearFamily = new HashSet<int>();
            if (arc.Family.Length > 0)
                foreach (var o in st.Arcs.Where(a => a.Anchor >= 0 && StoryBook.Get(a.Id)?.Family == arc.Family))
                    foreach (var n in Within(g, o.Anchor, 3)) nearFamily.Add(n);
            bool Fits(StarSystem sys, bool strict) =>
                !taken.Contains(sys.Id) && !Elders.Closed(g, sys)
                && (!w.Station || !strict || sys.Stations.Count > 0)
                && (!strict || string.IsNullOrEmpty(w.Owner) || sys.Owner == w.Owner)
                && (!strict || sys.Danger >= w.MinDanger && sys.Danger <= w.MaxDanger)
                && (!strict || w.Near != "orun" || Species.RareSystem(sim) is { } rs && g.Neighbors(rs.Id).Contains(sys.Id))
                && (string.IsNullOrEmpty(w.House) || KeeperHouses.Ids[KeeperHouses.Of(g, sys)] == w.House)
                && (!strict || HasFeature(sim, sys, w.Feature))
                && (!strict || arc.Family.Length == 0 || !nearFamily.Contains(sys.Id));
            var pool = g.Systems.Where(x => Fits(x, true)).ToList();
            // gevşetme sırası: önce sistem özelliği/sahip, aile mesafesi en son bırakılır (tekrar hissi en kötüsü)
            if (pool.Count == 0) pool = g.Systems.Where(x => Fits(x, false) && (arc.Family.Length == 0 || !nearFamily.Contains(x.Id))).ToList();
            if (pool.Count == 0) pool = g.Systems.Where(x => Fits(x, false)).ToList();
            // oyun sonrası zinciri küçük galakside de yerleşmeli (tek uzun hedef): dolu sistemi paylaşır
            if (pool.Count == 0 && arc.Kind == "epilogue") pool = g.Systems.Where(x => x.Id != start).ToList();
            if (pool.Count == 0) continue;
            var pick = pool[rng.Next(pool.Count)];
            s.Anchor = pick.Id;
            taken.Add(pick.Id);
        }
    }

    /// <summary>Sistem özelliği (VEYA listesi). Boş = her sistem.</summary>
    public static bool HasFeature(Simulation sim, StarSystem sys, string feature)
    {
        if (string.IsNullOrEmpty(feature)) return true;
        foreach (var f in feature.Split('|'))
        {
            bool ok = f switch
            {
                "nebula" => sys.Nebula is not null,
                "hazard" => sys.Hazard is not null,
                "ruin" => sys.Ruin is not null || sys.InscribedGate is not null,
                "wrecks" => sys.Wrecks.Count > 0 || sys.Danger >= 3,
                "planets4" => sys.Planets.Count >= 4,
                "asteroids" => sys.Asteroids.Count > 0,
                "station" => sys.Stations.Count > 0,
                "border" => sim.Galaxy.Neighbors(sys.Id).Any(n => sim.Galaxy.Systems[n].Owner != sys.Owner),
                _ when f.StartsWith("star:") => sys.StarType == f[5..],
                _ => Celestials.For(sim, sys).Any(c => c.Kind == f),
            };
            if (ok) return true;
        }
        return false;
    }

    /// <summary>Bir sistemden en çok n atlama uzaktaki sistemler (kendisi dahil).</summary>
    static IEnumerable<int> Within(Galaxy g, int from, int n)
    {
        var seen = new Dictionary<int, int> { [from] = 0 };
        var q = new Queue<int>();
        q.Enqueue(from);
        while (q.Count > 0)
        {
            int c = q.Dequeue();
            if (seen[c] >= n) continue;
            foreach (var x in g.Neighbors(c))
                if (seen.TryAdd(x, seen[c] + 1)) q.Enqueue(x);
        }
        return seen.Keys;
    }

    /// <summary>Yay şu an duyulabilir/başlayabilir mi: çağ, ana hikâye sonrası şartı, aynı aileden açık yay yok.</summary>
    public static bool Ready(Simulation sim, ArcState s)
    {
        if (StoryBook.Get(s.Id) is not { } a) return false;
        var w = a.Where ?? new StoryWhere();
        if (w.MinEra > Research.Era(sim)) return false;
        if (w.AfterMain && State(sim, MainId) is not { Done: true }) return false;
        if (a.Family.Length > 0 && sim.MainStory.Arcs.Any(o => o.Known && !o.Done && o.Id != s.Id && StoryBook.Get(o.Id)?.Family == a.Family)) return false;
        return true;
    }

    public static int StableHash(string s)
    {
        unchecked
        {
            int h = 23;
            foreach (char c in s) h = h * 31 + c;
            return h;
        }
    }

    // ------------------------------------------------------------------ adım yaşam döngüsü

    private static void BeginStep(Simulation sim, ArcState s)
    {
        var step = CurrentStep(sim, s);
        if (step is null) return;
        int n = step.Alts?.Count ?? 0;
        s.Progress = Enumerable.Repeat(0f, n).ToList();
        s.Base = Enumerable.Repeat(0f, n).ToList();
        s.StepSystem = sim.CurrentSystem.Id;
        s.Spawned = false;
        for (int i = 0; i < n; i++) s.Base[i] = Counter(sim, step.Alts![i]);
        if (step.Say is { } say) sim.MainStory.Lines.AddRange(say);
        TrySpawn(sim, s, step);
    }

    /// <summary>Sayaçlı yolların şimdiki değeri (adım başında taban olarak saklanır).</summary>
    private static float Counter(Simulation sim, StoryAlt a) => a.Type switch
    {
        "kill" => a.Faction == "ash" ? Career.Get(sim, "ash_killed") : sim.PiratesKilled,
        "career" => Career.Get(sim, a.Key),
        "sold" => sim.GoodsSold,
        "lore_read" => Career.Get(sim, "ruins") + Career.Get(sim, "inscriptions"),
        "days" => sim.Day,
        _ => 0,
    };

    private static void Complete(Simulation sim, ArcState s, StoryStep step, string jump = "")
    {
        var st = sim.MainStory;
        if (step.Done is { } done) st.Lines.AddRange(done);
        if (step.Reward is { } r) Give(sim, r);
        st.LastDone = s.Id + "|" + step.Id;
        Journal.Add(sim, "story", s.Id + ":" + step.Id);
        var arc = StoryBook.Get(s.Id)!;
        // dal: seçenek Goto > adım Next > sıradaki; End = yay biter
        string to = !string.IsNullOrEmpty(jump) ? jump : step.Next;
        int idx = string.IsNullOrEmpty(to) ? s.Step + 1 : arc.Steps.FindIndex(x => x.Id == to);
        if (to == "end" || !string.IsNullOrEmpty(step.End)) idx = arc.Steps.Count;
        if (idx < 0) idx = s.Step + 1;
        // IfFlag: bayrak yoksa adım atlanır (dallar ortak gövdeye döner)
        while (idx < arc.Steps.Count && !string.IsNullOrEmpty(arc.Steps[idx].IfFlag) && !FlagMatch(sim, arc.Steps[idx].IfFlag))
            idx++; // kardeş dallar sırayla denenir; dalın kendi Next'i yalnız tamamlanınca kullanılır
        s.Step = idx;
        if (s.Step >= arc.Steps.Count)
        {
            s.Done = true;
            if (arc.Verb.Length > 0) sim.MainStory.LastVerb = arc.Verb;
            Career.Add(sim, s.Id == MainId ? "story_main" : "story_side");
            return;
        }
        // perde değişimi: başlık kartı
        if (arc.Steps[s.Step].Act > step.Act && arc.Steps[s.Step].Act > 0
            && !(arc.Steps[s.Step].Say ?? new()).Any(l => l.Key == "MS_ACT_" + arc.Steps[s.Step].Act))
            st.Lines.Add(new StoryLine("narrator", "act", "MS_ACT_" + arc.Steps[s.Step].Act));
        BeginStep(sim, s);
    }

    private static void Give(Simulation sim, StoryReward r)
    {
        var st = sim.MainStory;
        if (r.Credits > 0) sim.Credits += MathF.Round(r.Credits * sim.Difficulty.Income);
        if (r.Rep is { } rep) foreach (var kv in rep) Reputation.Add(sim, kv.Key, kv.Value);
        ApplyFlags(sim, r.Flag);
        if (r.Research > 0) sim.Mech.ResearchExtra += r.Research;
        if (r.Era > st.Era) { st.Era = Math.Min(Research.MaxEra, r.Era); st.Lines.Add(new StoryLine("narrator", "era", "MS_ERA_OPEN_" + st.Era)); }
        if (!string.IsNullOrEmpty(r.Part)) sim.Inventory[r.Part] = sim.Inventory.GetValueOrDefault(r.Part) + 1;
        if (!string.IsNullOrEmpty(r.Title) && !sim.Mech.Titles.Contains(r.Title)) sim.Mech.Titles.Add(r.Title);
        if (!string.IsNullOrEmpty(r.Ship)) { st.Owed.Add(r.Ship); PayOwed(sim); }
        if (!string.IsNullOrEmpty(r.Codex)) foreach (var c in r.Codex.Split(',')) World.Codex.Unlock(sim, c.Trim());
        if (r.Fragment)
        {
            st.Fragments++;
            string key = "story:" + st.Fragments;
            if (!sim.Lore.Contains(key)) sim.Lore.Add(key);
            if (Lore.Found(sim) >= Lore.RevealAt && Lore.SilentSystem(sim.Galaxy) is { } ss) ss.Known = true;
        }
    }

    /// <summary>Benzersiz gemi ödülü: tasarım varsa filoya katılır (filo yeri yoksa da katılır, ödül gemisi sınır dışı).</summary>
    public static void PayOwed(Simulation sim)
    {
        var st = sim.MainStory;
        if (st.Owed.Count == 0 || sim.PlayerShip is not { } p) return;
        for (int i = st.Owed.Count - 1; i >= 0; i--)
        {
            if (!sim.UniqueDesigns.TryGetValue(st.Owed[i], out var d)) continue;
            var ship = Fleet.Add(sim, d, p.Position + new Vector2(-60, 40), p.Style);
            ship.CustomName = "";
            st.Lines.Add(new StoryLine("narrator", "ship", "MS_SHIP_" + st.Owed[i].ToUpperInvariant()));
            Career.Add(sim, "unique_ships");
            st.Owed.RemoveAt(i);
        }
    }

    // ------------------------------------------------------------------ adım

    public static void Step(Simulation sim, float dt)
    {
        var st = sim.MainStory;
        if (!st.On || sim.PlayerShip is not { } p) return;
        EchoLog.Step(sim,dt);
        if (st.Owed.Count > 0) PayOwed(sim);
        foreach (var s in st.Arcs)
        {
            if (s.Done || !s.Known) continue;
            var step = CurrentStep(sim, s);
            if (step is null) { s.Done = true; continue; }
            if (step.IsChoice) continue; // arayüz Choose çağırır
            if (!s.Spawned) TrySpawn(sim, s, step);
            var alts = step.Alts ?? new List<StoryAlt>();
            if (alts.Count == 0) { Complete(sim, s, step); continue; }
            if (s.Progress.Count != alts.Count) { s.Progress = Enumerable.Repeat(0f, alts.Count).ToList(); s.Base = alts.Select(a => Counter(sim, a)).ToList(); }
            for (int i = 0; i < alts.Count; i++)
            {
                if (!Check(sim, s, step, i, p, dt)) continue;
                Complete(sim, s, step);
                break;
            }
        }
    }

    /// <summary>Yayın Hane bölgesi: çapa sisteminin Hanesi (çapa yoksa bulunulan sistem).</summary>
    public static int HouseOf(Simulation sim, ArcState s) =>
        KeeperHouses.Of(sim.Galaxy, s.Anchor >= 0 ? sim.Galaxy[s.Anchor] : sim.CurrentSystem);

    /// <summary>Ana hikâye açıksa Sessiz Kapı kararı yalnız son adıma (m4_choice) gelince verilebilir; Son Bekçi önce aşılır.</summary>
    public static bool FinalReady(Simulation sim)
    {
        if (!sim.MainStory.On || State(sim, MainId) is not { } s || StoryBook.Main is not { } arc) return true;
        if (s.Done) return true;
        int choice = arc.Steps.FindIndex(x => x.Id == "m4_choice");
        return choice < 0 || s.Step >= choice;
    }

    /// <summary>Yol i tamamlandı mı (gerekirse ilerlemeyi işler, deliver malı harcar).</summary>
    private static bool Check(Simulation sim, ArcState s, StoryStep step, int i, Ship p, float dt)
    {
        var a = step.Alts![i];
        if (!string.IsNullOrEmpty(a.Gear) && !HasGear(sim, a.Gear)) { if (i < s.Progress.Count && a.Type == "site") s.Progress[i] = 0; return false; }
        int sys = Resolve(sim, s, a.System);
        bool inSys = sys < 0 || sys == sim.CurrentSystem.Id;
        switch (a.Type)
        {
            case "site":
            {
                if (!inSys || SitePosition(sim, s, step) is not { } pos) { s.Progress[i] = 0; return false; }
                if (Vector2.Distance(p.Position, pos) < SiteRange + p.Design.Radius && p.Velocity.Length() < SiteSpeed)
                {
                    s.Progress[i] += dt * TechWeb.ReadFactor(sim);
                    return s.Progress[i] >= MathF.Max(0.1f, a.Time);
                }
                s.Progress[i] = 0;
                return false;
            }
            case "still": // uzaylı usulü: sistemde kıpırdamadan ve ateş etmeden bekle (Orun dinler, Yavaşlar düşünür)
            {
                if (!inSys || p.Velocity.Length() >= SiteSpeed || p.Control.Fire) { s.Progress[i] = 0; return false; }
                s.Progress[i] += dt;
                return s.Progress[i] >= MathF.Max(0.1f, a.Time);
            }
            case "dock":
            {
                if (sim.DockedStation(p) is not { } d || !inSys) return false;
                return a.Station switch
                {
                    "alien" => d.Def.Kind == "alien",
                    _ => true,
                };
            }
            case "reach": return sys >= 0 && sim.CurrentSystem.Id == sys;
            case "leave": return sim.CurrentSystem.Id != s.StepSystem;
            case "kill":
            {
                float now = Counter(sim, a);
                if (inSys) s.Progress[i] += now - s.Base[i];
                s.Base[i] = now;
                return s.Progress[i] >= a.Count;
            }
            case "career" or "sold" or "lore_read" or "days":
                return Counter(sim, a) - s.Base[i] >= (a.Count > 0 ? a.Count : a.Amount);
            case "lore": return Lore.Found(sim) >= a.Count;
            case "chronicle": return KeeperHouses.Total(sim) >= a.Count;
            case "house": return KeeperHouses.Read(sim, HouseOf(sim, s)) >= a.Count;
            case "tech": return TechCount(sim, (int)a.Amount) >= a.Count;
            case "day": return sim.Day >= a.Count;
            case "flag": return FlagMatch(sim, a.Key);
            case "rep":
            {
                var reps = string.IsNullOrEmpty(a.Faction) || a.Faction is "any" or "both"
                    ? Reputation.Republics(sim).Select(r => Reputation.Get(sim, r)).ToList()
                    : new List<float> { Reputation.Get(sim, a.Faction) };
                if (reps.Count == 0) return false;
                return a.Faction == "both" ? reps.Take(2).All(v => v >= a.Amount) : reps.Any(v => v >= a.Amount);
            }
            case "fleet": return Fleet.Count(sim) >= a.Count;
            case "credits": return sim.Credits >= a.Amount;
            case "cargo": return p.CargoOf(a.Good) >= a.Amount;
            case "deliver":
            {
                if (!inSys || p.CargoOf(a.Good) < a.Amount) return false;
                if (a.Station != "none" && sim.DockedStation(p) is not { } dd) return false;
                if (a.Station == "alien" && sim.DockedStation(p)?.Def.Kind != "alien") return false;
                p.AddCargo(a.Good, -a.Amount);
                return true;
            }
            case "pay": return false; // arayüz Pay çağırır
            case "awake": return Lore.IsAwake(sim);
            case "stage": return sim.StoryStage >= a.Count;
            case "ending": return sim.Ending is not null;
        }
        return false;
    }

    /// <summary>Oyuncu gemisinde (ya da filoda) bu etiketli sağlam parça var mı (rol eşyası kilidi).</summary>
    public static bool HasGear(Simulation sim, string tag)
    {
        if (sim.PlayerShip is { } p && TechWeb.CountTag(p, tag) > 0) return true;
        return Fleet.Members(sim).Any(s => TechWeb.CountTag(s, tag) > 0);
    }

    /// <summary>Kademesi en az <paramref name="era"/> olan öğrenilmiş teknoloji + doktrin sayısı.</summary>
    public static int TechCount(Simulation sim, int era) =>
        sim.Mech.Techs.Count(t => Research.Techs.FirstOrDefault(x => x.Id == t)?.Era >= era)
        + sim.TechWeb.Count(t => TechWeb.Node(t)?.Era >= era);

    /// <summary>"pay" yolu: oyuncu arayüzden öder (yerinde ve kredisi yetiyorsa).</summary>
    public static bool CanPay(Simulation sim, string arcId, int alt, out float price)
    {
        price = 0;
        if (State(sim, arcId) is not { } s || CurrentStep(sim, s) is not { } step || step.Alts is not { } alts || alt < 0 || alt >= alts.Count) return false;
        var a = alts[alt];
        if (a.Type != "pay") return false;
        price = MathF.Round(a.Amount * sim.Difficulty.Income);
        int sys = Resolve(sim, s, a.System);
        if (sys >= 0 && sys != sim.CurrentSystem.Id) return false;
        if (a.Station == "dock" && (sim.PlayerShip is not { } p || sim.DockedStation(p) is null)) return false;
        return sim.Credits >= price;
    }

    public static bool Pay(Simulation sim, string arcId, int alt)
    {
        if (!CanPay(sim, arcId, alt, out float price)) return false;
        var s = State(sim, arcId)!;
        sim.Credits -= price;
        Complete(sim, s, CurrentStep(sim, s)!);
        return true;
    }

    // ------------------------------------------------------------------ seçim

    /// <summary>Şu an açık seçim (ana yay önce).</summary>
    public static (ArcState Arc, StoryStep Step)? PendingChoice(Simulation sim)
    {
        if (!sim.MainStory.On) return null;
        foreach (var s in sim.MainStory.Arcs.OrderBy(a => a.Id == MainId ? 0 : 1))
            if (!s.Done && s.Known && CurrentStep(sim, s) is { IsChoice: true } step && ChoiceReady(sim, s, step)) return (s, step);
        return null;
    }

    /// <summary>Seçim adımı bir sistemde/istasyonda yapılacaksa orada mı (Site = sistem kaydı, NearStation = yanaşmış).</summary>
    private static bool ChoiceReady(Simulation sim, ArcState s, StoryStep step)
    {
        if (!string.IsNullOrEmpty(step.Site) && Resolve(sim, s, step.Site) is var sys and >= 0 && sys != sim.CurrentSystem.Id) return false;
        if (step.NearStation && (sim.PlayerShip is not { } p || sim.DockedStation(p) is null)) return false;
        return true;
    }

    public static bool CanChoose(Simulation sim, StoryOption o) => o.Requires.Split('&').All(r => Meets(sim, r));

    static bool Meets(Simulation sim, string req) => req switch
    {
        "" => true,
        var r when r.StartsWith("bond:") => Count(sim, "bond") >= int.Parse(r[5..]),
        var r when r.StartsWith("hope:") => Count(sim, "hope") >= int.Parse(r[5..]),
        var r when r.StartsWith("flag:") => HasFlag(sim, r[5..]),
        var r when r.StartsWith("credits:") => sim.Credits >= float.Parse(r[8..], System.Globalization.CultureInfo.InvariantCulture),
        var r when r.StartsWith("rep_both:") => Reputation.Republics(sim).Take(2).All(f => Reputation.Get(sim, f) >= float.Parse(r[9..], System.Globalization.CultureInfo.InvariantCulture)),
        _ => true,
    };

    public static bool Choose(Simulation sim, string arcId, string optionId)
    {
        if (State(sim, arcId) is not { } s || CurrentStep(sim, s) is not { IsChoice: true } step || !ChoiceReady(sim, s, step)) return false;
        var o = step.Choice!.FirstOrDefault(x => x.Id == optionId);
        if (o is null || !CanChoose(sim, o)) return false;
        var st = sim.MainStory;
        if (o.Credits < 0) sim.Credits += o.Credits; // bedel
        else if (o.Credits > 0) sim.Credits += MathF.Round(o.Credits * sim.Difficulty.Income);
        if (o.Rep is { } rep) foreach (var kv in rep) Reputation.Add(sim, kv.Key, kv.Value);
        ApplyFlags(sim, o.Flag);
        if (o.Bond != 0) st.Counters["bond"] = Math.Clamp(Count(sim, "bond") + o.Bond, 0, 4);
        if (o.Hope != 0) st.Counters["hope"] = Math.Clamp(Count(sim, "hope") + o.Hope, 0, 3);
        if (o.Research > 0) sim.Mech.ResearchExtra += o.Research;
        if (o.Morale != 0) sim.Morale = Math.Clamp(sim.Morale + o.Morale, 0, 100);
        if (o.Then is { } then) st.Lines.AddRange(then);
        if (!string.IsNullOrEmpty(o.Part)) sim.Inventory[o.Part] = sim.Inventory.GetValueOrDefault(o.Part) + 1;
        s.Chosen = o.Id;
        Career.Add(sim, "decisions");
        Complete(sim, s, step, o.Goto);
        return true;
    }

    // ------------------------------------------------------------------ sistem girişi, doğma

    /// <summary>Sisteme girişte: bölge yayları bilinir, bekleyen düşmanlar doğar.</summary>
    public static void OnEnter(Simulation sim)
    {
        var st = sim.MainStory;
        if (!st.On) return;
        Ensure(sim);
        foreach (var s in st.Arcs)
        {
            if (s.Done) continue;
            if (!s.Known && s.Anchor == sim.CurrentSystem.Id && StoryBook.Get(s.Id) is { } sa && sa.Kind != "main" && Ready(sim, s))
            {
                s.Known = true;
                BeginStep(sim, s);
                continue;
            }
            if (s.Known && CurrentStep(sim, s) is { } step && !s.Spawned) TrySpawn(sim, s, step);
        }
        // ortam satırı: bilinen ve bitmemiş yayın çapa sistemine girince (her girişte sıradaki satır)
        foreach (var s in st.Arcs.Where(a => a.Known && !a.Done && a.Anchor == sim.CurrentSystem.Id))
            if (StoryBook.Get(s.Id) is { Atmos: { Count: > 0 } at })
            {
                st.Lines.Add(new StoryLine("narrator", "atmo", at[s.AtmoIndex % at.Count]));
                s.AtmoIndex++;
            }
    }

    /// <summary>Bulunulan sistemin havası (arayüz tonu): bitmemiş bilinen yayın çapasıysa onun Mood'u.</summary>
    public static string MoodHere(Simulation sim)
    {
        if (!sim.MainStory.On) return "";
        foreach (var s in sim.MainStory.Arcs)
            if (s.Known && !s.Done && s.Anchor == sim.CurrentSystem.Id && StoryBook.Get(s.Id) is { Mood: { Length: > 0 } m }) return m;
        return "";
    }

    private static void TrySpawn(Simulation sim, ArcState s, StoryStep step)
    {
        if (step.Spawn is not { } sp || s.Spawned || sim.PlayerShip is not { } p) return;
        int sys = Resolve(sim, s, sp.System);
        if (sys >= 0 && sys != sim.CurrentSystem.Id) return;
        s.Spawned = true;
        var rng = new Random(unchecked(sim.Galaxy.Seed * 7 + StableHash(step.Id) + sim.CurrentSystem.Id));
        var center = SitePosition(sim, s, step) ?? p.Position;
        for (int i = 0; i < sp.Count; i++)
        {
            float a = (float)(rng.NextDouble() * MathF.Tau);
            var pos = center + new Vector2(MathF.Cos(a), MathF.Sin(a)) * (110f + 30f * i);
            if (Vector2.Distance(pos, p.Position) < 80f) pos = p.Position + Vector2.Normalize(pos - p.Position + new Vector2(0.01f, 0)) * 120f;
            Ship ship;
            if (sp.Kind == "ash")
            {
                var d = sim.AshDesign ?? sim.PickPirate(rng);
                ship = sim.Spawn(d, pos, a + MathF.PI, Story.AshFaction, AiKind.Pirate);
                ship.Style = "kul";
            }
            else ship = sim.Spawn(sim.PickPirate(rng), pos, a + MathF.PI, 1, AiKind.Pirate);
            if (sp.Boss && i == 0)
            {
                ship.Elite = true;
                ship.Threat *= Round13.EliteDamage;
                ship.Toughness *= Round13.EliteTough;
            }
            if (sp.Power > 1f) { ship.Threat *= sp.Power; ship.Toughness *= sp.Power * (sp.Boss && i == 0 ? 2f : 1f); }
        }
    }

    /// <summary>Adımın sistem içi yeri: site yolunun sistemi buradaysa tohumlu nokta (NearStation: ilk istasyonun yanı).</summary>
    public static Vector2? SitePosition(Simulation sim, ArcState s, StoryStep step)
    {
        var site = step.Alts?.FirstOrDefault(a => a.Type == "site");
        string sysRef = site?.System ?? step.Spawn?.System ?? "";
        int sys = Resolve(sim, s, sysRef);
        if (site is null && step.Spawn is null) return null;
        if (sys >= 0 && sys != sim.CurrentSystem.Id) return null;
        var rng = new Random(unchecked(sim.Galaxy.Seed * 131 + StableHash(step.Id)));
        float ang = (float)(rng.NextDouble() * MathF.Tau);
        if (step.NearStation && sim.Stations.Count > 0)
        {
            var stn = sim.Stations[0];
            return stn.Position + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * (stn.Def.Radius * 2.5f + 70f);
        }
        if (site is null) return null;
        float r = 170f + (float)rng.NextDouble() * 140f;
        return sim.CurrentSystem.StarPosition + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * r;
    }

    // ------------------------------------------------------------------ hedef ve görev satırları

    /// <summary>Ana yayın şu anki hedef sistemi (rota için), yoksa -1.</summary>
    public static int TargetSystem(Simulation sim, ArcState? s = null)
    {
        s ??= State(sim, MainId);
        if (s is null || CurrentStep(sim, s) is not { } step) return -1;
        if (step.IsChoice) return string.IsNullOrEmpty(step.Site) ? -1 : Resolve(sim, s, step.Site);
        foreach (var a in step.Alts ?? new List<StoryAlt>())
        {
            int sys = a.Type == "stage" ? Story.TargetSystem(sim)?.Id ?? -1
                : a.Type == "awake" ? Resolve(sim, s, "silent")
                : a.Type is "lore" or "lore_read" ? NearestLore(sim)
                : Resolve(sim, s, a.System);
            if (sys >= 0) return sys;
        }
        return -1;
    }

    /// <summary>Bu sistemdeki işaret: site noktası, istasyon ya da final hedefi.</summary>
    public static Vector2? Target(Simulation sim)
    {
        if (State(sim, MainId) is not { } s || CurrentStep(sim, s) is not { } step || sim.PlayerShip is not { } p) return null;
        if (step.Alts?.Any(a => a.Type == "stage") == true) return Story.Target(sim);
        if (step.Alts?.Any(a => a.Type == "awake") == true && Lore.SilentSystem(sim.Galaxy) == sim.CurrentSystem) return sim.CurrentSystem.MegaPosition;
        if (SitePosition(sim, s, step) is { } pos) return pos;
        if (step.Alts?.Any(a => a.Type is "dock" or "deliver") == true || step.NearStation)
        {
            int sys = TargetSystem(sim, s);
            if (sys < 0 || sys == sim.CurrentSystem.Id)
                return (step.Alts?.Any(a => a.Station == "alien") == true ? sim.Stations.FirstOrDefault(x => x.Def.Kind == "alien") : null)?.Position
                    ?? sim.NearestStation(p.Position)?.Position;
        }
        if (step.Alts?.Any(a => a.Type is "lore" or "lore_read") == true && Lore.Sites(sim, sim.CurrentSystem).FirstOrDefault() is { } ls) return ls.Position;
        return null;
    }

    /// <summary>Okunmamış kadim yeri olan en yakın sistem (bilinen/komşu öncelikli).</summary>
    public static int NearestLore(Simulation sim)
    {
        int here = sim.CurrentSystem.Id;
        if (Lore.Sites(sim, sim.CurrentSystem).Any(x => x.Kind is "inscription" or "ruin")) return here;
        return sim.Galaxy.Systems.Where(s => s.Id != here && Lore.Sites(sim, s).Any(x => x.Kind is "inscription" or "ruin"))
            .Select(s => (s.Id, d: Hops(sim, here, s.Id))).OrderBy(x => x.d).ThenBy(x => x.Id).Select(x => x.Id).DefaultIfEmpty(-1).First();
    }

    /// <summary>Görev izleyicisi satırları: ana yay en üstte, bilinen bölge yayları, yakındaki söylentiler.</summary>
    public static IEnumerable<QuestEntry> Entries(Simulation sim)
    {
        var st = sim.MainStory;
        if (!st.On) yield break;
        int here = sim.CurrentSystem.Id;
        int J(int to) => to < 0 ? -1 : to == here ? 0 : sim.Galaxy.Path(here, to)?.Count ?? -1;
        foreach (var s in st.Arcs.Where(a => a.Known && !a.Done).OrderBy(a => a.Id == MainId ? 0 : 1))
        {
            if (CurrentStep(sim, s) is not { } step) continue;
            int sys = TargetSystem(sim, s);
            var arc = StoryBook.Get(s.Id)!;
            yield return new QuestEntry(s.Id == MainId ? "main" : arc.Kind is "ancient" or "epilogue" ? "ancient" : "side", s.Id + "|" + step.Id, sys, J(sys), s.Step + 1, arc.Steps.Count, 0);
        }
        // söylenti: komşu sistemde bilinmeyen bölge yayı (elle yazılmış ipucu)
        int rumors = 0, max = Math.Clamp(st.Era, 1, 3);
        foreach (var s in st.Arcs.Where(a => !a.Known && !a.Done && a.Anchor >= 0 && Ready(sim, a))
                     .OrderBy(a => st.LastVerb.Length > 0 && StoryBook.Get(a.Id)?.Verb == st.LastVerb ? 1 : 0).ThenBy(a => J(a.Anchor)))
        {
            int d = J(s.Anchor);
            bool ancient = StoryBook.Get(s.Id)?.Kind is "ancient" or "epilogue"; // kadim zincir söylentisi uzaktan da duyulur (uzun hedef)
            bool trail = s.Id == Aftermath.TrailId; // oyun sonrası zinciri her zaman listede (sınır dışı)
            if (trail && d != 0) { yield return new QuestEntry("rumor", s.Id, s.Anchor, d, 0, 0, 0); continue; }
            if ((!ancient && d is < 1 or > 2) || d < 1 || rumors >= max + 1) continue;
            rumors++;
            yield return new QuestEntry("rumor", s.Id, s.Anchor, d, 0, 0, 0);
        }
    }

    /// <summary>Adımın yol özeti (arayüz için): yol türü, rol, ilerleme/gerekli, ödeme yapılabilir mi.</summary>
    public static List<(StoryAlt Alt, float Done, float Need, bool CanPay)> AltStatus(Simulation sim, string arcId)
    {
        var list = new List<(StoryAlt, float, float, bool)>();
        if (State(sim, arcId) is not { } s || CurrentStep(sim, s) is not { } step || step.Alts is not { } alts) return list;
        for (int i = 0; i < alts.Count; i++)
        {
            var a = alts[i];
            float p = i < s.Progress.Count ? s.Progress[i] : 0;
            float b = i < s.Base.Count ? s.Base[i] : 0;
            (float done, float need) = a.Type switch
            {
                "kill" => (p, a.Count),
                "site" or "still" => (p, a.Time),
                "career" or "sold" or "lore_read" or "days" => (Counter(sim, a) - b, a.Count > 0 ? a.Count : a.Amount),
                "lore" => (Lore.Found(sim), a.Count),
                "chronicle" => (KeeperHouses.Total(sim), a.Count),
                "house" => (KeeperHouses.Read(sim, HouseOf(sim, s)), a.Count),
                "fleet" => (Fleet.Count(sim), a.Count),
                "credits" => (sim.Credits, a.Amount),
                "cargo" or "deliver" => (sim.PlayerShip?.CargoOf(a.Good) ?? 0, a.Amount),
                "rep" => (Reputation.Republics(sim).Select(r => Reputation.Get(sim, r)).DefaultIfEmpty(0).Max(), a.Amount),
                "pay" => (0f, MathF.Round(a.Amount * sim.Difficulty.Income)),
                "tech" => (TechCount(sim, (int)a.Amount), a.Count),
                "day" => (sim.Day, a.Count),
                _ => (0f, 0f),
            };
            list.Add((a, done, need, a.Type == "pay" && CanPay(sim, arcId, i, out _)));
        }
        return list;
    }

    /// <summary>Son ekranına eklenecek son söz anahtarları (oyuncunun seçimlerine göre).</summary>
    public static List<string> EpilogueKeys(Simulation sim)
    {
        var keys = new List<string>();
        if (!sim.MainStory.On) return keys;
        foreach (var f in new[] { "told_amber", "told_azure", "kept_secret", "kuzgun_spared", "kuzgun_jailed", "gave_vela", "warned_noor", "united", "plan_hold", "plan_archive", "plan_home", "one_named", "lem_released", "lem_tried" })
            if (HasFlag(sim, f)) keys.Add("MS_EPILOGUE_" + f.ToUpperInvariant());
        int side = sim.MainStory.Arcs.Count(a => a.Done && a.Id != MainId);
        if (side >= 5) keys.Add("MS_EPILOGUE_WANDERER");
        // yoldaş Nehir'in kaderi: sondan bir önceki adımda ona uzandıysan kurtulur; yoksa kapı kararı belirler
        if (HasFlag(sim, "nehir_met"))
        {
            string? n = HasFlag(sim, "nehir_reached") ? (HasFlag(sim, "nehir_love") ? "NEHIR_REACHED_LOVE" : "NEHIR_REACHED")
                : sim.Ending switch
                {
                    "seal" => Count(sim, "hope") >= 2 ? "NEHIR_SILENT" : "NEHIR_SEALED",
                    "orun" => "NEHIR_FORGOT",
                    "open" => "NEHIR_THROUGH",
                    _ => null,
                };
            if (n is not null) keys.Add("MS_EPILOGUE_" + n);
        }
        keys.Add("MS_EPILOGUE_HOLLOW"); // anılan ama görülmeyen tehdit: serbest oyuna kapı
        keys.Add("MS_EPILOGUE_USTA");
        return keys;
    }
}
