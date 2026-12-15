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

    public static void CheckDisable(Simulation sim, Ship ship, bool force = false)
    {
        if (ship.Disabled || ship.Ai != AiKind.Pirate || ship.Faction == Story.AshFaction || !force && ship.HullHp > ship.HullMax * DisableAt) return;
        ship.Disabled = true;
        ship.DisabledTimer = ScuttleTime;
        ship.Shield = 0;
        ship.Control = new ShipControl();
    }

    // ---- teslim olma, fidye, esirler (görev 94; GDD: pazarlık/fidye/teslim, esirler fidye/katılma/serbest)
    public const float SurrenderAt = 0.45f;
    public const float SurrenderChance = 0.3f;
    public const float AloneBonus = 0.35f;
    public const float RansomShare = 0.2f;
    public const int MaxPrisoners = 20;
    public const float PrisonerBounty = 60f;

    /// <summary>Gövde %45'in altına inince bir kez zar: dalıcı hiç, diğerleri %30; yakında başka korsan yoksa +%35.</summary>
    public static void CheckSurrender(Simulation sim, Ship ship)
    {
        if (ship.SurrenderRolled || ship.Disabled || ship.Ai != AiKind.Pirate || ship.Faction == Story.AshFaction || ship.HullHp > ship.HullMax * SurrenderAt) return;
        ship.SurrenderRolled = true;
        if (PirateAi.RoleOf(ship) == PirateRole.Brawler) return;
        bool alone = !sim.Ships.Any(o => o != ship && o.Ai == AiKind.Pirate && !o.Disabled && !o.Destroyed && Vector2.Distance(o.Position, ship.Position) < 120f);
        float chance = SurrenderChance + (alone ? AloneBonus : 0f);
        double roll = new Random(unchecked(sim.Galaxy.Seed * 31 + ship.Id * 7919)).NextDouble();
        if (roll >= chance) return;
        ForceSurrender(sim, ship);
    }

    /// <summary>Teslim et (görev 133: moral kırılması da buradan geçer).</summary>
    public static void ForceSurrender(Simulation sim, Ship ship)
    {
        ship.SurrenderRolled = true;
        ship.Surrendered = true;
        ship.Disabled = true;
        ship.DisabledTimer = ScuttleTime;
        ship.Shield = 0;
        ship.Control = new ShipControl();
        Career.Add(sim, "surrenders");
    }

    public static float RansomValue(Ship prize) => MathF.Round(Fleet.Price(prize.Design) * RansomShare);

    /// <summary>Teslim olan korsandan fidye al: gemi serbest kalır (sistemden çıkar), korsan avına sayılır, ödül yok.</summary>
    public static TradeResult TakeRansom(Simulation sim, Ship player, Ship prize)
    {
        if (!prize.Surrendered || Nearby(sim, player) != prize) return TradeResult.NotDocked;
        sim.Credits += RansomValue(prize) * sim.Difficulty.Income;
        sim.Remove(prize);
        sim.PiratesKilled++;
        Contracts.OnPirateKilled(sim);
        Career.Add(sim, "ransoms");
        return TradeResult.Ok;
    }

    public static int PrisonersOf(Ship prize) => Math.Clamp(Crew.Needed(prize) / 2, 1, 6);

    private static void TakePrisoners(Simulation sim, Ship prize) =>
        sim.Mech.Prisoners = Math.Min(MaxPrisoners, sim.Mech.Prisoners + PrisonersOf(prize));

    /// <summary>Esirleri cumhuriyet istasyonuna teslim et: kişi başı ödül, itibar.</summary>
    public static TradeResult TurnInPrisoners(Simulation sim, Ship player)
    {
        if (sim.DockedStation(player) is null) return TradeResult.NotDocked;
        if (sim.Mech.Prisoners <= 0) return TradeResult.NotEnoughCargo;
        if (Reputation.RepublicOf(sim, sim.CurrentSystem) is not { } rep) return TradeResult.NoMarket;
        int n = sim.Mech.Prisoners;
        sim.Credits += n * PrisonerBounty * sim.Difficulty.Income;
        Reputation.Help(sim, rep, MathF.Ceiling(n / 2f));
        sim.Mech.Prisoners = 0;
        Career.Add(sim, "prisoners", n);
        return TradeResult.Ok;
    }

    /// <summary>Esirleri tayfaya kat: kişi başı moral -3.</summary>
    public static TradeResult RecruitPrisoners(Simulation sim, Ship player)
    {
        if (sim.DockedStation(player) is null) return TradeResult.NotDocked;
        if (sim.Mech.Prisoners <= 0) return TradeResult.NotEnoughCargo;
        int n = sim.Mech.Prisoners;
        sim.CrewTotal += n;
        sim.Morale = MathF.Max(0, sim.Morale - 3 * n);
        sim.Mech.Prisoners = 0;
        Crew.Assign(sim);
        return TradeResult.Ok;
    }

    /// <summary>Esirleri serbest bırak: moral +5.</summary>
    public static TradeResult ReleasePrisoners(Simulation sim, Ship player)
    {
        if (sim.DockedStation(player) is null) return TradeResult.NotDocked;
        if (sim.Mech.Prisoners <= 0) return TradeResult.NotEnoughCargo;
        sim.Mech.Prisoners = 0;
        sim.Morale = MathF.Min(100, sim.Morale + 5);
        return TradeResult.Ok;
    }

    public static void Step(Simulation sim, float dt)
    {
        foreach (var s in sim.Ships.Where(s => s.Disabled && !s.Destroyed).ToList())
        {
            s.DisabledTimer -= dt;
            if (s.DisabledTimer > 0) continue;
            sim.Emit(new CombatEvent(CombatEventKind.ShipDestroyed, s.Position, s.Id, Radius: s.Design.Radius, SizeClass: s.Design.Hull.SizeClass)); // görsel patlama; ödül yok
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
        if (!Fleet.HasRoom(sim, prize.Design)) return TradeResult.NoSpace;
        var ship = Fleet.Add(sim, prize.Design, prize.Position, style);
        ship.HullHp = MathF.Max(1, prize.HullHp);
        ship.Ammo = Math.Min(prize.Ammo, ship.AmmoMax);
        ship.Order = FleetOrder.Escort;
        TakePrisoners(sim, prize);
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
        TakePrisoners(sim, prize);
        sim.Remove(prize);
        CountAsKill(sim);
        Career.Add(sim, "prizes");
        return TradeResult.Ok;
    }
}
