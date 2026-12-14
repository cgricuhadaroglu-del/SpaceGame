using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;

namespace Uzay.Sim.World;

/// <summary>
/// Alt filo duruşu (görev 169): 0 serbest (geminin kendi ayarı), 1 saldırgan (cesur), 2 savunma (temkinli), 3 ateş kes.
/// </summary>
public static class Stances
{
    public static readonly string[] Keys = { "STANCE_FREE", "STANCE_AGGRESSIVE", "STANCE_DEFENSIVE", "STANCE_HOLD" };

    public static int Of(Simulation sim, int group) =>
        group > 0 && group < sim.Mech.GroupStances.Count ? sim.Mech.GroupStances[group] : 0;

    public static void Cycle(Simulation sim, int group)
    {
        while (sim.Mech.GroupStances.Count <= Groups.Max) sim.Mech.GroupStances.Add(0);
        sim.Mech.GroupStances[group] = (sim.Mech.GroupStances[group] + 1) % Keys.Length;
    }

    /// <summary>YZ'den sonra, uçuştan önce: duruşu kontrollere uygula.</summary>
    public static void Apply(Simulation sim)
    {
        if (sim.Mech.GroupStances.Count == 0) return;
        foreach (var s in Fleet.Members(sim))
        {
            switch (Of(sim, s.Group))
            {
                case 1: s.Risk = FleetRisk.Bold; break;
                case 2: s.Risk = FleetRisk.Cautious; break;
                case 3: s.Control.Fire = false; break;
            }
        }
    }
}

/// <summary>
/// İkmal ve bakım (görev 174, 183): cephanesi azalan filo gemisi 30 birim içindeki büyük ambarlı dost gemiden
/// (ikmal gemisi, taşıyıcı) ya da kendi maden karakolundan saniyede %10 cephane alır. Karakol yanında gövde de yavaşça onarılır.
/// </summary>
public static class FieldSupply
{
    public const float Range = 30f, SupplyCargo = 20f, OutpostRange = 60f, OutpostRepair = 0.01f;

    public static bool IsSupplier(Ship s) => !s.Destroyed && s.CargoCapacity >= SupplyCargo;

    public static bool NearOutpost(Simulation sim, Ship s)
    {
        var sys = sim.CurrentSystem;
        foreach (var o in sim.Mech.Outposts)
        {
            if (o.System != sys.Id || o.Planet >= sys.Planets.Count) continue;
            var pl = sys.Planets[o.Planet];
            if (Vector2.Distance(Surveys.PlanetPos(sys, pl), s.Position) < pl.Size + OutpostRange) return true;
        }
        return false;
    }

    /// <summary>Saniyede bir çağrılır.</summary>
    public static void Tick(Simulation sim)
    {
        var friends = sim.Ships.Where(s => s.Faction == 0 && !s.Destroyed && (s.Ai == AiKind.Wingman || s.Id == sim.PlayerShipId)).ToList();
        var suppliers = friends.Where(IsSupplier).ToList();
        foreach (var s in friends)
        {
            bool outpost = NearOutpost(sim, s);
            bool supplied = outpost || suppliers.Any(x => x != s && Vector2.Distance(x.Position, s.Position) < Range + x.Design.Radius);
            if (supplied && s.AmmoMax > 0 && s.Ammo < s.AmmoMax)
                s.Ammo = Math.Min(s.AmmoMax, s.Ammo + Math.Max(1, (int)MathF.Ceiling(s.AmmoMax * 0.1f)));
            if (supplied && s.MissileMax > 0 && s.Missiles < Missiles.Max(sim, s))
                s.Missiles = Math.Min(Missiles.Max(sim, s), s.Missiles + Math.Max(1, s.MissileMax / 10));
            if (outpost && s.HullHp < s.HullMax) s.HullHp = MathF.Min(s.HullMax, s.HullHp + s.HullMax * OutpostRepair);
        }
    }
}

/// <summary>Dev gemi enkazı (görev 177): taranınca ya filoya katılır (bedeli ödenirse) ya da parça ve kredi verir.</summary>
public static class Derelicts
{
    public const float Reach = 30f, ScanTime = 8f, ClaimShare = 0.25f, SalvageShare = 0.12f, StartHull = 0.35f;
    public static readonly string[] Designs = { "heavy_cruiser", "fleet_carrier", "battleship" };

    public static void OnEnter(Simulation sim) => Generate(sim, sim.CurrentSystem);

