using System.Numerics;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;

namespace SpaceNext;

// A deck's doors, paint, stock policy and cargo bins belong to its hull cells.
// Moving equipment preserves that deck and only replaces placements, in order.
internal static class WorkshopBatch
{
    internal sealed record Change(List<PartPlacement> Parts,List<PartPlacement> Selection);

    // All ghost copies and the commit use one ordered placement plan. Reflect
    // through the hull centre, skipping the centreline and matching partners.
    internal sealed record Reflection(List<PartPlacement> Matched,List<PartPlacement> Added,
        List<PartPlacement> Blocked,bool Short,Change? Edit);

    // Free placement is stored to thousandths. Reflecting twice around a
    // non-integer centre may change the low bits of a float. Always return
    // the actual placed record and never an approximate replacement.
    static PartPlacement SnapKey(PartPlacement p) =>
        p with { X=MathF.Round(p.X,3),Y=MathF.Round(p.Y,3) };

    internal static List<PartPlacement> Partners(HullDef hull,IReadOnlyList<PartPlacement> parts,
        IReadOnlyList<PartPlacement> selection,int mode)
    {
        if(mode is <1 or >3 || selection.Count==0)return [];
        var table = new Dictionary<PartPlacement,PartPlacement>();
        foreach(var p in parts)
            if(!table.TryAdd(SnapKey(p),p))return [];
        var group = new List<PartPlacement>();
        var seen = new HashSet<PartPlacement>();
        foreach(var p in selection)
        {
            if(!table.TryGetValue(SnapKey(p),out var live) || live!=p)return [];
            if(seen.Add(live))group.Add(live);
        }
        foreach(var p in selection)
        foreach(var mate in DesignTools.Mirrors(p,hull,mode))
            if(table.TryGetValue(SnapKey(mate),out var live) && seen.Add(live))
                group.Add(live);
        return group;
    }

    internal static Change KeepPartners(IReadOnlyList<PartPlacement> parts,
        IReadOnlyList<PartPlacement> selection,Reflection view)
    {
        var change=view.Edit??throw new ArgumentException("Missing reflection edit");
        if(selection.Count==0)return change;
        var selected=selection.Concat(view.Matched).ToHashSet();
        return new(change.Parts,selection.Concat(parts.Where(p=>selected.Contains(p)))
            .Concat(view.Added).Distinct().ToList());
    }

    // Slide complete mirrored banks by one cell towards or away from their
    // shared axis. A centreline part stays put. Never slide through the axis,
    // change handedness or leave half a group behind.
    internal static Change? TrySpread(HullDef hull,IReadOnlyList<PartPlacement> parts,
        IReadOnlyList<PartPlacement> selection,int axis,int direction,Func<string,PartDef?> lookup,
        BuildSettings settings)
    {
        if(direction is not (-1 or 1))return null;
        var group=Partners(hull,parts,selection,axis);
        if(group.Count<2)return null;
        var keys=group.Select(SnapKey).ToHashSet();
        var preview=new List<PartPlacement>(group.Count);
        bool any=false;
        foreach(var p in group)
        {
            foreach(var mate in DesignTools.Mirrors(p,hull,axis))
                if(!keys.Contains(SnapKey(mate)))return null;
            float x=p.X-hull.Width*.5f, y=p.Y-hull.Height*.5f;
            int dx=(axis&2)==0 || DesignTools.OnAxisX(p,hull)?0:direction*Math.Sign(x);
            int dy=(axis&1)==0 || DesignTools.OnAxis(p,hull)?0:direction*Math.Sign(y);
            if(dx!=0 && x*(x+dx)<=0 || dy!=0 && y*(y+dy)<=0)return null;
            any |= dx!=0 || dy!=0;
            preview.Add(p with { X=p.X+dx, Y=p.Y+dy });
        }
        return any?TryTurn(hull,parts,group,preview,lookup,settings):null;
    }

