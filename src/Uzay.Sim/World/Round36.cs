using System.Numerics;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;

namespace Uzay.Sim.World;

/// <summary>
/// Rol ekipmanı ve motor çeşitliliği (v0.44, kullanıcı 13.12 19:51-19:52Z: "motor çeşitliliği az", "madenci gerçek madenci olsun").
/// Parça ETİKETİ kuralı taşır: "hot"/"cool" motor ısısı, "selfrepair" kendini onaran parça, "drill_heavy" büyük kayada iki kat,
/// "repair_bay" çatışma dışında yakın filoyu onarır. Kazı/araştırma/ticaret çarpanları (prospector, refinery, archaeology,
/// survey, market, xeno, smuggler, probe) TechWeb'te okunur.
/// </summary>
public static class RoleGear
{
    public const float HotPerThrust = 0.0022f, SelfRepairShare = 0.012f, BigRock = 3.2f, DrillFactor = 2f;
    public const float BayRange = 90f, BayShare = 0.006f;

    public static bool Has(ShipDesign d, string tag) { foreach (var p in d.Parts) if (p.Def.Tags.Contains(tag)) return true; return false; }
    public static bool Has(Ship s, string tag)
    {
        var parts = s.Design.Parts;
        for (int i = 0; i < parts.Count; i++) if (s.IsPartAlive(i) && parts[i].Def.Tags.Contains(tag)) return true;
        return false;
    }

    /// <summary>Sıcak motorların (art yakıcı, ağır itici, titan) saniyelik ısısı; "cool" motorlar ısı üretmez.</summary>
    public static float EngineHeat(ShipDesign d)
    {
        float g = 0;
        foreach (var p in d.Parts) if (p.Def.Category == PartCategory.Engine && p.Def.Tags.Contains("hot")) g += p.Def.Thrust * HotPerThrust;
        return g;
    }

    /// <summary>Büyük kayada ağır matkap iki kat kazar: ek kazı hızı.</summary>
    public static float DrillBonus(Ship ship, Asteroid rock)
    {
        if (rock.Radius < BigRock) return 0f;
        float extra = 0;
        var parts = ship.Design.Parts;
        for (int i = 0; i < parts.Count; i++)
            if (ship.IsPartAlive(i) && parts[i].Def.Tags.Contains("drill_heavy")) extra += parts[i].Def.MineRate * (DrillFactor - 1f);
        return extra;
    }

    /// <summary>Saniyede bir: kendini onaran parçalar ve onarım atölyesi.</summary>
    public static void StepSecond(Simulation sim)
    {
        bool calm = sim.Battle is null;
        foreach (var s in sim.Ships)
        {
            if (s.Destroyed) continue;
            var parts = s.Design.Parts;
            for (int i = 0; i < parts.Count; i++)
            {
                var def = parts[i].Def;
                if (s.PartHp[i] > 0 && s.PartHp[i] < def.Hp && def.Tags.Contains("selfrepair"))
                    s.PartHp[i] = MathF.Min(def.Hp, s.PartHp[i] + def.Hp * SelfRepairShare);
            }
            if (!calm || s.Faction != 0 || !Has(s, "repair_bay")) continue;
            foreach (var o in sim.Ships)
            {
                if (o.Destroyed || o.Faction != s.Faction || o.HullHp >= o.HullMax) continue;
                if (Vector2.Distance(o.Position, s.Position) > BayRange) continue;
                o.HullHp = MathF.Min(o.HullMax, o.HullHp + o.HullMax * BayShare);
            }
        }
    }
}
