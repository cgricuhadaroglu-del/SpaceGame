namespace Uzay.Sim.World;

/// <summary>Görev izleyicisinde bir satır: tür, hedef sistem (yoksa -1), uzaklık (atlama), ilerleme ve ödül.</summary>
public sealed record QuestEntry(string Kind, string Id, int System, int Jumps, int Done, int Need, float Reward, string Good = "")
{
    /// <summary>Hedef sistemin tehlikesi oyuncunun gücüne göre: 0 güvenli, 1 riskli, 2 tehlikeli, 3 ölümcül; -1 = bilinmiyor/yer yok.</summary>
    public int Danger { get; init; } = -1;
    /// <summary>İzleyicinin "sıradaki önerilen" satırı (tek satır).</summary>
    public bool Suggested { get; init; }
}

/// <summary>
/// Görev izleyicisi (kullanıcı oynama notu 13.12 17:56Z: "alınan görevler gözüksün"). Alınan sözleşmeler, bilinen benzersiz
/// olayların sıradaki adımı ve üs saldırı uyarısı tek listede; arayüz her satıra tıklanınca rota çizer.
/// </summary>
public static class QuestLog
{
    public static List<QuestEntry> Entries(Simulation sim)
    {
        var list = new List<QuestEntry>();
        int here = sim.CurrentSystem.Id;
        int J(int to) => to < 0 ? -1 : to == here ? 0 : sim.Galaxy.Path(here, to)?.Count ?? -1;
        list.AddRange(MainStory.Entries(sim).Where(e => e.Kind == "main")); // ana görev hep en üstte (oynama notu 19:27Z)
        if (sim.Mech.SiteAlert is { } a)
            list.Add(new QuestEntry("alert", a.Kind, a.System, J(a.System), 0, 0, 0));
        foreach (var c in sim.Contracts)
        {
            string kind = c.Kind.Length > 0 ? c.Kind : "delivery"; // escort, survey, bounty, raid, signal, chart, salvage, supply
            int need = c.IsTask ? c.Kills : c.Amount;
            int done = c.IsTask ? Math.Min(c.Progress, c.Kills) : 0;
            // görev bitti ama teslim edilmedi: hedef çıkış istasyonuna dönmek
            int target = c.IsTask && c.BountyDone ? c.FromSystem : c.ToSystem;
            list.Add(new QuestEntry(c.IsTask && c.BountyDone ? kind + "_return" : kind, c.Id, target, J(target), done, need, c.Reward, c.Good));
        }
        foreach (var u in sim.Mech.Uniques.Where(u => u.Known && !u.Done))
        {
            var def = Uniques.Def(u.Id);
            list.Add(new QuestEntry("unique", u.Id, u.System, J(u.System), u.Step, def.Steps.Length, def.Credits, def.Steps[Math.Min(u.Step, def.Steps.Length - 1)].Kind));
        }
        list.AddRange(MainStory.Entries(sim).Where(e => e.Kind != "main")); // bölge hikâyeleri ve söylentiler
        list=Rank(sim,list);
        if(sim.MainStory.Echo is { Active:true, Pinned:true } echo)
        {
            int target=EchoLog.Destination(sim);
            var entry=new QuestEntry("echo",EchoLog.Key(echo),target,J(target),(int)echo.Elapsed,
                (int)EchoLog.Seconds(echo),EchoLog.Reward(echo));
            list.Insert(list.Count>0&&list[0].Kind=="main"?1:0,entry);
        }
        var watch = LastWatch.Phase(sim);
        if (LastWatch.Active(watch) && LastWatch.Origin(sim) is {} port)
        {
            var entry = new QuestEntry("watch",LastWatch.Instruction(watch),port.Id,J(port.Id),0,0,
                LastWatch.Reward(watch));
            int index = list.FindIndex(e => e.Kind is not ("main" or "echo"));
            list.Insert(index < 0 ? list.Count : index,entry);
        }
        return list;
    }

    // ------------------------------------------------------------------ öneri, tehlike, tahmini ödül (14.12)
    // Ölçüm (denge raporu bölüm 20): ana hikâye bitince izleyicide ~38 önceliksiz kalem kalıyor. Her satıra tehlike ve
    // tahmini ödül yazılır, biri "sıradaki önerilen" olarak öne alınır; oyun sonrasında liste değere göre sıralanır.

