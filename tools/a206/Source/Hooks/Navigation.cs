using Godot;
using Uzay.Game;

namespace SpaceNext;
public static partial class Hooks
{
    // GalaxyMap still decides which objects have been discovered, the drawing
    // order, routes, diplomacy colours, input areas and all label positions.
    public static void NavSky(Control canvas,Vector2 size,float time)
    {
        var sky=GridArt.Get("sky");
        var fit=sky.GetSize()*Mathf.Max(size.X/sky.GetWidth(),size.Y/sky.GetHeight());
        GridRuns.Fill(canvas,new Rect2(Vector2.Zero,size),new Color("040c18"));
        canvas.DrawTextureRect(sky,new Rect2((size-fit)*.5f,fit),false,new Color("a4aec9"));
        ChartGrid(canvas,size);
    }

    static void ChartGrid(Control target,Vector2 size)
    {
        if(size.Y<1)return;
        var sheet=GridArt.Get("nav_grid");
        for(float x=0;x<size.X;x+=size.Y)
            target.DrawTextureRect(sheet,new Rect2(x,0,size.Y,size.Y),false,new Color(Colors.White,.58f));
    }

    public static void NavStar(Control canvas,Vector2 p,string type,float r,Color fill,Color ink)
    {
        canvas.DrawTextureRect(GridArt.Get("nav_signal"),Square196(p,4.7f*r),false);
        int cell=type switch {"orange"=>0,"red"=>1,"white"=>2,"blue"=>3,_=>-1};
        if(cell<0)return;
        var image=GridArt.Get("nav_stars");
        var src=new Rect2(cell*64,0,64,64);
        canvas.DrawTextureRectRegion(image,Square196(p,3.3f*r),src,ink);
        canvas.DrawTextureRectRegion(image,Square196(p,2.65f*r),src,fill);
    }

    public static void NavRing(CanvasItem c,Vector2 p,float r,float a,float b,int count,Color color,float width,bool aa)
    {
        if(b-a<Mathf.Tau-.05f)
        {
            // Broken rings and the signal trait use an open segment.
            for(int i=0;i<count;i++)
            {
                float t=Mathf.Lerp(a,b,(i+.5f)/count);
                float step=Mathf.Max(width,r*(b-a)/count);
                GridRuns.Fill(c,Square196(p+Vector2.FromAngle(t)*r,step),color);
            }
            return;
        }
        if(r==9 && count==24)
        {
            c.DrawTextureRect(GridArt.Get("gate"),Square196(p,40),false,new Color("7396b4"));
            return;
        }
        if(r==21 && count==32)
        {
            c.DrawTextureRect(GridArt.Get("nav_focus"),Square196(p,55),false);
            return;
        }
        var ring=GridArt.Get(r<14?"nav_stars":"nav_orbit");
        if(r<14)c.DrawTextureRectRegion(ring,Square196(p,r*2.2f),new Rect2(192,0,64,64),color);
        else
        {
            c.DrawTextureRect(GridArt.Get("range"),Square196(p,r*2.2f),false,color);
            c.DrawTextureRect(ring,Square196(p,r*2),false,color);
        }
    }
    public static void NavHalo(CanvasItem c,Vector2 p,float r,Color tint,Texture2D? texture) =>
        c.DrawTextureRect(GridArt.Get("mist"),Square196(p,r*2.35f),false,tint);
    public static void NavDot(CanvasItem c,Vector2 p,float r,Color color) =>
        c.DrawTextureRect(GridArt.Get(r>12?"mist":"nav_signal"),Square196(p,2*r),false,color);
    public static void NavLine(CanvasItem c,Vector2 a,Vector2 b,Color color,float width,bool aa) =>
        GridRuns.Strip(c,a,b,color,width);
    public static void NavDashes(CanvasItem c,Vector2 a,Vector2 b,Color color,float width,float dash,bool centered)
    {
        var length=a.DistanceTo(b);
        if(length<.5f)return;
        int n=Math.Max(1,(int)Mathf.Round(length/(2*dash)));
        for(int j=0;j<n;j++)
            GridRuns.Strip(c,a.Lerp(b,(j+.2f)/n),a.Lerp(b,(j+.8f)/n),color,width);
    }
    public static void NavPath(CanvasItem c,Vector2[] pts,Color color,float width,bool aa)
    {
        for(int i=1;i<pts.Length;i++)GridRuns.Strip(c,pts[i-1],pts[i],color,width);
    }
    public static void NavBox(CanvasItem c,Rect2 box,Color tint,bool fill,float width)
    {
        if(fill)GridRuns.Fill(c,box,tint);
        else GridRuns.Border(c,box,tint,width);
    }
    public static void NavBoxAA(CanvasItem c,Rect2 box,Color tint,bool fill,float width,bool aa) =>
        NavBox(c,box,tint,fill,width);
    public static void NavBadge(CanvasItem c,Vector2[] points,Color color,Vector2[]? uv,Texture2D? texture)
    {
        if(points.Length<3)return;
        var min=points[0];var max=min;
        foreach(var point in points){min=min.Min(point);max=max.Max(point);}
        var center=(min+max)*.5f;
        float span=Mathf.Max(max.X-min.X,max.Y-min.Y);
        if(points.Length==10)
        {
            c.DrawTextureRect(GridArt.Get("nav_signal"),Square196(center,span*1.2f),false,color);
            return;
        }
        int id=points.Length switch {3=>1,6=>3,_=>0};
        c.DrawTextureRectRegion(GridArt.Get("nav_stars"),Square196(center,span),new Rect2(id*64,0,64,64),color);
    }
}
