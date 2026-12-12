namespace Uzay.Sim.World;

/// <summary>
/// Ücretsiz demo (karar 374-376): sınırlı kum havuzu. Küçük galaksi (12 sistem), temel gemiler (4 tasarım, 3 gövde),
/// iki başlangıç senaryosu. Orun (ilk tür) ve tüm temel sistemler açık. Demo kaydı tam sürümde aynen devam eder:
/// kayıtta DemoMode bayrağı yalnız bilgi içindir, tam sürüm yüklerken sınırları kaldırır (karar 376).
/// Demo derlemesi Godot özellik etiketi "demo" ile ayrılır (export ön ayarı "Windows Demo").
/// </summary>
public static class DemoMode
{
    public const int SystemCount = 12;
    public static readonly string[] Ships = { "light_scout", "mining_barge", "heavy_hauler", "patrol_corvette" };
    public static readonly string[] Hulls = { "hull_scout", "hull_hauler", "hull_corvette" };
    public static readonly string[] Scenarios = { "pilot", "trader" };

    public static bool AllowsHull(Simulation sim, string hullId) => !sim.DemoMode || Hulls.Contains(hullId);
    public static bool AllowsScenario(bool demo, string id) => !demo || Scenarios.Contains(id);

    /// <summary>Demo sınırlarını uygular: tersanede yalnız demo gemileri kalır.</summary>
    public static void Apply(Simulation sim)
    {
        sim.DemoMode = true;
        sim.ShipyardDesigns.RemoveAll(d => !Ships.Contains(d.Blueprint.Id));
    }
}