    /// <summary>Sistemdeki kamp gücünün oyuncu gücüne oranından tehlike 0-3.</summary>
    public static int DangerOf(Simulation sim, int system)
    {
        if (system < 0 || system >= sim.Galaxy.Systems.Count || sim.PlayerShip is not { } p) return -1;
        var sys = sim.Galaxy[system];
        float mine = p.HullMax + p.ShieldMax + Fleet.Members(sim).Sum(m => m.HullMax + m.ShieldMax);
        float each = sim.PirateDesign is { } d ? d.Stats.Hp + d.Stats.ShieldCapacity : 60f;
        // en büyük tek kamp belirler (kamplar ayrı ayrı dövüşülür); çağ korsanları sertleştirir
        var camps = Camps.Active(sim, sys);
        int biggest = camps.Count == 0 ? 0 : camps.Max(c => c.Size + (c.Boss ? 2 : 0));
        float theirs = biggest * each * (1f + 0.25f * Math.Max(0, Research.Era(sim) - 1));
        float ratio = theirs / MathF.Max(1f, mine);
        // eşikler geniş: oyuncu kampı parça parça dövüşür, onarır, kaçar (başlangıç gemisi 2 gemilik kampta "tehlikeli", 5+ gemide "ölümcül")
        return ratio < 1.5f ? 0 : ratio < 4f ? 1 : ratio < 9f ? 2 : 3;
    }

    /// <summary>Yayın kalan adımlarındaki kredi ödülü (adım ödülü + seçimlerin en iyisi); gemi/parça ödülü varsa +bonus.</summary>
    public static float ArcReward(Simulation sim, string arcId)
    {
        if (StoryBook.Get(arcId) is not { } arc) return 0;
        int from = MainStory.State(sim, arcId)?.Step ?? 0;
        float sum = 0;
        for (int i = Math.Max(0, from); i < arc.Steps.Count; i++)
        {
            var st = arc.Steps[i];
            if (st.Reward is { } r) sum += r.Credits + (r.Ship.Length > 0 ? 6000 : 0) + (r.Part.Length > 0 ? 800 : 0) + r.Research * 10;
            if (st.Choice is { Count: > 0 } ch) sum += ch.Max(o => MathF.Max(0, o.Credits) + (o.Part.Length > 0 ? 800 : 0) + o.Research * 10);
        }
        return MathF.Round(sum * sim.Difficulty.Income);
    }

    private static float Score(Simulation sim, QuestEntry e)
    {
        float kind = e.Kind switch
        {
            "main" => 100f,
            "alert" => 50f,
            var k when k.EndsWith("_return") => 6f,
            "ancient" => e.Id.StartsWith(Aftermath.TrailId) ? 4f : 2.4f,
            "goal_chains" => 2.2f,
            "side" => 1.6f,
            "unique" => 1.5f,
            "rumor" => e.Id == Aftermath.TrailId ? 4f : 1.2f,
            "goal_region" => 1.0f,
            "goal_region_calm" => 0f,
            _ => 1.0f, // sözleşmeler
        };
        float value = 1f + MathF.Min(3f, e.Reward / 1500f);
        float dist = 1f / (1f + 0.35f * Math.Max(0, e.Jumps));
        float risk = e.Danger switch { 3 => 0.12f, 2 => 0.55f, _ => 1f };
        return kind * value * dist * risk;
    }

    private static List<QuestEntry> Rank(Simulation sim, List<QuestEntry> list)
    {
        bool after = Aftermath.Active(sim);
        if (after) list.InsertRange(0, Aftermath.Goals(sim));
        for (int i = 0; i < list.Count; i++)
        {
            var e = list[i];
            float reward = e.Reward;
            if (reward <= 0 && e.Kind is "side" or "ancient") reward = ArcReward(sim, e.Id.Split('|')[0]);
            if (reward <= 0 && e.Kind is "rumor" or "goal_chains") reward = ArcReward(sim, e.Id);
            list[i] = e with { Reward = reward, Danger = e.Kind == "alert" ? -1 : DangerOf(sim, e.System) };
        }
        if (list.Count == 0) return list;
        if (after) list = list.OrderByDescending(e => Score(sim, e)).ToList(); // kararlı sıralama: eşitlerde eski sıra
        int best = 0;
        float top = float.MinValue;
        for (int i = 0; i < list.Count; i++) { float sc = Score(sim, list[i]); if (sc > top) { top = sc; best = i; } }
        if (top > 0) list[best] = list[best] with { Suggested = true };
        return list;
    }

    /// <summary>İzleyicinin önerdiği satır (yoksa null).</summary>
    public static QuestEntry? Suggested(Simulation sim) => Entries(sim).FirstOrDefault(e => e.Suggested);
}