    /// <summary>Sistemin enkazını (varsa) bir kez üret: oyuncu girince ya da keşif gemisi varınca (görev 218).</summary>
    public static void Generate(Simulation sim, StarSystem sys)
    {
        if (sys.Danger < 1 || sim.Mech.Derelicts.Any(d => d.System == sys.Id) || sim.Mech.DerelictChecked.Contains(sys.Id)) return;
        sim.Mech.DerelictChecked.Add(sys.Id);
        var rng = new Random(unchecked(sim.Galaxy.Seed * 197 + sys.Id * 613));
        if (rng.NextDouble() >= 0.08 + 0.05 * sys.Danger) return;
        var pool = Designs.Where(id => id != "battleship" || sys.Danger >= 3).ToList();
        string design = pool[rng.Next(pool.Count)];
        float ang = (float)(rng.NextDouble() * MathF.Tau), r = 200 + (float)rng.NextDouble() * 200;
        var pos = sys.StarPosition + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * r;
        sim.Mech.Derelicts.Add(new Derelict(sys.Id, pos.X, pos.Y, design, ang, false));
    }

    public static IEnumerable<Derelict> Here(Simulation sim) => sim.Mech.Derelicts.Where(d => d.System == sim.CurrentSystem.Id);

    public static Derelict? Near(Simulation sim, Ship p) =>
        Here(sim).FirstOrDefault(d => !d.Done && Vector2.Distance(new Vector2(d.X, d.Y), p.Position) < Reach * (LongScan.Has(p) ? 1.6f : 1f));

    /// <summary>Tarama adımı; enkaz taranıyorsa true (anomaliden sonra, gezegenden önce).</summary>
    public static bool Step(Simulation sim, float dt)
    {
        if (sim.PlayerShip is not { } p || !p.Control.Scan || Near(sim, p) is not { } d) { sim.Mech.DerelictProgress = 0; return false; }
        sim.Mech.DerelictProgress += dt * p.CrewFactor;
        if (sim.Mech.DerelictProgress >= ScanTime) Claim(sim, d);
        return true;
    }

    public static float ClaimCost(ShipDesign d) => MathF.Round(Fleet.Price(d) * ClaimShare);

    public static void Claim(Simulation sim, Derelict d)
    {
        sim.Mech.DerelictProgress = 0;
        int i = sim.Mech.Derelicts.IndexOf(d);
        if (i >= 0) sim.Mech.Derelicts[i] = d with { Done = true };
        var design = Fleet.FindDesign(sim, d.Design);
        Career.Add(sim, "derelicts");
        if (design is null) { sim.Credits += 500; sim.Mech.LastDerelict = "scrap|500|"; return; }
        float cost = ClaimCost(design);
        if (Fleet.HasRoom(sim, design) && sim.Credits >= cost)
        {
            sim.Credits -= cost;
            var ship = Fleet.Add(sim, design, new Vector2(d.X, d.Y), sim.PlayerShip?.Style ?? "");
            ship.HullHp = ship.HullMax * StartHull;
            sim.Mech.LastDerelict = $"ship|{cost}|{design.Blueprint.NameKey}";
            return;
        }
        // yer ya da para yoksa: hurda + iki sağlam silah parçası
        float pay = MathF.Round(Fleet.Price(design) * SalvageShare * sim.Difficulty.Income);
        sim.Credits += pay;
        var guns = design.Parts.Where(x => x.Def.IsGun).Select(x => x.Def.Id).Distinct().ToList();
        var rng = new Random(unchecked(sim.Galaxy.Seed + d.System * 41));
        string got = "";
        for (int k = 0; k < 2 && guns.Count > 0; k++)
        {
            var id = guns[rng.Next(guns.Count)];
            sim.Inventory[id] = sim.Inventory.GetValueOrDefault(id) + 1;
            got = id;
        }
        sim.Mech.LastDerelict = $"scrap|{pay}|{got}";
    }
}

/// <summary>Uzun menzilli tarayıcı (görev 178): sisteme girince komşu sistemler haritada belirir; enkaz menzili artar.</summary>
public static class LongScan
{
    public static bool Has(Ship? p) => p is not null && p.Design.Parts.Any(x => x.Def.HasTag("longscan"));

    public static int OnEnter(Simulation sim)
    {
        if (!Has(sim.PlayerShip)) return 0;
        int n = 0;
        foreach (var nb in sim.Galaxy.Neighbors(sim.CurrentSystem.Id))
            if (!sim.Galaxy[nb].Known) { sim.Galaxy[nb].Known = true; n++; }
        if (n > 0) sim.Mech.LastLongScan = n;
        return n;
    }
}

