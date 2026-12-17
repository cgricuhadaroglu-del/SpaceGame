using Godot;
using Uzay.Game;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
namespace SpaceNext;

public static partial class Hooks
{
    // One sparse line of locking keys on alternating ribs. Keep latches off
    // canopies, gun mounts, open trusses, shaped tips and disconnected seams.
    static void FinishPlates(CanvasItem layer,ShipDesign d,Vector2 origin,float u,float cover,Ship? ship=null)
    {
        var hull=d.Hull;
        var cells=ship?.Cells;
        var owners=Doors.For(d).Owner;
        bool raider=ship==null ? RaiderModel(d):RaiderHull(ship);
        bool detailed=cover>0 && u>=7 && (layer is not ShipView v || !CompactView(v));
        if(detailed)EngineCasings(layer,d,origin,u,cover,ship);
        if(!detailed && cells==null)return;
        bool Plated(int x,int y)
        {
            int i=owners[x,y];
            if(i<0)return raider && d.Blueprint.Shape==null;
            if(ship!=null && (!ship.IsPartAlive(i) || ArmorState.Broken(cells,i)))return false;
            var part=d.Parts[i];
            var def=part.Def;
            var box=part.Rect;
            // A free-placement centre can own a tile it doesn't fully cover.
            // Do not bridge the unsupported gap, even when both cells exist.
            return def.Shape==null && (def.Category==PartCategory.Armor || def.Id=="corridor") &&
                   box.X<=x && box.Y<=y && box.Right>=x+1 && box.Bottom>=y+1;
        }
        Color lockColor=new(raider?new Color("d99878"):Colors.White,cover*.91f);
        float pitch=u*layer.GetGlobalTransformWithCanvas().X.Length();
        float close=.32f*Mathf.SmoothStep(34,55,pitch)*Mathf.SmoothStep(.58f,.94f,cover);
        var gasket=new Color(Colors.White,.77f*close);
        var flange=new Color(lockColor,.92f*close);
        var halfAngle=Mathf.Pi*.5f;
        for(int y=0;y<hull.Height;y++)
        for(int x=0;x<hull.Width;x++)
        {
            if(hull.CellAt(x,y)!='#'||cells?.IsAlive(x,y)==false)continue;
            var center=origin+new Vector2(x+.5f,y+.5f)*u;
            if(cells!=null && cells.Alive!=cells.D.Count)
            {
                for(int s=0;s<4;s++)
                {
                    int nx=x+(s==1?1:s==3?-1:0),ny=y+(s==0?-1:s==2?1:0);
                    if(cells.IsLost(nx,ny)&&CustomHull.Joined(hull.Layout,x,y,s))
                    {
                        Mount197(layer,"pr_torn",Square196(center,u),s*Mathf.Pi*.5f,Colors.White);
                        if(detailed)Mount197(layer,"pr_breach_edge",Square196(center,u),s*Mathf.Pi*.5f,
                            new Color(Colors.White,cover));
                    }
                }
            }
            if(!detailed || !Plated(x,y))continue;
            int row=Math.Min(y,hull.Height-1-y);
            bool along=ArmorState.Coupled(hull.Layout,cells,x,y,false) && Plated(x+1,y);
            bool across=ArmorState.Coupled(hull.Layout,cells,x,y,true) && Plated(x,y+1);
            // One owner for every seam. A gasket and its clasp follow the
            // same physical edge, never a decoupled or triangular neighbour.
            if(close>0)
            {
                if(along)Mount197(layer,"pr_forge_seam",Square196(center+Vector2.Right*(u*.5f),u),0,gasket);
                if(across)Mount197(layer,"pr_forge_seam",Square196(center+Vector2.Down*(u*.5f),u),halfAngle,gasket);
                for(int side=0;side<4;side++)
                    if(!CustomHull.Joined(hull.Layout,x,y,side))
                        Mount197(layer,"pr_forge_flange",Square196(center,u),side*halfAngle,flange);
            }
            if((x+row*2)%9==1 && along && pitch>=34)
                Mount197(layer,row%2==0?"pr_forge_catch":"pr_lock",
                         Square196(center+new Vector2(.5f,row%2==0?.19f:-.19f)*u,.52f*u),0,lockColor);
            else if((x*3+y)%7==1 && across)
                Mount197(layer,"pr_forge_catch",Square196(center+new Vector2(-.16f,.5f)*u,.44f*u),halfAngle,lockColor);
            // Enamel chips run with the bow. We deliberately vary them across
            // the centerline while the structural fasteners remain paired.
            int variant=(x*17+y*23+x*y*3)%31;
            if(variant<(raider?15:9))
                Mount197(layer,variant%2==0?"pr_scuff":"pr_abrade",Square196(center,u),
                         (variant&2)==0?0:Mathf.Pi,new Color(Colors.White,cover*(raider?.93f:.76f)));
        }
    }

    static readonly string[] scars=["pr_scar_1","pr_scar_2","pr_scar_3","pr_rift_1","pr_rift_2","pr_rift_3"];
    static Rect2 ScarBox(char shape,int x,int y,Vector2 origin,float u)
    {
        var at=new Vector2(x+.5f,y+.5f);
        float scale=1;
        if(CellShapes.IsShaped(shape))
        {
            // Keep the mark entirely inside the solid part of a half plate.
            (Vector2 shift,float factor)=CellShapes.Family(shape) switch {
                0=>(new Vector2(-.25f,.25f),.46f),
                1=>(new Vector2(0,.25f),.43f),
                2=>(new Vector2(-.09f,.09f),.66f),
                _=>(new Vector2(-.18f,.18f),.56f)
            };
            at+=shift.Rotated(CellShapes.Orient(shape)*Mathf.Pi*.5f);
            scale=factor;
        }
        return Square196(origin+at*u,u*scale);
    }

    static void HullWounds(ShipView view,Ship ship,Vector2 origin,float u)
    {
        var d=ship.Design;
        var cells=ship.Cells;
        int width=d.Hull.Width;
        void Mark(int k,int stage)
        {
            int x=k%width,y=k/width;
            char shape=d.Hull.CellAt(x,y);
            int family=(x+3*y)%2;
            var box=ScarBox(shape,x,y,origin,u);
            float turn=BreachDirection(ship,x,y)*Mathf.Pi*.5f;
            Mount197(view,scars[family*3+stage-1],box,turn,Colors.White);
            if(stage<2 || CompactView(view) || InteriorRoof(view)<.75f)return;
            // A mid-depth impact shows only the recessed cut. At the final
            // damage band the whole rim and torn backing ribs are visible.
            var crater=stage==2 ? Square196(box.GetCenter(),box.Size.X*.72f) : box;
            Mount197(view,"pr_breach_cavity",crater,turn,
                     new Color(Colors.White,stage==2?.80f:1f));
        }
        // First draw localized cell damage. When the module is in worse
        // condition, promote this scar rather than drawing twice.
        if(cells!=null)
        {
            var owners=Doors.For(d).Owner;
            for(int k=0;k<cells.Hp.Length;k++)
            {
                int stage=ArmorState.Cell(cells,k);
                if(stage==0)continue;
                int i=owners[k%width,k/width];
                if(i>=0 && ArmorState.Part(ship,i)>stage && ArmorState.Site(ship,i)==k)continue;
                Mark(k,stage);
            }
        }
        for(int i=0;i<d.Parts.Count;i++)
        {
            int stage=ArmorState.Part(ship,i);
            if(stage==0)continue;
            int k=ArmorState.Site(ship,i);
            if(k>=0 && stage>ArmorState.Cell(cells,k))Mark(k,stage);
        }
    }
}
