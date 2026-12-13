using System.Numerics;
using Uzay.Sim.AI;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;
using Xunit.Abstractions;

namespace Uzay.Sim.Tests;

/// <summary>27-30. tur: mürettebat lojistiği (C11), yangın/yırtılma (C12).</summary>
public class Round27Tests
{
    private readonly ITestOutputHelper _out;
    public Round27Tests(ITestOutputHelper o) => _out = o;

    internal static IEnumerable<string> StockShips() =>
        Directory.GetFiles(Path.Combine(TestData.DataDir, "ships"), "*.json").Select(Path.GetFileNameWithoutExtension).OfType<string>();

    [Fact]
    public void StockDesigns_LogisticsFactor_Reasonable()
    {
        var low = new List<string>();
        foreach (var id in StockShips())
        {
            var d = ShipBuilder.Build(TestData.LoadBlueprint(id), Round5Tests.Cat).Design;
            if (d is null) continue;
            var i = Logistics.For(d);
            _out.WriteLine($"{id}: runners {i.Runners:0.0} demand {i.Demand:0.0} factor {i.Factor:0.00}");
            if (i.Factor < 0.6f) low.Add($"{id} {i.Factor:0.00}");
        }
        Assert.True(low.Count == 0, string.Join(", ", low));
    }
}

public class CrewLogisticsTests
{
    private static ShipDesign Build(params PartPlacement[] parts) =>
        ShipBuilder.Build(new Blueprint { Id = "lg", Hull = "hull_frigate", Parts = parts.ToList() }, Round5Tests.Cat).Design!;

    [Fact]
    public void Corridor_ShortensSupplyPath_QuartersAddRunners()
    {
        var bare = Build(new("reactor_small", 2, 3), new("laser", 8, 2.5f), new("bridge", 8, 3.5f));
        var corr = Build(new("reactor_small", 2, 3), new("laser", 8, 2.5f), new("bridge", 8, 3.5f),
            new("corridor", 3.5f, 2.5f), new("corridor", 4.5f, 2.5f), new("corridor", 5.5f, 2.5f), new("corridor", 6.5f, 2.5f));
        int gun(ShipDesign d) => d.Parts.ToList().FindIndex(p => p.Def.Id == "laser");
        Assert.True(Logistics.For(corr).Distance[gun(corr)] < Logistics.For(bare).Distance[gun(bare)]);
        var q = Build(new("reactor_small", 2, 3), new("laser", 8, 2.5f), new("bridge", 8, 3.5f), new("quarters", 5, 3));
        Assert.Equal(Logistics.For(bare).Runners + Logistics.QuartersCrew, Logistics.For(q).Runners, 2);
    }

    [Fact]
    public void Buffer_DrainsOnFire_AndCrewRefills()
    {
        var sim = Round5Tests.NewSim();
        var s = sim.Spawn(Round5Tests.D("heavy_cruiser"), new Vector2(3000, 3000), 0, 1, AiKind.Pirate);
        int g = s.Design.Parts.ToList().FindIndex(p => Logistics.IsSupplied(p.Def));
        var c = Logistics.State(s);
        for (int k = 0; k < Logistics.BufferShots; k++) { Assert.True(Logistics.CanFire(sim, s, g)); Logistics.OnShot(sim, s, g); }
        Assert.False(Logistics.CanFire(sim, s, g));
        Assert.NotEmpty(Logistics.Runners(s, 1.0));
        for (int k = 0; k < 120; k++) Logistics.Supply(s, c, 1f / 60);
        Assert.True(c.Buffer[g] > 0);
    }

    [Fact]
    public void FarShips_InBigBattle_UseAbstractPool()
    {
        var sim = Round5Tests.NewSim();
        for (int i = 0; i < SimLod.FullSimCap + 5; i++) sim.Spawn(Round5Tests.D("pirate_raider"), new Vector2(-5000 - i * 20, 0), 0, 1, AiKind.Pirate);
        var far = sim.Ships.Last();
        Assert.False(Logistics.Physical(sim, far));
        int g = far.Design.Parts.ToList().FindIndex(p => Logistics.IsSupplied(p.Def));
        for (int k = 0; k < 20; k++) { Assert.True(Logistics.CanFire(sim, far, g)); Logistics.OnShot(sim, far, g); }
        Assert.Null(far.CrewLog);
        Assert.InRange(Logistics.FireFactor(sim, far), 0.01f, 1f);
        Assert.True(Logistics.Physical(sim, sim.PlayerShip!));
    }

    [Fact]
    public void Fire_Starts_Burns_AndIsPutOut()
    {
        var sim = Round5Tests.NewSim();
        var s = sim.Spawn(Round5Tests.D("heavy_cruiser"), new Vector2(3000, 3000), 0, 1, AiKind.Pirate);
        int part = s.Design.Parts.ToList().FindIndex(p => p.Def.Category == PartCategory.Reactor);
        var c = Logistics.State(s);
        for (int t = 0; t < 400 && c.Fire[part] <= 0; t++) { sim.Update(1.0 / 60); DamageControl.OnHit(sim, s, part, s.Design.Parts[part].Def.Hp * 0.5f, 0, DamageType.Explosive); s.PartHp[part] = s.Design.Parts[part].Def.Hp; }
        Assert.True(c.Fire[part] > 0);
        float hp = s.PartHp[part];
        DamageControl.Step(sim, s, 0.5f);
        Assert.True(s.PartHp[part] < hp);
        for (int t = 0; t < 40 && c.Fire[part] > 0; t++) DamageControl.Step(sim, s, 0.25f);
        Assert.Equal(0, c.Fire[part]);
        Assert.True(s.FiresOut >= 1);
    }

    [Fact]
    public void Breach_Leaks_ThenCrewPatches()
    {
        var sim = Round5Tests.NewSim();
        var s = sim.Spawn(Round5Tests.D("heavy_cruiser"), new Vector2(3000, 3000), 0, 1, AiKind.Pirate);
        DamageControl.OnHit(sim, s, -1, 0, s.HullMax * 0.1f, DamageType.Kinetic);
        Assert.Equal(1, DamageControl.Breaches(s));
        float hull = s.HullHp;
        DamageControl.Step(sim, s, 1f);
        Assert.True(s.HullHp < hull);
        for (int t = 0; t < 60 && DamageControl.Breaches(s) > 0; t++) DamageControl.Step(sim, s, 0.5f);
        Assert.Equal(0, DamageControl.Breaches(s));
        Assert.True(Logistics.Capacity(s) > 0);
    }

    [Fact]
    public void QuietCrew_RepairsDamagedParts()
    {
        var sim = Round5Tests.NewSim();
        var s = sim.Spawn(Round5Tests.D("heavy_cruiser"), new Vector2(3000, 3000), 0, 1, AiKind.Pirate);
        var c = Logistics.State(s);
        int part = 0;
        s.PartHp[part] = s.Design.Parts[part].Def.Hp * 0.5f;
        c.SinceHit = DamageControl.QuietTime;
        for (int t = 0; t < 10; t++) DamageControl.Step(sim, s, 1f);
        Assert.True(s.PartHp[part] > s.Design.Parts[part].Def.Hp * 0.5f);
    }
}
