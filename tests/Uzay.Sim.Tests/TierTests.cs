using System.Numerics;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

/// <summary>Kademeler (kullanıcı 13.12 11:42Z): T1 açık, T2+ her parça/gövde bir teknolojiye bağlı, çağlar sırayla açılır.</summary>
public class TierTests
{
    [Fact]
    public void EveryHigherTierPartAndHull_HasAnUnlockingTech_OfSameEra()
    {
        foreach (var p in Round5Tests.Cat.Parts.Values)
        {
            Assert.InRange(p.Tier, 1, 5);
            if (Uzay.Sim.Data.Variants.IsVariant(p.Id)) continue; // varyant kilidi: temel + varyant teknolojisi (PartVariantTests)
            if (p.Tier == 1 || p.Unique) { Assert.Null(Research.UnlockerOf(p.Id)); continue; }
            var t = Research.UnlockerOf(p.Id);
            Assert.True(t is not null, p.Id + " kilidi açan teknoloji yok");
            Assert.Equal(p.Tier, t!.Era);
        }
        foreach (var h in Round5Tests.Cat.Hulls.Values)
        {
            if (h.Tier == 1) continue;
            Assert.Equal(h.Tier, Research.UnlockerOf(h.Id)!.Era);
        }
        // her çağda en az EraNeeds teknoloji
        for (int e = 1; e <= Research.MaxEra; e++) Assert.True(Research.Techs.Count(t => t.Era == e) >= Research.Needs(e));
    }

    [Fact]
    public void Eras_OpenInOrder_AndLockShipyardDesigns()
    {
        var sim = Round5Tests.NewSim();
        foreach (var id in TestData.LoadEconomy().FleetShips) sim.ShipyardDesigns.Add(Round5Tests.D(id));
        var bs = sim.ShipyardDesigns.First(d => d.Blueprint.Id == "battleship");
        Assert.True(Research.DesignLocked(sim, bs));
        Assert.False(Research.DesignLocked(sim, sim.ShipyardDesigns.First(d => d.Blueprint.Id == "mining_barge")));
        sim.Mech.ResearchExtra = 50000;
        sim.Day = 999; // takvim kilidi (uzun eğri) geçilsin
        for (int era = 1; era <= 5; era++)
        {
            Assert.Equal(era, Research.Era(sim));
            foreach (var t in Research.Techs.Where(t => t.Era == era && Research.Missing(sim, t) == "")) Assert.Equal(TradeResult.Ok, Research.Learn(sim, t.Id));
        }
        Assert.False(Research.DesignLocked(sim, bs));
        Assert.True(Research.HullLocked(Round5Tests.NewSim(), "hull_battleship"));
    }

    [Fact]
    public void Invest_And_Lab_GivePoints()
    {
        var sim = Round5Tests.NewSim();
        var p = sim.PlayerShip!;
        sim.Credits = 1000;
        Assert.Equal(TradeResult.NotDocked, Research.Invest(sim, p));
        var st = sim.Stations.First();
        p.Position = st.Position; p.Velocity = Vector2.Zero;
        float r0 = Research.Points(sim);
        Assert.Equal(TradeResult.Ok, Research.Invest(sim, p));
        Assert.Equal(r0 + Research.InvestPoints, Research.Points(sim), 3);
        Assert.Equal(1000 - Research.InvestPrice(sim), sim.Credits);
        Assert.True(Round5Tests.Cat.Parts["research_lab"].HasTag("lab"));
    }

    [Fact]
    public void TierWeapons_AreStrongerThanBase()
    {
        var c = Round5Tests.Cat.Parts;
        float Dps(string id) => c[id].Damage * c[id].FireRate * c[id].Pellets;
        Assert.True(Dps("cannon_t2") > Dps("cannon"));
        Assert.True(Dps("cannon_t3") > Dps("cannon_t2") * 0.9f && c["cannon_t3"].Range > c["cannon_t2"].Range);
        Assert.True(Dps("laser_t3") > Dps("laser_t2") && Dps("laser_t2") > Dps("laser"));
        Assert.True(Dps("turret_nova") > Dps("turret_plasma") && Dps("turret_plasma") > Dps("turret_heavy"));
        Assert.Equal("cannon_t2", c["cannon_t2"].Art); // v0.44: her parçanın kendi çizimi var
    }
}
