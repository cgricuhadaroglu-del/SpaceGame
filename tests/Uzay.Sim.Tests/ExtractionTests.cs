using System.Numerics;
using Uzay.Sim.Flight;
using Uzay.Sim.World;

namespace Uzay.Sim.Tests;

public sealed class ExtractionTests
{
    // One unobstructed rock within the starting laser's range. All events
    // come from the normal mining and salvage code, never from a test emitter.
    private static (Simulation Sim, Ship Ship, Asteroid Rock) Belt(float amount = 12, string good = "copper_ore")
    {
        var sim = Round5Tests.NewSim();
        var ship = sim.PlayerShip!;
        ship.ClearCargo();
        ship.Teleport(ship.Position, 0);
        ship.Control.Mine = true;
        var rock = new Asteroid
        {
            Id = 901, Good = good, Radius = 3.5f, Amount = amount, StartAmount = amount,
            Position = ship.Position + new Vector2(10, 0)
        };
        sim.CurrentSystem.Asteroids.Clear();
        sim.CurrentSystem.Asteroids.Add(rock);
        return (sim, ship, rock);
    }

    private static Wreck Drop(Simulation sim, Vector2 at, float amount = 2, bool fragment = true)
    {
        var item = new Wreck
        {
            Id = sim.NextWreckId++, Position = at, Life = Mining.FragmentLife, Fragment = fragment,
            Cargo = new() { ["copper_ore"] = amount }
        };
        sim.CurrentSystem.Wrecks.Add(item);
        return item;
    }

    [Theory]
    [InlineData(0, "iron_ore")]
    [InlineData(1, "copper_ore")]
    [InlineData(2, "crystal")]
    [InlineData(3, "ice")]
    [InlineData(4, "void_shard")]
    public void ChargeTracksTheExposedCellAndResetsAtEachBoundary(int variant, string good)
    {
        var full = new Asteroid { Good = good, Variant = variant, Amount = 1, StartAmount = 1 };
        var cells = AsteroidGrid.Remaining(full).ToArray();
        // Exactly one unit per cell makes every boundary exactly representable.
        var rock = new Asteroid
        {
            Good = good, Variant = variant, Position = new(32, -11), Radius = 7,
            Amount = cells.Length, StartAmount = cells.Length
        };
        for (int i = cells.Length; i > 0; i--)
        {
            var expected = rock.Position + new Vector2(cells[i - 1].X, cells[i - 1].Y) * 2;
            Assert.Equal(0f, AsteroidGrid.Progress(rock));
            rock.Amount -= .75f;
            Assert.Equal(.75f, AsteroidGrid.Progress(rock));
            Assert.Equal(expected, AsteroidGrid.Contact(rock, AsteroidGrid.Remaining(rock)));
            rock.Amount -= .25f;
        }
        Assert.Equal(0f, AsteroidGrid.Progress(rock));
        Assert.Equal(rock.Position, AsteroidGrid.Contact(rock, AsteroidGrid.Remaining(rock)));
    }

    [Fact]
    public void LastPassFracturesEachRemovedCellExactlyOnceInOutsideInOrder()
    {
        var (sim, ship, rock) = Belt(.25f);
        var cells = AsteroidGrid.Remaining(rock).ToArray();
        Mining.Step(sim, ship, 2);
        Mining.Step(sim, ship, 2);
        Assert.Null(ship.MiningTargetId);
        Assert.Equal(0f, rock.Amount);
        Assert.Equal(.25f, ship.CargoOf(rock.Good));
        var history = sim.Extraction.Recent;
        var events = history.Where(e => e.Kind == ExtractionKind.Fracture).ToArray();
        Assert.Equal(cells.Length, events.Length);
        for (int i = 0; i < events.Length; i++)
        {
            var e = events[i];
            Assert.Equal(rock.Id, e.ObjectId);
            Assert.Equal(ship.Id, e.ShipId);
            Assert.Equal(rock.Good, e.Good);
            Assert.Equal(rock.Position, e.To);
            Assert.Equal(AsteroidGrid.Contact(rock, cells.AsSpan(0, cells.Length - i)), e.From);
            Assert.Equal(i == events.Length - 1, e.Exhausted);
        }
        Assert.Single(history, e => e.Exhausted);
        Assert.Equal(events[0].From, Assert.Single(history, e => e.Kind == ExtractionKind.Stream).From);
    }

    [Fact]
    public void FlowEventsFollowExtractedMassAndDoNotGrantAdditionalCargo()
    {
        var (sim, ship, rock) = Belt();
        for (int tick = 0; tick < 90; tick++) sim.Update(SimClock.StepSeconds);
        var streams = sim.Extraction.Recent.Where(e => e.Kind == ExtractionKind.Stream).ToArray();
        Assert.NotEmpty(streams);
        Assert.Equal((int)(MathF.Ceiling(rock.StartAmount * 5) - MathF.Ceiling(rock.Amount * 5)), streams.Length);
        Assert.Equal(rock.StartAmount - rock.Amount, ship.CargoOf(rock.Good), 3);
        Assert.All(streams, e =>
        {
            Assert.Equal(ship.Id, e.ShipId);
            Assert.Equal(rock.Id, e.ObjectId);
            Assert.True(e.Amount > 0);
            Assert.False(e.Exhausted);
            Assert.Equal(rock.Position, e.To);
        });
    }

