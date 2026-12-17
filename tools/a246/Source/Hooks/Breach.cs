using System.Runtime.CompilerServices;
using Godot;
using Uzay.Game;
using Uzay.Sim;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;

namespace SpaceNext;

public static partial class Hooks
{
    // Cell-local afterheat. The fixed-size bank exists only on struck ships.
    // A second impact on a hot face reheats it without duplicating the scar.
    readonly record struct HotPlate(int Cell, int Part, int Edge, int Direction, double Time, bool Beam);
    sealed class BreachBank
    {
        internal readonly HotPlate[] Local = new HotPlate[12];
        internal int Count;
        HullCells? surface;

        // RepairAll removes the old grid. Even if the ship takes another
        // hit off camera, heat from its previous plating cannot reappear.
        internal void Bind(Ship ship)
        {
            if(ReferenceEquals(surface,ship.Cells))return;
            surface=ship.Cells;
            Count=0;
        }

        internal void Warm(HotPlate p)
        {
            int oldest=0;
            for(int n=0;n<Count;n++)
            {
                var other=Local[n];
                if(other.Cell==p.Cell && other.Edge==p.Edge)
                {
                    Local[n]=p;
                    return;
                }
                if(other.Time<Local[oldest].Time)oldest=n;
            }
            Local[Count<Local.Length ? Count++ : oldest]=p;
        }
    }
    static readonly ConditionalWeakTable<Ship,BreachBank> hotPlates=new();

    static int BreachFace(float dx,float dy) =>
        Math.Abs(dx)>Math.Abs(dy) ? (dx>0 ? 1:3) : (dy>0 ? 2:0);

    static bool MissingFace(HullCells cells,int x,int y,int face) =>
        cells.IsLost(x+(face==1?1:face==3?-1:0),y+(face==0?-1:face==2?1:0));

    static int BreachDirection(Ship ship,int x,int y)
    {
        var hull=ship.Design.Hull;
        // An exposed void overrules a glancing shot on the old surface.
        if(ship.Cells is {} cells && cells.Alive<cells.D.Count)
            for(int face=0;face<4;++face)
                if(MissingFace(cells,x,y,face) && CustomHull.Joined(hull.Layout,x,y,face))
                    return face;
        // Reconstructed ships and old saves have no incoming event. Orient
        // towards the closest exterior side, independent of camera and time.
        return BreachFace((x+.5f)/hull.Width-.5f,(y+.5f)/hull.Height-.5f);
    }

    static void BreachEvent(Simulation sim,Ship? ship,CombatEvent e)
    {
        if(ship==null || ship.Destroyed ||
           e.Kind is not (CombatEventKind.Hit or CombatEventKind.HullBreak or CombatEventKind.PartDestroyed))return;
        var d=ship.Design;
        var grid=ship.Cells;
        int width=d.Hull.Width;
        var impact=d.LocalToCell(FlightModel.Rotate(e.Position-ship.Position,-ship.Angle));
        int x=(int)MathF.Floor(impact.X),y=(int)MathF.Floor(impact.Y);
        bool beam=e.Type==DamageType.Energy;
        void Warm(HotPlate p)
        {
            var bank=hotPlates.GetOrCreateValue(ship);
            bank.Bind(ship);
            bank.Warm(p);
        }
        double time=sim.Clock.SimSeconds;
        if(e.Kind==CombatEventKind.HullBreak)
        {
            if(grid==null || !grid.IsLost(x,y))return;
            for(int s=0;s<4;++s)
            {
                int nx=x+(s==1?-1:s==3?1:0),ny=y+(s==0?1:s==2?-1:0);
                if(!grid.IsAlive(nx,ny) || d.Hull.CellAt(nx,ny)!='#' ||
                   !CustomHull.Joined(d.Hull.Layout,nx,ny,s))continue;
                Warm(new(ny*width+nx,-1,s,s,time,beam));
            }
            return;
        }

        int k=grid?.IsAlive(x,y)==true ? y*width+x:-1;
        int part=e.PartIndex;
        if(k<0 || ArmorState.Cell(grid,k)==0)
        {
            if((uint)part>=d.Parts.Count || ArmorState.Part(ship,part)==0)return;
            k=ArmorState.Site(ship,part);
            if(k<0)return;
            x=k%width;
            y=k/width;
        }
        else part=-1;
        // Use the actual contact relative to this cell, never an assumed
        // projectile velocity. A centred impact has no preferred corner.
        float dx=impact.X-x-.5f,dy=impact.Y-y-.5f;
        int turn=dx*dx+dy*dy>.015f ? BreachFace(dx,dy) : BreachDirection(ship,x,y);
        Warm(new(k,part,-1,turn,time,beam));
    }

    static void BreachLights(ShipView view,CanvasItem lamps,Ship ship)
    {
        if(!hotPlates.TryGetValue(ship,out var bank))return;
        bank.Bind(ship);
        if(bank.Count==0 || InteriorRoof(view)<.75f || (scene??Session.Sim) is not {} sim)return;
        double now=sim.Clock.SimSeconds+sim.Clock.Alpha*SimClock.StepSeconds;
        var hull=ship.Design.Hull;
        var grid=ship.Cells;
        const float u=Units.PixelsPerUnit;
        var origin=Units.ToPixels(ship.Design.CellToLocal(default));
        int keep=0;
        for(int n=0;n<bank.Count;++n)
        {
            var p=bank.Local[n];
            float t=(float)(now-p.Time)/(p.Beam?2.75f:1.92f);
            if(t<0 || t>=1)continue;
            int x=p.Cell%hull.Width,y=p.Cell/hull.Width;
            if(grid!=null && !grid.IsAlive(x,y))continue;
            if(p.Edge>=0)
            {
                if(grid==null || !MissingFace(grid,x,y,p.Edge))continue;
            }
            else if(p.Part>=0)
            {
                if(ArmorState.Part(ship,p.Part)==0 || ArmorState.Site(ship,p.Part)!=p.Cell)continue;
            }
            else if(ArmorState.Cell(grid,p.Cell)==0)continue;
            bank.Local[keep++]=p;
            float energy=(1-t)*(1-t);
            var hue=new Color(.99f,.20f,.06f).Lerp(p.Beam ? new Color(.77f,.98f,1f) :
                new Color(1f,.85f,.42f),energy);
            var box=ScarBox(hull.CellAt(x,y),x,y,origin,u);
            Mount197(lamps,p.Edge>=0?"pr_breach_stitch":"pr_breach_heat",box,
                p.Direction*Mathf.Pi*.5f,new Color(hue,Soften(energy*.94f)));
        }
        bank.Count=keep;
    }
}
