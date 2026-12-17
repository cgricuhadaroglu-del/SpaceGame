using System.Numerics;
using System.Text.Json;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;

namespace Uzay.Sim.Tests;

public class PoyrazTests
{
    // test_poyraz.py checks this fixture against the packaged workshop fleet.
    private static Blueprint Poyraz()
    {
        var file = Path.GetFullPath(Path.Combine(TestData.DataDir, "..", "..", "tests",
            "Uzay.Sim.Tests", "Fixtures", "poyraz.json"));
        return GameCatalog.Parse<Blueprint>(File.ReadAllText(file), file);
    }

    private static ShipDesign Build(Blueprint bp)
    {
        var build = ShipBuilder.Build(bp, Round5Tests.Cat);
        Assert.True(build.IsValid, string.Join(", ", build.Issues));
        return build.Design!;
    }

    [Fact]
    public void WorkshopBlueprintKeepsItsFinishAfterRenamingSharingAndSaving()
    {
        var bp = Poyraz();
        Assert.Equal("deck_poyraz", bp.Id);
        Assert.Equal("poyraz", bp.Deck!.Finish);
        Assert.Contains(bp.Deck.Paint, p => p.Layer == 0);
        Assert.Contains(bp.Deck.Paint, p => p.Layer == 1 && p.Motif != 0);
        var user = bp with { Id = "user_test", NameKey = "Ada" };
        var shared = BlueprintShare.Import(BlueprintShare.Export(user), Round5Tests.Cat, [user.Id]);
        Assert.Null(shared.ErrorKey);
        Assert.Equal("user_test_2", shared.Blueprint!.Id);
        Assert.Equal("poyraz", shared.Blueprint.Deck!.Finish);

        var sim = Round5Tests.NewSim();
        sim.ReplacePlayerShip(Build(shared.Blueprint));
        var json = SaveSystem.ToJson(SaveSystem.Capture(sim));
        var restored = Round5Tests.NewSim();
        SaveSystem.Restore(restored, SaveSystem.FromJson(json), Round5Tests.Cat);
        var saved = restored.PlayerShip!.Design.Blueprint;
        Assert.Equal("user_test_2", saved.Id);
        Assert.Equal("poyraz", saved.Deck!.Finish);
        Assert.Equal(bp.Deck.Paint, saved.Deck.Paint);
        Assert.Equal(bp.Shape, saved.Shape);
        Assert.Equal(bp.Parts, saved.Parts);
    }

