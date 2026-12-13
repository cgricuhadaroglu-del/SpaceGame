using System.Numerics;
using System.Text.Json;
using Uzay.Sim.AI;
using Uzay.Sim.Data;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

/// <summary>25-26. tur: oyuncu üs ağı, koloniler, kendi cumhuriyetin, ittifaklar, saldırı uyarısı.</summary>
public class Round25Tests
{
    private static Simulation Sim(int era = 2)
    {
        var sim = Round5Tests.NewSim();
        sim.PiratesEnabled = false;
        sim.Mech.FrontBand = 0;
        foreach (var t in Research.Techs.Where(t => t.Era < era)) sim.Mech.Techs.Add(t.Id);
        sim.CurrentSystem.Scanned = true;
        sim.PlayerShip!.Position = new Vector2(5000, 5000);
        return sim;
    }

    private static void Load(Simulation sim, int alloy = Round25.BaseAlloy, int mach = Round25.BaseMachinery)
    {
        sim.PlayerShip!.AddCargo("alloy", alloy);
        sim.PlayerShip!.AddCargo("machinery", mach);
    }

    [Fact]
    public void Base_NeedsEraTwo_Materials_AndFreeSlot()
    {
        var sim = Sim(era: 1);
        sim.Credits = 100000;
        Load(sim);
        Assert.Equal(TradeResult.NeedsResearch, Round25.CanBuildBase(sim, sim.PlayerShip!));
        foreach (var t in Research.Techs.Where(t => t.Era == 1)) sim.Mech.Techs.Add(t.Id);
        Assert.Equal(TradeResult.Ok, Round25.BuildBase(sim, sim.PlayerShip!, "trade"));
        Assert.Equal(0, sim.PlayerShip!.CargoOf("alloy"));
        Assert.Equal(TradeResult.NotEnoughCargo, Round25.CanBuildBase(sim, sim.PlayerShip!));
        Load(sim);
        Assert.Equal(TradeResult.Ok, Round25.BuildBase(sim, sim.PlayerShip!, "mining"));
        Load(sim);
        Assert.Equal(TradeResult.NoSpace, Round25.CanBuildBase(sim, sim.PlayerShip!));
    }

    [Fact]
    public void Base_TakesBuildDays_ThenPaysDailyIncome()
    {
        var sim = Sim();
        sim.Credits = 100000;
        Load(sim);
        Round25.BuildBase(sim, sim.PlayerShip!, "trade");
        var b = sim.Mech.Bases[0];
        Assert.Equal(TradeResult.Ok, Round25.AddModule(sim, b.Id, "market"));
        Assert.False(Round25.Ready(sim, sim.Mech.Bases[0]));
        Assert.Equal(0, Round25.Daily(sim, sim.Mech.Bases[0]).Gross);
        sim.Day += Round25.BuildDays;
        var d = Round25.Daily(sim, sim.Mech.Bases[0]);
        Assert.Equal(220 * 1.25f, d.Gross, 1);       // ticaret rolü pazar ×1.25
        Assert.Equal(40, d.Upkeep);
        float before = sim.Credits;
        sim.Galaxy[b.System].Danger = 0;
        Round25.OnNewDay(sim);
        Assert.True(sim.Credits > before);
    }

    [Fact]
    public void Base_TaxedInRepublic_NotUnderOwnRepublic()
    {
        var sim = Sim();
        sim.Credits = 100000;
        Load(sim);
        Round25.BuildBase(sim, sim.PlayerShip!, "trade");
        Round25.AddModule(sim, sim.Mech.Bases[0].Id, "market");
        sim.Day += Round25.BuildDays;
        bool republic = Reputation.RepublicOf(sim, sim.CurrentSystem) is not null;
        Assert.Equal(republic, Round25.Daily(sim, sim.Mech.Bases[0]).Tax > 0);
        sim.Mech.OwnRepublic = "X";
        Assert.Equal(0, Round25.Daily(sim, sim.Mech.Bases[0]).Tax);
    }

