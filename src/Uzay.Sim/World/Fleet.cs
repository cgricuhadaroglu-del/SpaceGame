using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;

namespace Uzay.Sim.World;

/// <summary>Kayıttaki filo gemisi.</summary>
public sealed record FleetSave(string Design, float HullHp, FleetOrder Order, FleetRisk Risk, float RetreatAt, int Slot, Dictionary<string, float> Cargo, int Ammo = -1, float SellAt = 1f, bool Hold = false, Uzay.Sim.Data.Blueprint? Blueprint = null, int Kills = 0, int Group = 0);

/// <summary>
/// Otomatik filo (GDD MVP: kaptan gemisi + en çok 5 gemilik filo; karar 14, 21, 323, 345).
/// Gemiler istasyon tersanesinden alınır, oyuncuyla birlikte kapıdan geçer, kayıtta saklanır.
/// </summary>
public static class Fleet
{
    public const int MaxShips = 5;
    /// <summary>Kayıttan geri yüklerken mutlak üst sınır.</summary>
    public const int HardCap = 16;

    /// <summary>Filo sınırı (görev 103): 5 + kaptan seviyesi (3: +1, 6: +2) + filo komutanı (1 + seviye).</summary>
    public static int Cap(Simulation sim) =>
        MaxShips + Captain.FleetBonus(sim) + Research.FleetBonus(sim) + (Officers.Get(sim, OfficerRole.Commander) is { } c ? 1 + c.Level : 0);

    public static IEnumerable<Ship> Members(Simulation sim) => sim.Ships.Where(s => s.Ai == AiKind.Wingman && !s.Destroyed);

    public static int Count(Simulation sim) => Members(sim).Count();

    /// <summary>Burada + görev gruplarında + keşifte olan tüm filo gemileri (sınır ve gider bunu sayar).</summary>
    public static int Total(Simulation sim) => Count(sim) + sim.Mech.TaskGroups.Sum(g => g.Ships.Count) + sim.Mech.Scouts.Count;

    /// <summary>Tasarım fiyatı: gövde + parçalar.</summary>
    public static float Price(ShipDesign d) => d.Hull.Price + d.Parts.Sum(p => p.Def.Price);

    /// <summary>Satış: fiyatın PartResale oranı, gövde hasarıyla orantılı.</summary>
    public static float SellValue(Simulation sim, Ship s) =>
        MathF.Round(Price(s.Design) * sim.Economy.PartResale * Math.Clamp(s.HullHp / MathF.Max(1, s.HullMax), 0.2f, 1f));

    public static TradeResult Buy(Simulation sim, Ship player, Station st, ShipDesign design)
    {
        if (sim.DockedStation(player) != st) return TradeResult.NotDocked;
        if (Total(sim) >= Cap(sim)) return TradeResult.NoSpace;
        if (design.Hull.SizeClass > Shipyard.MaxClass(st)) return TradeResult.NeedsYard;
        float price = Price(design);
        if (price > sim.Credits) return TradeResult.NotEnoughCredits;
        sim.Credits -= price;
        Add(sim, design, st.Position + new Vector2(st.Def.Radius * 0.6f, 0), player.Style);
        return TradeResult.Ok;
    }

    public static Ship Add(Simulation sim, ShipDesign design, Vector2 pos, string style)
    {
        var used = Members(sim).Select(s => s.FleetSlot).ToHashSet();
        int slot = Enumerable.Range(0, HardCap).First(i => !used.Contains(i));
        var ship = sim.Spawn(design, pos, 0, 0, AiKind.Wingman);
        ship.FleetSlot = slot;
        ship.Style = style;
        // madenci lazeri olan gemi varsayılan olarak kazar
        ship.Order = ship.MiningRange > 0 && ship.MaxWeaponRange <= 0 ? FleetOrder.Mine : FleetOrder.Escort;
        return ship;
    }

    /// <summary>
    /// Amiral gemisini değiştir (görev 106; GDD: amiral gemisi + sınırlı değişim). İkisi de aynı istasyona yanaşmış olmalı.
    /// Oyuncu filo gemisine geçer; eski gemi filoya katılır (hasarı, cephanesi korunur). Kargo yeni gemiye sığmalı.
    /// </summary>
    public static TradeResult SwapFlagship(Simulation sim, Ship member)
    {
        if (sim.PlayerShip is not { } player || member.Ai != AiKind.Wingman || member.Destroyed) return TradeResult.NotDocked;
        var st = sim.DockedStation(player);
        if (st is null || Vector2.Distance(member.Position, st.Position) > st.Def.Radius + 25f) return TradeResult.NotDocked;
        if (member.CargoCapacity + 0.001f < player.CargoUsed + member.CargoUsed) return TradeResult.NotEnoughSpace;
        var oldDesign = player.Design;
        float oldHull = player.HullHp; int oldAmmo = player.Ammo; int slot = member.FleetSlot;
        var oldPos = player.Position; string style = player.Style;
        var cargo = player.Cargo.ToDictionary(k => k.Key, v => v.Value);
        foreach (var (g, v) in member.Cargo) cargo[g] = cargo.GetValueOrDefault(g) + v;
        float hull = member.HullHp; int ammo = member.Ammo; var order = member.Order;
        var pos = member.Position;
        sim.Remove(member);
        var ship = sim.ReplacePlayerShip(member.Design);
        ship.ClearCargo();
        foreach (var (g, v) in cargo) ship.AddCargo(g, v);
        ship.HullHp = MathF.Min(hull, ship.HullMax); ship.Ammo = Math.Min(ammo, ship.AmmoMax); ship.Style = style;
        var old = Add(sim, oldDesign, oldPos, style);
        old.FleetSlot = slot; old.HullHp = MathF.Min(oldHull, old.HullMax); old.Ammo = Math.Min(oldAmmo, old.AmmoMax);
        old.Order = old.MaxWeaponRange > 0 ? FleetOrder.Escort : order;
        Crew.Assign(sim);
        Career.Add(sim, "flagship_swaps");
        return TradeResult.Ok;
    }

