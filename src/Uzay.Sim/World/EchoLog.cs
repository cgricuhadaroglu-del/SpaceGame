using System.Numerics;
using System.Text.Json.Serialization;

namespace Uzay.Sim.World;

public sealed class EchoState
{
    public List<string> Decisions { get; set; } = new();
    public int SystemId { get; set; } = -1;
    public int Node { get; set; }
    public float Elapsed { get; set; }
    public bool Extra { get; set; }
    public bool Supplied { get; set; }
    public bool SeekExtra { get; set; }
    public bool Pinned { get; set; } = true;
    public bool Matched { get; set; }
    public bool Hint { get; set; }
    public int Reply { get; set; } = -1;
    public int Bands { get; set; }
    public bool Aligned { get; set; }
    public bool Interference { get; set; }
    [JsonIgnore] public bool Tuning => Active && Chapter==4 && Node==1 && !Aligned;
    [JsonIgnore] public bool Pending => Comparing || Answering || Tuning;
    [JsonIgnore] public int Chapter => Decisions.Count;
    [JsonIgnore] public bool Active => SystemId >= 0 && Chapter < EchoLog.Cases.Length;
    [JsonIgnore] public bool Returning => Active && Node >= EchoLog.Cases[Chapter].Times.Length && !SeekExtra;
    [JsonIgnore] public bool Comparing => Active && Chapter==2 && Node==2 && !Matched;
    [JsonIgnore] public bool Answering => Active && Chapter==3 && Node==1 && Reply<0;
}

public static class EchoLog
{
    public sealed record Case(int Act,int Credits,float[] Times);
    public static readonly Case[] Cases=[new(1,220,[4,5]),new(2,380,[5,18]),new(3,540,[3,6,9]),new(4,760,[7,9]),new(4,980,[6,5,9])];
    static readonly string[][] Instructions=Cases.Select((file,i)=>file.Times.Select((_,j)=>$"E_{i}_{j}").ToArray()).ToArray();
    public const float Radius=10;

    public static int Act(Simulation sim)
    {
        if(!sim.MainStory.On)return 0;
        var arc=MainStory.State(sim,MainStory.MainId);
        if(arc?.Done==true)return 4;
        if(arc==null||StoryBook.Get(arc.Id) is not {} book)return Math.Clamp(sim.MainStory.Era,1,4);
        for(int i=Math.Min(arc.Step,book.Steps.Count-1);i>=0;i--)
            if(book.Steps[i].Act>0)return Math.Min(4,book.Steps[i].Act);
        return 1;
    }

    public static bool Accept(Simulation sim)
    {
        var e=sim.MainStory.Echo;
        if(e.Active||e.Chapter>=Cases.Length||Act(sim)<Cases[e.Chapter].Act||
            sim.PlayerShip is not {Destroyed:false}||sim.Galaxy[sim.Galaxy.StartSystem].Stations.Count==0)return false;
        // Keep the first signal local. Later investigations follow the captain's current route.
        e.SystemId=e.Chapter==0?sim.Galaxy.StartSystem:sim.CurrentSystem.Id;
        e.Pinned=true;
        return true;
    }

    public static int Destination(Simulation sim)
    {
        var e=sim.MainStory.Echo;
        return e.Returning?sim.Galaxy.StartSystem:e.SystemId;
    }
    // The two recovered copies start at different times. The duplicate always
    // trails the surviving copy by precisely the duration of the courier tape.
    public static int FirstStamp(EchoState e)=>e.Decisions[0]=="archive"?7:12;
    public static int Stamp(EchoState e,int index)=>FirstStamp(e)+(e.Decisions[1]=="archive"?
        index switch{0=>4,1=>9,_=>14}:index switch{0=>3,1=>6,_=>9});
    public static bool Compare(EchoState e,int index)
    {
        if(!e.Comparing||(uint)index>=3)return false;
        if(Stamp(e,index)-FirstStamp(e)!=9){e.Hint=true;return false;}
        e.Matched=true;
        return true;
    }
    public static bool Answer(EchoState e,bool voice)
    {
        if(!e.Answering)return false;
        e.Reply=voice?1:0;
        return true;
    }
    // One channel per original tape. A public copy is carried on the high band.
    public static int Code(EchoState e)
    {
        int code=0;
        for(int i=0;i<4&&i<e.Chapter;i++)
            if(e.Decisions[i]=="archive")code|=1<<i;
        return code;
    }
    public static bool SwitchBand(EchoState e,int index)
    {
        if(!e.Tuning||(uint)index>=4)return false;
        e.Bands^=1<<index;
        e.Interference=false;
        return true;
    }
    public static bool LockSignal(EchoState e)
    {
        if(!e.Tuning)return false;
        e.Interference=e.Bands!=Code(e);
        e.Aligned=!e.Interference;
        return e.Aligned;
    }
    public static int ArchiveBonus(EchoState e)=>2*BitOperations.PopCount((uint)Code(e));
    public static int CrewBonus(EchoState e)=>8-ArchiveBonus(e);

