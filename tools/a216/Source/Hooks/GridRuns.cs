using System;
using Godot;

namespace SpaceNext;

// The UI knows end points and panel bounds. Submit square cells in batches so a long
// route or a zoomed-out workshop grid does not require one engine call per cell.
internal static class GridRuns
{
    const int Capacity = 256;
    static readonly int[] indices = Indices();

    static int[] Indices()
    {
        var ids = new int[6 * Capacity];
        for (int i=0; i<Capacity; i++)
        {
            int v=4*i, k=6*i;
            ids[k]=v; ids[k+1]=v+1; ids[k+2]=v+2;
            ids[k+3]=v; ids[k+4]=v+2; ids[k+5]=v+3;
        }
        return ids;
    }

    static void Row(CanvasItem layer, Vector2 corner, Vector2 step, Vector2 across, int count, Color ink)
    {
        Span<Vector2> points = stackalloc Vector2[4 * Math.Min(count, Capacity)];
        ReadOnlySpan<Color> colors = [ink];
        var rid = layer.GetCanvasItem();
        for (int start=0; start<count; start+=Capacity)
        {
            int n=Math.Min(Capacity,count-start);
            for (int i=0; i<n; i++)
            {
                var a=corner+step*(start+i);
                var b=corner+step*(start+i+1);
                points[4*i]=a;
                points[4*i+1]=b;
                points[4*i+2]=b+across;
                points[4*i+3]=a+across;
            }
            RenderingServer.CanvasItemAddTriangleArray(rid, indices.AsSpan(0,6*n), points[..(4*n)], colors, default, default, default, default, -1);
        }
    }

    // Keep both ends fixed. Snap the thickness to a whole number of squares.
    internal static void Strip(CanvasItem layer, Vector2 from, Vector2 to, Color ink, float width=1)
    {
        var delta=to-from;
        float distance=delta.Length();
        if (distance<=0 || width<=0 || !float.IsFinite(distance)) return;
        int count=Math.Max(1,Mathf.RoundToInt(distance/width));
        var step=delta/count;
        var across=new Vector2(-step.Y,step.X);
        Row(layer,from-across*.5f,step,across,count,ink);
    }

    internal static void Border(CanvasItem layer, Rect2 r, Color ink, float width)
    {
        if (!r.HasArea()) return;
        var a=r.Position;
        var b=r.End;
        Strip(layer,a,new(b.X,a.Y),ink,width);
        Strip(layer,new(b.X,a.Y),b,ink,width);
        Strip(layer,b,new(a.X,b.Y),ink,width);
        Strip(layer,new(a.X,b.Y),a,ink,width);
    }

    // Tile the shorter dimension, then tile the remainder without overdraw.
    internal static void Fill(CanvasItem layer, Rect2 r, Color ink)
    {
        var at=r.Position;
        float w=r.Size.X, h=r.Size.Y;
        while (Math.Min(w,h)>.025f)
        {
            bool horizontal=w>=h;
            float side=horizontal?h:w;
            int count=(int)((horizontal?w:h)/side);
            var x=Vector2.Right*side;
            var y=Vector2.Down*side;
            Row(layer,at,horizontal?x:y,horizontal?y:x,count,ink);
            if (horizontal) { at.X+=count*side; w-=count*side; }
            else { at.Y+=count*side; h-=count*side; }
        }
    }
}
