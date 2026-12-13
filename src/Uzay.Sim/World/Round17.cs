using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;

namespace Uzay.Sim.World;

/// <summary>Korsan armadası (görev 394-397): kayıtta. Kalan süre saniye; Ships savaş başlayınca dolar.</summary>
public sealed record ArmadaState(int System, float Timer, int Era, bool Engaged = false, List<int>? Ships = null, bool Wave2 = false);

/// <summary>
/// 17-18. tur (görev 377-426): sabit silah gimbal teknolojisi, taret servoları, filo doktrinleri, dron kipi,
/// onarım ışınının kalkan doldurması, seçkinin takviye çağrısı, devriye ölçeği, haritalama ödülleri, korsan armadası.
/// </summary>
public static class Round17
{
    public const float GimbalTech = 20f, ServoFactor = 1.5f;
    public const float BomberBig = 1.6f, BomberSmall = 0.6f, FighterSmall = 1.2f;
    public static readonly string[] DoctrineKeys = { "DOCTRINE_NONE", "DOCTRINE_ASSAULT", "DOCTRINE_DEFENSE", "DOCTRINE_SWIFT" };
    public static readonly float[] MapMilestones = { 0.25f, 0.5f, 0.75f, 1f };
    public static readonly float[] MapRewards = { 15, 25, 35, 50 };
    public const float StarTypeResearch = 5f, ArmadaTime = 900f, ArmadaReach = 400f;

    // ---- teknolojiler (görev 382-383)
    /// <summary>Sabit silah gimbal açısı (derece): bizim gemilerde t_gimbal ile 20°.</summary>
    public static float Gimbal(Simulation sim, Ship s, float baseDeg) =>
        s.Faction == 0 && Research.Has(sim, "t_gimbal") ? MathF.Max(baseDeg, GimbalTech) : baseDeg;

    public static float TurnRate(Simulation sim, Ship s) => s.Faction == 0 && Research.Has(sim, "t_servos") ? ServoFactor : 1f;

    // ---- doktrin (görev 384-386)
    public static TradeResult SetDoctrine(Simulation sim, int d)
    {
        if (d < 0 || d >= DoctrineKeys.Length) return TradeResult.NoMarket;
        if (sim.PlayerShip is not { } p || sim.DockedStation(p) is null) return TradeResult.NotDocked;
        sim.Mech.Doctrine = d;
        return TradeResult.Ok;
    }

    /// <summary>Kare başı (Abilities.Apply'dan sonra): doktrin çarpanları oyuncu ve filoya.</summary>
    public static void Apply(Simulation sim)
    {
        int d = sim.Mech.Doctrine;
        if (d == 0) return;
        var mine = Fleet.Members(sim).ToList();
        if (sim.PlayerShip is { } p) mine.Add(p);
        foreach (var s in mine)
            switch (d)
            {
                case 1: s.DamageBonus *= 1.1f; s.ShieldBonus *= 0.9f; break;      // saldırı
                case 2: s.ShieldBonus *= 1.2f; s.DamageBonus *= 0.95f; break;     // savunma
                case 3: s.EvadeBonus += 0.08f; s.DamageBonus *= 0.95f; break;     // çevik
            }
    }

    // ---- dron kipi (görev 387)
    /// <summary>Dron isabet çarpanı: avcı kipinde küçüklere, bombacı kipinde büyüklere güçlü.</summary>
    public static float DroneFactor(Simulation sim, Projectile p, Ship target)
    {
        if (p.Faction != 0 || sim.FindShip(p.OwnerId) is not { Ai: AiKind.Drone }) return 1f;
        bool big = target.Design.Hull.SizeClass >= 2;
        return sim.Mech.DroneBomber ? (big ? BomberBig : BomberSmall) : (big ? 1f : FighterSmall);
    }

    // ---- onarım ışını kalkanı (görev 389)
    public static void BeamShield(Ship target, float rate, float dt)
    {
        if (target.ShieldMax > 0) target.Shield = MathF.Min(target.ShieldMax, target.Shield + rate * dt);
    }

    // ---- seçkin takviye (görev 390)
    private static void EliteCalls(Simulation sim)
    {
        foreach (var s in sim.Ships.ToList())
        {
            if (!s.Elite || s.Called || s.Destroyed || s.Faction != 1 || s.HullHp > s.HullMax * 0.5f) continue;
            s.Called = true;
            int n = 0;
            for (int k = 0; k < 2; k++)
            {
                var off = new Vector2(MathF.Cos(s.Angle + MathF.PI + k), MathF.Sin(s.Angle + MathF.PI + k)) * (s.Design.Radius + 30f);
                if (sim.SpawnPirateAt(s.Position + off, s.Angle) is { } r) { r.Band = s.Band; n++; }
            }
            if (n > 0) sim.Mech.LastEliteCall = n;
        }
    }

