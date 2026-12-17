using Godot;
using Uzay.Game;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim;
using Uzay.Sim.Combat;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using System.Runtime.CompilerServices;
namespace SpaceNext;

public static partial class Hooks
{
    static readonly string[] decals200=["coat","barpaint","cutpaint","slashpaint","wingpaint","twopaint","starpaint","trimpaint",
        "bendpaint","taperpaint","splitpaint","crestpaint"];
    static readonly Dictionary<(int,int,bool,char),ImageTexture> masks200=new();
    static ImageTexture Mask200(Mark p,char shape)
    {
        int motif=p.Layer==0?0:p.Motif;
        var key=(motif,p.Turn,p.Flip,shape);
        if(masks200.TryGetValue(key,out var tex))return tex;
        var art=GridTexture(decals200[motif]);
        if(!CellShapes.IsShaped(shape)&&p.Turn==0&&!p.Flip)return art;
        using var image=art.GetImage();
        if(p.Flip)image.FlipX();
        for(int k=0;k<p.Turn;k++)image.Rotate90(ClockDirection.Clockwise);
        if(!CellShapes.IsShaped(shape))return masks200[key]=ImageTexture.CreateFromImage(image);
        using var mask=Panel197(shape).GetImage();
        mask.Resize(64,64,Image.Interpolation.Nearest);
        using var cut=Image.CreateEmpty(64,64,false,Image.Format.Rgba8);
        cut.BlitRectMask(image,mask,new Rect2I(0,0,64,64),Vector2I.Zero);
        return masks200[key]=ImageTexture.CreateFromImage(cut);
    }
    static Color FromRGB200(int rgb)=>new((rgb>>16&255)/255f,(rgb>>8&255)/255f,(rgb&255)/255f);
    static int RGB200(Color c)=>(int)(c.ToRgba32()>>8);
    static void Exterior200(CanvasItem layer,ShipDesign d,Vector2 origin,float u,float fade,Ship? ship=null)
    {
        if(fade<=0)return;
        if(HasFleetArt(d)){FleetHull(layer,d,origin,u,fade,ship);return;}
        for(int i=0;i<d.Parts.Count;i++)
        {
            var p=d.Parts[i];
            var def=p.Def;
            if(def.Shape!=null||ship!=null&&(!ship.IsPartAlive(i)||ArmorState.Broken(ship.Cells,i)))continue;
            bool passage=Logistics.IsCorridor(def)||Logistics.IsDoor(def);
            string? key=passage?"plating":def.Category switch
            {
                PartCategory.Cargo=>"freightroof",
                PartCategory.Reactor=>"coreroof",
                PartCategory.Utility when !def.IsGun=>"roof",
                _=>null
            };
            if(key==null)continue;
            float strength=ship==null?1:Math.Clamp(ship.PartHp[i]/Math.Max(1,def.Hp),0,1);
            var raw=new Vector2(def.Width,def.Height)*u;
            var rect=new Rect2(origin+new Vector2(p.CX,p.CY)*u-raw*.5f,raw);
            var color=Logistics.IsQuarters(def)?new Color("c2dded"):Colors.White;
            layer.DrawSetTransform(rect.GetCenter(), Mathf.DegToRad(p.Rot), Vector2.One);
            DeckSquares(layer, GridTexture(key), new Rect2(-raw * .5f, raw),
                        new Color(color, fade * strength), unit: u);
            layer.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
        }
    }
    static void Paint200(CanvasItem layer,HullDef hull,DeckPlan? deck,Vector2 origin,float u,HullCells? cells=null,float exterior=0,Ship? ship=null)
    {
        if(deck?.Paint is not {Length:>0} paint)return;
        bool pilot=HasFleetArt(deck.Finish);
        if(pilot && exterior<=0)return;
        var owners=pilot && ship!=null ? Doors.For(ship.Design).Owner : null;
        for(int z=0;z<4;z++)foreach(var p in paint){
            if(p.Layer!=z||(uint)p.Motif>=decals200.Length||p.Turn is <0 or >3)continue;
            char shape=hull.CellAt(p.X,p.Y);
            if(shape=='.'||cells!=null&&!cells.IsAlive(p.X,p.Y))continue;
            if(owners!=null && owners[p.X,p.Y]>=0 && !ship!.IsPartAlive(owners[p.X,p.Y]))continue;
            var rect=new Rect2(origin+new Vector2(p.X,p.Y)*u,new(u,u));
            if(deck.Finish=="poyraz" && z==0 && p.Rgb==0xd74332 && shape=='#')
                Mount197(layer,"pr_band",rect,0,new Color(Colors.White,exterior));
            else if(pilot && deck.Finish!="poyraz" && z==1 && p.Motif==1 && shape=='#')
                Mount197(layer,"pr_stripe",rect,p.Turn*Mathf.Pi*.5f,new Color(FromRGB200(p.Rgb),exterior));
            else
                layer.DrawTextureRect(Mask200(p,shape),rect,false,new Color(FromRGB200(p.Rgb),
                    pilot?(z==0?.55f:.87f)*exterior:z==0?.21f+.31f*exterior:.48f+.37f*exterior));
        }
    }
    static string Good200(string id)=>id==Uzay.Sim.World.Ordnance.Case?L("AM_BOX"):TranslationServer.Translate("GOOD_"+id.ToUpperInvariant());
    static string Icon200(int kind)=>kind switch{1=>"shell",2=>"battery",3=>"rocket",4=>"warning",_=>"crate"};
    static void Door200(CanvasItem layer,Vector2 center,bool down,float u,Color tint,float open=0,bool alert=false)
    {
        DeckHatch.Draw(layer, center, down ? 0 : Mathf.Pi * .5f, u * DeckHatch.Width, open, alert, tint);
    }
    static void Walls200(CanvasItem layer,ShipDesign d,Vector2 origin,float u,bool seams,Vector2? walker=null,Ship? ship=null,bool showPassages=false)
    {
        var map=Doors.For(d);
        // Catalogue cutaways have no live ship. Keep the editor and the
        // tactical crew map unobstructed by the catalogue fittings.
        if (ship == null && !seams)
        {
            DeckFurniture228(layer,d,origin,u,null,true);
            if (layer is Control) DeckFittings(layer,d,origin,u);
        }
        if(seams)for(int y=0;y<d.Hull.Height;y++)for(int x=0;x<d.Hull.Width;x++){
            void Edge(bool down)
            {
                var b=new Bulkhead(x,y,down,true);
                if(!Doors.CanPlace(map,b))return;
                if(ship?.Cells is {} cells && (!cells.IsAlive(x,y) ||
                   !cells.IsAlive(x+(down?0:1),y+(down?1:0))))return;
                var start=origin+new Vector2(x+(down?0:1),y+(down?1:0))*u;
                var end=start+(down?Vector2.Right:Vector2.Down)*u;
                GridRuns.Strip(layer,start,end,new Color("081321"),u*.096f);
                GridRuns.Strip(layer,start,end,new Color("9aafc6"),u*.031f);
            }
            Edge(false);Edge(true);
        }
        foreach(var door in map.Sites)
        {
            if(ship?.Cells is {} cells && (!cells.IsAlive(door.Ax,door.Ay)||!cells.IsAlive(door.Bx,door.By)))continue;
            var center=origin+new Vector2(door.Mid.X,door.Mid.Y)*u;
            var edge=Bulkhead.Between(door.Ax,door.Ay,door.Bx,door.By,true);
            bool custom=d.Blueprint.Deck?.Doors.Any(p=>p.Open&&edge.Matches(p))==true;
            float opening = 0;
            if (walker is {} preview)
                opening = Mathf.Clamp((.72f - preview.DistanceTo(center) / u) / .42f, 0, 1);
            bool alert=false;
            if(ship!=null)(opening,alert)=DeckLife.DoorReading(ship,door);
            Door200(layer,center,edge.Down,u,custom?mint:new Color("70d7ff"),opening,alert);
            if(showPassages)
                Mount197(layer,"pr_hatch_passage",Square196(center,u*.72f),
                    edge.Down?0:Mathf.Pi*.5f,custom?Colors.White:new Color("c4e8f2ce"));
        }
    }
    static void CutOff200(CanvasItem layer,ShipDesign d,Vector2 origin,float u,Ship? ship=null)
    {
        var map=Doors.For(d);
        for(int i=0;i<d.Parts.Count;i++)
        {
            var p=d.Parts[i];
            if(!map.Room[i] || map.Accessible(p.CellCenter) || ArmorState.Broken(ship?.Cells,i))continue;
            var rect=new Rect2(origin+new Vector2(p.Rect.X,p.Rect.Y)*u,new Vector2(p.W,p.H)*u);
            // Keep the equipment visible. Square corner markers also fit narrow rooms.
            var corner=GridTexture("pr_room_offline");
            var size=Vector2.One*u*.38f;
            layer.DrawTextureRect(corner,new Rect2(rect.Position,size),false);
            layer.DrawTextureRect(corner,new Rect2(rect.End-size,-size),false);
            layer.DrawTextureRect(corner,new Rect2(rect.End.X-size.X,rect.Position.Y,-size.X,size.Y),false);
            layer.DrawTextureRect(corner,new Rect2(rect.Position.X,rect.End.Y-size.Y,size.X,-size.Y),false);
            layer.DrawTextureRect(GridTexture("warning"),Square196(rect.GetCenter(),u*.68f),false);
        }
    }
    static void Tag200(CanvasItem canvas,Vector2 center,string text,float u,Color ink)
    {
        var font=ThemeDB.FallbackFont;
        int size=(int)Mathf.Clamp(u*.35f,8,18);
        var at=center+new Vector2(-u*.72f,size*.32f);
        canvas.DrawStringOutline(font,at,text,HorizontalAlignment.Center,u*1.44f,size,3,new Color("030d1a"));
        canvas.DrawString(font,at,text,HorizontalAlignment.Center,u*1.44f,size,ink);
    }
    static void StoreOverlay200(CanvasItem canvas,ShipDesign d,Vector2 origin,float u,bool goods,Ship? ship=null)
    {
        var parts=d.Parts;
        var plan=d.Blueprint.Deck??DeckPlan.Empty;
        var live=ship==null?null:RoomCargo.For(ship);
        var catalog=Session.Data?.Economy.Goods;
        for(int i=0;i<parts.Count;i++)
        {
            var p=parts[i];
            if(ship!=null&&(!ship.IsPartAlive(i) || ArmorState.Broken(ship.Cells,i)))continue;
            if(goods && p.Def.Category==PartCategory.Bridge && live?.At((int)p.CX,(int)p.CY) is {Good:Uzay.Sim.World.Ordnance.Case} locker)
            {
                var center=origin+new Vector2(locker.X+.5f,locker.Y+.5f)*u;
                canvas.DrawTextureRect(GridTexture("pr_round_case"),Square196(center,u*.7f),false);
                Tag200(canvas,center,$"{locker.Count:0}",u,Colors.White);
            }
            else if(goods&&p.Def.Cargo>0)
            {
                foreach(var (x,y) in Logistics.CellsOf(p,d.Hull.Width,d.Hull.Height))
                {
                    var c=origin+new Vector2(x+.5f,y+.5f)*u;
                    var slot=live?.At(x,y);
                    string? id=slot?.Good??plan.Bins.FirstOrDefault(b=>b.X==x&&b.Y==y).Good;
                    string? hex=catalog?.FirstOrDefault(g=>g.Id==id)?.Color;
                    var color=id==null?new Color("9bb1cc"):hex==null?gold:new Color(hex).Lightened(.28f);
                    var rect=Square196(c,u*.9f);
                    GridRuns.Fill(canvas,rect,new Color("0a1929"));
                    GridRuns.Border(canvas,rect,color,u*.042f);
                    canvas.DrawTextureRect(GridTexture(id==Uzay.Sim.World.Ordnance.Case?"pr_round_case":"crate"),Square196(c,u*.76f),false,new Color(color,id==null?.4f:1));
                    if(slot!=null&&slot.Count>0)Tag200(canvas,c,$"{slot.Count:0.#}",u,Colors.White);
                    else if(id!=null)Tag200(canvas,c,Good200(id)[..Math.Min(2,Good200(id).Length)].ToUpperInvariant(),u,Colors.White);
                }
            }
            else if(!goods&&RoomStores.IsSource(p.Def))
            {
                var c=origin+new Vector2(p.CX,p.CY)*u;
                int filter=RoomStores.Filter(d,i);
                int k=filter==0?(CrewDispatch.Source(p.Def,2)?2:1):filter;
                var rect=Square196(c,u*.89f);
                GridRuns.Fill(canvas,rect,new Color("07172be0"));
                GridRuns.Border(canvas,rect,filter==0?blue:gold,.05f*u);
                canvas.DrawTextureRect(GridTexture(Icon200(k)),Square196(c,u*.67f),false);
                if(ship!=null && k!=4)Tag200(canvas,c+Vector2.Down*u*.31f,$"{(int)RoomStores.Quantity(ship,i,k)}/{RoomStores.Limit(p.Def,k)}",u*.85f,mint);
            }
        }
    }
}