    [Fact]
    public void GasHasFlowButNoSolidFractures()
    {
        var (sim, ship, rock) = Belt(.25f, "gas");
        Mining.Step(sim, ship, 2);
        var e = Assert.Single(sim.Extraction.Recent);
        Assert.Equal(ExtractionKind.Stream, e.Kind);
        Assert.Equal(rock.Position, e.From);
        Assert.Equal(rock.Good, e.Good);
        Assert.Equal(0f, AsteroidGrid.Progress(rock));
    }

    [Theory]
    [InlineData(15)]
    [InlineData(24)]
    [InlineData(30)]
    [InlineData(120)]
    public void EqualSimulationTimeKeepsTheSameEventsAcrossFrameRates(int fps)
    {
        var (expected, _, baseline) = Belt(1.25f);
        var (actual, _, rock) = Belt(1.25f);
        // Begin half a tick into a frame. Floating-point rounding at exactly
        // one second can otherwise leave the last tick pending at 24 FPS.
        expected.Update(SimClock.StepSeconds / 2);
        actual.Update(SimClock.StepSeconds / 2);
        for (int i = 0; i < SimClock.TicksPerSecond; i++) expected.Update(SimClock.StepSeconds);
        for (int i = 0; i < fps; i++) actual.Update(1d / fps);
        Assert.NotEmpty(expected.Extraction.Recent);
        Assert.Equal(expected.Clock.Tick, actual.Clock.Tick);
        Assert.Equal(baseline.Amount, rock.Amount);
        Assert.Equal(expected.Extraction.Recent.ToArray(), actual.Extraction.Recent.ToArray());
    }

    [Fact]
    public void FragmentLinksARealCutToOnePickupOfTheActualGood()
    {
        var (sim, ship, rock) = Belt(12, "iron_ore");
        Vector2 contact = default;
        for (int i = 0; i < 1800 && sim.FragmentsSpawned == 0; i++)
        {
            contact = AsteroidGrid.Contact(rock, AsteroidGrid.Remaining(rock));
            sim.Update(SimClock.StepSeconds);
        }
        Assert.Equal(1, sim.FragmentsSpawned);
        Assert.Equal(Mining.FragmentEvery + sim.MinedSinceFragment, ship.CargoUsed, 3);
        var item = Assert.Single(sim.CurrentSystem.Wrecks, w => w.Fragment);
        var release = Assert.Single(sim.Extraction.Recent, e => e.Kind == ExtractionKind.Release);
        Assert.Equal(sim.Clock.Tick, release.Tick);
        Assert.Equal(contact, release.From);
        Assert.Equal(item.Position, release.To);
        Assert.Equal(item.Id, release.ObjectId);
        Assert.Equal(Mining.FragmentAmount, release.Amount);
        Assert.Equal(Assert.Single(item.Cargo).Key, release.Good);

        var before = ship.CargoOf(release.Good);
        ship.Control.Mine = false;
        ship.Teleport(item.Position + Vector2.UnitX, 0);
        sim.Update(SimClock.StepSeconds);
        sim.Update(SimClock.StepSeconds);
        var pickup = Assert.Single(sim.Extraction.Recent, e => e.Kind == ExtractionKind.Collection);
        Assert.Equal(release.Tick + 1, pickup.Tick);
        Assert.Equal(release.ObjectId, pickup.ObjectId);
        Assert.Equal(ship.Id, pickup.ShipId);
        Assert.Equal(item.Position, pickup.From);
        Assert.Equal(ship.Position, pickup.To);
        Assert.Equal(release.Good, pickup.Good);
        Assert.Equal(release.Amount, pickup.Amount);
        Assert.Equal(before + pickup.Amount, ship.CargoOf(pickup.Good), 4);
        Assert.DoesNotContain(item, sim.CurrentSystem.Wrecks);
    }

    [Fact]
    public void FullHoldNeverEmitsPhantomWorkEvenWithTargetLock()
    {
        var (sim, ship, rock) = Belt();
        ship.AddCargo("ice", ship.CargoFree);
        var piece = Drop(sim, ship.Position);
        Mining.Step(sim, ship, 1);
        Salvage.Step(sim, .1f);
        Assert.Equal(rock.Id, ship.MiningTargetId);
        Assert.Equal(rock.StartAmount, rock.Amount);
        Assert.Equal(2f, piece.Total);
        Assert.Empty(sim.Extraction.Recent);
        Assert.Empty(sim.Pickups);
    }

