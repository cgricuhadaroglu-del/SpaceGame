using System.Numerics;

namespace Uzay.Sim.World;

/// <summary>Kayıp gemiden kalan kurtarma sinyali: kapsüle sığmayan subaylar ve tayfa burada bekler.</summary>
public sealed record RescueBeacon(int System, float X, float Y, List<Officer> Officers, int Crew, bool Guarded = false)
{
    [System.Text.Json.Serialization.JsonIgnore] public Vector2 Position => new(X, Y);
}

/// <summary>
/// Kurtarma görevi (karar 329). Gemi kaybında her subay %50 olasılıkla kapsüle sığmaz; kaybedilen tayfanın yarısı
/// (yukarı yuvarlanır) da onlarla sinyal kapsülünde kalır. Sinyal kayıp yerinde süresiz bekler (varsayım: süre sınırı yok,
/// karar 360 "katı süre yok"). Ama korsanlar sinyali bulur: sisteme ilk dönüşte yanında bekçiler olur (görev 57). Oyuncu o sisteme dönüp sinyale yavaşça yaklaşınca herkes geri gelir. Rolü boş olan subay
/// göreve döner; rol doluysa istasyon görevine geçer ve teşekkür olarak seviye başına 150 ¢ bırakır.
/// </summary>
public static class Rescue
{
    public const float OfficerStrandChance = 0.5f;
    public const float PickupRange = 12f;
    public const float PickupSpeed = 4f;
    public const float ThanksPerLevel = 150f;
    /// <summary>Görev 57: sinyali korsanlar da duyar. Oyuncu sinyalin sistemine ilk girişte bekçi korsanlar sinyalin yanında olur.</summary>
    public const float GuardDistance = 25f;

    /// <summary>Bekçi sayısı: cumhuriyet sisteminde 1, sahipsiz/korsan sisteminde 2 (+ tehlike 3 ve üstünde 1).</summary>
    public static int GuardCount(Simulation sim, StarSystem sys) =>
        (Reputation.RepublicOf(sim, sys) is null ? 2 : 1) + (sys.Danger >= 3 ? 1 : 0);

    /// <summary>Sisteme girişte çağrılır: bu sistemde bekçisi olmayan sinyal varsa korsanları sinyalin yanına koyar (bir kez).</summary>
    public static int OnEnterSystem(Simulation sim)
    {
        if (!sim.PiratesEnabled || sim.PlayerShip is null) return 0;
        int spawned = 0;
        for (int i = 0; i < sim.Beacons.Count; i++)
        {
            var b = sim.Beacons[i];
            if (b.System != sim.CurrentSystem.Id || b.Guarded) continue;
            sim.Beacons[i] = b with { Guarded = true };
            int n = GuardCount(sim, sim.CurrentSystem);
            for (int k = 0; k < n; k++) if (sim.SpawnPirateNear(b.Position, GuardDistance) is not null) spawned++;
        }
        if (spawned > 0) sim.BeaconAmbush = spawned;
        return spawned;
    }

    /// <summary>Kayıp anında: kalan subay/tayfayı sinyale taşır. Sinyaldeki subay sayısını döndürür.</summary>
    public static int Strand(Simulation sim, int system, Vector2 at, int crewLost)
    {
        var rng = new Random(unchecked(sim.Galaxy.Seed * 31 + (int)Career.Get(sim, "ships_lost") * 7 + system));
        var left = sim.Officers.Where(_ => rng.NextDouble() < OfficerStrandChance).ToList();
        foreach (var o in left) sim.Officers.Remove(o);
        int crew = (crewLost + 1) / 2;
        if (left.Count == 0 && crew == 0) return 0;
        sim.Beacons.Add(new RescueBeacon(system, at.X, at.Y, left, crew));
        return left.Count;
    }

    public static void Step(Simulation sim)
    {
        if (sim.Beacons.Count == 0 || sim.PlayerShip is not { } p) return;
        for (int i = sim.Beacons.Count - 1; i >= 0; i--)
        {
            var b = sim.Beacons[i];
            if (b.System != sim.CurrentSystem.Id) continue;
            if (Vector2.Distance(p.Position, b.Position) > PickupRange || p.Velocity.Length() > PickupSpeed) continue;
            sim.Beacons.RemoveAt(i);
            float thanks = 0;
            foreach (var o in b.Officers)
            {
                if (Officers.Get(sim, o.Role) is null) sim.Officers.Add(o);
                else thanks += ThanksPerLevel * o.Level;
            }
            sim.Credits += thanks;
            sim.CrewTotal += b.Crew;
            Career.Add(sim, "rescues");
            sim.LastRescue = new RescueReport(b.Officers.Select(o => o.Name).ToList(), b.Crew, thanks);
        }
    }
}

public sealed record RescueReport(List<string> Names, int Crew, float Thanks);
