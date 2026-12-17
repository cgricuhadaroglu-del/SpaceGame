using Godot;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Uzay.Game;
using Uzay.Sim;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
namespace SpaceNext;

public static partial class Hooks
{
    // Each cell stores height, roughness and metal response, not rendered art.
    // A zero-height border keeps empty space from becoming a shadow caster.
    static readonly Lazy<Dictionary<string,float[]>> properties = new(()=>
        JsonSerializer.Deserialize<Dictionary<string,float[]>>(
            File.ReadAllText(Path.Combine(gridRoot,"surfaces.json")))!);
    static Shader? surfaceShader;
    static readonly ConditionalWeakTable<CanvasItem, SurfaceState> lighting = new();

    sealed class SurfaceState
    {
        public required ShaderMaterial Material;
        public ShipDesign? Design;
        public Ship? Owner;
        public int Version;
        public byte[] PartStages=[], Samples=[];
        public BattleLighting? Battle;
        public bool Raider;
        public ImageTexture? Relief;
        public readonly Vector4[] Sources=new Vector4[10];
        public int Count;
        public bool On;
        public float Cover=-1;
        public bool Detail, Gentle;
        public Vector4 Energy=new(-1,-1,-1,-1);
        public Vector4 Basis;
        public Vector2 Origin, Light;
    }

    static string PlateAt(int x,int y,int rows,bool raider)
    {
        // Pair the port and starboard seams. Hatches never share a row edge.
        int v=(x*7 + Math.Min(y,rows-1-y)*13)%20;
        return raider ? v switch { <11=>"raider_plate", <17=>"raider_plate_b", _=>"raider_plate_c" }
                      : v switch { <17=>"pr_quiet_skin", <19=>"pr_skin", _=>"pr_skin_b" };
    }

    // The ship's original foundry determines the finish of stock armour only.
    // Explicit parts (ceramic, crystal, titanium, etc.) keep their own properties.
    static string StockPlate(ShipDesign d,bool raider)
    {
        if(raider)return "salvage_plate";
        return (d.Blueprint.Look??d.Blueprint.Race) switch
        {
            "mavi"=>"armor_ceramic", "kehribar"=>"titan_plate",
            "kul"=>"fired_plate", "orun"=>"armor_bio",
            "orgu"=>"armor_crystal", _=>"armor_plate"
        };
    }

    static byte PartCondition(Ship ship,int i) =>
        ship.IsPartAlive(i) ? (byte)ArmorState.Part(ship,i) : (byte)4;

