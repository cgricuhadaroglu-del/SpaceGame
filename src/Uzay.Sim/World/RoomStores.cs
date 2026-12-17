using System.Runtime.CompilerServices;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;

namespace Uzay.Sim.World;

/// <summary>Ready-to-carry loads are separate from the trade hold and ship-wide
/// ammo. A pickup consumes one prepared load. Only the combat model spends ammo.</summary>
public static class RoomStores
{
    public static float CellsPerSecond(PartDef def) => def.Category == PartCategory.Reactor
        ? MathF.Max(0,def.PowerOutput)/10f : 0;

    public static int Limit(PartDef def,int kind)
    {
        if(kind is <1 or >3 || !CrewDispatch.Source(def,kind))return 0;
        int area=def.Width*def.Height;
        return kind==2 ? Math.Clamp(area+1,2,18) :
            def.Category==PartCategory.Reactor ? 1 : Math.Clamp(area,2,16);
    }
    public static bool IsSource(PartDef def)=>CrewDispatch.Source(def,1)||CrewDispatch.Source(def,2);
    public static int Filter(ShipDesign design,int i)
    {
        var p=design.Parts[i];
        var data=design.Blueprint.Deck?.Stores;
        if(data!=null)foreach(var rule in data)
            if(rule.X==(int)p.CX && rule.Y==(int)p.CY)return rule.Kind;
        return 0;
    }
    public static bool Allows(ShipDesign d,int i,int kind)
    {
        int filter=Filter(d,i);
        return (filter==0||filter==kind)&&Limit(d.Parts[i].Def,kind)>0;
    }
    static float[] Init(ShipDesign d)
    {
        var a=new float[d.Parts.Count*3];
        for(int i=0;i<d.Parts.Count;i++)
            for(int k=1;k<=3;k++)
                a[3*i+k-1]=Limit(d.Parts[i].Def,k);
        return a;
    }
    static float[] Stock(Ship s)=>Logistics.State(s).Prepared??=Init(s.Design);
    public static float Quantity(Ship s,int i,int kind)=>kind is <1 or >3||!s.IsPartAlive(i)?0:Stock(s)[3*i+kind-1];
    public static bool Take(Ship s,int i,int kind)
    {
        if(!Allows(s.Design,i,kind)||Quantity(s,i,kind)<1)return false;
        Stock(s)[3*i+kind-1]-=1;
        return true;
    }
    public static void Tick(Ship s,float seconds)
    {
        if(s.CrewLog?.Prepared is not {} a||seconds<=0)return;
        for(int i=0;i<s.Design.Parts.Count;i++)
        {
            if(!s.IsPartAlive(i))continue;
            var def=s.Design.Parts[i].Def;
            if(!IsSource(def))continue;
            for(int k=1;k<=3;k++){
                int ix=3*i+k-1,cap=Limit(def,k);
                if(a[ix]>=cap||!Allows(s.Design,i,k))continue;
                // Secondary synthesis at a reactor is slower than a dedicated bay.
                float rate=k==2 ? CellsPerSecond(def) : 1f/(def.Category==PartCategory.Reactor?3.5f:1.4f);
                a[ix]=Math.Min(cap,a[ix]+seconds*rate);
            }
        }
    }
    public static void Load(Ship ship,float[]? prepared,float[]? buffer)
    {
        if(prepared!=null && prepared.Length==ship.Design.Parts.Count*3)
        {
            var a=Init(ship.Design);
            for(int i=0;i<a.Length;i++)if(float.IsFinite(prepared[i]))a[i]=Math.Clamp(prepared[i],0,a[i]);
            Logistics.State(ship).Prepared=a;
        }
        if(buffer!=null && buffer.Length==ship.Design.Parts.Count)
        {
            var b=Logistics.State(ship).Buffer;
            for(int i=0;i<b.Length;i++)if(float.IsFinite(buffer[i]))b[i]=Math.Clamp(buffer[i],0,Logistics.BufferShots);
        }
    }
}

