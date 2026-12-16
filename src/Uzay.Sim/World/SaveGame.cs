using System.Text.Json;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;

namespace Uzay.Sim.World;

/// <summary>
/// Kayıt dosyası (dilim). Dünya tanımı (economy.json) kayda girmez; yalnız değişen durum girer:
/// kredi, depo, oyuncu gemisi (şablonu gömülü, oyuncu tasarımları kaybolmasın), kargo, hasar,
/// istasyon stokları ve taşların kalan madeni.
/// Varsayım: korsanlar ve uçuştaki mermiler kaydedilmez; yüklenince sahne temiz başlar.
/// </summary>
public sealed record SaveGame
{
    public int Version { get; init; } = SimInfo.SaveFormatVersion;
    public string SavedAt { get; init; } = "";
    public int Seed { get; init; }
    public int GeneratorVersion { get; init; }
    /// <summary>Galaxy.WorldRev: bu kaydın dünyası hangi düzeltme adımıyla kuruldu (alan yoksa 0 = v0.56 ve öncesi).
    /// Yüklerken dünya GalaxyGenerator.Generate(..., rev: WorldRev) ile kurulmalıdır.</summary>
    public int WorldRev { get; init; }
    /// <summary>Yeni oyun ekranında seçilen galaksi boyutu ve yoğunluğu (karar 354). 0 = galaxy.json'daki değer.</summary>
    public int SystemCount { get; init; }
    public float Density { get; init; }
    /// <summary>Yok edilmiş korsan yuvalarının sistemleri.</summary>
    public List<int> DestroyedNests { get; init; } = new();
    public int NestsDestroyed { get; init; }
    public Dictionary<string, float> Reputation { get; init; } = new();
    public Dictionary<string, float> Wanted { get; init; } = new();
    public float EventTimer { get; init; } = -1;
    public int GoodsSold { get; init; }
    public bool ContactMade { get; init; }
    public int SurveyData { get; init; }
    public List<int> Scanned { get; init; } = new();
    public bool SignalHeard { get; init; }
    public bool AshSeen { get; init; }
    public int TutorialStep { get; init; } = -1;
    public float TutorialBase { get; init; }
    public int TutorialBaseSystem { get; init; }
    public float CrackdownTimer { get; init; }
    public List<EventRecord> EventLog { get; init; } = new();
    public Dictionary<string, float> Relations { get; init; } = new();
    public List<Contract> Contracts { get; init; } = new();
    public int ContractSerial { get; init; }
    public int ContractsCompleted { get; init; }
    public List<string> Codex { get; init; } = new();
    public List<WreckSave> Wrecks { get; init; } = new();
    public List<FleetSave> Fleet { get; init; } = new();
    public float FleetIncome { get; init; }
    /// <summary>-1 = eski kayıt (başlangıç kadrosu).</summary>
    public int CrewTotal { get; init; } = -1;
    public float Morale { get; init; } = 70;
    public float WagesOwed { get; init; }
    public float CrewDayTimer { get; init; }
    public int CrewDeserted { get; init; }
    public Dictionary<string, int> CrewPools { get; init; } = new();
    public int CurrentSystem { get; init; }
    public List<int> Visited { get; init; } = new();
    public List<int> Known { get; init; } = new();
    public int? LastDockSystem { get; init; }
    public string? LastDockStation { get; init; }
    public float Credits { get; init; }
    public Dictionary<string, int> Inventory { get; init; } = new();
    public int PiratesKilled { get; init; }
    /// <summary>Kariyer sayaçları (World.Career).</summary>
    public Dictionary<string, float> Career { get; init; } = new();
    public int? RouteTarget { get; init; }
    public LiveryData? Livery { get; init; }
    public List<Officer>? Officers { get; init; }
    public List<string>? OfficersTaken { get; init; }
    public int Day { get; init; }
    public List<RescueBeacon>? Beacons { get; init; }
    public List<string>? Lore { get; init; }
    public Dictionary<string, int>? Towers { get; init; }
    public List<SpyMission>? Spies { get; init; }
    public string CareerId { get; init; } = "";
    public LegacyBonus? Legacy { get; init; }
    public Dictionary<string, float>? StationTrade { get; init; }
    public int StoryStage { get; init; }
    /// <summary>Ana hikâye (yoksa eski kayıt: hikâye yüklemede başlar, çağ geri düşmez).</summary>
    public MainStoryState? MainStory { get; init; }
    /// <summary>Doktrin ağı düğümleri.</summary>
    public List<string>? Web { get; init; }
    /// <summary>6. tur durumu; eski kayıtta null.</summary>
    public MechState? Mech { get; init; }
    public string? Ending { get; init; }
    public float AshTimer { get; init; }
    public Dictionary<string, float>? ClosedGates { get; init; }
    public List<string>? Achievements { get; init; }
    /// <summary>Kayıt demo sürümünde başladı (bilgi; tam sürüm sınırları kaldırır).</summary>
    public bool Demo { get; init; }
    public List<PriceQuote>? Prices { get; init; }
    public DifficultyData? Difficulty { get; init; }
    public string ScenarioId { get; init; } = "";
    public ShipSave? Player { get; init; }
    public List<StationSave> Stations { get; init; } = new();
    public List<AsteroidSave> Asteroids { get; init; } = new();
}