    static void GatherSurfaces(SurfaceState state, ShipDesign d, Ship? ship, bool raider)
    {
        var h=d.Hull;
        int w=h.Width+2, rows=h.Height+2;
        // The first plane contains height, roughness, reflectance and intact finish.
        // Store the four neighbour heights together in a second plane so each
        // fragment reads just two texels. Both planes have a zero-height border.
        int plane=w*rows*4;
        if(state.Samples.Length!=2*plane)state.Samples=new byte[2*plane];
        else Array.Clear(state.Samples);
        var data=state.Samples;
        if(state.PartStages.Length!=d.Parts.Count)state.PartStages=new byte[d.Parts.Count];
        for(int i=0;i<state.PartStages.Length;i++)
            state.PartStages[i]=ship==null?(byte)0:PartCondition(ship,i);

        var owners=Doors.For(d).Owner;
        var table=properties.Value;
        string stock=StockPlate(d,raider);
        static byte Channel(float v)=>(byte)Math.Clamp((int)(v*255+.5f),0,255);
        for(int y=0;y<h.Height;y++)
        for(int x=0;x<h.Width;x++)
        {
            if(!h.IsCell(x,y)||ship?.Cells?.IsAlive(x,y)==false)continue;
            int i=owners[x,y];
            int part=i<0?0:state.PartStages[i];
            string key;
            if(i<0)key=raider && d.Blueprint.Shape==null ? stock : "truss";
            else if(part==4 || ArmorState.Broken(ship?.Cells,i))key="truss";
            else
            {
                var def=d.Parts[i].Def;
                if(CellShapes.IsShaped(h.CellAt(x,y)))key=stock=="armor_plate"?"armor_corner":stock;
                else if(def.Id=="armor_plate")key=stock;
                else if(table.ContainsKey(def.Id))key=def.Id;
                else if(table.ContainsKey(def.Art))key=def.Art;
                else key=def.Category switch
                {
                    PartCategory.Armor=>stock, PartCategory.Engine=>"engine_medium",
                    PartCategory.Weapon or PartCategory.Turret=>"cannon",
                    PartCategory.Bridge=>"bridge", PartCategory.Shield=>"shield_generator",
                    PartCategory.Reactor=>"reactor_small", PartCategory.MiningLaser=>"mining_laser",
                    PartCategory.Cargo=>"cargo_bay", PartCategory.Scanner=>"scanner",
                    _=>"plate"
                };
            }
            var m=table[key];
            int k=((y+1)*w+x+1)*4;
            // Use the same cell thresholds as CellVersion so a repair removes the scorch.
            int damage=Math.Max(part,ship?.Cells?.State(y*h.Width+x)==1 ? 2 : 0);
            data[k]=Channel(m[0]);
            data[k+1]=Channel(m[1]);
            data[k+2]=Channel(m[2]);
            data[k+3]=(byte)(255-damage*56);

            // W, N, E, S. Write each shared edge once in both directions.
            // A triangle's missing edge and a detached cell do not cast a lip.
            int west=k-4, north=k-4*w;
            if(data[west]!=0 && CustomHull.Joined(h.Layout,x,y,3))
            {
                data[plane+k]=data[west];
                data[plane+west+2]=data[k];
            }
            if(data[north]!=0 && CustomHull.Joined(h.Layout,x,y,0))
            {
                data[plane+k+1]=data[north];
                data[plane+north+3]=data[k];
            }
        }
        using var map=Image.CreateFromData(w,2*rows,false,Image.Format.Rgba8,data);
        state.Count=0;
        // Interleave families so a bank of engines can't suppress all reactors.
        foreach(var category in new[]{PartCategory.Reactor,PartCategory.Shield,PartCategory.Engine})
        {
            int count=0;
            for(int i=0;i<d.Parts.Count && state.Count<state.Sources.Length;i++)
            {
                var p=d.Parts[i];
                if(p.Def.Category!=category || ship?.IsPartAlive(i)==false)continue;
                if(ship?.Cells is {} cells && cells.Alive!=cells.D.Count)
                {
                    bool intact=true;
                    foreach(int k in cells.D.PartCells[i]) if(cells.Hp[k]<=0){intact=false;break;}
                    if(!intact)continue;
                }
                var point=new Vector2(p.CX,p.CY);
                bool jet=category==PartCategory.Engine;
                if(jet)point-=Vector2.FromAngle(Mathf.DegToRad(p.Rot))*(p.Def.Width*.40f);
                float radius=jet ? 1.54f+.49f*p.Def.Height : 1.32f+.55f*p.Def.Width;
                int kind=jet?EngineFx.Of(p.Def) switch
                {
                    EngineFx.Kind.Chemical or EngineFx.Kind.Pulse or EngineFx.Kind.Torch => 4,
                    EngineFx.Kind.Plasma or EngineFx.Kind.Nuclear or EngineFx.Kind.Antimatter => 5,
                    EngineFx.Kind.Soft or EngineFx.Kind.Ion=>1, _=>6
                }:category==PartCategory.Reactor?2:3;
                state.Sources[state.Count++]=new Vector4(point.X,point.Y,1f/radius,kind);
                if(++count==(category==PartCategory.Reactor?3:category==PartCategory.Shield?2:10))break;
            }
        }
        if(state.Relief==null || state.Relief.GetWidth()!=w || state.Relief.GetHeight()!=2*rows)
        {
            state.Relief=ImageTexture.CreateFromImage(map);
            state.Material.SetShaderParameter("relief",state.Relief);
        }
        else state.Relief.Update(map);
        state.Material.SetShaderParameter("span",new Vector2(h.Width,h.Height));
        state.Material.SetShaderParameter("rough_bias",raider?.13f:0f);
        state.Material.SetShaderParameter("sources",state.Sources);
        state.Material.SetShaderParameter("source_count",state.Count);
        if (!ReferenceEquals(state.Owner,ship) || !ReferenceEquals(state.Design,d)) ClearBattleLights(state);
        state.Design=d;
        state.Owner=ship;
        state.Version=ship?.CellVersion??0;
        state.Raider=raider;
        if(trace) GD.Print($"[Relief] {d.Blueprint.Id} {w-2}x{rows-2} emitters={state.Count} version={state.Version}");
    }

