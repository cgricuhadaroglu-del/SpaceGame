using Godot;
using Uzay.Game;
using Uzay.Sim;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;

namespace SpaceNext;

public static partial class Hooks
{
    static bool IsPilot(ShipDesign d) =>
        d.Blueprint.Deck?.Finish=="poyraz" || d.Hull.DraftDeck?.Finish=="poyraz";

    // The finish survives a refit. Newly installed standard equipment still
    // uses its own catalog tile and footprint.
    static string PilotPart(PartDef def)
    {
        var id=def.Id;
        return id switch
        {
            "armor_wedge" => "pr_chine",
            "armor_plate" or "corridor" or "cannon" or "laser" or "engine_medium" or "engine_small"
                or "bridge" or "reactor_small" or "shield_generator" or "scanner" or "missile_magazine"
                or "quarters" or "cargo_bay" => "pr_"+id,
            _ => ModuleArt197(def,null)
        };
    }

    static void PilotWeapon(CanvasItem layer,PlacedPart p,Vector2 center,float u,Color tint,
                            float recoil=0,float charge=.65f)
    {
        if(p.Def.Id is not ("cannon" or "laser"))return;
        bool laser=p.Def.Id=="laser";
        var size=new Vector2(p.Def.Width,p.Def.Height)*u;
        float a=Mathf.DegToRad(p.Rot);
        if(!laser)center-=Vector2.FromAngle(a)*(.12f*u*recoil);
        Mount197(layer,laser?"pr_emitter":"pr_barrel",new Rect2(center-size*.5f,size),a,
                 laser?new Color(tint,tint.A*charge):tint);
    }

    // Keep the frame around the exact same opening as the crew pathfinder.
    static void PilotWalls(CanvasItem layer,ShipDesign d,Vector2 origin,float u,Ship? ship=null)
    {
        var map=Doors.For(d);
        var hull=d.Hull;
        for(int y=0;y<hull.Height;y++)
        for(int x=0;x<hull.Width;x++)
        {
            int owner=map.Owner[x,y];
            if(owner<0 || !map.Room[owner] || ship?.Cells?.IsAlive(x,y)==false || ship?.IsPartAlive(owner)==false)continue;
            var area=new Rect2(origin+new Vector2(x,y)*u,new(u,u));
            for(int side=0;side<4;side++)
            {
                int a=x+(side==1?1:side==3?-1:0);
                int b=y+(side==2?1:side==0?-1:0);
                bool inside=(uint)a<hull.Width&&(uint)b<hull.Height;
                if(inside && map.Owner[a,b]==owner)continue;
                bool hatch=inside && Doors.Has(map,Bulkhead.Between(x,y,a,b,true));
                Mount197(layer,hatch?"pr_jamb":"pr_wall",area,side*Mathf.Pi*.5f,Colors.White);
            }
        }
    }

    // Roof fittings are anchored to the room under them. Moving the room,
    // rotating it or losing it in a fight moves or removes the fitting too.
    static void PilotHull(CanvasItem layer,ShipDesign d,Vector2 origin,float u,float fade,Ship? ship)
    {
        var hull=d.Hull;
        var map=Doors.For(d);
        var light=ship==null?new Color(.76f,.76f,.76f):Colors.White;
        for(int y=0;y<hull.Height;y++)
        for(int x=0;x<hull.Width;x++)
        {
            if(hull.CellAt(x,y)!='#' || ship?.Cells?.IsAlive(x,y)==false)continue;
            int i=map.Owner[x,y];
            if(i<0 || ship?.IsPartAlive(i)==false)continue;
            var p=d.Parts[i];
            var id=p.Def.Id;
            if(p.Def.IsGun || id is "engine_medium" or "engine_small" or "scanner" or "bridge" or "reactor_small" or "quarters")continue;
            if(id is not ("shield_generator" or "armor_plate" or "corridor" or "cargo_bay" or "missile_magazine"))continue;
            var cell=new Rect2(origin+new Vector2(x,y)*u,Vector2.One*u);
            float hp=ship==null?1f:Math.Clamp(ship.PartHp[i]/Math.Max(1,p.Def.Hp),0,1);
            var tone=new Color(light.Lerp(new Color("704b3f"),1-hp),fade);
            var local=new Vector2(x+.5f-p.CX,y+.5f-p.CY).Rotated(-Mathf.DegToRad(p.Rot));
            string key=id switch
            {
                "shield_generator" or "cargo_bay" => local.X<0?"pr_keel":"pr_radiator",
                "missile_magazine" => "pr_hatch",
                _=>"pr_skin"
            };
            Mount197(layer,key,cell,Mathf.DegToRad(p.Rot),tone);
            for(int side=0;side<4;side++)
                if(!CustomHull.Joined(hull.Layout,x,y,side))
                    Mount197(layer,"pr_edge",cell,side*Mathf.Pi*.5f,tone);
        }
        for(int i=0;i<d.Parts.Count;i++)
        {
            var p=d.Parts[i];
            string? roof=p.Def.Id switch
            {
                "bridge"=>"pr_canopy",
                "reactor_small"=>"pr_heat",
                "quarters"=>"pr_fairing",
                _=>null
            };
            if(roof==null||ship?.IsPartAlive(i)==false)continue;
            if(ship?.Cells is {} cells && cells.Alive!=cells.D.Count)
            {
                bool broken=false;
                foreach(int k in cells.D.PartCells[i])
                    if(cells.Hp[k]<=0){broken=true;break;}
                if(broken)continue;
            }
            var size=new Vector2(p.Def.Width,p.Def.Height)*u;
            float hp=ship==null?1f:Math.Clamp(ship.PartHp[i]/Math.Max(1,p.Def.Hp),0,1);
            var shade=new Color(light.Lerp(new Color("704b3f"),1-hp),fade);
            var scale=p.CY>hull.Height*.5f && roof=="pr_fairing"?new Vector2(1,-1):Vector2.One;
            layer.DrawSetTransform(origin+new Vector2(p.CX,p.CY)*u,Mathf.DegToRad(p.Rot),scale);
            FitGrid(layer,GridTexture(roof),new Rect2(-size*.5f,size),shade);
            layer.DrawSetTransform(Vector2.Zero,0,Vector2.One);
        }
    }
}
