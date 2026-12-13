using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;

namespace Uzay.Sim.World;

/// <summary>Benzersiz olay adımı: scan (yanında tara), fight (bekçileri yen), deliver (malı getir), travel (iz başka sisteme gider).</summary>
public sealed record UniqueStep(string Kind, float Time = 0, string Good = "", int Amount = 0, string Guards = "", int Count = 0);

/// <summary>Benzersiz olay tanımı (kullanıcı 13.12 11:42Z): galakside bir kez, kendine özgü ek görev zinciri ve tek örnek ödül.</summary>
public sealed record UniqueDef(string Id, UniqueStep[] Steps, string? Part = null, float Credits = 0, float Research = 0, string? Title = null, int MinDanger = 0);

/// <summary>Kayıtta: olayın yeri, adımı ve durumu.</summary>
public sealed record UniqueState(string Id, int System, float X, float Y, int Step, bool Known, bool Done, int Visits = 0);

/// <summary>
/// Benzersiz uzay olayları. Her oyunda (tohum başına) her olay tek bir sistemde, bir kez vardır; bitince bir daha çıkmaz.
/// Yerleri tohumdan türetilir (aynı tohum = aynı yerler). Sisteme girince bilinir; haritada ve ansiklopedide işaretlenir.
/// Ödül tek örnek parçalar (dükkânda yok, kilitsiz), unvan, kredi ve araştırma puanıdır.
/// </summary>
public static class Uniques
{
    public const float Reach = 32f, FightRange = 220f;
    public const string Ash = "ash", Pirates = "pirates", Capital = "capital";

