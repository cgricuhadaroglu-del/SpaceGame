using Godot;
using System.Runtime.CompilerServices;
using Uzay.Game;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Cell = System.Numerics.Vector2;

namespace SpaceNext;

public static partial class Hooks
{
    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "_demoCam")]
    static extern ref Vector2? SupplyCamera(Main main);
    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "_demoCamZoom")]
    static extern ref float SupplyZoom(Main main);
    [UnsafeAccessor(UnsafeAccessorKind.Field, Name = "_holdStill")]
    static extern ref bool HoldSupplyView(Main main);

    // Opt-in QA only. Simulate demand by draining weapon buffers. All walking,
    // pickups, stock changes and deliveries are performed by the regular roster.
    static void SupplyDemo(Main main)
    {
        if (Session.Data is not {} data || Session.Sim is not { PlayerShip: {} previous } sim)
            throw new InvalidOperationException("Supply test needs an active world");
        var plan = new Blueprint
        {
            Id = "supply_demo",
            Hull = "hull_cruiser",
            NameKey = "GRID_SUPPLY",
            Deck = DeckPlan.Empty.Hatch(new(3, 1, false, true)).Hatch(new(13, 1, false, true))
                .Hatch(new(3, 4, false, true)).Hatch(new(13, 4, false, true))
                .Hatch(new(3, 7, false, true)).Hatch(new(13, 7, false, true)),
            Shape =
            [
                "..############..", "################", "##############..",
                "..############..", "################", "..############..",
                "##############..", "################", "....##########.."
            ],
            Parts =
            [
                new("missile_magazine", 3, 1), new("reactor_small", 3, 4), new("missile_magazine", 3, 7),
                new("cannon", 15, 1.5f), new("laser", 15, 4.5f), new("missile_rack", 15, 7.5f),
                new("engine_medium", 1, 2), new("engine_medium", 1, 7), new("bridge", 1, 4.5f),
                new("quarters", 5, 3), new("cargo_bay", 7, 3), new("reactor_small", 9, 3),
                new("quarters", 11, 3), new("cargo_bay", 13, 3),
                new("cargo_bay", 5, 6), new("quarters", 7, 6), new("cargo_bay", 9, 6),
                new("reactor_small", 11, 6), new("quarters", 13, 6)
            ]
        };
        for (int x = 4; x < 14; x++)
        {
            plan.Parts.Add(new("armor_plate", x + .5f, .5f));
            plan.Parts.Add(new("armor_plate", x + .5f, 8.5f));
            for (int y = 1; y <= 7; y += 3)
                plan.Parts.Add(new("corridor", x + .5f, y + .5f));
        }
        var built = ShipBuilder.Build(plan, data.Catalog, data.Build);
        if (!built.IsValid) throw new InvalidDataException(string.Join(", ", built.Issues));
        var origin = previous.Position + new Cell(0, -400);
        sim.Remove(previous);
        var ship = sim.Spawn(built.Design!, origin);
        sim.PlayerShipId = ship.Id;
        sim.PiratesEnabled = sim.TrafficEnabled = sim.EventsEnabled = false;
        sim.Clock.Speed = .5;
        HoldSupplyView(main) = true;
        SupplyCamera(main) = Units.ToPixels(origin + ship.Design.CellToLocal(new Cell(8, 4.5f)));
        var viewport = main.GetViewportRect().Size;
        SupplyZoom(main) = Mathf.Min(viewport.X / 17, viewport.Y / 10) / Units.PixelsPerUnit;
        if (!Roster.Active(sim, ship) || ship.Agents is not { Count: >= 3 } crew)
            throw new InvalidDataException("Missing supply crew");
        foreach (var member in sim.Mech.Roster) Roster.SetOrders(sim, member.Id, new(0, 0, 0));
        var log = Logistics.State(ship);
        var parts = ship.Design.Parts;
        for (int i = 0; i < 3; i++)
        {
            if (CrewDispatch.FindSource(ship.Design, i + 3, ship, i) != i)
                throw new InvalidDataException($"Unreachable supply station {i}");
            Roster.SetOrders(sim, crew[i].Member, new CrewOrders(3, 0, 0).From(parts[i]).Assign(parts[i + 3]));
            log.Buffer[i + 3] = 1;
        }
        var timer = new Godot.Timer { WaitTime = .05, Autostart = true };
        var seen = new bool[3];
        var delivered = new int[3];
        timer.Timeout += () =>
        {
            if (sim.PlayerShip != ship) { timer.QueueFree(); return; }
            foreach (var a in crew)
                if (a.Task == 2 && a.Part is >= 3 and <= 5 && a.Carry == a.Part - 2 && a.Pos.X is > 4 and < 14)
                    seen[a.Part - 3] = true;
            for (int i = 0; i < 3; i++)
            {
                if (log.Buffer[i + 3] < 3.5f) continue;
                if (!seen[i]) throw new InvalidDataException($"Delivery without visible load {i + 1}");
                delivered[i]++;
                seen[i] = false;
                log.Buffer[i + 3] = 1;
                GD.Print($"SUPPLY delivered={ship.Deliveries} cannon={delivered[0]} laser={delivered[1]} missile={delivered[2]}");
            }
        };
        main.AddChild(timer);
    }
}
