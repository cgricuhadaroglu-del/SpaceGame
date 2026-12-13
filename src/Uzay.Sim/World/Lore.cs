using System.Numerics;

namespace Uzay.Sim.World;

/// <summary>Okunan bir kadim yerin sonucu (arayüz bildirimi okuyup sıfırlar).</summary>
/// <param name="Kind">inscription, ruin, silent, awake</param>
/// <param name="Fragment">Bu okumayla açılan parça numarası (1-8), açılmadıysa 0.</param>
public sealed record LoreReport(string Kind, int Fragment, float Credits);

/// <summary>Bulunulan sistemde okunabilecek kadim yer.</summary>
public sealed record LoreSite(string Key, string Kind, Vector2 Position);

/// <summary>
/// Kadim Kapılar hikâyesi (karar 350: ana hedef yavaş yavaş açılır; 356: birkaç sabit megayapı, oyuncu yapamaz;
/// 357: kalıntılar bulunur, taranır, ödül verir; toplama zinciri yok).
///
/// - Yazıtlar (görev 58): galakside 5 kapının halkasında yazıt var. Yanında yavaşla, birkaç saniyede okunur.
/// - Kalıntılar (görev 59): sistemlerin ~%18'inde terk edilmiş bir yapı. Okuyunca kredi ve (8'e kadar) parça.
/// - Megayapılar (görev 60): Sessiz Kapı (başlangıca en uzak sistem; okunabilir), Kırık Halka (sistemde kazı ×1,5),
///   Güneş Kafesi (sistemde kalkan dolumu ×1,5).
///
/// Parçalar 1'den 8'e açılış sırasıyla gelir (kaynağı ne olursa olsun): ilk parçalar belirsiz, 5. parçadan sonra Sessiz
/// Kapı haritada görünür ("tam hedef oyunun ortasında"). 8 parçayla Sessiz Kapı'ya dönen oyuncu kapıyı uyandırır;
/// sonrası (2-3 son, karar 351) henüz yok, yalnız durum kaydedilir.
/// Yerleşim ayrı rastgele akışla yapılır, aynı seed'in galaksisi değişmez.
/// </summary>
public static class Lore
{
    public const int Fragments = 8;
    public const int InscriptionCount = 5;
    public const float RuinChance = 0.18f;
    public const float ReadRange = 16f;
    public const float SilentRange = 30f;
    public const float ReadSpeed = 4f;
    public const float ReadTime = 4f;
    public const float RuinCredits = 500f;
    public const int RevealAt = 5;
    public const float RingMineFactor = 1.5f;
    public const float CageShieldFactor = 1.5f;
    public const string Awake = "awake";

    public static readonly string[] MegaKinds = { "silent_gate", "broken_ring", "sun_cage" };

    // ------------------------------------------------------------------ yerleşim

    public static void Place(Galaxy galaxy, int seed)
    {
        var rng = new Random(unchecked(seed * 97 + 4241));
        var others = galaxy.Systems.Where(s => s.Id != galaxy.StartSystem).ToList();
        if (others.Count == 0) return;

        // megayapılar: Sessiz Kapı en uzak sistemde, öteki ikisi rastgele farklı sistemlerde
        var hops = others.Select(s => (s, d: galaxy.Path(galaxy.StartSystem, s.Id)?.Count ?? 0)).ToList();
        var silent = hops.OrderByDescending(x => x.d).ThenBy(x => x.s.Id).First().s;
        silent.Mega = "silent_gate";
        silent.MegaPosition = Polar(rng, 120f, 170f);
        var pool = others.Where(s => s != silent).OrderBy(_ => rng.Next()).ToList();
        if (pool.Count > 0) { pool[0].Mega = "broken_ring"; pool[0].MegaPosition = pool[0].StarPosition; }
        if (pool.Count > 1) { pool[1].Mega = "sun_cage"; pool[1].MegaPosition = pool[1].StarPosition; }

        // yazıtlar: farklı sistemlerde 5 kapı
        foreach (var sys in others.Where(s => s.Gates.Count > 0).OrderBy(_ => rng.Next()).Take(InscriptionCount))
            sys.InscribedGate = sys.Gates[rng.Next(sys.Gates.Count)].Id;

        // kalıntılar
        foreach (var sys in others)
        {
            if (rng.NextDouble() >= RuinChance) continue;
            sys.Ruin = Polar(rng, 80f, 200f);
        }
    }

    private static Vector2 Polar(Random rng, float min, float max)
    {
        float a = (float)(rng.NextDouble() * MathF.Tau);
        float d = min + (float)rng.NextDouble() * (max - min);
        return new Vector2(MathF.Cos(a), MathF.Sin(a)) * d;
    }

    // ------------------------------------------------------------------ durum

