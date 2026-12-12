namespace Uzay.Sim.World;

/// <summary>
/// Kapı kapatma (diplomasi olayı, görev 40). Bir cumhuriyet kendi sistemindeki bir kapıyı süreli kapatır; ilişkisi en kötü
/// komşuya giden kapı seçilir. Kilitlenme olmasın diye yalnız en az 2 kapılı sistemlerde ve sistemde bir kapı açıkken olur.
/// O cumhuriyette itibarı "dost" eşiğinin (PassRep) üstünde olan oyuncuya geçiş izni verilir.
/// Hızlı atlama kapalı kapıdan geçen rotayı kullanmaz (varsayım).
/// </summary>
public static class GateClosure
{
    public const float PassRep = 40f;

    public static bool IsClosed(Simulation sim, Gate g) => sim.ClosedGates.TryGetValue(g.Id, out var t) && t > 0;

    /// <summary>Oyuncu bu kapıdan geçemez mi (kapalı ve izin yok).</summary>
    public static bool Blocks(Simulation sim, Gate g)
    {
        if (!IsClosed(sim, g)) return false;
        var owner = sim.Galaxy[g.System].Owner;
        return Reputation.Get(sim, owner) < PassRep;
    }

    public static bool Fits(Simulation sim) =>
        Reputation.RepublicOf(sim, sim.CurrentSystem) is not null
        && sim.CurrentSystem.Gates.Count >= 2
        && sim.CurrentSystem.Gates.All(g => !IsClosed(sim, g));

    /// <summary>Kapıyı kapatır; kapanan kapıyı döndürür.</summary>
    public static Gate? Close(Simulation sim, float seconds, Random rng)
    {
        var sys = sim.CurrentSystem;
        if (!Fits(sim)) return null;
        var owner = sys.Owner;
        var gates = sys.Gates.OrderBy(g => Law.Relation(sim, owner, sim.Galaxy[g.ToSystem].Owner)).ThenBy(_ => rng.Next()).ToList();
        var pick = gates[0];
        sim.ClosedGates[pick.Id] = seconds;
        // karşı taraftaki dönüş kapısı da kapanır
        if (sim.Galaxy[pick.ToSystem].Gates.FirstOrDefault(g => g.ToSystem == sys.Id) is { } back) sim.ClosedGates[back.Id] = seconds;
        return pick;
    }

    public static void Step(Simulation sim, float dt)
    {
        if (sim.ClosedGates.Count == 0) return;
        foreach (var k in sim.ClosedGates.Keys.ToList())
        {
            sim.ClosedGates[k] -= dt;
            if (sim.ClosedGates[k] <= 0) sim.ClosedGates.Remove(k);
        }
    }
}