public readonly record struct Stowed(int X,int Y,string Good,float Count);

/// <summary>Persistent cargo cells. Entries elsewhere in the economy keep using
/// Ship.Cargo. Its totals are authoritative. Unassigned goods stay in the hold.</summary>
public sealed class RoomCargo
{
    public sealed class Slot(int part,int x,int y,float capacity,string? reserved)
    {
        public int Part {get;}=part;
        public int X {get;}=x;
        public int Y {get;}=y;
        public float Capacity {get;}=capacity;
        public string? Reserved {get;}=reserved;
        public string? Good {get;internal set;}
        public float Count {get;internal set;}
        internal bool Accepts(string id)=>(Reserved==null||Reserved==id)&&(Count<=0||Good==id);
        internal float Put(string id,float amount)
        {
            if(!Accepts(id)||amount<=0)return 0;
            float n=Math.Min(amount,Capacity-Count);
            if(id==Ordnance.Case)n=MathF.Floor(n);
            if(n>0){Count+=n;Good=id;}
            return n;
        }
        internal void Remove(float n)
        {
            Count-=n;
            if(Count<=0.00001f){Count=0;Good=null;}
        }
    }
    readonly Ship ship;
    int producingRoom=-1;
    readonly List<Slot> slots=new();
    readonly Dictionary<(int,int),Slot> cellsByPosition=new();
    public IReadOnlyList<Slot> Slots=>slots;
    static readonly ConditionalWeakTable<Ship,RoomCargo> Cache=new();
    public static RoomCargo For(Ship s)=>Cache.GetValue(s,k=>new(k));
    RoomCargo(Ship s)
    {
        ship=s;
        var d=s.Design;
        for(int i=0;i<d.Parts.Count;i++)
        {
            var p=d.Parts[i];
            if(p.Def.Cargo<=0)continue;
            var cells=Logistics.CellsOf(p,d.Hull.Width,d.Hull.Height).ToArray();
            foreach(var (x,y) in cells)
            {
                var good=d.Blueprint.Deck?.Bins.FirstOrDefault(b=>b.X==x&&b.Y==y).Good;
                var slot=new Slot(i,x,y,p.Def.Cargo/cells.Length,good);
                slots.Add(slot);
                cellsByPosition.TryAdd((x,y),slot);
            }
        }
        // On small hulls without a cargo module, the crew collects sealed
        // cases at the bridge locker. It shares the existing hull allowance.
        if(slots.Count==0 && d.Hull.Cargo>=1)
        {
            for(int i=0;i<d.Parts.Count;i++)
            {
                var bridge=d.Parts[i];
                if(bridge.Def.Category!=PartCategory.Bridge)continue;
                int x=(int)bridge.CX,y=(int)bridge.CY;
                var locker=new Slot(i,x,y,MathF.Floor(d.Hull.Cargo),Ordnance.Case);
                slots.Add(locker);
                cellsByPosition.Add((x,y),locker);
                break;
            }
        }
        foreach(var (id,n) in s.Cargo)Add(id,n);
    }
    public Slot? At(int x,int y)=>cellsByPosition.GetValueOrDefault((x,y));
    public float Unassigned(string id)=>Math.Max(0,ship.CargoOf(id)-slots.Where(p=>p.Good==id).Sum(p=>p.Count));
    public float Loose=>Math.Max(0,ship.CargoUsed-slots.Sum(s=>s.Count));
    public bool Accessible(Slot cell,int room=-1)
    {
        if(!ship.IsPartAlive(cell.Part))return false;
        var map=Doors.For(ship.Design);
        var position=new System.Numerics.Vector2(cell.X+.5f,cell.Y+.5f);
        return map.Accessible(position) && (room<0 || map.Connected(position,ship.Design.Parts[room].CellCenter));
    }
    public float Available(string id,int room=-1)
    {
        float total=ship.CargoOf(id);
        if(total<=0)return 0;
        foreach(var slot in slots)
            if(slot.Good==id&&!Accessible(slot,room))total-=slot.Count;
        return Math.Max(0,total);
    }
    internal void Consume(string id,float count,int room=-1)
    {
        float left=count;
        foreach(var slot in slots)
        {
            if(left<=0)break;
            if(slot.Good!=id||!Accessible(slot,room))continue;
            float take=Math.Min(left,slot.Count);
            slot.Remove(take);
            left-=take;
        }
        ship.AddCargo(id,-count);
    }
    internal void StoreOutput(string id,int room)
    {
        producingRoom=room;
        try{ship.AddCargo(id,1);}
        finally{producingRoom=-1;}
    }
    void Add(string id,float amount)
    {
        for(int pass=0;pass<2;pass++)
            foreach(var slot in slots)
            {
                if(amount<=0)return;
                if((slot.Reserved!=null)!=(pass==0)||!ship.IsPartAlive(slot.Part))continue;
                if((producingRoom>=0||id==Ordnance.Case)&&!Accessible(slot,producingRoom))continue;
                amount-=slot.Put(id,amount);
            }
    }
    public static void Changed(Ship ship,string id)
    {
        if(!Cache.TryGetValue(ship,out var hold)){For(ship);return;}
        float diff=ship.CargoOf(id)-hold.slots.Where(p=>p.Good==id).Sum(p=>p.Count);
        if(diff>=0){hold.Add(id,diff);return;}
        foreach(var slot in hold.slots.OrderBy(p=>p.Reserved!=null))
        {
            if(slot.Good!=id)continue;
            float n=Math.Min(-diff,slot.Count);
            slot.Remove(n);diff+=n;
            if(diff>=0)return;
        }
    }
    public static void Clear(Ship ship)
    {
        if(Cache.TryGetValue(ship,out var hold))foreach(var p in hold.slots)p.Remove(p.Count);
    }
    internal Dictionary<string,float> UnloadDestroyed(int part)
    {
        var lost=new Dictionary<string,float>();
        foreach(var slot in slots)
        {
            if(slot.Part!=part || slot.Good is not {} id)continue;
            lost[id]=lost.GetValueOrDefault(id)+slot.Count;
            slot.Remove(slot.Count);
        }
        foreach(var (good,n) in lost)ship.AddCargo(good,-n);
        // A reserved cell can leave some goods outside the assigned bins.
        float remaining=ship.Design.Hull.Cargo;
        foreach(var slot in slots)if(ship.IsPartAlive(slot.Part) && ship.Design.Parts[slot.Part].Def.Cargo>0)remaining+=slot.Capacity;
        if(ship.CargoUsed>remaining)
        foreach(var id in ship.Cargo.Keys.ToArray())
        {
            float n=Math.Min(Unassigned(id),ship.CargoUsed-remaining);
            if(n<=.0001f)continue;
            lost[id]=lost.GetValueOrDefault(id)+n;
            ship.AddCargo(id,-n);
        }
        return lost;
    }
    public float Transfer(Slot from,Slot to)
    {
        if(from==to||!slots.Contains(from)||!slots.Contains(to)||from.Good==null||
           !Accessible(from,to.Part)||!Accessible(to))return 0;
        float n=to.Put(from.Good,from.Count);
        from.Remove(n);
        return n;
    }
    public Stowed[] Capture()=>slots.Where(p=>p.Count>0).Select(p=>new Stowed(p.X,p.Y,p.Good!,p.Count)).ToArray();
    public void Restore(Stowed[] saved)
    {
        Clear(ship);
        var left=new Dictionary<string,float>(ship.Cargo);
        foreach(var s in saved)
        {
            if(string.IsNullOrEmpty(s.Good)||!float.IsFinite(s.Count)||s.Count<=0||!left.TryGetValue(s.Good,out var n)||n<=0)continue;
            var p=At(s.X,s.Y);
            if(p!=null && ship.IsPartAlive(p.Part))left[s.Good]=n-p.Put(s.Good,Math.Min(s.Count,n));
        }
        foreach(var (id,n) in left)if(n>0)Add(id,n);
    }
}
