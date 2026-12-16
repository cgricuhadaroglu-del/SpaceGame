namespace Uzay.Sim.World;

/// <summary>Three five-node branches. A mastery is exclusive across all three.</summary>
public sealed class SkillTree
{
    public const int Size=15;
    public enum Access { Ready, Full, Locked, Spend, Exclusive, Points, Dependent, Empty }
    int[] ranks=new int[Size];
    public int[] Ranks
    {
        get=>(int[])ranks.Clone();
        set
        {
            ranks=new int[Size];
            if(value==null)return;
            for(int i=0;i<Math.Min(Size,value.Length);i++)
                ranks[i]=Math.Clamp(value[i],0,Limit(i));
            if(!Valid())Array.Clear(ranks);
        }
    }
    public int this[int index] => (uint)index<Size?ranks[index]:0;
    public static int Limit(int id)=>(id%5) switch {0=>3,1 or 2=>2,_=>1};
    public static int Parent(int id)=>(id%5) switch {0=>-1,1=>id-1,_=>id-2};
    public static int Budget(Simulation sim,CrewMember? member)=>member==null?
        Captain.Level(sim)+Math.Min(EchoLog.Cases.Length,sim.MainStory.Echo.Chapter):2*member.Level-1;
    [System.Text.Json.Serialization.JsonIgnore]
    public int Spent => ranks.Sum();
    public int Chosen()
    {
        for(int i=0;i<Size;i++)
            if(i%5>=3&&ranks[i]==1)return i;
        return -1;
    }
    Access Requirement(int id,int spent)
    {
        int parent=Parent(id);
        if(parent>=0&&ranks[parent]<(id%5>=3?2:1))return Access.Locked;
        if(id%5>=3)
        {
            if(spent-ranks[id]<4)return Access.Spend;
            int active=Chosen();
            if(active>=0&&active!=id)return Access.Exclusive;
        }
        return Access.Ready;
    }
    bool Valid()
    {
        int spent=Spent;
        for(int i=0;i<Size;i++)if(ranks[i]>0&&Requirement(i,spent)!=Access.Ready)return false;
        return true;
    }
    public Access State(int id,int budget,bool refund=false)
    {
        if((uint)id>=Size)return Access.Locked;
        if(refund)
        {
            if(ranks[id]==0)return Access.Empty;
            ranks[id]--;
            bool ok=Valid();
            ranks[id]++;
            return ok?Access.Ready:Access.Dependent;
        }
        if(ranks[id]>=Limit(id))return Access.Full;
        int used=Spent;
        var need=Requirement(id,used);
        return need==Access.Ready&&used>=budget?Access.Points:need;
    }
    public bool Allocate(int id,int budget,bool refund=false)
    {
        if(State(id,budget,refund)!=Access.Ready)return false;
        ranks[id]+=refund?-1:1;
        return true;
    }
    public void Clear()=>Array.Clear(ranks);
}

public static class BridgeOrders
{
    public const float Duration=15, Cooldown=90;
    public static bool FleetCommitted(Simulation sim)=>sim.Mech.CommandSkills[13]>0&&Fleet.Used(sim)>Fleet.Cap(sim)-Fleet.LevelPoints;
    public static bool Activate(Simulation sim)
    {
        var m=sim.Mech;
        int id=m.CommandSkills.Chosen();
        if(sim.PlayerShip is not {Destroyed:false,Disabled:false}||m.OrderCooldown>0||id is not (4 or 9 or 14))return false;
        m.CommandId=id;
        m.OrderSeconds=Duration;
        m.OrderCooldown=Cooldown;
        return true;
    }
    public static bool Active(MechState m,int id)=>m.CommandId==id&&m.OrderSeconds>0&&m.CommandSkills[id]>0;
    public static void Tick(MechState m,float dt)
    {
        if(m.OrderCooldown<=0||dt<=0)return;
        m.OrderCooldown=Math.Max(0,m.OrderCooldown-dt);
        m.OrderSeconds=m.CommandSkills[m.CommandId]==0?0:Math.Max(0,m.OrderSeconds-dt);
    }
    public static float Visibility(Simulation sim,Flight.Ship ship)
    {
        float raw=SpaceWeather.Visibility(sim.CurrentSystem,ship.Position);
        return ship.Id==sim.PlayerShipId&&sim.Mech.CommandSkills[3]>0?(1+raw)*.5f:raw;
    }
}