public sealed record ShipSave
{
    public required Blueprint Blueprint { get; init; }
    public float X { get; init; }
    public float Y { get; init; }
    public float Angle { get; init; }
    public float HullHp { get; init; }
    public float Shield { get; init; }
    public float[] PartHp { get; init; } = Array.Empty<float>();
    /// <summary>Kare kare gövde canı (yoksa bütün kareler sağlam).</summary>
    public float[]? CellHp { get; init; }
    public Dictionary<string, float> Cargo { get; init; } = new();
    /// <summary>-1 = eski kayıt, dolu depo.</summary>
    public int Ammo { get; init; } = -1;
    public float[]? Prepared {get;init;}
    public float[]? RoomBuffer {get;init;}
    public Stowed[]? Stowed {get;init;}
}

public sealed record StationSave(string Id, Dictionary<string, float> Stock);
public sealed record AsteroidSave(int Id, float Amount);

public sealed class SaveException(string message) : Exception(message);

public static class SaveSystem
{
    public static SaveGame Capture(Simulation sim, string savedAt = "")
    {
        ShipSave? player = null;
        if (sim.PlayerShip is { } p)
        {
            player = new ShipSave
            {
                Blueprint = p.Design.Blueprint,
                X = p.Position.X,
                Y = p.Position.Y,
                Angle = p.Angle,
                HullHp = p.HullHp,
                Shield = p.Shield,
                PartHp = p.PartHp.ToArray(),
                CellHp = p.Cells?.Hp.ToArray(),
                Cargo = p.Cargo.ToDictionary(kv => kv.Key, kv => kv.Value),
                Ammo = p.Ammo,
                Stowed = RoomCargo.For(p).Capture(),
                Prepared = p.CrewLog?.Prepared?.ToArray(),
                RoomBuffer = p.CrewLog?.Buffer.ToArray(),
            };
        }
        var g = sim.Galaxy;
        return new SaveGame
        {
            SavedAt = savedAt,
            Seed = g.Seed,
            GeneratorVersion = g.GeneratorVersion,
            WorldRev = g.WorldRev,
            SystemCount = g.Def.SystemCount,
            Density = g.Def.Density,
            DestroyedNests = g.Systems.Where(x => x.NestDestroyed).Select(x => x.Id).ToList(),
            NestsDestroyed = sim.NestsDestroyed,
            Reputation = new Dictionary<string, float>(sim.Reputation),
            Wanted = new Dictionary<string, float>(sim.Wanted), EventTimer = sim.EventTimer, GoodsSold = sim.GoodsSold, ContactMade = sim.ContactMade, SurveyData = sim.SurveyData, Scanned = sim.Galaxy.Systems.Where(x => x.Scanned).Select(x => x.Id).ToList(), SignalHeard = sim.SignalHeard, AshSeen = sim.AshSeen, TutorialStep = sim.TutorialStep, TutorialBase = sim.TutorialBase, TutorialBaseSystem = sim.TutorialBaseSystem, CrackdownTimer = sim.CrackdownTimer, EventLog = sim.EventLog.ToList(), Relations = new Dictionary<string, float>(sim.Relations),
            Contracts = sim.Contracts.ToList(),
            ContractSerial = sim.ContractSerial,
            ContractsCompleted = sim.ContractsCompleted,
            Codex = sim.CodexUnlocked.OrderBy(x => x).ToList(),
            Fleet = World.Fleet.Capture(sim),
            FleetIncome = sim.FleetIncome,
            CrewTotal = sim.CrewTotal, Morale = sim.Morale, WagesOwed = sim.WagesOwed, CrewDayTimer = sim.CrewDayTimer,
            CrewDeserted = sim.CrewDeserted, CrewPools = new Dictionary<string, int>(sim.CrewPools),
            Wrecks = g.Systems.SelectMany(x => x.Wrecks.Select(w => new WreckSave(x.Id, w.Position.X, w.Position.Y, new Dictionary<string, float>(w.Cargo), w.Life, w.FromPlayer, w.Fragment))).ToList(),
            CurrentSystem = sim.CurrentSystem.Id,
            Visited = g.Systems.Where(x => x.Visited).Select(x => x.Id).ToList(),
            Known = g.Systems.Where(x => x.Known).Select(x => x.Id).ToList(),
            LastDockSystem = sim.LastDock?.System,
            LastDockStation = sim.LastDock?.Station,
            Credits = sim.Credits,
            Inventory = sim.Inventory.Where(kv => kv.Value > 0).ToDictionary(kv => kv.Key, kv => kv.Value),
            PiratesKilled = sim.PiratesKilled,
            Career = new Dictionary<string, float>(sim.CareerStats), RouteTarget = sim.RouteTarget, Livery = sim.Livery, Officers = sim.Officers.ToList(), OfficersTaken = sim.OfficersTaken.ToList(), Day = sim.Day, Beacons = sim.Beacons.ToList(), Lore = sim.Lore.ToList(), Towers = new Dictionary<string, int>(sim.Towers), Spies = sim.Spies.ToList(), CareerId = sim.CareerId, Legacy = sim.Legacy, StationTrade = new Dictionary<string, float>(sim.StationTrade), StoryStage = sim.StoryStage, MainStory = sim.MainStory.Clone(), Web = sim.TechWeb.ToList(), Mech = sim.Mech.Clone(), Ending = sim.Ending, AshTimer = sim.AshTimer, ClosedGates = new Dictionary<string, float>(sim.ClosedGates), Achievements = sim.Achievements.ToList(), Demo = sim.DemoMode, Prices = sim.Prices.Values.ToList(), Difficulty = sim.Difficulty, ScenarioId = sim.ScenarioId,
            Player = player,
            Stations = g.Systems.SelectMany(x => x.Stations)
                .Select(s => new StationSave(s.Id, s.Market.ToDictionary(m => m.Good, m => m.Stock))).ToList(),
            Asteroids = g.Systems.SelectMany(x => x.Asteroids)
                .Where(a => a.Amount < a.StartAmount).Select(a => new AsteroidSave(a.Id, a.Amount)).ToList(),
        };
    }