    internal static Reflection Reflect(HullDef hull,IReadOnlyList<PartPlacement> parts,
        IReadOnlyList<PartPlacement> selection,int mode,Func<string,PartDef?> lookup,
        Func<string,int> available,BuildSettings settings)
    {
        var placed=new List<PlacedPart>(parts.Count);
        var existing=parts.ToHashSet();
        var placedByKey=new Dictionary<PartPlacement,PartPlacement>();
        var matched=new List<PartPlacement>();
        var added=new List<PartPlacement>();
        var blocked=new List<PartPlacement>();
        var needed=new Dictionary<string,int>();
        var seen=new HashSet<PartPlacement>();
        Reflection Rejected()=>new(matched,added,blocked,false,null);
        if(mode is <1 or >3 || selection.Count==0 || selection.Any(p=>!existing.Contains(p)))return Rejected();
        void Occupy(PartPlacement p,PartDef def)
        {
            var (w,h)=PlacedPart.Footprint(def,p.Rot);
            placed.Add(new(def,p.X,p.Y,p.Rot,w,h));
        }
        foreach(var p in parts)
        {
            if(lookup(p.Part) is not {} def)return Rejected();
            Occupy(p,def);
            if(!placedByKey.TryAdd(SnapKey(p),p))return Rejected();
        }
        foreach(var original in selection)
        foreach(var p in DesignTools.Mirrors(original,hull,mode))
        {
            var key=SnapKey(p);
            if(!seen.Add(key))continue;
            if(placedByKey.TryGetValue(key,out var match)){matched.Add(match);continue;}
            if(lookup(p.Part) is not {} def ||
               ShipBuilder.CheckPlacement(hull,placed,def,new(p.X,p.Y),p.Rot,settings)!=null)
            {
                blocked.Add(p);
                continue;
            }
            Occupy(p,def);
            added.Add(p);
            needed[p.Part]=needed.GetValueOrDefault(p.Part)+1;
        }
        bool shortage=needed.Any(pair=>pair.Value>available(pair.Key));
        Change? change=added.Count>0 && blocked.Count==0 && !shortage
            ? new(parts.Concat(added).ToList(),added) : null;
        return new(matched,added,blocked,shortage,change);
    }

    internal static List<PartPlacement> Match(IReadOnlyList<PartPlacement> parts, PartPlacement seed,
                                               bool category, Func<string,PartDef?> lookup)
    {
        var definition=lookup(seed.Part);
        if(definition==null)return [];
        var group=parts.Where(p=>category ? lookup(p.Part)?.Category==definition.Category :
                                           p.Part==seed.Part).ToList();
        // An expanded category selection still remembers the pilot's original type.
        int index=group.IndexOf(seed);
        if(index>0){group.RemoveAt(index);group.Insert(0,seed);}
        return group;
    }

    internal static Change? TryMove(HullDef hull, IReadOnlyList<PartPlacement> parts,
        IReadOnlyList<PartPlacement> selection, int dx, int dy, bool swap,
        Func<string,PartDef?> lookup, BuildSettings settings)
    {
        if(selection.Count==0 || swap && selection.Count!=1 || (dx,dy) is not ((1,0) or (-1,0) or (0,1) or (0,-1)))return null;
        var selected=selection.ToHashSet();
        var moved=new HashSet<int>();
        for(int i=0;i<parts.Count;i++)
            if(selected.Contains(parts[i]))moved.Add(i);
        if(moved.Count!=selection.Count || selected.Count!=selection.Count)return null;
        var next=parts.ToList();
        if(swap)
        {
            int index=moved.Single();
            var a=parts[index];
            if(lookup(a.Part) is not {} def)return null;
            var (w,h)=PlacedPart.Footprint(def,a.Rot);
            int other=-1;
            for(int i=0;i<parts.Count;i++)
            {
                var b=parts[i];
                if(i==index || Math.Abs(b.X-a.X-dx*w)>.0001f || Math.Abs(b.Y-a.Y-dy*h)>.0001f)continue;
                if(lookup(b.Part) is not {} neighbor || PlacedPart.Footprint(neighbor,b.Rot)!=(w,h))continue;
                if(other>=0 || a.Part==b.Part && a.Rot==b.Rot)return null;
                other=i;
            }
            if(other<0)return null;
            var contact=parts[other];
            moved.Add(other);
            next[index]=a with{X=contact.X,Y=contact.Y};
            next[other]=contact with{X=a.X,Y=a.Y};
        }
        else foreach(int i in moved)
        {
            var p=parts[i];
            next[i]=p with{X=p.X+dx,Y=p.Y+dy};
        }
        return Fit(hull,parts,selection,next,moved,lookup,settings);
    }