    [Fact]
    public void LinkedBases_GiveBonus_Capped()
    {
        var sim = Sim();
        int s = sim.CurrentSystem.Id;
        for (int i = 0; i < 6; i++) sim.Mech.Bases.Add(new BaseState(i + 1, s, 0, 0, "trade", new() { "market" }, 0));
        Assert.Equal(1f + Round25.MaxLinkBonus, Round25.LinkFactor(sim, sim.Mech.Bases[0]), 3);
        sim.Mech.Bases.RemoveRange(2, 4);
        Assert.Equal(1f + Round25.LinkBonus, Round25.LinkFactor(sim, sim.Mech.Bases[0]), 3);
    }

    [Fact]
    public void Governor_RaisesIncome_AndBringsDecisions()
    {
        var sim = Sim();
        sim.Credits = 100000;
        sim.Mech.Bases.Add(new BaseState(1, sim.CurrentSystem.Id, 0, 0, "trade", new() { "market" }, 0));
        float g0 = Round25.Daily(sim, sim.Mech.Bases[0]).Gross;
        Assert.Equal(TradeResult.Ok, Round25.HireGovernor(sim, 1));
        Assert.Equal(g0 * (1 + Round25.GovernorBonus), Round25.Daily(sim, sim.Mech.Bases[0]).Gross, 1);
        sim.Day = Round25.ChoiceEveryDays;
        sim.Galaxy[sim.CurrentSystem.Id].Danger = 0;
        Round25.OnNewDay(sim);
        Assert.NotNull(sim.Mech.Choice);
        Assert.Equal(TradeResult.Ok, Round25.Choose(sim, 1));
        Assert.Null(sim.Mech.Choice);
    }

    [Fact]
    public void MilitaryRole_CheaperDefense_AndStrongerDefense()
    {
        var mil = new BaseState(1, 0, 0, 0, "military", new() { "turret" }, 0);
        var trade = mil with { Role = "trade" };
        Assert.True(Round25.ModuleCost(mil, Round25.Module("turret")) < Round25.ModuleCost(trade, Round25.Module("turret")));
        var sim = Sim();
        Assert.True(Round25.Defense(sim, mil) > Round25.Defense(sim, trade));
    }

    [Fact]
    public void Raid_AutoResolves_DamagesWeakBase()
    {
        var sim = Sim();
        sim.Mech.Bases.Add(new BaseState(1, sim.CurrentSystem.Id, 0, 0, "trade", new() { "market" }, 0));
        sim.Mech.SiteAlert = new SiteAlert("base", 0, sim.CurrentSystem.Id, 20, 1f);
        Round25.Step(sim, 2f);
        Assert.Null(sim.Mech.SiteAlert);
        Assert.True(sim.Mech.Bases[0].DamagedUntil >= sim.Day);
        Assert.Equal(0, Round25.Daily(sim, sim.Mech.Bases[0]).Gross);
        Assert.StartsWith("lost|", sim.Mech.LastSite);
    }

    [Fact]
    public void Raid_StrongBase_Holds()
    {
        var sim = Sim();
        sim.Mech.Bases.Add(new BaseState(1, sim.CurrentSystem.Id, 0, 0, "military", new() { "turret", "turret", "hangar" }, 0));
        sim.Mech.SiteAlert = new SiteAlert("base", 0, sim.CurrentSystem.Id, 5, 1f);
        Round25.Step(sim, 2f);
        Assert.Equal(-1, sim.Mech.Bases[0].DamagedUntil);
        Assert.StartsWith("held|", sim.Mech.LastSite);
    }

