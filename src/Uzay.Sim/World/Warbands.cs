using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;

namespace Uzay.Sim.World;

/// <summary>
/// Büyük çatışmalar (görev 97; kullanıcı: "büyük ölçekte eğlenceli olacak"; GDD: YZ'ler arası savaş, oyuncu taraf tutar).
/// Takvimle (6-10 dk) tehlike 1+ sistemde bir korsan akın filosu gelir: 4 + 2 × tehlike gemi (en çok 10), karışık roller.
/// Cumhuriyet sisteminde akından 8 sn sonra 3-4 gemilik devriye yetişir (dost, oyuncunun tarafında savaşır, 150 sn sonra çekilir).
/// Korsan sisteminde devriye gelmez: yalnız oyuncu ve filosu. Sahipsiz sistemde 2 gemilik devriye.
/// Devriyenin düşürdüğü korsanın ödülü de oyuncuya yazılır (varsayım: cumhuriyet ödülü paylaşır).
/// </summary>
public static class Warbands
{
    public const float MinInterval = 240f;
    public const float MaxInterval = 420f;
    public const float PatrolDelay = 8f;
    public const float PatrolLife = 150f;

    public static int Size(StarSystem sys) => Math.Min(10, 4 + 2 * sys.Danger);

    /// <summary>Akın gücü filoya göre (görev 146): her 2 filo gemisine +1 korsan, en çok 14.</summary>
    public static int Size(Simulation sim, StarSystem sys) => Math.Min(22, Size(sys) + Fleet.Count(sim) / 2 + Math.Max(0, Research.Era(sim) - 2) + Aftermath.WarbandExtra(sim)); // çağla büyür (görev 311)

    public static void Step(Simulation sim, float dt)
    {
        foreach (var s in sim.Ships.Where(s => s.Ai == AiKind.Patrol && !s.Destroyed).ToList())
        {
            s.PatrolLife -= dt;
            if (s.PatrolLife <= 0 && CombatModel.FindNearestHostile(s, sim, 400f) is null) sim.Remove(s);
        }
        if (sim.Mech.PatrolTimer > 0)
        {
            sim.Mech.PatrolTimer -= dt;
            if (sim.Mech.PatrolTimer <= 0) { sim.Mech.PatrolTimer = -1; SpawnPatrol(sim); }
        }
        if (!sim.PiratesEnabled || sim.PirateDesign is null || sim.PlayerShip is null || sim.CurrentSystem.Danger < 1) return;
        if (SoftStart.Protected(sim, sim.CurrentSystem.Id)) return; // yumuşak başlangıç (Cosmoteer C10)
        if (Aftermath.Pacified(sim, sim.CurrentSystem)) return; // yatışmış bölgede akın yok (14.12)
        if (Aftermath.Lull(sim)) return; // amiral gemisi kaybından sonra kısa sükûnet (14.12)
        if (sim.Mech.WarbandTimer < 0) sim.Mech.WarbandTimer = MinInterval + (float)sim.EventRng.NextDouble() * (MaxInterval - MinInterval);
        sim.Mech.WarbandTimer -= dt / Round19.WarbandDelay(sim); // işaretçili sistemde akınlar seyrek (görev 446)
        if (sim.Mech.WarbandTimer > 0) return;
        sim.Mech.WarbandTimer = -1;
        Launch(sim);
    }

    /// <summary>Akın filosunu oyuncunun 110 birim ötesine çıkarır; devriyeyi takvime koyar. Döner: korsan sayısı.</summary>
    public static int Launch(Simulation sim, int? count = null)
    {
        if (sim.PlayerShip is not { } p) return 0;
        int n = count ?? Size(sim, sim.CurrentSystem);
        float ang = (float)(sim.EventRng.NextDouble() * MathF.Tau);
        var center = p.Position + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * 110f;
        int made = LaunchAt(sim, center, n);
        var kind = sim.Galaxy.Faction(sim.CurrentSystem.Owner).Kind;
        if (kind != FactionKind.Pirate) sim.Mech.PatrolTimer = PatrolDelay * Round25.PatrolFactor(sim);
        sim.Mech.LastWarband = $"{made}|{(kind == FactionKind.Pirate ? 0 : 1)}";
        Career.Add(sim, "warbands");
        return made;
    }

