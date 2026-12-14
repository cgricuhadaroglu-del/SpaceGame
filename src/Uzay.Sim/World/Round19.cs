using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;

namespace Uzay.Sim.World;

/// <summary>
/// 19-20. tur (görev 427-476): dron kanadı, ikmal bölmesi, çekici ışın, hızlı onarım, savaş ivmesi,
/// armadanın ikinci dalgası ve cumhuriyet armağanı, derin uzay işaretçileri.
/// </summary>
public static class Round19
{
    public const float TractorRange = 30f, SupplyRange = 60f, SupplyTick = 2f, RapidRepair = 1.5f;
    public const int SupplyAmmo = 3, MomentumMax = 5;
    public const float MomentumStep = 0.02f, MomentumDecay = 10f;
    public const float BeaconCost = 1500f, BeaconResearchPerMinute = 0.5f;
    public const int BeaconMax = 10;
    public const float SecondWaveAt = 0.4f;

    // ---- teknoloji kancaları (görev 430-436)
    /// <summary>Hangar kapasitesi: t_drone_wings ile bizim gemilerde +1 dron (hangar başına).</summary>
    public static int HangarBonus(Simulation sim, Ship s, int hangars) => s.Faction == 0 && Research.Has(sim, "t_drone_wings") ? hangars : 0;

    public static float RepairFactor(Simulation sim, Ship s) => s.Faction == 0 ? (Research.Has(sim, "t_rapid_repair") ? RapidRepair : 1f) * TechWeb.RepairFactor(sim) : 1f;

    public static bool HasAlive(Ship s, string tag)
    {
        for (int i = 0; i < s.Design.Parts.Count; i++)
            if (s.Design.Parts[i].Def.HasTag(tag) && s.IsPartAlive(i)) return true;
        return false;
    }

    /// <summary>Ganimet toplama menzili: çekici ışın varsa 30 birim (görev 433).</summary>
    public static float PickupRange(Ship s) => HasAlive(s, "tractor") ? TractorRange : Salvage.PickupRange;

    /// <summary>İkmal bölmesi (görev 431-432): 2 sn'de bir menzildeki dostlara 3'er mermi.</summary>
    private static void Supply(Simulation sim)
    {
        foreach (var s in sim.Ships)
        {
            if (s.Destroyed || s.Faction != 0 || !HasAlive(s, "supply")) continue;
            foreach (var o in sim.Ships)
            {
                if (o.Destroyed || o.Faction != 0 || !o.UsesAmmo || o.Ammo >= o.AmmoMax) continue;
                if (Vector2.Distance(o.Position, s.Position) > SupplyRange + o.Design.Radius) continue;
                int add = Math.Min(SupplyAmmo, o.AmmoMax - o.Ammo);
                o.Ammo += add;
                Career.Add(sim, "supplied", add);
            }
        }
    }

    // ---- savaş ivmesi (görev 437-439)
    public static void OnKill(Simulation sim, Ship dead)
    {
        if (dead.Faction == 0 || sim.Battle is null) return;
        if (sim.FindShip(dead.LastHitBy) is not { Faction: 0 }) return;
        sim.Mech.Momentum = Math.Min(MomentumMax, sim.Mech.Momentum + 1);
        sim.Mech.MomentumTimer = MomentumDecay;
        if (sim.Mech.Momentum == MomentumMax) Career.Add(sim, "momentum_max");
    }

    public static float MomentumFactor(Simulation sim) => 1f + MomentumStep * sim.Mech.Momentum;

    /// <summary>Kare başı (ApplyAll içinde): ivme hasar çarpanı.</summary>
    public static void Apply(Simulation sim)
    {
        if (sim.Mech.Momentum <= 0) return;
        float k = MomentumFactor(sim);
        foreach (var s in Fleet.Members(sim)) s.DamageBonus *= k;
        if (sim.PlayerShip is { } p) p.DamageBonus *= k;
    }

