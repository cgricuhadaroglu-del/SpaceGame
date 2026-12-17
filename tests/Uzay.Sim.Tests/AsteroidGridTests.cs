using System.Numerics;
using Uzay.Sim.World;

namespace Uzay.Sim.Tests;

public class AsteroidGridTests
{
    [Theory]
    [InlineData(0, "iron_ore")]
    [InlineData(1, "copper_ore")]
    [InlineData(2, "ice")]
    [InlineData(3, "crystal")]
    public void EveryRemainingCellIsConnectedAndKeepsItsPosition(int id, string good)
    {
        var rock = new Asteroid { Id = id, Good = good, Amount = 100, StartAmount = 100 };
        var full = AsteroidGrid.Remaining(rock).ToArray();
        Assert.Contains(full, c => !c.Deposit);
        Assert.Contains(full, c => c.Deposit);
        Assert.Contains(full, c => c.Light < .7f);
        Assert.Equal((0, 0), (full[0].X, full[0].Y));
        var seen = new HashSet<(int X, int Y)>();
        foreach (var cell in full)
        {
            if (seen.Count > 0)
                Assert.Contains(seen, p => Math.Abs(p.X - cell.X) + Math.Abs(p.Y - cell.Y) == 1);
            Assert.True(seen.Add((cell.X, cell.Y)));
        }
        for (int i = 100; i >= 0; i--)
        {
            rock.Amount = i;
            var left = AsteroidGrid.Remaining(rock).ToArray();
            Assert.Equal((int)Math.Ceiling(i * full.Length / 100d), left.Length);
            Assert.Equal(full[..left.Length], left);
        }
    }

    [Fact]
    public void RealMiningAndSaveRestoreKeepTheSameVein()
    {
        var sim = Round5Tests.NewSim();
        var field = sim.Galaxy.Systems.First(s => s.Asteroids.Any(a => a.Good != "gas"));
        var rock = field.Asteroids.First(a => a.Good != "gas");
        var point = rock.Position + new Vector2(rock.Radius + 4, 0);
        sim.DebugEnterSystem(field.Id, point);
        var player = sim.PlayerShip!;
        player.Teleport(point, MathF.PI);
        player.Control.Mine = true;
        var before = AsteroidGrid.Remaining(rock).ToArray();
        for (int i = 0; i < 1200 && AsteroidGrid.Remaining(rock).Length == before.Length; i++)
            Mining.Step(sim, player, 1f / 60f);
        var mined = AsteroidGrid.Remaining(rock).ToArray();
        Assert.True(mined.Length < before.Length);
        Assert.True(player.CargoOf(rock.Good) > 0);
        var json = SaveSystem.ToJson(SaveSystem.Capture(sim));
        var reload = Round5Tests.NewSim();
        SaveSystem.Restore(reload, SaveSystem.FromJson(json), Round5Tests.Cat);
        var restored = reload.Asteroids.Single(a => a.Id == rock.Id);
        Assert.Equal(mined, AsteroidGrid.Remaining(restored).ToArray());
        Deposits.OnNewDay(reload);
        Assert.Equal(before, AsteroidGrid.Remaining(restored).ToArray());
    }

    [Fact]
    public void EmptyAndGasDepositsHaveNoSolidTiles()
    {
        Assert.True(AsteroidGrid.Remaining(new Asteroid { Good = "ice", Amount = 0 }).IsEmpty);
        Assert.True(AsteroidGrid.Remaining(new Asteroid { Good = "gas", Amount = 50 }).IsEmpty);
    }
}
