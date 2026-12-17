using Godot;
using Uzay.Game;
using Uzay.Sim.Data;
using Uzay.Sim.World;
using Uzay.Sim.Ships;
using System.Runtime.CompilerServices;
using Pos=System.Numerics.Vector2;
namespace SpaceNext;

public static partial class Hooks
{
    // A design is immutable. Keep routing, timing and pressure in one snapshot so
    // an edit, hatch change or undo cannot leave a stale layer on the new hull.
    static readonly ConditionalWeakTable<ShipDesign,FeedSurvey> feedPlans=new();
    sealed class FeedSurvey
    {
        public readonly Interior.Report Report;
        public readonly Dictionary<Vector2I,List<int>> Transit=new();
        public readonly List<int> CutOff=new();
        public readonly int Worst=-1;
        public readonly int Peak;
        public FeedSurvey(ShipDesign d)
        {
            var report=Interior.For(d);
            var doors=Doors.For(d);
            var routes=new List<Interior.Route>();
            for(int i=0;i<d.Parts.Count;i++)
            {
                var p=d.Parts[i];
                if(!CrewDispatch.Consumer(p.Def))continue;
                var dest=p.CellCenter;
                int j=CrewDispatch.FindSource(d,i);
                if(j<0 || !doors.Accessible(dest)){CutOff.Add(i);continue;}
                var start=d.Parts[j].CellCenter;
                var path=Logistics.Path(d,start,dest,true);
                if(path.Count==0){CutOff.Add(i);continue;}
                float seconds=Logistics.TravelSeconds(d,start,path);
                if(!float.IsFinite(seconds)){CutOff.Add(i);continue;}
                float cost=seconds*Logistics.Speed;
                int index=routes.Count;
                path.Insert(0,start);
                routes.Add(new Interior.Route(i,j,CrewDispatch.LoadKind(p.Def)==2,cost,path));
                if(Worst<0 || cost>routes[Worst].Cost) Worst=index;
                // Room centres and the first/last door alignment points may lie
                // on the same tile. Count each route at most once per transit tile.
                foreach(var point in path)
                {
                    int x=(int)point.X, y=(int)point.Y;
                    if((uint)x>=d.Hull.Width || (uint)y>=d.Hull.Height)continue;
                    int owner=doors.Owner[x,y];
                    if(owner==j || owner==i)continue;
                    var key=new Vector2I(x,y);
                    if(!Transit.TryGetValue(key,out var lanes))
                        Transit.Add(key,lanes=new List<int>());
                    if(lanes.Count==0 || lanes[^1]!=index)lanes.Add(index);
                    Peak=Math.Max(Peak,lanes.Count);
                }
            }
            Report=report with {Routes=routes};
        }
    }

    static FeedSurvey SupplyPlan(ShipDesign design)=>feedPlans.GetValue(design,static d=>new FeedSurvey(d));
    public static Interior.Report Feed199(ShipDesign design)=>SupplyPlan(design).Report;