    /// <summary>
    /// Kaydı, kayıttaki seed ile kurulmuş bir dünyaya uygular (SetupGalaxy(GalaxyGenerator.Generate(..., save.Seed))). Gemi şablonu artık kurulamıyorsa
    /// (veri değişti) temel gemi en yakın istasyonda verilir; bilinmeyen istasyon/mal/taş yok sayılır.
    /// </summary>
    public static void Restore(Simulation sim, SaveGame save, GameCatalog catalog, BuildSettings? build = null)
    {
        if (save.Version > SimInfo.SaveFormatVersion)
            throw new SaveException($"Kayıt daha yeni bir sürümden ({save.Version} > {SimInfo.SaveFormatVersion}).");
        if (save.Version < 2)
            throw new SaveException("Kayıt galaksi öncesi sürümden (dikey dilim); yeni oyun gerekir.");
        if (save.Seed != sim.Galaxy.Seed || save.GeneratorVersion != sim.Galaxy.GeneratorVersion)
            throw new SaveException("Kayıt başka bir galaksiye ait (seed ya da üretici sürümü farklı).");
        if (save.WorldRev != sim.Galaxy.WorldRev)
            throw new SaveException("Kayıt başka bir dünya düzeltme adımına ait (dünya kayıttaki WorldRev ile kurulmalı).");
        if (save.SystemCount > 0 && save.SystemCount != sim.Galaxy.Systems.Count)
            throw new SaveException("Kayıttaki galaksi boyutu farklı.");
        if (save.CurrentSystem < 0 || save.CurrentSystem >= sim.Galaxy.Systems.Count)
            throw new SaveException("Kayıttaki sistem galakside yok.");

        sim.RestoreSystem(save.CurrentSystem);
        foreach (var sys in sim.Galaxy.Systems) { sys.Visited = false; sys.Known = false; }
        foreach (var v in save.Visited.Where(v => v >= 0 && v < sim.Galaxy.Systems.Count)) sim.Galaxy[v].Visited = true;
        foreach (var v in save.Known.Where(v => v >= 0 && v < sim.Galaxy.Systems.Count)) sim.Galaxy[v].Known = true;
        sim.CurrentSystem.Visited = sim.CurrentSystem.Known = true;
        foreach (var v in save.DestroyedNests.Where(v => v >= 0 && v < sim.Galaxy.Systems.Count)) Simulation.DestroyNest(sim.Galaxy[v]);
        sim.NestsDestroyed = save.NestsDestroyed;
        sim.Reputation.Clear();
        foreach (var (k, v) in save.Reputation) sim.Reputation[k] = v;
        sim.Wanted.Clear();
        sim.GoodsSold = save.GoodsSold; sim.ContactMade = save.ContactMade; sim.SignalHeard = save.SignalHeard; sim.AshSeen = save.AshSeen; sim.TutorialStep = save.TutorialStep; sim.TutorialBase = save.TutorialBase; sim.TutorialBaseSystem = save.TutorialBaseSystem;
        sim.SurveyData = save.SurveyData;
        foreach (var sys in sim.Galaxy.Systems) sys.Scanned = save.Scanned.Contains(sys.Id);
        sim.NewEvent = null; sim.LastScan = null; // yüklerken sisteme giriş olayları yeniden çıkmasın
        sim.EventTimer = save.EventTimer; sim.CrackdownTimer = save.CrackdownTimer;
        sim.EventLog.Clear(); sim.EventLog.AddRange(save.EventLog);
        foreach (var (k, v) in save.Wanted) sim.Wanted[k] = v;
        foreach (var (k, v) in save.Relations) sim.Relations[k] = v; // yoksa veri dosyasındaki başlangıç kalır
        sim.Contracts.Clear();
        sim.Contracts.AddRange(save.Contracts.Where(c => c.ToSystem >= 0 && c.ToSystem < sim.Galaxy.Systems.Count));
        sim.ContractSerial = save.ContractSerial;
        sim.ContractsCompleted = save.ContractsCompleted;
        foreach (var sys in sim.Galaxy.Systems) sys.Wrecks.Clear();
        foreach (var w in save.Wrecks.Where(w => w.System >= 0 && w.System < sim.Galaxy.Systems.Count))
            sim.Galaxy[w.System].Wrecks.Add(new Wreck { Id = sim.NextWreckId++, Position = new System.Numerics.Vector2(w.X, w.Y), Cargo = new(w.Cargo), Life = w.Life, FromPlayer = w.FromPlayer, Fragment = w.Fragment });
        foreach (var c in save.Codex) sim.CodexUnlocked.Add(c); // RestoreSystem'in açtıkları da kalır
        sim.LastDock = save.LastDockSystem is int ls && save.LastDockStation is { } lst ? (ls, lst) : null;
        sim.Credits = save.Credits;
        sim.Inventory.Clear();
        foreach (var (id, n) in save.Inventory) if (n > 0) sim.Inventory[id] = n;
        sim.PiratesKilled = save.PiratesKilled;
        sim.CareerStats.Clear();
        foreach (var (k, v) in save.Career ?? new()) sim.CareerStats[k] = v;
        sim.RouteTarget = save.RouteTarget;
        sim.Livery = save.Livery ?? Livery.Default;
        sim.Officers.Clear(); sim.Officers.AddRange(save.Officers ?? new());
        sim.OfficersTaken.Clear(); foreach (var k in save.OfficersTaken ?? new()) sim.OfficersTaken.Add(k);
        sim.Day = save.Day;
        sim.Beacons.Clear(); sim.Beacons.AddRange(save.Beacons ?? new());
        sim.Lore.Clear(); sim.Lore.AddRange(save.Lore ?? new());
        sim.Towers.Clear(); foreach (var (k, v) in save.Towers ?? new()) sim.Towers[k] = v;
        sim.Spies.Clear(); sim.Spies.AddRange(save.Spies ?? new());
        sim.CareerId = string.IsNullOrEmpty(save.CareerId) ? $"{save.Seed}-{save.SavedAt}" : save.CareerId; // eski kayıtlara kimlik
        sim.Legacy = save.Legacy;
        sim.Mech = save.Mech?.Clone() ?? new MechState(); World.AncientGates.Apply(sim); sim.StoryStage = save.StoryStage; sim.Ending = save.Ending; sim.AshTimer = save.AshTimer; // kapı tutma kayıtta sürmez
        sim.MainStory = save.MainStory?.Clone() ?? new MainStoryState();
        sim.TechWeb = save.Web?.ToList() ?? new List<string>(); sim.TechWebVersion++;
        if (save.MainStory is null) World.MainStory.Start(sim, oldSave: true); else World.MainStory.Ensure(sim);
        sim.StationTrade.Clear(); foreach (var (k, v) in save.StationTrade ?? new()) sim.StationTrade[k] = v;
        StationGrowth.Sync(sim);
        if (World.Lore.Found(sim) >= World.Lore.RevealAt && World.Lore.SilentSystem(sim.Galaxy) is { } silentSys) silentSys.Known = true;
        sim.Prices.Clear(); foreach (var q in save.Prices ?? new()) sim.Prices[q.StationId + "|" + q.Good] = q;
        sim.Achievements.Clear(); foreach (var a in save.Achievements ?? new()) sim.Achievements.Add(a);
        sim.ClosedGates.Clear(); foreach (var (k, v) in save.ClosedGates ?? new()) sim.ClosedGates[k] = v;
        sim.Difficulty = save.Difficulty ?? World.Difficulty.Normal;
        sim.ScenarioId = save.ScenarioId ?? "";

        foreach (var ss in save.Stations)
        {
            var st = sim.FindStationAnywhere(ss.Id)?.Station;
            if (st is null) continue;
            foreach (var (good, stock) in ss.Stock)
                if (st.Entry(good) is { } m) m.Stock = stock;
        }
        var rocks = sim.Galaxy.Systems.SelectMany(x => x.Asteroids).ToDictionary(a => a.Id);
        foreach (var a in save.Asteroids)
            if (rocks.TryGetValue(a.Id, out var rock)) rock.Amount = Math.Clamp(a.Amount, 0, rock.StartAmount);

        Ship? ship = null;
        if (save.Player is { } ps)
        {
            var r = ShipBuilder.Build(ps.Blueprint, catalog, build);
            if (r.Design is not null)
            {
                ship = sim.Spawn(r.Design, new System.Numerics.Vector2(ps.X, ps.Y), ps.Angle, 0);
                if (ps.PartHp.Length == ship.PartHp.Length)
                {
                    for (int i = 0; i < ps.PartHp.Length; i++)
                    {
                        if (ps.PartHp[i] <= 0) ship.DestroyPart(i);
                        else ship.PartHp[i] = ps.PartHp[i];
                    }
                }
                ship.HullHp = Math.Clamp(ps.HullHp, 1, ship.HullMax);
                Uzay.Sim.Combat.HullDamage.Load(ship, ps.CellHp);
                ship.Shield = Math.Clamp(ps.Shield, 0, ship.ShieldMax);
                foreach (var (g, a) in ps.Cargo) ship.AddCargo(g, a);
                if(ps.Stowed!=null)RoomCargo.For(ship).Restore(ps.Stowed);
                RoomStores.Load(ship,ps.Prepared,ps.RoomBuffer);
                if (ps.Ammo >= 0) ship.Ammo = Math.Min(ps.Ammo, ship.AmmoMax);
            }
        }
        if (ship is null && sim.BasicDesign is not null)
        {
            var st = sim.NearestStation(save.Player is { } p2 ? new System.Numerics.Vector2(p2.X, p2.Y) : System.Numerics.Vector2.Zero);
            ship = sim.Spawn(sim.BasicDesign, st?.Position ?? System.Numerics.Vector2.Zero, 0, 0);
        }
        sim.PlayerShipId = ship?.Id;
        sim.FleetIncome = save.FleetIncome;
        if (save.CrewTotal >= 0) sim.CrewTotal = save.CrewTotal;
        sim.Morale = save.Morale; sim.WagesOwed = save.WagesOwed; sim.CrewDayTimer = save.CrewDayTimer; sim.CrewDeserted = save.CrewDeserted;
        sim.CrewPools.Clear();
        foreach (var (k, v) in save.CrewPools) sim.CrewPools[k] = v;
        if (ship is not null) World.Fleet.Restore(sim, save.Fleet, ship.Position, ship.Style, bp => ShipBuilder.Build(bp, catalog, build).Design);
        if (!sim.Ships.Any(x => x.Ai == AI.AiKind.Tower)) World.Defense.OnEnterSystem(sim);
    }

    public static string ToJson(SaveGame save) => JsonSerializer.Serialize(save, GameCatalog.JsonOptions);

    public static SaveGame FromJson(string json)
    {
        try
        {
            return JsonSerializer.Deserialize<SaveGame>(json, GameCatalog.JsonOptions)
                   ?? throw new SaveException("Kayıt boş.");
        }
        catch (JsonException e)
        {
            throw new SaveException($"Kayıt okunamadı: {e.Message}");
        }
    }
}

public sealed record WreckSave(int System, float X, float Y, Dictionary<string, float> Cargo, float Life, bool FromPlayer, bool Fragment = false);
