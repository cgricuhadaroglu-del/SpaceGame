using System.Numerics;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;

namespace Uzay.Sim.Tests;

public class FlightTests
{
    private static readonly Data.GameCatalog Cat = TestData.LoadCatalog();
    private static readonly FlightSettings Settings = TestData.LoadFlight();

    private static ShipDesign Design(string id) => ShipBuilder.Build(TestData.LoadBlueprint(id), Cat).Design!;

    private static (Simulation sim, Ship ship) Make(string id)
    {
        var sim = new Simulation(Settings);
        var ship = sim.Spawn(Design(id), Vector2.Zero);
        return (sim, ship);
    }

    private static void Run(Simulation sim, double seconds)
    {
        int frames = (int)Math.Round(seconds * 60);
        for (int i = 0; i < frames; i++) sim.Update(SimClock.StepSeconds + 1e-9);
    }

    [Fact]
    public void FullThrust_ApproachesTopSpeed_AndNeverExceedsIt()
    {
        var (sim, ship) = Make("light_scout");
        ship.Control.Thrust = 1;
        for (int i = 0; i < 20 * 60; i++)
        {
            sim.Update(SimClock.StepSeconds);
            Assert.True(ship.Velocity.Length() <= ship.Performance.TopSpeed + 0.01f);
        }
        Assert.InRange(ship.Velocity.Length(), ship.Performance.TopSpeed * 0.97f, ship.Performance.TopSpeed + 0.01f);
        Assert.True(ship.Position.X > 0); // açı 0 => +X ileri
        Assert.Equal(0f, ship.Position.Y, 3);
    }

    [Fact]
    public void ReleasingThrust_SlowsDown_LightInertia()
    {
        var (sim, ship) = Make("light_scout");
        ship.Control.Thrust = 1;
        Run(sim, 5);
        float v0 = ship.Velocity.Length();
        ship.Control.Thrust = 0;
        Run(sim, 3);
        float v1 = ship.Velocity.Length();
        Assert.True(v1 < v0 * 0.25f, $"v0={v0} v1={v1}");
        Assert.True(v1 > 0); // ani durmuyor: hafif atalet
    }

    [Fact]
    public void HeavyShip_IsSlowerToAccelerate_AndToTurn()
    {
        var light = Make("light_scout").ship.Performance;
        var heavy = Make("heavy_hauler").ship.Performance;
        Assert.True(heavy.ForwardAccel < light.ForwardAccel * 0.7f, $"{heavy.ForwardAccel} vs {light.ForwardAccel}");
        Assert.True(heavy.TopSpeed < light.TopSpeed);
        Assert.True(heavy.HalfTurnSeconds > light.HalfTurnSeconds * 1.5f, $"{heavy.HalfTurnSeconds} vs {light.HalfTurnSeconds}");
    }

    [Theory]
    [InlineData("light_scout")]
    [InlineData("heavy_hauler")]
    public void TurnToTarget_SettlesWithoutOvershoot(string id)
    {
        var (sim, ship) = Make(id);
        float target = 2.5f;
        ship.Control.TargetAngle = target;
        float maxSeen = 0;
        for (int i = 0; i < 10 * 60; i++)
        {
            sim.Update(SimClock.StepSeconds);
            maxSeen = MathF.Max(maxSeen, ship.Angle);
        }
        Assert.Equal(target, ship.Angle, 3);
        Assert.Equal(0f, ship.AngularVelocity, 3);
        Assert.True(maxSeen <= target + 0.01f, $"aşma: {maxSeen}");
    }

    [Fact]
    public void Turn_TakesShortestWayAcrossPi()
    {
        var (sim, ship) = Make("light_scout");
        ship.Teleport(Vector2.Zero, 3.0f);
        ship.Control.TargetAngle = -3.0f; // kısa yol +0.28 rad, saat yönünde
        sim.Update(SimClock.StepSeconds * 3);
        Assert.True(ship.AngularVelocity > 0);
        Run(sim, 3);
        Assert.Equal(-3.0f, ship.Angle, 3);
    }

    [Fact]
    public void Strafe_MovesSideways()
    {
        var (sim, ship) = Make("light_scout");
        ship.Control.Strafe = 1; // sağ = +Y (ekranda aşağı) açı 0'da
        Run(sim, 1);
        Assert.True(ship.Position.Y > 0);
        Assert.Equal(0f, ship.Position.X, 3);
    }

    [Fact]
    public void Paused_ShipDoesNotMove()
    {
        var (sim, ship) = Make("light_scout");
        ship.Control.Thrust = 1;
        sim.Clock.Paused = true;
        Run(sim, 2);
        Assert.Equal(Vector2.Zero, ship.Position);
    }

    [Fact]
    public void SameInputs_GiveIdenticalResults()
    {
        Vector2 Fly()
        {
            var (sim, ship) = Make("heavy_hauler");
            for (int i = 0; i < 600; i++)
            {
                ship.Control.Thrust = (i / 60) % 2 == 0 ? 1 : -0.5f;
                ship.Control.Strafe = (i / 90) % 2 == 0 ? 0.3f : -1;
                ship.Control.TargetAngle = i * 0.01f;
                sim.Update(1.0 / 47); // düzensiz kare hızı
            }
            return ship.Position;
        }
        Assert.Equal(Fly(), Fly());
    }

    [Fact]
    public void Interpolation_IsBetweenPreviousAndCurrent()
    {
        var (sim, ship) = Make("light_scout");
        ship.Control.Thrust = 1;
        Run(sim, 1);
        var mid = ship.InterpolatedPosition(0.5f);
        Assert.InRange(mid.X, ship.PrevPosition.X, ship.Position.X);
    }

    [Fact]
    public void Angles_Normalize()
    {
        Assert.Equal(0f, Angles.Normalize(MathF.Tau), 4);
        Assert.Equal(MathF.PI, Angles.Normalize(-MathF.PI), 4);
        Assert.Equal(-0.5f, Angles.Delta(0.25f, -0.25f), 4);
    }
}
