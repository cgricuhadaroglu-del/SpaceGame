using System.Runtime.CompilerServices;
using Godot;
using Uzay.Game;
using Uzay.Sim;
using Uzay.Sim.Flight;
using Uzay.Sim.World;

namespace SpaceNext;

public static partial class Hooks
{
    // One access panel per machine even when several engineers share the job.
    // Keep the last pose only long enough for the carriage to return home.
    sealed class ServicePort
    {
        public int Part;
        public float Angle, Start, Last, Wait, InitialHp;
        public bool Staffed;
    }
    sealed class RepairDeck
    {
        public readonly List<ServicePort> Ports = new(Roster.MaxPerShip);
    }
    static readonly ConditionalWeakTable<Ship,RepairDeck> serviceDecks = new();

    static bool Serviceable(Ship ship, int part) =>
        (uint)part < ship.Design.Parts.Count && ship.IsPartAlive(part) &&
        ship.Design.Parts[part].Def.Shape == null && !ArmorState.Broken(ship.Cells,part) &&
        ship.CrewLog is {} crew && (uint)part < crew.Fire.Length && crew.Fire[part] <= 0;

    static readonly ConditionalWeakTable<CrewAgent,DeckLife.BenchSeat> seats210 = new();
    static DeckLife.Pose BenchFrame(Ship ship,int index,DeckLife.Pose pose,float now)
    {
        var worker=ship.Agents![index];
        var at=AlignBench(ship,index,pose);
        if(worker.Task==3)
            return seats210.GetOrCreateValue(worker).Read(ship,worker,at,now);
        return seats210.TryGetValue(worker,out var seat)?seat.Read(ship,worker,at,now):at;
    }

    static DeckLife.Pose AlignBench(Ship ship,int index,DeckLife.Pose pose)
    {
        var a=ship.Agents![index];
        if(a.Task!=3 || a.Wait<=0 || a.Path!=null || (uint)a.Part>=ship.Design.Parts.Count)
            return pose;
        var p=ship.Design.Parts[a.Part];
        if (ship.CrewLog?.Fire is {} fire && a.Part<fire.Length && fire[a.Part]>0)
            return DeckLife.AtBench(ship,index,pose,FireHeading(p,a.Part),Mathf.Min(Mathf.Max(p.W,p.H)*.32f,.74f));
        if(serviceDecks.TryGetValue(ship,out var deck))
            foreach(var port in deck.Ports)
                if(port.Part==a.Part && port.Staffed)
                    return DeckLife.AtBench(ship,index,pose,port.Angle,.56f);
        return pose;
    }

    static void Maintenance210(Ship ship, CanvasItem layer, bool detail)
    {
        if (ship.Disabled || ship.Destroyed || ship.Agents is not { Count: > 0 } agents)
        {
            serviceDecks.Remove(ship);
            return;
        }
        float now = MachineTime;
        serviceDecks.TryGetValue(ship,out var deck);
        if (deck != null)
        {
            for (int n = deck.Ports.Count-1; n >= 0; n--)
            {
                var port = deck.Ports[n];
                if (now < port.Last || now - port.Last > .54f || !Serviceable(ship,port.Part))
                    deck.Ports.RemoveAt(n);
                else port.Staffed = false;
            }
        }

        foreach (var a in agents)
        {
            int i = a.Part;
            if (a.Task != 3 || a.Wait <= 0 || a.Path != null || !Serviceable(ship,i)) continue;
            var module = ship.Design.Parts[i];
            if ((a.Pos - module.CellCenter).LengthSquared() > .01f || ship.PartHp[i] >= module.Def.Hp) continue;
            deck ??= serviceDecks.GetOrCreateValue(ship);
            ServicePort? port = null;
            foreach (var open in deck.Ports)
                if (open.Part == i) { port = open; break; }
            if (port == null)
            {
                if (deck.Ports.Count >= Roster.MaxPerShip) continue;
                // Same cardinal orientation and reach as the engineer's driver.
                float turn = Mathf.Pi * .5f;
                float angle = Mathf.Round(Mathf.Atan2(a.Facing.Y,a.Facing.X) / turn) * turn;
                port = new() { Part=i, Angle=angle, Start=now, InitialHp=ship.PartHp[i] };
                deck.Ports.Add(port);
            }
            if (port.Staffed) continue;
            port.Staffed = true;
            port.Wait = a.Wait;
            port.Last = now;
        }

        if (deck == null) return;
        bool full = detail && Settings.VfxScale >= .45f && !crowd;
        foreach (var p in deck.Ports)
        {
            var module = ship.Design.Parts[p.Part];
            var at = Units.ToPixels(ship.Design.CellToLocal(module.CellCenter));
            float angle = p.Angle;
            bool horizontal = Mathf.Abs(Mathf.Cos(angle)) > .5f;
            float length = horizontal ? module.W : module.H;
            float width = horizontal ? module.H : module.W;
            bool wide = width >= 2 && length >= 2;
            float reach = length < 2 ? .32f : .56f;
            float scale = length < 2 ? .34f : .68f;
            var port = at + Vector2.FromAngle(angle) * (reach * DeckUnit);

            // A brief dwell bridges adjacent work cycles without double opening.
            // All motion is measured in simulation seconds, including the close.
            float elapsed = now - p.Last;
            float close = Mathf.SmoothStep(.085f,.43f,elapsed);
            float open = Mathf.SmoothStep(0,.22f,now - p.Start) * (1-close);
            float opacity = 1 - Mathf.SmoothStep(.4f,.54f,elapsed);
            float health = ship.PartHp[p.Part];
            float restored = Mathf.Clamp((health-p.InitialHp) / Math.Max(.001f,module.Def.Hp-p.InitialHp),0,1);
            float phase = (1 - Mathf.Clamp(p.Wait/Roster.WorkTime,0,1)) * Mathf.Tau;
            float stroke = .5f - .5f * Mathf.Cos(phase*2);
            var axis = Vector2.FromAngle(angle + Mathf.Pi*.5f);
            float travel = wide ? .88f : .18f;
            float u = scale * DeckUnit;
            var metal = new Color(Colors.White,opacity);
            var status = new Color("ff9544").Lerp(new Color("59ffd2"),restored);
            Mount197(layer,"pr_fix_socket",DeckSprite(port,u),angle,metal);
            if (full && wide)
            {
                var tray = port - axis*(u*(.31f+.58f*open));
                Mount197(layer,"pr_fix_tray",DeckSprite(tray,.83f*u),angle,new Color(Colors.White,open));
                var fuse = tray + axis*(u*.31f*stroke);
                Mount197(layer,"pr_fix_relay",DeckSprite(fuse,.47f*u),angle,new Color(Colors.White,open));
            }
            if (open > 0)
            {
                var jaw = port + axis*(u*(.12f-stroke*.24f));
                Mount197(layer,"pr_fix_clamp",DeckSprite(jaw,u*.84f),angle,new Color(status,open));
                if (p.Staffed && full && ship.PowerRatio > 0 && open > .5f)
                {
                    float weld = Soften(.22f+.42f*stroke);
                    Place(layer,"glow",14,DeckSprite(jaw,u*1.38f),new Color(.4f,.84f,1,weld));
                    Mount197(layer,"pr_fix_swarf",DeckSprite(jaw,u*(.9f+.32f*stroke)),
                             angle,new Color(Colors.White,weld));
                }
            }
            var lid = port + axis*(u*travel*open);
            Mount197(layer,"pr_fix_lid",DeckSprite(lid,u),angle,
                     new Color(Colors.White,opacity * (wide ? 1 : 1-open)));
        }
    }
}
