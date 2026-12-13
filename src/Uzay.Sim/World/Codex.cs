using Uzay.Sim.Flight;

namespace Uzay.Sim.World;

/// <summary>
/// Ansiklopedi (karar 335, 460): kartlar keşfettikçe açılır. Kimlik biçimi "kategori:id",
/// ör. "faction:republic_a", "star:red", "planet:gas", "station:mining", "good:crystal", "part:turret", "site:gate".
/// </summary>
public static class Codex
{
    public static readonly string[] Categories = { "faction", "species", "lore", "unique", "site", "star", "planet", "station", "hull", "crew", "good", "part" };

    public static bool Unlock(Simulation sim, string id) => sim.CodexUnlocked.Add(id);

    public static bool IsUnlocked(Simulation sim, string id) => sim.CodexUnlocked.Contains(id);

    /// <summary>Sisteme girince: sahip, yıldız, gezegenler, istasyon türleri, kapı, yuva.</summary>
    public static void OnEnterSystem(Simulation sim, StarSystem sys)
    {
        var f = sim.Galaxy.Faction(sys.Owner);
        if (f.Kind != Data.FactionKind.None) Unlock(sim, "faction:" + f.Id);
        Unlock(sim, "star:" + sys.StarType);
        foreach (var p in sys.Planets) Unlock(sim, "planet:" + p.Type);
        foreach (var st in sys.Stations) Unlock(sim, "station:" + StationKind(st));
        if (sys.Gates.Count > 0) Unlock(sim, "site:gate");
        if (sys.HasNest) Unlock(sim, "site:nest");
        if (sys.Asteroids.Count > 0) Unlock(sim, "site:asteroids");
        if (sys.Hazard is { } hz) Unlock(sim, "site:" + hz.Kind);
        if (sys.Nebula is { } nb) Unlock(sim, "site:nebula_" + nb.Kind);
    }

    /// <summary>Saniyede bir: ambardaki mallar, gemideki ve depodaki parçalar.</summary>
    public static void OnTick(Simulation sim)
    {
        if (sim.PlayerShip is { } p)
        {
            foreach (var (g, v) in p.Cargo) if (v > 0.05f) Unlock(sim, "good:" + g);
            foreach (var part in p.Design.Parts) Unlock(sim, "part:" + part.Def.Id);
        }
        foreach (var (id, n) in sim.Inventory) if (n > 0) Unlock(sim, "part:" + id);
        // görev 68: gövdeler (görülen her gemi), mürettebat rolleri, ajanlar, kule, kurtarma sinyali
        foreach (var s in sim.Ships) Unlock(sim, "hull:" + s.Design.Hull.Id);
        if (sim.CrewTotal > 0) Unlock(sim, "crew:crew");
        foreach (var o in sim.Officers) Unlock(sim, "crew:" + o.Role.ToString().ToLowerInvariant());
        if (Career.Get(sim, "spy_missions") > 0) Unlock(sim, "crew:agents");
        if (sim.Towers.Count > 0) Unlock(sim, "site:tower");
        if (sim.Beacons.Count > 0) Unlock(sim, "site:beacon");
        if (sim.PiratesKilled > 0) Unlock(sim, "faction:pirates");
    }

    /// <summary>İstasyon türü: arketip; başlangıç istasyonları için kimlikten.</summary>
    public static string StationKind(Station st)
    {
        if (!string.IsNullOrEmpty(st.Def.Kind)) return st.Def.Kind;
        return st.Id.Contains("forge") ? "forge" : st.Id.Contains("mining") ? "mining" : "trade";
    }
}