    public static readonly UniqueDef[] Defs =
    {
        new("silent_leviathan", new[] { new UniqueStep("scan", 8), new UniqueStep("fight", Guards: Ash, Count: 4), new UniqueStep("scan", 5) }, Part: "leviathan_maw", Credits: 2000),
        new("clock_station", new[] { new UniqueStep("scan", 6), new UniqueStep("deliver", Good: "crystal", Amount: 6) }, Research: 60, Title: "time_keeper"),
        new("lost_admiral", new[] { new UniqueStep("scan", 5), new UniqueStep("travel"), new UniqueStep("fight", Guards: Capital, Count: 3) }, Part: "admiral_bridge", Credits: 3000, Title: "rescuer"),
        new("crystal_comet", new[] { new UniqueStep("scan", 10) }, Part: "comet_armor", Credits: 1500),
        new("star_eater", new[] { new UniqueStep("scan", 6), new UniqueStep("fight", Guards: Ash, Count: 6) }, Part: "eater_shield", MinDanger: 1),
        new("whisper_relic", new[] { new UniqueStep("scan", 6), new UniqueStep("travel"), new UniqueStep("scan", 6), new UniqueStep("travel"), new UniqueStep("scan", 8) }, Part: "whisper_array", Research: 50),
        new("pirate_hoard", new[] { new UniqueStep("fight", Guards: Pirates, Count: 5), new UniqueStep("travel"), new UniqueStep("scan", 6) }, Part: "hoard_cannon", Credits: 6000, MinDanger: 1),
        new("void_whale", new[] { new UniqueStep("scan", 12) }, Research: 100, Title: "whale_friend"),
        new("ancient_yard", new[] { new UniqueStep("scan", 8), new UniqueStep("deliver", Good: "iron_ore", Amount: 10) }, Part: "ancient_core"),
        new("gate_warden", new[] { new UniqueStep("fight", Guards: Capital, Count: 4), new UniqueStep("scan", 6) }, Part: "warden_lance", Title: "gate_warden", MinDanger: 2),
        // 14. tur (görev 302-306): beş yeni olay
        new("frozen_fleet", new[] { new UniqueStep("scan", 6), new UniqueStep("fight", Guards: Pirates, Count: 4), new UniqueStep("scan", 6) }, Part: "titan_plate", Credits: 2500, MinDanger: 1),
        new("siren_nebula", new[] { new UniqueStep("scan", 6), new UniqueStep("travel"), new UniqueStep("scan", 6), new UniqueStep("fight", Guards: Ash, Count: 3) }, Part: "siren_beacon", Title: "siren_hunter"),
        new("storm_forge", new[] { new UniqueStep("scan", 8), new UniqueStep("deliver", Good: "crystal", Amount: 8) }, Part: "storm_turret", MinDanger: 1),
        new("drifting_giant", new[] { new UniqueStep("scan", 6), new UniqueStep("travel"), new UniqueStep("travel"), new UniqueStep("scan", 6) }, Part: "drift_engine", Research: 30, Title: "pathfinder"),
        new("chrono_rift", new[] { new UniqueStep("scan", 14) }, Part: "chrono_reactor", Research: 80, MinDanger: 2),
        // 16. tur (görev 353-358): beş yeni olay → 20
        new("ghost_convoy", new[] { new UniqueStep("scan", 6), new UniqueStep("deliver", Good: "fuel", Amount: 10) }, Part: "solar_sail", Credits: 2000),
        new("hive_moon", new[] { new UniqueStep("scan", 6), new UniqueStep("fight", Guards: Ash, Count: 5) }, Part: "hive_hangar", MinDanger: 1),
        new("mirror_world", new[] { new UniqueStep("scan", 8), new UniqueStep("travel"), new UniqueStep("scan", 6) }, Part: "mirror_shield", Research: 40),
        new("graviton_wreck", new[] { new UniqueStep("scan", 6), new UniqueStep("fight", Guards: Capital, Count: 3) }, Part: "graviton_cannon", MinDanger: 2),
        new("phantom_signal", new[] { new UniqueStep("travel"), new UniqueStep("travel"), new UniqueStep("scan", 8) }, Part: "phase_cloak", Title: "ghost_hunter"),
        // 18. tur (görev 398-402): beş yeni olay → 25
        new("derelict_dock", new[] { new UniqueStep("scan", 8), new UniqueStep("deliver", Good: "machinery", Amount: 6) }, Part: "nanite_beam", Research: 30),
        new("singing_reef", new[] { new UniqueStep("scan", 6), new UniqueStep("travel"), new UniqueStep("fight", Guards: Pirates, Count: 5) }, Part: "reef_turret", MinDanger: 1),
        new("colony_ark", new[] { new UniqueStep("scan", 6), new UniqueStep("deliver", Good: "food", Amount: 12), new UniqueStep("travel") }, Part: "ark_reactor", Credits: 3000, Title: "ark_keeper"),
        new("twin_pulsar", new[] { new UniqueStep("scan", 10), new UniqueStep("travel"), new UniqueStep("scan", 6) }, Part: "pulsar_lance", Research: 50),
        new("corsair_king", new[] { new UniqueStep("fight", Guards: Pirates, Count: 7), new UniqueStep("scan", 5) }, Part: "corsair_engine", Credits: 5000, Title: "king_breaker", MinDanger: 2),
        // 20. tur (görev 452-456): beş yeni olay → 30
        new("ice_cathedral", new[] { new UniqueStep("scan", 8), new UniqueStep("fight", Guards: Pirates, Count: 5) }, Part: "frost_lance", MinDanger: 1),
        new("drone_graveyard", new[] { new UniqueStep("scan", 6), new UniqueStep("deliver", Good: "electronics", Amount: 8), new UniqueStep("fight", Guards: Ash, Count: 4) }, Part: "swarm_bay"),
        new("smuggler_vault", new[] { new UniqueStep("travel"), new UniqueStep("deliver", Good: "contraband", Amount: 4), new UniqueStep("scan", 5) }, Part: "vault_plating", Credits: 4000),
        new("dead_titan", new[] { new UniqueStep("scan", 10), new UniqueStep("fight", Guards: Ash, Count: 6) }, Part: "titan_reactor", Research: 40, MinDanger: 2),
        new("star_choir", new[] { new UniqueStep("scan", 8), new UniqueStep("travel"), new UniqueStep("scan", 8), new UniqueStep("travel"), new UniqueStep("scan", 8) }, Part: "choir_array", Research: 60, Title: "choir_listener"),
        // 24. tur (görev 556-560): beş yeni olay → 35
        new("lost_lighthouse", new[] { new UniqueStep("scan", 8), new UniqueStep("travel"), new UniqueStep("deliver", Good: "electronics", Amount: 6) }, Part: "beacon_core", Research: 40, Title: "lightkeeper"),
        new("warlord_throne", new[] { new UniqueStep("fight", Guards: Pirates, Count: 8), new UniqueStep("scan", 6) }, Part: "warlord_cannon", Credits: 6000, MinDanger: 2),
        new("phoenix_nest", new[] { new UniqueStep("scan", 10), new UniqueStep("fight", Guards: Ash, Count: 5), new UniqueStep("scan", 6) }, Part: "phoenix_plating", MinDanger: 1),
        new("tidal_moon", new[] { new UniqueStep("scan", 6), new UniqueStep("travel"), new UniqueStep("scan", 6), new UniqueStep("deliver", Good: "ice", Amount: 12) }, Part: "tide_shield", Research: 30),
        new("comet_race", new[] { new UniqueStep("travel"), new UniqueStep("travel"), new UniqueStep("travel"), new UniqueStep("scan", 4) }, Part: "comet_drive", Credits: 3000, Title: "comet_rider"),
    };

