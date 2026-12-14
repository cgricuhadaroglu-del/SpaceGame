using System.Globalization;
using System.Numerics;
using System.Reflection;
using System.Text;
using Uzay.Sim;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;

namespace Uzay.Balance;

/// <summary>
/// Ana görev sonrası boşluk ölçümü (14.12, kullanıcı sorusu: "oyuncu ana görevler bitince boş kalıyor mu?").
/// Ölçüm oyuncusu (Measure.Bot) uzun bir oyun oynar; ana görevde bir adımda takılırsa adım ölçüm aracınca tamamlanır
/// (bot her adım türünü oynayamaz; amaç ana hikâyeyi ~30 saatte bitmiş bir oyun durumuna getirmek). Bot ayrıca görev
/// izleyicisinde görünen yan hikâyelerin, söylentilerin ve bilinen benzersiz olayların peşine düşer.
/// Ana hikâye bitince <c>post</c> saat daha oynar ve dakikalık kayıt tutar: açık hedef, hikâyesiz dakika, sisteme girişte
/// bulunan içerik, sistem sayımı (boş sistem), gelir/harcama ve ödüllerin harcanabilirliği.
/// Kod değiştirmez; yalnız ölçer. Kullanım: --postgame [ön_saat_tavanı] [sonra_saat] [seed,seed] [sistem] [takılma_dk]
/// </summary>
public static class Postgame
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
    private static readonly MethodInfo CompleteM = typeof(MainStory).GetMethod("Complete", BindingFlags.NonPublic | BindingFlags.Static)!;
    private static readonly MethodInfo FinishM = typeof(Story).GetMethod("Finish", BindingFlags.NonPublic | BindingFlags.Static)!;

    public sealed class Census
    {
        public int Systems, Visited, Station, StoryOpen, StoryLocked, Unique, Lore, Signal, Camp, Sight, Empty, EmptyVisited, OnlyRecurring, OneTime, Landmark, OneTimeOld, EmptyOld;
        public Dictionary<string, int> OpenByKind = new();
    }

    public sealed class Run
    {
        public int Seed;
        public float MainDoneHour = -1;
        public int Natural, Forced;
        public List<string> ForcedSteps = new();
        public Census? AtMainDone, AtEnd;
        public int PostMinutes, StoryIdle, FullyIdle, ContractOnly;
        public List<(float Hour, int Goals, int Side, int Rumors, int Uniques, int Contracts)> Goals = new();
        public int PostEntries, PostFirstVisits, PostEntriesWithOneTime, PostFirstWithOneTime;
        public List<(int VisitedSoFar, bool HadOneTime)> FirstVisitCurve = new();
        public Dictionary<string, float> LedgerPre = new(), LedgerPost = new();
        public float CreditsAtDone, CreditsEnd, NetPre, NetPost;
        public int TechsAtDone, TechsTotal, TechsEnd, EraAtDone, FleetAtDone, FleetEnd, CapAtDone;
        public float ResearchPtsAtDone, ResearchPtsEnd;
        public int SideDoneAtMain, SideDoneEnd, SideTotal, UniquesDoneAtMain, UniquesDoneEnd, UniquesTotal, ContractsAtMain, ContractsEnd;
        public Dictionary<string, (int Total, int DoneAtMain, int DoneEnd, int AfterMainOnly)> ArcKinds = new();
        public int InventoryAtDone, InventoryEnd, KillsAtDone, KillsEnd;
        public double RealSeconds;
        public float StoryHours;
        public List<string> PostSideDone = new();
        public int SideGiveUps, DangerGiveUps, Grants, DeathsPre, DeathsPost;
    }

    public static int Main(string[] args, string root, string data, GameCatalog cat, Uzay.Sim.Flight.FlightSettings flight, Uzay.Sim.Combat.CombatSettings combat,
        GalaxyDef gdef, EconomyDef eco, Func<string, ShipDesign?> design)
    {
        float preCap = args.Length > 1 ? float.Parse(args[1], Inv) : 40f;
        float post = args.Length > 2 ? float.Parse(args[2], Inv) : 15f;
        var seeds = args.Length > 3 ? args[3].Split(',').Select(x => int.Parse(x, Inv)).ToArray() : new[] { 1, 2, 3 };
        int systems = args.Length > 4 ? int.Parse(args[4], Inv) : 200;
        float stuckMin = args.Length > 5 ? float.Parse(args[5], Inv) : 22f;
        Measure.Verbose = args.Contains("--verbose");
        Design = design;
        var runs = new List<Run>();
        // tohumlar paralel (simülasyonda kural durumu static değil); hikâye verisi bir kez yüklenir
        Measure.NewGame(data, cat, flight, combat, gdef, eco, design, seeds[0], 20, startStory: true);
        var done = new System.Collections.Concurrent.ConcurrentDictionary<int, Run>();
        Parallel.ForEach(seeds, new ParallelOptions { MaxDegreeOfParallelism = Environment.ProcessorCount }, seed =>
        {
            var sim = Measure.NewGame(data, cat, flight, combat, gdef, eco, design, seed, systems, startStory: true);
            done[seed] = PlayLong(sim, seed, preCap, post, stuckMin);
        });
        foreach (int seed in seeds)
        {
            var r = done[seed];
            Console.WriteLine($"seed {seed}: ana hikâye {r.MainDoneHour:0.0} sa (doğal {r.Natural}, zorla {r.Forced}), sonra {r.PostMinutes / 60f:0.0} sa, hikâyesiz dk {r.StoryIdle}, boş sistem {r.AtEnd?.Empty}, {r.RealSeconds:0} sn");
            runs.Add(r);
            Directory.CreateDirectory(Path.Combine(root, "docs"));
            File.WriteAllText(Path.Combine(root, "docs", $"denge-postgame-{seed}.txt"), Dump(r));
        }
        string text = Report(runs, preCap, post, systems, stuckMin);
        File.WriteAllText(Path.Combine(root, "docs", "denge-postgame.md"), "# Uzay: ana görev sonrası ölçümü\n\n" + text);
        string rep = Path.Combine(root, "docs", "denge-raporu.md");
        if (File.Exists(rep)) File.WriteAllText(rep, Measure.Upsert(File.ReadAllText(rep), "## 20. ", text));
        Console.WriteLine(text);
        return 0;
    }

    private static string Dump(Run r) => System.Text.Json.JsonSerializer.Serialize(new
    {
        r.Seed, r.MainDoneHour, r.Natural, r.Forced, r.ForcedSteps, r.StoryIdle, r.FullyIdle, r.ContractOnly, r.PostMinutes,
        Goals = r.Goals.Select(g => new[] { g.Hour, g.Goals, g.Side, g.Rumors, g.Uniques, g.Contracts }), r.PostSideDone, r.SideGiveUps,
        Curve = r.FirstVisitCurve.Select(c => new[] { c.VisitedSoFar, c.HadOneTime ? 1 : 0 }),
    }, new System.Text.Json.JsonSerializerOptions { WriteIndented = false, IncludeFields = true });

    // ------------------------------------------------------------------ oyun

    public static Run PlayLong(Simulation sim, int seed, float preCapHours, float postHours, float stuckMin)
    {
        var r = new Run { Seed = seed, TechsTotal = Research.Techs.Count() };
        var res = new Measure.Result { Seed = seed };
        var bot = new Measure.Bot(sim);
        var side = new SideChaser(sim, r).WithBot(bot);
        bot.Extra = side.Tick;
        var sw = System.Diagnostics.Stopwatch.StartNew();
        const double dt = 1.0 / 60;
        long f = 0;
        int lastStep = -1; double stepSince = 0;
        bool post = false; long postStart = 0;
        long preCapFrames = (long)(preCapHours * 3600 * 60), postFrames = (long)(postHours * 3600 * 60);
        int lastSys = sim.CurrentSystem.Id;
        int grantedEra = 1, deaths = 0;
        var ledger = res.Ledger;
        while (true)
        {
            double t = f * dt;
            var ms = MainStory.State(sim, MainStory.MainId)!;
            if (!post)
            {
                if (ms.Step != lastStep) { if (lastStep >= 0 && !_forcedLast) r.Natural++; _forcedLast = false; lastStep = ms.Step; stepSince = t; }
                if (!ms.Done && t - stepSince > stuckMin * 60) { Force(sim, ms, r); _forcedLast = true; stepSince = t; }
                if (ms.Done || f >= preCapFrames)
                {
                    if (!ms.Done) r.MainDoneHour = -1; else r.MainDoneHour = (float)(t / 3600);
                    r.StoryHours = (float)(t / 3600);
                    post = true; postStart = f;
                    r.LedgerPre = new Dictionary<string, float>(ledger); ledger.Clear();
                    r.CreditsAtDone = sim.Credits; r.TechsAtDone = sim.Mech.Techs.Count; r.EraAtDone = Research.Era(sim);
                    r.FleetAtDone = Fleet.Total(sim); r.CapAtDone = Fleet.Cap(sim); r.ResearchPtsAtDone = Research.Points(sim);
                    r.SideDoneAtMain = sim.MainStory.Arcs.Count(a => a.Done && a.Id != MainStory.MainId);
                    r.UniquesDoneAtMain = sim.Mech.Uniques.Count(u => u.Done); r.ContractsAtMain = sim.ContractsCompleted;
                    r.InventoryAtDone = sim.Inventory.Values.Sum(); r.KillsAtDone = sim.PiratesKilled;
                    foreach (var a in StoryBook.Arcs.Where(a => a.Kind != "main"))
                    {
                        var st = MainStory.State(sim, a.Id);
                        var cur = r.ArcKinds.GetValueOrDefault(a.Kind + (a.Where?.AfterMain == true ? " (ana sonrası)" : ""));
                        r.ArcKinds[a.Kind + (a.Where?.AfterMain == true ? " (ana sonrası)" : "")] = (cur.Total + 1, cur.DoneAtMain + (st?.Done == true ? 1 : 0), 0, 0);
                    }
                    r.AtMainDone = Count(sim);
                    Console.WriteLine($"  seed {seed}: ana hikâye {(ms.Done ? "bitti" : "BİTMEDİ")} {t / 3600:0.0} sa, kredi {sim.Credits:0}, çağ {Research.Era(sim)}, teknoloji {sim.Mech.Techs.Count}/{Research.Techs.Count()}, yan bitti {r.SideDoneAtMain}");
                }
            }
            else
            {
                long pf = f - postStart;
                if (pf % 3600 == 0)
                {
                    r.PostMinutes++;
                    var entries = MainStory.Entries(sim).ToList();
                    int sideOpen = entries.Count(e => e.Kind is "side" or "ancient");
                    int rumors = entries.Count(e => e.Kind == "rumor");
                    int uniq = sim.Mech.Uniques.Count(u => u.Known && !u.Done);
                    int con = sim.Contracts.Count;
                    if (sideOpen + rumors + uniq == 0) r.StoryIdle++;
                    if (sideOpen + rumors + uniq == 0 && con == 0) r.FullyIdle++;
                    if (sideOpen + rumors + uniq == 0 && con > 0) r.ContractOnly++;
                    if (pf % (3600 * 15) == 0) r.Goals.Add(((float)(pf / 216000.0), sideOpen + rumors + uniq + con, sideOpen, rumors, uniq, con));
                }
                if (pf >= postFrames) break;
            }
            // çağa uygun güç (bot gemi yükseltmez; oyuncunun çağına uygun amiral gemisi ve filo kurduğu VARSAYILIR)
            if (f % 3600 == 0 && Design is not null)
            {
                int era = post && ms.Done ? Math.Max(Research.Era(sim), 4) : Research.Era(sim);
                if (era != grantedEra) { grantedEra = era; Grant(sim, era, true); bot.ClearAvoid(); r.Grants++; }
                else Grant(sim, era, false);
                if (sim.ShipsLost != deaths) { if (post) r.DeathsPost += sim.ShipsLost - deaths; else r.DeathsPre += sim.ShipsLost - deaths; deaths = sim.ShipsLost; }
            }
            bot.Tick((float)dt, res, (float)(f / 3600.0));
            float before = sim.Credits;
            sim.Update(dt);
            float delta = sim.Credits - before;
            if (delta != 0) Measure.Add(res, delta > 0 ? "ödül/olay (+)" : "maaş/bakım/ceza (−)", delta);
            sim.LastBattle = null;
            sim.MainStory.Lines.Clear();
            if (sim.MainStory.LastDone is { } ld && post && !ld.StartsWith(MainStory.MainId + "|"))
            {
                string arc = ld.Split('|')[0];
                if (MainStory.State(sim, arc)?.Done == true && !r.PostSideDone.Contains(arc)) r.PostSideDone.Add(arc);
            }
            sim.MainStory.LastDone = null;
            sim.NewEvent = null;
            if (sim.CurrentSystem.Id != lastSys)
            {
                lastSys = sim.CurrentSystem.Id;
                var c = What(sim, sim.CurrentSystem);
                bool first = side.FirstVisit(lastSys);
                if (first) r.FirstVisitCurve.Add((sim.Galaxy.Systems.Count(s => s.Visited), c.OneTime));
                if (Measure.Verbose && post && r.PostEntries < 60) Console.WriteLine($"    giriş {sim.CurrentSystem.Id} hedef {side.Goal} kip {bot.Mode}");
                if (post)
                {
                    r.PostEntries++;
                    if (c.OneTime) r.PostEntriesWithOneTime++;
                    if (first) { r.PostFirstVisits++; if (c.OneTime) r.PostFirstWithOneTime++; }
                }
            }
            f++;
        }
        r.LedgerPost = new Dictionary<string, float>(ledger);
        r.CreditsEnd = sim.Credits; r.TechsEnd = sim.Mech.Techs.Count; r.FleetEnd = Fleet.Total(sim); r.ResearchPtsEnd = Research.Points(sim);
        r.SideDoneEnd = sim.MainStory.Arcs.Count(a => a.Done && a.Id != MainStory.MainId);
        r.SideTotal = StoryBook.Arcs.Count(a => a.Kind != "main");
        r.UniquesDoneEnd = sim.Mech.Uniques.Count(u => u.Done); r.UniquesTotal = sim.Mech.Uniques.Count; r.ContractsEnd = sim.ContractsCompleted;
        r.InventoryEnd = sim.Inventory.Values.Sum(); r.KillsEnd = sim.PiratesKilled;
        foreach (var a in StoryBook.Arcs.Where(a => a.Kind != "main"))
        {
            string k = a.Kind + (a.Where?.AfterMain == true ? " (ana sonrası)" : "");
            var cur = r.ArcKinds[k];
            r.ArcKinds[k] = (cur.Total, cur.DoneAtMain, cur.DoneEnd + (MainStory.State(sim, a.Id)?.Done == true ? 1 : 0), 0);
        }
        r.AtEnd = Count(sim);
        r.RealSeconds = sw.Elapsed.TotalSeconds;
        return r;
    }

    [ThreadStatic] private static bool _forcedLast;

    public static Func<string, ShipDesign?>? Design;

    /// <summary>Çağa göre amiral gemisi ve eşlik sayısı (ölçüm varsayımı; bedeli ödenmez, bakım ve maaş işler).</summary>
    public static (string Flagship, int Escorts) Tier(int era) => era switch
    {
        <= 1 => ("", 0), 2 => ("heavy_frigate", 2), 3 => ("heavy_cruiser", 5), 4 => ("battleship", 8), _ => ("battleship", 12),
    };

    private static void Grant(Simulation sim, int era, bool topUp)
    {
        var (flag, escorts) = Tier(era);
        if (flag.Length == 0 || sim.PlayerShip is not { } p || Design!(flag) is not { } fd) return;
        if (p.Design.Blueprint.Id != flag)
        {
            var np = sim.Spawn(fd, p.Position, p.Angle, 0);
            sim.Remove(p);
            sim.PlayerShipId = np.Id;
            p = np;
        }
        if (!topUp) return;
        var pool = sim.ShipyardDesigns.Where(d => d.Parts.Any(x => x.Def.IsGun) && d.Hull.SizeClass is 1 or 2).ToList();
        for (int i = Fleet.Total(sim); i < escorts && pool.Count > 0; i++)
            Fleet.Add(sim, pool[i % pool.Count], p.Position + new Vector2(-10 - 6 * (i % 4), 8 * (i / 4) - 8), "");
    }

    /// <summary>Takılan ana adımı tamamla (seçimde ilk uygun seçenek; son adımda mühür sonu).</summary>
    private static void Force(Simulation sim, ArcState ms, Run r)
    {
        var step = MainStory.CurrentStep(sim, ms);
        if (step is null) return;
        r.Forced++;
        r.ForcedSteps.Add(step.Id);
        if (step.Alts?.Any(a => a.Type == "ending") == true && sim.Ending is null) FinishM.Invoke(null, new object[] { sim, "seal" });
        string jump = "";
        if (step.IsChoice)
        {
            var o = step.Choice!.FirstOrDefault(x => MainStory.CanChoose(sim, x)) ?? step.Choice![0];
            MainStory.ApplyFlags(sim, o.Flag);
            jump = o.Goto;
        }
        CompleteM.Invoke(null, new object[] { sim, ms, step, jump });
    }

    // ------------------------------------------------------------------ sistem sayımı

    public sealed record Content(bool StoryOpen, bool StoryLocked, bool Unique, bool Lore, bool Signal, bool Camp, bool Sight, bool Station, bool Landmark = false)
    {
        /// <summary>Tek seferlik içerik: hikâye (açılabilir), benzersiz olay, kadim yer, sinyal.</summary>
        public bool OneTime => StoryOpen || Unique || Lore || Signal || Landmark;
        /// <summary>Adlı yer sayılmadan (14.12 öncesi ölçümle aynı tanım).</summary>
        public bool OneTimeOld => StoryOpen || Unique || Lore || Signal;
    }

    public static Content What(Simulation sim, StarSystem sys)
    {
        bool open = false, locked = false;
        foreach (var a in sim.MainStory.Arcs.Where(a => !a.Done && a.Anchor == sys.Id && a.Id != MainStory.MainId))
            if (a.Known || MainStory.Ready(sim, a)) open = true; else locked = true;
        // bilinen yayın şimdiki hedefi bu sistemse de sayılır
        foreach (var a in sim.MainStory.Arcs.Where(a => a.Known && !a.Done && a.Id != MainStory.MainId))
            if (MainStory.TargetSystem(sim, a) == sys.Id) open = true;
        bool uniq = sim.Mech.Uniques.Any(u => !u.Done && u.System == sys.Id);
        bool lore = Lore.Sites(sim, sys).Any();
        bool sig = sim.Mech.SignalSystems.Contains(sys.Id) ? sim.Mech.Signals.Any(s => s.System == sys.Id && !s.Done) : Signals.Of(sim, sys).Count > 0;
        bool camp = Camps.Active(sim, sys).Count > 0;
        bool sight = Sights.Open(sim, sys).Count > 0;
        return new Content(open, locked, uniq, lore, sig, camp, sight, sys.Stations.Count > 0, SystemTraits.Unseen(sim, sys).Count > 0);
    }

    public static Census Count(Simulation sim)
    {
        var c = new Census { Systems = sim.Galaxy.Systems.Count, Visited = sim.Galaxy.Systems.Count(s => s.Visited) };
        foreach (var sys in sim.Galaxy.Systems)
        {
            var w = What(sim, sys);
            if (w.Station) c.Station++;
            if (w.StoryOpen) c.StoryOpen++;
            if (w.StoryLocked) c.StoryLocked++;
            if (w.Unique) c.Unique++;
            if (w.Lore) c.Lore++;
            if (w.Signal) c.Signal++;
            if (w.Camp) c.Camp++;
            if (w.Sight) c.Sight++;
            if (w.OneTime) c.OneTime++;
            if (w.Landmark) c.Landmark++;
            if (w.OneTimeOld) c.OneTimeOld++;
            if (!w.OneTimeOld && !w.Station) c.EmptyOld++;
            bool empty = !w.OneTime && !w.Station;
            if (empty) { c.Empty++; if (sys.Visited) c.EmptyVisited++; }
            if (empty && (w.Camp || w.Sight)) c.OnlyRecurring++;
        }
        foreach (var a in sim.MainStory.Arcs.Where(a => !a.Done && a.Id != MainStory.MainId))
        {
            string k = StoryBook.Get(a.Id)?.Kind ?? "?";
            c.OpenByKind[k] = c.OpenByKind.GetValueOrDefault(k) + 1;
        }
        return c;
    }

    // ------------------------------------------------------------------ yan içerik peşi

    /// <summary>Görev izleyicisinde görüneni kovalar: bilinen yan yay hedefi, söylenti çapası, bilinen benzersiz olay.
    /// Bir hedefte 12 dk ilerlemezse 45 dk bırakır (bot her adım türünü yapamaz: teslimat, ödeme, itibar...).</summary>
    private sealed class SideChaser
    {
        private readonly Simulation _sim;
        private readonly Run _r;
        private readonly HashSet<int> _seen = new();
        private readonly Dictionary<string, float> _skip = new();
        private string? _goal;
        private float _goalTime, _clock;
        private string _goalStep = "";

        public SideChaser(Simulation sim, Run r) { _sim = sim; _r = r; _seen.Add(sim.CurrentSystem.Id); }

        public bool FirstVisit(int sys) => _seen.Add(sys);
        public string? Goal => _goal;

        public bool Tick(Ship p, float dt)
        {
            _clock += dt;
            // ana hikâye açık ve hedefi varsa önce o (bot zaten oraya gider; buraya düştüyse beklemede)
            // gemi kaybı: o hedefin yolu/yeri şimdilik fazla tehlikeli, bırak
            if (_sim.ShipsLost != _lost) { _lost = _sim.ShipsLost; if (_goal is not null) { _skip[_goal] = _clock + 2700f; _r.DangerGiveUps++; _goal = null; _pickIn = 0; } }
            if (--_pickIn <= 0) { _pick = Pick(); _pickIn = 30; }
            var pick = _pick;
            if (pick is null) { _goal = null; return false; }
            var (key, sys, pos, scan, still, payArc) = pick.Value;
            string stepKey = key + "|" + StepId(key);
            if (_goal != key || _goalStep != stepKey) { _goal = key; _goalStep = stepKey; _goalTime = 0; }
            _goalTime += dt;
            if (_goalTime > 720f) { _skip[key] = _clock + 2700f; _r.SideGiveUps++; _goal = null; _pickIn = 0; return false; }
            if (payArc is { } pa) { if (MainStory.CanPay(_sim, pa.Arc, pa.Alt, out _)) MainStory.Pay(_sim, pa.Arc, pa.Alt); }
            if (MainStory.PendingChoice(_sim) is { } pc)
            {
                var opt = pc.Step.Choice!.FirstOrDefault(o => MainStory.CanChoose(_sim, o));
                if (opt is not null) MainStory.Choose(_sim, pc.Arc.Id, opt.Id);
            }
            if (sys >= 0 && sys != _sim.CurrentSystem.Id)
            {
                var path = _sim.Galaxy.Path(_sim.CurrentSystem.Id, sys);
                if (path is null || path.Count == 0 || _bot!.AvoidSet.Contains(path[0])) { _skip[key] = _clock + 2700f; _r.DangerGiveUps++; _goal = null; _pickIn = 0; return false; }
                BotTravel(p, sys); return true;
            }
            if (pos is { } target)
            {
                _bot!.FlyTo(p, target, still ? 0f : 2f);
                if (scan && Vector2.Distance(target, p.Position) < 25f + p.Design.Radius) p.Control.Scan = true;
                return true;
            }
            if (still) { p.Control.Thrust = p.Velocity.Length() > 0.5f ? -0.5f : 0f; return true; }
            // burada gidilecek bir nokta yok (sayaç, teslimat, itibar türü adım): 3 dk bekle (savaş/sayaç kendiliğinden dolabilir), sonra bırak
            if (_goalTime > 180f) { _skip[key] = _clock + 2700f; _r.SideGiveUps++; _goal = null; _pickIn = 0; }
            return false;
        }

        private int _pickIn, _lost;
        private (string Key, int Sys, Vector2? Pos, bool Scan, bool Still, (string Arc, int Alt)? Pay)? _pick;
        private Measure.Bot? _bot;
        public SideChaser WithBot(Measure.Bot b) { _bot = b; return this; }

        private void BotTravel(Ship p, int sys) => _bot!.TravelTick(p, sys);

        private string StepId(string key) => key.StartsWith("u:") ? (_sim.Mech.Uniques.FirstOrDefault(u => "u:" + u.Id == key)?.Step ?? 0).ToString(Inv)
            : MainStory.State(_sim, key[2..]) is { } s ? s.Step.ToString(Inv) : "";

        private (string Key, int Sys, Vector2? Pos, bool Scan, bool Still, (string Arc, int Alt)? Pay)? Pick()
        {
            var cands = new List<(string, int, Vector2?, bool, bool, (string, int)?, int)>();
            int here = _sim.CurrentSystem.Id;
            int Hops(int to) => to == here ? 0 : _sim.Galaxy.Path(here, to)?.Count ?? 99;
            foreach (var s in _sim.MainStory.Arcs.Where(a => a.Known && !a.Done && a.Id != MainStory.MainId))
            {
                string key = "a:" + s.Id;
                if (_skip.TryGetValue(key, out float until) && _clock < until) continue;
                if (MainStory.CurrentStep(_sim, s) is not { } step) continue;
                int sys = MainStory.TargetSystem(_sim, s);
                Vector2? pos = null; bool still = false, scan = false; (string, int)? pay = null;
                if (sys < 0 || sys == here)
                {
                    pos = MainStory.SitePosition(_sim, s, step);
                    var alts = step.Alts ?? new List<StoryAlt>();
                    if (pos is not null) scan = true;
                    if (alts.Any(a => a.Type == "still")) still = true;
                    if (pos is null && (alts.Any(a => a.Type is "dock" or "deliver") || step.NearStation))
                        pos = (alts.Any(a => a.Station == "alien") ? _sim.Stations.FirstOrDefault(x => x.Def.Kind == "alien") : null)?.Position ?? _sim.NearestStation(p0)?.Position;
                    if (pos is null && alts.Any(a => a.Type is "lore" or "lore_read") && Lore.Sites(_sim, _sim.CurrentSystem).FirstOrDefault() is { } ls) { pos = ls.Position; scan = true; }
                    for (int i = 0; i < alts.Count; i++) if (alts[i].Type == "pay") pay = (s.Id, i);
                    if (pos is null && !still && pay is null && sys < 0) continue; // sayaç adımı: yer yok
                }
                cands.Add((key, sys < 0 ? here : sys, pos, scan, still, pay, Hops(sys < 0 ? here : sys)));
            }
            foreach (var e in MainStory.Entries(_sim).Where(e => e.Kind == "rumor"))
            {
                string key = "r:" + e.Id;
                if (_skip.TryGetValue(key, out float until) && _clock < until) continue;
                cands.Add((key, e.System, null, false, false, null, Hops(e.System) + 1));
            }
            foreach (var u in _sim.Mech.Uniques.Where(u => u.Known && !u.Done))
            {
                string key = "u:" + u.Id;
                if (_skip.TryGetValue(key, out float until) && _clock < until) continue;
                cands.Add((key, u.System, u.System == here ? new Vector2(u.X, u.Y) : null, true, false, null, Hops(u.System)));
            }
            if (_bot is not null) cands.RemoveAll(c => c.Item2 != here && _bot.AvoidSet.Contains(c.Item2));
            if (cands.Count == 0) return null;
            var best = cands.OrderBy(c => c.Item1 == _goal ? 0 : 1).ThenBy(c => c.Item7).ThenBy(c => c.Item1, StringComparer.Ordinal).First();
            return (best.Item1, best.Item2, best.Item3, best.Item4, best.Item5, best.Item6);
        }

        private Vector2 p0 => _sim.PlayerShip?.Position ?? Vector2.Zero;
    }

    // ------------------------------------------------------------------ rapor

    private static string H(float v) => v.ToString("0.0", Inv);

    public static string Report(List<Run> runs, float preCap, float post, int systems, float stuckMin)
    {
        var sb = new StringBuilder();
        sb.AppendLine("## 20. Ana görev sonrası: boşluk ölçümü");
        sb.AppendLine();
        sb.AppendLine($"Üreten: `--postgame {preCap.ToString(Inv)} {post.ToString(Inv)} {string.Join(",", runs.Select(r => r.Seed))} {systems} {stuckMin.ToString(Inv)}` ({DateTime.Now:yyyy-MM-dd HH:mm}). {runs.Count} oyun, {systems} sistem, Normal zorluk, 60 Hz.");
        sb.AppendLine($"Ölçüm oyuncusu bölüm 17'deki bot + görev izleyicisinde görünen yan hikâyeyi, söylentiyi ve bilinen benzersiz olayı kovalar (12 dk ilerlemezse 45 dk bırakır).");
        sb.AppendLine($"Ana görevde bir adımda {stuckMin.ToString(Inv)} dk takılırsa adım ölçüm aracınca tamamlanır (seçimde ilk uygun seçenek, son mühür). Ardından {post.ToString(Inv)} saat daha oynanır.");
        sb.AppendLine("VARSAYIM: bot gemi yükseltmediği için çağına uygun güç ölçüm aracınca verilir (2. çağ ağır firkateyn + 2 eşlik, 3. çağ ağır kruvazör + 5, 4. çağ zırhlı + 8, 5. çağ ve ana hikâye sonrası zırhlı + 8-12); amiral gemisi kaybedilirse yeniden verilir, eşlikler yalnız çağ değişiminde tamamlanır. Bedeli ödenmez (bakım ve maaş işler), bu yüzden «filo gemisi» harcaması eksik görünür.");
        sb.AppendLine("Sistem sayımında «tek seferlik içerik» = açılabilir yan hikâye çapası/hedefi, bitmemiş benzersiz olay, okunmamış kadim yer, bitmemiş sinyal. «Boş sistem» = tek seferlik içerik yok VE istasyon yok (sözleşme alınamaz). Kamp (yeniden doğar) ve görülecek yer (6 günde bir yenilenir) tekrarlayan dolgu olarak ayrı sayılır.");
        sb.AppendLine();
        sb.AppendLine("| Seed | Ana hikâye bitti (sa) | Doğal adım | Zorla tamamlanan | Yan yay bitti (ana sonu → sonra) | Benzersiz olay (ana sonu → sonra) | Sözleşme (ana sonu → sonra) |");
        sb.AppendLine("|---:|---:|---:|---:|---|---|---|");
        foreach (var r in runs)
            sb.AppendLine($"| {r.Seed} | {(r.MainDoneHour < 0 ? "bitmedi (" + H(r.StoryHours) + ")" : H(r.MainDoneHour))} | {r.Natural} | {r.Forced} | {r.SideDoneAtMain} → {r.SideDoneEnd} / {r.SideTotal} | {r.UniquesDoneAtMain} → {r.UniquesDoneEnd} / {r.UniquesTotal} | {r.ContractsAtMain} → {r.ContractsEnd} |");
        sb.AppendLine();
        sb.AppendLine("Yan yay türleri (bitti: ana sonu → ölçüm sonu, toplam; ortalama):");
        sb.AppendLine();
        sb.AppendLine("| Tür | Toplam | Ana hikâye bitince biten | Ölçüm sonunda biten | Kalan |");
        sb.AppendLine("|---|---:|---:|---:|---:|");
        foreach (var k in runs[0].ArcKinds.Keys.OrderBy(x => x))
            sb.AppendLine(string.Format(Inv, "| {0} | {1} | {2:0.0} | {3:0.0} | {4:0.0} |", k, runs[0].ArcKinds[k].Total, runs.Average(r => r.ArcKinds[k].DoneAtMain), runs.Average(r => r.ArcKinds[k].DoneEnd), runs[0].ArcKinds[k].Total - runs.Average(r => r.ArcKinds[k].DoneEnd)));
        sb.AppendLine();
        sb.AppendLine("Zorla tamamlanan ana adımlar (bot o adımı oynayamadı; ölçüm hatası değil, hangi adım türlerinin bota zor geldiğini gösterir): "
            + string.Join("; ", runs.Select(r => $"seed {r.Seed}: " + string.Join(", ", r.ForcedSteps.GroupBy(x => x).Select(g => g.Count() > 1 ? $"{g.Key}×{g.Count()}" : g.Key)))));
        sb.AppendLine();
        // açık hedef
        sb.AppendLine("Ana hikâye bittikten sonra açık hedef (izleyicideki yan hikâye + söylenti + bilinen benzersiz olay; sözleşme ayrı), dakika payı:");
        sb.AppendLine();
        sb.AppendLine("| Seed | Ölçülen dk | Hikâyesiz dk (yan/söylenti/olay yok) | Yalnız sözleşmeyle geçen dk | Hiç hedef yok dk | Hedeften vazgeçme (12 dk ilerleme yok) | Vazgeçme (yol tehlikeli) | Gemi kaybı (ana hikâye / sonrası) |");
        sb.AppendLine("|---:|---:|---:|---:|---:|---:|---:|---:|");
        foreach (var r in runs)
            sb.AppendLine(string.Format(Inv, "| {0} | {1} | {2} (%{3:0}) | {4} (%{5:0}) | {6} (%{7:0}) | {8} | {9} | {10} / {11} |", r.Seed, r.PostMinutes, r.StoryIdle, 100f * r.StoryIdle / Math.Max(1, r.PostMinutes),
                r.ContractOnly, 100f * r.ContractOnly / Math.Max(1, r.PostMinutes), r.FullyIdle, 100f * r.FullyIdle / Math.Max(1, r.PostMinutes), r.SideGiveUps, r.DangerGiveUps, r.DeathsPre, r.DeathsPost));
        sb.AppendLine();
        sb.AppendLine("Açık hedef sayısı, ana hikâye sonrası saat (ortalama: toplam / yan / söylenti / olay / sözleşme):");
        sb.AppendLine();
        sb.AppendLine("| Saat | Toplam | Yan hikâye | Söylenti | Benzersiz olay | Sözleşme |");
        sb.AppendLine("|---:|---:|---:|---:|---:|---:|");
        foreach (var hgrp in runs.SelectMany(r => r.Goals).GroupBy(g => MathF.Round(g.Hour, 1)).OrderBy(g => g.Key).Where(g => g.Key % 1 == 0 || g.Key == 0.5f))
            sb.AppendLine(string.Format(Inv, "| {0:0.0} | {1:0.0} | {2:0.0} | {3:0.0} | {4:0.0} | {5:0.0} |", hgrp.Key, hgrp.Average(g => g.Goals), hgrp.Average(g => g.Side), hgrp.Average(g => g.Rumors), hgrp.Average(g => g.Uniques), hgrp.Average(g => g.Contracts)));
        sb.AppendLine();
        // sistem sayımı
        sb.AppendLine("Sistem sayımı (ortalama; ana hikâye bitince → ölçüm sonunda):");
        sb.AppendLine();
        sb.AppendLine("| Ölçü | Ana hikâye bitince | Ölçüm sonunda |");
        sb.AppendLine("|---|---:|---:|");
        void Row(string label, Func<Census, int> sel) => sb.AppendLine(string.Format(Inv, "| {0} | {1:0.0} | {2:0.0} |", label, runs.Average(r => sel(r.AtMainDone!)), runs.Average(r => sel(r.AtEnd!))));
        Row("Ziyaret edilen sistem", c => c.Visited);
        Row("İstasyonlu sistem (sözleşme alınabilir)", c => c.Station);
        Row("Açılabilir yan hikâye (çapa ya da hedef)", c => c.StoryOpen);
        Row("Kilitli yan hikâye (çağ/ana sonrası/aile şartı)", c => c.StoryLocked);
        Row("Bitmemiş benzersiz olay", c => c.Unique);
        Row("Okunmamış kadim yer", c => c.Lore);
        Row("Bitmemiş sinyal", c => c.Signal);
        Row("Tek seferlik içeriği olan sistem", c => c.OneTime);
        Row("Aktif kamp (tekrarlar)", c => c.Camp);
        Row("Görülecek yer açık (6 günde yenilenir)", c => c.Sight);
        Row("**BOŞ sistem** (tek seferlik yok, istasyon yok)", c => c.Empty);
        Row("  bunların ziyaret edilmiş olanı", c => c.EmptyVisited);
        Row("Haritalanmamış adlı yeri olan sistem (14.12)", c => c.Landmark);
        Row("Eski tanımla tek seferlik içerikli sistem (adlı yer sayılmadan)", c => c.OneTimeOld);
        Row("Eski tanımla BOŞ sistem (adlı yer sayılmadan)", c => c.EmptyOld);
        Row("Eski tanımla yalnız sözleşme + dolgu", c => c.Systems - c.OneTimeOld);
        Row("  bunların yalnız kamp/görülecek yer dolgusu olanı", c => c.OnlyRecurring);
        sb.AppendLine();
        sb.AppendLine(string.Format(Inv, "İstasyonsuz ve tek seferlik içeriksiz sistem payı (ölçüm sonu): %{0:0}. İstasyonlu sistem de sayılırsa «sözleşme dışında yapacak bir şey yok» olan sistem: {1:0.0} (%{2:0}).",
            100f * runs.Average(r => r.AtEnd!.Empty) / systems, runs.Average(r => r.AtEnd!.Systems - r.AtEnd!.OneTime), 100f * runs.Average(r => r.AtEnd!.Systems - r.AtEnd!.OneTime) / systems));
        sb.AppendLine();
        // tükenme eğrisi
        sb.AppendLine("Tükenme eğrisi: ilk kez girilen sistemlerde tek seferlik içerik bulunma oranı, o ana kadar ziyaret edilen sistem sayısına göre (tüm oyun boyunca):");
        sb.AppendLine();
        sb.AppendLine("| Ziyaret edilen sistem | İlk girişte içerik bulunan % | Örnek |");
        sb.AppendLine("|---|---:|---:|");
        foreach (var (lo, hi) in new[] { (0, 20), (20, 40), (40, 60), (60, 80), (80, 100), (100, 130), (130, 160), (160, 201) })
        {
            var pts = runs.SelectMany(r => r.FirstVisitCurve).Where(c => c.VisitedSoFar > lo && c.VisitedSoFar <= hi).ToList();
            if (pts.Count == 0) continue;
            sb.AppendLine(string.Format(Inv, "| {0}-{1} | %{2:0} | {3} |", lo + 1, hi, 100f * pts.Count(x => x.HadOneTime) / pts.Count, pts.Count));
        }
        sb.AppendLine();
        sb.AppendLine(string.Format(Inv, "Ana hikâye sonrası sistem girişi: {0:0} giriş, tek seferlik içerik bulunan %{1:0}; bunların ilk ziyareti {2:0}, içerik bulunan %{3:0}.",
            runs.Average(r => r.PostEntries), 100f * runs.Sum(r => r.PostEntriesWithOneTime) / Math.Max(1, runs.Sum(r => r.PostEntries)),
            runs.Average(r => r.PostFirstVisits), 100f * runs.Sum(r => r.PostFirstWithOneTime) / Math.Max(1, runs.Sum(r => r.PostFirstVisits))));
        sb.AppendLine();
        // para
        sb.AppendLine("Gelir ve harcama (saat başına, ortalama; ana hikâye boyunca → sonrası):");
        sb.AppendLine();
        sb.AppendLine("| Kalem | Ana hikâye boyunca / sa | Ana hikâye sonrası / sa |");
        sb.AppendLine("|---|---:|---:|");
        foreach (var key in runs.SelectMany(r => r.LedgerPre.Keys.Concat(r.LedgerPost.Keys)).Distinct().OrderBy(k => k))
            sb.AppendLine(string.Format(Inv, "| {0} | {1:0} | {2:0} |", key, runs.Average(r => r.LedgerPre.GetValueOrDefault(key) / Math.Max(0.1f, r.StoryHours)), runs.Average(r => r.LedgerPost.GetValueOrDefault(key) / Math.Max(0.1f, r.PostMinutes / 60f))));
        sb.AppendLine();
        sb.AppendLine("| Ölçü | Ana hikâye bitince | Ölçüm sonunda |");
        sb.AppendLine("|---|---:|---:|");
        sb.AppendLine(string.Format(Inv, "| Kasa (¢) | {0:0} | {1:0} |", runs.Average(r => r.CreditsAtDone), runs.Average(r => r.CreditsEnd)));
        sb.AppendLine(string.Format(Inv, "| Öğrenilen teknoloji / toplam | {0:0.0} / {2} | {1:0.0} / {2} |", runs.Average(r => r.TechsAtDone), runs.Average(r => r.TechsEnd), runs[0].TechsTotal));
        sb.AppendLine(string.Format(Inv, "| Harcanmamış araştırma puanı | {0:0} | {1:0} |", runs.Average(r => r.ResearchPtsAtDone), runs.Average(r => r.ResearchPtsEnd)));
        sb.AppendLine(string.Format(Inv, "| Çağ | {0:0.0} | – |", runs.Average(r => r.EraAtDone)));
        sb.AppendLine(string.Format(Inv, "| Filo gemisi (komuta tavanı) | {0:0.0} ({1:0.0}) | {2:0.0} |", runs.Average(r => r.FleetAtDone), runs.Average(r => r.CapAtDone), runs.Average(r => r.FleetEnd)));
        sb.AppendLine(string.Format(Inv, "| Ambardaki ödül parçası | {0:0.0} | {1:0.0} |", runs.Average(r => r.InventoryAtDone), runs.Average(r => r.InventoryEnd)));
        sb.AppendLine(string.Format(Inv, "| Korsan leşi | {0:0} | {1:0} |", runs.Average(r => r.KillsAtDone), runs.Average(r => r.KillsEnd)));
        sb.AppendLine();
        sb.AppendLine("Ana hikâye sonrası biten yan yaylar: " + string.Join("; ", runs.Select(r => $"seed {r.Seed}: {(r.PostSideDone.Count == 0 ? "yok" : string.Join(", ", r.PostSideDone))}")));
        sb.AppendLine();
        sb.AppendLine(string.Format(Inv, "Simülasyon: {0:0} sn gerçek süre / oyun.", runs.Average(r => r.RealSeconds)));
        sb.AppendLine();
        return sb.ToString();
    }
}
