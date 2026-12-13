namespace Uzay.Sim.World;

/// <summary>Görev izleyicisinde bir satır: tür, hedef sistem (yoksa -1), uzaklık (atlama), ilerleme ve ödül.</summary>
public sealed record QuestEntry(string Kind, string Id, int System, int Jumps, int Done, int Need, float Reward, string Good = "");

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
            string kind = c.IsEscort ? "escort" : c.IsSurvey ? "survey" : c.IsBounty ? "bounty" : "delivery";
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
        return list;
    }
}
