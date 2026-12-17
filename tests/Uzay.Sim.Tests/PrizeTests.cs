using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

public class PrizeTests
{
    private static readonly GameCatalog Cat = TestData.LoadCatalog();
    private static readonly EconomyDef Eco = TestData.LoadEconomy();
    private static ShipDesign D(string id) => ShipBuilder.Build(TestData.LoadBlueprint(id), Cat).Design!;

    private static (Simulation sim, Ship p, Ship pirate) World()
    {
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim.SetupGalaxy(GalaxyGenerator.Generate(TestData.LoadGalaxy(), Eco, 42), Eco);
        sim.PiratesEnabled = false; sim.TrafficEnabled = false; sim.EventsEnabled = false;
        sim.BasicDesign = D(Eco.BasicShip);
        sim.PirateDesign = D(Eco.PirateShip);
        var p = sim.Spawn(sim.BasicDesign, new Vector2(500, 500));
        sim.PlayerShipId = p.Id;
        var pirate = sim.Spawn(sim.PirateDesign, new Vector2(500 + p.Design.Radius + sim.PirateDesign.Radius + 2, 500), 0, 1, AiKind.Pirate);
        sim.Credits = 0;
        return (sim, p, pirate);
    }

    private static void Cripple(Simulation sim, Ship s)
    {
        s.Shield = 0;
        s.SurrenderRolled = true; // teslim olma ayrı testte (Round6Tests)
        while (!s.Disabled && !s.Destroyed)
            CombatModel.ApplyHit(sim, s, s.Position, -1, 3f, DamageType.Kinetic);
    }

    [Fact]
    public void PirateBelowThreshold_IsDisabled_StopsFiring_AndIsIgnoredByAutoTarget()
    {
        var (sim, p, pirate) = World();
        Cripple(sim, pirate);
        Assert.True(pirate.Disabled);
        Assert.False(pirate.Destroyed);
        Assert.True(pirate.HullHp <= pirate.HullMax * Prize.DisableAt || pirate.Cells!.CoreLost || Uzay.Sim.Combat.HullDamage.Helpless(pirate)); // eşik ya da çekirdek kaybı (v0.52)
        Assert.Null(CombatModel.FindNearestHostile(p, sim, 500));
        for (int i = 0; i < 120; i++) sim.Update(1.0 / 60);
        Assert.DoesNotContain(sim.Projectiles, x => x.Faction == 1);
    }

    [Fact]
    public void PirateWithNoGunsAndNoEngines_IsDisabled_EvenAboveHullThreshold()
    {
        // v0.72: silahsız ve motorsuz kalan korsan sürüklenip gitmez, etkisiz kalır (savaş biter, ele geçirilebilir)
        var (sim, p, pirate) = World();
        pirate.SurrenderRolled = true;
        for (int i = 0; i < pirate.Design.Parts.Count; i++)
        {
            var d = pirate.Design.Parts[i].Def;
            if (d.IsGun || d.Category == PartCategory.Engine) pirate.PartHp[i] = 0;
        }
        Assert.True(Uzay.Sim.Combat.HullDamage.Helpless(pirate));
        Assert.False(Uzay.Sim.Combat.HullDamage.Helpless(p));
        Assert.False(pirate.Disabled);
        CombatModel.ApplyHit(sim, pirate, pirate.Position, -1, 1f, DamageType.Kinetic);
        Assert.True(pirate.HullHp > pirate.HullMax * Prize.DisableAt);
        Assert.True(pirate.Disabled);
        Assert.False(pirate.Destroyed);
        Assert.Equal(pirate, Prize.Nearby(sim, p));
    }

    [Fact]
    public void Capture_JoinsFleet_AndCountsAsKill()
    {
        var (sim, p, pirate) = World();
        Cripple(sim, pirate);
        Assert.Equal(pirate, Prize.Nearby(sim, p));
        Assert.Equal(TradeResult.Ok, Prize.TakeIntoFleet(sim, p, pirate, "kehribar"));
        Assert.Equal(1, Fleet.Count(sim));
        var w = Fleet.Members(sim).First();
        Assert.Equal(0, w.Faction);
        Assert.True(w.HullHp < w.HullMax); // hasarlı gelir; filo onarıma götürür
        Assert.Equal(1, sim.PiratesKilled);
        Assert.Equal(Eco.PirateBounty, sim.Credits, 1);
        // kayıttan geri gelir (korsan şablonu tersanede satılmasa da)
        var save = SaveSystem.Capture(sim, "t");
        var (sim2, _, pir2) = World();
        sim2.Remove(pir2);
        SaveSystem.Restore(sim2, save, Cat);
        Assert.Equal(1, Fleet.Count(sim2));
    }

    [Fact]
    public void Scrap_PaysValue_AndUntakenPrizeScuttles()
    {
        var (sim, p, pirate) = World();
        Cripple(sim, pirate);
        float value = Prize.ScrapValue(pirate);
        Assert.Equal(TradeResult.Ok, Prize.Scrap(sim, p, pirate));
        Assert.Equal(value + Eco.PirateBounty, sim.Credits, 1);
        Assert.DoesNotContain(pirate, sim.Ships);

        var (sim2, p2, pirate2) = World();
        Cripple(sim2, pirate2);
        Prize.Step(sim2, Prize.ScuttleTime + 1);
        Assert.DoesNotContain(pirate2, sim2.Ships);
        Assert.Equal(0, sim2.PiratesKilled);
    }
}
