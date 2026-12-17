using Uzay.Sim.Data;
using Uzay.Sim.Ships;

namespace SpaceNext;

// A deck's doors, paint, stock policy and cargo bins belong to its hull cells.
// Moving equipment preserves that deck and only replaces placements, in order.
internal static class WorkshopBatch
{
    internal sealed record Change(List<PartPlacement> Parts,List<PartPlacement> Selection);

    internal static List<PartPlacement> Match(IReadOnlyList<PartPlacement> parts, PartPlacement seed,
                                               bool category, Func<string,PartDef?> lookup)
    {
        var definition=lookup(seed.Part);
        if(definition==null)return [];
        return parts.Where(p=>category ? lookup(p.Part)?.Category==definition.Category :
                                         p.Part==seed.Part).ToList();
    }

    internal static Change? TryMove(HullDef hull, IReadOnlyList<PartPlacement> parts,
        IReadOnlyList<PartPlacement> selection, int dx, int dy, bool swap,
        Func<string,PartDef?> lookup, BuildSettings settings)
    {
        if(selection.Count==0 || swap && selection.Count!=1 || Math.Abs(dx)+Math.Abs(dy)!=1)return null;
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
        // Fit the entire proposed edit before creating an undo entry. Index
        // membership catches a move directly onto an identical unselected part.
        var occupied=new List<PlacedPart>(parts.Count);
        var focused=new List<PartPlacement>(selection.Count);
        for(int pass=0;pass<2;pass++)
        for(int i=0;i<next.Count;i++)
        {
            if(moved.Contains(i)!=(pass==1))continue;
            var p=next[i];
            if(lookup(p.Part) is not {} def)return null;
            if(pass==1)
            {
                if(ShipBuilder.CheckPlacement(hull,occupied,def,new(p.X,p.Y),p.Rot,settings)!=null)return null;
                if(selected.Contains(parts[i]))focused.Add(p);
            }
            var (w,h)=PlacedPart.Footprint(def,p.Rot);
            occupied.Add(new(def,p.X,p.Y,p.Rot,w,h));
        }
        return new(next,focused);
    }
}
