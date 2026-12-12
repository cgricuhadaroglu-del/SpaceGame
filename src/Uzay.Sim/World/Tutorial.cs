using System.Numerics;

namespace Uzay.Sim.World;

/// <summary>
/// Rehberli açılış görevi (karar 400, 403): çekirdek döngüyü sırayla öğretir. Her adımın bir koşulu, isteğe bağlı
/// bir hedef noktası (haritada/ekranda işaret) ve küçük ödülü var. Atlanabilir. Metinler TUTORIAL_&lt;n&gt;_TITLE/_TEXT.
/// 0 kalk (istasyon yarıçapının 2,5 katı uzaklaş) → 1 kaz (5 birim maden) → 2 sat (5 birim) → 3 sözleşme al →
/// 4 kapıdan başka sisteme geç → 5 bir korsanı yen ya da ele geçir → bitti.
/// </summary>
public static class Tutorial
{
    public const int Count = 6;
    public const float StepReward = 50f;
    public const float FinalReward = 300f;

    public static bool Active(Simulation sim) => sim.TutorialStep >= 0 && sim.TutorialStep < Count;

    public static void Start(Simulation sim)
    {
        sim.TutorialStep = 0;
        Baseline(sim);
    }

    public static void Skip(Simulation sim) => sim.TutorialStep = -1;

    private static void Baseline(Simulation sim)
    {
        sim.TutorialBaseSystem = sim.CurrentSystem.Id;
        sim.TutorialBase = sim.TutorialStep switch
        {
            2 => sim.GoodsSold,
            5 => sim.PiratesKilled,
            _ => 0,
        };
    }

    private static float Mined(Flight.Ship p, Simulation sim) =>
        sim.Asteroids.Select(a => a.Good).Distinct().Sum(g => p.CargoOf(g));

    public static bool Done(Simulation sim, int step)
    {
        var p = sim.PlayerShip;
        if (p is null) return false;
        return step switch
        {
            0 => sim.NearestStation(p.Position) is not { } st || Vector2.Distance(st.Position, p.Position) > st.Def.Radius * 2.5f,
            1 => Mined(p, sim) >= 5f || p.CargoFree < 0.5f,
            2 => sim.GoodsSold - sim.TutorialBase >= 5,
            3 => sim.Contracts.Count > 0,
            4 => sim.CurrentSystem.Id != sim.TutorialBaseSystem,
            5 => sim.PiratesKilled > sim.TutorialBase,
            _ => false,
        };
    }

    public static void Step(Simulation sim)
    {
        if (!Active(sim) || !Done(sim, sim.TutorialStep)) return;
        sim.TutorialJustDone = sim.TutorialStep;
        sim.Credits += sim.TutorialStep == Count - 1 ? FinalReward : StepReward;
        sim.TutorialStep++;
        if (sim.TutorialStep >= Count) { sim.TutorialStep = -1; return; }
        Baseline(sim);
    }

    /// <summary>Bu adımın sistem içi hedefi (ekranda işaret), yoksa null.</summary>
    public static Vector2? Target(Simulation sim)
    {
        var p = sim.PlayerShip;
        if (p is null || !Active(sim)) return null;
        switch (sim.TutorialStep)
        {
            case 1:
                return sim.Asteroids.Where(a => a.Amount > 0).OrderBy(a => Vector2.DistanceSquared(a.Position, p.Position)).FirstOrDefault()?.Position;
            case 2:
            {
                var goods = p.Cargo.Where(kv => kv.Value >= 1).Select(kv => kv.Key).ToList();
                return sim.Stations.Where(s => goods.Any(g => s.Entry(g) is not null))
                    .OrderBy(s => Vector2.DistanceSquared(s.Position, p.Position)).FirstOrDefault()?.Position
                    ?? sim.NearestStation(p.Position)?.Position;
            }
            case 3:
                return sim.NearestStation(p.Position)?.Position;
            case 4:
                return sim.CurrentSystem.Gates.OrderBy(g => Vector2.DistanceSquared(g.Position, p.Position)).FirstOrDefault()?.Position;
            default:
                return null;
        }
    }
}
