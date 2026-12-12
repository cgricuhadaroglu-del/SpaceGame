using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

public class LawTests
{
    private static readonly GameCatalog Cat = TestData.LoadCatalog();
    private static readonly EconomyDef Eco = TestData.LoadEconomy();

    private static (Simulation sim, Ship p, Station st, string rep) World()
    {
        var sim = new Simulation(TestData.LoadFlight(), TestData.LoadCombat());
        sim.SetupGalaxy(GalaxyGenerator.Generate(TestData.LoadGalaxy(), Eco, 42), Eco);
        sim.PiratesEnabled = false; sim.TrafficEnabled = false;
        var rep = Reputation.RepublicOf(sim, sim.CurrentSystem);
        Assert.NotNull(rep); // başlangıç sistemi bir cumhuriyete ait
        var st = sim.Stations[0];
        var p = sim.Spawn(ShipBuilder.Build(TestData.LoadBlueprint(Eco.BasicShip), Cat).Design!, st.Position);
        sim.PlayerShipId = p.Id;
        sim.Credits = 5000;
        return (sim, p, st, rep!);
    }

    [Fact]
    public void Contraband_IsSoldOnFrontier_AndBoughtAtTradeHubs()
    {
        Assert.Contains(Eco.Goods, g => g.Id == "contraband" && g.Contraband);
        var def = TestData.LoadGalaxy();
        Assert.Contains(def.Archetypes.First(a => a.Id == "frontier").Market, m => m.Good == "contraband" && m.Rate > 0);
        Assert.Contains(def.Archetypes.First(a => a.Id == "trade").Market, m => m.Good == "contraband" && m.Rate < 0);
        Assert.DoesNotContain(FactionKind.Republic, def.Archetypes.First(a => a.Id == "frontier").Owners);
    }

    [Fact]
    public void Scan_Seizes_Fines_Wanted_ThenStationsRefuse_UntilFinePaid()
    {
        var (sim, p, st, rep) = World();
        p.AddCargo("contraband", 5);
        float c0 = sim.Credits, r0 = Reputation.Get(sim, rep);
        // tarama olasılıklı: yeterince uzun uç
        for (int i = 0; i < 60 && Law.WantedOf(sim, rep) <= 0; i++) Law.Step(sim, Law.ScanInterval);
        Assert.Equal(0, p.CargoOf("contraband"));
        Assert.True(sim.Credits < c0);
        Assert.True(Reputation.Get(sim, rep) < r0);
        Law.AddWanted(sim, rep, 20); // ikinci yakalanma gibi
        Assert.True(Law.Refused(sim));
        Assert.Equal(TradeResult.Wanted, Economy.Sell(sim, p, st, "iron_ore", 1));
        Assert.Equal(TradeResult.Wanted, Repair.Apply(sim, p, st));
        sim.Credits = 100000;
        Assert.Equal(TradeResult.Ok, Law.PayFine(sim, p, rep));
        Assert.Equal(0, Law.WantedOf(sim, rep));
        Assert.False(Law.Refused(sim));
    }

    [Fact]
    public void Wanted_Decays_AndSaves()
    {
        var (sim, p, _, rep) = World();
        Law.AddWanted(sim, rep, 30);
        Law.Step(sim, 60);
        Assert.Equal(30 - Law.DecayPerMinute, Law.WantedOf(sim, rep), 2);
        var save = SaveSystem.Capture(sim, "t");
        var (sim2, _, _, _) = World();
        SaveSystem.Restore(sim2, save, Cat);
        Assert.Equal(Law.WantedOf(sim, rep), Law.WantedOf(sim2, rep), 2);
    }

    [Fact]
    public void HelpingOneRepublic_CostsStandingWithRival()
    {
        var (sim, _, _, _) = World();
        Assert.True(Law.Relation(sim, "republic_a", "republic_b") < 0);
        Reputation.Help(sim, "republic_a", 10);
        Assert.Equal(10, Reputation.Get(sim, "republic_a"), 2);
        Assert.True(Reputation.Get(sim, "republic_b") < 0);
        Reputation.OnPirateKilled(sim); // korsan avı yayılmaz
        Assert.True(Reputation.Get(sim, "republic_b") > -3);
    }
}
