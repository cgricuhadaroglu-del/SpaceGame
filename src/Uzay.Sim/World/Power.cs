namespace Uzay.Sim.World;

/// <summary>
/// Savaşta enerji dağılımı (görev 93; GDD "basit savaş enerji dağılımı"). Yalnız oyuncu gemisi.
/// Dengeli: çarpan yok. Silah: hasar +%25, kalkan dolumu -%40, itki -%15. Kalkan: dolum +%80, hasar -%20, itki -%15.
/// Motor: itki +%30, en yüksek hız +%15, hasar -%20, kalkan dolumu -%20. Officers.Apply'dan sonra çarpılır.
/// </summary>
public static class Power
{
    public const int Modes = 4;
    public static readonly string[] Keys = { "POWER_BALANCED", "POWER_WEAPONS", "POWER_SHIELDS", "POWER_ENGINES" };

    public static (float dmg, float shield, float thrust, float speed) Factors(int mode) => mode switch
    {
        1 => (1.25f, 0.6f, 0.85f, 1f),
        2 => (0.8f, 1.8f, 0.85f, 1f),
        3 => (0.8f, 0.8f, 1.3f, 1.15f),
        _ => (1f, 1f, 1f, 1f),
    };

    public static void Cycle(Simulation sim) => sim.Mech.PowerMode = (sim.Mech.PowerMode + 1) % Modes;

    public static void Apply(Simulation sim)
    {
        if (sim.PlayerShip is not { } p) return;
        var (d, sh, th, sp) = Factors(sim.Mech.PowerMode);
        p.DamageBonus *= d;
        p.ShieldBonus *= sh;
        p.ThrustBonus *= th;
        p.SpeedFactor *= sp;
        p.ShieldBonus *= Research.ShieldRegen(sim);
    }
}

/// <summary>
/// Sahada onarım kiti (görev 96; GDD: iki kademeli onarım malzemesi, MVP yalnız kit). "repair_kit" malı ambarda taşınır.
/// Kullanınca 6 sn içinde gövdenin %30'u dolar; sonunda kopmuş ilk parça yerine takılır. Savaşta da kullanılabilir.
/// </summary>
public static class FieldRepair
{
    public const string Good = "repair_kit";
    public const float Duration = 6f;
    public const float HullShare = 0.3f;

    public static bool Needed(Flight.Ship p) => p.HullHp < p.HullMax - 0.5f || p.PartHp.Any(h => h <= 0);

    public static TradeResult Use(Simulation sim)
    {
        if (sim.PlayerShip is not { } p) return TradeResult.NotDocked;
        if (p.CargoOf(Good) < 1) return TradeResult.NotEnoughCargo;
        if (sim.Mech.RepairKitTimer > 0 || !Needed(p)) return TradeResult.NotSold;
        p.AddCargo(Good, -1);
        sim.Mech.RepairKitTimer = Duration;
        Career.Add(sim, "kits_used");
        return TradeResult.Ok;
    }

    public static void Step(Simulation sim, float dt)
    {
        if (sim.Mech.RepairKitTimer <= 0) return;
        if (sim.PlayerShip is not { } p) { sim.Mech.RepairKitTimer = 0; return; }
        float step = MathF.Min(dt, sim.Mech.RepairKitTimer);
        p.HullHp = MathF.Min(p.HullMax, p.HullHp + p.HullMax * Research.KitShare(sim) * step / Duration);
        sim.Mech.RepairKitTimer -= step;
        if (sim.Mech.RepairKitTimer > 0) return;
        sim.Mech.RepairKitTimer = 0;
        for (int i = 0; i < p.PartHp.Length; i++)
            if (p.PartHp[i] <= 0) { p.RestorePart(i); break; }
    }
}
