using Uzay.Sim.AI;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;

namespace Uzay.Sim.World;

/// <summary>
/// Mürettebat (GDD MVP: gemi başına tek mürettebat sayısı + basit roller; karar 340-343).
/// Parçalar mürettebat ister (köprü, silah, motor, reaktör, kalkan, kazı lazeri birer kişi).
/// Kiralık mürettebat önce oyuncu gemisine, sonra filoya sırayla dağıtılır. Eksik mürettebat
/// atış ve kazı hızını düşürür (en kötü %50). Maaş her gün ödenir; ödenmezse moral düşer, düşük moralde
/// her gün bir kişi ayrılır (karar 343: isyan yok). Subaylar sonra.
/// </summary>
public static class Crew
{
    public const float DaySeconds = 300f;
    public const float Wage = 7f;
    public const float HireCost = 60f;
    public const float DesertMorale = 30f;
    public const int PoolMax = 8;

    public static int Needed(PartDef p) => p.Category switch
    {
        PartCategory.Bridge or PartCategory.Weapon or PartCategory.Turret or PartCategory.Engine
            or PartCategory.Reactor or PartCategory.Shield or PartCategory.MiningLaser or PartCategory.Scanner => 1,
        _ => 0,
    };

    public static int Needed(Ship s) => s.Design.Parts.Sum(p => Needed(p.Def));

    /// <summary>Kadro oranına göre verim: tam kadro 1, boş gemi 0.5.</summary>
    public static float Factor(int crew, int needed) => needed <= 0 || crew < 0 ? 1f : Math.Clamp(0.5f + 0.5f * crew / (float)needed, 0.5f, 1f);

    public static int Assigned(Simulation sim) => sim.CrewTotal;

    /// <summary>Kadroyu dağıt (her adım; gemi sayısı küçük).</summary>
    public static void Assign(Simulation sim)
    {
        int left = sim.CrewTotal;
        var ships = new List<Ship>();
        if (sim.PlayerShip is { } p) ships.Add(p);
        ships.AddRange(Fleet.Members(sim).OrderBy(s => s.FleetSlot));
        foreach (var s in ships)
        {
            int n = Math.Min(left, Needed(s));
            s.Crew = n;
            left -= n;
        }
        sim.CrewIdle = left;
    }

    public static int NeededTotal(Simulation sim) =>
        (sim.PlayerShip is { } p ? Needed(p) : 0) + Fleet.Members(sim).Sum(Needed);

    /// <summary>Günlük maaş, moral, ayrılma; istasyon havuzlarının dolması.</summary>
    public static void Step(Simulation sim, float dt)
    {
        Assign(sim);
        sim.CrewDayTimer += dt;
        if (sim.CrewDayTimer < DaySeconds) return;
        sim.CrewDayTimer -= DaySeconds;
        sim.Day++;
        Deposits.OnNewDay(sim); // maden yenilenmesi (Q56)
        PriceTrend.OnNewDay(sim); // ticaret eğilimi (Q276)
        float bill = sim.CrewTotal * Wage + Officers.Wages(sim) + Upkeep.Daily(sim) + sim.WagesOwed;
        if (bill <= 0) return;
        if (sim.Credits >= bill)
        {
            sim.Credits -= bill;
            sim.WagesOwed = 0;
            sim.Morale = MathF.Min(100, sim.Morale + 10);
        }
        else
        {
            sim.WagesOwed = bill;
            sim.Morale = MathF.Max(0, sim.Morale - 20);
            if (sim.Morale < DesertMorale && sim.CrewTotal > 0) { sim.CrewTotal--; sim.CrewDeserted++; }
        }
        foreach (var st in sim.Galaxy.Systems.SelectMany(x => x.Stations))
            sim.CrewPools[st.Id] = Math.Min(PoolMax, Pool(sim, st) + 2);
    }

    public static int Pool(Simulation sim, Station st) =>
        sim.CrewPools.TryGetValue(st.Id, out var n) ? n : 3 + Math.Abs(st.Id.GetStableHash()) % (PoolMax - 2);

    public static TradeResult Hire(Simulation sim, Ship player, Station st, int count = 1)
    {
        if (sim.DockedStation(player) != st) return TradeResult.NotDocked;
        if (Pool(sim, st) < count) return TradeResult.NotEnoughStock;
        if (sim.WagesOwed > 0) return TradeResult.WagesOwed; // borç varken kimse gelmez
        if (sim.Credits < HireCost * count) return TradeResult.NotEnoughCredits;
        sim.Credits -= HireCost * count;
        sim.CrewPools[st.Id] = Pool(sim, st) - count;
        sim.CrewTotal += count;
        Assign(sim);
        return TradeResult.Ok;
    }

    public static TradeResult Dismiss(Simulation sim, Ship player, int count = 1)
    {
        if (sim.DockedStation(player) is not { } st) return TradeResult.NotDocked;
        if (sim.CrewTotal < count) return TradeResult.NotEnoughStock;
        sim.CrewTotal -= count;
        sim.CrewPools[st.Id] = Math.Min(PoolMax, Pool(sim, st) + count);
        Assign(sim);
        return TradeResult.Ok;
    }

    /// <summary>Borcu öde (istasyonda).</summary>
    public static TradeResult PayWages(Simulation sim)
    {
        if (sim.WagesOwed <= 0) return TradeResult.Ok;
        if (sim.Credits < sim.WagesOwed) return TradeResult.NotEnoughCredits;
        sim.Credits -= sim.WagesOwed;
        sim.WagesOwed = 0;
        sim.Morale = MathF.Min(100, sim.Morale + 10);
        return TradeResult.Ok;
    }
}
