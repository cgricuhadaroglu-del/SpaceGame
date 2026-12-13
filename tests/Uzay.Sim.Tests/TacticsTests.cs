using System.Linq;
using System.Numerics;
using Uzay.Sim;
using Uzay.Sim.AI;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

/// <summary>v0.44 savaş taktik katmanı: güç tartma, mevzi, çekilme, kaçış, mizaç, kaçanların izi.</summary>
public class TacticsTests
{
    [Fact]
    public void Decide_FollowsTemperLimits()
    {
        Assert.Equal(Intent.Flee, Tactics.Decide(Temper.Raider, 0.1f, Intent.None));
        Assert.Equal(Intent.Withdraw, Tactics.Decide(Temper.Raider, 0.3f, Intent.None));
        Assert.Equal(Intent.Hold, Tactics.Decide(Temper.Raider, 0.4f, Intent.None));
        Assert.Equal(Intent.Attack, Tactics.Decide(Temper.Raider, 0.6f, Intent.None));
        Assert.Equal(Intent.Attack, Tactics.Decide(Temper.Zealot, 0.01f, Intent.None));
        Assert.Equal(Intent.Attack, Tactics.Decide(Temper.Machine, 0.01f, Intent.None));
        Assert.Equal(Intent.Attack, Tactics.Decide(Temper.Guardian, 0.01f, Intent.None));
        // meydan okunan grup daha geç kaçar; çekilen grup hemen geri dönmez
        Assert.Equal(Intent.Hold, Tactics.Decide(Temper.Raider, 0.2f, Intent.None, bold: true));
        Assert.Equal(Intent.Withdraw, Tactics.Decide(Temper.Raider, 0.37f, Intent.Withdraw));
    }

    private static (Simulation sim, System.Collections.Generic.List<Flight.Ship> camp) Camp(string style = "korsan")
    {
        var sim = Round5Tests.NewSim();
        sim.PiratesEnabled = true; Camps.Spawn(sim);
        int idx = sim.Mech.CampLive.Keys.First();
        var camp = sim.Ships.Where(s => s.Camp == idx + 1).ToList();
        foreach (var s in camp) s.Style = style;
        var p = sim.PlayerShip!;
        p.Position = camp[0].Position + new Vector2(120, 0); p.Velocity = Vector2.Zero;
        return (sim, camp);
    }

    [Fact]
    public void WeakCamp_FleesFromStrongPlayer_AndLeavesTrail()
    {
        var (sim, camp) = Camp();
        sim.PlayerShip!.DamageBonus = 1; sim.Mech.God = true;
        // oyuncuyu çok güçlü göster: yanına güçlü filo
        for (int i = 0; i < 16; i++) { var w = sim.Spawn(sim.PlayerShip.Design, sim.PlayerShip.Position + new Vector2(5 * i, 8), 0, 0, AiKind.Wingman); }
        CampTests.Run(sim, 2.5);
        Assert.All(camp.Where(s => !s.Destroyed), s => Assert.True(s.Routed));
        Assert.StartsWith(((int)Intent.Flee).ToString(), sim.Mech.LastTactic);
        Assert.True(sim.Mech.Escaped.Values.Sum() >= camp.Count);
        CampTests.Run(sim, Tactics.FleeTime + 3);
        Assert.DoesNotContain(sim.Ships, s => s.Camp != 0 && camp.Contains(s)); // sonsuz kovalamaca yok
    }

    [Fact]
    public void FledCamp_PaysOnlyPartBounty()
    {
        var (sim, camp) = Camp();
        int idx = camp[0].Camp - 1;
        float before = sim.Credits;
        foreach (var s in camp) { s.Routed = true; s.FleeTo = s.Position; sim.Mech.CampFled[idx] = sim.Mech.CampFled.GetValueOrDefault(idx) + 1; }
        CampTests.Run(sim, 2.5);
        float fledPay = sim.Credits - before;
        Assert.True(fledPay > 0);
        var (sim2, camp2) = Camp();
        float before2 = sim2.Credits;
        foreach (var s in camp2) sim2.Remove(s);
        CampTests.Run(sim2, 1.5);
        Assert.True(sim2.Credits - before2 > fledPay * 2f);
    }

    [Fact]
    public void Zealots_NeverFlee()
    {
        var (sim, camp) = Camp("kul");
        for (int i = 0; i < 16; i++) sim.Spawn(sim.PlayerShip!.Design, sim.PlayerShip.Position + new Vector2(5 * i, 8), 0, 0, AiKind.Wingman);
        CampTests.Run(sim, 2.5);
        Assert.DoesNotContain(camp, s => s.Routed);
        Assert.True(Tactics.Unbreakable(sim, camp[0].Band));
    }

    [Fact]
    public void StrongCamp_Attacks()
    {
        var (sim, camp) = Camp();
        foreach (var s in camp) { s.Threat = 6; s.Toughness = 6; }
        CampTests.Run(sim, 2.5);
        Assert.DoesNotContain(camp, s => s.Routed);
        Assert.All(camp.Where(s => !s.Destroyed), s => Assert.True(s.Intent is Intent.Attack or Intent.None));
    }

    [Fact]
    public void Escaped_JoinCampInNextSystem()
    {
        var sim = Round5Tests.NewSim();
        sim.PiratesEnabled = true;
        Camps.Spawn(sim); int normal = sim.Ships.Count(s => s.Camp != 0);
        foreach (var s in sim.Ships.Where(s => s.Camp != 0).ToList()) sim.Remove(s);
        sim.Mech.Escaped[sim.CurrentSystem.Id] = 3;
        Camps.Spawn(sim);
        Assert.Equal(normal + 3, sim.Ships.Count(s => s.Camp != 0));
        Assert.Empty(sim.Mech.Escaped);
    }

    [Fact]
    public void MachineNet_AdaptsAfterLosses_AndDoesNotBreak()
    {
        var (sim, camp) = Camp("orgu");
        Assert.Equal(Temper.Machine, Tactics.TemperOf(sim, camp));
        sim.Remove(camp[0]);
        Tactics.Apply(sim);
        var rest = camp.Skip(1).First();
        float baseBonus = rest.DamageBonus;
        CampTests.Run(sim, 1.2);
        Assert.False(rest.Routed);
        Assert.True(rest.DamageBonus > 1.0f);
    }
}
