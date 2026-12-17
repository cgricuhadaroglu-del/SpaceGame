using System.Numerics;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;

namespace Uzay.Sim.Tests;

public class FleetFinishTests
{
    // test_fleet.py checks the workshop's current plans against these
    // hulls and ordered part placements. Deliberately keep paint out of the fixture.
    private static readonly Blueprint[] Hulls = LoadHulls();

    private static Blueprint[] LoadHulls()
    {
        var file = Path.GetFullPath(Path.Combine(TestData.DataDir, "..", "..", "tests",
            "Uzay.Sim.Tests", "Fixtures", "fleet-contract.json"));
        return GameCatalog.Parse<Blueprint[]>(File.ReadAllText(file), file);
    }

    public static IEnumerable<object[]> Ships() => Hulls.Select(bp => new object[] { bp.Id });

    private static ShipDesign Build(Blueprint bp)
    {
        var result = ShipBuilder.Build(bp, Round5Tests.Cat);
        Assert.True(result.IsValid, $"{bp.Id}: {string.Join(", ", result.Issues)}");
        return result.Design!;
    }

    private static Blueprint Finished(string id)
    {
        var bp = Hulls.Single(b => b.Id == id);
        return bp with { Deck = new DeckPlan { Finish = id["deck_".Length..] } };
    }

    [Theory, MemberData(nameof(Ships))]
    public void FinishSurvivesEditsSharingAndSaveWithoutChangingShipStats(string id)
    {
        var original = Build(Hulls.Single(bp => bp.Id == id));
        var bp = Finished(id);
        var bridge = original.Parts.Single(p => p.Def.Category == PartCategory.Bridge);
        var mark = new Mark((int)bridge.CX, (int)bridge.CY, 1, 0x6ee6d4, 3, 2);
        var painted = bp.Deck!.Brush(mark);
        var erased = painted.Brush(mark, erase: true).Compact();
        Assert.NotNull(erased);
        Assert.Equal(bp.Deck.Finish, erased.Finish);
        Assert.Empty(erased.Paint);
        Assert.Equal(mark, Assert.Single(painted.Paint));

        var edited = bp with { Id = "user_edited", NameKey = "Ada", Deck = painted };
        var shared = BlueprintShare.Import(BlueprintShare.Export(edited), Round5Tests.Cat, [edited.Id]);
        Assert.Null(shared.ErrorKey);
        Assert.Equal(bp.Deck.Finish, shared.Blueprint!.Deck!.Finish);
        var sim = Round5Tests.NewSim();
        sim.ReplacePlayerShip(Build(shared.Blueprint));
        var save = SaveSystem.ToJson(SaveSystem.Capture(sim));
        var loaded = Round5Tests.NewSim();
        SaveSystem.Restore(loaded, SaveSystem.FromJson(save), Round5Tests.Cat);
        var restored = loaded.PlayerShip!.Design;
        Assert.Equal("user_edited_2", restored.Blueprint.Id);
        Assert.Equal(bp.Deck.Finish, restored.Blueprint.Deck!.Finish);
        Assert.Equal(mark, Assert.Single(restored.Blueprint.Deck.Paint));
        Assert.Equal(bp.Shape, restored.Blueprint.Shape);
        Assert.Equal(bp.Parts, restored.Blueprint.Parts);
        Assert.Equal(original.Stats, restored.Stats);
        Assert.Equal(Doors.For(original).Sites, Doors.For(restored).Sites);
    }