    public static TradeResult Sell(Simulation sim, Ship player, Ship member)
    {
        if (sim.DockedStation(player) is null) return TradeResult.NotDocked;
        if (member.Ai != AiKind.Wingman) return TradeResult.NoMarket;
        sim.Credits += SellValue(sim, member);
        // ambardaki mal oyuncuya geçmez, gemiyle satılır (varsayım)
        sim.Remove(member);
        return TradeResult.Ok;
    }

    /// <summary>Oyuncu sistem değiştirince filo yanında belirir.</summary>
    public static void Regroup(Simulation sim, Vector2 around, float angle)
    {
        foreach (var s in Members(sim))
        {
            var off = new Vector2(-8 - s.FleetSlot / 2 * 5, (s.FleetSlot % 2 == 0 ? 1 : -1) * (5 + s.FleetSlot / 2 * 5));
            var rot = new Vector2(off.X * MathF.Cos(angle) - off.Y * MathF.Sin(angle), off.X * MathF.Sin(angle) + off.Y * MathF.Cos(angle));
            s.Teleport(around + rot, angle);
            s.Velocity = Vector2.Zero;
            s.AngularVelocity = 0;
            s.Control = default;
            s.FleetState = FleetState.Working;
        }
    }

    /// <summary>Toplu geri çekil (karar 316): herkes en yakın istasyona kaçar ve orada bekler.</summary>
    public static void RetreatAll(Simulation sim)
    {
        foreach (var s in Members(sim)) { s.HoldAtStation = true; s.FleetState = FleetState.Retreating; s.Control.TargetId = null; }
    }

    /// <summary>Toplan: bekleyenler göreve döner, hepsi oyuncuya eskort olur.</summary>
    public static void Recall(Simulation sim)
    {
        foreach (var s in Members(sim))
        {
            s.HoldAtStation = false;
            s.Order = FleetOrder.Escort;
            if (s.HullHp >= s.HullMax * s.RetreatAt) s.FleetState = FleetState.Working;
        }
    }

    public static List<FleetSave> Capture(Simulation sim) =>
        Members(sim).Select(s => new FleetSave(s.Design.Blueprint.Id, s.HullHp, s.Order, s.Risk, s.RetreatAt, s.FleetSlot, new(s.Cargo), s.Ammo, s.SellAt, s.HoldAtStation,
            sim.ShipyardDesigns.Any(d => d.Blueprint.Id == s.Design.Blueprint.Id) ? null : s.Design.Blueprint, s.Kills, s.Group)).ToList();

    public static void Restore(Simulation sim, IEnumerable<FleetSave> saved, Vector2 around, string style, Func<Uzay.Sim.Data.Blueprint, ShipDesign?>? build = null)
    {
        foreach (var f in saved)
        {
            var design = sim.ShipyardDesigns.FirstOrDefault(d => d.Blueprint.Id == f.Design)
                ?? (sim.PirateDesign?.Blueprint.Id == f.Design ? sim.PirateDesign : null) // ele geçirilen korsan (karar 409)
                ?? sim.PirateVariants.FirstOrDefault(d => d.Blueprint.Id == f.Design)
                ?? (f.Blueprint is { } bp && build is not null ? build(bp) : null); // amiral değişiminden kalan özel tasarım (görev 106)
            if (design is null || Count(sim) >= HardCap) continue;
            var s = Add(sim, design, around, style);
            s.HullHp = MathF.Min(f.HullHp, s.HullMax);
            s.Order = f.Order; s.Risk = f.Risk; s.RetreatAt = f.RetreatAt; s.FleetSlot = f.Slot;
            foreach (var (g, v) in f.Cargo) s.AddCargo(g, v);
            if (f.Ammo >= 0) s.Ammo = Math.Min(f.Ammo, s.AmmoMax);
            s.SellAt = f.SellAt; s.HoldAtStation = f.Hold; s.Kills = f.Kills; s.Group = f.Group;
            if (s.Order is FleetOrder.Move or FleetOrder.GateRetreat or FleetOrder.Scout) s.Order = FleetOrder.Escort;
            if (f.Hold) s.FleetState = FleetState.Retreating;
        }
        Regroup(sim, around, 0);
    }
}
