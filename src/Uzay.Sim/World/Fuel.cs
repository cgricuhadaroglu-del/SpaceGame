using System.Numerics;

namespace Uzay.Sim.World;

/// <summary>
/// Hafif yakıt (kullanıcı kararı 14.12 02:58Z, Q69-70 / Q473-474): kapılar ücretsiz; yalnız kapısız uzun atlamalar yakıt yer.
/// Uzak atlama (J, görev grubuna atlama): atlama başına <see cref="PerHop"/>; işaretçi atlaması: <see cref="BeaconCost"/>.
/// Yakıt ambarda "fuel" malıdır: istasyonlardan alınır, gaz devlerinin yakınında yavaş uçarak toplanır (<see cref="Skim"/>).
/// Hile kipindeki tanrı modu yakıt harcamaz.
/// </summary>
public static class Fuel
{
    public const string Good = "fuel";
    public const float PerHop = 1f;
    public const float BeaconCost = 2f;
    /// <summary>Gaz devi toplama: saniyede birim, menzil (gezegen yarıçapına eklenir), en yüksek hız.</summary>
    public const float SkimRate = 0.25f, SkimReach = 40f, SkimSpeed = 8f;

    public static float Have(Simulation sim) => sim.PlayerShip?.CargoOf(Good) ?? 0f;

    public static float ForHops(int hops) => MathF.Max(0, hops) * PerHop;

    private static bool Free(Simulation sim) => sim.Mech.God;

    /// <summary>Yeterli yakıt varsa düşer ve true döner; yoksa uyarı bırakır.</summary>
    public static bool TryPay(Simulation sim, float amount)
    {
        if (amount <= 0 || Free(sim)) return true;
        if (sim.PlayerShip is not { } p) return false;
        if (p.CargoOf(Good) + 0.001f < amount) { sim.Mech.LastFuel = "need|" + amount.ToString("0", System.Globalization.CultureInfo.InvariantCulture); return false; }
        p.AddCargo(Good, -amount);
        Career.Add(sim, "fuel_used", amount);
        return true;
    }

    /// <summary>Uzak atlamanın yakıtı yeter mi (atlama sayısı yol uzunluğundan).</summary>
    public static bool CanRemote(Simulation sim, int target)
    {
        if (Free(sim)) return true;
        var path = sim.Galaxy.Path(sim.CurrentSystem.Id, target);
        return path is not null && Have(sim) + 0.001f >= ForHops(path.Count); // Galaxy.Path başlangıcı içermez
    }

    /// <summary>Gaz devine yakın ve yavaşsa yakıt toplar (her adım; ucuz). Toplanan gezegenin sırası ya da -1.</summary>
    public static int Skim(Simulation sim, float dt)
    {
        if (sim.PlayerShip is not { Destroyed: false } p || sim.Battle is not null) return -1;
        if (p.Velocity.Length() > SkimSpeed || p.CargoFree < SkimRate * dt) return -1;
        var sys = sim.CurrentSystem;
        for (int i = 0; i < sys.Planets.Count; i++)
        {
            var pl = sys.Planets[i];
            if (pl.Type != "gas") continue;
            if (Vector2.Distance(Surveys.PlanetPos(sys, pl), p.Position) > pl.Size + SkimReach) continue;
            p.AddCargo(Good, SkimRate * dt);
            sim.Mech.FuelSkim += SkimRate * dt;
            if (sim.Mech.FuelSkim >= 1f) { sim.Mech.FuelSkim -= 1f; Career.Add(sim, "fuel_skimmed"); }
            return i;
        }
        return -1;
    }
}