    // Re-snapping the centroid every quarter turn walks even-width groups across
    // the deck. Keep the original cell centre while the same group is turning.
    internal sealed class Turn
    {
        List<PartPlacement>? previous;
        internal Vector2 Pivot {get; private set;}
        internal List<PartPlacement> Preview(IReadOnlyList<PartPlacement> selection,int steps)
        {
            if(previous==null || !previous.SequenceEqual(selection))
                Pivot=new(MathF.Floor(selection.Average(p=>p.X))+.5f,
                          MathF.Floor(selection.Average(p=>p.Y))+.5f);
            var result=steps==0 ? DesignTools.FlipGroup(selection,Pivot) :
                                  DesignTools.RotateGroup(selection,Pivot,steps);
            for(int i=0;i<result.Count;i++)
            {
                var p=result[i];
                result[i]=p with{X=MathF.Round(p.X*1000)/1000,Y=MathF.Round(p.Y*1000)/1000};
            }
            previous=result;
            return result;
        }
    }

    internal static Change? TryTurn(HullDef hull,IReadOnlyList<PartPlacement> parts,
        IReadOnlyList<PartPlacement> selection,IReadOnlyList<PartPlacement> preview,
        Func<string,PartDef?> lookup,BuildSettings settings)
    {
        if(selection.Count==0 || selection.Count!=preview.Count)return null;
        var next=parts.ToList();
        var moved=new HashSet<int>();
        var partsIndex=new Dictionary<PartPlacement,int>();
        for(int i=0;i<parts.Count;i++)if(!partsIndex.TryAdd(parts[i],i))return null;
        for(int k=0;k<selection.Count;k++)
        {
            int i=partsIndex.GetValueOrDefault(selection[k],-1);
            if(i<0 || !moved.Add(i) || preview[k].Part!=selection[k].Part)return null;
            next[i]=preview[k];
        }
        return Fit(hull,parts,selection,next,moved,lookup,settings);
    }

    static Change? Fit(HullDef hull,IReadOnlyList<PartPlacement> parts,
        IReadOnlyList<PartPlacement> selection,List<PartPlacement> next,HashSet<int> moved,
        Func<string,PartDef?> lookup,BuildSettings settings)
    {
        // Fit the entire proposed edit before creating an undo entry. Index
        // membership catches a move directly onto an identical unselected part.
        var occupied=new List<PlacedPart>(parts.Count);
        var edited=new Dictionary<PartPlacement,PartPlacement>();
        for(int pass=0;pass<2;pass++)
        for(int i=0;i<next.Count;i++)
        {
            if(moved.Contains(i)!=(pass==1))continue;
            var p=next[i];
            if(lookup(p.Part) is not {} def)return null;
            if(pass==1)
            {
                if(ShipBuilder.CheckPlacement(hull,occupied,def,new(p.X,p.Y),p.Rot,settings)!=null)return null;
                if(!edited.TryAdd(parts[i],p))return null;
            }
            var (w,h)=PlacedPart.Footprint(def,p.Rot);
            occupied.Add(new(def,p.X,p.Y,p.Rot,w,h));
        }
        return new(next,selection.Select(p=>edited[p]).ToList());
    }
}
