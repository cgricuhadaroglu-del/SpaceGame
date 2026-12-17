using System.Numerics;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.World;

namespace SpaceNext;

// Samples one instant, in ship cells. The roster keeps every destination,
// wait time and collision coordinate. Presentation never writes to a worker.
internal static class DeckLife
{
    internal readonly record struct Pose(Vector2 Position, float? Facing = null,
        float Pad = 0, float Signal = 0, int Partner = -1, bool Hidden = false);

    static bool Idle(CrewAgent a) => a.Task == 0 && a.Carry == 0 && a.Path == null;
    static bool Moving(CrewAgent a) => a.Wait <= 0 && a.Path != null && a.PathAt < a.Path.Count;
    static float Fade(float t)
    {
        float p = Math.Clamp(t,0,1);
        return p*p*(3-2*p);
    }
    static float Window(float x, float start, float end, float ramp) =>
        Fade((x-start)/ramp)*Fade((end-x)/ramp);

    // Do not lift a load through a wall when the path still has a turn.
    // Source and destination animate in separate windows. Only the approaching
    // courier can stage stock. A departing courier retracts the empty carriage.
    internal static float TrayReach(CrewAgent a, bool returning)
    {
        if (returning) return a.Carry != 0 ? Math.Clamp(a.Wait / .15f, 0, 1) : 0;
        if (!Moving(a) || a.PathAt + 1 != a.Path!.Count) return 0;
        return 1 - Fade((Vector2.Distance(a.Pos,a.Dest) - .04f) / 1.66f);
    }

    // Shared by the tactical plan, crew shadows and the final cargo pass.
    internal static bool Aboard(Ship ship,Vector2 p)
    {
        int x=(int)MathF.Floor(p.X),y=(int)MathF.Floor(p.Y);
        return !ship.Destroyed && (ship.Cells?.IsAlive(x,y) ??
            ((uint)x<ship.Design.Hull.Width && (uint)y<ship.Design.Hull.Height &&
                ship.Design.Hull.CellAt(x,y)!='.'));
    }

    internal static (float Open,bool Alert) DoorReading(Ship ship,Doors.Site door)
    {
        if(ship.Destroyed || ship.Disabled)return (0,true);
        bool Trouble(int part) => part>=0 && (!ship.IsPartAlive(part) ||
            ship.CrewLog?.Fire is {} f && part<f.Length && f[part]>0);
        bool alert=Trouble(door.Pa) || Trouble(door.Pb);
        var mid=door.Mid;
        if(!alert && ship.CrewLog?.Holes is {} holes)
            foreach(var h in holes)
                if(Vector2.DistanceSquared(h,mid)<1.6f && Aboard(ship,h)){alert=true;break;}
        float opening=0;
        if(ship.Agents is {} agents)
            foreach(var a in agents)
            {
                if(!Moving(a))continue;
                var dist=Vector2.DistanceSquared(a.Pos,mid);
                if(dist>=.72f*.72f || !Aboard(ship,a.Pos))continue;
                opening=Math.Max(opening,Math.Clamp((.72f-MathF.Sqrt(dist))/.42f,0,1));
                if(opening>=1)break;
            }
        return (opening,alert);
    }

    // The side step is only allowed along open aisles, never in a hatch
    // throat, a room or a loading bay. Opposing crew both keep right.
    static Vector2 Pass(Ship ship, Doors.Map deck, int index, CrewAgent a)
    {
        if (!Moving(a) || a.Facing.LengthSquared() < .5f) return a.Pos;
        var dir = Vector2.Normalize(a.Facing);
        if (MathF.Min(MathF.Abs(dir.X),MathF.Abs(dir.Y)) > .06f) return a.Pos;
        var agents = ship.Agents!;
        float blend = 0;
        for (int j=0;j<agents.Count;j++)
        {
            if (index==j) continue;
            var b=agents[j];
            if (!Moving(b) || Vector2.Dot(dir,b.Facing) > -.85f) continue;
            var delta = b.Pos-a.Pos;
            if (MathF.Abs(dir.X*delta.Y-dir.Y*delta.X) > .28f) continue;
            var r = delta.LengthSquared();
            if (r>=1.44f) continue;
            int x=(int)MathF.Floor(b.Pos.X), y=(int)MathF.Floor(b.Pos.Y);
            if (!deck.Walkable(x,y) || ship.Cells?.IsAlive(x,y)==false) continue;
            int other=deck.Owner[x,y];
            if (other<0 || !Logistics.IsCorridor(ship.Design.Parts[other].Def) || !ship.IsPartAlive(other)) continue;
            blend = MathF.Max(blend,Fade((1.2f-MathF.Sqrt(r))/.85f));
        }
        if (blend<=0) return a.Pos;
        // Keep at least one shoulder's width on the far side of the lane.
        var right = new Vector2(-dir.Y,dir.X);
        var aligned = Vector2.Dot(right,a.Pos);
        float space = MathF.Floor(aligned)+.708f-aligned;
        return a.Pos + right*(Math.Clamp(space,0,.205f)*blend);
    }

