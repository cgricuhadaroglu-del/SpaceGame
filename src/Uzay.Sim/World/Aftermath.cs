namespace Uzay.Sim.World;

/// <summary>
/// Oyun sonrası (kullanıcı 14.12 06:28Z, ölçüm raporu bölüm 20: ana hikâye bitince tekrar eden iş tek tip, uzun hedef yok).
/// Yeni sistem değil; mevcut tekrar eden içeriği ölçekler ve ona hedef verir:
/// - GELGİT: ana hikâye bittikten sonra her 12 oyun günü (1 saat) bir kademe (en çok 6): kamplar ve akın filoları büyür,
///   kamp ödülü ve sözleşme ödülü artar. Ana hikâyeden önce 0.
/// - BÖLGE TEMİZLEME: Sekiz Hane bölgesinin her biri bir hedef. Bölgedeki sistemlerin %40'ında bütün kamplar son 24 günde
///   temizlenmişse bölge yatışır: 48 gün kamp ve akın yok, ödül ödenir. Süre dolunca kamplar gelgit kademesiyle döner.
/// - SÖZLEŞME ÖLÇEĞİ: ödül çağla ve gelgitle büyür (ölçümde sözleşme gelirin %2,5'iydi).
/// DENGE (14.12, ölçüm: dalga filo harcamasını 3160 → 5280 ¢/sa çıkarmış, kasayı 5007 → 2703 düşürmüştü):
/// - Dalga adımı ve tavanı zorlukla ölçeklenir (korsan sıklığı): Kolay 21 günde bir en çok 4, Normal 15 günde bir en çok 5, Zor 11 günde bir en çok 6.
/// - İlk dalgadan önce bir adım boyu hazırlık süresi var; başta süre söylenir, her dalgadan WarnDays gün önce uyarı gelir, izleyicide geri sayım durur.
/// - Dalga akın filosuna her iki kademede +1, kampa her üç kademede +1 gemi ekler (eskiden +1 ve her iki kademede +1).
/// - Amiral gemisi kaybedilirse dalga bir kademe geri çekilir ve LullDays gün akın filosu gelmez: kaybeden oyuncu toparlanır, kilitlenmez.
/// Durum Mech.AfterDay / Mech.Pacified / Mech.AfterLull; kayıt gerektirmeyen her şey tohumdan ve günden türer.
/// </summary>
public static class Aftermath
{
    public const int TideDays = 15, MaxTide = 5;
    public const int WarnDays = 3, LullDays = 4;
    public const int TameWindow = 24, PacifyDays = 48;
    public const float TameShare = 0.4f;
    public const float RegionReward = 1500f, RegionRewardPerEra = 700f;
    public const float ContractPerEra = 0.45f, ContractPerTide = 0.12f, BountyPerTide = 0.15f;

    public static bool Active(Simulation sim) => sim.MainStory.On && MainStory.State(sim, MainStory.MainId) is { Done: true };

    /// <summary>Gelgit kademesi 0-6 (ana hikâye bitmediyse 0).</summary>
    public static int Tide(Simulation sim) =>
        sim.Mech.AfterDay < 0 ? 0 : Math.Clamp((sim.Day - sim.Mech.AfterDay) / Interval(sim), 0, Cap(sim));

    /// <summary>Dalga adımı (gün): zorluğun korsan sıklığıyla kısalır/uzar. İlk dalgaya kadar geçen süre de budur (hazırlık).</summary>
    public static int Interval(Simulation sim) => Math.Clamp((int)MathF.Round(TideDays / MathF.Max(0.25f, sim.Difficulty.PirateFrequency)), 8, 30);

    /// <summary>Dalga tavanı: Kolay 4, Normal 5, Zor 6.</summary>
    public static int Cap(Simulation sim) => Math.Clamp((int)MathF.Round(MaxTide * MathF.Sqrt(sim.Difficulty.PirateFrequency)), 3, 7);

    /// <summary>Sıradaki dalgaya kalan gün (-1 = oyun sonrası değil ya da tavanda).</summary>
    public static int DaysToNext(Simulation sim)
    {
        if (sim.Mech.AfterDay < 0 || Tide(sim) >= Cap(sim)) return -1;
        int step = Interval(sim);
        return step - (sim.Day - sim.Mech.AfterDay) % step;
    }

    /// <summary>Akın filosuna dalganın eklediği gemi: her iki kademede +1.</summary>
    public static int WarbandExtra(Simulation sim) => (Tide(sim) + 1) / 2;

    /// <summary>Kampa dalganın eklediği gemi: her üç kademede +1.</summary>
    public static int CampExtra(Simulation sim) => Tide(sim) / 3;

    /// <summary>Kayıp sonrası sükûnet: bu süre içinde akın filosu çıkmaz.</summary>
    public static bool Lull(Simulation sim) => sim.Day < sim.Mech.AfterLull;

    /// <summary>Amiral gemisi kaybı (ShipLoss.OnLost): dalga bir kademe geri çekilir, kısa süre akın gelmez.</summary>
    public static void OnFlagshipLost(Simulation sim)
    {
        var m = sim.Mech;
        if (m.AfterDay < 0) return;
        m.AfterLull = sim.Day + LullDays;
        int tide = Tide(sim);
        if (tide <= 0) return;
        // kademeyi tam bir adım geri al; tavanda uzun süre kalmış oyuncuda da gerçekten düşsün
        m.AfterDay = sim.Day - (tide - 1) * Interval(sim) - (sim.Day - m.AfterDay) % Interval(sim);
        m.AfterTide = Tide(sim);
        m.AfterWarned = m.AfterTide;
        m.LastAftermath = $"relief|{m.AfterTide}|{LullDays}";
    }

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
            m.AfterWarned = 0;
            m.LastAftermath = "begin|" + Interval(sim);
            return;
        }
        int tide = Tide(sim);
        if (tide != m.AfterTide) { m.AfterTide = tide; m.LastAftermath = "tide|" + tide; }
        else if (DaysToNext(sim) is > 0 and <= WarnDays && m.AfterWarned <= tide)
        {
            // sıradaki dalgadan önce bir kez uyar (hazırlık: onar, ikmal yap, filoyu topla)
            m.AfterWarned = tide + 1;
            m.LastAftermath = $"soon|{tide + 1}|{DaysToNext(sim)}";
        }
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
        if (DaysToNext(sim) is > 0 and var left)
            yield return new QuestEntry("goal_tide", (Tide(sim) + 1).ToString(), -1, -1, Interval(sim) - left, Interval(sim), 0);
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