    // ---- armada ikinci dalga ve armağan (görev 440-443)
    /// <summary>Armada savaşında ilk dalganın %60'ı düşünce ikinci dalga bir kez gelir.</summary>
    public static void ArmadaWave(Simulation sim)
    {
        if (sim.Mech.Armada is not { Engaged: true, Wave2: false, Ships: { } ids } a || ids.Count == 0) return;
        int alive = ids.Count(id => sim.FindShip(id) is { Destroyed: false, Disabled: false });
        if (alive > ids.Count * SecondWaveAt) return;
        if (sim.Mech.Big is not null) return; // büyük savaş dalgaları BigBattle.Step'te
        int before = sim.Ships.Count;
        Warbands.Launch(sim, 4 + a.Era);
        var add = sim.Ships.Skip(before).Where(s => s.Faction == 1).Select(s => s.Id).ToList();
        sim.Mech.Armada = a with { Wave2 = true, Ships = ids.Concat(add).ToList() };
        sim.Mech.LastArmada = "wave2|" + add.Count;
    }

    /// <summary>Armada yenilince cumhuriyet armağanı: çağına uygun, kilidi açık bir parça (görev 442).</summary>
    public static string? Gift(Simulation sim, int era)
    {
        var pool = Research.Techs.Where(t => t.Era == Math.Clamp(era, 1, Research.MaxEra) && Research.Has(sim, t.Id)).SelectMany(t => t.Parts).Distinct().OrderBy(x => x).ToList();
        if (pool.Count == 0) pool = Research.Techs.Where(t => t.Era <= era).SelectMany(t => t.Parts).Distinct().OrderBy(x => x).ToList();
        if (pool.Count == 0) return null;
        string part = pool[(int)((uint)unchecked(sim.Galaxy.Seed * 31 + era * 101) % (uint)pool.Count)];
        sim.Inventory[part] = sim.Inventory.GetValueOrDefault(part) + 1;
        sim.Mech.LastGift = part;
        return part;
    }

    // ---- derin uzay işaretçileri (görev 444-447)
    public static TradeResult CanBeacon(Simulation sim)
    {
        var sys = sim.CurrentSystem;
        if (sim.Mech.Beacons.Contains(sys.Id)) return TradeResult.Busy;
        if (sim.Mech.Beacons.Count >= BeaconMax) return TradeResult.NoSpace;
        if (!sys.Scanned) return TradeResult.NeedsResearch;
        if (sim.Credits < BeaconCost) return TradeResult.NotEnoughCredits;
        return TradeResult.Ok;
    }

    public static TradeResult Beacon(Simulation sim)
    {
        var r = CanBeacon(sim);
        if (r != TradeResult.Ok) return r;
        sim.Credits -= BeaconCost;
        sim.Mech.Beacons.Add(sim.CurrentSystem.Id);
        // iki atlama içindeki sistemler haritada belirir
        foreach (var n in sim.Galaxy.Neighbors(sim.CurrentSystem.Id).ToList())
        {
            sim.Galaxy[n].Known = true;
            foreach (var m in sim.Galaxy.Neighbors(n)) sim.Galaxy[m].Known = true;
        }
        Career.Add(sim, "beacons");
        return TradeResult.Ok;
    }

    /// <summary>İşaretçili sistemde akın filoları daha geç gelir (görev 446).</summary>
    public static float WarbandDelay(Simulation sim) => sim.Mech.Beacons.Contains(sim.CurrentSystem.Id) ? 1.5f : 1f;

    public static void Step(Simulation sim, float dt)
    {
        if (sim.Mech.MomentumTimer > 0)
        {
            sim.Mech.MomentumTimer -= dt;
            if (sim.Mech.MomentumTimer <= 0 || sim.Battle is null) { sim.Mech.Momentum = 0; sim.Mech.MomentumTimer = 0; }
        }
        sim.Mech.Tick19 += dt;
        if (sim.Mech.Tick19 < SupplyTick) return;
        float tick = sim.Mech.Tick19;
        sim.Mech.Tick19 = 0;
        Supply(sim);
        ArmadaWave(sim);
        sim.Mech.ResearchExtra += BeaconResearchPerMinute / 60f * tick * sim.Mech.Beacons.Count;
    }
}