    static void Illuminate(CanvasItem layer,ShipDesign? d,Vector2 corner,float unit,float cover,
                           Ship? ship=null,bool refresh=false,bool detailed=true)
    {
        if(!render)return;
        bool raider=d!=null && (ship==null?RaiderModel(d):RaiderHull(ship));
        if(d==null)
        {
            if(lighting.TryGetValue(layer,out var old)&&old.On)
            {
                ClearBattleLights(old);
                old.Material.SetShaderParameter("enabled_surface",false);
                old.On=false;
            }
            return;
        }
        if(!lighting.TryGetValue(layer,out var state))
        {
            surfaceShader??=new Shader{Code=File.ReadAllText(Path.Combine(gridRoot,"hull_light.gdshader"))};
            var material=layer is ShipView && layer.Material is ShaderMaterial existing?existing:new ShaderMaterial();
            material.Shader=surfaceShader;
            if(layer.Material!=material)layer.Material=material;
            lighting.Add(layer,state=new SurfaceState{Material=material});
        }
        var mat=state.Material;
        if(!state.On){mat.SetShaderParameter("enabled_surface",true); state.On=true;}
        static bool Changed(SurfaceState s,Ship owner)
        {
            for(int i=0;i<s.PartStages.Length;i++) if(s.PartStages[i]!=PartCondition(owner,i))return true;
            return false;
        }
        if(!ReferenceEquals(d,state.Design)||!ReferenceEquals(ship,state.Owner)||state.Raider!=raider||
           state.Version!=(ship?.CellVersion??0)||refresh && ship!=null && Changed(state,ship))
            GatherSurfaces(state,d,ship,raider);
        var model=layer.GetGlobalTransform();
        var origin=model*corner;
        var inv=model.AffineInverse();
        var basis=new Vector4(inv.X.X,inv.Y.X,inv.X.Y,inv.Y.Y)/unit;
        Vector2 direction=new(-.55f,-.835f);
        // CacheTick sees Main's active simulation, including temporary workshop
        // fights in which Session.Sim still points at the suspended career.
        var world = ship!=null && !capturing && layer.GetParent() is not EditorScreen
            ? scene ?? Session.Sim : null;
        if(ship!=null && world is {} sim)
        {
            var star=Units.ToPixels(sim.CurrentSystem.StarPosition-ship.Position);
            if(star.LengthSquared()>1f)direction=inv.BasisXform(star).Normalized();
        }
        if(state.Origin!=origin){mat.SetShaderParameter("world_origin",origin);state.Origin=origin;}
        if(state.Basis!=basis){mat.SetShaderParameter("local_basis",basis);state.Basis=basis;}
        if(state.Light!=direction){mat.SetShaderParameter("light_dir",direction);state.Light=direction;}
        if(state.Cover!=cover){mat.SetShaderParameter("cover",cover);state.Cover=cover;}
        if(state.Detail!=detailed){mat.SetShaderParameter("detailed",detailed);state.Detail=detailed;}
        if(state.Gentle!=gentle){mat.SetShaderParameter("gentle_gloss",gentle);state.Gentle=gentle;}
        Vector4 power=new(0,1,1,0);
        if(ship!=null && !capturing)
        {
            float throttle=ship.SpoolTime>.01f && ship.Control.Thrust>0 ? ship.Throttle : ship.Control.Thrust;
            power=ship.Disabled||ship.Destroyed ? Vector4.Zero : new(
                Mathf.Clamp(throttle,0,1)*ship.PowerRatio, ship.PowerRatio,
                ship.ShieldMax<=0?0:Mathf.Clamp(ship.Shield/ship.ShieldMax,0,1),Mathf.Clamp(ship.Heat,0,1));
        }
        if(state.Energy!=power){mat.SetShaderParameter("energy",power);state.Energy=power;}
        if(detailed && ship!=null && layer is ShipView v && !ship.Destroyed && world!=null)
            UpdateBattleLights(state,world,ship,trace && v.IsPlayer);
        else ClearBattleLights(state);
        if(trace && layer is ShipView { IsPlayer:true } && Engine.GetProcessFrames()%24==0)
            GD.Print($"[Light] light={direction} drive={power.X:0.00} origin={origin}");
    }

    static void LightShip(ShipView v,float cover,bool refresh)
    {
        if(v.Ship is not {} ship || !v.Visible)return;
        var d=ship.Design;
        Illuminate(v,d,Units.ToPixels(d.CellToLocal(default)),Units.PixelsPerUnit,cover,ship,refresh,
            !capturing && (!crowd||NeedFull(v)||Level==0&&!CompactView(v)));
    }

    // Lower courses reuse the exact footprint. A detached cell cannot cast a
    // silhouette, and an open slot or a triangular cutout remains open.
    static void LowerHull(CanvasItem layer,ShipDesign d,Vector2 origin,float u,Ship? ship=null)
    {
        var h=d.Hull;
        var owners=Doors.For(d).Owner;
        bool raider=ship==null?RaiderModel(d):RaiderHull(ship);
        // Replace the backing plate in the same draw slot, never add a
        // second copy of a hull. The backing still follows the actual cut.
        float pitch=u*layer.GetGlobalTransformWithCanvas().X.Length();
        bool close=pitch>=15 && (layer is not ShipView sv || !CompactView(sv));
        var face=GridTexture(close?"pr_cowl_rim":"pr_sill");
        var offset=(close?new Vector2(.145f,.252f):new Vector2(.105f,.21f))*u;
        for(int y=0;y<h.Height;y++)
        for(int x=0;x<h.Width;x++)
        {
            char shape=h.CellAt(x,y);
            if(shape=='.'||ship?.Cells?.IsAlive(x,y)==false)continue;
            int i=owners[x,y];
            if(i<0&&d.Blueprint.Shape!=null)continue;
            bool cut=CellShapes.IsShaped(shape);
            if(!cut && h.CellAt(x,y+1)=='#' && h.CellAt(x+1,y)=='#' && h.CellAt(x+1,y+1)=='#'
                 && (ship?.Cells==null||ship.Cells.Alive==ship.Cells.D.Count))continue;
            var start=origin+new Vector2(x,y)*u;
            for(int j=2;j>=(cut?1:2);j--)
            {
                var r=new Rect2(start+offset*(j*.5f),Vector2.One*u);
                var tint=cut?(j==2?new Color("293952"):new Color("637b99")):raider?new Color("eeaf93"):Colors.White;
                if(cut) Mount197(layer,FleetCorner(shape),r,CellShapes.Orient(shape)*Mathf.Pi*.5f,tint);
                else layer.DrawTextureRect(face,r,false,tint);
            }
        }
    }
}
