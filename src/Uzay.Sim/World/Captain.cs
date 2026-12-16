using Uzay.Sim.Flight;

namespace Uzay.Sim.World;

/// <summary>
/// Kaptan seviyesi (görev 98; GDD: kaptanın basit seviyesi). Deneyim kariyer sayaçlarından türetilir (ayrı kayıt yok):
/// ticaret 50 ¢ = 1, korsan 15, yuva 60, sözleşme 30, tarama 20, sinyal 20, kalıntı 40, yazıt 25, ganimet 20, kurtarma 30.
/// Seviye n için gereken toplam: 100 × n(n-1)/2 (2: 100, 3: 300, 4: 600 ...), en çok 10.
/// Seviye başına: satış fiyatı +%1, onarım -%2; 3. ve 6. seviyede filo sınırı +1 (komutan olmadan da).
/// </summary>
public static class Captain
{
    public const int MaxLevel = 10;

    public static float Xp(Simulation sim) =>
        Career.Get(sim, "trade_income") / 50f + sim.PiratesKilled * 15 + sim.NestsDestroyed * 60 + sim.ContractsCompleted * 30
        + Career.Get(sim, "scans") * 20 + Career.Get(sim, "signals") * 20 + Career.Get(sim, "ruins") * 40
        + Career.Get(sim, "inscriptions") * 25 + Career.Get(sim, "prizes") * 20 + Career.Get(sim, "rescues") * 30
        + Career.Get(sim, "scout_reports") * 15;

    public static float Needed(int level) => 100f * level * (level - 1) / 2f;

    public static int Level(Simulation sim)
    {
        float xp = Xp(sim);
        int l = 1;
        while (l < MaxLevel && xp >= Needed(l + 1)) l++;
        return l;
    }

    public static float SellFactor(Simulation sim) => 1f + 0.01f * (Level(sim) - 1)+.02f*sim.Mech.CommandSkills[7];
    public static float RepairFactor(Simulation sim) => 1f - 0.02f * (Level(sim) - 1)-.03f*sim.Mech.CommandSkills[6];
    public static int FleetBonus(Simulation sim) => (Level(sim) >= 6 ? 2 : Level(sim) >= 3 ? 1 : 0)+sim.Mech.CommandSkills[13];

    public static void Step(Simulation sim)
    {
        int l = Level(sim);
        if (l > sim.Mech.CaptainLevelSeen) { sim.Mech.CaptainLevelSeen = l; sim.Mech.NewCaptainLevel = l; }
    }
}

/// <summary>
/// Subay deneyimi (görev 99; GDD: subay gelişimi, MVP basit hali). Pilot hızlı uçtukça (saniyede 1, hız 8 üstü),
/// topçu oyuncunun isabetleriyle (isabet başına 2), mühendis kalkan dolarken (saniyede 1) ve kit/onarımla deneyim kazanır.
/// 400 deneyimde 2., 1200'de 3. seviye.
/// </summary>
public static class OfficerXp
{
    public static readonly float[] Thresholds = { 0, 0, 400, 1200 };

    public static void Add(Simulation sim, OfficerRole role, float xp)
    {
        if (Officers.Get(sim, role) is not { } o || o.Level >= 3) return;
        float v = sim.Mech.OfficerXp.GetValueOrDefault(o.Name) + xp;
        sim.Mech.OfficerXp[o.Name] = v;
        if (v < Thresholds[o.Level + 1]) return;
        int i = sim.Officers.IndexOf(o);
        sim.Officers[i] = o with { Level = o.Level + 1 };
        sim.Mech.LastPromotion = o.Name;
        Career.Add(sim, "promotions");
    }

    public static float Progress(Simulation sim, Officer o) =>
        o.Level >= 3 ? 1f : Math.Clamp((sim.Mech.OfficerXp.GetValueOrDefault(o.Name) - Thresholds[o.Level]) / (Thresholds[o.Level + 1] - Thresholds[o.Level]), 0f, 1f);

    public static void Step(Simulation sim, float dt)
    {
        if (sim.PlayerShip is not { } p) return;
        if (p.Velocity.Length() > 8f) Add(sim, OfficerRole.Pilot, dt);
        if (p.ShieldMax > 0 && p.Shield < p.ShieldMax - 0.01f && p.ShieldRegenTimer <= 0) Add(sim, OfficerRole.Engineer, dt);
        if (sim.Mech.RepairKitTimer > 0) Add(sim, OfficerRole.Engineer, dt * 3);
    }

    /// <summary>Oyuncu mermisi isabet etti (CombatModel.TryHit).</summary>
    public static void OnPlayerHit(Simulation sim) => Add(sim, OfficerRole.Gunner, 2f);
}
