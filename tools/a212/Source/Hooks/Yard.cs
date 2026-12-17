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
    // The first pass determines room doors. The workshop displays the final,
    // door-aware paths used by the physical agents, including shield loads.
    static readonly ConditionalWeakTable<ShipDesign,Interior.Report> feedPlans=new();
    public static Interior.Report Feed199(ShipDesign design)=>feedPlans.GetValue(design,d=>{
        var report=Interior.For(d);
        var routes=new List<Interior.Route>();
        for(int i=0;i<d.Parts.Count;i++)
        {
            var p=d.Parts[i];
            if(!CrewDispatch.Consumer(p.Def))continue;
            int j=CrewDispatch.FindSource(d,i);
            if(j<0)continue;
            var start=d.Parts[j].CellCenter;
            var path=Logistics.Path(d,start,p.CellCenter,true);
            path.Insert(0,start);
            float cost=0;
            for(int k=1;k<path.Count;k++)
                cost+=Pos.Distance(path[k-1],path[k])/Logistics.WalkFactor(d,path[k-1]);
            routes.Add(new Interior.Route(i,j,CrewDispatch.LoadKind(p.Def)==2,cost,path));
        }
        return report with {Routes=routes};
    });

    public static void FeedBadges199(Node2D overlay, ShipDesign design,int hover)
    {
        const float unit=Units.PixelsPerUnit;
        var middle=new Vector2(design.Hull.Width,design.Hull.Height)*.5f;
        Vector2 P(Pos c)=>(new Vector2(c.X,c.Y)-middle)*unit;
        var report=Feed199(design);
        var font=ThemeDB.FallbackFont;
        foreach(var route in report.Routes)
        {
            bool highlight=hover==route.Gun||hover==route.Source;
            var ink=route.Energy?mint:gold;
            var end=P(design.Parts[route.Gun].CellCenter);
            var pts=route.Cells;
            if(highlight)
            {
                for(int k=1;k<pts.Count;k++)
                    Route199(overlay,P(pts[k-1]),P(pts[k]),ink,2);
                var time=$"{route.Cost/Logistics.Speed:0.0} s";
                overlay.DrawStringOutline(font,end+new Vector2(-21,-10),time,HorizontalAlignment.Center,42,11,3,Colors.Black);
                overlay.DrawString(font,end+new Vector2(-21,-10),time,HorizontalAlignment.Center,42,11,ink);
            }
            int kind=CrewDispatch.LoadKind(design.Parts[route.Gun].Def);
            overlay.DrawTextureRect(GridTexture(kind switch {2=>"battery",3=>"rocket",_=>"shell"}),Square196(end,highlight?14:10),false);
        }
    }
    public static void History199(Button undo,Button redo,EditHistory<(HullDef,List<PartPlacement>)> history)
    {
        undo.Text="↶  "+TranslationServer.Translate("EDITOR_UNDO")+"  "+history.UndoCount;
        redo.Text="↷  "+TranslationServer.Translate("EDITOR_REDO")+"  "+history.RedoCount;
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
