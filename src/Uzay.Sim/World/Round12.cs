using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;

namespace Uzay.Sim.World;

/// <summary>
/// 12. tur (görev 252-276) savaş ve keşif kuralları: yıldız tipine göre kalkan, nokta savunmanın dron vurması,
/// torpido sıçrama hasarı, asteroitlerin mermi kesmesi, as serisi, filo enkazı kurtarma, rol sıralı diziliş.
/// </summary>
public static class Round12
{
    /// <summary>Yıldız tipi → kalkan dolum çarpanı (görev 263): sıcak yıldız güç verir, kızıl cüce zayıflatır.</summary>
    public static float StarShield(string star) => star switch
    {
        "blue" => 1.2f, "white" => 1.1f, "orange" => 0.95f, "red" => 0.85f, _ => 1f,
    };

    public const float PdDroneDamage = 8f, TorpedoSplashRadius = 14f, TorpedoSplash = 0.35f;
    public const int AceStreak = 3;
    public const float AceMorale = 4f, WreckShare = 0.25f;

    /// <summary>Kare başı (Round7.Apply sonunda): yıldız kalkanı oyuncu ve filoya.</summary>
    public static void Apply(Simulation sim)
    {
        float k = StarShield(sim.CurrentSystem.StarType);
        if (k == 1f) return;
        if (sim.PlayerShip is { } p) p.ShieldBonus *= k;
        foreach (var s in Fleet.Members(sim)) s.ShieldBonus *= k;
    }

    /// <summary>Nokta savunma (görev 255): güdümlü mermi yoksa menzildeki düşman dronunu vurur.</summary>
    public static Vector2? PdShootDrone(Simulation sim, Ship s, PartDef def)
    {
        Ship? best = null; float bd = def.Range * def.Range;
        foreach (var o in sim.Ships)
        {
            if (o.Ai != AiKind.Drone || o.Destroyed || o.Faction == s.Faction) continue;
            float d = Vector2.DistanceSquared(o.Position, s.Position);
            if (d < bd) { bd = d; best = o; }
        }
        if (best is null) return null;
        best.LastHitBy = s.Id;
        CombatModel.ApplyHit(sim, best, best.Position, -1, PdDroneDamage, DamageType.Energy, "point_defense");
        return best.Position;
    }

    /// <summary>Torpido sıçraması (görev 258): isabet noktasının çevresindeki diğer düşmanlara azalan hasar.</summary>
    public static void TorpedoSplashAt(Simulation sim, Projectile p, Ship hitShip, Vector2 at, float dmg)
    {
        if (p.WeaponId != "torpedo_launcher") return;
        foreach (var o in sim.Ships.ToList())
        {
            if (o == hitShip || o.Destroyed || o.Faction == p.Faction || o.Ai == AiKind.Trader) continue;
            float d = Vector2.Distance(o.Position, at) - o.Design.Radius;
            if (d > TorpedoSplashRadius) continue;
            float k = 1f - Math.Clamp(d / TorpedoSplashRadius, 0f, 1f) * 0.6f;
            CombatModel.ApplyHit(sim, o, o.Position, -1, dmg * TorpedoSplash * k * o.SplashTaken, DamageType.Explosive, "torpedo_splash");
        }
    }

    /// <summary>Asteroit mermiyi keser (görev 257): siper olarak kullanılabilir.</summary>
    public static bool BlockedByRock(Simulation sim, Vector2 at) => BlockedByRock(sim.CurrentSystem.Asteroids, at);

    internal static bool BlockedByRock(List<Asteroid> rocks, Vector2 at)
    {
        foreach (var a in rocks)
            if (Vector2.DistanceSquared(a.Position, at) < a.Radius * a.Radius * 0.8f) return true;
        return false;
    }

    /// <summary>As serisi (görev 259): bir savaşta 3. düşüşte tayfa morali yükselir.</summary>
    public static void OnKill(Simulation sim, Ship killer)
    {
        if (sim.Battle is not { } b) return;
        if (b.Kills.GetValueOrDefault(killer.Id) == AceStreak)
        {
            sim.Morale = MathF.Min(100, sim.Morale + AceMorale);
            Career.Add(sim, "aces");
            sim.Mech.LastAce = killer.Id == sim.PlayerShipId ? "" : killer.CustomName is { Length: > 0 } cn ? cn : killer.Design.Blueprint.NameKey;
        }
    }

    /// <summary>Kayıp filo gemisinin enkazı (görev 270): değerin %25'i ve tasarımdan bir parça.</summary>
    public static void SalvageWreck(Simulation sim, LostMarker m)
    {
        var d = sim.ShipyardDesigns.FirstOrDefault(x => x.Blueprint.NameKey == m.NameKey)
                ?? sim.PirateVariants.FirstOrDefault(x => x.Blueprint.NameKey == m.NameKey);
        float pay = d is null ? 200 : MathF.Round(Fleet.Price(d) * WreckShare);
        sim.Credits += pay;
        string part = "";
        if (d is { Parts.Count: > 0 })
        {
            var pick = d.Parts.Where(x => x.Def.Category is not PartCategory.Bridge).OrderByDescending(x => x.Def.Price).FirstOrDefault()?.Def;
            if (pick is not null) { part = pick.Id; sim.Inventory[part] = sim.Inventory.GetValueOrDefault(part) + 1; }
        }
        Career.Add(sim, "wrecks_recovered");
        sim.Mech.LastWreckSalvage = $"{m.NameKey}|{pay}|{part}";
    }

    /// <summary>Rol sıralı diziliş (görev 254): ağır gemiler öne/ortaya, taşıyıcı ve destek arkaya; yuva sırası buna göre.</summary>
    public static void RankSlots(Simulation sim)
    {
        var order = Fleet.Members(sim)
            .OrderBy(s => s.Design.Parts.Any(p => p.Def.Category == PartCategory.Hangar || p.Def.RepairRate > 0) ? 1 : 0)
            .ThenByDescending(s => s.MaxWeaponRange > 0 ? s.Design.Hull.SizeClass : -1)
            .ThenBy(s => s.FleetSlot).ToList();
        for (int i = 0; i < order.Count; i++) order[i].FleetSlot = i;
        sim.Mech.LastRanked = order.Count;
    }
}