    [Fact]
    public void Raid_PlayerArrives_SpawnsDefenseFight()
    {
        var sim = Sim();
        sim.Mech.SiteAlert = new SiteAlert("base", 0, sim.CurrentSystem.Id, 3, 100f);
        Round25.OnEnter(sim);
        Assert.Null(sim.Mech.SiteAlert);
        Assert.NotNull(sim.Mech.SiteFight);
        Assert.NotEmpty(sim.Mech.SiteFight!);
        foreach (var id in sim.Mech.SiteFight!) sim.FindShip(id)!.Destroyed = true;
        float before = sim.Credits;
        Round25.Step(sim, 0.1f);
        Assert.True(sim.Credits > before);
        Assert.StartsWith("saved|", sim.Mech.LastSite);
    }

    private static int PlaceNearHabitable(Simulation sim)
    {
        var sys = sim.CurrentSystem;
        for (int i = 0; i < sys.Planets.Count; i++)
            if (Round25.PopCap.ContainsKey(sys.Planets[i].Type))
            {
                sim.Mech.Surveyed.Add($"{sys.Id}/{i}");
                sim.PlayerShip!.Position = Surveys.PlanetPos(sys, sys.Planets[i]);
                return i;
            }
        return -1;
    }

    [Fact]
    public void Colony_NeedsTech_Survey_Supplies()
    {
        for (int seed = 0; seed < 1; seed++)
        {
            var sim = Sim();
            sim.Credits = 100000;
            int i = PlaceNearHabitable(sim);
            if (i < 0) return;   // bu sistemde yaşanabilir gezegen yoksa test anlamsız
            Assert.Equal(TradeResult.NeedsResearch, Round25.CanColonize(sim, sim.PlayerShip!));
            sim.Mech.Techs.Add("t_colonization");
            Assert.Equal(TradeResult.NotEnoughCargo, Round25.CanColonize(sim, sim.PlayerShip!));
            sim.PlayerShip!.AddCargo("food", Round25.ColonyFood);
            sim.PlayerShip!.AddCargo("water", Round25.ColonyWater);
            Assert.Equal(TradeResult.Ok, Round25.Colonize(sim, sim.PlayerShip!));
            Assert.Single(sim.Mech.Colonies);
            Assert.Equal(TradeResult.NotDocked, Round25.CanColonize(sim, sim.PlayerShip!)); // aynı gezegene ikinci koloni yok
        }
    }

    [Fact]
    public void Colony_Grows_ToCap_AndPays()
    {
        var sim = Sim();
        sim.Galaxy[sim.CurrentSystem.Id].Danger = 0;
        sim.Mech.Colonies.Add(new ColonyState(sim.CurrentSystem.Id, 0, "desert", 1f));
        for (int d = 1; d < 40; d++) { sim.Day = d; Round25.OnNewDay(sim); sim.Mech.Colonies[0] = sim.Mech.Colonies[0] with { Problem = "" }; }
        Assert.Equal(Round25.PopCap["desert"], sim.Mech.Colonies[0].Pop, 2);
        Assert.True(Round25.ColonyDaily(sim, sim.Mech.Colonies[0]).Credits > 100);
    }

    [Fact]
    public void Colony_Disease_Shrinks_FixCostsMoney()
    {
        var sim = Sim();
        sim.Credits = 10000;
        sim.Mech.Colonies.Add(new ColonyState(sim.CurrentSystem.Id, 0, "ocean", 5f, "disease", 0));
        sim.Day = 1;
        Round25.OnNewDay(sim);
        Assert.True(sim.Mech.Colonies[0].Pop < 5f);
        float before = sim.Credits;
        Assert.Equal(TradeResult.Ok, Round25.FixProblem(sim, 0));
        Assert.Equal("", sim.Mech.Colonies[0].Problem);
        Assert.Equal(before - 2000, sim.Credits, 1);
        Assert.Equal(TradeResult.NoMarket, Round25.FixProblem(sim, 0));
    }

    [Fact]
    public void Shortage_HalvesColonyIncome()
    {
        var sim = Sim();
        var c = new ColonyState(0, 0, "rock", 4f);
        Assert.Equal(Round25.ColonyDaily(sim, c).Credits / 2, Round25.ColonyDaily(sim, c with { Problem = "shortage" }).Credits, 1);
    }

