using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;

namespace Uzay.Sim.Tests;

public sealed class RaiderAndPortTests
{
    public static IEnumerable<object[]> PirateHulls()
    {
        var eco = TestData.LoadEconomy();
        foreach (string id in eco.PirateVariants.Append(eco.PirateShip).Append(eco.PirateNest)
                     .Concat(RaceKit.Roles.Select(role => "korsan_" + role)))
            yield return new object[] { id };
    }

    [Theory, MemberData(nameof(PirateHulls))]
    public void PirateRoomFootprintsMatchDamageCellsAndWalkableDeck(string id)
    {
        var result = ShipBuilder.Build(TestData.LoadBlueprint(id), Round5Tests.Cat);
        Assert.True(result.IsValid, $"{id}: {string.Join(", ", result.Issues)}");
        var design = result.Design!;
        var cells = DesignCells.For(design);
        var deck = Doors.For(design);
        Assert.Contains(design.Parts, p => p.Def.IsGun);
        Assert.True(cells.Anchor >= 0 && cells.Core[cells.Anchor]);
        for (int i = 0; i < design.Parts.Count; i++)
        {
            var p = design.Parts[i];
            Assert.Equal(p.Def.Width * p.Def.Height, cells.PartCells[i].Length);
            Assert.Equal(Doors.IsRoom(p.Def), deck.Room[i]);
            foreach (int c in cells.PartCells[i])
            {
                int x = c % cells.W, y = c / cells.W;
                Assert.True(cells.Hull[c]);
                Assert.True(p.Rect.Contains(new Vector2(x + .5f, y + .5f)));
                Assert.Equal(i, Assert.Single(cells.CellParts[c]!));
                Assert.Equal(i, deck.Owner[x, y]);
                Assert.Equal(!Logistics.BlocksCrew(p.Def), deck.Walkable(x, y));
                Assert.Equal(p.Def.Category == PartCategory.Bridge, cells.Core[c]);
            }
        }
        for (int c = 0; c < cells.Hull.Length; c++)
        {
            if (cells.CellParts[c] is not null) continue;
            int x = c % cells.W, y = c / cells.W;
            Assert.Equal(cells.Hull[c] ? -1 : -2, deck.Owner[x, y]);
            Assert.Equal(cells.Hull[c], deck.Walkable(x, y));
        }
        Assert.NotEmpty(deck.Sites);
        foreach (var door in deck.Sites)
        {
            Assert.Equal(1, Math.Abs(door.Ax - door.Bx) + Math.Abs(door.Ay - door.By));
            Assert.Equal(door.Pa, deck.Owner[door.Ax, door.Ay]);
            Assert.Equal(door.Pb, deck.Owner[door.Bx, door.By]);
            Assert.NotEqual(door.Pa, door.Pb);
            Assert.True(deck.Walkable(door.Ax, door.Ay) && deck.Walkable(door.Bx, door.By));
            Assert.False(deck.Wall(door.Ax, door.Ay, door.Bx, door.By));
        }
    }

    [Theory, MemberData(nameof(PirateHulls))]
    public void EnemyAiFiresFromAnOccupiedMountOnTheRotatedHull(string id)
    {
        var sim = Round5Tests.NewSim();
        var player = sim.PlayerShip!;
        player.Teleport(new Vector2(0, -500), 0);
        var ai = id == sim.Economy.PirateNest ? AiKind.Nest : AiKind.Pirate;
        var design = Round5Tests.D(id);
        // Leave a clear shot even when the enemy is a forty-cell dreadnought.
        float distance = Math.Max(22, design.Radius + player.Design.Radius + 5);
        var enemy = sim.Spawn(design, player.Position + Vector2.UnitX * distance, MathF.PI, 1, ai);
        for (int tick = 0; tick < 8 * SimClock.TicksPerSecond; tick++)
        {
            sim.Update(SimClock.StepSeconds);
            foreach (var shot in sim.Events)
            {
                if (shot.Kind != CombatEventKind.Fired || shot.ShipId != enemy.Id) continue;
                Assert.Equal(player.Id, enemy.CurrentTargetId);
                var mount = enemy.Design.Parts[shot.PartIndex];
                Assert.True(mount.Def.IsGun);
                Assert.Equal(mount.Def.Id, shot.WeaponId);
                Assert.NotEmpty(DesignCells.For(enemy.Design).PartCells[shot.PartIndex]);
                var center = enemy.Position + FlightModel.Rotate(enemy.Design.PartCenterLocal(shot.PartIndex), enemy.Angle);
                float barrel = Math.Max(mount.W, mount.H) / 2;
                Assert.InRange(Vector2.Distance(shot.Position, center), barrel - .001f, barrel + .001f);
                Assert.Contains(sim.Projectiles, p => p.OwnerId == enemy.Id && p.WeaponId == shot.WeaponId &&
                    Vector2.Distance(p.PrevPosition, shot.Position) < .001f &&
                    Vector2.Dot(p.Velocity, player.Position - shot.Position) > 0);
                return;
            }
        }
        Assert.Fail($"{id} did not fire at the player within eight seconds.");
    }

