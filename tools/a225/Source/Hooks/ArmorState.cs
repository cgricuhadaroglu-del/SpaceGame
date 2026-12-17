using Uzay.Sim.Combat;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;

namespace SpaceNext;

// Presentation only. Keep simulation HP, detach thresholds and serialized state unchanged.
internal static class ArmorState
{
    // 0 is an intact surface. A missing cell has no surface to draw on.
    public static int Stage(float hp,float max) =>
        hp<=0 || max<=0 || hp>=max*.96f ? 0 : hp<=max*.35f ? 3 : hp<=max*.70f ? 2 : 1;

    public static int Cell(HullCells? cells,int index) =>
        cells==null ? 0 : Stage(cells.Hp[index],cells.MaxOf(index));

    public static int Part(Ship ship,int index)
    {
        float hp=ship.PartHp[index];
        return hp<=0 ? 3 : Stage(hp,ship.Design.Parts[index].Def.Hp);
    }

    // A system may lose HP before the underlying hull does. Put one scar on
    // its weakest remaining tile, not a repeated fracture on every tile.
    public static int Site(Ship ship,int part)
    {
        var d=ship.Design;
        var cells=ship.Cells;
        var map=cells?.D??DesignCells.For(d);
        var p=d.Parts[part];
        float worst=float.PositiveInfinity, near=float.PositiveInfinity;
        int best=-1;
        foreach(int k in map.PartCells[part])
        {
            if(cells!=null && cells.Hp[k]<=0)continue;
            float health=cells==null ? 1 : cells.Hp[k]/cells.MaxOf(k);
            float dx=k%map.W+.5f-p.CX,dy=k/map.W+.5f-p.CY;
            float dist=dx*dx+dy*dy;
            if(health<worst || (health==worst && dist<near))
            {
                best=k; worst=health; near=dist;
            }
        }
        return best;
    }

    public static bool Broken(HullCells? cells,int part)
    {
        if(cells==null || cells.Alive==cells.D.Count)return false;
        foreach(int k in cells.D.PartCells[part])if(cells.Hp[k]<=0)return true;
        return false;
    }

    // The base ShipView signature only tracks crossings at 50% and detachment.
    // Ignore changes inside one band, including slow continuous field repairs.
    public static ulong Stamp(Ship ship)
    {
        ulong hash=0;
        if(ship.Cells is {} c)
            for(int k=0;k<c.Hp.Length;k++)
            {
                if(c.Hp[k]<=0)continue;
                int stage=Cell(c,k);
                if(stage>0)hash=unchecked(hash*16777619+((ulong)k+1)*4+(uint)stage);
            }
        for(int i=0;i<ship.PartHp.Length;i++)
        {
            int stage=Part(ship,i);
            if(stage==0)continue;
            hash=unchecked(hash*16777619+((ulong)i+1)*4+(uint)stage+0x100000000);
            // Two cells can exchange the role of weakest mount while staying
            // in the same damage band. Include the promoted scar's address.
            if(ship.Cells is {} grid && grid.D.PartCells[i].Length>1)
            {
                int k=Site(ship,i);
                if(k>=0 && stage>Cell(grid,k))hash=unchecked(hash*16777619+(uint)k+1);
            }
        }
        return hash;
    }

    // A fastener may straddle a shared edge only between two whole plates.
    public static bool Coupled(string[] layout,HullCells? cells,int x,int y,bool down)
    {
        int nx=down?x:x+1,ny=down?y+1:y;
        return (uint)ny<layout.Length && (uint)y<layout.Length &&
               (uint)x<layout[y].Length && (uint)nx<layout[ny].Length &&
               layout[y][x]=='#' && layout[ny][nx]=='#' &&
               (cells==null || cells.IsAlive(x,y) && cells.IsAlive(nx,ny));
    }
}