    // The routing point is the room center. At a shared workbench give each
    // technician a place at the rim, with both drivers aimed at one fitting.
    internal static Pose AtBench(Ship ship,int index,Pose pose,float bearing,float reach)
    {
        var crew=ship.Agents!;
        var a=crew[index];
        if (pose.Hidden || a.Task!=3 || a.Wait<=0 || a.Path!=null ||
            (uint)a.Part>=ship.Design.Parts.Count || !ship.IsPartAlive(a.Part) ||
            ArmorState.Broken(ship.Cells,a.Part)) return pose;
        var part=ship.Design.Parts[a.Part];
        if (part.W<2 || part.H<2 || (a.Pos-part.CellCenter).LengthSquared()>.01f) return pose;
        int total=0, slot=0;
        for(int j=0;j<crew.Count;j++)
        {
            var o=crew[j];
            if(o.Part!=a.Part || o.Task!=3 || o.Path!=null || o.Wait<=0 ||
               (o.Pos-part.CellCenter).LengthSquared()>.01f) continue;
            ++total;
            if(j<index) ++slot;
        }
        var aim=new Vector2(MathF.Cos(bearing),MathF.Sin(bearing));
        if(total<=1) return pose with { Facing=bearing };
        var target=part.CellCenter+reach*aim;
        // Back the hands off along an arc about the socket. Both ends stay
        // within the 2x2 mounting, even at a quarter turn.
        int row=slot/3, count=Math.Min(3,total-3*row);
        float step=count==2?1.22f:1.08f;
        float angle=bearing+(slot%3-(count-1)*.5f)*step;
        float radius=reach+.41f*row;
        var pos=target-radius*new Vector2(MathF.Cos(angle),MathF.Sin(angle));
        pos=part.CellCenter+Vector2.Clamp(pos-part.CellCenter,new(-.67f),new(.67f));
        return pose with { Position=pos, Facing=MathF.Atan2(target.Y-pos.Y,target.X-pos.X) };
    }

    // Roster.FinishWork clears the task for one fixed step between two
    // cycles. Keep only the visual offset, never the tool or an old job.
    internal sealed class BenchSeat
    {
        Vector2 offset;
        float? facing;
        float touched=float.NegativeInfinity;
        int room=-1;
        internal Pose Read(Ship ship,CrewAgent worker,Pose pose,float time)
        {
            var delta=pose.Position-worker.Pos;
            if(worker.Task==3 && worker.Path==null && worker.Wait>0 && pose.Facing!=null &&
               delta.LengthSquared()>.002f && !pose.Hidden)
            {
                offset=delta;
                touched=time;
                facing=pose.Facing;
                room=worker.Part;
                return pose;
            }
            float elapsed=time-touched;
            if (pose.Hidden || elapsed<0 || elapsed>=.23f || ship.Disabled || ship.Destroyed ||
                worker.Carry!=0 || worker.Task is not (0 or 3) ||
                (worker.Task==3 && worker.Part!=room) || (uint)room>=ship.Design.Parts.Count ||
                !ship.IsPartAlive(room) || ArmorState.Broken(ship.Cells,room) ||
                (worker.Pos-ship.Design.Parts[room].CellCenter).LengthSquared()>.04f)
            {
                room=-1;
                return pose;
            }
            float scale=1-Fade((elapsed-.07f)/.16f);
            return pose with {Position=pose.Position+offset*scale,Facing=elapsed<.12f?facing:pose.Facing};
        }
    }

    internal static Pose Sample(Ship ship, int index, float time)
    {
        var agents=ship.Agents!;
        var a=agents[index];
        int x=(int)MathF.Floor(a.Pos.X), y=(int)MathF.Floor(a.Pos.Y);
        if (!Aboard(ship,a.Pos))
            return new(a.Pos,Hidden:true);
        var deck=Doors.For(ship.Design);
        if (!deck.Walkable(x,y) || ship.Disabled) return new(a.Pos);
        int room=deck.Owner[x,y];
        if (room<0 || !ship.IsPartAlive(room)) return new(a.Pos);
        var part=ship.Design.Parts[room];
        if (Logistics.IsCorridor(part.Def)) return new(Pass(ship,deck,index,a));
        if (!Idle(a) || ArmorState.Broken(ship.Cells,room) ||
            (!Logistics.IsQuarters(part.Def) && part.Def.Category!=PartCategory.Bridge) ||
            (ship.CrewLog?.Fire is {} fire && room<fire.Length && fire[room]>0)) return new(a.Pos);

        // A pair shares a brief glance in a common room. The two check their
        // wrist displays at different times. A new order interrupts immediately.
        int peer=-1;
        float best=3.24f;
        for(int j=0;j<agents.Count;j++)
        {
            if (j==index || !Idle(agents[j])) continue;
            var b=agents[j].Pos;
            int bx=(int)MathF.Floor(b.X), by=(int)MathF.Floor(b.Y);
            if (!deck.Walkable(bx,by) || deck.Owner[bx,by]!=room || ship.Cells?.IsAlive(bx,by)==false) continue;
            float d=Vector2.DistanceSquared(a.Pos,b);
            if (d<.25f || d>=best) continue;
            best=d;
            peer=j;
        }
        float phase=(time+(room%13)*.791f)%8.6f;
        var target=part.CellCenter-a.Pos;
        float settle=target.LengthSquared()<.015f ? 0 : MathF.Atan2(target.Y,target.X);
        float heading=settle;
        if (peer>=0)
        {
            var to=agents[peer].Pos-a.Pos;
            float turn=MathF.IEEERemainder(MathF.Atan2(to.Y,to.X)-settle,MathF.Tau);
            heading+=turn*Window(phase,.45f,4.8f,.72f);
        }
        float wrist=(phase+(index%4)*2.17f)%8.6f;
        float pad=Window(wrist,4.95f,8.05f,.54f);
        float signal=Window(wrist,5.52f,7.65f,.23f)*(.78f+.22f*MathF.Cos(wrist*8));
        return new(a.Pos,heading+.13f*pad,pad,signal,peer);
    }
}
