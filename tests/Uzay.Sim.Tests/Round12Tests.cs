using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Combat;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

/// <summary>12. tur savaş kuralları: yıldız kalkanı, nokta savunma-dron, torpido sıçraması, asteroit siper, as serisi, enkaz kurtarma, rol sırası.</summary>
public class Round12Tests
{
    private static Simulation Sim()
    {
        var sim = Round5Tests.NewSim();
        foreach (var id in TestData.LoadEconomy().FleetShips) sim.ShipyardDesigns.Add(Round5Tests.D(id));
        sim.DroneDesign = Round5Tests.D("drone_fighter");
        sim.PiratesEnabled = false;
        sim.Mech.FrontBand = 0;
        return sim;
    }

    [Fact]
    public void StarType_ScalesShieldRegen()
    {
        Assert.True(Round12.StarShield("blue") > 1f);
        Assert.True(Round12.StarShield("red") < 1f);
        Assert.Equal(1f, Round12.StarShield("yellow"));
    }

    [Fact]
    public void PointDefense_ShootsEnemyDrones()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        var bs = Fleet.Add(sim, Round5Tests.D("fleet_carrier"), p.Position + new Vector2(200, 0), "");
        var owner = sim.Spawn(sim.PirateDesign!, bs.Position + new Vector2(60, 0), 0, 1, AiKind.Pirate);
        owner.Control = default;
        var drone = sim.Spawn(sim.DroneDesign!, bs.Position + new Vector2(14, 0), 0, 1, AiKind.Drone);
        drone.DroneOwner = owner.Id;
        float hp0 = drone.HullHp + drone.Shield;
        var pd = Round5Tests.Cat.Parts["point_defense"];
        Assert.NotNull(Round12.PdShootDrone(sim, bs, pd));
        Assert.True(drone.Destroyed || drone.HullHp + drone.Shield < hp0);
    }

    [Fact]
    public void Asteroid_BlocksShots()
    {
        var sim = Sim();
        var a = sim.Asteroids.First();
        Assert.True(Round12.BlockedByRock(sim, a.Position));
        Assert.False(Round12.BlockedByRock(sim, a.Position + new Vector2(5000, 5000)));
    }

    [Fact]
    public void AceStreak_RaisesMorale_OnThirdKill()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        var foe = sim.Spawn(sim.PirateDesign!, p.Position + new Vector2(40, 0), 0, 1, AiKind.Pirate);
        foe.Control = default;
        sim.Update(1.0 / 60);
        Assert.NotNull(sim.Battle);
        sim.Morale = 50;
        for (int i = 0; i < 3; i++)
        {
            var d = sim.Spawn(sim.PirateDesign!, p.Position + new Vector2(60, 10 * i), 0, 1, AiKind.Pirate);
            d.LastHitBy = p.Id;
            Veterans.OnDestroyed(sim, d);
        }
        Assert.Equal(50 + Round12.AceMorale, sim.Morale);
        Assert.NotNull(sim.Mech.LastAce);
    }

    [Fact]
    public void LostFleetWreck_GivesCreditsAndPart()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        var at = p.Position + new Vector2(5, 0);
        sim.Mech.LostMarkers.Add(new LostMarker(sim.CurrentSystem.Id, at.X, at.Y, sim.Day, "SHIP_PATROL_CORVETTE"));
        float c0 = sim.Credits;
        int inv0 = sim.Inventory.Values.Sum();
        LostShips.Step(sim);
        Assert.Empty(sim.Mech.LostMarkers);
        Assert.True(sim.Credits > c0);
        Assert.Equal(inv0 + 1, sim.Inventory.Values.Sum());
    }

    [Fact]
    public void RankSlots_PutsCarriersBehindWarships()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        var carrier = Fleet.Add(sim, Round5Tests.D("fleet_carrier"), p.Position, "");
        var cruiser = Fleet.Add(sim, Round5Tests.D("heavy_cruiser"), p.Position, "");
        var vette = Fleet.Add(sim, Round5Tests.D("patrol_corvette"), p.Position, "");
        Round12.RankSlots(sim);
        Assert.Equal(0, cruiser.FleetSlot);
        Assert.True(carrier.FleetSlot > vette.FleetSlot);
    }

    [Fact]
    public void TorpedoSplash_HitsNeighbours()
    {
        var sim = Sim();
        var a = sim.Spawn(sim.PirateDesign!, new Vector2(900, 900), 0, 1, AiKind.Pirate);
        var b = sim.Spawn(sim.PirateDesign!, new Vector2(905, 900), 0, 1, AiKind.Pirate);
        var proj = new Projectile { WeaponId = "torpedo_launcher", Faction = 0 };
        float hp0 = b.HullHp + b.Shield;
        Round12.TorpedoSplashAt(sim, proj, a, a.Position, 80);
        Assert.True(b.HullHp + b.Shield < hp0);
    }
}
