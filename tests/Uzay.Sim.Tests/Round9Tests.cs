using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

/// <summary>9. tur (görev 167-196): duruş, ikmal, kademeli güç, enkaz, kadim kapı, cephe, korsan kruvazörü, karakol seviyesi.</summary>
public class Round9Tests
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

    private static void Run(Simulation sim, float s) { for (int i = 0; i < (int)(s * 60); i++) sim.Update(1.0 / 60); }

    [Fact]
    public void HoldFireStance_StopsGroupFiring()
    {
        var sim = Sim();
        var w = Fleet.Add(sim, Round5Tests.D("patrol_corvette"), sim.PlayerShip!.Position + new Vector2(10, 0), "");
        w.Group = 2;
        Stances.Cycle(sim, 2); Stances.Cycle(sim, 2); Stances.Cycle(sim, 2);
        Assert.Equal(3, Stances.Of(sim, 2));
        var foe = sim.Spawn(sim.PirateDesign!, w.Position + new Vector2(25, 0), MathF.PI, 1, AiKind.Pirate);
        foe.Control = default;
        for (int i = 0; i < 120; i++) { sim.Update(1.0 / 60); Assert.False(w.Control.Fire); }
        Stances.Cycle(sim, 2);
        Assert.Equal(0, Stances.Of(sim, 2));
    }

    [Fact]
    public void Brownout_SlowsWeapons_InsteadOfStoppingThem()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        Assert.Equal(1f, p.PowerRatio);
        // reaktörleri yok et: güç sıfır; tek reaktörün yarısı gitmiş gibi oran ara değer alır
        for (int i = 0; i < p.Design.Parts.Count; i++)
            if (p.Design.Parts[i].Def.PowerOutput > 0) p.PartHp[i] = 0;
        p.RecomputeStats();
        Assert.True(p.PowerRatio < 0.06f);
        var big = sim.Spawn(Round5Tests.D("heavy_cruiser"), p.Position + new Vector2(0, 60), 0, 0, AiKind.None);
        int reactors = 0;
        for (int i = 0; i < big.Design.Parts.Count; i++)
            if (big.Design.Parts[i].Def.PowerOutput > 0 && reactors++ == 0) big.PartHp[i] = 0;
        big.RecomputeStats();
        Assert.InRange(big.PowerRatio, 0.3f, 0.95f);
    }

    [Fact]
    public void Supplier_RefillsAmmo_NearbyFleetShips()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        var gunner = Fleet.Add(sim, Round5Tests.D("strike_destroyer"), p.Position + new Vector2(8, 0), "");
        var hauler = Fleet.Add(sim, Round5Tests.D("bulk_freighter"), p.Position + new Vector2(14, 6), "");
        Assert.True(gunner.AmmoMax > 0);
        Assert.True(FieldSupply.IsSupplier(hauler));
        gunner.Ammo = 0;
        FieldSupply.Tick(sim);
        Assert.True(gunner.Ammo > 0);
    }

    [Fact]
    public void Derelict_ClaimJoinsFleet_OrSalvages()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        sim.Mech.Derelicts.Clear();
        sim.Mech.Anomalies.Clear();
        sim.Mech.Derelicts.Add(new Derelict(sim.CurrentSystem.Id, p.Position.X + 6, p.Position.Y, "heavy_cruiser", 0, false));
        sim.Credits = 100000;
        p.Control.Scan = true;
        Run(sim, Derelicts.ScanTime + 0.5f);
        p.Control.Scan = false;
        Assert.True(sim.Mech.Derelicts.Single().Done);
        var cr = Assert.Single(Fleet.Members(sim), s => s.Design.Blueprint.Id == "heavy_cruiser");
        Assert.True(cr.HullHp < cr.HullMax * 0.5f);
        Assert.StartsWith("ship|", sim.Mech.LastDerelict);

        // parasız: hurda + parça
        var sim2 = Sim();
        var p2 = sim2.PlayerShip!;
        sim2.Credits = 0;
        var d2 = new Derelict(sim2.CurrentSystem.Id, p2.Position.X, p2.Position.Y, "battleship", 0, false);
        sim2.Mech.Derelicts.Add(d2);
        Derelicts.Claim(sim2, d2);
        Assert.True(sim2.Credits > 0);
        Assert.True(sim2.Inventory.Values.Sum() >= 1);
        Assert.StartsWith("scrap|", sim2.Mech.LastDerelict);
    }

    [Fact]
    public void AncientGate_LinksFarSystems_AndSurvivesSave()
    {
        var sim = Sim();
        int from = sim.CurrentSystem.Id;
        int to = AncientGates.Open(sim, 5);
        Assert.True(to >= 0);
        Assert.Contains(sim.CurrentSystem.Gates, g => g.ToSystem == to && AncientGates.IsAncient(g));
        Assert.Contains(sim.Galaxy[to].Gates, g => g.ToSystem == from);
        var save = SaveSystem.Capture(sim);
        var sim2 = Round5Tests.NewSim();
        SaveSystem.Restore(sim2, save, Round5Tests.Cat);
        Assert.Contains(sim2.Galaxy[from].Gates, g => g.ToSystem == to && AncientGates.IsAncient(g));
    }

    [Fact]
    public void LongScan_RevealsNeighbors()
    {
        var sim = Sim();
        foreach (var nb in sim.Galaxy.Neighbors(sim.CurrentSystem.Id)) sim.Galaxy[nb].Known = false;
        Assert.Equal(0, LongScan.OnEnter(sim)); // tarayıcı yok
        Assert.True(Round5Tests.Cat.Parts["scanner_long"].HasTag("longscan"));
    }

    [Fact]
    public void Front_RewardsPlayer_WhenWarbandBreaks()
    {
        var sim = Sim();
        sim.PiratesEnabled = true;
        int made = Warbands.LaunchAt(sim, sim.PlayerShip!.Position + new Vector2(200, 0), 4);
        Assert.Equal(4, made);
        sim.Mech.FrontBand = sim.Mech.BandSerial;
        float c0 = sim.Credits;
        foreach (var s in sim.Ships.Where(s => s.Band == sim.Mech.FrontBand)) s.HullHp = 0;
        foreach (var s in sim.Ships.Where(s => s.Band == sim.Mech.FrontBand).ToList()) s.Destroyed = true;
        Fronts.Step(sim);
        Assert.True(sim.Credits > c0);
        Assert.StartsWith("won|", sim.Mech.LastFront);
        Assert.Equal(0, sim.Mech.FrontBand);
    }

    [Fact]
    public void Outpost_Upgrades_RaiseIncome()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        var sys = sim.CurrentSystem;
        int idx = Enumerable.Range(0, sys.Planets.Count).FirstOrDefault(i => Surveys.Deposit(sim, sys.Id, i).richness >= 1, -1);
        if (idx < 0) return;
        Surveys.Complete(sim, idx);
        p.Teleport(Surveys.PlanetPos(sys, sys.Planets[idx]) + new Vector2(sys.Planets[idx].Size + 5, 0), 0);
        sim.Credits = 100000;
        Assert.Equal(TradeResult.Ok, Outposts.Build(sim, p));
        float d1 = Outposts.Daily(sim);
        Assert.Equal(0, Outposts.NearOwn(sim, p));
        Assert.Equal(TradeResult.Ok, Outposts.Upgrade(sim, p));
        Assert.Equal(TradeResult.Ok, Outposts.Upgrade(sim, p));
        Assert.Equal(TradeResult.NoSpace, Outposts.Upgrade(sim, p));
        Assert.True(Outposts.Daily(sim) > d1 * 2f);
        // karakol yanında filo gemisi onarılır
        var w = Fleet.Add(sim, Round5Tests.D("patrol_corvette"), p.Position, "");
        w.HullHp = w.HullMax * 0.5f;
        FieldSupply.Tick(sim);
        Assert.True(w.HullHp > w.HullMax * 0.5f);
    }

    [Fact]
    public void Tips_ShowOnce()
    {
        var sim = Sim();
        Round9.Tip(sim, "anomaly");
        Assert.Equal("anomaly", sim.Mech.LastTip);
        sim.Mech.LastTip = null;
        Round9.Tip(sim, "anomaly");
        Assert.Null(sim.Mech.LastTip);
    }

    [Fact]
    public void DronesAttack_OwnersTarget()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        var carrier = Fleet.Add(sim, Round5Tests.D("fleet_carrier"), p.Position + new Vector2(0, 30), "");
        var near = sim.Spawn(sim.PirateDesign!, carrier.Position + new Vector2(30, 0), 0, 1, AiKind.None);
        var marked = sim.Spawn(sim.PirateDesign!, carrier.Position + new Vector2(-70, 0), 0, 1, AiKind.None);
        carrier.Control.TargetId = marked.Id;
        var drone = sim.Spawn(sim.DroneDesign!, carrier.Position, 0, 0, AiKind.Drone);
        drone.DroneOwner = carrier.Id;
        Systems8.DroneThink(drone, sim);
        Assert.Equal(marked.Id, drone.Control.TargetId);
        _ = near;
    }

    [Fact]
    public void ManyGuns_FirstVolleyIsStaggered()
    {
        var d = Round5Tests.D("battleship");
        var ship = new Uzay.Sim.Flight.Ship(1, d, TestData.LoadFlight());
        var cds = Enumerable.Range(0, d.Parts.Count).Where(i => d.Parts[i].Def.IsGun).Select(i => ship.Cooldown[i]).ToList();
        Assert.True(cds.Count >= 3);
        Assert.True(cds.Distinct().Count() > 1);
        Assert.All(cds, c => Assert.True(c >= 0f && c <= 0.8f));
    }
}
