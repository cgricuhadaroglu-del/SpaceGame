namespace Uzay.Sim.World;

/// <summary>
/// Haritada rota planlama (karar 403: isteğe bağlı hedef işareti; karar 336: otomatik pilot yok). Oyuncu bilinen bir
/// sistemi hedef seçer; rota yalnız kapıları bilinen (ziyaret edilmiş) sistemlerden geçer. Her an sıradaki kapı
/// hesaplanır ve ekranda işaretlenir; uçmak oyuncudadır. Hedefe varınca rota kendiliğinden kalkar.
/// </summary>
public static class Route
{
    /// <summary>Şu anki sistemden hedefe sistem listesi (başlangıç hariç, hedef dahil); yol yoksa null.</summary>
    public static List<int>? Plan(Simulation sim, int to)
    {
        var g = sim.Galaxy;
        int from = sim.CurrentSystem.Id;
        if (to < 0 || to >= g.Systems.Count || !g[to].Known) return null;
        if (to == from) return new List<int>();
        var prev = new Dictionary<int, int> { [from] = from };
        var q = new Queue<int>();
        q.Enqueue(from);
        while (q.Count > 0)
        {
            int cur = q.Dequeue();
            if (cur == to) break;
            if (!g[cur].Visited) continue; // kapıları bilinmiyor: içinden geçilemez
            foreach (var gate in g[cur].Gates)
            {
                int n = gate.ToSystem;
                if (prev.ContainsKey(n) || GateClosure.Blocks(sim, gate)) continue;
                prev[n] = cur;
                q.Enqueue(n);
            }
        }
        if (!prev.ContainsKey(to)) return null;
        var path = new List<int>();
        for (int c = to; c != from; c = prev[c]) path.Add(c);
        path.Reverse();
        return path;
    }

    public static bool Set(Simulation sim, int to)
    {
        var p = Plan(sim, to);
        if (p is null || p.Count == 0) return false;
        sim.RouteTarget = to;
        return true;
    }

    public static void Clear(Simulation sim) => sim.RouteTarget = null;

    /// <summary>Rotadaki sıradaki kapı (bu sistemde); rota yoksa null.</summary>
    public static Gate? NextGate(Simulation sim)
    {
        if (sim.RouteTarget is not { } to || Plan(sim, to) is not { Count: > 0 } p) return null;
        return sim.CurrentSystem.Gates.FirstOrDefault(gt => gt.ToSystem == p[0]);
    }

    public static int HopsLeft(Simulation sim) =>
        sim.RouteTarget is { } to && Plan(sim, to) is { } p ? p.Count : 0;

    /// <summary>Her adım: hedefe varıldıysa rota kalkar (arayüz için RouteArrived), yol kapandıysa da kalkar.</summary>
    public static void Step(Simulation sim)
    {
        if (sim.RouteTarget is not { } to) return;
        if (sim.CurrentSystem.Id == to) { sim.RouteTarget = null; sim.RouteArrived = true; return; }
        if (Plan(sim, to) is null) sim.RouteTarget = null;
    }
}