    [Theory, MemberData(nameof(Ships))]
    public void StowedCasesAndLocalPowerSurviveARefitSave(string id)
    {
        var sim=Round5Tests.NewSim();
        var ship=sim.ReplacePlayerShip(Build(Finished(id) with {Id="user_refit"}));
        var station=sim.Stations[0];
        ship.Teleport(station.Position,0);
        ship.Velocity=Vector2.Zero;
        ship.ClearCargo();
        sim.Credits=300;
        var status=Ordnance.Buy(sim,station);
        bool fits=ship.CargoCapacity>=1 && RoomCargo.For(ship).Slots.Any(c=>c.Capacity>=1 && (c.Reserved==null || c.Reserved==Ordnance.Case));
        Assert.Equal(fits?TradeResult.Ok:TradeResult.NotEnoughSpace,status);
        var log=Logistics.State(ship);
        for(int i=0;i<ship.Design.Parts.Count;i++)
        {
            var part=ship.Design.Parts[i].Def;
            if(CrewDispatch.Engine(part))log.Buffer[i]=1.5f;
            if(part.Category==PartCategory.Reactor)Assert.True(RoomStores.Take(ship,i,2));
        }
        var save=SaveSystem.ToJson(SaveSystem.Capture(sim));
        var copy=Round5Tests.NewSim();
        SaveSystem.Restore(copy,SaveSystem.FromJson(save),Round5Tests.Cat);
        var back=copy.PlayerShip!;
        Assert.Equal(fits?270:300,copy.Credits);
        Assert.Equal(fits?1:0,back.CargoOf(Ordnance.Case));
        Assert.Equal(0,RoomCargo.For(back).Unassigned(Ordnance.Case));
        Assert.Equal(log.Buffer,Logistics.State(back).Buffer);
        Assert.Equal(log.Prepared,Logistics.State(back).Prepared);
    }

    [Theory, MemberData(nameof(Ships))]
    public void AutomaticDoorsConnectEveryRoomToTheBridge(string id)
    {
        var design = Build(Finished(id));
        var map = Doors.For(design);
        Assert.NotEmpty(map.Sites);
        Assert.Equal(map.Sites.Length, map.Edges.Count);
        foreach (var site in map.Sites)
        {
            var door = Bulkhead.Between(site.Ax, site.Ay, site.Bx, site.By, true);
            Assert.True(Doors.CanPlace(map, door), $"{id}: illegal automatic door {door}");
            Assert.True(Doors.Has(map, door));
            Assert.False(map.Wall(site.Ax, site.Ay, site.Bx, site.By));
        }

        var bridge = design.Parts.Single(p => p.Def.Category == PartCategory.Bridge).CellCenter;
        for (int x = 0; x < design.Hull.Width; x++)
            for (int y = 0; y < design.Hull.Height; y++)
                if (map.Walkable(x, y))
                    Assert.True(map.Connected(bridge, new(x + .5f, y + .5f)), $"{id}: isolated floor ({x}, {y})");
        foreach (var room in design.Parts.Where(p => Doors.IsRoom(p.Def)))
        {
            Assert.True(map.Connected(bridge, room.CellCenter), $"{id}: {room.Def.Id} at {room.CellCenter}");
            CheckPath(design, bridge, room.CellCenter);
        }
    }

    [Theory]
    [InlineData("deck_poyraz", 5)]
    [InlineData("deck_halo", 1)]
    [InlineData("deck_dart", 3)]
    [InlineData("deck_whale", 1)]
    [InlineData("deck_skate", 4)]
    [InlineData("deck_crescent", 2)]
    [InlineData("deck_fork", 1)]
    public void DefaultCrewRefillsEveryWeaponAndShieldWhenAllRunDry(string id, int expected)
    {
        var design = Build(Finished(id));
        var sim = Round5Tests.NewSim(false);
        var ship = sim.Spawn(design, Vector2.Zero);
        sim.PlayerShipId = ship.Id;
        Assert.True(Roster.Active(sim, ship));
        var log = Logistics.State(ship);
        var parts = design.Parts;
        var targets = Enumerable.Range(0, parts.Count).Where(i => CrewDispatch.Consumer(parts[i].Def)).ToArray();
        Assert.Equal(expected, targets.Count(i=>!CrewDispatch.Engine(parts[i].Def)));
        Assert.Equal(parts.Count(p=>p.Def.Category==PartCategory.Engine && p.Def.PowerDraw>0),
            targets.Count(i=>CrewDispatch.Engine(parts[i].Def)));
        foreach (int i in targets)
        {
            int source = CrewDispatch.FindSource(design, i, ship);
            Assert.True(source >= 0, $"{id}: no source for {parts[i].Def.Id} at {parts[i].CellCenter}");
            CheckPath(design, parts[source].CellCenter, parts[i].CellCenter);
            log.Buffer[i] = 0;
        }

        var loads = new HashSet<int>();
        for (int tick = 0; tick < 15 * SimClock.TicksPerSecond && targets.Any(i => log.Buffer[i] == 0); tick++)
        {
            Roster.Step(sim, ship, log, (float)SimClock.StepSeconds);
            foreach (var agent in ship.Agents!)
            {
                if (agent.Task != 2 || !loads.Add(agent.Part)) continue;
                Assert.Equal(CrewDispatch.LoadKind(parts[agent.Part].Def), agent.Carry);
                Assert.True(RoomStores.Allows(design, agent.Source, agent.Carry));
                Assert.Equal(parts[agent.Source].CellCenter, agent.Pos);
            }
        }
        Assert.All(targets, i =>
        {
            Assert.Contains(i, loads);
            Assert.True(log.Buffer[i] > 0, $"{id}: empty {parts[i].Def.Id} at {parts[i].CellCenter}");
        });
    }

