using System.Numerics;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;

namespace Uzay.Sim.Tests;

/// <summary>Kare kare savaş hasarı (15.12).</summary>
public class HullCellTests
{
    private static readonly GameCatalog Cat = TestData.LoadCatalog();
    private static ShipDesign Design(string id) => ShipBuilder.Build(TestData.LoadBlueprint(id), Cat).Design!;
    private static Simulation NewSim() => new(TestData.LoadFlight(), TestData.LoadCombat());

    /// <summary>Üstünde parça olmayan bir gövde karesi ve dünya konumu.</summary>
    private static (int X, int Y, Vector2 World) BareCell(Ship s)
    {
        var d = DesignCells.For(s.Design);
        for (int i = 0; i < d.Hull.Length; i++)
            if (d.Hull[i] && d.CellParts[i] is null) return (i % d.W, i / d.W, HullDamage.CellWorld(s, i));
        throw new InvalidOperationException("boş kare yok");
    }

    [Fact]
    public void UndamagedShip_HasNoCellState()
    {
        var sim = NewSim();
        var s = sim.Spawn(Design("heavy_hauler"), Vector2.Zero, 0, faction: 1);
        Assert.Null(s.Cells);
        Assert.Equal(1f, s.HullShare);
    }

    [Fact]
    public void HullHit_DamagesThatCell_AndPoolAsBefore()
    {
        var sim = NewSim();
        var s = sim.Spawn(Design("heavy_hauler"), Vector2.Zero, 0, faction: 1);
        s.Shield = 0;
        var (x, y, w) = BareCell(s);
        float pool = s.HullHp;
        CombatModel.ApplyHit(sim, s, w, -1, 1f, DamageType.Kinetic);
        Assert.True(s.HullHp < pool);
        var hc = s.Cells!;
        Assert.True(hc.Hp[y * hc.D.W + x] < hc.MaxHp);
        Assert.Equal(hc.D.Count, hc.Alive);
    }

    [Fact]
    public void EnoughDamage_BreaksCell_AndShotsPassThroughHole()
    {
        var sim = NewSim();
        var s = sim.Spawn(Design("heavy_hauler"), Vector2.Zero, 0, faction: 1);
        s.Shield = 0;
        var (x, y, w) = BareCell(s);
        HullDamage.DestroyCell(sim, s, x, y);
        Assert.False(s.Cells!.IsAlive(x, y));
        Assert.True(s.Cells.IsLost(x, y));
        Assert.Contains(sim.Events, e => e.Kind == CombatEventKind.HullBreak);
        var local = FlightModel.Rotate(w - s.Position, -s.Angle);
        Assert.False(HullDamage.Solid(s, local, -1));
    }

    [Fact]
    public void LosingCells_KillsPartOnThem_AndLightensShip()
    {
        var sim = NewSim();
        var s = sim.Spawn(Design("heavy_hauler"), Vector2.Zero, 0, faction: 1);
        var d = DesignCells.For(s.Design);
        int part = Enumerable.Range(0, d.PartCells.Length).First(p => d.PartCells[p].Length > 0 && s.Design.Parts[p].Def.Category != PartCategory.Bridge);
        float mass = s.CurrentStats.Mass;
        foreach (int i in d.PartCells[part]) HullDamage.DestroyCell(sim, s, i % d.W, i / d.W);
        Assert.False(s.IsPartAlive(part));
        Assert.True(s.CurrentStats.Mass < mass);
        Assert.True(s.HullShare < 1f);
    }

    [Fact]
    public void CuttingHullInTwo_DetachesFarSideAsChunk()
    {
        var sim = NewSim();
        var s = sim.Spawn(Design("heavy_hauler"), Vector2.Zero, 0, faction: 1);
        var d = DesignCells.For(s.Design);
        Assert.True(d.Anchor >= 0);
        // köprünün olmadığı yanda bir sütunu baştan sona kes
        int ax = d.Anchor % d.W;
        int col = ax > d.W / 2 ? ax - 2 : ax + 2;
        float pool = s.HullHp;
        for (int y = 0; y < d.H; y++) HullDamage.DestroyCell(sim, s, col, y);
        Assert.NotEmpty(sim.Chunks);
        var hc = s.Cells!;
        // kalan bütün kareler köprüyle aynı yanda
        for (int i = 0; i < hc.Hp.Length; i++)
            if (hc.Hp[i] > 0) Assert.Equal(ax > col, i % d.W > col);
        Assert.True(s.HullHp < pool);
        Assert.Contains(sim.Events, e => e.Kind == CombatEventKind.ChunkLost);
        // kopan yandaki parçalar gitti
        for (int p = 0; p < d.PartCells.Length; p++)
            if (d.PartCells[p].Length > 0 && d.PartCells[p].All(i => (i % d.W > col) != (ax > col))) Assert.False(s.IsPartAlive(p));
    }

