using System.Numerics;
using Uzay.Sim;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using Xunit;

namespace Uzay.Sim.Tests;

/// <summary>Gemi içi düzen (Cosmoteer mantığı, 14.12): zırh duvarı, kapı, yaşam odası, koridor hızı, duruş, mod, bütçeli arena.</summary>
public class InteriorTests
{
    private static ShipDesign Build(params PartPlacement[] parts) =>
        ShipBuilder.Build(new Blueprint { Id = "in", Hull = "hull_frigate", Parts = parts.ToList() }, Round5Tests.Cat).Design!;

    private static PartPlacement[] Wall(int skipY = -1, string door = "door") =>
        Enumerable.Range(0, 6).Select(y => new PartPlacement(y == skipY ? door : "armor_plate", 5.5f, y + 0.5f)).ToArray();

    private static int Gun(ShipDesign d) => d.Parts.ToList().FindIndex(p => p.Def.Id == "laser");

    [Fact]
    public void ArmorWall_CutsCrew_DoorReopens()
    {
        var core = new PartPlacement[] { new("reactor_small", 2, 3), new("laser", 8, 2.5f), new("bridge", 8, 3.5f) };
        var walled = Build(core.Concat(Wall()).ToArray());
        var doored = Build(core.Concat(Wall(skipY: 2)).ToArray());
        Assert.Equal(1, Logistics.For(walled).Blocked);
        Assert.Equal(0, Logistics.For(doored).Blocked);
        Assert.True(Logistics.For(doored).Distance[Gun(doored)] < Logistics.For(walled).Distance[Gun(walled)]);
        Assert.Contains(DesignAnalysis.Analyze(walled), f => f.Key == "ANALYSIS_CREW_BLOCKED" && f.Severity == 2);
    }

    [Fact]
    public void OpenDoors_FixesWalledGun()
    {
        var bp = new Blueprint { Id = "in", Hull = "hull_frigate", Parts = new PartPlacement[] { new("reactor_small", 2, 3), new("laser", 8, 2.5f), new("bridge", 8, 3.5f) }.Concat(Wall()).ToList() };
        var (parts, doors) = Interior.OpenDoors(bp, Round5Tests.Cat);
        Assert.True(doors >= 1);
        var d = ShipBuilder.Build(bp with { Parts = parts }, Round5Tests.Cat).Design!;
        Assert.Equal(0, Logistics.For(d).Blocked);
        Assert.Contains(d.Parts, p => p.Def.Id == "door");
    }

    [Fact]
    public void StockDesigns_HaveNoWalledGuns()
    {
        foreach (var f in Directory.GetFiles(Path.Combine(TestData.DataDir, "ships"), "*.json"))
        {
            var bp = GameCatalog.Parse<Blueprint>(File.ReadAllText(f), f);
            var d = ShipBuilder.Build(bp, Round5Tests.Cat).Design;
            if (d is null) continue;
            Assert.True(Logistics.For(d).Blocked == 0, $"{bp.Id}: zırh {Logistics.For(d).Blocked} silahın yolunu kesiyor");
        }
    }

