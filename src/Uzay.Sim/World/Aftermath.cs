namespace Uzay.Sim.World;

/// <summary>
/// Oyun sonrası (kullanıcı 14.12 06:28Z, ölçüm raporu bölüm 20: ana hikâye bitince tekrar eden iş tek tip, uzun hedef yok).
/// Yeni sistem değil; mevcut tekrar eden içeriği ölçekler ve ona hedef verir:
/// - GELGİT: ana hikâye bittikten sonra her 12 oyun günü (1 saat) bir kademe (en çok 6): kamplar ve akın filoları büyür,
///   kamp ödülü ve sözleşme ödülü artar. Ana hikâyeden önce 0.
/// - BÖLGE TEMİZLEME: Sekiz Hane bölgesinin her biri bir hedef. Bölgedeki sistemlerin %40'ında bütün kamplar son 24 günde
///   temizlenmişse bölge yatışır: 48 gün kamp ve akın yok, ödül ödenir. Süre dolunca kamplar gelgit kademesiyle döner.
/// - SÖZLEŞME ÖLÇEĞİ: ödül çağla ve gelgitle büyür (ölçümde sözleşme gelirin %2,5'iydi).
/// Durum Mech.AfterDay / Mech.Pacified; kayıt gerektirmeyen her şey tohumdan ve günden türer.
/// </summary>
public static class Aftermath
{
    public const int TideDays = 12, MaxTide = 6;
    public const int TameWindow = 24, PacifyDays = 48;
    public const float TameShare = 0.4f;
    public const float RegionReward = 1500f, RegionRewardPerEra = 700f;
    public const float ContractPerEra = 0.45f, ContractPerTide = 0.12f, BountyPerTide = 0.15f;

    public static bool Active(Simulation sim) => sim.MainStory.On && MainStory.State(sim, MainStory.MainId) is { Done: true };

    /// <summary>Gelgit kademesi 0-6 (ana hikâye bitmediyse 0).</summary>
    public static int Tide(Simulation sim) =>
        sim.Mech.AfterDay < 0 ? 0 : Math.Clamp((sim.Day - sim.Mech.AfterDay) / TideDays, 0, MaxTide);

    /// <summary>Sözleşme ödülü çarpanı: çağ başına +%45, gelgit kademesi başına +%12.</summary>
    public static float ContractScale(Simulation sim) => 1f + ContractPerEra * Math.Max(0, Research.Era(sim) - 1) + ContractPerTide * Tide(sim);

    /// <summary>Kamp ve av ödülü çarpanı (yalnız oyun sonrası).</summary>
    public static float BountyScale(Simulation sim) => 1f + BountyPerTide * Tide(sim);

    // ------------------------------------------------------------------ bölge temizleme

    public static IEnumerable<StarSystem> Region(Simulation sim, int house) => sim.Galaxy.Systems.Where(s => KeeperHouses.Of(sim.Galaxy, s) == house);

    public static int HouseOf(Simulation sim, StarSystem sys) => KeeperHouses.Of(sim.Galaxy, sys);

    public static bool Pacified(Simulation sim, int house) =>
        sim.Mech.Pacified.TryGetValue(KeeperHouses.Ids[house], out int until) && sim.Day < until;

    public static bool Pacified(Simulation sim, StarSystem sys) => sim.Mech.Pacified.Count > 0 && Pacified(sim, HouseOf(sim, sys));

    /// <summary>Sistem ehlileşmiş mi: bütün kampları son TameWindow günde temizlenmiş.</summary>
    public static bool Tamed(Simulation sim, StarSystem sys)
    {
        int n = Camps.Count(sim, sys);
        if (n == 0) return true;
        for (int i = 0; i < n; i++)
            if (!sim.Mech.CampCleared.TryGetValue(sys.Id + ":" + i, out int day) || sim.Day - day >= TameWindow) return false;
        return true;
    }