    public static UniqueDef Def(string id) => Defs.First(d => d.Id == id);

    /// <summary>İlk çağrıda tohumdan yerleri seç (başlangıç sistemi hariç, her olay ayrı sistem).</summary>
    public static void Ensure(Simulation sim)
    {
        if (sim.Mech.Uniques.Count >= Defs.Length || sim.Galaxy.Systems.Count < 4) return;
        // Aynı tohum = aynı yerler. Eski kayıtta eksik olan (sonradan eklenmiş) olaylar da yerleşir (görev 302).
        var rng = new Random(unchecked(sim.Galaxy.Seed * 7919 + 17));
        var used = new HashSet<int> { sim.CurrentSystem.Id };
        foreach (var u in sim.Mech.Uniques) used.Add(u.System);
        var have = sim.Mech.Uniques.Select(u => u.Id).ToHashSet();
        foreach (var d in Defs)
        {
            if (have.Contains(d.Id)) { rng.Next(); rng.NextDouble(); rng.NextDouble(); continue; }
            var pool = sim.Galaxy.Systems.Where(s => !used.Contains(s.Id) && s.Danger >= d.MinDanger).ToList();
            if (pool.Count == 0) pool = sim.Galaxy.Systems.Where(s => !used.Contains(s.Id)).ToList();
            if (pool.Count == 0) break;
            var sys = pool[rng.Next(pool.Count)];
            used.Add(sys.Id);
            var pos = Spot(sys, rng);
            sim.Mech.Uniques.Add(new UniqueState(d.Id, sys.Id, pos.X, pos.Y, 0, false, false));
        }
    }

    private static Vector2 Spot(StarSystem sys, Random rng)
    {
        float a = (float)(rng.NextDouble() * MathF.Tau), r = 200 + (float)rng.NextDouble() * 220;
        return sys.StarPosition + new Vector2(MathF.Cos(a), MathF.Sin(a)) * r;
    }

    public static IEnumerable<UniqueState> Here(Simulation sim) => sim.Mech.Uniques.Where(u => !u.Done && u.System == sim.CurrentSystem.Id);

    public static UniqueStep? StepOf(UniqueState u) => u.Done ? null : Def(u.Id).Steps.ElementAtOrDefault(u.Step);

    public static UniqueState? Near(Simulation sim, Ship p) =>
        Here(sim).FirstOrDefault(u => Vector2.Distance(new Vector2(u.X, u.Y), p.Position) < Reach + p.Design.Radius);

    private static void Set(Simulation sim, UniqueState old, UniqueState now)
    {
        int i = sim.Mech.Uniques.IndexOf(old);
        if (i >= 0) sim.Mech.Uniques[i] = now;
    }

    /// <summary>Sisteme girişte: buradaki olaylar bilinir, bekçiler sıfırlanır.</summary>
    public static void OnEnter(Simulation sim)
    {
        Ensure(sim);
        sim.Mech.UniqueGuards.Clear();
        sim.Mech.UniqueProgress = 0;
        foreach (var u in Here(sim).ToList())
        {
            if (!u.Known) { sim.Mech.LastUnique = "found|" + u.Id; Codex.Unlock(sim, "unique:" + u.Id); Journal.Add(sim, "unique_found", u.Id); }
            var now = u with { Known = true, Visits = u.Visits + 1 };
            Set(sim, u, now);
            // "travel" adımı bu sisteme geldiyse tamamlanır
            if (StepOf(now)?.Kind == "travel") Advance(sim, now);
        }
    }