    /// <summary>
    /// 14.12 "bilinen eksik" kapandı: her hazır/NPC/benzersiz tasarımda bütün silahlar beslenebilir, tayfa evinden (yaşam odası,
    /// yoksa köprü) her silaha, reaktöre, kalkana ve motora zırha takılmadan yürür; yeri olan gemide yaşam odası ve koridor vardır.
    /// </summary>
    [Fact]
    public void StockDesigns_CrewReachesEverything_AndHasQuartersAndCorridors()
    {
        int n = 0;
        foreach (var f in Directory.GetFiles(Path.Combine(TestData.DataDir, "ships"), "*.json"))
        {
            var bp = GameCatalog.Parse<Blueprint>(File.ReadAllText(f), f);
            var built = ShipBuilder.Build(bp, Round5Tests.Cat);
            if (built.Design is not { } d) continue;
            n++;
            var a = InteriorFit.Audit(bp, Round5Tests.Cat);
            Assert.True(a.Blocked == 0, $"{bp.Id}: {a.Blocked} silahın ikmal yolu kesik");
            Assert.True(a.Unreached == 0, $"{bp.Id}: tayfa {a.Unreached} parçaya evinden ulaşamıyor");
            Assert.True(a.Supply >= 0.99f, $"{bp.Id}: ikmal çarpanı {a.Supply:0.00}");
            Assert.True(a.Response >= 1.0f, $"{bp.Id}: ortalama müdahale {a.Response:0.00}");
            if (InteriorFit.Crewless(bp)) { Assert.Equal(0, a.Quarters); continue; }
            int want = InteriorFit.WantedQuarters(d.Hull);
            // yer varsa oda şart; 2×2 boş yeri kalmamış sıkışık gövdede (firkateyn, yük gemisi) tayfa köprüde yaşar
            Assert.True(a.Quarters >= want || !a.HasRoom, $"{bp.Id}: {a.Quarters}/{want} yaşam odası, oysa yer var");
            if (d.Hull.Cells >= 110) Assert.True(a.Quarters >= 2, $"{bp.Id}: büyük gemide {a.Quarters} yaşam odası");
            if (a.Quarters > 0) Assert.True(a.Corridors > 0, $"{bp.Id}: yaşam odası var, koridor yok");
            // yaşam odası koridora ya da başka bir odaya açılır (zırhla çevrili değil): odadan her silaha yol var
            var it = Interior.For(d);
            float limit = (d.Hull.Width + d.Hull.Height) * Logistics.BlockedPenalty - 0.01f;
            for (int i = 0; i < d.Parts.Count; i++)
                if (Logistics.IsSupplied(d.Parts[i].Def)) Assert.True(it.HomeDistance[i] < limit, $"{bp.Id}: {d.Parts[i].Def.Id} evden ulaşılmıyor");
            // koridor tavanı aşılmadı, tasarım hâlâ geçerli (parça çakışması/güç açığı yok)
            Assert.True(a.Corridors <= InteriorFit.CorridorCap(d.Hull) + 8, $"{bp.Id}: {a.Corridors} koridor");
            Assert.True(built.IsValid, $"{bp.Id}: {string.Join(",", built.Issues.Select(x => x.Code))}");
        }
        Assert.True(n >= 35);
    }

    [Fact]
    public void Furnish_AddsQuartersCorridorsAndHomeDoor_WithoutTouchingExistingParts()
    {
        // köprü zırhla çevrili, reaktör ve silah uzakta: oda + koridor + kapı gerekir
        var core = new PartPlacement[] { new("reactor_small", 2, 3), new("laser", 3.5f, 0.5f), new("bridge", 8, 3.5f) };
        var bp = new Blueprint { Id = "in", Hull = "hull_frigate", Parts = core.Concat(Wall()).ToList() };
        var before = InteriorFit.Audit(bp, Round5Tests.Cat);
        Assert.True(before.Unreached > 0);
        var (parts, q, c, doors) = InteriorFit.Furnish(bp, Round5Tests.Cat);
        var after = InteriorFit.Audit(bp with { Parts = parts }, Round5Tests.Cat);
        Assert.Equal(1, q);
        Assert.True(c > 0);
        Assert.Equal(0, after.Unreached);
        Assert.Equal(0, after.Blocked);
        Assert.True(after.Response > before.Response);
        foreach (var p in core) Assert.Contains(p, parts); // eski parçalar yerinde
        // ikinci kez çalıştırmak oda eklemez
        var (_, q2, _, _) = InteriorFit.Furnish(bp with { Parts = parts }, Round5Tests.Cat);
        Assert.Equal(0, q2);
        // robot gemi: oda yok, koridor var
        var robot = new Blueprint { Id = "orgu_test", Hull = "hull_frigate", Parts = core.ToList() };
        var (rp, rq, rc, _) = InteriorFit.Furnish(robot, Round5Tests.Cat);
        Assert.Equal(0, rq);
        Assert.True(rc > 0);
        Assert.DoesNotContain(rp, x => x.Part == "quarters");
    }