    [Fact]
    public void PirateWaveIdentifiesBothRaidersAndLargerRaceShips()
    {
        var sim = Round5Tests.NewSim();
        sim.Catalog = Round5Tests.Cat;
        sim.CurrentSystem.Danger = 3;
        sim.PirateVariants.AddRange(sim.Economy.PirateVariants.Select(Round5Tests.D));
        sim.ShipyardDesigns.AddRange(sim.Economy.FleetShips.Select(Round5Tests.D));
        sim.RaceShips.AddRange(RaceKit.Roles.Select(role => Round5Tests.D("korsan_" + role)));
        var ids = BigBattle.SpawnPirates(sim, new Vector2(200, 100), MathF.PI, 24, 5);
        Assert.Equal(24, ids.Distinct().Count());
        var wave = ids.Select(id => sim.FindShip(id)!).ToList();
        Assert.Contains(wave, s => s.Design.Blueprint.Id.StartsWith("pirate_", StringComparison.Ordinal));
        Assert.Contains(wave, s => s.Design.Blueprint.Race == "korsan" && s.Design.Hull.SizeClass >= 2);
        Assert.All(wave, ship =>
        {
            Assert.Equal(1, ship.Faction);
            Assert.Equal(AiKind.Pirate, ship.Ai);
            Assert.Equal("korsan", ship.Style);
            Assert.Contains(ship.Design.Parts, p => p.Def.IsGun);
        });
    }

    [Fact]
    public void JumpLeadsToSurveyablePlanetAndDockOnTheSameSystemGrid()
    {
        var sim = Round5Tests.NewSim();
        var gate = sim.CurrentSystem.Gates.First(g =>
            sim.Galaxy[g.ToSystem].Planets.Count > 0 && sim.Galaxy[g.ToSystem].Stations.Count > 0);
        var player = sim.PlayerShip!;
        player.Teleport(gate.Position, 0);
        Assert.Same(gate, sim.PlayerGate());
        Assert.True(sim.Jump(gate));
        var system = sim.CurrentSystem;
        Assert.Equal(gate.ToSystem, system.Id);
        var planet = system.Planets[^1];
        var center = system.StarPosition + new Vector2(MathF.Cos(planet.Angle), MathF.Sin(planet.Angle)) * planet.Orbit;
        player.Teleport(center + Vector2.UnitY * planet.Size, 0);
        Assert.Equal(system.Planets.Count - 1, Surveys.NearPlanet(sim, player));

        var port = sim.NearestStation(center)!;
        var approach = port.Grid.Approach(center - port.Position, port.Def.Radius, port.Level);
        player.Teleport(port.Position + approach, 0);
        Assert.Same(port, sim.DockedStation(player));
        Assert.True(port.TryDock(player.Position, out var berth));
        var cell = port.Grid.CellAt(berth - port.Position, port.Def.Radius, port.Level);
        Assert.Equal("lock", port.Grid[cell.X, cell.Y]);
        Assert.InRange(Vector2.Distance(berth, port.Position +
            port.Grid.Center(cell.X, cell.Y, port.Def.Radius, port.Level)), 0, .001f);
    }
}
