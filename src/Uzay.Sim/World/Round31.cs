using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;

namespace Uzay.Sim.World;

/// <summary>Kamp yeri: sistemde sabit duran ya da dolaşan korsan grubu (görev 727).</summary>
public sealed record CampSite(int Index, Vector2 Pos, int Size, bool Roaming, bool Boss);

/// <summary>
/// Düşman bölgeleri (tur 31, kullanıcı 18:59Z: "galakside düşman çok az; bölgelerine gidince savaşalım").
/// Her sistemin tohumdan türeyen kampları vardır: sabit kamp yerinde bekler, oyuncu 120 birime girince saldırır;
/// dolaşan av filosu yıldızın çevresinde döner. Kamp temizlenince ödül verir, RespawnDays gün sonra geri gelir.
/// Bölge düzeyi = tehlike + başlangıçtan uzaklık (karar 482). Durum: Mech.CampCleared; canlı sayım kayıtsız.
/// </summary>
public static class Camps
{
    public const int RespawnDays = 10;
    public const float GateClear = 150f, StationClear = 130f;
    public const float BountyPerShip = 90f;

    /// <summary>Bölge düzeyi 0-6: tehlike + başlangıçtan her 3 atlama için 1.</summary>
    public static int Level(Simulation sim, StarSystem sys)
    {
        int jumps = sys.Id == sim.Galaxy.StartSystem ? 0 : (sim.Galaxy.Path(sim.Galaxy.StartSystem, sys.Id)?.Count ?? 6);
        return Math.Clamp(sys.Danger + jumps / 3, 0, 6);
    }

    public static List<CampSite> Sites(Simulation sim, StarSystem sys)
    {
        var list = new List<CampSite>();
        if (sys.Id == sim.Galaxy.StartSystem) return list;
        var rng = new Random(unchecked(sim.Galaxy.Seed * 733 + sys.Id * 911));
        bool soft = SoftStart.Protected(sim, sys.Id);
        bool pirate = sim.Galaxy.Faction(sys.Owner).Kind == FactionKind.Pirate;
        int level = Level(sim, sys), era = Research.Era(sim);
        int count = sys.Danger switch { 0 => rng.NextDouble() < 0.6 ? 1 : 0, 1 => 1 + rng.Next(2), 2 => 2 + rng.Next(2), _ => 3 + rng.Next(2) };
        if (pirate) count++;
        if (soft) count = Math.Min(count, 1);
        for (int i = 0; i < count; i++)
        {
            Vector2 pos = default;
            for (int t = 0; t < 16; t++)
            {
                float a = (float)(rng.NextDouble() * MathF.Tau), r = 110f + (float)rng.NextDouble() * 330f;
                pos = sys.StarPosition + new Vector2(MathF.Cos(a), MathF.Sin(a)) * r;
                if (sys.Gates.All(g => Vector2.Distance(g.Position, pos) > GateClear)
                    && sys.Stations.All(s => Vector2.Distance(s.Position, pos) > StationClear)
                    && list.All(c => Vector2.Distance(c.Pos, pos) > 140f)) break;
            }
            int size = 2 + level + rng.Next(3) + Math.Max(0, era - 1) + (pirate ? 1 : 0);
            if (soft) size = 2;
            size = Math.Min(size, 14);
            bool roaming = !soft && i == count - 1 && count >= 2;
            list.Add(new CampSite(i, pos, size, roaming, !soft && size >= 7));
        }
        return list;
    }

    private static string Key(int sys, int idx) => $"{sys}:{idx}";

    public static bool Cleared(Simulation sim, StarSystem sys, int idx) =>
        sim.Mech.CampCleared.TryGetValue(Key(sys.Id, idx), out int day) && sim.Day - day < RespawnDays;

    /// <summary>Sistemdeki temizlenmemiş kamplar.</summary>
    public static List<CampSite> Active(Simulation sim, StarSystem sys) => Sites(sim, sys).Where(c => !Cleared(sim, sys, c.Index)).ToList();

