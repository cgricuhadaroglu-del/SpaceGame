using Uzay.Sim.Data;
using Uzay.Sim.Ships;

namespace Uzay.Sim.World;

/// <summary>
/// Başlangıç senaryoları (karar 339: 3-4 senaryo). Oyuncu gemisi zaten başlangıç istasyonunda doğmuşken uygulanır:
/// gemiyi senaryonun gemisiyle değiştirir, krediyi (zorlukla çarpılmış başlangıç kredisi × senaryo çarpanı),
/// ambarı, itibarı ve mürettebatı ayarlar, istenirse ilk sözleşmeyi kabul eder.
/// </summary>
public static class Scenarios
{
    public static ScenarioDef? Find(Simulation sim, string? id) =>
        sim.Economy.Scenarios.FirstOrDefault(s => s.Id == id) ?? sim.Economy.Scenarios.FirstOrDefault();

    public static void Apply(Simulation sim, ScenarioDef sc, ShipDesign? design)
    {
        if (design is not null) sim.ReplacePlayerShip(design);
        sim.Credits = MathF.Round(sim.Credits * sc.Credits);
        var p = sim.PlayerShip;
        if (p is not null)
            foreach (var (g, v) in sc.Cargo)
                if (sim.Economy.Goods.Any(x => x.Id == g)) p.AddCargo(g, MathF.Min(v, p.CargoFree));
        if (sc.Reputation != 0 && Reputation.RepublicOf(sim, sim.CurrentSystem) is { } r) Reputation.Add(sim, r, sc.Reputation);
        if (sc.Crew >= 0) sim.CrewTotal = sc.Crew;
        if (p is not null && sc.Contract.Length > 0 && sim.DockedStation(p) is { } st)
        {
            var offer = Contracts.Offers(sim, st).FirstOrDefault(o => o.IsBounty == (sc.Contract == "hunt"));
            if (offer is not null) Contracts.Accept(sim, p, st, offer);
        }
        sim.ScenarioId = sc.Id;
    }
}