/// <summary>
/// Kadim kapılar (görev 180, ad yönü "Kadim Kapılar"): yankı anomalisi bazen uzak bir sisteme giden gizli kapıyı açar.
/// Kapı çifti kayıtta "a|b" olarak durur; galaksi seed'den yeniden kurulduğu için yüklemede Apply ile eklenir.
/// </summary>
public static class AncientGates
{
    public const int MinHops = 3;

    public static string Key(int a, int b) => a < b ? $"{a}|{b}" : $"{b}|{a}";

    public static void Apply(Simulation sim)
    {
        foreach (var k in sim.Mech.AncientGates)
        {
            var f = k.Split('|');
            int a = int.Parse(f[0]), b = int.Parse(f[1]);
            Add(sim, a, b);
            Add(sim, b, a);
        }
    }

    private static void Add(Simulation sim, int from, int to)
    {
        var sys = sim.Galaxy[from];
        string id = $"ag{from}_{to}";
        if (sys.Gates.Any(g => g.Id == id)) return;
        var other = sim.Galaxy[to];
        var dir = other.MapPosition - sys.MapPosition;
        dir = dir.LengthSquared() < 1e-4f ? Vector2.UnitX : Vector2.Normalize(dir);
        // normal kapılarla çakışmasın: biraz döndürülmüş, daha içeride
        var rot = new Vector2(dir.X * 0.94f - dir.Y * 0.34f, dir.X * 0.34f + dir.Y * 0.94f);
        sys.Gates.Add(new Gate { Id = id, System = from, ToSystem = to, Position = rot * sim.Galaxy.Def.GateDistance * 0.75f });
    }

    public static bool IsAncient(Gate g) => g.Id.StartsWith("ag");

    /// <summary>Bulunduğun sistemden en az 3 atlama uzaktaki bir sisteme kapı aç. Dönen: hedef sistem ya da -1.</summary>
    public static int Open(Simulation sim, int seed)
    {
        int from = sim.CurrentSystem.Id;
        var far = sim.Galaxy.Systems.Where(s => s.Id != from && Hops(sim, from, s.Id) >= MinHops
                                              && !sim.Mech.AncientGates.Contains(Key(from, s.Id))).ToList();
        if (far.Count == 0) return -1;
        var t = far[new Random(seed).Next(far.Count)];
        sim.Mech.AncientGates.Add(Key(from, t.Id));
        Add(sim, from, t.Id);
        Add(sim, t.Id, from);
        t.Known = true;
        Codex.Unlock(sim, "site:ancient_gate");
        return t.Id;
    }

    private static int Hops(Simulation sim, int a, int b)
    {
        var path = sim.Galaxy.Path(a, b);
        return path is null ? int.MaxValue : path.Count - 1;
    }
}

/// <summary>
/// Cephe çatışması (görev 173): cumhuriyet sistemine girince bazen bir korsan akını ile cumhuriyet filosu çarpışıyor.
/// Oyuncu oradayken akın kırılırsa cumhuriyet itibarı ve kredi ödülü.
/// </summary>
public static class Fronts
{
    public const float Chance = 0.18f, Reward = 450f, RepReward = 6f;

