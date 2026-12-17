using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;

namespace Uzay.Sim.World;

/// <summary>Kayıttaki filo gemisi.</summary>
public sealed record FleetSave(string Design, float HullHp, FleetOrder Order, FleetRisk Risk, float RetreatAt, int Slot, Dictionary<string, float> Cargo, int Ammo = -1, float SellAt = 1f, bool Hold = false, Uzay.Sim.Data.Blueprint? Blueprint = null, int Kills = 0, int Group = 0, string Name = "", int Battles = 0, float[]? CellHp = null);

/// <summary>
/// Otomatik filo (GDD MVP: kaptan gemisi + en çok 5 gemilik filo; karar 14, 21, 323, 345).
/// Gemiler istasyon tersanesinden alınır, oyuncuyla birlikte kapıdan geçer, kayıtta saklanır.
/// </summary>
public static class Fleet
{
    public const int MaxShips = 5;
    /// <summary>Kayıttan geri yüklerken mutlak üst sınır (gemi sayısı; büyük filo, 13.12 kullanıcı: "insanlar filo kurabilsin").</summary>
    public const int HardCap = 200; // 14.12: motor 200+ gemiyi kaldırır; oyuncu filosunu komuta puanı ve artan bakım sınırlar (Command.cs)

    /// <summary>
    /// Komuta puanı (13.12 gemi ölçeği): filo sınırı gemi sayısı değil, boyuta göre puandır.
    /// S 1, M 2, L 3, XL 5, XXL 8: on avcı bir zırhlıya denk düşer, küçük gemilerle kalabalık filo kurulabilir.
    /// </summary>
    public static readonly int[] ClassPoints = { 1, 2, 3, 5, 8 };
    public const int BasePoints = 12;
    public const int LevelPoints = 4;

    public static int Points(ShipDesign d) => ClassPoints[Math.Clamp(d.Hull.SizeClass, 0, ClassPoints.Length - 1)];

    /// <summary>Komutan subayın verdiği puan.</summary>
    public static int CommanderPoints(int level) => 4 + 2 * level;

    /// <summary>Filo sınırı, komuta puanı (görev 103 + 13.12): 12 + kaptan seviyesi ve araştırma başına 4 + filo komutanı (4 + 2 × seviye).</summary>
    public static int Cap(Simulation sim) =>
        BasePoints + LevelPoints * (Captain.FleetBonus(sim) + Research.FleetBonus(sim) + TechWeb.FleetPoints(sim)) + (Officers.Get(sim, OfficerRole.Commander) is { } c ? CommanderPoints(c.Level) : 0) + Command.ExtraPoints(sim);

    private static int PointsOf(Simulation sim, string designId) =>
        FindDesign(sim, designId) is { } d ? Points(d) : 2;

    public static ShipDesign? FindDesign(Simulation sim, string id) =>
        sim.ShipyardDesigns.FirstOrDefault(d => d.Blueprint.Id == id)
        ?? (sim.PirateDesign?.Blueprint.Id == id ? sim.PirateDesign : null)
        ?? sim.PirateVariants.FirstOrDefault(d => d.Blueprint.Id == id)
        ?? RaceKit.Find(sim, id);

    /// <summary>Kullanılan komuta puanı: burada + görev gruplarında + keşifte.</summary>
    public static int Used(Simulation sim) =>
        Members(sim).Sum(s => Points(s.Design))
        + sim.Mech.TaskGroups.Sum(g => g.Ships.Sum(r => PointsOf(sim, r.Design)))
        + sim.Mech.Scouts.Sum(t => PointsOf(sim, t.Design));

    /// <summary>Bu tasarım filoya sığar mı (puan + mutlak gemi sınırı).</summary>
    public static bool HasRoom(Simulation sim, ShipDesign d) => Used(sim) + Points(d) <= Cap(sim) && Total(sim) < HardCap;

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
        if (!HasRoom(sim, design)) return TradeResult.NoSpace;
        if (design.Hull.SizeClass > Shipyard.MaxClass(st)) return TradeResult.NeedsYard;
        if (Research.DesignLocked(sim, design)) return TradeResult.NeedsResearch; // kademe kilidi
        if (Elders.YardLocked(sim, design)) return TradeResult.NeedsResearch; // Sayıcı gemisi: itibar yetmiyor ya da Sayıcı tersanesi değil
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

    /// <summary>Diziliş birimi: en az 7, en büyük filo gemisinin yarıçapıyla büyür.</summary>
    public static float Spacing(Simulation sim)
    {
        float r = 0;
        foreach (var s in Members(sim)) r = MathF.Max(r, s.Design.Radius);
        return MathF.Max(7f, r * 1.25f);
    }

    /// <summary>Oyuncu sistem değiştirince filo yanında belirir.</summary>
    public static void Regroup(Simulation sim, Vector2 around, float angle)
    {
        foreach (var s in Members(sim))
        {
            float u = Spacing(sim) / 7f * 5f;
            var off = new Vector2(-8 - s.FleetSlot / 2 * u, (s.FleetSlot % 2 == 0 ? 1 : -1) * (u + s.FleetSlot / 2 * u));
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
        foreach (var s in Members(sim)) { s.HoldAtStation = true; s.FleetState = FleetState.Retreating; s.Control.TargetId = null; s.Control.Fire = false; }
    }

    /// <summary>Toplan: bekleyenler göreve döner, hepsi oyuncuya eskort olur.</summary>
    public static void Recall(Simulation sim)
    {
        foreach (var s in Members(sim))
        {
            s.HoldAtStation = false;
            s.Order = FleetOrder.Escort; s.OrderTarget = 0;
            s.Control.TargetId = null; s.Control.Fire = false;
            Waypoints.Clear(sim, s);
            if (s.HullHp >= s.HullMax * s.RetreatAt) s.FleetState = FleetState.Working;
        }
    }

    public static List<FleetSave> Capture(Simulation sim) =>
        Members(sim).Select(s => new FleetSave(s.Design.Blueprint.Id, s.HullHp, s.Order, s.Risk, s.RetreatAt, s.FleetSlot, new(s.Cargo), s.Ammo, s.SellAt, s.HoldAtStation,
            sim.ShipyardDesigns.Any(d => d.Blueprint.Id == s.Design.Blueprint.Id) ? null : s.Design.Blueprint, s.Kills, s.Group, s.CustomName, s.Battles, s.Cells?.Hp.ToArray())).ToList();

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
            Uzay.Sim.Combat.HullDamage.Load(s, f.CellHp); // kopan kareler kayıtta
            s.Order = f.Order; s.Risk = f.Risk; s.RetreatAt = f.RetreatAt; s.FleetSlot = f.Slot;
            foreach (var (g, v) in f.Cargo) s.AddCargo(g, v);
            if (f.Ammo >= 0) s.Ammo = Math.Min(f.Ammo, s.AmmoMax);
            s.SellAt = f.SellAt; s.HoldAtStation = f.Hold; s.Kills = f.Kills; s.Group = f.Group; s.CustomName = f.Name ?? ""; s.Battles = f.Battles;
            if (s.Order is FleetOrder.Move or FleetOrder.GateRetreat or FleetOrder.Scout or FleetOrder.Protect) s.Order = FleetOrder.Escort;
            if (f.Hold) s.FleetState = FleetState.Retreating;
        }
        Regroup(sim, around, 0);
    }
}
