using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Flight;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;

namespace Uzay.Sim.Tests;

/// <summary>İtibar, onarım ve teslimat sözleşmeleri.</summary>
public class ServicesTests
{
    private static readonly GameCatalog Cat = TestData.LoadCatalog();
    private static readonly GalaxyDef Def = TestData.LoadGalaxy();
    private static readonly EconomyDef Eco = TestData.LoadEconomy();

    private static (Simulation sim, Ship p, Station st) World(int seed = 42)
    {
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim.SetupGalaxy(GalaxyGenerator.Generate(Def, Eco, seed), Eco);
        sim.BasicDesign = ShipBuilder.Build(TestData.LoadBlueprint(Eco.BasicShip), Cat).Design;
        sim.PiratesEnabled = false;
        var st = sim.Stations[0];
        var p = sim.Spawn(sim.BasicDesign!, st.Position);
        sim.PlayerShipId = p.Id;
        sim.Credits = 5000;
        return (sim, p, st);
    }

    [Fact]
    public void Reputation_LowersBuyPrice_RaisesSellPrice_InOwnersSystem()
    {
        var (sim, _, st) = World();
        var owner = Reputation.RepublicOf(sim, sim.CurrentSystem);
        Assert.NotNull(owner); // başlangıç sistemi bir cumhuriyetin
        var good = st.Market[0].Good;
        float buy0 = Economy.BuyPrice(sim, st, good), sell0 = Economy.SellPrice(sim, st, good);
        Reputation.Add(sim, owner!, 100);
        Assert.Equal(buy0 * 0.9f, Economy.BuyPrice(sim, st, good), 2);
        Assert.Equal(sell0 * 1.1f, Economy.SellPrice(sim, st, good), 2);
        Reputation.Add(sim, owner!, 500);
        Assert.Equal(100, Reputation.Get(sim, owner!));
        Assert.Equal("REP_ALLY", Reputation.TierKey(100));
        Assert.Equal("REP_NEUTRAL", Reputation.TierKey(0));
    }

    [Fact]
    public void Trading_And_PirateKills_RaiseReputation()
    {
        var (sim, p, st) = World();
        var owner = Reputation.RepublicOf(sim, sim.CurrentSystem)!;
        var good = st.Market.First(m => m.Stock > 5).Good;
        Assert.Equal(TradeResult.Ok, Economy.Buy(sim, p, st, good, 5));
        float afterTrade = Reputation.Get(sim, owner);
        Assert.True(afterTrade > 0);
        Reputation.OnPirateKilled(sim);
        Assert.Equal(afterTrade + 2, Reputation.Get(sim, owner), 3);
    }

    [Fact]
    public void Repair_RestoresPartsAndHull_ForCredits()
    {
        var (sim, p, st) = World();
        Assert.Equal(0, Repair.Cost(p));
        p.DestroyPart(0);
        p.HullHp -= 20;
        float cost = Repair.Cost(p);
        Assert.True(cost > 0);
        float credits = sim.Credits;
        Assert.Equal(TradeResult.Ok, Repair.Apply(sim, p, st));
        Assert.Equal(credits - cost, sim.Credits, 1);
        Assert.True(p.IsPartAlive(0));
        Assert.Equal(p.HullMax, p.HullHp);
        Assert.Equal(0, Repair.Cost(p));
    }

    [Fact]
    public void Contract_Accept_Deliver_PaysDepositAndReward_AndSaves()
    {
        var (sim, p, st) = World();
        var offers = Contracts.Offers(sim, st);
        Assert.Contains(offers, o => !o.IsBounty);
        var c = offers.First(o => !o.IsBounty);
        float credits = sim.Credits;
        Assert.Equal(ContractResult.Ok, Contracts.Accept(sim, p, st, c));
        Assert.Equal(credits - c.Deposit, sim.Credits, 1);
        Assert.Equal(c.Amount, p.CargoOf(c.Good), 2);
        Assert.Single(sim.Contracts);

        // kayıt/yükleme sözleşmeyi korur
        var save = SaveSystem.Capture(sim, "t");
        var (sim2, _, _) = World();
        SaveSystem.Restore(sim2, save, Cat);
        Assert.Single(sim2.Contracts);
        Assert.Equal(c.Id, sim2.Contracts[0].Id);

        // hedefe ışınlan ve teslim et
        sim.DebugEnterSystem(c.ToSystem, sim.Galaxy[c.ToSystem].Stations.First(s => s.Id == c.ToStation).Position);
        var dest = sim.FindStation(c.ToStation)!;
        float stock = dest.Entry(c.Good)!.Stock;
        var active = sim.Contracts[0]; // kabulde hızlı teslim günü damgalanır (görev 66)
        Assert.True(Contracts.CanDeliver(sim, p, active));
        float before = sim.Credits;
        float rush = Calendar.RushBonus(sim, active);
        Assert.True(rush > 0);
        Assert.Equal(ContractResult.Ok, Contracts.Deliver(sim, p, active));
        Assert.Equal(before + c.Deposit + c.Reward + rush, sim.Credits, 1);
        Assert.Equal(stock + c.Amount, dest.Entry(c.Good)!.Stock, 2);
        Assert.Empty(sim.Contracts);
        Assert.Equal(1, sim.ContractsCompleted);
    }