    /// <summary>Sonraki adıma geç; travel adımında iz bilinen bir komşu dışına, 2-3 atlama öteye kayar.</summary>
    private static void Advance(Simulation sim, UniqueState u)
    {
        var def = Def(u.Id);
        int next = u.Step + 1;
        sim.Mech.UniqueProgress = 0;
        if (next >= def.Steps.Length) { Complete(sim, u); return; }
        var now = u with { Step = next };
        if (def.Steps[next].Kind == "travel")
        {
            var rng = new Random(unchecked(sim.Galaxy.Seed * 31 + u.Id.GetHashCode() * 7 + next));
            var taken = sim.Mech.Uniques.Select(x => x.System).ToHashSet();
            var far = sim.Galaxy.Systems.Where(s => s.Id != u.System && !taken.Contains(s.Id) && (sim.Galaxy.Path(u.System, s.Id)?.Count ?? 0) is >= 2 and <= 4).ToList();
            if (far.Count == 0) far = sim.Galaxy.Systems.Where(s => s.Id != u.System).ToList();
            var to = far[rng.Next(far.Count)];
            var pos = Spot(to, rng);
            now = now with { System = to.Id, X = pos.X, Y = pos.Y };
            to.Known = true;
            sim.Mech.LastUnique = $"trail|{u.Id}|{to.Name}";
        }
        else sim.Mech.LastUnique = $"step|{u.Id}";
        Set(sim, u, now);
    }

    private static void Complete(Simulation sim, UniqueState u)
    {
        var def = Def(u.Id);
        Set(sim, u, u with { Done = true, Step = def.Steps.Length });
        if (def.Part is { } part) sim.Inventory[part] = sim.Inventory.GetValueOrDefault(part) + 1;
        if (def.Credits > 0) sim.Credits += MathF.Round(def.Credits * sim.Difficulty.Income);
        if (def.Research > 0) sim.Mech.ResearchExtra += def.Research;
        if (def.Title is { } t && !sim.Mech.Titles.Contains(t)) sim.Mech.Titles.Add(t);
        Career.Add(sim, "uniques");
        ResearchQueue.Eureka(sim); // ilham (görev 286)
        Codex.Unlock(sim, "unique:" + u.Id);
        Journal.Add(sim, "unique_done", u.Id);
        sim.Mech.LastUnique = "done|" + u.Id;
    }

    /// <summary>Kare adımı (Round12.Step).</summary>
    public static void Step(Simulation sim, float dt)
    {
        if (sim.PlayerShip is not { } p) return;
        foreach (var u in Here(sim).ToList())
        {
            var step = StepOf(u);
            if (step is null) continue;
            var site = new Vector2(u.X, u.Y);
            float d = Vector2.Distance(site, p.Position) - p.Design.Radius;
            switch (step.Kind)
            {
                case "scan":
                    if (d < Reach && p.Control.Scan)
                    {
                        sim.Mech.UniqueProgress += dt * p.CrewFactor;
                        if (sim.Mech.UniqueProgress >= step.Time) Advance(sim, u);
                    }
                    break;
                case "deliver":
                    if (d < Reach && p.CargoOf(step.Good) >= step.Amount - 0.001f)
                    {
                        p.AddCargo(step.Good, -step.Amount);
                        Advance(sim, u);
                    }
                    break;
                case "fight":
                    if (sim.Mech.UniqueGuards.Count == 0 && d < FightRange) SpawnGuards(sim, u, step, site);
                    else if (sim.Mech.UniqueGuards.Count > 0
                             && sim.Mech.UniqueGuards.All(id => sim.FindShip(id) is not { Destroyed: false, Disabled: false, Routed: false }))
                    {
                        sim.Mech.UniqueGuards.Clear();
                        Advance(sim, u);
                    }
                    break;
            }
        }
    }

    private static void SpawnGuards(Simulation sim, UniqueState u, UniqueStep step, Vector2 site)
    {
        var rng = new Random(unchecked(sim.Galaxy.Seed + u.Id.GetHashCode() + u.Visits * 13));
        for (int i = 0; i < step.Count; i++)
        {
            float a = MathF.Tau * i / step.Count;
            var pos = site + new Vector2(MathF.Cos(a), MathF.Sin(a)) * 30f;
            ShipDesign? design = step.Guards switch
            {
                Ash => sim.AshDesign ?? sim.PirateDesign,
                Capital when i == 0 => sim.ShipyardDesigns.FirstOrDefault(x => x.Blueprint.Id == "heavy_cruiser") ?? sim.PirateDesign,
                _ => sim.PickPirate(rng),
            };
            if (design is null) continue;
            int faction = step.Guards == Ash ? Story.AshFaction : 1;
            var s = sim.Spawn(design, pos, a + MathF.PI, faction, AiKind.Pirate);
            s.Style = step.Guards == Ash ? "kul" : "korsan";
            sim.Mech.UniqueGuards.Add(s.Id);
        }
        sim.Mech.LastUnique = "guards|" + u.Id;
    }
}
