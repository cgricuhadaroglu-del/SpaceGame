using SpaceNext;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
namespace Uzay.Sim.Tests;

public class RouteAtlasTests
{
    static ShipDesign Poyraz()
    {
        var file=Path.Combine(TestData.DataDir,"..","..","tests","Uzay.Sim.Tests","Fixtures","fleet-contract.json");
        var bp=GameCatalog.Parse<Blueprint[]>(File.ReadAllText(file),file).Single(x=>x.Id=="deck_poyraz");
        return ShipBuilder.Build(bp,Round5Tests.Cat).Design!;
    }

    [Fact]
    public void FilterSplitsSourcesAndRetainsOnlyRelevantMissingLinks()
    {
        var d=Poyraz();
        var inputs=Enumerable.Range(0,d.Parts.Count).Where(i=>CrewDispatch.Consumer(d.Parts[i].Def)).ToArray();
        var power=new RouteAtlas(d,RouteAtlas.Filter.Energy,[],inputs);
        var ammo=new RouteAtlas(d,RouteAtlas.Filter.Ordnance,[],inputs);
        Assert.NotEmpty(power.Blocked);
        Assert.NotEmpty(ammo.Blocked);
        Assert.All(power.Blocked,i=>Assert.Equal(2,CrewDispatch.LoadKind(d.Parts[i].Def)));
        Assert.All(ammo.Blocked,i=>Assert.NotEqual(2,CrewDispatch.LoadKind(d.Parts[i].Def)));
        Assert.Equal(inputs,power.Blocked.Concat(ammo.Blocked).Order());
        Assert.Equal(0,power.Peak);
        Assert.Equal(0,power.MeanSeconds);
    }

    [Fact]
    public void ResponseUsesClosestActualHomeAndDoesNotCountCentreTwice()
    {
        var d=Poyraz();
        var map=new RouteAtlas(d,RouteAtlas.Filter.Response,[],[]);
        var home=Interior.HomeRule(d);
        var homes=d.Parts.Where(home).Select(p=>p.CellCenter).ToArray();
        Assert.NotEmpty(map.Routes);
        Assert.True(map.Peak>0);
        Assert.All(map.Routes,r=>{
            var end=d.Parts[r.Gun].CellCenter;
            Assert.Equal(d.Parts[r.Source].CellCenter,r.Cells.First());
            Assert.Equal(end,r.Cells.Last());
            float shortest=homes.Min(start=>Logistics.TravelSeconds(d,start,Logistics.Path(d,start,end,true)));
            Assert.Equal(shortest,r.Cost/Logistics.Speed,4);
        });
        Assert.True(map.Routes.SequenceEqual(map.Routes.OrderByDescending(x=>x.Cost)));
        Assert.All(map.Visits,point=>Assert.InRange(point.Value,1,map.Routes.Length));
    }
}
