using System.Numerics;

namespace Uzay.Sim.World;

/// <summary>
/// Sekiz Ennari Hanesi (kullanıcı 13.12 19:47Z: Stellaris derinliğinde lore, kadim medeniyet araştırması; 500 sistemde
/// tekrar hissi olmasın). Galaksi merkezden sekiz açısal dilime ayrılır; her dilim bir Hane'nin bölgesidir. Bir bölgedeki
/// kalıntı ya da yazıt okununca o Hane'nin vakayinamesinden sıradaki bölüm açılır (Hane başına <see cref="Chapters"/>,
/// ansiklopedide "lore:house_&lt;h&gt;_&lt;n&gt;" kartı). Bütün bölümler açılınca Hane'nin "tam kayıt" kartı ve küçük
/// araştırma ödülü gelir. Sayaçlar MainStoryState.Chronicle'da.
/// </summary>
public static class KeeperHouses
{
    public static readonly string[] Ids = { "song", "road", "garden", "forge", "passage", "shadow", "wall", "memory" };
    public const int Chapters = 4;
    public const float CompleteResearch = 25f;

    /// <summary>Sistemin Hane'si (0-7): galaksi merkezine göre açı dilimi, tohuma göre döndürülmüş.</summary>
    public static int Of(Galaxy g, StarSystem sys)
    {
        var c = Center(g);
        var d = sys.MapPosition - c;
        float a = MathF.Atan2(d.Y, d.X) + (g.Seed % 360) * MathF.PI / 180f;
        a = (a % MathF.Tau + MathF.Tau) % MathF.Tau;
        return Math.Clamp((int)(a / MathF.Tau * Ids.Length), 0, Ids.Length - 1);
    }

    public static Vector2 Center(Galaxy g)
    {
        if (g.Systems.Count == 0) return Vector2.Zero;
        var sum = Vector2.Zero;
        foreach (var s in g.Systems) sum += s.MapPosition;
        return sum / g.Systems.Count;
    }

    public static int Read(Simulation sim, int house) => sim.MainStory.Chronicle.GetValueOrDefault(Ids[house]);

    /// <summary>Lore.Complete çağırır (kalıntı/yazıt okununca). Açılan bölüm numarası, yoksa 0.</summary>
    public static int OnRead(Simulation sim, StarSystem sys)
    {
        int h = Of(sim.Galaxy, sys);
        string id = Ids[h];
        int n = sim.MainStory.Chronicle.GetValueOrDefault(id);
        if (n >= Chapters) return 0;
        n++;
        sim.MainStory.Chronicle[id] = n;
        Codex.Unlock(sim, $"lore:house_{id}_{n}");
        Codex.Unlock(sim, "lore:house_" + id);
        sim.MainStory.LastChronicle = $"{id}|{n}";
        if (n == Chapters)
        {
            sim.Mech.ResearchExtra += CompleteResearch;
            Career.Add(sim, "houses_complete");
        }
        return n;
    }

    /// <summary>Toplam açılmış bölüm.</summary>
    public static int Total(Simulation sim) => sim.MainStory.Chronicle.Values.Sum();

    /// <summary>Hane bölgesindeki, başlangıçtan en uzak olmayan rastgele (tohumlu) sistem; yoksa -1.</summary>
    public static int PickIn(Simulation sim, int house, int salt, Func<StarSystem, bool>? filter = null)
    {
        var pool = sim.Galaxy.Systems.Where(s => Of(sim.Galaxy, s) == house && s.Id != sim.Galaxy.StartSystem && (filter?.Invoke(s) ?? true)).OrderBy(s => s.Id).ToList();
        if (pool.Count == 0) return -1;
        return pool[new Random(unchecked(sim.Galaxy.Seed * 977 + house * 131 + salt)).Next(pool.Count)].Id;
    }
}
