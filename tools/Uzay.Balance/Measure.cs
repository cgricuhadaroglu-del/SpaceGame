using System.Globalization;
using System.Numerics;
using System.Text;
using Uzay.Sim;
using Uzay.Sim.AI;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;

namespace Uzay.Balance;

/// <summary>
/// Ölçüm turu (MVP eksik raporu madde 2, 14.12): başsız bir "ölçüm oyuncusu" oyunun gerçek kurallarıyla ilk saatleri oynar
/// ve dakikalık kayıt tutar (para, araştırma, çağ, filo, savaş süresi, ana görev adımı). Oyuncu basit kurallı bir yapay
/// zekâdır: kazar ve satar, sözleşme alır, korsanla dövüşür, ana görevin hedefine gider, araştırmaya yatırır, filo alır.
/// İnsan oyuncu daha hızlı ya da yavaş olabilir; sayılar "kurala göre ulaşılabilir tempo" olarak okunmalı, his değil.
/// Kullanım: dotnet run -c Release --project tools/Uzay.Balance -- --measure [dakika] [seed,seed,...]
/// </summary>
public static class Measure
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public sealed record Sample(int Minute, float Credits, float NetWorth, float ResearchEarned, int Techs, int Era, int Fleet, int FleetUsed, int FleetCap,
        int Kills, int Deaths, int Systems, int Contracts, int StoryStep, int Day);

    public sealed record Fight(float Minute, float Duration, int Kills, bool Lost, int Ships);

    public sealed class Result
    {
        public int Seed;
        public List<Sample> Samples = new();
        public List<Fight> Fights = new();
        public Dictionary<string, float> Career = new();
        public double SimSeconds;
        public string StoryStepId = "";
        public bool StoryOn;
        public int FleetBought;
        public int Avoided;
        public List<(float Minute, string Tech)> Learned = new();
        public float Invested;
        public Dictionary<string, float> Ledger = new();
        public Dictionary<string, float> Jobs = new();
    }

    /// <summary>Oyundaki Main.NewWorld ile aynı kurulum (Godot'suz): galaksi, tasarımlar, başlangıç gemisi, zorluk, ana hikâye.</summary>
    public static bool Verbose;

    public static Simulation NewGame(string data, GameCatalog cat, FlightSettings flight, CombatSettings combat, GalaxyDef gdef, EconomyDef eco,
        Func<string, ShipDesign?> design, int seed, int systems, bool startStory)
    {
        if (StoryBook.Main is null && File.Exists(Path.Combine(data, "story", "main.json")))
            StoryBook.Load(File.ReadAllText(Path.Combine(data, "story", "main.json")), File.ReadAllText(Path.Combine(data, "story", "side.json")));
        if (File.Exists(Path.Combine(data, "techweb.json"))) TechWeb.Load(File.ReadAllText(Path.Combine(data, "techweb.json")));
        var sim = new Simulation(flight, combat) { SightsEnabled = true };
        sim.SetupGalaxy(GalaxyGenerator.Generate(gdef with { SystemCount = systems }, eco, seed), eco);
        sim.NestDesign = design(eco.PirateNest);
        sim.Catalog = cat;
        sim.TowerDesign = design(eco.DefenseTower);
        sim.BasicDesign = design(eco.BasicShip);
        sim.PirateDesign = design(eco.PirateShip);
        sim.DroneDesign = design("drone_fighter");
        foreach (var pv in eco.PirateVariants) if (design(pv) is { } d) sim.PirateVariants.Add(d);
        sim.AshDesign = design(eco.AshShip);
        foreach (var id in eco.TraderShips) if (design(id) is { } td) sim.TraderDesigns.Add(td);
        foreach (var id in eco.FleetShips) if (design(id) is { } fd) sim.ShipyardDesigns.Add(fd);
        foreach (var uid in new[] { "unique_kor", "unique_yolcu", "unique_filiz", "unique_sur", "unique_gri_kabuk" })
            if (design(uid) is { } ud) sim.UniqueDesigns[uid] = ud;
        foreach (var nid in new[] { "orgu_igne", "orgu_dugum", "orgu_cekirdek" })
            if (design(nid) is { } nd) sim.NpcDesigns[nid] = nd;
        var st = sim.FindStation(eco.StartStation) ?? sim.Stations.First();
        Difficulty.Apply(sim, Difficulty.Normal);
        sim.PlayerShipId = sim.Spawn(sim.BasicDesign!, st.Position).Id;
        sim.Update(1.0 / 60);
        if (startStory) MainStory.Start(sim);
        return sim;
    }

    /// <summary>Bir oyun: <paramref name="minutes"/> dakika oyun süresi, 60 Hz.</summary>
    public static Result Play(Simulation sim, int seed, int minutes)
    {
        var bot = new Bot(sim);
        var r = new Result { Seed = seed, StoryOn = sim.MainStory.On };
        var sw = System.Diagnostics.Stopwatch.StartNew();
        const double dt = 1.0 / 60;
        int frames = minutes * 60 * 60;
        for (int f = 0; f <= frames; f++)
        {
            if (f % 3600 == 0)
            {
                r.Samples.Add(Snap(sim, f / 3600));
                if (Verbose && sim.PlayerShip is { } vp) Console.WriteLine($"  dk {f / 3600}: sys {sim.CurrentSystem.Id} kip {bot.Mode} kredi {sim.Credits:0} ambar {vp.CargoUsed:0}/{vp.CargoCapacity:0} gövde {vp.HullHp:0}/{vp.HullMax:0} adım {MainStory.State(sim, MainStory.MainId)?.Step} hedef {MainStory.TargetSystem(sim)} sözleşme {sim.Contracts.Count} filo {Fleet.Total(sim)} itki {vp.CurrentStats.MainThrust:0}/{vp.CurrentStats.Torque:0} hız {vp.Velocity.Length():0.0} güç {vp.PowerRatio:0.00} poz {vp.Position} st {sim.NearestStation(vp.Position)?.Position} ctl {vp.Control.Thrust:0.0}/{vp.Control.TargetAngle:0.0}/{vp.Angle:0.0} dis {vp.Disabled}");
            }
            bot.Tick((float)dt, r, f / 3600f);
            float before = sim.Credits;
            sim.Update(dt);
            float delta = sim.Credits - before;
            if (delta != 0) Add(r, delta > 0 ? "ödül/olay (+)" : "maaş/bakım/ceza (−)", delta);
            if (sim.LastBattle is { } b)
            {
                r.Fights.Add(new Fight(f / 3600f, b.Duration, b.Kills, b.PlayerLost, b.Ships?.Count ?? 0));
                sim.LastBattle = null;
            }
            // arayüzün boşalttığı kuyruklar
            sim.MainStory.Lines.Clear();
            sim.MainStory.LastDone = null;
            sim.NewEvent = null;
        }
        r.SimSeconds = sw.Elapsed.TotalSeconds;
        foreach (var kv in sim.CareerStats) r.Career[kv.Key] = kv.Value;
        if (MainStory.State(sim, MainStory.MainId) is { } ms) r.StoryStepId = MainStory.CurrentStep(sim, ms)?.Id ?? "bitti";
        r.FleetBought = bot.Bought;
        r.Avoided = bot.Avoided;
        r.Invested = bot.Invested;
        foreach (var kv in bot.Jobs) r.Jobs[kv.Key] = kv.Value;
        if (Environment.GetEnvironmentVariable("UZAY_JOBS") == "1") Console.WriteLine($"  işler seed {seed}: " + string.Join(" ", bot.Jobs.OrderBy(k => k.Key).Select(k => $"{k.Key}={k.Value:0}")));
        return r;
    }

    internal static void Add(Result r, string key, float v) => r.Ledger[key] = r.Ledger.GetValueOrDefault(key) + v;

    private static Sample Snap(Simulation sim, int minute)
    {
        float fleetValue = Fleet.Members(sim).Sum(s => Fleet.Price(s.Design));
        int step = MainStory.State(sim, MainStory.MainId)?.Step ?? -1;
        return new Sample(minute, sim.Credits, sim.Credits + fleetValue, Research.Earned(sim), sim.Mech.Techs.Count, Research.Era(sim),
            Fleet.Total(sim), Fleet.Used(sim), Fleet.Cap(sim), sim.PiratesKilled, sim.ShipsLost, sim.Galaxy.Systems.Count(s => s.Visited),
            sim.ContractsCompleted, step, sim.Day);
    }

    /// <summary>Kurallı ölçüm oyuncusu.</summary>
    internal sealed class Bot
    {
        private readonly Simulation _sim;
        private string _mode = "earn";
        private float _modeTime, _storyStuck, _storyCooldown, _systemTime, _stuck;
        private int _lastStoryStep = -1;
        private int? _travelTo;
        private Vector2 _lastPos;
        public int Bought;
        public int AvoidCount => Avoided;
        public string Mode => _mode;
        public float Invested;

        public Bot(Simulation sim) { _sim = sim; }

        /// <summary>Ana görevden sonra, keşiften önce çağrılır (Postgame.cs: yan hikâye/benzersiz olay peşi). true = gemiyi bu kare o yönetti.</summary>
        public Func<Ship, float, bool>? Extra;

        internal void FlyTo(Ship p, Vector2 target, float stopDist)
        {
            var to = target - p.Position;
            float d = to.Length();
            float want = Math.Clamp((d - stopDist) * 0.5f, 0f, 40f);
            if (d > stopDist + 0.3f) want = MathF.Max(want, 1.2f);
            var desired = d > 0.01f ? to / d * want : Vector2.Zero;
            var err = desired - p.Velocity;
            p.Control.Strafe = 0;
            if (err.Length() < 0.8f) { p.Control.Thrust = 0; return; }
            float ang = MathF.Atan2(err.Y, err.X);
            p.Control.TargetAngle = ang;
            float cos = MathF.Cos(Angles.Delta(p.Angle, ang));
            p.Control.Thrust = cos > 0.9f ? Math.Clamp(err.Length() / 5f, 0.2f, 1f) : 0f;
        }

        private static bool Hostile(Ship s) => (s.Ai == AiKind.Pirate || s.Ai == AiKind.Nest) && !s.Destroyed && !s.Disabled;

        private int _deaths, _longLog;
        /// <summary>İki kez düşülen sistem yüzünden vazgeçilen yolculuk adımı (kare sayısı).</summary>
        public int DeadEnds;
        private readonly Dictionary<int, int> _diedIn = new();
        private readonly HashSet<int> _avoid = new();
        internal IReadOnlySet<int> AvoidSet => _avoid;
        internal void ClearAvoid() { _avoid.Clear(); _seenSystem = -1; }
        private int _seenSystem = -1;
        public int Avoided;

        public void Tick(float dt, Result r, float minute)
        {
            if (_sim.ShipsLost != _deaths)
            {
                _deaths = _sim.ShipsLost;
                // aynı sistemde ikinci ölüm: orası bize göre değil (insan oyuncu da üçüncü kez dalmaz); kaçınılacaklara yaz
                int ds = _sim.CurrentSystem.Id;
                if ((_diedIn[ds] = _diedIn.GetValueOrDefault(ds) + 1) >= 2 && ds != _sim.Galaxy.StartSystem && _avoid.Add(ds)) { Avoided++; _travelTo = null; _systemTime = 999; if (MainStory.TargetSystem(_sim) == ds) _storyCooldown = 480f; }
                if (Verbose) Console.WriteLine($"    ÖLÜM dk {minute:0.0} sys {_sim.CurrentSystem.Id} tehlike {_sim.CurrentSystem.Danger} düşman {_sim.Ships.Count(s => Hostile(s))} kip {_mode} yakın(100) {_sim.Ships.Count(s => Hostile(s) && _sim.PlayerShip is null && _sim.NearestStation(s.Position) is { } ns && Vector2.Distance(ns.Position, s.Position) < 100f)} kampLideri {string.Join(",", _sim.Ships.Where(Hostile).GroupBy(s => s.Design.Blueprint.Id + (s.Camp > 0 ? "@kamp" + s.Camp : "@serbest")).Select(g => g.Key + "x" + g.Count()))} başlangıç {_sim.Galaxy.StartSystem} adım {MainStory.State(_sim, MainStory.MainId)?.Step}");
            }
            if (_escortOpen is { } eo && !_sim.Contracts.Any(c => c.Id == eo.Id))
            {
                bool won = _sim.LastEscortResult is { } lr && lr.Ok;
                Job(eo, won ? "bitti" : "bırakıldı"); if (won) Job(eo, "kazanç", eo.Reward);
                _escortOpen = null;
            }
            if (_sim.PlayerShip is not { } p) return;
            if (Verbose && _sim.Battle is { } lb && lb.Time > 600f && (int)(lb.Time / 300f) != _longLog)
            {
                _longLog = (int)(lb.Time / 300f);
                Console.WriteLine($"    UZUN SAVAŞ dk {minute:0.0} {lb.Time:0} sn sys {_sim.CurrentSystem.Id} kip {_mode} kenetli {_sim.DockedStation(p)?.Id} gövde {p.HullHp:0}/{p.HullMax:0} silahım {Enumerable.Range(0, p.Design.Parts.Count).Count(i => p.Design.Parts[i].Def.IsGun && p.IsPartAlive(i))} yakın: " +
                    string.Join("; ", _sim.Ships.Where(x => Hostile(x) && Vector2.Distance(x.Position, p.Position) < 90f).Select(x => $"{x.Design.Blueprint.Id} {x.Ai} can {x.HullHp:0}/{x.HullMax:0} uzak {Vector2.Distance(x.Position, p.Position):0} silah {Enumerable.Range(0, x.Design.Parts.Count).Count(i => x.Design.Parts[i].Def.IsGun && x.IsPartAlive(i))} motor {Enumerable.Range(0, x.Design.Parts.Count).Count(i => x.Design.Parts[i].Def.Category == Uzay.Sim.Data.PartCategory.Engine && x.IsPartAlive(i))} kamp {x.Camp} hız {x.Velocity.Length():0}")));
            }
            p.Control = default;
            // yeni sisteme girince: düşman gücü bizimkinin 3 katından fazlaysa sistemi kaçınılacaklara yaz ve geri dön (insan oyuncu da döner)
            if (_seenSystem != _sim.CurrentSystem.Id)
            {
                _seenSystem = _sim.CurrentSystem.Id;
                float mine = p.HullMax + p.ShieldMax + Fleet.Members(_sim).Sum(m => m.HullMax + m.ShieldMax);
                float hostile = _sim.Ships.Where(Hostile).Sum(s => s.HullMax + s.ShieldMax);
                if (hostile > mine * 3f && _sim.Galaxy.StartSystem != _sim.CurrentSystem.Id) { if (_avoid.Add(_sim.CurrentSystem.Id)) Avoided++; if (MainStory.TargetSystem(_sim) == _sim.CurrentSystem.Id) _storyCooldown = 480f; _travelTo = null; _systemTime = 999; }
            }
            _modeTime += dt; _systemTime += dt;
            if (_storyCooldown > 0) _storyCooldown -= dt;

            // takılma: 60 sn kıpırdamadıysa kipi sıfırla
            if ((p.Position - _lastPos).Length() > 3f) { _lastPos = p.Position; _stuck = 0; }
            else if ((_stuck += dt) > 60f && _sim.DockedStation(p) is null) { _mode = "earn"; _travelTo = null; _stuck = 0; _systemTime = 999; }

            var docked = _sim.DockedStation(p);
            if (docked is not null) Dock(p, docked, r, minute);

            float hull = p.HullHp / MathF.Max(1, p.HullMax);
            var foes = _sim.Ships.Where(s => Hostile(s) && Vector2.Distance(s.Position, p.Position) < 75f)
                .OrderBy(s => Vector2.DistanceSquared(s.Position, p.Position)).ToList();
            var foe = foes.FirstOrDefault();
            if (_broke && Repair.Cost(_sim, p) * 1.2f < _sim.Credits) _broke = false;
            // güç kıyası: yakın düşmanların toplam canı bizim (gemi + filo) canımızın 1,3 katını geçerse kaç
            float ours = p.HullHp + p.Shield + Fleet.Members(_sim).Sum(m => m.HullHp + m.Shield);
            float theirs = _sim.Ships.Where(f => Hostile(f) && Vector2.Distance(f.Position, p.Position) < 110f).Sum(f => f.HullHp + f.Shield);
            if (foe is not null && hull > 0.3f && theirs < ours * 1.3f) { FightTick(p, foe); return; }
            if (foe is not null) { var away = p.Position + Vector2.Normalize(p.Position - foe.Position + new Vector2(0.01f, 0)) * 80f; FlyTo(p, away, 0); return; }
            if (docked is not null && hull < 0.95f && Repair.Cost(_sim, p) > _sim.Credits) { _broke = true; Unrepaired++; }
            if (!_broke && (hull <= 0.3f || (_mode == "repair" && hull < 0.95f)))
            {
                _mode = "repair";
                var st = _sim.NearestStation(p.Position);
                if (st is not null) { FlyTo(p, st.Position, 0.5f); return; }
            }
            if (_mode == "repair") _mode = "earn";

            // teslimat sözleşmesi: hedefe götür
            var del = _sim.Contracts.Where(c => !c.IsTask && !c.IsEscort && p.CargoOf(c.Good) >= c.Amount - 0.001f)
                .OrderBy(c => _sim.Galaxy.Path(_sim.CurrentSystem.Id, c.ToSystem)?.Count ?? 99).FirstOrDefault();
            if (del is not null && (Sellable(p) < 0.5f || p.CargoFree < 0.5f || _systemTime > 120f))
            {
                if (_sim.CurrentSystem.Id != del.ToSystem) { TravelTick(p, del.ToSystem); return; }
                if (_sim.FindStation(del.ToStation) is { } ts) { FlyTo(p, ts.Position, 0.5f); return; }
            }

            // saha sözleşmesi (14.12): yol üstündeki işi yap (bu sistem ya da 1 atlama; ana görev beklemedeyse 2 atlama)
            if (hull > 0.6f && ContractTick(p, dt)) return;

            // ana görev: hedef sistem/nokta (takılırsa 8 dk kazanç, sonra yeniden dene)
            var ms = MainStory.State(_sim, MainStory.MainId);
            int stepIdx = ms?.Step ?? -1;
            if (stepIdx != _lastStoryStep) { _lastStoryStep = stepIdx; _storyStuck = 0; }
            if (MainStory.PendingChoice(_sim) is { } pc)
            {
                var opt = pc.Step.Choice!.FirstOrDefault(o => MainStory.CanChoose(_sim, o));
                if (opt is not null) MainStory.Choose(_sim, pc.Arc.Id, opt.Id);
            }
            if (ms is not null && MainStory.CurrentStep(_sim, ms)?.Alts is { } payAlts)
                for (int i = 0; i < payAlts.Count; i++)
                    if (MainStory.CanPay(_sim, MainStory.MainId, i, out float pr) && _sim.Credits >= pr) { float b = _sim.Credits; MainStory.Pay(_sim, MainStory.MainId, i); Add(r, "ana görev ödemesi", _sim.Credits - b); break; }
            if (ms is not null && _storyCooldown <= 0 && hull > 0.6f)
            {
                int ts = MainStory.TargetSystem(_sim, ms);
                _storyStuck += dt;
                if (_storyStuck > 480f) { _storyCooldown = 480f; _storyStuck = 0; }
                else if (ts >= 0 && ts != _sim.CurrentSystem.Id) { TravelTick(p, ts); return; }
                else if (MainStory.Target(_sim) is { } tp && NeedsSiteVisit(ms))
                {
                    FlyTo(p, tp, 2f);
                    if (Vector2.Distance(tp, p.Position) < 12f) p.Control.Scan = true;
                    return;
                }
            }

            if (Extra is not null && Extra(p, dt)) return;

            // keşif: 6 dk sonra komşu sisteme geç (ziyaret edilmemiş öncelikli)
            bool noBuyer = Sellable(p) >= 1f && p.Cargo.Where(kv => kv.Value >= 1f).All(kv => _sim.Stations.All(x => x.Entry(kv.Key) is null));
            if (noBuyer) _systemTime = MathF.Max(_systemTime, 999f);
            bool bountyHere = _sim.Contracts.Any(c => c.IsBounty && !c.BountyDone && c.ToSystem == _sim.CurrentSystem.Id);
            if (_systemTime > (bountyHere ? 900f : 360f) && (Sellable(p) < 1f || noBuyer))
            {
                _travelTo ??= _sim.Galaxy.Neighbors(_sim.CurrentSystem.Id).OrderBy(n => _avoid.Contains(n) ? 2 : _sim.Galaxy[n].Visited ? 1 : 0).ThenBy(n => n).FirstOrDefault();
                TravelTick(p, _travelTo.Value);
                return;
            }

            // yeni sistemde bir kez tara (araştırma puanı + harita)
            if (!_sim.CurrentSystem.Scanned && p.Velocity.Length() < 1f && _modeTime > 2f && _scanTries < 1200)
            {
                _scanTries++;
                p.Control.Scan = true;
                p.Control.Thrust = 0;
                return;
            }

            EarnTick(p, dt);
        }

        // ---- saha sözleşmeleri: av, baskın, haritalama, sinyal, kurtarma (enkaz toplama), keşif (gezegen taraması), konvoy (v0.72).
        private readonly Dictionary<string, float> _jobTime = new();
        /// <summary>Sözleşme sayımı: "tür:alındı", "tür:bitti", "tür:bırakıldı", "tür:kazanç" (rapor tablosu).</summary>
        public readonly Dictionary<string, float> Jobs = new();
        private void Job(Contract c, string what, float v = 1) { string k = (c.Kind.Length == 0 ? "delivery" : c.Kind) + ":" + what; Jobs[k] = Jobs.GetValueOrDefault(k) + v; }
        public int JobsDropped;

        /// <summary>UZAY_OLDBOT=1: v0.72 öncesi bot (kurtarma, keşif, konvoy oynamaz); kural değişikliğini bot değişikliğinden ayırmak için.</summary>
        private static readonly bool OldBot = Environment.GetEnvironmentVariable("UZAY_OLDBOT") == "1";
        private static bool Playable(Contract c) => c.IsBounty || c.Kind is Contracts.Raid or Contracts.Chart or Contracts.SignalJob || !OldBot && (c.IsSurvey || c.Kind == Contracts.Salvage);

        private bool ContractTick(Ship p, float dt)
        {
            int here = _sim.CurrentSystem.Id;
            // biten iş: bu sistemde istasyon varsa ödülü al
            if (_sim.Contracts.Any(c => c.IsTask && c.BountyDone) && _sim.DockedStation(p) is null && _sim.NearestStation(p.Position) is { } claim)
            { FlyTo(p, claim.Position, 0.5f); return true; }
            // bayat iş: hedefi kaçınılan sistemde, 3 atlamadan uzak ya da 15 dakikadır bitmemiş → bırak (pano dolu kalmasın)
            foreach (var c in _sim.Contracts.Where(c => !c.BountyDone && !c.IsEscort).ToList())
            {
                float age = _jobAge[c.Id] = _jobAge.GetValueOrDefault(c.Id) + dt;
                bool far = c.IsTask && c.ToSystem != here && (_sim.Galaxy.Path(here, c.ToSystem)?.Count ?? 99) > 3;
                if (age > 900f || (c.IsTask && _avoid.Contains(c.ToSystem)) || (far && age > 240f)) { Job(c, age > 900f ? "neden:bayat" : far ? "neden:uzak" : "neden:tehlikeli"); Contracts.Abandon(_sim, c); JobsDropped++; Job(c, "bırakıldı"); }
            }
            // konvoy: yük gemisinin yanında kal (pusu yakın düşman kuralıyla karşılanır); varınca ödül kendiliğinden ödenir
            if (_sim.Contracts.FirstOrDefault(c => c.IsEscort) is { } esc)
            {
                if (!_escortSeen.Contains(esc.Id)) { _escortSeen.Add(esc.Id); _escortOpen = esc; }
                if (_sim.FindShip(esc.EscortShip) is { Destroyed: false } convoy) { FlyTo(p, convoy.Position, 14f); return true; }
            }
            bool storyIdle = _storyCooldown > 0 || MainStory.State(_sim, MainStory.MainId) is not { Done: false };
            Contract? job = null; int best = 99;
            foreach (var c in _sim.Contracts)
            {
                if (!Playable(c) || c.BountyDone || _avoid.Contains(c.ToSystem)) continue;
                int d = c.ToSystem == here ? 0 : (_sim.Galaxy.Path(here, c.ToSystem)?.Count ?? 99);
                if (d > 2 || d >= best) continue;
                job = c; best = d;
            }
            // elde iş azsa sisteme girişte bir kez pano kontrolü (insan oyuncu limana uğrayıp işlere bakar)
            if (job is null || best > 0)
            {
                if (_boardSys != here && _sim.Contracts.Count(c => !c.BountyDone) < 2 && _sim.NearestStation(p.Position) is { } board)
                { FlyTo(p, board.Position, 0.5f); return true; }
            }
            if (job is null) return false;
            if (best > 0) { TravelTick(p, job.ToSystem); return true; }
            // sistemde iş başına en çok 8 dk; olmazsa bırak (insan oyuncu da bırakır)
            float spent = _jobTime[job.Id] = _jobTime.GetValueOrDefault(job.Id) + dt;
            if (spent > 480f) { Job(job, "neden:8dk"); Contracts.Abandon(_sim, job); JobsDropped++; Job(job, "bırakıldı"); return false; }
            var sys = _sim.CurrentSystem;
            Vector2? goal = null;
            if (job.Kind == Contracts.Chart) goal = SystemTraits.Unseen(_sim, sys).Select(l => (Vector2?)l.Pos).FirstOrDefault();
            else if (job.IsSurvey)
            {
                // keşif: en yakın taranmamış gezegene git, yanında durup tara
                int pi = Enumerable.Range(0, sys.Planets.Count).Where(i => !Surveys.Done(_sim, sys.Id, i))
                    .OrderBy(i => Vector2.DistanceSquared(Surveys.PlanetPos(sys, sys.Planets[i]), p.Position)).DefaultIfEmpty(-1).First();
                if (pi >= 0)
                {
                    var pl = sys.Planets[pi]; var pp = Surveys.PlanetPos(sys, pl);
                    var edge = pp + Vector2.Normalize(p.Position - pp + new Vector2(0.01f, 0)) * (pl.Size + Surveys.Reach * 0.5f);
                    if (Vector2.Distance(pp, p.Position) < pl.Size + Surveys.Reach * 0.9f) { p.Control.Thrust = 0; p.Control.Scan = true; return true; }
                    goal = edge;
                }
            }
            else if (job.Kind == Contracts.Salvage)
            {
                // kurtarma: açık görülecek yerin enkazlarını topla (yakından geçince alınır); enkazı olmayan yer (çatışma) noktasına gidilir
                var ids = _sim.Mech.SightWrecks.Values.SelectMany(v => v).ToHashSet();
                goal = sys.Wrecks.Where(w => ids.Contains(w.Id)).OrderBy(w => Vector2.DistanceSquared(w.Position, p.Position)).Select(w => (Vector2?)w.Position).FirstOrDefault()
                    ?? Sights.Open(_sim, sys).Select(x => (Vector2?)x.Pos).FirstOrDefault();
                if (goal is { } sg) { FlyTo(p, sg, 1f); return true; }
            }
            else if (job.Kind == Contracts.SignalJob)
            {
                var sig = Signals.Of(_sim, sys).FirstOrDefault(x => !x.Done);
                if (sig is not null)
                {
                    goal = new Vector2(sig.X, sig.Y);
                    if (!sig.Found && Vector2.Distance(goal.Value, p.Position) < Signals.Range(p) * 0.8f) Signals.Ping(_sim);
                }
            }
            else
            {
                // av/baskın: en küçük açık kampa git (dövüş yakın düşman mantığıyla başlar)
                var camp = Camps.Active(_sim, sys).OrderBy(c => c.Size).FirstOrDefault();
                var foeNear = _sim.Ships.Where(Hostile).OrderBy(x => Vector2.DistanceSquared(x.Position, p.Position)).FirstOrDefault();
                goal = foeNear?.Position ?? camp?.Pos;
            }
            if (goal is null) { Job(job, "neden:hedef yok"); Contracts.Abandon(_sim, job); JobsDropped++; Job(job, "bırakıldı"); return false; }
            FlyTo(p, goal.Value, job.Kind == Contracts.SignalJob ? 4f : 10f);
            return true;
        }

        private int _boardSys = -1;
        private readonly HashSet<string> _escortSeen = new();
        private Contract? _escortOpen;
        private readonly Dictionary<string, float> _jobAge = new();
        private int _scanTries;
        private bool _broke;
        private int _sellLog;
        public int Unrepaired;

        private float Sellable(Ship p) => p.CargoUsed - _sim.Contracts.Where(c => !c.IsTask && !c.IsEscort).Sum(c => MathF.Min(c.Amount, p.CargoOf(c.Good)));

        private bool NeedsSiteVisit(ArcState ms) =>
            MainStory.CurrentStep(_sim, ms) is { } st && (st.Alts?.Any(a => a.Type is "site" or "reach" or "dock" or "deliver" or "lore" or "lore_read" or "awake" or "stage") ?? false);

        private void FightTick(Ship p, Ship foe)
        {
            p.Control.TargetId = foe.Id;
            p.CurrentTargetId = foe.Id;
            float d = Vector2.Distance(foe.Position, p.Position);
            p.Control.TargetAngle = CombatModel.LeadAngle(p.Position, p.Velocity, foe, p.MainProjectileSpeed);
            p.Control.Fire = true;
            p.Control.Thrust = d > 35f ? 0.6f : d < 18f ? -0.4f : 0.1f;
            p.Control.Strafe = 0.4f;
        }

        internal void TravelTick(Ship p, int target)
        {
            var path = _sim.Galaxy.Path(_sim.CurrentSystem.Id, target);
            if (path is null || path.Count == 0) { _travelTo = null; return; }
            // iki kez düştüğümüz sistemden geçen yola girme (insan oyuncu da gemisini güçlendirmeden aynı geçide üçüncü kez dalmaz)
            if (_diedIn.GetValueOrDefault(path[0]) >= 2 && path[0] != _sim.Galaxy.StartSystem) { _travelTo = null; _storyCooldown = MathF.Max(_storyCooldown, 480f); DeadEnds++; EarnTick(p, 1f / 60f); return; }
            var gate = _sim.CurrentSystem.Gates.FirstOrDefault(g => g.ToSystem == path[0]);
            if (gate is null) { _travelTo = null; return; }
            FlyTo(p, gate.Position, 0f);
            if (_sim.CanUseGate(p, gate) && _sim.Jump(gate))
            {
                _systemTime = 0; _modeTime = 0; _scanTries = 0;
                if (_travelTo == _sim.CurrentSystem.Id) _travelTo = null;
            }
        }

        private void EarnTick(Ship p, float dt)
        {
            if (p.CargoFree < 0.5f || (_mode == "sell" && Sellable(p) >= 1f))
            {
                _mode = "sell";
                var held = _sim.Contracts.Where(c => !c.IsTask && !c.IsEscort).Select(c => c.Good).ToHashSet();
                var main = p.Cargo.Where(kv => kv.Value > 0.5f && !held.Contains(kv.Key)).OrderByDescending(kv => kv.Value).Select(kv => kv.Key).FirstOrDefault();
                var st = _sim.Stations.Where(x => main is null || x.Entry(main) is not null)
                    .OrderByDescending(x => main is null ? 0 : Economy.SellPrice(_sim, x, main))
                    .FirstOrDefault() ?? _sim.NearestStation(p.Position);
                if (st is not null) FlyTo(p, st.Position, 0.5f);
                return;
            }
            _mode = "earn";
            // tedarik sözleşmesi varsa önce istenen cevher
            var wanted = _sim.Contracts.Where(c => c.IsSupply && c.ToSystem == _sim.CurrentSystem.Id && p.CargoOf(c.Good) < c.Amount).Select(c => c.Good).ToHashSet();
            var rock = _sim.Asteroids.Where(a => a.Amount > 0).OrderBy(a => wanted.Contains(a.Good) ? 0 : 1).ThenBy(a => Vector2.DistanceSquared(a.Position, p.Position)).FirstOrDefault();
            if (rock is null) { _systemTime = 999; var st = _sim.NearestStation(p.Position); if (st is not null) FlyTo(p, st.Position, 0.5f); return; }
            if (Vector2.Distance(rock.Position, p.Position) > rock.Radius + 7f) { FlyTo(p, rock.Position, rock.Radius + 4f); return; }
            p.Control.Thrust = p.Velocity.Length() > 1f ? -0.5f : 0;
            p.Control.TargetAngle = MathF.Atan2(rock.Position.Y - p.Position.Y, rock.Position.X - p.Position.X);
            p.Control.Mine = true;
        }

        private float _dockTimer;

        private Result? _r;
        private void Book(string key, Action act)
        {
            float b = _sim.Credits; act(); float d = _sim.Credits - b;
            if (d != 0 && _r is not null) Add(_r, key, d);
        }

        private void Dock(Ship p, Station st, Result r, float minute)
        {
            _r = r;
            if (_boardSys != _sim.CurrentSystem.Id)
            {
                Jobs["liman"] = Jobs.GetValueOrDefault("liman") + 1;
                foreach (var o in Contracts.Offers(_sim, st)) Job(o, "görüldü");
                if (_sim.Contracts.Count >= Contracts.ActiveLimit(_sim)) Jobs["liman:dolu"] = Jobs.GetValueOrDefault("liman:dolu") + 1;
            }
            _boardSys = _sim.CurrentSystem.Id;
            _dockTimer += 1f / 60;
            if (_dockTimer < 0.5f) return;
            _dockTimer = 0;
            // sat (sözleşme malı hariç)
            foreach (var (good, amt) in p.Cargo.ToList())
            {
                float keep = _sim.Contracts.Where(c => !c.IsTask && c.Good == good).Sum(c => c.Amount);
                int n = (int)MathF.Floor(amt - keep + 0.001f);
                if (n > 0 && st.Entry(good) is not null) Book("satış", () => { var tr = Economy.Sell(_sim, p, st, good, n); if (Verbose && tr != TradeResult.Ok) Console.WriteLine($"    satış {good} x{n} @ {st.Id}: {tr}"); });
                else if (n > 0 && Verbose && _sellLog++ % 20 == 0) Console.WriteLine($"    {st.Id} {good} almıyor");
            }
            if (_mode == "sell" && Sellable(p) < 1f) _mode = "earn";
            foreach (var c in _sim.Contracts.ToList())
            {
                if (!Contracts.CanDeliver(_sim, p, c)) continue;
                if (c.IsSupply)
                {
                    // tedarik: malın pazar değeri "satış", yalnız üstü "sözleşme" sayılır (pay şişmesin)
                    float market = MathF.Min(c.Reward, Economy.SellPrice(_sim, st, c.Good) * c.Amount), b0 = _sim.Credits;
                    if (Contracts.Deliver(_sim, p, c) == ContractResult.Ok) { Add(r, "satış", market); Add(r, "sözleşme", _sim.Credits - b0 - market); Job(c, "bitti"); Job(c, "kazanç", _sim.Credits - b0 - market); }
                }
                else { float b1 = _sim.Credits; Book("sözleşme", () => Contracts.Deliver(_sim, p, c)); if (_sim.Credits != b1) { Job(c, "bitti"); Job(c, "kazanç", _sim.Credits - b1 - c.Deposit); } }
            }
            // başka sistemde kalmış, malı toplanmamış tedarik işini bırak
            foreach (var c in _sim.Contracts.Where(c => c.IsSupply && c.ToSystem != _sim.CurrentSystem.Id).ToList()) { Contracts.Abandon(_sim, c); Job(c, "bırakıldı"); }
            if (p.HullHp < p.HullMax - 0.5f) Book("onarım", () => Repair.Apply(_sim, p, st));
            foreach (var f in Fleet.Members(_sim).ToList()) if (f.HullHp < f.HullMax - 0.5f) Book("onarım", () => Repair.Apply(_sim, f, st));
            Book("mühimmat", () => Resupply.Apply(_sim, p, st));
            if (_sim.WagesOwed > 0) Book("maaş/bakım/ceza (−)", () => Crew.PayWages(_sim));
            // sözleşme: yakın teslimat ve av işleri
            // insan oyuncu gibi: oynayabildiği işleri sınır dolana kadar alır (en çok 2 teslimat, 1 tedarik)
            var ores = _sim.Asteroids.Where(a => a.Amount > 0).Select(a => a.Good).ToHashSet();
            for (int k = 0; k < 4 && _sim.Contracts.Count < Contracts.ActiveLimit(_sim); k++)
            {
                var offer = Contracts.Offers(_sim, st)
                    .Where(c => !_avoid.Contains(c.ToSystem) && (
                        c.IsTask ? Playable(c) && c.Jumps <= 2 && !_avoid.Contains(c.ToSystem)
                            && !((c.IsSurvey || c.Kind == Contracts.Salvage) && (c.Jumps > 1 || _sim.Contracts.Any(x => x.Kind == c.Kind))) // keşif/kurtarma: yakın ve türünden tek iş
                            && (c.IsSurvey || c.Kind is Contracts.Chart or Contracts.SignalJob or Contracts.Salvage || QuestLog.DangerOf(_sim, c.ToSystem) <= 1)
                        : c.IsSupply ? ores.Contains(c.Good) && p.CargoCapacity >= c.Amount && !_sim.Contracts.Any(x => x.IsSupply)
                        : c.IsEscort ? !OldBot && !_sim.Contracts.Any(x => x.IsEscort) && p.HullMax + p.ShieldMax + Fleet.Members(_sim).Sum(m => m.HullMax + m.ShieldMax) >= 70f * c.Kills
                        : c.Jumps <= 2 && c.Deposit < _sim.Credits * 0.4f && p.CargoFree >= c.Amount && _sim.Contracts.Count(x => !x.IsTask && !x.IsEscort && !x.IsSupply) < 2))
                    .OrderByDescending(c => c.Reward / (1f + c.Jumps)).FirstOrDefault();
                if (offer is null) break;
                int n0 = _sim.Contracts.Count;
                Book("teminat", () => Contracts.Accept(_sim, p, st, offer));
                if (_sim.Contracts.Count > n0) Job(offer, "alındı"); else break;
            }
            // araştırma: en ucuz açık teknolojiyi öğren; parayla yatırım (kenarda 3 yatırım bedeli kalsın)
            for (int k = 0; k < 3; k++)
            {
                var t = Research.Techs.Where(t => Research.Available(_sim, t)).OrderBy(t => ResearchQueue.Cost(_sim, t)).FirstOrDefault();
                if (t is null || ResearchQueue.Cost(_sim, t) > Research.Points(_sim)) break;
                if (Research.Learn(_sim, t.Id) == TradeResult.Ok) r.Learned.Add((minute, t.Id)); else break;
            }
            // ana görev ödeme yolu varsa parası biriktirilir
            float reserve = 0;
            if (MainStory.State(_sim, MainStory.MainId) is { } msr && MainStory.CurrentStep(_sim, msr)?.Alts is { } ra)
                reserve = ra.Where(a => a.Type == "pay").Select(a => a.Amount * _sim.Difficulty.Income).DefaultIfEmpty(0).Max();
            // filo: kilidi açık, en çok DPS/fiyat veren savaş gemisi; kenarda 1500 + fiyatın yarısı kalsın
            var buy = _sim.ShipyardDesigns.Where(d => !Research.DesignLocked(_sim, d) && TaskGroups.Dps(d) > 0 && Fleet.HasRoom(_sim, d))
                .OrderByDescending(d => TaskGroups.Dps(d) / MathF.Max(1, Fleet.Price(d))).FirstOrDefault();
            if (buy is not null && _sim.Credits > Fleet.Price(buy) * 1.5f + 1500 + reserve) Book("filo gemisi", () => { if (Fleet.Buy(_sim, p, st, buy) == TradeResult.Ok) Bought++; });
            float price = Research.InvestPrice(_sim);
            float saveFor = buy is not null ? Fleet.Price(buy) * 1.5f + 1500 : 0;
            if (_sim.Credits > MathF.Max(price * 3 + 600, saveFor * 0.5f + price) + reserve) Book("araştırma yatırımı", () => { if (Research.Invest(_sim, p) == TradeResult.Ok) Invested += price; });
        }
    }

    /// <summary>Büyük savaş ölçümü: armada + savunma + oyuncu filosu, savaş süresi ve simülasyon maliyeti.</summary>
    public static string Battles(string data, GameCatalog cat, FlightSettings flight, CombatSettings combat, GalaxyDef gdef, EconomyDef eco, Func<string, ShipDesign?> design)
    {
        var sb = new StringBuilder();
        sb.AppendLine("## 18. Büyük savaş ölçümü (armada + cumhuriyet savunması)");
        sb.AppendLine();
        sb.AppendLine($"Üreten: `--measure-battles` ({DateTime.Now:yyyy-MM-dd HH:mm}, {Environment.ProcessorCount} çekirdekli bulut makinesi, tek iş parçacığı, 60 Hz). Armada BigBattle.LaunchArmada ile kurulur; oyuncu amiral gemisi (3. çağ ağır kruvazör, 4-5. çağ zırhlı) + 12 gemilik filo.");
        sb.AppendLine("Savaş, bir tarafın savaşabilir gemisi kalmayınca ya da 20 dk dolunca biter. Yalnız simülasyon; çizim maliyeti oyunda F3 ile görülür (bulutta GPU yok, FPS ölçülemedi).");
        sb.AppendLine();
        sb.AppendLine("| Çağ | Armada (dalgalar) | Savunma (ilk dalga) | Sahada en çok gemi | Savaşa giren toplam | Süre | Kazanan | Ort. ms/adım | %95 ms | En kötü ms | En çok mermi |");
        sb.AppendLine("|---:|---|---:|---:|---:|---:|---|---:|---:|---:|---:|");
        foreach (int era in new[] { 3, 4, 5 })
        {
            var sim = NewGame(data, cat, flight, combat, gdef, eco, design, 42, 40, startStory: false);
            sim.Mech.ResearchAll = true;
            sim.TrafficEnabled = false; sim.EventsEnabled = false;
            var p0 = sim.PlayerShip!;
            var flagship = design(era >= 4 ? "battleship" : "heavy_cruiser")!;
            var p = sim.Spawn(flagship, p0.Position, 0, 0);
            sim.Remove(p0);
            sim.PlayerShipId = p.Id;
            var escorts = sim.ShipyardDesigns.Where(d => d.Parts.Any(x => x.Def.IsGun) && d.Hull.SizeClass is 1 or 2).ToList();
            for (int i = 0; i < 12 && escorts.Count > 0; i++) Fleet.Add(sim, escorts[i % escorts.Count], p.Position + new Vector2(-10 - 6 * (i % 4), 8 * (i / 4) - 8), "");
            var pir = BigBattle.LaunchArmada(sim, era);
            sim.Mech.Armada = new ArmadaState(sim.CurrentSystem.Id, 0, era, true, pir);
            if (Environment.GetEnvironmentVariable("UZAY_NODEF") == "1") { foreach (var x in sim.Ships.Where(x => x.Ai is AiKind.Patrol or AiKind.Wingman).ToList()) sim.Remove(x); }
            int peak = 0;
            var seen = new HashSet<int>();
            int defenders = sim.Ships.Count(x => x.Ai == AiKind.Patrol && !x.Destroyed);
            int total = sim.Ships.Count(x => !x.Destroyed);
            sim.PiratesEnabled = true;
            var times = new List<double>();
            int maxProj = 0; double t = 0;
            var sw = new System.Diagnostics.Stopwatch();
            string winner = "süre doldu";
            while (t < 1200)
            {
                if (sim.PlayerShip is { } pp) { pp.Control = default; pp.Control.Fire = true; }
                sw.Restart(); sim.Update(1.0 / 60); sw.Stop();
                times.Add(sw.Elapsed.TotalMilliseconds);
                maxProj = Math.Max(maxProj, sim.Projectiles.Count);
                t += 1.0 / 60;
                var (fr, fo) = BigBattle.Sides(sim);
                if (Verbose && (int)(t * 60) % 300 == 0) Console.WriteLine($"  t {t:0} dost {fr} düşman {fo} oyuncu {(sim.PlayerShip is null ? "yok" : sim.PlayerShip.HullHp.ToString("0"))} filo {Fleet.Count(sim)} devriye {sim.Ships.Count(x => x.Ai == AiKind.Patrol && !x.Destroyed)} mermi {sim.Projectiles.Count} armada ölü {pir.Count(id => sim.FindShip(id) is not { Destroyed: false })} kaçan {pir.Count(id => sim.FindShip(id) is { Destroyed: false, Intent: Intent.Flee })} çekilen {pir.Count(id => sim.FindShip(id) is { Destroyed: false, Intent: Intent.Withdraw })} dalga {sim.Mech.Big?.Wave} zaman {sim.Mech.Big?.Timer:0} armada? {sim.Mech.Armada is not null} korsan-ort-mesafe {(sim.Ships.Where(x => x.Ai == AiKind.Pirate && !x.Destroyed).Select(x => Vector2.Distance(x.Position, sim.PlayerShip?.Position ?? Vector2.Zero)).DefaultIfEmpty(0).Average()):0}");
                peak = Math.Max(peak, sim.Ships.Count(x => !x.Destroyed && x.Ai != AiKind.Nest));
                foreach (var x in sim.Ships) if (x.Ai is AiKind.Pirate or AiKind.Patrol or AiKind.Wingman) seen.Add(x.Id);
                if (sim.Mech.Armada?.Ships is { } cur) pir = cur;
                if (sim.Mech.Armada is null) { winner = "savunma"; break; }
                if (fr == 0) { winner = "armada"; break; }
            }
            times.Sort();
            sb.AppendLine(string.Format(Inv, "| {0} | {1} ({10}) | {2} | {11} | {3} | {4:0.0} dk | {5} | {6:0.00} | {7:0.00} | {8:0.00} | {9} |", era, BigBattle.ArmadaSize(era), defenders, seen.Count, t / 60, winner,
                times.Average(), times[(int)(times.Count * 0.95)], times[^1], maxProj, string.Join("+", BigBattle.Waves(era)), peak));
            Console.WriteLine($"çağ {era}: {total} gemi, {t / 60:0.0} dk, {winner}, ort {times.Average():0.00} ms");
        }
        return sb.ToString();
    }

    /// <summary>Simetrik deneme: aynı tasarım, n'e n, korsan YZ'si devriye YZ'sine karşı (savaş dengesizliği teşhisi).</summary>
    public static string Duel(string data, GameCatalog cat, FlightSettings flight, CombatSettings combat, GalaxyDef gdef, EconomyDef eco, Func<string, ShipDesign?> design, string shipId, int n)
    {
        var sim = NewGame(data, cat, flight, combat, gdef, eco, design, 42, 40, startStory: false);
        sim.TrafficEnabled = false; sim.EventsEnabled = false;
        var d = design(shipId)!;
        var p = sim.PlayerShip!;
        p.Teleport(p.Position + new Vector2(0, 600), 0);
        var c = p.Position + new Vector2(0, -600);
        foreach (var (pos, i) in BigBattle.Rows(c + new Vector2(-80, 0), 0, n)) { var s = sim.Spawn(d, pos, 0, 1, AiKind.Pirate); }
        foreach (var (pos, i) in BigBattle.Rows(c + new Vector2(80, 0), MathF.PI, n)) { var s = sim.Spawn(d, pos, MathF.PI, 0, AiKind.Patrol); s.PatrolLife = 9999; }
        double t = 0;
        while (t < 300)
        {
            sim.Update(1.0 / 60); t += 1.0 / 60;
            int a = sim.Ships.Count(x => x.Ai == AiKind.Pirate && !x.Destroyed), b = sim.Ships.Count(x => x.Ai == AiKind.Patrol && !x.Destroyed);
            if (a == 0 || b == 0) return $"{shipId} {n}v{n}: {t:0} sn, korsan kalan {a}, devriye kalan {b}";
        }
        return $"{shipId} {n}v{n}: süre doldu, korsan {sim.Ships.Count(x => x.Ai == AiKind.Pirate && !x.Destroyed)}, devriye {sim.Ships.Count(x => x.Ai == AiKind.Patrol && !x.Destroyed)}";
    }

    public static int Main(string[] args, string root, string data, GameCatalog cat, FlightSettings flight, CombatSettings combat, GalaxyDef gdef, EconomyDef eco,
        Func<string, ShipDesign?> design)
    {
        if (args.Contains("--duel"))
        {
            foreach (var id in new[] { "pirate_raider", "light_scout", "corvette", "heavy_frigate" })
                if (design(id) is not null) foreach (int n in new[] { 10, 30 }) Console.WriteLine(Duel(data, cat, flight, combat, gdef, eco, design, id, n));
            return 0;
        }
        if (args.Contains("--battles"))
        {
            Verbose = args.Contains("--verbose");
            string bt = Battles(data, cat, flight, combat, gdef, eco, design);
            File.WriteAllText(Path.Combine(root, "docs", "denge-savas.md"), "# Uzay: büyük savaş ölçümü\n\n" + bt);
            string rp = Path.Combine(root, "docs", "denge-raporu.md");
            if (File.Exists(rp)) File.WriteAllText(rp, Upsert(File.ReadAllText(rp), "## 18. ", bt));
            Console.WriteLine(bt);
            return 0;
        }
        DesignOf = design;
        int minutes = args.Length > 1 ? int.Parse(args[1], Inv) : 120;
        var seeds = args.Length > 2 ? args[2].Split(',').Select(x => int.Parse(x, Inv)).ToArray() : new[] { 42, 7, 1234 };
        Verbose = args.Contains("--verbose");
        int systems = args.Length > 3 && int.TryParse(args[3], out _) ? int.Parse(args[3], Inv) : 200;
        var runs = new List<Result>();
        foreach (int seed in seeds)
        {
            var sim = NewGame(data, cat, flight, combat, gdef, eco, design, seed, systems, startStory: !args.Contains("--no-story"));
            var r = Play(sim, seed, minutes);
            Console.WriteLine($"seed {seed}: {r.SimSeconds:0} sn, kredi {r.Samples[^1].Credits:0}, çağ {r.Samples[^1].Era}, teknoloji {r.Samples[^1].Techs}, filo {r.Samples[^1].Fleet}, savaş {r.Fights.Count}, hikâye {r.StoryOn}/{r.StoryStepId}");
            runs.Add(r);
        }
        string text = Report(runs, minutes, systems);
        string outFile = Path.Combine(root, "docs", "denge-olcum.md");
        File.WriteAllText(outFile, "# Uzay: ölçüm turu\n\n" + text);
        // denge raporuna bölüm 17 olarak yerleştir (varsa değiştir)
        string rep = Path.Combine(root, "docs", "denge-raporu.md");
        if (File.Exists(rep))
        {
            int k = text.IndexOf("## 19. ", StringComparison.Ordinal);
            string all = Upsert(File.ReadAllText(rep), "## 17. ", text[..k]);
            File.WriteAllText(rep, Upsert(all, "## 19. ", text[k..]));
        }
        Console.WriteLine(text);
        return 0;
    }

    // ------------------------------------------------------------------ rapor

    public static Func<string, ShipDesign?>? DesignOf;

    /// <summary>Rapordaki bölümü (başlık önekiyle) değiştir; yoksa sona ekle, numara sırasını korur.</summary>
    public static string Upsert(string all, string head, string text)
    {
        text = text.TrimEnd() + "\n\n";
        int i = all.IndexOf("\n" + head, StringComparison.Ordinal);
        if (i >= 0)
        {
            int j = all.IndexOf("\n## ", i + 5, StringComparison.Ordinal);
            return all[..(i + 1)] + text + (j >= 0 ? all[(j + 1)..] : "");
        }
        // sırayla: kendinden büyük ilk bölümün önüne
        int me = int.Parse(head[3..].TrimEnd('.', ' '), Inv);
        foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(all, @"\n## (\d+)\. "))
            if (int.Parse(m.Groups[1].Value, Inv) > me) return all[..(m.Index + 1)] + text + all[(m.Index + 1)..];
        return all.TrimEnd() + "\n\n" + text;
    }

    /// <summary>
    /// Filo büyüklüğü takvimi (kullanıcı 14.12: "200 gemiye ulaşmak çok zor olmalı"): N gemiye kaç saatte ulaşılır.
    /// Saatlik harcanabilir para ölçümden (kasa artışı + filoya ve araştırmaya harcanan), bakım Upkeep × Command.UpkeepScale.
    /// Tüm parayı gemiye verir; tayfa maaşı, onarım ve kayıp yok (iyimser).
    /// </summary>
    public static string FleetScale(float spendable)
    {
        var sb = new StringBuilder();
        sb.AppendLine("## 19. Filo büyüklüğü takvimi");
        sb.AppendLine();
        sb.AppendLine("Kullanıcı kararı (14.12): motor 200+ gemiyi kaldırır, ama oyuncunun tek başına 200 gemiye ulaşması çok zor olmalı.");
        sb.AppendLine("Komuta puanı en çok: taban 12, kaptan seviyesi 2×4, araştırma 2×4, komuta doktrini 4×4, filo komutanı 10, 4 grup komutanı 20, kendi cumhuriyeti 16 = 90; sonrası tersaneli her üs +4.");
        sb.AppendLine("Gemi başı bakım 30 gemiden sonra artar (90 gemide 2 kat, 200 gemide 3,8 kat). Hesap iyimser: tüm para gemiye gider, kayıp ve onarım yok.");
        sb.AppendLine();
        float hourDays = 3600f / Crew.DaySeconds;
        foreach (var (id, income, label) in new[] { ("interceptor", spendable, "ölçülen erken oyun geliri"), ("interceptor", spendable * 5, "geç oyun geliri (TAHMİN: ölçülenin 5 katı)"), ("heavy_frigate", spendable * 5, "geç oyun geliri (TAHMİN), orta gemi") })
        {
            if (DesignOf?.Invoke(id) is not { } d) continue;
            float price = Fleet.Price(d), per = Upkeep.PerShip(d); int pts = Fleet.Points(d);
            sb.AppendLine(string.Format(Inv, "{0} ({1:0} ¢, günlük bakım {2:0} ¢, {3} komuta puanı), {4}: saatte {5:0} ¢", id, price, per, pts, label, income));
            sb.AppendLine();
            sb.AppendLine("| Gemi | Gerekli komuta puanı | Saatlik bakım | Ulaşma süresi |");
            sb.AppendLine("|---:|---:|---:|---|");
            foreach (int n in new[] { 10, 30, 60, 100, 150, 200 })
            {
                float up = n * per * Command.UpkeepScale(n) * hourDays;
                // saat saat: gelir − o anki filo bakımı ile gemi al
                float money = 0, t = 0; int have = 0;
                while (have < n && t < 1000)
                {
                    money += income - have * per * Command.UpkeepScale(have) * hourDays; t += 1;
                    if (money < -income * 2) break;
                    while (have < n && money >= price) { money -= price; have++; }
                }
                string when = have >= n ? string.Format(Inv, "{0:0} saat", t) : "ulaşılamaz (bakım geliri aşar)";
                string capNote = n * pts <= 90 ? "" : string.Format(Inv, " + {0} tersaneli üs", (int)MathF.Ceiling((n * pts - 90) / (float)Command.YardBasePoints));
                sb.AppendLine(string.Format(Inv, "| {0} | {1}{2} | {3:0} ¢ | {4} |", n, n * pts, capNote, up, when));
            }
            sb.AppendLine();
            sb.AppendLine(string.Format(Inv, "200 gemiyi yalnız ayakta tutmak saatte {0:0} ¢ gelir ister (ölçülen erken oyun gelirinin {1:0.0} katı).",
                200 * per * Command.UpkeepScale(200) * hourDays, 200 * per * Command.UpkeepScale(200) * hourDays / MathF.Max(1, spendable)));
            sb.AppendLine();
        }
        return sb.ToString();
    }

    public static string Report(List<Result> runs, int minutes, int systems)
    {
        var sb = new StringBuilder();
        sb.AppendLine("## 17. Ölçüm turu: ilk saatler (ölçüm oyuncusu)");
        sb.AppendLine();
        sb.AppendLine($"Üreten: `dotnet run -c Release --project tools/Uzay.Balance -- --measure {minutes}` ({DateTime.Now:yyyy-MM-dd HH:mm}). {runs.Count} oyun, seed {string.Join(", ", runs.Select(x => x.Seed))}, {systems} sistem, Normal zorluk, 60 Hz.");
        sb.AppendLine("Oyuncu kurallı bir yapay zekâ: kazar ve en iyi fiyata satar, yakın teslimat ve av sözleşmesi alır, 75 birimdeki korsanla dövüşür (gövde %30 altında kaçar),");
        sb.AppendLine("ana görevin hedef sistemine ve noktasına gider (bir adımda 8 dk takılırsa 8 dk kazanca döner), seçimlerde ilk uygun seçeneği alır, yeni sistemi tarar,");
        sb.AppendLine("6 dk sonra komşu sisteme geçer (düşman gücü kendisinin 3 katını aşan sistemden hemen geri döner), istasyonda onarır, maaş öder, en ucuz açık teknolojiyi öğrenir, kenarda para varsa araştırmaya yatırır ve filo gemisi alır.");
        sb.AppendLine("Gemi yükseltmesi, doktrin ağı, subay, üs, koloni, anomali ve kadim yer okuması YAPMAZ. Sayılar insan hissi değil, kuralların izin verdiği tempo.");
        sb.AppendLine();
        sb.AppendLine("Ortalama (tüm oyunlar), 15 dakikada bir:");
        sb.AppendLine();
        sb.AppendLine("| Dakika | Kredi | Kredi + filo değeri | Araştırma puanı (toplam) | Teknoloji | Çağ | Filo gemisi | Komuta puanı | Leş | Kayıp | Sistem | Sözleşme | Ana görev adımı |");
        sb.AppendLine("|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|---:|");
        foreach (int m in Enumerable.Range(0, minutes / 15 + 1).Select(i => i * 15).Append(minutes).Distinct())
        {
            var s = runs.Select(x => x.Samples.FirstOrDefault(y => y.Minute == m)).Where(x => x is not null).Select(x => x!).ToList();
            if (s.Count == 0) continue;
            sb.AppendLine(string.Format(Inv, "| {0} | {1:0} | {2:0} | {3:0} | {4:0.0} | {5:0.0} | {6:0.0} | {7:0.0}/{8:0.0} | {9:0.0} | {10:0.0} | {11:0.0} | {12:0.0} | {13:0.0} |",
                m, s.Average(x => x.Credits), s.Average(x => x.NetWorth), s.Average(x => x.ResearchEarned), s.Average(x => x.Techs), s.Average(x => x.Era),
                s.Average(x => x.Fleet), s.Average(x => x.FleetUsed), s.Average(x => x.FleetCap), s.Average(x => x.Kills), s.Average(x => x.Deaths),
                s.Average(x => x.Systems), s.Average(x => x.Contracts), s.Average(x => x.StoryStep)));
        }
        sb.AppendLine();
        // para akışı: saatlik
        sb.AppendLine("Para akışı (saat başına, ortalama). Kalemler ölçüm oyuncusunun kasa defterinden; «ödül/olay» ve «maaş/bakım/ceza» istasyon dışında kendiliğinden olan değişimler (av ödülü, olay, günlük gider):");
        sb.AppendLine();
        sb.AppendLine("| Kalem | Değer |");
        sb.AppendLine("|---|---:|");
        float hours = minutes / 60f;
        foreach (var key in runs.SelectMany(x => x.Ledger.Keys).Distinct().OrderBy(k => k))
            sb.AppendLine(string.Format(Inv, "| {0} / saat | {1:0} |", key, runs.Average(x => x.Ledger.GetValueOrDefault(key)) / hours));
        sb.AppendLine(string.Format(Inv, "| Kasa artışı / saat | {0:0} |", runs.Average(x => x.Samples[^1].Credits - x.Samples[0].Credits) / hours));
        sb.AppendLine(string.Format(Inv, "| Satın alınan filo gemisi (toplam) | {0:0.0} |", runs.Average(x => x.FleetBought)));
        sb.AppendLine(string.Format(Inv, "| Girip geri dönülen sistem (düşman gücü 3 katından fazla) | {0:0.0} |", runs.Average(x => x.Avoided)));
        sb.AppendLine();
        // savaşlar
        var fights = runs.SelectMany(x => x.Fights).ToList();
        sb.AppendLine("Savaş süresi (oyunun savaş izleyicisi; 5 sn sakinlikte biter):");
        sb.AppendLine();
        if (fights.Count == 0) sb.AppendLine("Hiç savaş olmadı.");
        else
        {
            var d = fights.Select(f => f.Duration).OrderBy(x => x).ToList();
            sb.AppendLine("| Savaş sayısı | Saatte | Ortalama sn | Medyan sn | En uzun sn | 60 sn üstü | 10 dk üstü | Oyuncu düştü |");
            sb.AppendLine("|---:|---:|---:|---:|---:|---:|---:|---:|");
            sb.AppendLine(string.Format(Inv, "| {0} | {1:0.0} | {2:0} | {3:0} | {4:0} | {5} | {6} | {7} |", fights.Count, fights.Count / (hours * runs.Count), d.Average(), d[d.Count / 2], d[^1],
                d.Count(x => x > 60), d.Count(x => x > 600), fights.Count(f => f.Lost)));
        }
        sb.AppendLine();
        // teknoloji takvimi
        sb.AppendLine("Öğrenilen teknolojiler (ilk oyun, dakika): " + string.Join(", ", runs[0].Learned.Select(l => $"{l.Tech} {l.Minute:0}")));
        sb.AppendLine();
        sb.AppendLine("Ana görev: " + string.Join("; ", runs.Select(x => $"seed {x.Seed}: hikâye {(x.StoryOn ? "açık" : "KAPALI")}, son adım `{x.StoryStepId}`")));
        sb.AppendLine();
        sb.AppendLine(string.Format(Inv, "Simülasyon hızı: {0:0} sn gerçek süre / oyun ({1:0}× gerçek zaman).", runs.Average(x => x.SimSeconds), minutes * 60 / runs.Average(x => x.SimSeconds)));
        sb.AppendLine();
        float spendable = (runs.Average(x => x.Samples[^1].Credits - x.Samples[0].Credits)
            - runs.Average(x => x.Ledger.GetValueOrDefault("filo gemisi") + x.Ledger.GetValueOrDefault("araştırma yatırımı"))) / hours;
        sb.Append(FleetScale(spendable));
        return sb.ToString();
    }
}
