using System.Numerics;
using SpaceNext;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;

namespace Uzay.Sim.Tests;

public class CrewDutyTests
{
    static (Ship, CrewAgent) Station()
    {
        var file = Path.Combine(TestData.DataDir,"..","..","tests","Uzay.Sim.Tests","Fixtures","fleet-contract.json");
        var plan = GameCatalog.Parse<Blueprint[]>(File.ReadAllText(file),file).Single(x => x.Id == "deck_poyraz");
        var d = ShipBuilder.Build(plan,Round5Tests.Cat).Design!;
        var s = Round5Tests.NewSim(false).Spawn(d, Vector2.Zero);
        int gun = Enumerable.Range(0,d.Parts.Count).First(i => d.Parts[i].Def.Id == "laser");
        var p = d.Parts[gun].CellCenter + new Vector2(-.35f,.25f);
        return (s,new CrewAgent { Task = 4, Part = gun, Pos = p, Dest = p });
    }

    [Fact]
    public void StationReadsItsOwnFeedAndBreechWithoutAdvancingEither()
    {
        var (s,a) = Station();
        var log = Logistics.State(s);
        int gun = a.Part;
        log.Buffer[gun] = Logistics.BufferShots;
        s.Cooldown[gun] = .5f / s.Design.Parts[gun].Def.FireRate;
        var duty = DeckLife.ReadDuty(s,a);
        Assert.True(duty.Working);
        Assert.False(duty.Interlock);
        Assert.Equal(.5f,duty.Return,4);
        Assert.Equal(MathF.Atan2(-.25f,.35f),duty.Bearing!.Value,4);
        Assert.Equal(duty,DeckLife.ReadDuty(s,a));
        Assert.Equal(Logistics.BufferShots,log.Buffer[gun]);
        s.Cooldown[gun] = 0;
        log.Buffer[gun] = 0;
        var empty = DeckLife.ReadDuty(s,a);
        Assert.True(empty.Interlock);
        Assert.Equal(0,empty.Return);
        Assert.Equal(0,log.Buffer[gun]);
    }

    [Fact]
    public void InterruptedOrUnstaffedGunCannotOperateTheLevers()
    {
        var (s,a) = Station();
        a.Path = [a.Pos];
        Assert.False(DeckLife.ReadDuty(s,a).Working);
        a.Path = null;
        s.Disabled = true;
        Assert.False(DeckLife.ReadDuty(s,a).Working);
        s.Disabled = false;
        s.PartHp[a.Part] = 0;
        Assert.False(DeckLife.ReadDuty(s,a).Working);
    }

    [Fact]
    public void EngineerNeedsLiveDamageFireOrAnOpenHole()
    {
        var (s,a) = Station();
        var log = Logistics.State(s);
        a.Task = 3;
        a.Wait = 1;
        Assert.False(DeckLife.ReadDuty(s,a).Working);
        log.Fire[a.Part] = 1;
        Assert.True(DeckLife.ReadDuty(s,a).Working);
        log.Fire[a.Part] = 0;
        s.PartHp[a.Part] *= .6f;
        Assert.True(DeckLife.ReadDuty(s,a).Working);
        a.Part = -2;
        log.Holes.Add(a.Pos);
        log.Breaches = 1;
        Assert.True(DeckLife.ReadDuty(s,a).Working);
        log.Holes.Clear();
        Assert.False(DeckLife.ReadDuty(s,a).Working);
        Assert.Equal(1,a.Wait);
    }
}