    [Fact]
    public void Contract_Limits()
    {
        var (sim, p, st) = World();
        var c = Contracts.Offers(sim, st).First(o => !o.IsBounty);
        sim.Credits = 0;
        Assert.Equal(ContractResult.NotEnoughCredits, Contracts.Accept(sim, p, st, c));
        sim.Credits = 5000;
        p.AddCargo("iron_ore", p.CargoFree);
        Assert.Equal(ContractResult.NotEnoughSpace, Contracts.Accept(sim, p, st, c));
    }

    [Fact]
    public void Bounty_CountsKillsInTargetSystem_PaysAtAnyStation()
    {
        Simulation? sim = null; Ship? p = null; Station? st = null; Contract? c = null;
        for (int seed = 1; seed < 60 && c is null; seed++)
        {
            (sim, p, st) = World(seed);
            c = Contracts.Offers(sim, st).FirstOrDefault(o => o.IsBounty);
        }
        Assert.NotNull(c);
        Assert.True(c!.Kills >= 2 && c.Reward > 0 && c.Deposit == 0);
        Assert.True(sim!.Galaxy[c.ToSystem].Danger >= 1);
        float credits = sim.Credits;
        Assert.Equal(ContractResult.Ok, Contracts.Accept(sim, p!, st!, c));
        Assert.Equal(credits, sim.Credits);

        // başka sistemde düşen korsan sayılmaz (hedef başlangıç sistemi değilse)
        if (c.ToSystem != sim.CurrentSystem.Id)
        {
            Contracts.OnPirateKilled(sim);
            Assert.Equal(0, sim.Contracts[0].Progress);
        }
        var target = sim.Galaxy[c.ToSystem];
        sim.DebugEnterSystem(target.Id, target.Stations.Count > 0 ? target.Stations[0].Position : new System.Numerics.Vector2(0, 0));
        for (int i = 0; i < c.Kills + 2; i++) Contracts.OnPirateKilled(sim);
        var done = sim.Contracts[0];
        Assert.True(done.BountyDone);
        Assert.Equal(done.Kills, done.Progress);

        // kayıt ilerlemeyi korur
        var save = SaveSystem.Capture(sim, "t");
        Assert.Contains(save.Contracts, x => x.Id == c.Id && x.Progress == c.Kills);

        // başlangıç istasyonuna dön, öde
        var home = sim.Galaxy[c.FromSystem];
        sim.DebugEnterSystem(home.Id, home.Stations.First(s => s.Id == c.FromStation).Position);
        Assert.True(Contracts.CanDeliver(sim, p!, done));
        Assert.Equal(ContractResult.Ok, Contracts.Deliver(sim, p!, done));
        Assert.Equal(credits + c.Reward, sim.Credits, 1);
        Assert.True(Reputation.Get(sim, home.Owner) >= 2 + c.Kills);
    }

    [Fact]
    public void Codex_UnlocksByDiscovery_AndSaves()
    {
        var (sim, p, st) = World();
        Assert.Contains("star:" + sim.CurrentSystem.StarType, sim.CodexUnlocked);
        Assert.Contains("station:" + Codex.StationKind(st), sim.CodexUnlocked);
        Assert.DoesNotContain("good:crystal", sim.CodexUnlocked);
        p.AddCargo("crystal", 1);
        sim.Update(1.2);
        for (int i = 0; i < 80; i++) sim.Update(1.0 / 60);
        Assert.Contains("good:crystal", sim.CodexUnlocked);
        Assert.Contains("part:" + p.Design.Parts[0].Def.Id, sim.CodexUnlocked);
        var save = SaveSystem.Capture(sim, "t");
        var (sim2, _, _) = World();
        SaveSystem.Restore(sim2, save, Cat);
        Assert.Contains("good:crystal", sim2.CodexUnlocked);
    }
}