    // ---- haritalama (görev 392-393)
    private static void Mapping(Simulation sim)
    {
        int total = sim.Galaxy.Systems.Count;
        if (total == 0) return;
        int scanned = sim.Galaxy.Systems.Count(s => s.Scanned);
        while (sim.Mech.MapMilestone < MapMilestones.Length && scanned >= MathF.Ceiling(total * MapMilestones[sim.Mech.MapMilestone]))
        {
            float r = MapRewards[sim.Mech.MapMilestone];
            sim.Mech.ResearchExtra += r;
            sim.Credits += MathF.Round(r * 40 * sim.Difficulty.Income);
            sim.Mech.MapMilestone++;
            sim.Mech.LastMapMilestone = sim.Mech.MapMilestone;
            Career.Add(sim, "map_milestones");
        }
        foreach (var sys in sim.Galaxy.Systems)
        {
            if (!sys.Scanned || sim.Mech.StarTypes.Contains(sys.StarType)) continue;
            sim.Mech.StarTypes.Add(sys.StarType);
            sim.Mech.ResearchExtra += StarTypeResearch;
            sim.Mech.LastStarType = sys.StarType;
        }
    }

    // ---- korsan armadası (görev 394-397)
    /// <summary>3. çağdan sonra her yeni çağda bir kez: bir cumhuriyet sistemine armada yürür.</summary>
    public static void MaybeArmada(Simulation sim)
    {
        int era = Research.Era(sim);
        if (era < 3 || sim.Mech.ArmadaEra >= era || sim.Mech.Armada is not null || !sim.PiratesEnabled) return;
        var pool = sim.Galaxy.Systems.Where(s => s.Id != sim.CurrentSystem.Id && s.Stations.Count > 0 && Reputation.RepublicOf(sim, s) is not null).ToList();
        if (pool.Count == 0) return;
        var target = pool[(int)((uint)unchecked(sim.Galaxy.Seed * 13 + era * 7919) % (uint)pool.Count)];
        sim.Mech.ArmadaEra = era;
        sim.Mech.Armada = new ArmadaState(target.Id, ArmadaTime, era);
        target.Known = true;
        sim.Mech.LastArmada = "warn|" + target.Name;
    }

    /// <summary>Sisteme girişte (Round11.OnEnter): armada buradaysa savaş başlar.</summary>
    public static void OnEnter(Simulation sim)
    {
        if (sim.Mech.Armada is not { Engaged: false } a || a.System != sim.CurrentSystem.Id || sim.PlayerShip is not { } p) return;
        int before = sim.Ships.Count;
        Warbands.Launch(sim, 10 + 2 * a.Era);
        var ids = sim.Ships.Skip(before).Where(s => s.Faction == 1).Select(s => s.Id).ToList();
        if (ids.Count > 0 && sim.FindShip(ids[0]) is { } flag)
        {
            Round13.Scale(sim, flag);
            if (!flag.Elite) { flag.Elite = true; flag.Threat *= Round13.EliteDamage; flag.Toughness *= Round13.EliteTough; Round15.RollTrait(sim, flag); }
        }
        sim.Mech.Armada = a with { Engaged = true, Ships = ids };
        sim.Mech.LastArmada = "engaged|" + sim.CurrentSystem.Name;
    }

    private static void StepArmada(Simulation sim, float dt)
    {
        if (sim.Mech.Armada is not { } a) return;
        if (a.Engaged)
        {
            if (a.System != sim.CurrentSystem.Id) { sim.Mech.Armada = a with { Engaged = false, Ships = null }; return; } // kaçtı: armada yerinde bekler
            if (a.Ships is { } ids && ids.All(id => sim.FindShip(id) is not { Destroyed: false, Disabled: false }))
            {
                float pay = MathF.Round(2000 * a.Era * (a.Wave2 ? 1.5f : 1f) * sim.Difficulty.Income);
                Round19.Gift(sim, a.Era); // cumhuriyet armağanı (görev 442)
                sim.Credits += pay;
                sim.Mech.ResearchExtra += 30;
                if (Reputation.RepublicOf(sim, sim.CurrentSystem) is { } r) Reputation.Add(sim, r, 15);
                Career.Add(sim, "armadas");
                sim.Mech.ArmadasWon++;
                sim.Mech.Armada = null;
                sim.Mech.LastArmada = $"won|{pay}";
            }
            return;
        }
        float t = a.Timer - dt;
        if (t <= 0)
        {
            // yağma: o cumhuriyetin istasyonları stok kaybeder
            var sys = sim.Galaxy[a.System];
            foreach (var st in sys.Stations) foreach (var m in st.Market) m.Stock *= 0.6f;
            sim.Mech.Armada = null;
            sim.Mech.LastArmada = "raided|" + sys.Name;
            return;
        }
        sim.Mech.Armada = a with { Timer = t };
    }

    /// <summary>Kare adımı (Round13.Step'ten).</summary>
    public static void Step(Simulation sim, float dt)
    {
        StepArmada(sim, dt);
        sim.Mech.Tick17 += dt;
        if (sim.Mech.Tick17 < 1f) return;
        sim.Mech.Tick17 = 0;
        EliteCalls(sim);
        Mapping(sim);
        MaybeArmada(sim);
    }
}