    public static Vector2 Point(Simulation sim)
    {
        var e=sim.MainStory.Echo;
        if(!e.Active)return default;
        var sys=sim.Galaxy[Destination(sim)];
        if(e.Returning)return sys.Stations[0].Position;
        int k=e.SeekExtra?3:e.Pending?e.Node-1:e.Node;
        if(e.Chapter==3&&k==1&&e.Reply==1)k=2;
        var center=sys.Stations.Count>0?sys.Stations[0].Position:sys.Gates.Count>0?sys.Gates[0].Position:Vector2.Zero;
        if(e.Chapter==2&&sys.Ruin is {} ruin)center=ruin;
        float offset=(e.Chapter*1.13f+sys.Id*.36f)+k*MathF.PI/2;
        // The Keeper's reply determines which side of the station catches the echo.
        // The receiver selected on board keeps its bearing across save and load.
        if(e.Chapter==4&&k>0)offset+=(e.Reply==1?1:-1)*(.22f+.03f*e.Bands);
        for(int j=0;j<8;j++)
        {
            float angle=offset+j*.31f;
            var p=center+new Vector2(MathF.Cos(angle),MathF.Sin(angle))*(40+19*k);
            if(Vector2.DistanceSquared(p,sys.StarPosition)<=90*90)continue;
            bool clear=true;
            foreach(var g in sys.Gates)
                if(Vector2.DistanceSquared(g.Position,p)<=18*18){clear=false;break;}
            if(clear)return p;
        }
        return center+Vector2.Normalize(center==sys.StarPosition?Vector2.UnitY:center-sys.StarPosition)*(95+19*k);
    }
    public static float Seconds(EchoState e)
    {
        if(!e.Active||e.Returning||e.Pending)return 0;
        if(e.SeekExtra)return 6;
        float saved=e.Decisions.Count>0&&e.Decisions[^1]=="archive"?1:0;
        return Cases[e.Chapter].Times[e.Node]-saved+(e.Chapter==3&&e.Node==1&&e.Reply==1?6:0);
    }
    public static bool Nearby(Simulation sim)
    {
        var e=sim.MainStory.Echo;
        return e.Active&&Destination(sim)==sim.CurrentSystem.Id&&sim.PlayerShip is {Destroyed:false} p&&
            Vector2.DistanceSquared(p.Position,Point(sim))<=Radius*Radius;
    }
    public static void Step(Simulation sim,float dt)
    {
        var e=sim.MainStory.Echo;
        if(!e.Active||e.Returning||e.Pending||dt<=0||!Nearby(sim)||sim.PlayerShip!.Disabled)return;
        e.Elapsed+=dt*(1+.12f*sim.Mech.CommandSkills[2]);
        if(e.Elapsed<Seconds(e))return;
        e.Elapsed=0;
        if(e.SeekExtra){e.Extra=true;e.SeekExtra=false;}
        else e.Node++;
    }
    public static bool ToggleExtra(EchoState e)
    {
        if(!e.Active||e.Extra||(!e.Returning&&!e.SeekExtra))return false;
        e.SeekExtra=!e.SeekExtra;
        e.Elapsed=0;
        return true;
    }
    public static bool Install(Simulation sim)
    {
        var e=sim.MainStory.Echo;
        if(e.Chapter!=1||e.Node!=1||!Nearby(sim)||sim.PlayerShip is not {Disabled:false} p)return false;
        var hold=RoomCargo.For(p);
        if(hold.Available("alloy")<2||hold.Available("electronics")<1)return false;
        hold.Consume("alloy",2);
        hold.Consume("electronics",1);
        e.Supplied=true;
        e.Elapsed=0;
        e.Node++;
        return true;
    }
    public static bool AtHome(Simulation sim)=>sim.MainStory.Echo.Returning&&sim.CurrentSystem.Id==sim.Galaxy.StartSystem&&
        sim.PlayerShip is {Destroyed:false} s&&sim.DockedStation(s)==sim.CurrentSystem.Stations[0];
    public static int Reward(EchoState e)=>!e.Active?0:Cases[e.Chapter].Credits+(e.Supplied?150:0)+
        (e.Decisions.Count>0&&e.Decisions[^1]=="crew"?80:0);
    public static bool Resolve(Simulation sim,bool archive)
    {
        if(!AtHome(sim))return false;
        var e=sim.MainStory.Echo;
        sim.Credits+=Reward(e);
        sim.Mech.ResearchExtra+=(archive?12:0)+(e.Extra?8:0);
        if(e.Chapter==2&&e.Matched&&!e.Hint)sim.Mech.ResearchExtra+=5;
        if(e.Chapter==3&&e.Reply>=0)
        {
            if(e.Reply==1)sim.Mech.ResearchExtra+=10;
            else sim.Morale=Math.Min(100,sim.Morale+4);
            MainStory.ApplyFlags(sim,e.Reply==1?"echo_voice":"echo_silence");
        }
        if(e.Chapter==4)
        {
            sim.Mech.ResearchExtra+=ArchiveBonus(e);
            sim.Morale=Math.Min(100,sim.Morale+CrewBonus(e));
        }
        if(!archive)sim.Morale=Math.Min(100,sim.Morale+8);
        string decision=archive?"archive":"crew";
        MainStory.ApplyFlags(sim,$"echo_{e.Chapter}_{decision}");
        e.Decisions.Add(decision);
        e.SystemId=-1;
        e.Node=0;
        e.Elapsed=0;
        e.Supplied=e.Extra=e.SeekExtra=false;
        Career.Add(sim,"echo_cases");
        return true;
    }
    public static string Key(EchoState e)=>e.Tuning?"E_TUNE":e.Comparing?"E_COMPARE":e.Answering?"E_ANSWER":
        e.SeekExtra?"E_OPTION":e.Returning?"E_HOME":e.Active?Instructions[e.Chapter][e.Node]:"E_TITLE";
}