    /// <summary>Bölge ilerlemesi: ehlileşmiş sistem / yatışma için gereken sistem.</summary>
    public static (int Tamed, int Need, int Total) Progress(Simulation sim, int house)
    {
        var list = Region(sim, house).ToList();
        int need = Math.Max(1, (int)MathF.Ceiling(list.Count * TameShare));
        return (list.Count(s => Tamed(sim, s)), need, list.Count);
    }

    public static float Reward(Simulation sim) => MathF.Round((RegionReward + RegionRewardPerEra * Research.Era(sim)) * BountyScale(sim) * sim.Difficulty.Income);

    /// <summary>Kamp temizlenince çağrılır: bölge eşiği aştıysa yatışır ve ödül ödenir.</summary>
    public static void OnCampCleared(Simulation sim, StarSystem sys)
    {
        int house = HouseOf(sim, sys);
        if (Pacified(sim, house)) return;
        var (tamed, need, _) = Progress(sim, house);
        if (tamed < need) return;
        float pay = Reward(sim);
        sim.Mech.Pacified[KeeperHouses.Ids[house]] = sim.Day + PacifyDays;
        sim.Credits += pay;
        foreach (var r in Reputation.Republics(sim)) Reputation.Add(sim, r, 3);
        Career.Add(sim, "regions_pacified");
        Journal.Add(sim, "region", KeeperHouses.Ids[house]);
        sim.Mech.LastAftermath = $"region|{KeeperHouses.Ids[house]}|{pay:0}";
    }

    /// <summary>Günlük: ana hikâyenin bittiği gün yazılır (gelgit oradan sayar), gelgit kademesi değişince bildirim.</summary>
    public static void Step(Simulation sim)
    {
        var m = sim.Mech;
        if (m.AfterDay < 0)
        {
            if (!Active(sim)) return;
            m.AfterDay = sim.Day;
            m.AfterTide = 0;
            m.LastAftermath = "begin";
            return;
        }
        int tide = Tide(sim);
        if (tide != m.AfterTide) { m.AfterTide = tide; m.LastAftermath = "tide|" + tide; }
    }

    // ------------------------------------------------------------------ oyun sonrası hedef satırları

    /// <summary>Görev izleyicisinin üstündeki büyük hedefler (yalnız oyun sonrası): kadim zincirler, bulunulan bölge.</summary>
    public static IEnumerable<QuestEntry> Goals(Simulation sim)
    {
        if (!Active(sim)) yield break;
        int here = sim.CurrentSystem.Id;
        var chains = sim.MainStory.Arcs.Where(a => StoryBook.Get(a.Id)?.Kind == "ancient" && a.Id != TrailId).ToList();
        int done = chains.Count(a => a.Done);
        if (chains.Count > 0 && done < chains.Count)
        {
            // en yakın bitmemiş zincirin çapası (bilinmese de: oyun sonrası hedefi olarak öne çıkar)
            var next = chains.Where(a => !a.Done && a.Anchor >= 0)
                .Select(a => (a, d: a.Anchor == here ? 0 : sim.Galaxy.Path(here, a.Anchor)?.Count ?? 99)).OrderBy(x => x.d).ThenBy(x => x.a.Id).FirstOrDefault();
            if (next.a is not null) yield return new QuestEntry("goal_chains", next.a.Id, next.a.Anchor, next.d == 99 ? -1 : next.d, done, chains.Count, 0);
        }
        int house = HouseOf(sim, sim.CurrentSystem);
        if (Pacified(sim, house))
            yield return new QuestEntry("goal_region_calm", KeeperHouses.Ids[house], -1, -1, sim.Mech.Pacified[KeeperHouses.Ids[house]] - sim.Day, PacifyDays, 0);
        else
        {
            var (tamed, need, _) = Progress(sim, house);
            yield return new QuestEntry("goal_region", KeeperHouses.Ids[house], -1, -1, Math.Min(tamed, need), need, Reward(sim));
        }
    }

    public const string TrailId = "hollow_trail";
}
