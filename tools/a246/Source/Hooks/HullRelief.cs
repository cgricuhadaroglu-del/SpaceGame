using System.Runtime.CompilerServices;
using Godot;
using Uzay.Game;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;

namespace SpaceNext;

public static partial class Hooks
{
    // Each fitting is a single, pre-authored assembly. A rail can occupy at
    // most three adjacent full plates. No fitting crosses a tip or an open bay.
    readonly record struct RailSeat(string Art, int X, int Y, int Span, bool Vertical);

    // Share the immutable layout across vessels of a class. The cache owns no
    // ship, image or view, and discards old plans when a design is replaced.
    static readonly ConditionalWeakTable<ShipDesign,RailSeat[]> hullSeats = new();

    // A captured ship may acquire a shipyard finish without changing its
    // design. Reserve inlaid tiles before seating continuous hardware, never
    // by testing the current hull HP or hiding half a fitting after a hit.
    static readonly ConditionalWeakTable<ShipDesign,RailSeat[]> foundrySeats = new();

    static RailSeat[] PlanSeats(ShipDesign design,bool inlaid)
    {
        var hull=design.Hull;
        var owners=Doors.For(design).Owner;
        var free=new bool[hull.Width,hull.Height];
        for(int y=0;y<hull.Height;y++)
        for(int x=0;x<hull.Width;x++)
        {
            int index=owners[x,y];
            if(index<0 || hull.CellAt(x,y)!='#')continue;
            var part=design.Parts[index];
            var def=part.Def;
            if(def.Shape!=null || (def.Category!=PartCategory.Armor && def.Id!="corridor"))continue;
            if(inlaid && KeelInlay(design,part))continue;
            // Free placement can register ownership by the cell centre alone.
            // Only use cells fully supported by their actual part rectangle.
            var r=part.Rect;
            free[x,y]=r.X<=x && r.Y<=y && r.Right>=x+1 && r.Bottom>=y+1;
        }
        var seats=new List<RailSeat>();
        bool Ready(int x,int y)=>x<hull.Width && y<hull.Height && free[x,y];
        for(int y=0;y<hull.Height;y++)
        for(int x=0;x<hull.Width;x++)
        {
            if(!free[x,y])continue;
            int row=Math.Min(y,hull.Height-y-1);
            int pattern=x*7+row*11;
            bool vertical=!Ready(x+1,y) && Ready(x,y+1) && Ready(x,y+2);
            int across=vertical?0:1, down=vertical?1:0;
            int n=1;
            while(n<3 && Ready(x+n*across,y+n*down))n++;
            // Leave some single plates bare. Long runs alternate matte
            // fairings and exposed pipework, with clearance between groups.
            if(n==1 && pattern%5>2)continue;
            string art=n switch
            {
                3 when pattern%5 is 1 or 3=>"pr_cowl_spar",
                3 when pattern%3==0=>"pr_forge_belt",
                3=>vertical || pattern%2==0 ? "pr_relief_spine":"pr_relief_strake",
                2 when pattern%5 is 0 or 2=>"pr_cowl_intake",
                2 when pattern%3==1=>"pr_forge_vent",
                2=>pattern%2==0 ? "pr_relief_vent":"pr_relief_clamp",
                1 when pattern%5==2=>"pr_cowl_service",
                _=>pattern%5==0 ? "pr_relief_socket":"pr_relief_tab"
            };
            seats.Add(new(art,x,y,n,vertical));
            for(int i=0;i<n;i++)free[x+i*across,y+i*down]=false;
        }
        return seats.ToArray();
    }

    // Called between the base material and the player's paint in all three
    // views. Damage can remove one support without retiling any other fitting.
    static void HullRelief(CanvasItem layer,ShipDesign d,Vector2 origin,float unit,
                           float cover,Ship? ship=null)
    {
        if(cover<=.52f || layer is ShipView view && CompactView(view))return;
        float pitch=unit*layer.GetGlobalTransformWithCanvas().X.Length();
        if(pitch<=8)return;
        float fade=Mathf.SmoothStep(.52f,1f,cover)*Mathf.SmoothStep(8,16,pitch);
        var yard=FleetYard(d,ship);
        var tint=yard==null?Colors.White:Colors.White.Lerp(yard.Edge,.64f);
        var owners=Doors.For(d).Owner;
        var seats=yard==null
            ? hullSeats.GetValue(d,static design=>PlanSeats(design,false))
            : foundrySeats.GetValue(d,static design=>PlanSeats(design,true));
        foreach(var seat in seats)
        {
            if(seat.Span==1 && pitch<13)continue;
            float strength=1;
            if(ship!=null)
            {
                for(int i=0;i<seat.Span;i++)
                {
                    int x=seat.X+(seat.Vertical?0:i),y=seat.Y+(seat.Vertical?i:0);
                    int part=owners[x,y];
                    if(!ship.IsPartAlive(part) || ArmorState.Broken(ship.Cells,part))
                    {
                        strength=0;
                        break;
                    }
                    int stage=Math.Max(ArmorState.Cell(ship.Cells,y*d.Hull.Width+x),ArmorState.Part(ship,part));
                    strength=Math.Min(strength,stage switch { 1=>.86f, 2=>.53f, 3=>.22f, _=>1f });
                }
                if(strength<=0)continue;
            }
            var color=new Color(tint,fade*strength*(yard==null?.36f:.28f));
            var size=new Vector2(seat.Span,1)*unit;
            var start=origin+new Vector2(seat.X,seat.Y)*unit;
            if(seat.Vertical)
            {
                var center=start+new Vector2(.5f,seat.Span*.5f)*unit;
                Mount197(layer,seat.Art,new Rect2(center-size*.5f,size),Mathf.Pi*.5f,color);
            }
            else layer.DrawTextureRect(GridTexture(seat.Art),new Rect2(start,size),false,color);
        }
    }
}
