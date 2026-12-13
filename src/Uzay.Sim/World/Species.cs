namespace Uzay.Sim.World;

/// <summary>
/// Uzaylı türleri (GDD MVP: 1 ortak, 1 gizem). Orun: nadir bölgede karakolu olan ortak tür, boşluk kırığı alır.
/// Kül: görünmeyen, yalnız izleri olan gizem türü. Olaylar bir kez olur ve kart olarak gösterilir:
/// "signal" (nadir bölgeye komşu sisteme ilk giriş: belirsiz ipucu, karar 327), "contact" (nadir bölgeye ilk giriş),
/// "ash" (ilk boşluk kırığı ambara girince: tayfa tedirgin, moral -10).
/// </summary>
public static class Species
{
    public const string RareGood = "void_shard";
    /// <summary>Orun şekil dili (görev 76): assets/sprites/variants/orun.</summary>
    public const string OrunStyle = "orun";

    public static StarSystem? RareSystem(Simulation sim) => sim.Galaxy.Systems.FirstOrDefault(s => s.RareZone);

    private static void Fire(Simulation sim, EventRecord rec)
    {
        sim.EventLog.Add(rec);
        if (sim.EventLog.Count > 10) sim.EventLog.RemoveAt(0);
        sim.NewEvent = rec;
    }

    public static void OnEnterSystem(Simulation sim)
    {
        var sys = sim.CurrentSystem;
        if (RareSystem(sim) is not { } rare) return;
        if (sys == rare && !sim.ContactMade)
        {
            sim.ContactMade = true;
            foreach (var s in sim.Galaxy.Def.Species) Codex.Unlock(sim, "species:" + s.Id);
            Codex.Unlock(sim, "site:rare");
            Fire(sim, new EventRecord("contact", "Contact", sys.Name, RareGood));
        }
        else if (!sim.SignalHeard && sim.Galaxy.Neighbors(sys.Id).Contains(rare.Id))
        {
            sim.SignalHeard = true;
            Fire(sim, new EventRecord("signal", "Signal", sys.Name, StationKey: "SYSTEM_NAME_FMT", StationArg: rare.Name));
        }
    }

    public static void Step(Simulation sim)
    {
        if (sim.AshSeen || sim.PlayerShip is not { } p || p.CargoOf(RareGood) <= 0) return;
        sim.AshSeen = true;
        sim.Morale = MathF.Max(0, sim.Morale - 10);
        Fire(sim, new EventRecord("ash", "Ash", sim.CurrentSystem.Name, RareGood, Amount: 10));
    }
}