    /// <summary>Verilen noktada akın filosu kurar (lider, ezeli düşman, tehlike 3+ ise bazen korsan kruvazörü). Döner: gemi sayısı.</summary>
    public static int LaunchAt(Simulation sim, Vector2 center, int n)
    {
        if (sim.PlayerShip is not { } p) return 0;
        var toP = p.Position - center;
        float ang = MathF.Atan2(toP.Y, toP.X) + MathF.PI;
        int made = 0, band = ++sim.Mech.BandSerial, leader = 0;
        if (PirateCapitals.Pick(sim, sim.EventRng) is { } cap)
        {
            string pstyle = sim.Galaxy.Def.Factions.FirstOrDefault(f => f.Kind == FactionKind.Pirate)?.ArtStyle ?? "";
            var s = sim.Spawn(RaceKit.For(sim, cap, pstyle, always: true), center - Vector2.Normalize(toP + new Vector2(0.01f, 0)) * 20f, ang + MathF.PI, 1, AI.AiKind.Pirate);
            s.Style = pstyle;
            s.Band = band; s.Leader = true; leader = s.Id; made++;
            Nemesis.OnWarband(sim, s);
        }
        for (int i = 0; i < n; i++)
        {
            var off = new Vector2((i % 4 - 1.5f) * 9f, (i / 4) * 9f);
            if (sim.SpawnPirateAt(center + off, ang + MathF.PI) is { } s)
            {
                made++;
                s.Band = band;
                // akın lideri (görev 132): ilk gemi
                if (leader == 0) { s.Leader = true; leader = s.Id; Nemesis.OnWarband(sim, s); }
            }
        }
        if (made > 0) sim.Mech.Bands.Add(new BandInfo(band, made, leader, false));
        return made;
    }

    /// <summary>Devriye: sistemin cumhuriyet üslubunda, silahlı tersane tasarımlarından.</summary>
    public static int SpawnPatrol(Simulation sim)
    {
        if (sim.PlayerShip is not { } p) return 0;
        if (Elders.ClosedHere(sim)) return Elders.SpawnGuards(sim, 2); // kapalı sistemde devriye yerine Kül nöbetçisi
        var armed = sim.ShipyardDesigns.Where(d => d.Parts.Any(x => x.Def.IsGun) && d.Hull.SizeClass <= 2).ToList();
        if (armed.Count == 0) return 0;
        var owner = sim.Galaxy.Faction(sim.CurrentSystem.Owner);
        int n = owner.Kind == FactionKind.Republic ? 3 + (sim.CurrentSystem.Danger <= 1 ? 1 : 0) : 2;
        var from = sim.CurrentSystem.Gates.OrderBy(g => Vector2.DistanceSquared(g.Position, p.Position)).FirstOrDefault()?.Position ?? p.Position - new Vector2(120, 0);
        var dir = Vector2.Normalize(p.Position - from + new Vector2(0.01f, 0));
        string style = owner.Kind == FactionKind.Republic ? owner.ArtStyle
            : sim.Galaxy.Def.Factions.FirstOrDefault(f => f.Kind == FactionKind.Republic)?.ArtStyle ?? "";
        for (int i = 0; i < n; i++)
        {
            var d = armed[(i + sim.Day) % armed.Count];
            var s = sim.Spawn(RaceKit.For(sim, d, style), from + dir * 15f + new Vector2(i * 8f, (i % 2) * 8f), MathF.Atan2(dir.Y, dir.X), 0, AiKind.Patrol);
            s.Style = style;
            s.PatrolLife = PatrolLife;
        }
        return n;
    }
}

/// <summary>Kayıp filo gemisi işareti (görev 105, karar 324): bildirim + haritada sistem işareti, 10 gün ya da yerine gidince kalkar.</summary>
public static class LostShips
{
    public const int KeepDays = 10;

    public static void OnLost(Simulation sim, Ship s)
    {
        sim.Mech.LostMarkers.Add(new LostMarker(sim.CurrentSystem.Id, s.Position.X, s.Position.Y, sim.Day, s.Design.Blueprint.NameKey));
        if (sim.Mech.LostMarkers.Count > 8) sim.Mech.LostMarkers.RemoveAt(0);
    }

    public static void Step(Simulation sim)
    {
        var p = sim.PlayerShip;
        // filo enkazı kurtarma (görev 270): enkaza varınca değerin bir kısmı ve bir parça geri gelir
        if (p is not null)
            foreach (var m in sim.Mech.LostMarkers.Where(m => m.System == sim.CurrentSystem.Id && (m.X != 0 || m.Y != 0) && Vector2.Distance(p.Position, new Vector2(m.X, m.Y)) < 15f).ToList())
                Round12.SalvageWreck(sim, m);
        sim.Mech.LostMarkers.RemoveAll(m => sim.Day - m.Day > KeepDays
            || (p is not null && m.System == sim.CurrentSystem.Id && (m.X != 0 || m.Y != 0) && Vector2.Distance(p.Position, new Vector2(m.X, m.Y)) < 15f));
    }
}

/// <summary>6. tur adımlarını tek yerden çağırır (Simulation.Step sonu).</summary>
public static class Round6
{
    public static void Step(Simulation sim, float dt)
    {
        FieldRepair.Step(sim, dt);
        OfficerXp.Step(sim, dt);
        Captain.Step(sim);
        Scouting.Step(sim, dt);
        Signals.Step(sim, dt);
        Warbands.Step(sim, dt);
        LostShips.Step(sim);
        Contracts.StepEscorts(sim);
    }
}
