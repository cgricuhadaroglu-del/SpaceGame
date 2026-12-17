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
    // Only an explicit series selects these tiles. Ship names and part lists
    // remain editable and older saved ships retain their original rendering.
    static string? Series(ShipDesign d)=>d.Blueprint.Deck?.Finish ?? d.Hull.DraftDeck?.Finish;
    static bool HasFleetArt(ShipDesign d)=>HasFleetArt(Series(d)) || RaiderModel(d);
    static bool HasFleetArt(string? finish)=>finish is
        "poyraz" or "kestrel" or "grab" or "spindle" or "cinder" or "halo" or "dart"
        or "loom" or "whale" or "skate" or "crescent" or "fork";

    static string FleetCorner(char cell)=>CellShapes.Family(cell) switch
    {
        0 => "pr_chine", 1 => "pr_tri", 2 => "pr_bevel", 3 => "pr_round",
        _ => throw new ArgumentException("Expected a shaped cell")
    };

    // The finish survives a refit. Newly installed standard equipment still
    // uses its own catalog tile and footprint.
    static string FleetPart(PartDef def)
    {
        var id=def.Id;
        return id switch
        {
            "armor_wedge" => "pr_chine",
            "armor_round" => "pr_round",
            "armor_tri" => "pr_tri",
            "armor_bevel" => "pr_bevel",
            "mining_laser" or "point_defense" or "refinery" or "fabricator" or "repair_bay" => "pr_"+id,
            "armor_plate" or "corridor" or "cannon" or "laser" or "engine_medium" or "engine_small"
                or "bridge" or "reactor_small" or "shield_generator" or "scanner" or "missile_magazine"
                or "quarters" or "cargo_bay" => "pr_"+id,
            _ => ModuleArt197(def,null)
        };
    }

    static void FleetWeapon(CanvasItem layer,PlacedPart p,Vector2 center,float u,Color tint,
                            float recoil=0,float charge=.65f)
    {
        string? overlay=p.Def.Id switch
        {
            "cannon" or "flak_cannon"=>"pr_barrel","laser"=>"pr_emitter","mining_laser"=>"pr_drill_light",_=>null
        };
        if(overlay==null)return;
        bool laser=overlay!="pr_barrel";
        var size=new Vector2(p.Def.Width,p.Def.Height)*u;
        float a=Mathf.DegToRad(p.Rot);
        if(!laser)center-=Vector2.FromAngle(a)*(.12f*u*recoil);
        Mount197(layer,overlay,new Rect2(center-size*.5f,size),a,
                 laser?new Color(tint,tint.A*charge):tint);
    }

    // Keep the frame around the exact same opening as the crew pathfinder.
    static void FleetWalls(CanvasItem layer,ShipDesign d,Vector2 origin,float u,Ship? ship=null)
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
    static void FleetHull(CanvasItem layer,ShipDesign d,Vector2 origin,float u,float fade,Ship? ship,bool preview=false)
    {
        var hull=d.Hull;
        var map=Doors.For(d);
        string? series=Series(d);
        bool original=series=="poyraz";
        bool raider=ship==null ? RaiderModel(d) : RaiderHull(ship);
        var light=ship==null && !preview?new Color(.76f,.76f,.76f):Colors.White;
        for(int y=0;y<hull.Height;y++)
        for(int x=0;x<hull.Width;x++)
        {
            if(hull.CellAt(x,y)!='#' || ship?.Cells?.IsAlive(x,y)==false)continue;
            int i=map.Owner[x,y];
            if(raider && (i<0 && d.Blueprint.Shape==null || i>=0 && d.Parts[i].Def.Category==PartCategory.Armor && ship?.IsPartAlive(i)!=false))
            {
                var edge=new Rect2(origin+new Vector2(x,y)*u,Vector2.One*u);
                for(int side=0;side<4;side++)
                    if(!CustomHull.Joined(hull.Layout,x,y,side))
                        Mount197(layer,"raider_rim",edge,side*Mathf.Pi*.5f,new Color(light,fade));
            }
            if(i<0 || ship?.IsPartAlive(i)==false)continue;
            var p=d.Parts[i];
            var id=p.Def.Id;
            if(raider && p.Def.Category==PartCategory.Armor)continue;
            if(!original && id is "cargo_bay" or "shield_generator")continue;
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
            if(raider && id=="corridor")key="raider_plate";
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
                "quarters"=>series switch
                {
                    "poyraz"=>"pr_fairing",
                    "skate" or "dart" or "kestrel"=>"pr_aero",
                    _=>"pr_cabin"
                },
                "refinery"=>"pr_foundry",
                "repair_bay"=>"pr_rescue",
                "fabricator"=>"pr_mill",
                "cargo_bay" when !original=>"pr_freight",
                "shield_generator" when !original=>"pr_coil",
                _=>null
            };
            if(raider)roof=RaiderRoof(p.Def)??roof;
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
            var scale=p.CY>hull.Height*.5f && roof is "pr_fairing" or "pr_aero"?new Vector2(1,-1):Vector2.One;
            layer.DrawSetTransform(origin+new Vector2(p.CX,p.CY)*u,Mathf.DegToRad(p.Rot),scale);
            FitGrid(layer,GridTexture(roof),new Rect2(-size*.5f,size),shade);
            layer.DrawSetTransform(Vector2.Zero,0,Vector2.One);
        }
    }
}
