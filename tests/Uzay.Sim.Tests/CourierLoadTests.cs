using System.Numerics;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;

namespace Uzay.Sim.Tests;

public class CourierLoadTests
{
    [Theory]
    [InlineData("cannon", 1, "missile_magazine")]
    [InlineData("laser", 2, "reactor_small")]
    [InlineData("missile_rack", 3, "missile_magazine")]
    public void CourierCarriesReadyLoadOnlyBetweenPickupAndDelivery(string gun, int kind, string depot)
    {
        var bp = new Blueprint
        {
            Id = "supply_route",
            Hull = "hull_frigate",
            Shape = ["####.###......", "##############"],
            Parts =
            [
                new("reactor_small", 1, 1), new("missile_magazine", 3, 1),
                new("bridge", 6, .5f), new("engine_small", 7.5f, .5f),
                new(gun, 13, 1.5f),
                .. Enumerable.Range(4, 8).Select(x => new PartPlacement("corridor", x + .5f, 1.5f))
            ]
        };
        var result = ShipBuilder.Build(bp, Round5Tests.Cat);
        Assert.True(result.IsValid);
        var sim = Round5Tests.NewSim(player: false);
        var ship = sim.Spawn(result.Design!, Vector2.Zero);
        sim.PlayerShipId = ship.Id;
        Assert.True(Roster.Active(sim, ship));
        var courier = ship.Agents![0];
        var parts = ship.Design.Parts.ToList();
        int source = parts.FindIndex(p => p.Def.Id == depot);
        int target = parts.FindIndex(p => p.Def.Id == gun);
        foreach (var member in sim.Mech.Roster)
            Roster.SetOrders(sim, member.Id, new(0, 0, 0));
        Roster.SetOrders(sim, courier.Member, new CrewOrders(3, 0, 0).From(parts[source]).Assign(parts[target]));

        var log = Logistics.State(ship);
        log.Buffer[target] = 0;
        float stock = RoomStores.Quantity(ship, source, kind);
        int ammo = ship.Ammo;
        bool approached = false, picked = false, carried = false;
        for (int tick = 0; tick < 8 * SimClock.TicksPerSecond && ship.Deliveries == 0; tick++)
        {
            Roster.Step(sim, ship, log, (float)SimClock.StepSeconds);
            if (courier.Task == 1)
            {
                Assert.Equal(0, courier.Carry);
                approached = true;
            }
            if (courier.Task != 2) continue;
            Assert.Equal(source, courier.Source);
            Assert.Equal(target, courier.Part);
            Assert.Equal(kind, courier.Carry);
            Assert.Equal(0f, log.Buffer[target]);
            if (!picked)
            {
                Assert.Equal(parts[source].CellCenter, courier.Pos);
                Assert.Equal(stock - 1, RoomStores.Quantity(ship, source, kind));
                picked = true;
            }
            if (courier.Pos.X is >= 6 and < 10 && courier.Pos.Y > 1) carried = true;
        }
        Assert.True(approached && picked && carried);
        Assert.Equal(1, ship.Deliveries);
        Assert.Equal(parts[target].CellCenter, courier.Pos);
        Assert.True(log.Buffer[target] > 0);
        Assert.Equal(0, courier.Carry);
        Assert.Equal(ammo, ship.Ammo);
    }
}
