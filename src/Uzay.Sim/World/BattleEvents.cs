using System.Numerics;
using Uzay.Sim.AI;

namespace Uzay.Sim.World;

/// <summary>
/// Savaş içi olay (karar Q486 evreler + savaş ortası olaylar, MVP boşluk raporu madde 5, 14.12).
/// Büyük savaşın evreleri BigBattle dalgalarıdır; sıradan savaşta ise <see cref="At"/> saniyeyi geçen ve hâlâ en az
/// <see cref="MinHostiles"/> düşmanın olduğu savaşta bir kez, yarı olasılıkla bir olay olur:
/// cumhuriyet sisteminde oyuncu zor durumdaysa devriye yetişir; değilse korsanlara takviye gelir (sistem tehlikesiyle).
/// Olay sabit tohumdan seçilir (aynı kayıt aynı sonucu verir).
/// </summary>
public static class BattleEvents
{
    public const float At = 40f, Chance = 0.5f, Distance = 170f;
    public const int MinHostiles = 3;

    public static void Step(Simulation sim)
    {
        if (sim.Battle is not { EventDone: false } b || b.Time < At || sim.Mech.Big is not null || sim.PlayerShip is not { } p) return;
        b.EventDone = true;
        int hostiles = sim.Ships.Count(s => (s.Ai == AiKind.Pirate || s.Ai == AiKind.Nest) && !s.Destroyed && !s.Disabled
            && Vector2.Distance(s.Position, p.Position) < Battle.CombatRange * 2);
        if (hostiles < MinHostiles) return;
        var rng = new Random(unchecked(sim.Galaxy.Seed * 97 + sim.Day * 131 + sim.CurrentSystem.Id * 7 + b.Kills0));
        if (rng.NextDouble() >= Chance) return;
        float ang = (float)(rng.NextDouble() * Math.Tau);
        var at = p.Position + new Vector2(MathF.Cos(ang), MathF.Sin(ang)) * Distance;
        float facing = ang + MathF.PI;
        int era = Research.Era(sim);
        bool republic = Reputation.RepublicOf(sim, sim.CurrentSystem) is not null;
        bool hurting = p.HullHp < p.HullMax * 0.6f;
        if (republic && (hurting || rng.NextDouble() < 0.4))
        {
            var ids = BigBattle.SpawnDefenders(sim, at, facing, 2 + rng.Next(2), era);
            sim.Mech.LastBattleEvent = "allies|" + ids.Count;
        }
        else
        {
            var ids = BigBattle.SpawnPirates(sim, at, facing, 2 + sim.CurrentSystem.Danger / 2 + rng.Next(2), era);
            sim.Mech.LastBattleEvent = "enemies|" + ids.Count;
        }
        Career.Add(sim, "battle_events");
    }
}
