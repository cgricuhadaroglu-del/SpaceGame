using Uzay.Sim.Flight;

namespace Uzay.Sim.World;

public static class Manufacturing
{
    public sealed record Recipe(string Room,string Output,params (string Good,int Count)[] Inputs);
    public enum Status { Ready, MissingRoom, Offline, MissingStock, NoPath, Full }
    public static readonly IReadOnlyList<Recipe> Recipes=[
        new("refinery","alloy",("iron_ore",3)),
        new("refinery","water",("ice",2)),
        new("refinery","fuel",("gas",2)),
        new("fabricator","electronics",("copper_ore",2),("crystal",1)),
        new("fabricator","machinery",("alloy",1),("electronics",1)),
        new("fabricator",FieldRepair.Good,("alloy",1),("electronics",1)),
        new("fabricator",Ordnance.Case,("alloy",1))
    ];

    public static Status Check(Ship s,Recipe recipe)=>Check(s,recipe,out _);
    public static Status Check(Ship s,Recipe recipe,out int room)
    {
        room=-1;
        if(!Recipes.Contains(recipe) || !Round19.HasAlive(s,recipe.Room))return Status.MissingRoom;
        if(s.Destroyed || s.Disabled || !s.PowerOk)return Status.Offline;
        var hold=RoomCargo.For(s);
        bool enough=recipe.Inputs.All(input=>s.CargoOf(input.Good)>=input.Count);
        for(int i=0;i<s.Design.Parts.Count;i++)
        {
            var p=s.Design.Parts[i];
            if(!s.IsPartAlive(i)||!p.Def.HasTag(recipe.Room)||!Doors.For(s.Design).Accessible(p.CellCenter))continue;
            room=i;
            if(recipe.Inputs.All(input=>hold.Available(input.Good,i)>=input.Count))break;
        }
        if(room<0)return Status.NoPath;
        if(!enough)return Status.MissingStock;
        foreach(var input in recipe.Inputs)if(hold.Available(input.Good,room)<input.Count)return Status.NoPath;
        if(recipe.Output==Ordnance.Case && !Ordnance.Fits(s,room,true))return Status.Full;
        if(s.CargoUsed+1-recipe.Inputs.Sum(x=>x.Count)>s.CargoCapacity+.0001f)return Status.Full;
        return Status.Ready;
    }

    public static Status Make(Simulation sim,Ship ship,Recipe recipe)
    {
        var result=Check(ship,recipe,out int room);
        if(result!=Status.Ready)return result;
        foreach(var (id,n) in recipe.Inputs)RoomCargo.For(ship).Consume(id,n,room);
        RoomCargo.For(ship).StoreOutput(recipe.Output,room);
        if(recipe.Output==Ordnance.Case)sim.Mech.LastFab="ammo";
        Career.Add(sim,"fabricated");
        return result;
    }

    public const int MaxOrders=48;
    public static Recipe? Current(MechState m)
    {
        if(m.WorkOrders.Count==0)return null;
        for(int i=0;i<Recipes.Count;i++)
            if(Recipes[i].Output==m.WorkOrders[0])return Recipes[i];
        return null;
    }

    public static bool Enqueue(MechState m,Recipe recipe)
    {
        if(!Recipes.Contains(recipe)||m.WorkOrders.Count>=MaxOrders)return false;
        m.WorkOrders.Add(recipe.Output);
        return true;
    }
    public static bool EnqueueChain(MechState m,Ship ship,Recipe recipe)
    {
        if(!Recipes.Contains(recipe))return false;
        // Include completed outputs and consumption already promised by earlier orders.
        var hold=RoomCargo.For(ship);
        var balance=ship.Cargo.Keys.ToDictionary(id=>id,id=>hold.Available(id));
        foreach(var id in m.WorkOrders)
        {
            var planned=Recipes.FirstOrDefault(r=>r.Output==id);
            if(planned==null)continue;
            foreach(var (key,n) in planned.Inputs)balance[key]=Math.Max(0,balance.GetValueOrDefault(key)-n);
            balance[id]=balance.GetValueOrDefault(id)+1;
        }
        var pending=new List<string>();
        bool Plan(Recipe current,int depth)
        {
            if(depth>Recipes.Count)return false;
            foreach(var (id,n) in current.Inputs)
            {
                var intermediate=Recipes.FirstOrDefault(r=>r.Output==id);
                while(intermediate!=null&&balance.GetValueOrDefault(id)<n)
                    if(!Plan(intermediate,depth+1))return false;
                balance[id]=Math.Max(0,balance.GetValueOrDefault(id)-n);
            }
            if(m.WorkOrders.Count+pending.Count>=MaxOrders)return false;
            pending.Add(current.Output);
            balance[current.Output]=balance.GetValueOrDefault(current.Output)+1;
            return true;
        }
        if(!Plan(recipe,0))return false;
        m.WorkOrders.AddRange(pending);
        return true;
    }
    public static void Cancel(MechState m,int index)
    {
        if((uint)index>=m.WorkOrders.Count)return;
        m.WorkOrders.RemoveAt(index);
        if(index==0)Reset(m);
    }

