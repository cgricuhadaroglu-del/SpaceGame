using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;

namespace Uzay.Sim.World;

/// <summary>
/// Kadim güçlerin kendi kuralları (v0.59; v0.57'de Kül ve Sayıcılar düz cumhuriyet gibi işliyordu, hikâyeyle çelişiyordu).
/// Kül (<see cref="FactionKind.Closed"/>): hikâyede kapıların öte yanındaki aç yarı; "Kimse görmedi". Tuttuğu birkaç kıyı sistemi
/// çitin sızdırdığı yerlerdir: istasyonları yanıt vermez (yanaşma, pazar, tersane, tayfa, sözleşme yok), nöbetçi gemileri
/// (Kül gölgeleriyle aynı taraf, <see cref="Story.AshFaction"/>) herkese saldırır, itibar ve kanun işlemez, tüccar uğramaz.
/// Haritada, oyuncu sisteme girene kadar sahipsiz görünür (GalaxyMap): cumhuriyetler oradan dönen birini görmedi.
/// Kül gemisi ele geçirilemez (Prize: gölgeler gibi); satılmaz.
/// Sayıcılar (cumhuriyet türünde kalır: "tam ölçüyle ticaret yapar"): pazarı ve devriyesi açıktır, ama gemilerini yalnız
/// saydıklarına verir: tersanelerinde Sayıcı gemisi için itibar <see cref="TallyShipRep"/> gerekir (<see cref="YardLocked"/>).
/// </summary>
public static class Elders
{
    /// <summary>Sayıcı tersanesinin gemi satması için gereken itibar ("Dost" eşiği).</summary>
    public const float TallyShipRep = 40f;
    public const int MaxGuards = 4;
    private static readonly string[] GuardRoles = { "corvette", "frigate", "corvette", "cruiser" };

    public static bool Closed(Galaxy g, StarSystem s) => g.Faction(s.Owner).Kind == FactionKind.Closed;
    public static bool ClosedHere(Simulation sim) => Closed(sim.Galaxy, sim.CurrentSystem);

    /// <summary>Kapalı sisteme girince: istasyon başına nöbetçi (başkentte bir kruvazör dahil).</summary>
    public static void OnEnterSystem(Simulation sim)
    {
        if (!ClosedHere(sim)) return;
        int made = SpawnGuards(sim, Math.Min(MaxGuards, 2 + sim.Stations.Count));
        sim.LastStory ??= new StoryReport("ash_hold", Count: made);
    }

    /// <summary>Kül nöbetçileri: ırkın kendi gemileri, istasyonların çevresinde; herkese düşman. Döner: çıkan gemi.</summary>
    public static int SpawnGuards(Simulation sim, int n)
    {
        string style = sim.Galaxy.Faction(sim.CurrentSystem.Owner).ArtStyle ?? "";
        int have = sim.Ships.Count(s => s.Faction == Story.AshFaction && !s.Destroyed);
        int made = 0;
        for (int i = 0; i < n && have + made < MaxGuards + 2; i++)
        {
            var d = RaceKit.Ship(sim, style, GuardRoles[i % GuardRoles.Length]) ?? sim.AshDesign;
            if (d is null) break;
            var anchor = sim.Stations.Count > 0 ? sim.Stations[i % sim.Stations.Count] : null;
            float a = (i * 2.4f + sim.CurrentSystem.Id) % MathF.Tau;
            var pos = (anchor?.Position ?? Vector2.Zero) + new Vector2(MathF.Cos(a), MathF.Sin(a)) * ((anchor?.Def.Radius ?? 10f) * 1.5f + 24f);
            var s = sim.Spawn(d, pos, a, Story.AshFaction, AiKind.Pirate);
            s.Style = style;
            made++;
        }
        return made;
    }

    /// <summary>Bu tersane bu gemiyi şu an satmıyor mu (Sayıcı gemisi + itibar yetmiyor). Arayüz kilitli gösterir.</summary>
    public static bool YardLocked(Simulation sim, ShipDesign d)
    {
        if (d.Blueprint.Race is null || !d.Parts.Any(p => p.Def.Unique)) return false; // yalnız ırk gemisi; oyuncunun kendi tasarımı kilitlenmez
        var owner = sim.Galaxy.Faction(sim.CurrentSystem.Owner);
        return !(owner.Elder && owner.Kind == FactionKind.Republic && Reputation.Get(sim, owner.Id) >= TallyShipRep);
    }
}