    [Fact]
    public void Repair_RestoresAllCells()
    {
        var sim = NewSim();
        var s = sim.Spawn(Design("heavy_hauler"), Vector2.Zero, 0, faction: 1);
        var (x, y, _) = BareCell(s);
        HullDamage.DestroyCell(sim, s, x, y);
        s.RepairAll();
        Assert.Equal(1f, s.HullShare);
        Assert.Equal(s.Design.Stats.Mass, s.CurrentStats.Mass, 3);
    }

    [Fact]
    public void Save_KeepsLostCells()
    {
        var sim = NewSim();
        var s = sim.Spawn(Design("light_scout"), Vector2.Zero, 0, faction: 0);
        var (x, y, _) = BareCell(s);
        HullDamage.DestroyCell(sim, s, x, y);
        Assert.Equal(s.Cells!.D.Count - 1, s.Cells.Alive);
        Assert.False(s.Cells.IsAlive(x, y));
    }

    // ---- v0.52: ayrı gövde havuzu yok, ölüm kareye bağlı

    [Fact]
    public void HullHp_IsSumOfCells_AndDropsByDamageDealt()
    {
        var sim = NewSim();
        var s = sim.Spawn(Design("heavy_hauler"), Vector2.Zero, 0, faction: 1);
        s.Shield = 0;
        var (_, _, w) = BareCell(s);
        float before = s.HullHp;
        CombatModel.ApplyHit(sim, s, w, -1, 2f, DamageType.Kinetic);
        var hc = s.Cells!;
        Assert.Equal(hc.Hp.Sum() / hc.TotalMax * s.HullMax, s.HullHp, 2);
        Assert.True(s.HullHp < before);
    }

    [Fact]
    public void LosingCore_KillsShip()
    {
        var sim = NewSim();
        var s = sim.Spawn(Design("heavy_hauler"), Vector2.Zero, 0, faction: 0);
        var d = DesignCells.For(s.Design);
        Assert.True(d.CoreCount > 0);
        for (int i = 0; i < d.Core.Length; i++) if (d.Core[i]) HullDamage.DestroyCell(sim, s, i % d.W, i / d.W);
        Assert.True(s.Cells!.CoreLost);
        HullDamage.Fate(sim, s);
        Assert.True(s.Destroyed);
    }

    [Fact]
    public void TooFewCellsLeft_KillsShip()
    {
        var sim = NewSim();
        var s = sim.Spawn(Design("heavy_hauler"), Vector2.Zero, 0, faction: 0);
        var hc = HullDamage.Ensure(s);
        int keep = (int)(hc.D.Count * (HullDamage.MinShare - 0.05f));
        for (int i = 0, kept = 0; i < hc.Hp.Length; i++)
            if (hc.Hp[i] > 0 && (hc.D.Core[i] || kept++ >= keep) && !hc.D.Core[i]) hc.Hp[i] = 0;
        hc.Recount();
        Assert.False(hc.CoreLost);
        HullDamage.Fate(sim, s);
        Assert.True(s.Destroyed);
    }

    [Fact]
    public void NonHitDamage_GoesToCells_WeakestBreaksFirst()
    {
        var sim = NewSim();
        var s = sim.Spawn(Design("heavy_hauler"), Vector2.Zero, 0, faction: 0);
        var hc = HullDamage.Ensure(s);
        var (x, y, _) = BareCell(s);
        hc.Hp[y * hc.D.W + x] = hc.MaxHp * 0.05f; hc.Recount();
        s.HullHp -= s.HullMax * 0.2f; // yangın, radyasyon, sızıntı böyle düşer
        Assert.False(hc.IsAlive(x, y));
        Assert.True(hc.Alive >= hc.D.Count - 1);
        Assert.True(hc.Dirty);
    }

    [Fact]
    public void Heal_NeverRevivesLostCells()
    {
        var sim = NewSim();
        var s = sim.Spawn(Design("heavy_hauler"), Vector2.Zero, 0, faction: 0);
        var (x, y, _) = BareCell(s);
        HullDamage.DestroyCell(sim, s, x, y);
        s.HullHp = s.HullMax;
        Assert.False(s.Cells!.IsAlive(x, y));
        Assert.True(s.HullHp < s.HullMax);
    }

    [Fact]
    public void SavedCells_LoadBack_WithLostPartsAndMass()
    {
        var sim = NewSim();
        var a = sim.Spawn(Design("heavy_hauler"), Vector2.Zero, 0, faction: 0);
        var d = DesignCells.For(a.Design);
        int part = Enumerable.Range(0, d.PartCells.Length).First(p => d.PartCells[p].Length > 0 && a.Design.Parts[p].Def.Category != PartCategory.Bridge);
        foreach (int i in d.PartCells[part]) HullDamage.DestroyCell(sim, a, i % d.W, i / d.W);
        var saved = a.Cells!.Hp.ToArray();
        var b = sim.Spawn(Design("heavy_hauler"), new Vector2(100, 0), 0, faction: 0);
        HullDamage.Load(b, saved);
        Assert.Equal(a.Cells.Alive, b.Cells!.Alive);
        Assert.False(b.IsPartAlive(part));
        Assert.Equal(a.HullHp, b.HullHp, 2);
    }
}