    [Theory]
    [InlineData("deck_cinder", "alloy")]
    [InlineData("deck_cinder", "electronics")]
    [InlineData("deck_loom", "alloy")]
    [InlineData("deck_loom", "electronics")]
    [InlineData("deck_whale", "alloy")]
    [InlineData("deck_fork", "alloy")]
    [InlineData("deck_fork", "electronics")]
    public void CrewBringsActualCargoToTheProductionRoom(string id, string output)
    {
        var sim = Round5Tests.NewSim(false);
        var ship = sim.Spawn(Build(Finished(id)), Vector2.Zero);
        sim.PlayerShipId = ship.Id;
        var recipe = Manufacturing.Recipes.Single(r => r.Output == output);
        foreach (var (good, count) in recipe.Inputs)
            ship.AddCargo(good, count);
        Assert.Equal(Manufacturing.Status.Ready, Manufacturing.Check(ship, recipe, out int room));
        var loads = Manufacturing.Loads(sim.Mech, ship, recipe, room).ToArray();
        Assert.NotEmpty(loads);
        foreach (var load in loads)
            CheckPath(ship.Design, load.Point, ship.Design.Parts[room].CellCenter);

        Assert.True(Manufacturing.Enqueue(sim.Mech, recipe));
        Assert.True(Roster.Active(sim, ship));
        var log = Logistics.State(ship);
        bool carried = false;
        for (int tick = 0; tick < 20 * SimClock.TicksPerSecond && sim.Mech.WorkOrders.Count > 0; tick++)
        {
            Manufacturing.Advance(sim, ship, (float)SimClock.StepSeconds);
            Roster.Step(sim, ship, log, (float)SimClock.StepSeconds);
            carried |= ship.Agents!.Any(a => a.Task == 6 && a.Carry == 4 && a.Part == room);
        }
        Assert.True(carried);
        Assert.Empty(sim.Mech.WorkOrders);
        Assert.Equal(1, ship.CargoOf(output));
        Assert.All(recipe.Inputs, input => Assert.Equal(0, ship.CargoOf(input.Good)));
    }

    private static void CheckPath(ShipDesign design, Vector2 start, Vector2 end)
    {
        var map = Doors.For(design);
        var path = Logistics.Path(design, start, end, doors: true);
        Assert.NotEmpty(path);
        Assert.Equal(end, path[^1]);
        var previous = start;
        foreach (var point in path)
        {
            int x = (int)previous.X, y = (int)previous.Y, u = (int)point.X, v = (int)point.Y;
            Assert.True(map.Walkable(u, v));
            if (x != u || y != v)
            {
                Assert.Equal(1, Math.Abs(x - u) + Math.Abs(y - v));
                Assert.False(map.Wall(x, y, u, v));
            }
            previous = point;
        }
    }
}
