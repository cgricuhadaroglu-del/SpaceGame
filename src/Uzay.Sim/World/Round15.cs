using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;

namespace Uzay.Sim.World;

/// <summary>
/// 15-16. tur (görev 327-376) savaş kuralları: kalkan çöküşü, korsanların karşı uyumu, seçkin ödülü ve nitelikleri,
/// dört yeni destek teknolojisi, ön hat dizilişi, hedef işaretleme, aegis kalkanı.
/// </summary>
public static class Round15
{
    public const float BreakTime = 2f, BreakBonus = 1.1f, PaintBonus = 1.1f, TargetingRear = 1.3f;
    public const float BountyPerEra = 300f, BountyRep = 3f, AegisDelay = 0.5f, DroneSwarm = 1.3f;
    public const int Vanguard = 5;

    public static readonly string[] EliteTraits = { "armored", "sharp", "swift" };

    /// <summary>Seçkin niteliği (görev 344): zırhlı, keskin nişancı, hızlı. Belirlenimci.</summary>
    public static void RollTrait(Simulation sim, Ship s)
    {
        uint h = unchecked((uint)(s.Id * 374761393u) ^ (uint)sim.Galaxy.Seed);
        s.EliteTrait = (int)(h % 3) + 1;
        switch (s.EliteTrait)
        {
            case 1: s.Toughness *= 1.2f; break;
            case 2: s.Threat *= 1.15f; break;
            case 3: s.ThrustBonus *= 1.3f; break;
        }
    }

    /// <summary>Kalkan çöktü (görev 333): 2 sn boyunca gelen hasar +%10.</summary>
    public static void OnShieldBreak(Simulation sim, Ship s, Vector2 at)
    {
        s.ShieldBreakTimer = BreakTime;
        sim.Emit(new CombatEvent(CombatEventKind.ShieldBreak, s.Position, s.Id, Radius: s.Design.Radius));
        if (s.Id == sim.PlayerShipId) sim.Mech.LastShieldBreak = true;
    }

    /// <summary>Kalkan dolum gecikmesi çarpanı (aegis, görev 343).</summary>
    public static float RegenDelay(Ship s) => s.HasAegis ? AegisDelay : 1f;

    /// <summary>Ek isabet çarpanı (Round13.HitFactor içinden).</summary>
    public static float HitFactor(Simulation sim, Projectile p, Ship ship)
    {
        float k = 1f;
        if (ship.ShieldBreakTimer > 0) k *= BreakBonus;
        if (p.Faction == 0 && sim.Mech.Painting && sim.PlayerShip is { } pl && (pl.Control.TargetId ?? pl.CurrentTargetId) == ship.Id) k *= PaintBonus;
        return k;
    }

    public static float RearBonus(Simulation sim, Projectile p) =>
        p.Faction == 0 && Research.Has(sim, "t_targeting") ? TargetingRear : Round13.RearBonus;

    /// <summary>Sertleştirilmiş gövde (t_hardened): bizim gemilerde baskı ve yanık yarıya.</summary>
    public static float HardenedFactor(Simulation sim, Ship s) => s.Faction == 0 && Research.Has(sim, "t_hardened") ? 0.5f : 1f;

    /// <summary>
    /// Korsanların karşı uyumu (görev 335; karar: yapay zekâ karşı tepki verir). Çağ 2'den sonra korsanlar
    /// filonun savunmasına bakar: kalkan ağırsa kinetik, zırh ağırsa enerji silahlı çeşidi daha sık seçer.
    /// </summary>
    public static ShipDesign Counter(Simulation sim, ShipDesign pick, Random rng)
    {
        if (sim.Mech.PirateCounter is not (0 or 1) || sim.PirateVariants.Count == 0 || rng.NextDouble() > 0.35) return pick;
        var want = sim.Mech.PirateCounter == 0 ? DamageType.Kinetic : DamageType.Energy;
        var pool = sim.PirateVariants.Append(sim.PirateDesign!).Where(d => MainType(d) == want).ToList();
        return pool.Count == 0 ? pick : pool[rng.Next(pool.Count)];
    }

    public static DamageType? MainType(ShipDesign d) =>
        d.Parts.Where(p => p.Def.IsGun && p.Def.Damage > 0).GroupBy(p => p.Def.DamageType)
            .OrderByDescending(g => g.Sum(p => p.Def.Damage * p.Def.SustainedRate)).Select(g => (DamageType?)g.Key).FirstOrDefault();

    /// <summary>Filonun savunma eğilimi: 0 kalkan ağır (kinetik karşı), 1 zırh ağır (enerji karşı), -1 yok.</summary>
    public static int Lean(Simulation sim)
    {
        if (Research.Era(sim) < 2) return -1;
        var ours = Fleet.Members(sim).ToList();
        if (sim.PlayerShip is { } p) ours.Add(p);
        float shield = ours.Sum(s => s.ShieldMax);
        float armor = ours.Sum(s => s.Design.Parts.Where(x => x.Def.Category == PartCategory.Armor).Sum(x => x.Def.Hp));
        if (shield > armor * 1.3f) return 0;
        if (armor > shield * 1.3f) return 1;
        return -1;
    }

    /// <summary>Seçkin ödülü (görev 336): cumhuriyet sisteminde kredi ve itibar.</summary>
    public static void Bounty(Simulation sim)
    {
        var r = Reputation.RepublicOf(sim, sim.CurrentSystem);
        if (r is null) return;
        float pay = MathF.Round(BountyPerEra * Research.Era(sim) * sim.Difficulty.Income);
        sim.Credits += pay;
        Reputation.Add(sim, r, BountyRep);
        Career.Add(sim, "bounties");
        sim.Mech.LastBounty = $"{r}|{pay}";
    }

    /// <summary>Ön hat dizilişi (görev 341): yerindeki her gemi oyuncuyu %5 korur (en çok %25).</summary>
    public static void ApplyVanguard(Simulation sim, int inPlace)
    {
        if (sim.PlayerShip is not { } p) return;
        p.Toughness = sim.Mech.Formation == Vanguard ? 1f + MathF.Min(0.25f, 0.05f * inPlace) : 1f;
    }

    /// <summary>Kare adımı (Round13.Step'ten).</summary>
    public static void Step(Simulation sim, float dt)
    {
        foreach (var s in sim.Ships)
            if (s.ShieldBreakTimer > 0) s.ShieldBreakTimer = MathF.Max(0, s.ShieldBreakTimer - dt);
        sim.Mech.Tick15 += dt;
        if (sim.Mech.Tick15 < 1f) return;
        sim.Mech.Tick15 = 0;
        sim.Mech.PirateCounter = Lean(sim);
        // hedef işaretleme (görev 342): odak ateşi açık ve filoda/oyuncuda uzun menzilli tarayıcı
        bool paint = false;
        if (sim.Mech.FocusFire)
        {
            var ours = Fleet.Members(sim).ToList();
            if (sim.PlayerShip is { } p) ours.Add(p);
            paint = ours.Any(s => s.Design.Parts.Select((x, i) => (x, i)).Any(t => t.x.Def.HasTag("longscan") && s.PartHp[t.i] > 0));
        }
        sim.Mech.Painting = paint;
        // sürü dronları (t_swarm_drones)
        if (Research.Has(sim, "t_swarm_drones"))
            foreach (var d in sim.Ships)
                if (d.Ai == AiKind.Drone && d.Faction == 0) d.DamageBonus = DroneSwarm;
    }
}
