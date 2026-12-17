namespace Uzay.Sim.Data;

/// <summary>Deck coordinates are attached to the hull grid, independent of part order.
/// Immutable edits let the standard editor history share earlier snapshots.</summary>
public readonly record struct Bulkhead(int X,int Y,bool Down,bool Open)
{
    [System.Text.Json.Serialization.JsonIgnore] public int X2=>X+(Down?0:1);
    [System.Text.Json.Serialization.JsonIgnore] public int Y2=>Y+(Down?1:0);
    public static Bulkhead Between(int x,int y,int u,int v,bool open)
    {
        if(Math.Abs(x-u)+Math.Abs(y-v)!=1)throw new ArgumentException("Expected adjacent cells");
        return new(Math.Min(x,u),Math.Min(y,v),y!=v,open);
    }
    public bool Matches(Bulkhead b)=>X==b.X && Y==b.Y && Down==b.Down;
}
public readonly record struct Mark(int X,int Y,int Layer,int Rgb,int Motif=0,int Turn=0,bool Flip=false);
public readonly record struct Bin(int X,int Y,string Good);
public readonly record struct FeedRoom(int X,int Y,int Kind);
public sealed record DeckPlan
{
    /// <summary>İsteğe bağlı görsel seri. Düzenlemelerde ve boya silindiğinde gövdede kalır.</summary>
    [System.Text.Json.Serialization.JsonIgnore(Condition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? Finish {get;init;}
    public Mark[] Paint {get;init;}=[];
    public Bulkhead[] Doors {get;init;}=[];
    public Bin[] Bins {get;init;}=[];
    public FeedRoom[] Stores {get;init;}=[];
    public static readonly DeckPlan Empty=new();
    public DeckPlan? Compact()=>Finish==null && Paint.Length+Doors.Length+Bins.Length+Stores.Length==0?null:this;

    public DeckPlan Brush(Mark mark,bool erase=false)
    {
        if(mark.Layer is <0 or >3 || mark.Motif is <0 or >11 || mark.Turn is <0 or >3 || mark.Rgb is <0 or >0xffffff)return this;
        var keep=Paint.Where(p=>p.X!=mark.X||p.Y!=mark.Y||p.Layer!=mark.Layer);
        return this with {Paint=(erase?keep:keep.Append(mark)).ToArray()};
    }
    public DeckPlan Hatch(Bulkhead door,bool reset=false)
    {
        var keep=Doors.Where(p=>!p.Matches(door));
        return this with {Doors=(reset?keep:keep.Append(door)).ToArray()};
    }
    public DeckPlan Reserve(int x,int y,string? good)
    {
        var keep=Bins.Where(b=>b.X!=x||b.Y!=y);
        return this with {Bins=(string.IsNullOrWhiteSpace(good)?keep:keep.Append(new(x,y,good))).ToArray()};
    }
    public DeckPlan Filter(int x,int y,int kind)
    {
        var keep=Stores.Where(b=>b.X!=x||b.Y!=y);
        return this with {Stores=(kind is >=1 and <=4?keep.Append(new(x,y,kind)):keep).ToArray()};
    }
    public DeckPlan? Shift(HullDef hull,int dx,int dy)
    {
        bool On(int x,int y)=>x>=0&&y>=0&&x<hull.Width&&y<hull.Height&&hull.CellAt(x,y)!='.';
        return (this with{
            Paint=Paint.Select(p=>p with{X=p.X+dx,Y=p.Y+dy}).Where(p=>On(p.X,p.Y)).ToArray(),
            Doors=Doors.Select(p=>p with{X=p.X+dx,Y=p.Y+dy}).Where(p=>On(p.X,p.Y)&&On(p.X2,p.Y2)).ToArray(),
            Bins=Bins.Select(p=>p with{X=p.X+dx,Y=p.Y+dy}).Where(p=>On(p.X,p.Y)).ToArray(),
            Stores=Stores.Select(p=>p with{X=p.X+dx,Y=p.Y+dy}).Where(p=>On(p.X,p.Y)).ToArray()
        }).Compact();
    }
}
