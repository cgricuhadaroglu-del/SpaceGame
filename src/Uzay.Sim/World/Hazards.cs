using System.Numerics;

namespace Uzay.Sim.World;

/// <summary>Sistemdeki tehlike bölgesi: tür, merkez, yarıçap (birim).</summary>
public sealed record Hazard(string Kind, Vector2 Center, float Radius);

/// <summary>
/// Tehlike bölgeleri (karar 314: türe göre renk + hareketli doku, yaklaşma uyarısı yok). Sistemlerin ~%25'inde bir bölge
/// (başlangıç hariç; istasyon ve kapılardan uzakta). İki tür:
/// - "radiation" (sarı-yeşil): içerideki gemilerin önce kalkanı, kalkan bitince gövdesi aşınır. Gövde %15'in altına
///   inmez (bölge öldürmez, oyuncuyu kaçmaya zorlar).
/// - "storm" (mor, manyetik fırtına): içerideki gemileri yavaşça dönen bir yönde iter; rota tutmak zorlaşır.
/// Etki tüm gemilere aynı. Yerleşim ayrı rastgele akışla yapılır, aynı seed'in galaksisi değişmez.
/// </summary>
public static class Hazards
{
    public const float Chance = 0.25f;
    public const float RadiationShield = 6f;
    public const float RadiationHull = 2f;
    public const float RadiationFloor = 0.15f;
    public const float StormPush = 7f;
    public const float StormTurn = 0.15f;
    public const float Clearance = 45f;

    public static void Place(Galaxy galaxy, int seed)
    {
        foreach (var sys in galaxy.Systems)
        {
            if (sys.Id == galaxy.StartSystem) continue;
            var rng = new Random(unchecked(seed * 61 + sys.Id * 6151 + 29));
            if (rng.NextDouble() >= Chance) continue;
            string kind = rng.NextDouble() < 0.5 ? "radiation" : "storm";
            for (int attempt = 0; attempt < 12; attempt++)
            {
                float ang = (float)(rng.NextDouble() * MathF.Tau);
                float dist = 80f + (float)rng.NextDouble() * 130f;
                float r = 35f + (float)rng.NextDouble() * 30f;
                var c = new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * dist;
                bool clear = sys.Stations.All(st => Vector2.Distance(st.Position, c) > r + Clearance)
                          && sys.Gates.All(g => Vector2.Distance(g.Position, c) > r + Clearance);
                if (!clear) continue;
                sys.Hazard = new Hazard(kind, c, r);
                break;
            }
        }
    }

    public static string? KindAt(StarSystem sys, Vector2 p) =>
        sys.Hazard is { } h && Vector2.Distance(p, h.Center) <= h.Radius ? h.Kind : null;

    /// <summary>Fırtınanın itiş yönü (zamanla döner).</summary>
    public static Vector2 StormDir(double time) =>
        new((float)Math.Cos(time * StormTurn), (float)Math.Sin(time * StormTurn));

    /// <summary>Her adım (uçuştan sonra): bölgedeki gemilere etki.</summary>
    public static void Step(Simulation sim, float dt)
    {
        foreach (var zone in sim.CurrentSystem.Weather)
        {
            if (zone.Kind != "solar") continue;
            foreach (var ship in sim.Ships)
            {
                if (ship.Destroyed) continue;
                float d = Vector2.DistanceSquared(ship.Position,zone.Center);
                if (d >= zone.Radius * zone.Radius || SpaceWeather.Safe(sim.CurrentSystem,ship.Position)) continue;
                float dose = dt * (1f - MathF.Sqrt(d) / zone.Radius) * 2;
                if(ship.Id==sim.PlayerShipId&&sim.Mech.CommandSkills[8]>0)dose*=.75f;
                if (ship.Shield > 0) ship.Shield = Math.Max(0,ship.Shield - RadiationShield * dose);
                else if (ship.HullHp > ship.HullMax * RadiationFloor)
                    ship.HullHp = Math.Max(ship.HullMax * RadiationFloor,ship.HullHp - RadiationHull * dose);
            }
        }
        if (sim.CurrentSystem.Hazard is not { } h) return;
        foreach (var s in sim.Ships)
        {
            if (s.Destroyed || Vector2.Distance(s.Position, h.Center) > h.Radius) continue;
            if (h.Kind == "radiation")
            {
                if (s.Shield > 0) s.Shield = MathF.Max(0, s.Shield - RadiationShield * dt);
                else if (s.HullHp > s.HullMax * RadiationFloor) s.HullHp = MathF.Max(s.HullMax * RadiationFloor, s.HullHp - RadiationHull * dt);
            }
            else if (h.Kind == "storm")
            {
                s.Velocity += StormDir(sim.Clock.Tick * SimClock.StepSeconds) * StormPush * dt;
            }
        }
    }
}