    [Fact]
    public void HullFinishSurvivesEditsErasureAndRebasingEvenWithoutAnyMarks()
    {
        var hull = Build(Poyraz()).Hull;
        var finish = DeckPlan.Empty with { Finish = "poyraz" };
        var paint = new Mark(5, 6, 1, 0xfeb343, 3, 1);
        var hatch = new Bulkhead(5, 6, false, true);
        var edits = finish.Brush(paint).Hatch(hatch).Reserve(4, 7, "iron_ore").Filter(6, 4, 1);
        var shifted = edits.Shift(hull, 1, 0)!;
        Assert.Equal("poyraz", shifted.Finish);
        Assert.Equal(paint with { X = 6 }, Assert.Single(shifted.Paint));
        Assert.Equal(hatch with { X = 6 }, Assert.Single(shifted.Doors));
        Assert.Equal(new Bin(5, 7, "iron_ore"), Assert.Single(shifted.Bins));
        Assert.Equal(new FeedRoom(7, 4, 1), Assert.Single(shifted.Stores));
        var erased = edits.Brush(paint, erase: true).Hatch(hatch, reset: true)
            .Reserve(4, 7, null).Filter(6, 4, 0);
        foreach (var deck in new[] { erased.Compact(), edits.Shift(hull, hull.Width, 0) })
        {
            Assert.NotNull(deck);
            Assert.Equal("poyraz", deck.Finish);
            Assert.Empty(deck.Paint);
            Assert.Empty(deck.Doors);
            Assert.Empty(deck.Bins);
            Assert.Empty(deck.Stores);
        }
        Assert.Single(edits.Paint);
        Assert.Empty(finish.Paint);
        Assert.Null(DeckPlan.Empty.Compact());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void LegacySaveDoesNotAcquireAFinishWhenLoadedAndSavedAgain(bool painted)
    {
        var deck = painted ? DeckPlan.Empty.Brush(new(3, 2, 0, 0xd74332)) : null;
        var bp = TestData.LoadBlueprint("heavy_hauler") with { Deck = deck };
        var sim = Round5Tests.NewSim();
        sim.ReplacePlayerShip(Build(bp));
        var oldSave = SaveSystem.ToJson(SaveSystem.Capture(sim));
        Assert.DoesNotContain("\"finish\"", oldSave, StringComparison.OrdinalIgnoreCase);
        var loaded = Round5Tests.NewSim();
        SaveSystem.Restore(loaded, SaveSystem.FromJson(oldSave), Round5Tests.Cat);
        var saved = loaded.PlayerShip!.Design.Blueprint;
        Assert.Equal(bp.Id, saved.Id);
        Assert.Null(saved.Deck?.Finish);
        Assert.Equal(deck?.Paint, saved.Deck?.Paint);
        var again = SaveSystem.ToJson(SaveSystem.Capture(loaded));
        using var before = JsonDocument.Parse(oldSave);
        using var after = JsonDocument.Parse(again);
        static string Plan(JsonDocument doc) =>
            doc.RootElement.GetProperty("player").GetProperty("blueprint").GetRawText();
        Assert.Equal(Plan(before), Plan(after));
    }

    [Fact]
    public void PilotAcquiresAPirateFiresBothBatteriesAndReceivesAResupply()
    {
        var sim = Round5Tests.NewSim();
        var ship = sim.ReplacePlayerShip(Build(Poyraz()));
        ship.Teleport(ship.Position + new Vector2(0, -220), 0);
        var pirate = sim.SpawnPirateAt(ship.Position + new Vector2(26, 0), MathF.PI)!;
        var fired = new HashSet<int>();
        bool hit = false;
        int ammo = ship.Ammo;
        for (int tick = 0; tick < 6 * SimClock.TicksPerSecond; tick++)
        {
            ship.Control.Fire = ship.CurrentTargetId == pirate.Id;
            sim.Update(SimClock.StepSeconds);
            foreach (var e in sim.Events)
            {
                if (e.ShipId == ship.Id && e.Kind == CombatEventKind.Fired)
                    fired.Add(e.PartIndex);
                if (e.ShipId == pirate.Id && e.Kind is CombatEventKind.ShieldHit or CombatEventKind.Hit)
                    hit = true;
            }
        }
        Assert.Equal(2, fired.Count(i => ship.Design.Parts[i].Def.Id == "cannon"));
        Assert.Equal(2, fired.Count(i => ship.Design.Parts[i].Def.Id == "laser"));
        Assert.True(hit);
        Assert.True(ship.Ammo < ammo);
        Assert.True(ship.Deliveries > 0);
    }

    [Theory]
    [InlineData("cannon", "missile_magazine", 1, 2)]
    [InlineData("laser", "reactor_small", 2, 2)]
    [InlineData("shield_generator", "reactor_small", 2, 1)]
    public void CrewCanDeliverTheCorrectLoadToEveryConsumer(string receiver, string depot, int kind, int count)
    {
        var design = Build(Poyraz());
        var parts = design.Parts;
        var targets = Enumerable.Range(0, parts.Count).Where(i => parts[i].Def.Id == receiver).ToArray();
        Assert.Equal(count, targets.Length);
        foreach (int target in targets)
        {
            var sim = Round5Tests.NewSim(player: false);
            var ship = sim.Spawn(design, Vector2.Zero);
            sim.PlayerShipId = ship.Id;
            Assert.True(Roster.Active(sim, ship));
            var courier = ship.Agents![0];
            int source = CrewDispatch.FindSource(design, target, ship);
            Assert.True(source >= 0, $"No supply route for {receiver} #{target}");
            Assert.Equal(depot, parts[source].Def.Id);
            foreach (var member in sim.Mech.Roster)
                Roster.SetOrders(sim, member.Id, new(0, 0, 0));
            Roster.SetOrders(sim, courier.Member,
                new CrewOrders(3, 0, 0).From(parts[source]).Assign(parts[target]));
            var log = Logistics.State(ship);
            log.Buffer[target] = 0;
            var doors = Doors.For(design);
            bool pickedUp = false;
            for (int tick = 0; tick < 15 * SimClock.TicksPerSecond && ship.Deliveries == 0; tick++)
            {
                var from = courier.Pos;
                Roster.Step(sim, ship, log, (float)SimClock.StepSeconds);
                var to = courier.Pos;
                if ((int)from.X != (int)to.X || (int)from.Y != (int)to.Y)
                    Assert.False(doors.Wall((int)from.X, (int)from.Y, (int)to.X, (int)to.Y));
                if (courier.Task != 2) continue;
                Assert.Equal(source, courier.Source);
                Assert.Equal(target, courier.Part);
                Assert.Equal(kind, courier.Carry);
                Assert.Equal(0, log.Buffer[target]);
                if (!pickedUp) Assert.Equal(parts[source].CellCenter, courier.Pos);
                pickedUp = true;
            }
            Assert.True(pickedUp);
            Assert.Equal(1, ship.Deliveries);
            Assert.Equal(parts[target].CellCenter, courier.Pos);
            Assert.Equal(0, courier.Carry);
            Assert.True(log.Buffer[target] > 0);
        }
    }
}