    // A delivery is a claim against the source cell. All inputs remain part of
    // ship cargo until the batch finishes so cancel, damage and saves conserve stock.
    public sealed record Shipment(int ShipId,int Revision,int Source,int X,int Y,int Room,string Good,float Count)
    {
        [System.Text.Json.Serialization.JsonIgnore]
        public System.Numerics.Vector2 Point=>new(X+.5f,Y+.5f);
    }
    static void Reset(MechState m)
    {
        m.WorkSeconds=m.WorkRefresh=0;
        m.WorkReady=false;
        m.WorkRevision++;
        m.WorkPending.Clear();
        m.WorkDelivered.Clear();
    }
    public static IEnumerable<Shipment> Loads(MechState m,Ship ship,Recipe recipe,int room)
    {
        if(room<0)yield break;
        var hold=RoomCargo.For(ship);
        foreach(var (id,count) in recipe.Inputs)
        {
            float left=count;
            foreach(var cell in hold.Slots)
            {
                if(left<=0)break;
                if(cell.Good!=id || !hold.Accessible(cell,room))continue;
                yield return new(ship.Id,m.WorkRevision,cell.Part,cell.X,cell.Y,room,id,Math.Min(cell.Count,left));
                left-=cell.Count;
            }
        }
    }
    public static float Duration(Recipe recipe)=>recipe.Room=="refinery"?3:5;
    internal static bool Valid(MechState m,Ship ship,Shipment job)
    {
        if(job.ShipId!=ship.Id||job.Revision!=m.WorkRevision||(uint)job.Room>=ship.Design.Parts.Count||
            !ship.IsPartAlive(job.Room)||!m.WorkPending.Contains(job))return false;
        var hold=RoomCargo.For(ship);
        var slot=hold.At(job.X,job.Y);
        return slot!=null&&slot.Part==job.Source&&slot.Good==job.Good&&slot.Count>=job.Count&&hold.Accessible(slot,job.Room);
    }
    internal static Shipment? Next(MechState m,Ship s,CrewAgent agent)
    {
        foreach(var job in m.WorkPending)
        {
            if(job.ShipId!=s.Id||s.Agents!.Any(a=>a.Freight==job))continue;
            if(Doors.For(s.Design).Connected(agent.Pos,job.Point)&&Valid(m,s,job))return job;
        }
        return null;
    }
    internal static void Deliver(MechState m,Shipment job)
    {
        if(m.WorkPending.Remove(job))m.WorkDelivered.Add(job);
    }
    public static void Advance(Simulation sim,Ship ship,float dt)
    {
        var m=sim.Mech;
        if(m.WorkOrders.Count==0||dt<=0)return;
        if(Current(m) is not {} recipe){Cancel(m,0);return;}
        m.WorkRefresh-=dt;
        if(m.WorkRefresh<=0||m.WorkSeconds+dt>=Duration(recipe))
        {
            m.WorkReady=Check(ship,recipe,out int room)==Status.Ready;
            if(!m.WorkReady)
            {
                if(m.WorkSeconds>0||m.WorkPending.Count>0||m.WorkDelivered.Count>0)Reset(m);
                m.WorkRefresh=.25f;
                return;
            }
            // Reconcile partial deliveries with the live hold, also after a refit or reload.
            var required=Loads(m,ship,recipe,room).ToList();
            m.WorkDelivered.RemoveAll(job=>!required.Contains(job));
            m.WorkPending.Clear();
            foreach(var job in required)
                if(!m.WorkDelivered.Contains(job))m.WorkPending.Add(job);
            if(m.WorkPending.Count>0)
            {
                Logistics.State(ship);
                Roster.Active(sim,ship);
                m.WorkSeconds=0;
            }
            m.WorkRefresh=.25f;
        }
        if(!m.WorkReady||m.WorkPending.Count>0)return;
        m.WorkSeconds+=dt;
        if(m.WorkSeconds<Duration(recipe))return;
        if(Make(sim,ship,recipe)==Status.Ready)Cancel(m,0);
    }
}
