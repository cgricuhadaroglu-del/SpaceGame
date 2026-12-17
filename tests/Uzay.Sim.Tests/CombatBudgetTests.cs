using System.Numerics;
using SpaceNext;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;

namespace Uzay.Sim.Tests;

public class CombatBudgetTests
{
    [Fact]
    public void ExpirationKeepsConcurrentExplosionsInDrawOrder()
    {
        var t = new BattleTimeline();
        t.Advance(7, 1, 0);
        for (int i=0; i<BattleTimeline.Limit; ++i)
            t.Record(new(CombatEventKind.Hit, new(i,1), i,
                Type: i%2==0 ? DamageType.Kinetic : DamageType.Explosive), null);
        var saved = t.Live.Where(c => c.Style==BattleTimeline.Style.Hull).ToArray();
        Assert.Equal(BattleTimeline.Limit/2, saved.Length);
        t.Advance(7, 26, .41);
        Assert.Equal(saved, t.Live);
        t.Record(new(CombatEventKind.ShipDestroyed, Vector2.One, 107, Radius: 3), null);
        t.Advance(7, 57, .93);
        Assert.True(Assert.Single(t.Live).Death);
        t.Advance(7, 2, .03);
        Assert.Empty(t.Live);
    }

    [Fact]
    public void ChurningFullCueBankReusesStorage()
    {
        static void Bursts(BattleTimeline t, int tick)
        {
            t.Advance(1, tick, tick * .28);
            for (int i=0;i<64;++i)
                t.Record(new(CombatEventKind.Hit, new(i,tick), 17, Type:DamageType.Explosive), null);
        }
        var t = new BattleTimeline();
        for (int i=0; i<8; i++) Bursts(t,i);
        long start = GC.GetAllocatedBytesForCurrentThread();
        for (int i=8;i<72;++i) Bursts(t,i);
        long bytes = GC.GetAllocatedBytesForCurrentThread() - start;
        Assert.Equal(0, bytes);
        Assert.Equal(BattleTimeline.Limit,t.Live.Count);
    }

    [Theory]
    [InlineData(104f, true)] // 45-degree corner intersects despite centre outside
    [InlineData(107.07f,true)]
    [InlineData(107.1f,false)]
    public void RotationSafeSquareCullingUsesItsDiagonal(float center, bool expected)
    {
        bool clipped=FlightGeometry.Outside(0,0,100,100,center,50,BattleTimeline.StampReach(10));
        Assert.Equal(expected,!clipped);
    }
}