    [Fact]
    public void PartialPickupReflectsTheTransferredMassAndKeepsTheRemainder()
    {
        var (sim, ship, _) = Belt();
        ship.AddCargo("ice", ship.CargoFree - .75f);
        var piece = Drop(sim, ship.Position);
        Salvage.Step(sim, .1f);
        Salvage.Step(sim, .1f);
        Assert.Equal(.75f, Assert.Single(sim.Extraction.Recent).Amount);
        Assert.Equal(1.25f, piece.Total);
        ship.AddCargo("ice", -2);
        Salvage.Step(sim, .1f);
        Assert.Equal(new[] { .75f, 1.25f }, sim.Extraction.Recent.Select(e => e.Amount));
        Assert.Equal(2f, ship.CargoOf("copper_ore"));
        Assert.DoesNotContain(piece, sim.CurrentSystem.Wrecks);
    }

    [Fact]
    public void FleetCollectorOwnsItsPickupAndPlayerCannotDuplicateIt()
    {
        var (sim, ship, _) = Belt();
        var helper = sim.Spawn(ship.Design, ship.Position + Vector2.UnitX);
        var piece = Drop(sim, helper.Position + Vector2.UnitX);
        SalvageOrder.Collect(sim, helper);
        Salvage.Step(sim, .1f);
        var pickup = Assert.Single(sim.Extraction.Recent);
        Assert.Equal(ExtractionKind.Collection, pickup.Kind);
        Assert.Equal(helper.Id, pickup.ShipId);
        Assert.Equal(piece.Id, pickup.ObjectId);
        Assert.Equal(helper.Position, pickup.To);
        Assert.Equal(2f, helper.CargoUsed);
        Assert.Equal(0f, ship.CargoUsed);
    }

    [Fact]
    public void OrdinarySalvageAndDistantExpiredFragmentsHaveNoMiningCue()
    {
        var (sim, ship, _) = Belt();
        var debris = Drop(sim, ship.Position, fragment: false);
        var expired = Drop(sim, ship.Position + new Vector2(50, 0));
        expired.Life = .01f;
        Salvage.Step(sim, .1f);
        Assert.Equal(0f, debris.Total);
        Assert.Equal(2f, expired.Total);
        Assert.DoesNotContain(expired, sim.CurrentSystem.Wrecks);
        Assert.Equal(2f, ship.CargoUsed);
        Assert.Empty(sim.Extraction.Recent);
    }

    [Fact]
    public void PausedHistoryExpiresOnlyAfterTwoRunningSeconds()
    {
        var (sim, ship, _) = Belt();
        ship.Control.Mine = false;
        Drop(sim, ship.Position);
        sim.Update(SimClock.StepSeconds);
        var e = Assert.Single(sim.Extraction.Recent);
        sim.Clock.Paused = true;
        for (int i = 0; i < 200; i++) sim.Update(SimClock.StepSeconds);
        Assert.Equal(e, Assert.Single(sim.Extraction.Recent));
        Assert.Equal(e.Tick, sim.Clock.Tick);
        sim.Clock.Paused = false;
        for (int i = 1; i < 2 * SimClock.TicksPerSecond; i++) sim.Update(SimClock.StepSeconds);
        Assert.Equal(e, Assert.Single(sim.Extraction.Recent));
        sim.Update(SimClock.StepSeconds);
        Assert.Empty(sim.Extraction.Recent);
    }

    [Fact]
    public void LargeSalvageBurstBoundsOnlyHistoryAndRetainsNewestEvents()
    {
        var (sim, ship, _) = Belt();
        var pieces = Enumerable.Range(0, 201).Select(_ => Drop(sim, ship.Position, .01f)).ToArray();
        Salvage.Step(sim, .01f);
        Assert.Equal(2.01f, ship.CargoUsed, 3);
        Assert.Equal(pieces.Length, sim.Pickups.Count);
        Assert.Equal(pieces.TakeLast(192).Select(w => w.Id), sim.Extraction.Recent.Select(e => e.ObjectId));
    }

    [Fact]
    public void ChangingSystemsDiscardsOldEffects()
    {
        var (sim, ship, _) = Belt();
        Mining.Step(sim, ship, 2);
        Assert.NotEmpty(sim.Extraction.Recent);
        sim.DebugEnterSystem(sim.Galaxy.Systems.First(s => s != sim.CurrentSystem).Id, Vector2.Zero);
        Assert.Empty(sim.Extraction.Recent);
    }

    [Fact]
    public void ReloadRestoresCargoAndFloatingOreWithoutReplayingEffects()
    {
        var sim = Round5Tests.NewSim();
        var ship = sim.PlayerShip!;
        Drop(sim, ship.Position);
        var other = Drop(sim, ship.Position + new Vector2(40, 0));
        Salvage.Step(sim, .1f);
        Assert.Single(sim.Extraction.Recent);
        var save = SaveSystem.FromJson(SaveSystem.ToJson(SaveSystem.Capture(sim)));
        SaveSystem.Restore(sim, save, Round5Tests.Cat);
        Assert.Empty(sim.Extraction.Recent);
        Assert.Equal(2f, sim.PlayerShip!.CargoOf("copper_ore"));
        var remaining = Assert.Single(sim.CurrentSystem.Wrecks, w => w.Fragment);
        Assert.Equal(other.Position, remaining.Position);
        Assert.Equal(other.Total, remaining.Total);
    }
}
