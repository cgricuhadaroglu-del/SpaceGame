using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Flight;

namespace Uzay.Sim.World;

/// <summary>
/// Keşif emri (görev 104; GDD: keşif + otomatik filo). Filo gemisi bir kapıdan çıkar, karşı sistemi gezer ve döner.
/// Yolculuk 90 sn + tehlike × 30 sn. Dönüşte sistem "gezilmiş" sayılır (haritada sahibi, tehlikesi, istasyonları görünür,
/// rota oradan geçebilir) ve komşuları belirir. Tehlike 2+ sistemde gemi tehlike × %12 olasılıkla kaybolur.
/// Dönen gemi oyuncu neredeyse onun yanına katılır (filo sistemler arası özetle izlenir).
/// </summary>
public static class Scouting
{
    public const float BaseTime = 90f;
    public const float PerDanger = 30f;
    public const float LossPerDanger = 0.12f;

    /// <summary>Kapı seçimi: gezilmemiş komşuya giden ilk kapı; yoksa null.</summary>
    public static Gate? SuggestGate(Simulation sim) =>
        sim.CurrentSystem.Gates.FirstOrDefault(g => !sim.Galaxy[g.ToSystem].Visited && !sim.Mech.Scouts.Any(s => s.ToSystem == g.ToSystem))
        ?? null;

    public const int AutoHops = 5;

    public static bool Send(Simulation sim, Ship ship, bool auto = false)
    {
        ship.ScoutAuto = auto;
        if (ship.Ai != AiKind.Wingman || !CanScout(sim, ship) || SuggestGate(sim) is not { } gate) return false;
        ship.Order = FleetOrder.Scout;
        ship.ScoutGate = gate.Id;
        return true;
    }

    /// <summary>Kayıtta adıyla geri kurulabilen tasarımlar keşfe çıkar (özel tasarım çıkmaz).</summary>
    public static bool CanScout(Simulation sim, Ship ship) =>
        sim.ShipyardDesigns.Any(d => d.Blueprint.Id == ship.Design.Blueprint.Id) || sim.PirateDesign?.Blueprint.Id == ship.Design.Blueprint.Id
        || sim.PirateVariants.Any(d => d.Blueprint.Id == ship.Design.Blueprint.Id) || RaceKit.Find(sim, ship.Design.Blueprint.Id) is not null;

    internal static void Depart(Simulation sim, Ship ship, Gate gate)
    {
        var to = sim.Galaxy[gate.ToSystem];
        float time = (BaseTime + PerDanger * to.Danger) * Research.ScoutTime(sim);
        sim.Mech.Scouts.Add(new ScoutTrip(ship.Design.Blueprint.Id, ship.HullHp, ship.FleetSlot, sim.CurrentSystem.Id, to.Id, time, ship.Style, ship.ScoutAuto, 0));
        sim.Remove(ship);
    }

    public static void Step(Simulation sim, float dt)
    {
        // kapıya varanlar sistemden çıkar (YZ döngüsü dışında)
        foreach (var s in sim.Ships.Where(s => s.Ai == AiKind.Wingman && s.Order == FleetOrder.Scout && !s.Destroyed).ToList())
        {
            var gate = sim.CurrentSystem.Gates.FirstOrDefault(g => g.Id == s.ScoutGate);
            if (gate is not null && Vector2.Distance(gate.Position, s.Position) < sim.Galaxy.Def.GateRadius * 0.7f) Depart(sim, s, gate);
        }
        var list = sim.Mech.Scouts;
        for (int i = list.Count - 1; i >= 0; i--)
        {
            var t = list[i];
            float left = t.Timer - dt;
            if (left > 0) { list[i] = t with { Timer = left }; continue; }
            list.RemoveAt(i);
            var sys = sim.Galaxy[t.ToSystem];
            double roll = new Random(unchecked(sim.Galaxy.Seed * 17 + t.ToSystem * 4099 + sim.Day)).NextDouble();
            bool lost = sys.Danger >= 2 && roll < LossPerDanger * sys.Danger * Research.ScoutLoss(sim);
            sys.Visited = true; sys.Known = true;
            foreach (var n in sim.Galaxy.Neighbors(sys.Id)) sim.Galaxy[n].Known = true;
            Codex.OnEnterSystem(sim, sys);
            Exploration10.OnScout(sim, sys);
            Career.Add(sim, "scout_reports");
            sim.Mech.LastScoutReport = $"{(lost ? "lost" : "ok")}|{sys.Name}|{sys.Danger}|{sys.Stations.Count}|{(sys.NestAlive ? 1 : 0)}|{(sys.Ruin is not null || sys.Mega is not null || sys.InscribedGate is not null ? 1 : 0)}";
            if (lost)
            {
                sim.Mech.LostMarkers.Add(new LostMarker(sys.Id, 0, 0, sim.Day, t.Design));
                Career.Add(sim, "fleet_lost");
                continue;
            }
            // otomatik keşif (görev 151): gezilmemiş komşu varsa dönmeden devam eder
            if (t.Auto && t.Hops + 1 < AutoHops)
            {
                var next = sim.Galaxy.Neighbors(sys.Id).Select(n => sim.Galaxy[n])
                    .FirstOrDefault(n => !n.Visited && !sim.Mech.Scouts.Any(x => x.ToSystem == n.Id));
                if (next is not null)
                {
                    float time = (BaseTime + PerDanger * next.Danger) * Research.ScoutTime(sim);
                    sim.Mech.Scouts.Add(t with { FromSystem = sys.Id, ToSystem = next.Id, Timer = time, Hops = t.Hops + 1 });
                    continue;
                }
            }
            var design = sim.ShipyardDesigns.FirstOrDefault(d => d.Blueprint.Id == t.Design)
                ?? (sim.PirateDesign?.Blueprint.Id == t.Design ? sim.PirateDesign : null)
                ?? sim.PirateVariants.FirstOrDefault(d => d.Blueprint.Id == t.Design)
                ?? RaceKit.Find(sim, t.Design);
            if (design is null || sim.PlayerShip is not { } p) continue;
            var s = Fleet.Add(sim, design, p.Position - new Vector2(12, 0), t.Style);
            s.HullHp = MathF.Min(t.HullHp, s.HullMax);
            s.Order = FleetOrder.Escort;
        }
    }
}
