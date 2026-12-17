using Godot;
using Uzay.Game;
using Uzay.Sim;
using Uzay.Sim.Ships;

namespace SpaceNext;

public static partial class Hooks
{
    // This key describes only the unlit, fully closed plating. The original
    // ShipView continues to own its transform, lighting and every live layer.
    readonly record struct Skin(ShipDesign Model, string Style, bool Raider, bool Lod, bool Small);
    sealed class Bake
    {
        public required SubViewport Screen;
        public required Rect2 Bounds;
        public required int Pixels;
        public ShipView? Model;
        public Texture2D? Surface;
        public ulong Created, Last;
        public int StartDraw;
        public bool Painted;
    }

    static readonly Dictionary<Skin,Bake> stamps = new();
    static readonly HashSet<Skin> seenSkins = new();
    static readonly List<Skin> retire = new();
    static Node? poolRoot;
    static Simulation? scene;
    static bool allowBakes, capturing, hullsEnabled;
    static int pixelCount, created, hits, active;
    static ulong stampFrame;
    const int MaxTexels = 4194304, MaxEntries = 36;

    public static void InitHullPool(Node owner)
    {
        SetupCabins();
        allowBakes = render;
        hullsEnabled = render && !Args().Contains("--no-hull-cache");
        if (!allowBakes) return;
        poolRoot = owner;
        owner.TreeExiting += CloseHullPool;
    }

    static void CloseHullPool()
    {
        lighting.Clear();
        surfaceShader=null;
        CloseCabins();
        if (poolRoot!=null) poolRoot.TreeExiting -= CloseHullPool;
        if(trace) GD.Print($"[FleetDraw] clippedShots={clippedRounds} clippedLive={clippedDetails} smallFittings={reducedFittings}");
        clippedRounds=clippedDetails=reducedFittings=0;
        if(trace) GD.Print($"[HullCache] entries={stamps.Count} submitted={hits} pixels={pixelCount}");
        scene=null;
        poolRoot=null;
        pixelCount=hits=active=created=0;
        stamps.Clear();
        retire.Clear();
        seenSkins.Clear();
        tiers.Clear();
        crowd=false;
        visibleThisFrame=0;
    }

    static void ReleaseHull(Bake e)
    {
        e.Surface=null;
        e.Model=null;
        if(GodotObject.IsInstanceValid(e.Screen)) e.Screen.QueueFree();
    }

    public static void ResetHullPool()
    {
        TickCabins(true);
        foreach(var item in stamps.Values) ReleaseHull(item);
        stamps.Clear();
        seenSkins.Clear();
        retire.Clear();
        pixelCount=0;
    }

    public static void CacheTick(Simulation? sim)
    {
        if(!ReferenceEquals(scene,sim)){
            if(allowBakes && poolRoot!=null) ResetHullPool();
            crowd=false;
            visibleThisFrame=0;
            scene=sim;
        }
        if(!allowBakes || poolRoot==null) return;
        stampFrame=Engine.GetProcessFrames();
        TickCabins(false);
        if(trace && stampFrame%60==0)
            GD.Print($"[HullCache] active={active} entries={stamps.Count} pixels={pixelCount}");
        active=created=0;
        seenSkins.Clear();
        retire.Clear();
        foreach(var item in stamps) {
            var e=item.Value;
            if(e.Model!=null && e.Painted && stampFrame>e.Created && Engine.GetFramesDrawn()>e.StartDraw) {
                // The disabled viewport retains its texture, not a duplicate
                // ship or a dependency on the first pilot to use this design.
                e.Screen.RenderTargetUpdateMode=SubViewport.UpdateMode.Disabled;
                e.Surface=e.Screen.GetTexture();
                e.Model.QueueFree();
                e.Model=null;
            }
            if(stampFrame-e.Last>120 || (e.Surface==null && stampFrame-e.Created>8))
                retire.Add(item.Key);
        }
        foreach(var id in retire){
            var e=stamps[id];
            pixelCount-=e.Pixels;
            ReleaseHull(e);
            stamps.Remove(id);
        }
    }

