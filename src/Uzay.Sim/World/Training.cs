namespace Uzay.Sim.World;

/// <summary>
/// Subay eğitimi (karar Q509 / Q46-47, MVP boşluk raporu madde 3, 14.12).
/// - İstasyonda ücretli eğitim: subaya <see cref="Xp"/> deneyim; her subay günde bir kez, ücret seviyeyle artar.
/// - Komutan ve grup komutanları filonun leşleriyle deneyim kazanır (önceden komutanın deneyim kaynağı yoktu).
/// Seviye eşikleri <see cref="OfficerXp.Thresholds"/> ile aynı; en çok 3. seviye.
/// </summary>
public static class Training
{
    public const float Xp = 150f, CostPerLevel = 400f, KillXp = 12f, DeputyKillXp = 6f;

    public static float Cost(Officer o) => CostPerLevel * o.Level;

    public static bool CanTrain(Simulation sim, Officer o) =>
        o.Level < 3 && sim.Mech.TrainedDay.GetValueOrDefault(o.Name, -1) != sim.Day;

    public static TradeResult Train(Simulation sim, Flight.Ship player, string name)
    {
        if (sim.DockedStation(player) is null) return TradeResult.NotDocked;
        var o = sim.Officers.FirstOrDefault(x => x.Name == name) ?? sim.Mech.Deputies.FirstOrDefault(x => x.Name == name);
        if (o is null) return TradeResult.NotEnoughStock;
        if (!CanTrain(sim, o)) return TradeResult.Busy;
        if (sim.Credits < Cost(o)) return TradeResult.NotEnoughCredits;
        sim.Credits -= Cost(o);
        sim.Mech.TrainedDay[o.Name] = sim.Day;
        Gain(sim, o, Xp);
        Career.Add(sim, "officer_training");
        return TradeResult.Ok;
    }

    /// <summary>Subay ya da grup komutanına deneyim yaz, eşiği geçerse terfi ettir.</summary>
    public static void Gain(Simulation sim, Officer o, float xp)
    {
        if (o.Level >= 3) return;
        float v = sim.Mech.OfficerXp.GetValueOrDefault(o.Name) + xp;
        sim.Mech.OfficerXp[o.Name] = v;
        if (v < OfficerXp.Thresholds[o.Level + 1]) return;
        var up = o with { Level = o.Level + 1 };
        int i = sim.Officers.IndexOf(o);
        if (i >= 0) sim.Officers[i] = up;
        else if ((i = sim.Mech.Deputies.IndexOf(o)) >= 0) sim.Mech.Deputies[i] = up;
        else return;
        sim.Mech.LastPromotion = o.Name;
        Career.Add(sim, "promotions");
    }

    /// <summary>Filonun yeni leşleri komutana ve grup komutanlarına deneyim olur (saniyede bir yeter; ucuz).</summary>
    public static void Step(Simulation sim)
    {
        int kills = Fleet.Members(sim).Sum(s => s.Kills);
        int seen = sim.Mech.FleetKillsSeen;
        sim.Mech.FleetKillsSeen = kills;
        int fresh = kills - seen;
        if (fresh <= 0 || fresh > 50) return; // gemi ayrıldı/katıldı ya da kayıt yüklendi: sıçramayı sayma
        if (Officers.Get(sim, OfficerRole.Commander) is { } c) Gain(sim, c, fresh * KillXp);
        foreach (var d in sim.Mech.Deputies.ToList()) Gain(sim, d, fresh * DeputyKillXp);
    }
}