    public static void FeedBadges199(Node2D overlay, ShipDesign design,int hover)
    {
        const float unit=Units.PixelsPerUnit;
        var middle=new Vector2(design.Hull.Width,design.Hull.Height)*.5f;
        Vector2 P(Pos c)=>(new Vector2(c.X,c.Y)-middle)*unit;
        var plan=SupplyPlan(design);
        var routes=plan.Report.Routes;
        var font=ThemeDB.FallbackFont;
        var mouse=overlay.GetLocalMousePosition()/unit+middle;
        Vector2I selected=new(Mathf.FloorToInt(mouse.X),Mathf.FloorToInt(mouse.Y));
        plan.Transit.TryGetValue(selected,out var hovered);
        var transform=overlay.GetGlobalTransformWithCanvas();
        float pitch=unit*transform.X.Length();
        var hot=new Color("ff8162");
        int focus=-1;
        for(int i=0;i<routes.Count;i++)
        {
            var r=routes[i];
            if(hover==r.Gun){focus=i;break;}
            if((hover==r.Source || hovered?.Contains(i)==true) &&
               (focus<0 || r.Cost>routes[focus].Cost))focus=i;
        }
        bool inspect=focus>=0;
        if(!inspect)focus=plan.Worst;
        foreach(var (cell,paths) in plan.Transit)
        {
            bool active=cell==selected;
            if(paths.Count<2 && !active)continue;
            var at=((Vector2)cell+Vector2.One*.5f-middle)*unit;
            var bounds=Square196(at,unit*.88f);
            var tint=active?mint:paths.Count==plan.Peak?hot:gold;
            GridRuns.Fill(overlay,bounds,new Color(tint,active?.38f:.21f));
            GridRuns.Border(overlay,bounds,new Color(tint,.91f),active?1.1f:.65f);
        }
        // Trace just one line over the built-in bundle. Hovering a gun focuses
        // its own route. A shared passage or depot focuses its slowest branch.
        if(focus>=0)
        {
            var route=routes[focus];
            var ink=inspect?mint:gold;
            for(int k=1;k<route.Cells.Count;k++)
            {
                var a=P(route.Cells[k-1]);
                var b=P(route.Cells[k]);
                GridRuns.Strip(overlay,a,b,new Color("101f2e"),3.5f);
                GridRuns.Strip(overlay,a,b,ink,1.8f);
                if(a.DistanceTo(b)>=unit*.88f && k%2==0)
                    Mount197(overlay,"arrow",Square196((a+b)*.5f,unit*.56f),(b-a).Angle(),ink);
            }
            var end=P(design.Parts[route.Gun].CellCenter);
            GridRuns.Border(overlay,Square196(end,unit*.95f),ink,1.25f);
        }
        foreach(var route in routes)
        {
            var part=design.Parts[route.Gun];
            int kind=CrewDispatch.LoadKind(part.Def);
            overlay.DrawTextureRect(GridTexture(kind switch {2=>"battery",3=>"rocket",_=>"shell"}),
                Square196(P(part.CellCenter),route.Gun==hover?13:10),false);
        }
        foreach(int i in plan.CutOff)
        {
            var at=P(design.Parts[i].CellCenter);
            GridRuns.Fill(overlay,Square196(at,15),new Color("261723ef"));
            overlay.DrawTextureRect(GridTexture("pr_ui_danger"),Square196(at,14),false);
        }
        // Screen-space type remains legible while zooming. Restore the
        // transform for the editor's subsequent selection and carry passes.
        overlay.DrawSetTransformMatrix(transform.AffineInverse());
        try
        {
            var view=overlay.GetViewportRect();
            foreach(var (cell,paths) in plan.Transit)
            {
                if(paths.Count<2 || pitch<19 && cell!=selected)continue;
                if(pitch<27 && paths.Count<plan.Peak && cell!=selected)continue;
                var at=transform*(((Vector2)cell+Vector2.One*.5f-middle)*unit);
                if(!view.HasPoint(at))continue;
                var label=paths.Count.ToString();
                var stamp=Square196(at.Round(),paths.Count<10?17:22);
                GridRuns.Fill(overlay,stamp,new Color("0b1d2e"));
                GridRuns.Border(overlay,stamp,cell==selected?mint:paths.Count==plan.Peak?hot:gold,1.7f);
                var pt=at.Round()+new Vector2(-13,5);
                overlay.DrawStringOutline(font,pt,label,HorizontalAlignment.Center,26,13,4,new Color("071321"));
                overlay.DrawString(font,pt,label,HorizontalAlignment.Center,26,13,Colors.White);
            }
            if(overlay is not EditorOverlay editor || editor.Editor==null)return;
            Node? host=Supply200(editor.Editor);
            while(host!=null && host is not PanelContainer)host=host.GetParent();
            if(host is not PanelContainer bar)return;
            var top=bar.GetGlobalRect();
            if(top.Size.X<220 || top.End.Y+36>view.End.Y)return;
            var ribbon=new Rect2(top.Position.X,top.End.Y+4,top.Size.X,29);
            var face=new Color("091826f7");
            GridRuns.Fill(overlay,ribbon,face);
            GridRuns.Strip(overlay,ribbon.Position,ribbon.Position+Vector2.Right*ribbon.Size.X,new Color("497485"));
            void Stat(int col,string icon,string key,string value,Color tint)
            {
                float w=ribbon.Size.X/3;
                var origin=(ribbon.Position+new Vector2(col*w,0)).Round();
                if(col!=0)GridRuns.Strip(overlay,origin+new Vector2(0,6),origin+new Vector2(0,23),new Color("3b576b"));
                overlay.DrawTextureRect(GridTexture(icon),Square196(origin+new Vector2(16,15),18),false,tint);
                string text=L(key)+"  "+value;
                if(font.GetStringSize(text,fontSize:14).X>w-35)text=value;
                overlay.DrawString(font,origin+new Vector2(31,20),text,HorizontalAlignment.Left,w-34,14,tint);
            }
            string time=focus<0?"–":$"{routes[focus].Cost/Logistics.Speed:0.00} {L("WSEC")}";
            Stat(0,"pr_ui_clock",inspect?"SPEED":"DELAY",time,inspect?mint:gold);
            int sharing=hovered?.Count??plan.Peak;
            Stat(1,"pr_ui_fleet","SHARED","×"+sharing,sharing>=2?gold:blue);
            Stat(2,plan.CutOff.Count>0?"pr_ui_danger":"pr_ui_power","NOSUPPLY",plan.CutOff.Count.ToString(),plan.CutOff.Count>0?hot:mint);
        }
        finally {overlay.DrawSetTransformMatrix(Transform2D.Identity);}
    }
    public static void History199(Button undo,Button redo,EditHistory<(HullDef,List<PartPlacement>)> history)
    {
        undo.Text=history.UndoCount.ToString();
        redo.Text=history.RedoCount.ToString();
    }
    public static void Yard199(Button undo, CheckButton crew)
    {
        crew.Text=L("FEED");
        crew.TooltipText=L("FEED_TIP")+" · "+L("SPEED");
        var row=(HFlowContainer)undo.GetParent();
        row.AddThemeConstantOverride("v_separation",5);
        foreach(var b in row.GetChildren().OfType<Button>())
        {
            var ink=b==crew?mint:b is CheckButton?gold:blue;
            b.AddThemeFontSizeOverride("font_size",15);
            b.AddThemeStyleboxOverride("normal",Bar199(false,ink));
            b.AddThemeStyleboxOverride("hover",Bar199(true,ink));
            b.AddThemeStyleboxOverride("pressed",Bar199(true,ink));
        }
    }
    public static void Plume199(Node2D overlay,Rect2 box,PartDef def,int rot)
    {
        if(def.Category!=PartCategory.Engine)return;
        var u=Units.PixelsPerUnit;
        float angle=Mathf.DegToRad(rot);
        float length=u*2.5f;
        var c=box.GetCenter()-Vector2.FromAngle(angle)*(def.Width*u+length)*.5f;
        // The exhaust warning is 2.5 cells long and one cell wide per nozzle row.
        var size = new Vector2(length, u);
        var offset = Vector2.FromAngle(angle).Orthogonal() * u;
        for (int row = 0; row < def.Height; ++row)
        {
            var position = c + offset * (row - (def.Height - 1) * .5f);
            Mount197(overlay, "clearance", new Rect2(position - size * .5f, size), angle, Colors.White);
        }
    }
}