    /// <summary>Açılmış parça sayısı (0-8).</summary>
    public static int Found(Simulation sim) => Math.Min(Fragments, sim.Lore.Count(k => k != Awake));

    public static bool IsAwake(Simulation sim) => sim.Lore.Contains(Awake);

    public static StarSystem? SilentSystem(Galaxy g) => g.Systems.FirstOrDefault(s => s.Mega == "silent_gate");

    /// <summary>Bu sistemde henüz okunmamış yerler.</summary>
    public static IEnumerable<LoreSite> Sites(Simulation sim, StarSystem sys)
    {
        if (sys.InscribedGate is { } gid && sys.Gates.FirstOrDefault(g => g.Id == gid) is { } gate && !sim.Lore.Contains("gate:" + gid))
            yield return new LoreSite("gate:" + gid, "inscription", gate.Position);
        if (sys.Ruin is { } r && !sim.Lore.Contains("ruin:" + sys.Id))
            yield return new LoreSite("ruin:" + sys.Id, "ruin", r);
        if (sys.Mega == "silent_gate")
        {
            if (!sim.Lore.Contains("mega:silent")) yield return new LoreSite("mega:silent", "silent", sys.MegaPosition);
            else if (Found(sim) >= Fragments && !IsAwake(sim)) yield return new LoreSite(Awake, "awake", sys.MegaPosition);
        }
    }

    /// <summary>Okuma menzili: Sessiz Kapı büyük olduğu için halkanın içi.</summary>
    public static float RangeOf(LoreSite s) => s.Kind is "silent" or "awake" ? SilentRange : ReadRange;

    /// <summary>Oyuncunun okuma menzilindeki yer (yoksa null).</summary>
    public static LoreSite? Near(Simulation sim)
    {
        if (sim.PlayerShip is not { } p) return null;
        return Sites(sim, sim.CurrentSystem).FirstOrDefault(s => Vector2.Distance(p.Position, s.Position) <= RangeOf(s));
    }

    // ------------------------------------------------------------------ adımlar

    /// <summary>Sisteme girişte: ansiklopedi kartları.</summary>
    public static void OnEnterSystem(Simulation sim, StarSystem sys)
    {
        if (sys.Ruin is not null) Codex.Unlock(sim, "site:ruin");
        if (sys.Mega is { } m) Codex.Unlock(sim, "site:" + m);
        if (sys.InscribedGate is not null) Codex.Unlock(sim, "site:inscription");
    }

    /// <summary>Her adım (uçuştan önce): megayapı etkileri.</summary>
    public static void Apply(Simulation sim)
    {
        if (sim.CurrentSystem.Mega != "sun_cage") return;
        foreach (var s in sim.Ships) s.ShieldRegenFactor *= CageShieldFactor;
    }

    public static float MineFactor(Simulation sim) => sim.CurrentSystem.Mega == "broken_ring" ? RingMineFactor : 1f;

    /// <summary>Her adım: yakındaki yerin okunması.</summary>
    public static void Step(Simulation sim, float dt)
    {
        var site = Near(sim);
        if (site is null || sim.PlayerShip is not { } p || p.Velocity.Length() > ReadSpeed)
        {
            sim.LoreProgress = 0; sim.LoreReading = site?.Key;
            return;
        }
        if (sim.LoreReading != site.Key) { sim.LoreReading = site.Key; sim.LoreProgress = 0; }
        sim.LoreProgress += dt / ReadTime * TechWeb.ReadFactor(sim);
        if (sim.LoreProgress < 1f) return;
        sim.LoreProgress = 0;
        Complete(sim, site);
    }

    /// <summary>Yeri okunmuş sayar: parça, ödül, kariyer.</summary>
    public static LoreReport Complete(Simulation sim, LoreSite site)
    {
        int before = Found(sim);
        sim.Lore.Add(site.Key);
        int after = Found(sim);
        int frag = after > before ? after : 0;
        float credits = 0;
        if (site.Kind == "ruin")
        {
            credits = RuinCredits * sim.Difficulty.Income;
            sim.Credits += credits;
            Career.Add(sim, "ruins");
        }
        if (site.Kind == "inscription") Career.Add(sim, "inscriptions");
        if (site.Kind is "ruin" or "inscription") KeeperHouses.OnRead(sim, sim.CurrentSystem); // Hane vakayinamesi (19:47Z)
        if (site.Kind == "awake") Story.OnAwake(sim); // ana hedef zinciri başlar (görev 77)
        if (after >= RevealAt && SilentSystem(sim.Galaxy) is { } ss) ss.Known = true;
        Codex.Unlock(sim, "site:" + (site.Kind == "silent" || site.Kind == "awake" ? "silent_gate" : site.Kind));
        var report = new LoreReport(site.Kind, frag, credits);
        sim.LastLore = report;
        return report;
    }
}
