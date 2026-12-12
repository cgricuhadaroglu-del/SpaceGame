using System.Numerics;
using Uzay.Sim.AI;

namespace Uzay.Sim.World;

/// <summary>
/// Bağlamsal ipuçları (karar 392, danışman karakter yok): şu an geçerli olan ipucu kimlikleri, önem sırasıyla.
/// Arayüz her ipucunu bir kez gösterir (görülenler ayar dosyasında), ayarlardan kapatılabilir. Metin TIP_&lt;ID&gt;.
/// </summary>
public static class Tips
{
    public static readonly string[] All =
    {
        "low_hull", "no_ammo", "wanted", "disabled_ship", "contraband", "wages_owed", "crew_short",
        "cargo_full", "fleet_retreating", "near_gate", "first_wreck", "rich_station",
    };

    public static IEnumerable<string> Active(Simulation sim)
    {
        if (sim.PlayerShip is not { } p) yield break;
        if (p.HullHp < p.HullMax * 0.4f) yield return "low_hull";
        if (p.AmmoMax > 0 && p.Ammo == 0) yield return "no_ammo";
        if (sim.Wanted.Count > 0) yield return "wanted";
        if (Prize.Nearby(sim, p) is not null) yield return "disabled_ship";
        if (Law.ContrabandAmount(sim, p) > 0) yield return "contraband";
        if (sim.WagesOwed > 0) yield return "wages_owed";
        if (p.Crew >= 0 && p.Crew < Crew.Needed(p)) yield return "crew_short";
        if (p.CargoCapacity > 0 && p.CargoFree < 0.5f) yield return "cargo_full";
        if (Fleet.Members(sim).Any(s => s.FleetState == FleetState.Retreating && !s.HoldAtStation)) yield return "fleet_retreating";
        if (sim.CurrentSystem.Gates.Any(g => Vector2.Distance(g.Position, p.Position) < sim.Galaxy.Def.GateRadius * 3)) yield return "near_gate";
        if (sim.CurrentSystem.Wrecks.Any(w => Vector2.Distance(w.Position, p.Position) < 60)) yield return "first_wreck";
        if (sim.Credits >= 3000 && Fleet.Count(sim) == 0) yield return "rich_station";
    }

    /// <summary>Görülmemiş ilk geçerli ipucu, yoksa null.</summary>
    public static string? Next(Simulation sim, ICollection<string> seen) =>
        Active(sim).FirstOrDefault(id => !seen.Contains(id));
}
