using Uzay.Sim.Data;
namespace Uzay.Sim.Ships;

/// <summary>Derive a tight, grid-aligned hull from the real rotated footprints.
/// A draft may contain islands. ShipBuilder performs final readiness checks.</summary>
public static class ModulePlan
{
    public sealed record Layout(HullDef Hull,List<PartPlacement> Parts);
    public static Layout? Fit(HullDef template,IReadOnlyList<PartPlacement> parts,Func<string,PartDef?> lookup)
    {
        if (parts.Count==0) return null;
        var cells=new Dictionary<(int x,int y),char>();
        foreach(var p in parts)
        {
            var def=lookup(p.Part);
            if(def==null || p.Rot is not (0 or 90 or 180 or 270))return null;
            var (w,h)=PlacedPart.Footprint(def,p.Rot);
            float x=p.X-w*.5f,y=p.Y-h*.5f;
            if(MathF.Abs(x-MathF.Round(x))>.001f || MathF.Abs(y-MathF.Round(y))>.001f)return null;
            char shape=def.Shape==null?'#':CellShapes.Char(def.Shape,p.Rot);
            for(int j=0;j<h;j++)
            for(int i=0;i<w;i++)
                if(!cells.TryAdd(((int)MathF.Round(x)+i,(int)MathF.Round(y)+j),shape))return null;
        }
        if(cells.Count==0 || cells.Count>CustomHull.MaxCells(template))return null;
        int left=cells.Keys.Min(pt=>pt.x),top=cells.Keys.Min(pt=>pt.y);
        int width=cells.Keys.Max(pt=>pt.x)-left+1,height=cells.Keys.Max(pt=>pt.y)-top+1;
        if(width>CustomHull.MaxWidth(template) || height>CustomHull.MaxHeight(template))return null;
        var rows=new string[height];
        for(int y=0;y<height;y++)
        {
            var line=new char[width];
            for(int x=0;x<width;x++)
                line[x]=cells.GetValueOrDefault((left+x,top+y),'.');
            rows[y]=new string(line);
        }
        var hull=rows.SequenceEqual(CustomHull.FromTemplate(template))?template:CustomHull.Make(template,rows);
        return new(hull,parts.Select(p=>p with{X=p.X-left,Y=p.Y-top}).ToList());
    }

    public static Layout? Seed(HullDef template,PartDef def,int angle)
    {
        var (w,h)=PlacedPart.Footprint(def,angle);
        return Fit(template,new[]{new PartPlacement(def.Id,w/2,h/2,angle)},_=>def);
    }
}
