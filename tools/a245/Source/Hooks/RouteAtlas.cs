using Uzay.Sim.Ships;
using Uzay.Sim.World;

namespace SpaceNext;

// All travel times come from the same door graph and terrain factors the crew use.
// Each metric is a one-way trip. It excludes queuing and time spent at the bench.
internal sealed class RouteAtlas
{
    internal enum Filter { Combined, Energy, Ordnance, Response }
    internal readonly Interior.Route[] Routes;
    internal readonly int[] Blocked;
    internal readonly Dictionary<(int X,int Y),int> Visits = new();
    internal readonly int Peak;
    internal readonly float MeanSeconds;

    internal RouteAtlas(ShipDesign d,Filter filter,IReadOnlyList<Interior.Route> feed,IEnumerable<int> lost)
    {
        var doors=Doors.For(d);
        var routes=new List<Interior.Route>();
        var blocked=new List<int>();
        if(filter==Filter.Response)
        {
            var home=Interior.HomeRule(d);
            var starts=Enumerable.Range(0,d.Parts.Count).Where(i=>home(d.Parts[i])).ToArray();
            for(int i=0;i<d.Parts.Count;i++)
            {
                var p=d.Parts[i];
                if(!doors.Room[i] || home(p))continue;
                Interior.Route? best=null;
                foreach(int source in starts)
                {
                    var from=d.Parts[source].CellCenter;
                    if(!doors.Connected(from,p.CellCenter))continue;
                    var cells=Logistics.Path(d,from,p.CellCenter,true);
                    float cost=Logistics.TravelSeconds(d,from,cells)*Logistics.Speed;
                    if(!float.IsFinite(cost) || best!=null && best.Cost<=cost)continue;
                    cells.Insert(0,from);
                    best=new(i,source,false,cost,cells);
                }
                if(best==null)blocked.Add(i);
                else routes.Add(best);
            }
        }
        else
        {
            bool Match(int index) => filter==Filter.Combined ||
                (CrewDispatch.LoadKind(d.Parts[index].Def)==2)==(filter==Filter.Energy);
            routes.AddRange(feed.Where(r=>Match(r.Gun)));
            blocked.AddRange(lost.Where(Match));
        }
        Routes=routes.OrderByDescending(r=>r.Cost).ThenBy(r=>r.Gun).ToArray();
        Blocked=blocked.ToArray();
        MeanSeconds=Routes.Length==0 ? 0 : Routes.Average(r=>r.Cost)/Logistics.Speed;
        var unique=new HashSet<(int,int)>();
        foreach(var r in Routes)
        {
            unique.Clear();
            foreach(var pt in r.Cells)
            {
                int x=(int)pt.X,y=(int)pt.Y;
                if(!doors.Walkable(x,y) || !unique.Add((x,y)))continue;
                int owner=doors.Owner[x,y];
                if(owner==r.Source || owner==r.Gun)continue;
                Peak=Math.Max(Peak,Visits[(x,y)]=Visits.GetValueOrDefault((x,y))+1);
            }
        }
    }
}
