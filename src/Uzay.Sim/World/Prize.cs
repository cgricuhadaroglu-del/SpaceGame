using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Combat;
using Uzay.Sim.Flight;

namespace Uzay.Sim.World;

/// <summary>
/// Ganimet gemisi (karar 408/409, MVP hali): korsan gövdesi %25'in altına inince etkisiz kalır (ateş etmez, sürüklenir).
/// Oyuncu yanaşıp ele geçirir: ya filoya katar (yer varsa; hasarlı gelir, filo yapay zekâsı onarıma götürür)
/// ya da hurdaya söker (gemi değerinin %25'i + esir fidyesi). İkisi de korsan avı sayılır (ödül, itibar, sözleşme).
/// Etkisiz gemi 120 sn içinde alınmazsa mürettebatı batırır. İçeriden çatışma yok (karar 408).
/// </summary>
public static class Prize
{
    public const float DisableAt = 0.25f;
    public const float Range = 9f;
    public const float ScuttleTime = 120f;
    public const float ScrapShare = 0.25f;
    public const float Ransom = 80f;

    public static void CheckDisable(Simulation sim, Ship ship)
    {
        if (ship.Disabled || ship.Ai != AiKind.Pirate || ship.Faction == Story.AshFaction || ship.HullHp > ship.HullMax * DisableAt) return;
        ship.Disabled = true;
        ship.DisabledTimer = ScuttleTime;
        ship.Shield = 0;
        ship.Control = new ShipControl();
    }

    public static void Step(Simulation sim, float dt)
    {
        foreach (var s in sim.Ships.Where(s => s.Disabled && !s.Destroyed).ToList())
        {
            s.DisabledTimer -= dt;
            if (s.DisabledTimer > 0) continue;
            sim.Emit(new CombatEvent(CombatEventKind.ShipDestroyed, s.Position, s.Id)); // görsel patlama; ödül yok
            sim.Remove(s);
        }
    }

    /// <summary>Oyuncunun menzilindeki en yakın etkisiz gemi.</summary>
    public static Ship? Nearby(Simulation sim, Ship player) =>
        sim.Ships.Where(s => s.Disabled && !s.Destroyed && Vector2.Distance(s.Position, player.Position) <= Range + s.Design.Radius + player.Design.Radius)
            .OrderBy(s => Vector2.DistanceSquared(s.Position, player.Position)).FirstOrDefault();

    private static void CountAsKill(Simulation sim)
    {
        sim.PiratesKilled++;
        sim.Credits += sim.Economy.PirateBounty * sim.Difficulty.Income;
        Reputation.OnPirateKilled(sim);
        Contracts.OnPirateKilled(sim);
    }

    public static TradeResult TakeIntoFleet(Simulation sim, Ship player, Ship prize, string style)
    {
        if (!prize.Disabled || Nearby(sim, player) != prize) return TradeResult.NotDocked;
        if (Fleet.Count(sim) >= Fleet.MaxShips) return TradeResult.NoSpace;
        var ship = Fleet.Add(sim, prize.Design, prize.Position, style);
        ship.HullHp = MathF.Max(1, prize.HullHp);
        ship.Ammo = Math.Min(prize.Ammo, ship.AmmoMax);
        ship.Order = FleetOrder.Escort;
        sim.Remove(prize);
        CountAsKill(sim);
        Career.Add(sim, "prizes");
        return TradeResult.Ok;
    }

    public static float ScrapValue(Ship prize) => MathF.Round(Fleet.Price(prize.Design) * ScrapShare + Ransom);

    public static TradeResult Scrap(Simulation sim, Ship player, Ship prize)
    {
        if (!prize.Disabled || Nearby(sim, player) != prize) return TradeResult.NotDocked;
        sim.Credits += ScrapValue(prize);
        sim.Remove(prize);
        CountAsKill(sim);
        Career.Add(sim, "prizes");
        return TradeResult.Ok;
    }
}