    static void PrepareHull(ShipView view, Skin id)
    {
        var d=id.Model;
        var span=new Vector2(DisplayWidth(d.Hull), d.Hull.Height)*Units.PixelsPerUnit;
        // Leave two extra tiles at each edge for the original overhangs.
        var pad=Vector2.One*Units.PixelsPerUnit*2;
        // Compact hulls never exceed .46 screen pixels per world pixel.
        // One sample still exceeds 2x the presentation resolution. The
        // separate full-detail key always keeps two samples per world pixel.
        float density=id.Small?1f:2f;
        var size=(Vector2I)((span+pad*2)*density).Ceil();
        int pixels=size.X*size.Y;
        if(size.X>1024 || size.Y>1024 || pixels+pixelCount>MaxTexels)return;
        var origin=Units.ToPixels(d.CellToLocal(default))-pad;
        var screen=new SubViewport {
            Size=size, Disable3D=true, TransparentBg=true, GuiDisableInput=true,
            UseHdr2D=view.GetViewport().UseHdr2D,
            RenderTargetUpdateMode=SubViewport.UpdateMode.Once
        };
        var model=new ShipView { Position=-origin*density, Scale=Vector2.One*density };
        var e=new Bake {Screen=screen, Bounds=new Rect2(origin,(Vector2)size/density), Model=model,
            StartDraw=Engine.GetFramesDrawn(), Created=stampFrame, Last=stampFrame, Pixels=pixels};
        var state=tiers.GetOrCreateValue(model);
        state.Compact=id.Small;
        state.Source=e;
        capturing=true;
        try {
            poolRoot!.AddChild(screen);
            screen.AddChild(model);
            model.Bind(view.Ship!);
            model.SetZoom(id.Lod ? .30f : .60f);
            for(int i=0;i<model.GetChildCount();i++)
                if(model.GetChild(i) is CanvasItem child) child.Visible=false;
        } finally { capturing=false; }
        stamps.Add(id,e);
        pixelCount+=pixels;
        created++;
    }

    static Bake? HullFor(ShipView v,DetailState state)
    {
        if(!crowd || state.Zoom<=0 || state.Zoom>1.05f ||
            InteriorRoof(v)<.999f || ShipView.ShowDebug || NeedFull(v) ||
            v.Paint.HasValue || v.Emblem>=0 || v.WarpStretch>.001f || v.WarpAlpha<.999f ||
            v.WarpAngle.HasValue || v.WarpOffset!=Vector2.Zero)return null;
        var s=v.Ship!;
        var d=s.Design;
        // A hit, even before the first damage band, must immediately switch
        // back to the per-ship painter. Never share user paint or modded decks.
        if(s.Disabled || s.Leader || s.Elite || s.Destroyed || d.Blueprint.Deck?.Paint is { Length: >0 } ||
           s.HullMax<=0 || s.HullHp<s.HullMax || s.Cells!=null || s.CellVersion!=0 ||
           state.LongSide*state.Zoom>220f)return null;
        for(int i=0;i<d.Parts.Count;i++)
            if(s.PartHp[i]<d.Parts[i].Def.Hp || !s.IsPartAlive(i))return null;

        var key=new Skin(d,s.Style??"",RaiderHull(s),state.Zoom<.40f&&d.Parts.Count>30,state.Compact);
        if(!stamps.TryGetValue(key,out var e)) {
            // A unique ship cannot amortize a capture. Require two visible
            // eligible instances in one frame, and limit startup work.
            if(created<2 && stamps.Count<MaxEntries && !seenSkins.Add(key))
                PrepareHull(v,key);
            return null;
        }
        e.Last=stampFrame;
        return e.Surface!=null ? e : null;
    }

    // The linked runtime calls SetGateLight for each visible ship AFTER
    // SetZoom has updated both the room layers and the closed-roof fraction.
    public static void GateEntry(ShipView v,float strength,CanvasItem? live)
    {
        if(!hullsEnabled || capturing || poolRoot==null || !tiers.TryGetValue(v,out var state))return;
        var next=strength>0 ? null : HullFor(v,state);
        if(next!=null){hits++;active++;}
        // Only the shared, pristine exterior may drop its subpixel fittings.
        // Damage, gate lights, a target change or a new livery restores
        // full motion immediately even if the hull is still far away.
        bool fineLod=next!=null && Level>0 && !state.Compact && state.Small &&
            FlightGeometry.SmallFittings(state.FineLod,state.Zoom,state.Zoom*state.LongSide);
        if(fineLod!=state.FineLod) { state.FineLod=fineLod; live?.QueueRedraw(); }
        if(trace && fineLod)reducedFittings++;
        if(ReferenceEquals(next,state.Selected))return;
        state.Selected=next;
        v.QueueRedraw();
    }

    static bool DrawHullSurface(ShipView view,float cover)
    {
        tiers.TryGetValue(view,out var state);
        // Bake only the original cell colours, using the neutral shader from
        // ShipReady196. Never freeze light direction, weapon or power state.
        if(state?.Source is {} capture) {
            capture.Painted=true;
            return false;
        }
        LightShip(view,cover,true);
        if(state?.Selected is not {Surface:{} texture} selected || cover<.999f)return false;
        view.DrawTextureRect(texture,selected.Bounds,false);
        return true;
    }

    public static bool SimpleLights(ShipView v,CanvasItem layer,float seconds,float heat)
        => CompactView(v);
}
