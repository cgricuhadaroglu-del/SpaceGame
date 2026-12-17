using System.Numerics;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;

namespace Uzay.Sim.Tests;

public class DoorTransitTests
{
    [Fact]
    public void AutomaticDoorsConnectMoreThanSixtyFourSeparatedFloorAreas()
    {
        // Her boş kareyi odalarla çevrele. Zırh veya gövde dışı engel yok.
        const int width = 20, height = 10;
        var bp = new Blueprint
        {
            Id = "checkerboard",
            Hull = "hull_cruiser",
            Shape = Enumerable.Repeat(new string('#', width), height).ToArray(),
            Parts = [new("reactor_small", 1, 1), new("bridge", 3, .5f), new("engine_small", 2.5f, 1.5f)]
        };
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                if ((x >= 4 || y >= 2) && (x + y) % 2 == 0)
                    bp.Parts.Add(new("radiator", x + .5f, y + .5f));

        var result = ShipBuilder.Build(bp, Round5Tests.Cat);
        Assert.True(result.IsValid);
        var map = Doors.For(result.Design!);
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                Assert.True(map.Accessible(new(x + .5f, y + .5f)), $"Unreachable cell ({x},{y})");
    }

    private static ShipDesign Build(DeckPlan deck)
    {
        var result = ShipBuilder.Build(new Blueprint
        {
            Id = "dual_exit",
            Hull = "hull_frigate",
            Shape = ["#####", "#####", "#####"],
            Parts =
            [
                new("reactor_small", 1, 1), new("bridge", 3, .5f), new("engine_small", 4.5f, .5f),
                new("corridor", 1.5f, 2.5f), new("corridor", 2.5f, 1.5f)
            ],
            Deck = deck
        }, Round5Tests.Cat);
        Assert.True(result.IsValid);
        return result.Design!;
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void OffCenterWalkersCrossTheSameDoorMidpointInBothDirections(bool down)
    {
        var edge = new Bulkhead(1, 1, down, true);
        var reverse = Bulkhead.Between(edge.X2, edge.Y2, 1, 1, true);
        var deck = DeckPlan.Empty.Hatch(edge).Hatch(reverse);
        Assert.Equal(edge, Assert.Single(deck.Doors));
        var design = Build(deck);
        var a = new Vector2(1.5f, 1.5f);
        var b = new Vector2(edge.X2 + .5f, edge.Y2 + .5f);
        var midpoint = (a + b) * .5f;
        var site = Assert.Single(Doors.For(design).Sites, s => s.Mid.X == midpoint.X && s.Mid.Y == midpoint.Y);
        var from = new Vector2(1.1f, 1.2f);
        var to = b + new Vector2(.4f, .3f);
        var outward = Logistics.Path(design, from, to, doors: true);
        var inward = Logistics.Path(design, to, from, doors: true);
        Assert.Equal(new[] { a, b, to }, outward);
        Assert.Equal(new[] { b, a, from }, inward);
        Assert.Equal(site.Mid, (outward[0] + outward[1]) / 2);
    }

    [Fact]
    public void SavedReactorExitStillForcesADetourAfterReload()
    {
        var side = new Bulkhead(1, 1, false, false);
        var lower = new Bulkhead(1, 1, true, true);
        var deck = DeckPlan.Empty.Hatch(side).Hatch(lower);
        var design = Build(deck);
        var from = new Vector2(1.5f, 1.5f);
        var to = new Vector2(2.5f, 1.5f);
        var route = Logistics.Path(design, from, to, doors: true);
        Assert.Contains(new Vector2(1.5f, 2.5f), route);
        Assert.Equal(to, route[^1]);

        var sim = Round5Tests.NewSim(player: false);
        sim.PlayerShipId = sim.Spawn(design, Vector2.Zero).Id;
        var json = SaveSystem.ToJson(SaveSystem.Capture(sim));
        var restored = Round5Tests.NewSim();
        SaveSystem.Restore(restored, SaveSystem.FromJson(json), Round5Tests.Cat);
        var saved = restored.PlayerShip!.Design;
        Assert.Equal(deck.Doors, saved.Blueprint.Deck!.Doors);
        Assert.True(Doors.For(saved).Wall(1, 1, 2, 1));
        Assert.True(Doors.Has(Doors.For(saved), lower));
        Assert.Equal(route, Logistics.Path(saved, from, to, doors: true));
    }

    [Fact]
    public void BatteryCourierTurnsBetweenTwoPerpendicularHatches()
    {
        // Köprüden gelen taşıyıcı reaktörden aşağı çıkar, sağa dönerek kalkana ulaşır.
        var result = ShipBuilder.Build(new Blueprint
        {
            Id = "corner",
            Hull = "hull_frigate",
            Shape = ["##...", "##.##", ".####", "##..#"],
            Parts =
            [
                new("reactor_small", 1, 1), new("bridge", 1, 3.5f), new("shield_generator", 4, 2),
                new("corridor", 1.5f, 2.5f), new("corridor", 2.5f, 2.5f), new("engine_small", 4.5f, 3.5f)
            ]
        }, Round5Tests.Cat);
        Assert.True(result.IsValid);
        var sim = Round5Tests.NewSim(player: false);
        var ship = sim.Spawn(result.Design!, Vector2.Zero);
        sim.PlayerShipId = ship.Id;
        Assert.True(Roster.Active(sim, ship));
        var courier = ship.Agents![0];
        foreach (var member in sim.Mech.Roster)
            Roster.SetOrders(sim, member.Id, new(0, 0, 0));
        const int shield = 2;
        Roster.SetOrders(sim, courier.Member, new CrewOrders(3, 0, 0).Assign(ship.Design.Parts[shield]));
        var log = Logistics.State(ship);
        log.Buffer[shield] = 0;
        var crossed = new List<Vector2>();
        var map = Doors.For(ship.Design);
        for (int tick = 0; tick < 10 * SimClock.TicksPerSecond && ship.Deliveries == 0; tick++)
        {
            var before = courier.Pos;
            Roster.Step(sim, ship, log, (float)SimClock.StepSeconds);
            var after = courier.Pos;
            int x = (int)before.X, y = (int)before.Y, u = (int)after.X, v = (int)after.Y;
            if (x == u && y == v) continue;
            Assert.False(map.Wall(x, y, u, v));
            if (courier.Carry != 2 || !Doors.Has(map, Bulkhead.Between(x, y, u, v, true))) continue;
            var mid = new Vector2((x + u + 1) * .5f, (y + v + 1) * .5f);
            Assert.Equal(x == u ? mid.X : mid.Y, x == u ? after.X : after.Y, 4);
            crossed.Add(mid);
        }
        Assert.Equal(new[] { new Vector2(1.5f, 2), new Vector2(3, 2.5f) }, crossed);
        Assert.Equal(1, ship.Deliveries);
        Assert.True(log.Buffer[shield] > 0);
    }
}