    private static Simulation Founder()
    {
        var sim = Sim();
        sim.Credits = Round25.FoundCredits + 1;
        int s = sim.CurrentSystem.Id;
        sim.Mech.Bases.Add(new BaseState(1, s, 0, 0, "trade", new(), 0));
        sim.Mech.Bases.Add(new BaseState(2, s, 0, 0, "trade", new(), 0));
        sim.Mech.Colonies.Add(new ColonyState(s, 0, "rock", 1f));
        var r = Round25.RepublicIds(sim).First();
        Reputation.Add(sim, r, Round25.FoundRep - Reputation.Get(sim, r));
        return sim;
    }

    [Fact]
    public void Republic_NeedsThreshold_ThenCeremony()
    {
        var sim = Founder();
        Assert.True(Round25.CanFound(sim));
        sim.Mech.Colonies.Clear();
        Assert.Equal(TradeResult.NeedsTrust, Round25.Found(sim, "Yeni", "trade"));
        sim.Mech.Colonies.Add(new ColonyState(0, 0, "rock", 1f));
        Assert.Equal(TradeResult.Ok, Round25.Found(sim, " Yeni Cumhuriyet ", "science"));
        Assert.Equal("Yeni Cumhuriyet", sim.Mech.OwnRepublic);
        Assert.Equal("science", sim.Mech.Policy);
        Assert.True(sim.Mech.LastCeremony);
        Assert.False(Round25.CanFound(sim));
    }

    [Fact]
    public void Policy_ChangeHasCooldown_AndAffectsOutput()
    {
        var sim = Founder();
        Round25.Found(sim, "R", "trade");
        sim.Credits = 100000;
        Assert.Equal(TradeResult.Busy, Round25.SetPolicy(sim, "science"));
        sim.Day += Round25.PolicyDays;
        var c = new ColonyState(0, 0, "rock", 4f);
        float trade = Round25.ColonyDaily(sim, c).Credits;
        Assert.Equal(TradeResult.Ok, Round25.SetPolicy(sim, "science"));
        Assert.True(Round25.ColonyDaily(sim, c).Credits < trade);
        Assert.True(Round25.ColonyDaily(sim, c).Research > 0);
    }

    [Fact]
    public void SupportFleet_Arrives_WithCooldown()
    {
        var sim = Founder();
        Assert.Equal(TradeResult.NeedsTrust, Round25.CallSupport(sim));
        Round25.Found(sim, "R", "military");
        int before = sim.Ships.Count(s => s.Ai == AiKind.Patrol);
        Assert.Equal(TradeResult.Ok, Round25.CallSupport(sim));
        Assert.Equal(before + Round25.SupportShips, sim.Ships.Count(s => s.Ai == AiKind.Patrol));
        Assert.Equal(TradeResult.Busy, Round25.CallSupport(sim));
        Assert.True(Round25.SupportCooldown(sim) < Round25.SupportCooldownDays);
    }

    [Fact]
    public void Alliance_NeedsTrust_Reveals_BreaksBelowFifty()
    {
        var sim = Sim();
        sim.Credits = 100000;
        var r = Round25.RepublicIds(sim).First();
        Assert.Equal(TradeResult.NeedsTrust, Round25.Ally(sim, r));
        Reputation.Add(sim, r, Round25.AllyRep - Reputation.Get(sim, r));
        Assert.Equal(TradeResult.Ok, Round25.Ally(sim, r));
        Assert.All(sim.Galaxy.Systems.Where(s => s.Owner == r), s => Assert.True(s.Known));
        Assert.Equal(TradeResult.Busy, Round25.Ally(sim, r));
        Reputation.Add(sim, r, -30);
        sim.Day = 1;
        Round25.OnNewDay(sim);
        Assert.DoesNotContain(r, sim.Mech.Allies);
        Assert.Equal(TradeResult.NoMarket, Round25.Ally(sim, "pirates"));
    }

