using Godot;
using Uzay.Game;
using System.Runtime.CompilerServices;

namespace SpaceNext;

public static partial class Hooks
{
    // Cache the unlit room floor only. The original room painter runs on the
    // live ShipView, so seat locations, hatches and cargo still agree with it.
    // Door leaves, crew and all animated equipment remain live.
    sealed class Cabin
    {
        public required ShipView View;
        public required CanvasItem Layer;
        public required SubViewport Target;
        public required Sprite2D Image;
        public required Node2D Source;
        public required Action<CanvasItem> Paint;
        public required object Design;
        public long Signature;
        public int Quality, Start, Pixels;
        public float Roof;
        public ulong Used;
        public bool Pending, On, Painted;
        public void Capture()
        {
            if (!Pending || !GodotObject.IsInstanceValid(View)) return;
            Paint(Source);
            Painted=true;
        }
        public void Enable(bool value)
        {
            if(On==value)return;
            Image.Visible=On=value;
            if(GodotObject.IsInstanceValid(Layer))Layer.QueueRedraw();
        }
    }
    static readonly Dictionary<ShipView,Cabin> cabins = new();
    static readonly List<ShipView> expireCabins = new();
    static readonly ConditionalWeakTable<ShipView,Stability> hold = new();
    sealed class Stability
    {
        public float Roof;
        public long Signature;
        public int Steady;
        public ulong Last;
    }
    static CanvasItemMaterial? cabinMaterial;
    static bool useCabins;
    static int roomArea, roomSubmits, roomFrames;
    static ulong lastCabinSubmit;
    static void SetupCabins()
    {
        useCabins=render && !Args().Contains("--no-room-cache");
        if(!useCabins)return;
        lastCabinSubmit=0;
        cabinMaterial=new CanvasItemMaterial {
            BlendMode=CanvasItemMaterial.BlendModeEnum.PremultAlpha,
            LightMode=CanvasItemMaterial.LightModeEnum.Unshaded
        };
    }
    static void RemoveCabin(ShipView v)
    {
        if(!cabins.Remove(v,out var c))return;
        roomArea-=c.Pixels;
        if(GodotObject.IsInstanceValid(c.Image)){
            c.Enable(false);
            c.Image.Texture=null;
            c.Image.QueueFree();
        }
        if(GodotObject.IsInstanceValid(c.Target))c.Target.QueueFree();
    }
    static void TickCabins(bool reset)
    {
        if(cabins.Count==0)return;
        expireCabins.Clear();
        foreach(var pair in cabins)
            if(reset || !GodotObject.IsInstanceValid(pair.Key) || stampFrame>pair.Value.Used+90)
                expireCabins.Add(pair.Key);
        foreach(var key in expireCabins)RemoveCabin(key);
        expireCabins.Clear();
    }
    static void CloseCabins()
    {
        if(trace)GD.Print($"[Cabins] captures={roomSubmits} reused={roomFrames} pixels={roomArea}");
        cabins.Clear();hold.Clear();expireCabins.Clear();
        cabinMaterial=null;
        roomArea=roomSubmits=roomFrames=0;
    }
    public static bool ReuseRooms(ShipView v, CanvasItem target) =>
        useCabins && cabins.TryGetValue(v,out var c) && c.On && ReferenceEquals(c.Layer,target);

    public static void UpdateRooms(ShipView v,CanvasItem? layer,Action<CanvasItem>? paint,float zoom,
                                   float roof,long signature,bool lod)
    {
        if(!useCabins || capturing || poolRoot==null || layer==null || paint==null)return;
        cabins.TryGetValue(v,out var c);
        var ship=v.Ship;
        bool valid=Level>0 && !lod && roof<.999f && zoom>0f && zoom<=1.35f && ship!=null &&
                   !ShipView.ShowDebug && !ship.Disabled && !ship.Destroyed && v.WarpAlpha>=.999f &&
                   v.WarpStretch<=.001f && v.Jolt<=.01f && layer.Visible && v.Visible;
        if(!valid){c?.Enable(false);return;}
        ulong tick=stampFrame;
        var d=ship!.Design;
        if(c!=null && !ReferenceEquals(c.Design,d)){ RemoveCabin(v); c=null; }
        if(c!=null && c.Signature==signature && c.Roof==roof && c.Quality==Gfx.Q)
        {
            // An undrawn capture must still expire on a paused or hidden viewport.
            if(c.Pending){
                if(!c.Painted || Engine.GetFramesDrawn()<=c.Start)return;
                c.Target.RenderTargetUpdateMode=SubViewport.UpdateMode.Disabled;
                c.Pending=false;
            }
            c.Used=tick;
            c.Enable(true);
            roomFrames++;
            return;
        }
        c?.Enable(false);
        var state=hold.GetOrCreateValue(v);
        if(state.Last+1!=tick || state.Signature!=signature || state.Roof!=roof){
            state.Roof=roof;state.Signature=signature;state.Steady=0;
        }
        state.Last=tick;
        if(++state.Steady<5 || lastCabinSubmit==tick)return;
        if(c==null){
            const float density=2f;
            const float pad=6f;
            var span=new Vector2(DisplayWidth(d.Hull),d.Hull.Height)*Units.PixelsPerUnit;
            var size=(Vector2I)((span+Vector2.One*pad*2)*density).Ceil();
            int area=size.X*size.Y;
            if(cabins.Count>=12 || size.X>1200 || size.Y>1200 || area+roomArea>2359296)return;
            var origin=Units.ToPixels(d.CellToLocal(default))-Vector2.One*pad;
            var target=new SubViewport{Size=size,Disable3D=true,World3D=new World3D(),
                GuiDisableInput=true,TransparentBg=true,UseHdr2D=v.GetViewport().UseHdr2D,
                RenderTargetUpdateMode=SubViewport.UpdateMode.Disabled};
            poolRoot.AddChild(target);
            var node=new Node2D {Position=-origin*density,Scale=Vector2.One*density,Material=layer.Material};
            var image=new Sprite2D{Name="CabinSurface",Centered=false,Visible=false,
                TextureFilter=CanvasItem.TextureFilterEnum.Linear,Material=cabinMaterial,
                Position=origin,Scale=Vector2.One/density,Texture=target.GetTexture()};
            c=new Cabin{View=v,Layer=layer,Source=node,Target=target,Image=image,Paint=paint,Pixels=area,Design=d};
            node.Draw+=c.Capture;
            target.AddChild(node);
            v.AddChild(image);
            v.MoveChild(image,layer.GetIndex()+1);
            cabins.Add(v,c);
            roomArea+=area;
        }
        roomSubmits++;lastCabinSubmit=tick;
        c.Signature=signature;c.Roof=roof;c.Quality=Gfx.Q;c.Used=tick;
        c.Start=Engine.GetFramesDrawn();c.Pending=true;c.Painted=false;
        c.Source.Modulate=layer.Modulate;
        c.Source.QueueRedraw();
        c.Target.RenderTargetUpdateMode=SubViewport.UpdateMode.Once;
    }
}