    /// <summary>Kamplardaki toplam düşman gemisi (harita ve denge raporu).</summary>
    public static int Hostiles(Simulation sim, StarSystem sys) => Active(sim, sys).Sum(c => c.Size + (c.Boss ? 1 : 0));

    /// <summary>Tüm kamplar temizse korsan çıkışı seyrekleşir (çarpan).</summary>
    public static float CalmFactor(Simulation sim)
    {
        var sites = Sites(sim, sim.CurrentSystem);
        return sites.Count > 0 && sites.All(c => Cleared(sim, sim.CurrentSystem, c.Index)) ? 2.5f : 1f;
    }

    /// <summary>Sisteme girişte (ve kayıt yüklenince) kamp gemilerini kurar.</summary>
    public static int Spawn(Simulation sim)
    {
        var m = sim.Mech;
        m.CampSystem = sim.CurrentSystem.Id;
        m.CampLive.Clear();
        if (!sim.PiratesEnabled || sim.PirateDesign is null) return 0;
        int made = 0;
        foreach (var c in Active(sim, sim.CurrentSystem))
        {
            int band = ++m.BandSerial, n = 0, leader = 0;
            if (c.Boss && sim.ShipyardDesigns.FirstOrDefault(d => d.Blueprint.Id == (Research.Era(sim) >= 4 ? "battleship" : "heavy_cruiser")) is { } cap)
            {
                var b = sim.Spawn(cap, c.Pos, 0, 1, AiKind.Pirate);
                b.Style = sim.Galaxy.Def.Factions.FirstOrDefault(f => f.Kind == FactionKind.Pirate)?.ArtStyle ?? "";
                b.Camp = c.Index + 1; b.CampPos = c.Pos; b.CampRoam = c.Roaming; b.Band = band; b.Leader = true; leader = b.Id; n++;
            }
            for (int i = 0; i < c.Size; i++)
            {
                float a = i * 2.4f, r = 10f + 5f * MathF.Sqrt(i);
                var pos = c.Pos + new Vector2(MathF.Cos(a), MathF.Sin(a)) * r;
                if (sim.SpawnPirateAt(pos, a) is not { } s) continue;
                s.Camp = c.Index + 1; s.CampPos = pos; s.Band = band; s.CampRoam = c.Roaming;
                if (leader == 0) { s.Leader = true; leader = s.Id; }
                n++;
            }
            if (n > 0) { m.CampLive[c.Index] = n; m.Bands.Add(new BandInfo(band, n, leader, false)); }
            made += n;
        }
        return made;
    }

    public static void Step(Simulation sim, float dt)
    {
        var m = sim.Mech;
        if (m.CampSystem != sim.CurrentSystem.Id) { Spawn(sim); return; }
        if (m.CampLive.Count == 0) return;
        foreach (var (idx, n) in m.CampLive.ToList())
        {
            if (sim.Ships.Any(s => s.Camp == idx + 1 && !s.Destroyed && !s.Disabled)) continue;
            m.CampLive.Remove(idx);
            OnCleared(sim, idx, n);
        }
    }