    [Fact]
    public void ShipyardModule_RepairsNearbyFleet()
    {
        var sim = Sim();
        var p = sim.PlayerShip!;
        sim.Mech.Bases.Add(new BaseState(1, sim.CurrentSystem.Id, p.Position.X, p.Position.Y, "military", new() { "shipyard" }, 0));
        p.HullHp = p.HullMax / 2;
        Round25.Step(sim, 1.1f);
        Assert.True(p.HullHp > p.HullMax / 2);
    }

    [Fact]
    public void Save_RoundTripsRound25State()
    {
        var m = new MechState();
        m.Bases.Add(new BaseState(3, 4, 1, 2, "research", new() { "lab", "depot" }, 7, true, 9));
        m.Colonies.Add(new ColonyState(4, 1, "ocean", 3.5f, "disease", 6));
        m.OwnRepublic = "R"; m.Policy = "science"; m.Allies.Add("republic_a");
        m.SiteAlert = new SiteAlert("colony", 0, 4, 6, 30);
        m.Choice = new PendingChoice("festival", 3);
        var back = JsonSerializer.Deserialize<MechState>(JsonSerializer.Serialize(m))!;
        Assert.Equal(new[] { "lab", "depot" }, back.Bases[0].Modules);
        Assert.True(back.Bases[0].Governor);
        Assert.Equal("disease", back.Colonies[0].Problem);
        Assert.Equal("R", back.OwnRepublic);
        Assert.Equal("republic_a", back.Allies[0]);
        Assert.Equal(6, back.SiteAlert!.Strength);
        Assert.Equal("festival", back.Choice!.Kind);
        var empty = JsonSerializer.Deserialize<MechState>("{}")!;
        Assert.Empty(empty.Bases);
        Assert.Null(empty.OwnRepublic);
    }

    [Fact]
    public void Colonization_TechExists()
    {
        Assert.Contains(Research.Techs, t => t.Id == "t_colonization" && t.Era == 2);
    }
}

public class SoundPickTests
{
    private static PartDef P(string id) => Round5Tests.Cat.Parts[id];

    [Fact]
    public void WeaponSound_ByType()
    {
        Assert.Equal("shot_kinetic", SoundPick.WeaponSound(P("cannon")));
        Assert.Equal("shot_energy", SoundPick.WeaponSound(P("laser")));
        Assert.Equal("shot_beam", SoundPick.WeaponSound(P("laser_t3")));
        Assert.Equal("shot_plasma", SoundPick.WeaponSound(P("turret_plasma")));
        Assert.Equal("shot_missile", SoundPick.WeaponSound(P("missile_rack")));
        Assert.Equal("shot_heavy", SoundPick.WeaponSound(P("torpedo_launcher")));
        Assert.Equal("shot_heavy", SoundPick.WeaponSound(P("cannon_t3")));
    }

    [Fact]
    public void HigherTier_LowerPitch_Louder()
    {
        var a = SoundPick.Weapon(P("laser"));
        var b = SoundPick.Weapon(P("laser_t4"));
        Assert.True(b.Pitch < a.Pitch);
        Assert.True(b.Gain > a.Gain);
    }

    [Fact]
    public void Explosion_BySize_SpecialAlwaysBig()
    {
        Assert.Equal("explosion_small", SoundPick.Explosion(0, 2, false).Id);
        Assert.Equal("explosion_big", SoundPick.Explosion(2, 6, false).Id);
        Assert.Equal("explosion_huge", SoundPick.Explosion(5, 20, false).Id);
        Assert.Equal("explosion_big", SoundPick.Explosion(0, 2, true).Id);
        Assert.True(SoundPick.MinGain("explosion_huge", false) > SoundPick.MinGain("explosion_small", false));
    }

    [Fact]
    public void Murmur_Clamped()
    {
        Assert.Equal(0, SoundPick.Murmur(0));
        Assert.Equal(1, SoundPick.Murmur(500));
    }
}