    [Fact]
    public void Quarters_NearParts_RespondFaster()
    {
        var near = Build(new("reactor_small", 2, 3), new("laser", 8, 2.5f), new("bridge", 8, 3.5f), new("quarters", 5, 3));
        var far = Build(new("reactor_small", 2, 3), new("laser", 8, 2.5f), new("bridge", 8, 3.5f), new("quarters", 3, 1));
        int g = Gun(near);
        Assert.True(Interior.For(near).Response[g] >= Interior.For(far).Response[Gun(far)]);
        Assert.InRange(Interior.For(near).Response[g], Interior.ResponseMin, Interior.ResponseNear);
    }

    [Fact]
    public void LargeQuarters_HouseMoreCrew()
    {
        var small = Round5Tests.Cat.Parts["quarters"];
        var large = Round5Tests.Cat.Parts["quarters_large"];
        Assert.Equal(Logistics.QuartersCrew, Logistics.QuartersCrewOf(small));
        Assert.True(Logistics.QuartersCrewOf(large) > Logistics.QuartersCrewOf(small) * 2);
    }

    [Fact]
    public void Corridor_WalksFaster_ThanThroughParts()
    {
        var d = Build(new("reactor_small", 2, 3), new("laser", 8, 2.5f), new("bridge", 8, 3.5f), new("corridor", 4.5f, 2.5f));
        float corridor = Logistics.WalkFactor(d, new Vector2(4.5f, 2.5f));
        float floor = Logistics.WalkFactor(d, new Vector2(5.5f, 0.5f));
        float part = Logistics.WalkFactor(d, new Vector2(2f, 3f));
        Assert.True(corridor > floor && floor > part);
    }

    [Fact]
    public void Doors_AppearWithoutCorridors()
    {
        var d = Build(new("reactor_small", 2, 3), new("laser", 8, 2.5f), new("bridge", 8, 3.5f), new("shield_generator", 5, 3));
        Assert.NotEmpty(Interior.For(d).Doors);
        Assert.NotEmpty(Interior.For(d).Routes);
    }

    [Fact]
    public void Stance_RoundTripsThroughJson()
    {
        var bp = new Blueprint { Id = "st", Hull = "hull_frigate", Stance = new StanceDef(2, 1, true) };
        var json = System.Text.Json.JsonSerializer.Serialize(bp, GameCatalog.JsonOptions);
        var back = GameCatalog.Parse<Blueprint>(json, "st");
        Assert.Equal(new StanceDef(2, 1, true), back.Stance);
    }

    [Fact]
    public void Mods_AddNewParts_RejectDuplicates()
    {
        var dir = Path.Combine(Path.GetTempPath(), "uzay-mods-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Path.Combine(dir, "demo", "parts"));
        File.WriteAllText(Path.Combine(dir, "demo", "parts", "a.json"), "{\"id\":\"mod_plate\",\"category\":\"armor\",\"hp\":50,\"mass\":1,\"price\":90}");
        File.WriteAllText(Path.Combine(dir, "demo", "parts", "b.json"), "{\"id\":\"armor_plate\",\"category\":\"armor\",\"hp\":999}");
        var cat = TestData.LoadCatalog();
        var rep = Mods.Load(cat, dir);
        Assert.Equal(1, rep.Parts);
        Assert.Single(rep.Errors);
        Assert.True(cat.Parts.ContainsKey("mod_plate"));
        Assert.Equal(40f, cat.Parts["armor_plate"].Hp);
        Directory.Delete(dir, true);
    }

    [Fact]
    public void BudgetArena_CountsShipsByPrice()
    {
        var d = Round5Tests.D("pirate_raider");
        float price = Fleet.Price(d);
        Assert.Equal(Math.Min(BudgetArena.MaxShips, (int)(price * 3.5f / price)), BudgetArena.Count(d, price * 3.5f));
        Assert.False(BudgetArena.Fits(d, price * 0.5f));
    }
}