    private static void OnCleared(Simulation sim, int idx, int ships)
    {
        var sys = sim.CurrentSystem;
        sim.Mech.CampCleared[Key(sys.Id, idx)] = sim.Day;
        int level = Level(sim, sys);
        float pay = MathF.Round(BountyPerShip * ships * (1f + level * 0.25f) * sim.Difficulty.Income);
        sim.Credits += pay;
        sim.Mech.ResearchExtra += 1 + level / 2; // kamp kayıtları araştırmaya katkı verir
        Reputation.OnPirateKilled(sim); Reputation.OnPirateKilled(sim);
        Career.Add(sim, "camps_cleared");
        var site = Sites(sim, sys).FirstOrDefault(c => c.Index == idx);
        if (site is not null)
        {
            // kamp deposu: enkaz olarak kalır, toplanır
            var rng = new Random(unchecked(sim.Galaxy.Seed + sys.Id * 31 + idx * 7 + sim.Day));
            string[] loot = { "alloy", "electronics", "machinery", "fuel", "repair_kit", "contraband" };
            var cargo = new Dictionary<string, float>();
            for (int i = 0; i < 2 + level / 2; i++)
            {
                string g = loot[rng.Next(loot.Length)];
                if (sim.Economy.Goods.Any(x => x.Id == g)) cargo[g] = cargo.GetValueOrDefault(g) + 3 + rng.Next(4);
            }
            if (cargo.Count > 0) sys.Wrecks.Add(new Wreck { Id = sim.NextWreckId++, Position = site.Pos, Cargo = cargo, Life = 600f });
        }
        bool all = Active(sim, sys).Count == 0;
        sim.Mech.LastCamp = $"{ships}|{pay:0}|{(all ? 1 : 0)}";
        if (all) Career.Add(sim, "regions_cleared");
    }

    /// <summary>Hedefi olmayan kamp gemisi: yerine döner ya da (av filosu) yıldız çevresinde dolaşır. PirateAi.Think çağırır.</summary>
    public static bool Idle(Ship ship, Simulation sim)
    {
        if (ship.Camp == 0) return false;
        ref var c = ref ship.Control;
        var site = ship.CampPos;
        if (ship.CampRoam)
        {
            var star = sim.CurrentSystem.StarPosition;
            var rel = site - star;
            float a = MathF.Atan2(rel.Y, rel.X) + (float)sim.Clock.SimSeconds * RoamSpeed;
            site = star + new Vector2(MathF.Cos(a), MathF.Sin(a)) * rel.Length();
        }
        var to = site - ship.Position;
        float d = to.Length();
        if (d < 14f) { c.Thrust = 0; c.Strafe = 0; c.Fire = false; c.TargetAngle = null; c.TargetId = null; return true; }
        c.TargetAngle = MathF.Atan2(to.Y, to.X);
        c.Thrust = d > 40f ? 0.7f : 0.35f; c.Strafe = 0; c.Fire = false; c.TargetId = null;
        return true;
    }

    public const float RoamSpeed = 0.012f;

    /// <summary>Oyuncuya en yakın canlı kamp gemisi kümesinin yeri (HUD oku).</summary>
    public static Vector2? Nearest(Simulation sim)
    {
        if (sim.PlayerShip is not { } p) return null;
        Ship? best = null; float bd = float.MaxValue;
        foreach (var s in sim.Ships)
        {
            if (s.Camp == 0 || s.Destroyed || s.Disabled) continue;
            float d = Vector2.DistanceSquared(s.Position, p.Position);
            if (d < bd) { bd = d; best = s; }
        }
        return best?.Position;
    }

    /// <summary>Galaksi yoğunluğu (denge raporu): sistem başına ortalama kamp gemisi, tehlikeye göre.</summary>
    public static (int Systems, int Camps, int Ships) Density(Simulation sim, int danger)
    {
        int n = 0, camps = 0, ships = 0;
        foreach (var sys in sim.Galaxy.Systems)
        {
            if (sys.Danger != danger) continue;
            n++;
            var a = Sites(sim, sys);
            camps += a.Count; ships += a.Sum(c => c.Size + (c.Boss ? 1 : 0));
        }
        return (n, camps, ships);
    }
}

/// <summary>Görülecek yer: sistemde tohumdan türeyen küçük olay (görev 733, kullanıcı 19:02Z: "evren boş kalmasın").</summary>
public sealed record Sight(int Index, string Kind, Vector2 Pos);

/// <summary>
/// Her sistemde en az bir görülecek yer: enkaz alanı (ganimet), çatışma (devriye korsanlarla dövüşüyor, katılabilirsin),
/// terk edilmiş depo (onarım kiti + yakıt). Dönem = SightPeriod gün; dönem değişince yenileri gelir.
/// Alınanlar Mech.SightsDone'da tutulur.
/// </summary>
public static class Sights
{
    public const int Period = 6;
    public const float Reach = 18f;
    public static readonly string[] Kinds = { "wreckfield", "skirmish", "depot" };