    public static void OnEnter(Simulation sim)
    {
        var sys = sim.CurrentSystem;
        sim.Mech.FrontBand = 0;
        if (sys.Danger < 1 || Reputation.RepublicOf(sim, sys) is null || sim.PlayerShip is not { } p || sim.PirateDesign is null) return;
        var rng = new Random(unchecked(sim.Galaxy.Seed * 389 + sys.Id * 53 + sim.Day * 11));
        if (rng.NextDouble() >= Chance) return;
        float ang = (float)(rng.NextDouble() * MathF.Tau);
        var center = p.Position + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * 230f;
        int before = sim.Mech.BandSerial;
        float scale = BigBattle.FrontScale(Research.Era(sim)); // cephe çağla büyür (MVP eksik raporu madde 1)
        int made = Warbands.LaunchAt(sim, center, (int)MathF.Round((6 + 2 * sys.Danger) * scale));
        if (made == 0) return;
        sim.Mech.FrontBand = sim.Mech.BandSerial;
        // cumhuriyet filosu akının karşısında: 4-6 gemi, tehlikeliyse bir kruvazör
        var armed = sim.ShipyardDesigns.Where(d => d.Parts.Any(x => x.Def.IsGun) && d.Hull.SizeClass <= 2).ToList();
        var owner = sim.Galaxy.Faction(sys.Owner);
        var dir = Vector2.Normalize(center - p.Position);
        var side = new Vector2(-dir.Y, dir.X);
        int n = (int)MathF.Round((4 + sys.Danger / 2) * scale);
        for (int i = 0; i < n && armed.Count > 0; i++)
        {
            var d = armed[(i + sys.Id) % armed.Count];
            var s = sim.Spawn(RaceKit.For(sim, d, owner.ArtStyle), center - dir * 70f + side * ((i - n / 2f) * 12f), MathF.Atan2(dir.Y, dir.X), 0, AiKind.Patrol);
            s.Style = owner.ArtStyle; s.PatrolLife = 300f;
        }
        if (sys.Danger >= 2 && sim.ShipyardDesigns.FirstOrDefault(d => d.Blueprint.Id == "heavy_cruiser") is { } cr)
        {
            var s = sim.Spawn(cr, center - dir * 95f, MathF.Atan2(dir.Y, dir.X), 0, AiKind.Patrol);
            s.Style = owner.ArtStyle; s.PatrolLife = 300f;
        }
        sim.Mech.LastFront = $"start|{made}";
        Round9.Tip(sim, "front");
    }

    public static void Step(Simulation sim)
    {
        int band = sim.Mech.FrontBand;
        if (band == 0) return;
        var info = sim.Mech.Bands.FirstOrDefault(b => b.Id == band);
        bool alive = sim.Ships.Any(s => s.Band == band && !s.Destroyed && !s.Routed && !s.Disabled && !s.Surrendered);
        if (alive && info is not { Broken: true }) return;
        sim.Mech.FrontBand = 0;
        float pay = MathF.Round(Reward * sim.Difficulty.Income);
        sim.Credits += pay;
        if (Reputation.RepublicOf(sim, sim.CurrentSystem) is { } r) Reputation.Add(sim, r, RepReward);
        Career.Add(sim, "fronts");
        sim.Mech.LastFront = $"won|{pay}";
    }
}

/// <summary>Korsan amiral gemisi (görev 172): tehlike 3+ sistemde akını bazen bir korsan kruvazörü yönetir.</summary>
public static class PirateCapitals
{
    public const float Chance = 0.3f;

    public static ShipDesign? Pick(Simulation sim, Random rng)
    {
        if (sim.CurrentSystem.Danger < 3 || rng.NextDouble() >= Chance) return null;
        return sim.ShipyardDesigns.FirstOrDefault(d => d.Blueprint.Id == "heavy_cruiser");
    }
}

/// <summary>İlk kez ipuçları (görev 187): her konu bir kez gösterilir; kayıtta kalır.</summary>
public static class Round9
{
    public static void Tip(Simulation sim, string key)
    {
        if (sim.Mech.Tips.Contains(key)) return;
        sim.Mech.Tips.Add(key);
        sim.Mech.LastTip = key;
    }

    public static void OnEnter(Simulation sim)
    {
        Derelicts.OnEnter(sim);
        LongScan.OnEnter(sim);
        Fronts.OnEnter(sim);
        if (Anomalies.Here(sim).Any()) Tip(sim, "anomaly");
        if (Derelicts.Here(sim).Any(d => !d.Done)) Tip(sim, "derelict");
    }

    public static void Step(Simulation sim, float dt)
    {
        Fronts.Step(sim);
        sim.Mech.SupplyTimer += dt;
        if (sim.Mech.SupplyTimer >= 1f)
        {
            sim.Mech.SupplyTimer = 0;
            FieldSupply.Tick(sim);
            if (sim.PlayerShip is { } p)
            {
                bool brown = p.PowerRatio < 0.999f;
                if (brown && !sim.Mech.Brownout) { sim.Mech.LastBrownout = p.PowerRatio; Tip(sim, "brownout"); }
                sim.Mech.Brownout = brown;
                if (Outposts.Buildable(sim, p) >= 0) Tip(sim, "outpost");
            }
            if (Fleet.Count(sim) >= 6) Tip(sim, "subfleets");
            if (sim.Ships.Any(s => s.Faction == 1 && s.Design.Hull.SizeClass >= 3 && !s.Destroyed)) Tip(sim, "capital");
        }
    }
}
