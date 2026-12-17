using System.Numerics;
using System.Runtime.CompilerServices;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;

namespace Uzay.Sim.World;

/// <summary>One routing policy shared by the workshop and live crews.</summary>
public static class CrewDispatch
{
    public static bool Shield(PartDef def) => def.Category == PartCategory.Shield && def.ShieldRegen > 0;
    public static bool Consumer(PartDef def) => Logistics.IsSupplied(def) || Shield(def) || Engine(def);
    public static bool Engine(PartDef def) => def.Category == PartCategory.Engine && def.PowerDraw > 0;

    // Only active thrust draws energy. A zero local buffer leaves that engine offline.
    public static float Drive(Ship ship,float demand,float dt)
    {
        if (demand<=0 || dt<=0 || ship.Agents is not {Count:>0} || ship.CrewLog is not {} log) return 1;
        float active=0,total=0;
        for (int i=0;i<ship.Design.Parts.Count;i++)
        {
            var def=ship.Design.Parts[i].Def;
            if (!Engine(def) || !ship.IsPartAlive(i)) continue;
            float weight=MathF.Max(1,def.Thrust+def.ManeuverThrust);
            float need=dt*MathF.Min(1,demand)*def.PowerDraw/30f;
            float spend=MathF.Min(need,log.Buffer[i]);
            log.Buffer[i]-=spend;
            active+=weight*(spend/need);
            total+=weight;
        }
        return total>0 ? active/total : 1;
    }
    public static int LoadKind(PartDef def) => Shield(def) ? 2 : Missiles.IsLauncher(def) ? 3 : def.Magazine > 0 ? 1 : 2;
    public static bool Source(PartDef def, int kind) => kind == 2
        ? def.Category == PartCategory.Reactor
        : Logistics.IsAmmoSource(def);

    // Actual travel time follows corridors and door detours. Compute the static
    // ranking once for each design. Destruction and orders are evaluated live.
    static readonly ConditionalWeakTable<ShipDesign,int[][]> Routes = new();
    static int[][] Rank(ShipDesign design)
    {
        var parts = design.Parts;
        var routes = new int[parts.Count][];
        for (int i=0; i<parts.Count; i++)
        {
            var target = parts[i];
            if (!Consumer(target.Def)) { routes[i]=Array.Empty<int>(); continue; }
            int kind = LoadKind(target.Def);
            var candidates = new List<(float cost,int source)>();
            for (int j=0; j<parts.Count; j++)
            {
                var source = parts[j];
                if (j==i || !RoomStores.Allows(design,j,kind)) continue;
                // An onboard synthesizer is the fallback on ships without stores.
                float cost = kind!=2 && source.Def.Category == PartCategory.Reactor ? 4 : 0;
                var from = source.CellCenter;
                var path=Logistics.Path(design,from,target.CellCenter,doors:true);
                if(path.Count==0)continue;
                cost+=Logistics.TravelSeconds(design,from,path)*Logistics.Speed;
                candidates.Add((cost,j));
            }
            candidates.Sort();
            routes[i]=candidates.Select(v=>v.source).ToArray();
        }
        return routes;
    }

    public static int FindSource(ShipDesign design, int target, Ship? ship=null, int preferred=-1)
    {
        int kind=LoadKind(design.Parts[target].Def);
        bool Ready(int i)=>ship==null||RoomStores.Quantity(ship,i,kind)>=1;
        var sources = Routes.GetValue(design, Rank)[target];
        if (preferred>=0 && Array.IndexOf(sources,preferred)>=0 && Ready(preferred))
            return preferred;
        foreach (int source in sources)
            if (Ready(source)) return source;
        return -1;
    }

    public static int Cabin(Ship ship, int member)
    {
        if (ship.Agents is not { } agents) return -1;
        int index = agents.FindIndex(a=>a.Member==member);
        if (index<0) return -1;
        var home = Roster.HomeOf(ship,index,agents.Count);
        for(int i=0;i<ship.Design.Parts.Count;i++)
            if (Roster.Berths(ship,i)>0 && ship.Design.Parts[i].Hit(home)) return i;
        return -1;
    }

    public static int ApplyCabin(Simulation sim, int member)
    {
        if (sim.PlayerShip is not { } ship || Roster.Member(sim,member) is not { } lead) return 0;
        int cabin = Cabin(ship,member);
        if (cabin<0) return 0;
        int changed = 0;
        var orders = lead.Orders ?? CrewOrders.Default(lead.Role);
        foreach(var m in sim.Mech.Roster)
            if (m.Id!=member && Cabin(ship,m.Id)==cabin)
            {
                Roster.SetOrders(sim,m.Id,orders);
                changed++;
            }
        return changed;
    }

    // Only powered, regenerating emitters draw from their own battery buffers.
    // Weight the shared output by the contribution of each surviving emitter.
    public const float SecondsPerCell = 2;
    public static float Recharge(Ship ship, float requested)
    {
        requested = MathF.Min(requested, ship.ShieldMax-ship.Shield);
        if (requested<=0) return 0;
        if (ship.Agents is not { Count: >0 } || ship.CrewLog is not { } c) return requested;
        float available=0, nominal=0;
        for (int i=0;i<ship.Design.Parts.Count;i++)
        {
            var def=ship.Design.Parts[i].Def;
            if (!Shield(def) || !ship.IsPartAlive(i)) continue;
            nominal+=def.ShieldRegen;
        }
        if (nominal<=0) return requested;
        float draw=requested/(SecondsPerCell*nominal);
        for (int i=0;i<ship.Design.Parts.Count;i++)
        {
            var def=ship.Design.Parts[i].Def;
            if (!Shield(def) || !ship.IsPartAlive(i)) continue;
            float spent=MathF.Min(c.Buffer[i],draw);
            c.Buffer[i]-=spent;
            available+=spent*SecondsPerCell*def.ShieldRegen;
        }
        return MathF.Min(requested,available);
    }
}