    public static List<Sight> For(Simulation sim, StarSystem sys)
    {
        var list = new List<Sight>();
        int period = sim.Day / Period;
        var rng = new Random(unchecked(sim.Galaxy.Seed * 389 + sys.Id * 173 + period * 59));
        int count = 1 + rng.Next(2) + (sys.Stations.Count == 0 ? 1 : 0);
        if (sys.Id == sim.Galaxy.StartSystem) count = 1;
        for (int i = 0; i < count; i++)
        {
            string kind = Kinds[rng.Next(Kinds.Length)];
            if (kind == "skirmish" && (sys.Id == sim.Galaxy.StartSystem || sim.Galaxy.Faction(sys.Owner).Kind == FactionKind.Pirate)) kind = "wreckfield";
            float a = (float)(rng.NextDouble() * MathF.Tau), r = 90f + (float)rng.NextDouble() * 260f;
            list.Add(new Sight(i, kind, sys.StarPosition + new Vector2(MathF.Cos(a), MathF.Sin(a)) * r));
        }
        return list;
    }

    private static string Key(Simulation sim, int sys, int idx) => $"{sys}:{sim.Day / Period}:{idx}";
    public static bool Done(Simulation sim, StarSystem sys, int idx) => sim.Mech.SightsDone.Contains(Key(sim, sys.Id, idx));
    public static List<Sight> Open(Simulation sim, StarSystem sys) => For(sim, sys).Where(s => !Done(sim, sys, s.Index)).ToList();

    /// <summary>Sisteme girişte: enkaz alanı ve depo enkaz olarak, çatışma gemi olarak kurulur.</summary>
    public static void Spawn(Simulation sim)
    {
        var sys = sim.CurrentSystem;
        sim.Mech.SightSystem = sys.Id;
        sim.Mech.SightWrecks.Clear();
        if (!sim.SightsEnabled) return;
        foreach (var s in Open(sim, sys))
        {
            var rng = new Random(unchecked(sim.Galaxy.Seed + sys.Id * 17 + s.Index * 5 + sim.Day / Period));
            if (s.Kind == "skirmish")
            {
                if (!sim.PiratesEnabled || sim.PirateDesign is null) continue;
                var armed = sim.ShipyardDesigns.Where(d => d.Parts.Any(x => x.Def.IsGun) && d.Hull.SizeClass <= 2).ToList();
                string style = sim.Galaxy.Def.Factions.FirstOrDefault(f => f.Kind == FactionKind.Republic)?.ArtStyle ?? "";
                for (int i = 0; i < Math.Min(3, armed.Count == 0 ? 0 : 3); i++)
                {
                    var g = sim.Spawn(armed[(i + sys.Id) % armed.Count], s.Pos + new Vector2(-25, i * 9 - 9), 0, 0, AiKind.Patrol);
                    g.Style = style; g.PatrolLife = 240f;
                }
                for (int i = 0; i < 3 + Math.Min(3, sys.Danger); i++) sim.SpawnPirateAt(s.Pos + new Vector2(25, i * 8 - 12), MathF.PI);
                sim.Mech.SightsDone.Add(Key(sim, sys.Id, s.Index)); // bir kez kurulur
                continue;
            }
            int n = s.Kind == "depot" ? 1 : 2 + rng.Next(3);
            var ids = new List<int>();
            for (int i = 0; i < n; i++)
            {
                var cargo = new Dictionary<string, float>();
                if (s.Kind == "depot") { Put(sim, cargo, "repair_kit", 2 + rng.Next(3)); Put(sim, cargo, "fuel", 4 + rng.Next(5)); }
                else
                {
                    string[] loot = { "alloy", "iron_ore", "copper_ore", "electronics", "machinery", "crystal" };
                    Put(sim, cargo, loot[rng.Next(loot.Length)], 2 + rng.Next(5));
                }
                if (cargo.Count == 0) continue;
                var pos = s.Pos + new Vector2((float)rng.NextDouble() * 24 - 12, (float)rng.NextDouble() * 24 - 12);
                var w = new Wreck { Id = sim.NextWreckId++, Position = pos, Cargo = cargo, Life = 100000f };
                sys.Wrecks.Add(w); ids.Add(w.Id);
            }
            if (ids.Count > 0) sim.Mech.SightWrecks[s.Index] = ids;
        }
    }

    private static void Put(Simulation sim, Dictionary<string, float> cargo, string good, float amount)
    {
        if (sim.Economy.Goods.Any(g => g.Id == good)) cargo[good] = cargo.GetValueOrDefault(good) + amount;
    }

    public static void Step(Simulation sim)
    {
        var m = sim.Mech;
        if (m.SightSystem != sim.CurrentSystem.Id) { Leave(sim); Spawn(sim); return; }
        foreach (var (idx, ids) in m.SightWrecks.ToList())
        {
            if (sim.CurrentSystem.Wrecks.Any(w => ids.Contains(w.Id))) continue;
            m.SightWrecks.Remove(idx);
            m.SightsDone.Add(Key(sim, sim.CurrentSystem.Id, idx));
            Career.Add(sim, "sights");
            m.LastSight = For(sim, sim.CurrentSystem).FirstOrDefault(s => s.Index == idx)?.Kind;
        }
        if (m.SightsDone.Count > 400) m.SightsDone.RemoveRange(0, 200);
    }

    /// <summary>Sistemden çıkarken toplanmamış görülecek yer enkazları silinir (tekrar girişte yeniden kurulur).</summary>
    private static void Leave(Simulation sim)
    {
        var m = sim.Mech;
        if (m.SightSystem < 0 || m.SightSystem >= sim.Galaxy.Systems.Count) return;
        var all = m.SightWrecks.Values.SelectMany(x => x).ToHashSet();
        if (all.Count > 0) sim.Galaxy[m.SightSystem].Wrecks.RemoveAll(w => all.Contains(w.Id));
    }
}

/// <summary>Yakındakiler listesi (görev 736): oyuncuya en yakın yapılacak şeyler, uzaklıkla. HUD gösterir.</summary>
public sealed record NearbyItem(string Kind, Vector2 Pos, float Distance, int Count);

public static class Nearby
{
    public static List<NearbyItem> List(Simulation sim, int max = 5)
    {
        var list = new List<NearbyItem>();
        if (sim.PlayerShip is not { } p) return list;
        var sys = sim.CurrentSystem;
        foreach (var g in sim.Ships.Where(s => s.Camp != 0 && !s.Destroyed && !s.Disabled).GroupBy(s => s.Camp))
        {
            var near = g.OrderBy(s => Vector2.DistanceSquared(s.Position, p.Position)).First();
            list.Add(new NearbyItem(g.First().CampRoam ? "hunters" : "camp", near.Position, Vector2.Distance(near.Position, p.Position), g.Count()));
        }
        if (sim.Nest is { } nest) list.Add(new NearbyItem("nest", nest.Position, Vector2.Distance(nest.Position, p.Position), 1));
        foreach (var s in Sights.Open(sim, sys)) list.Add(new NearbyItem(s.Kind, s.Pos, Vector2.Distance(s.Pos, p.Position), 1));
        foreach (var st in sim.Stations) list.Add(new NearbyItem("station", st.Position, Vector2.Distance(st.Position, p.Position), 1));
        return list.OrderBy(i => i.Distance).Take(max).ToList();
    }
}

/// <summary>31. tur adımları (Round11.Step sonundan).</summary>
public static class Round31
{
    public static void Step(Simulation sim, float dt)
    {
        Camps.Step(sim, dt);
        Sights.Step(sim);
        Missiles.Step(sim);
        Roster.StepWorld(sim, dt);
        Round34.Step(sim, dt);
    }
}
