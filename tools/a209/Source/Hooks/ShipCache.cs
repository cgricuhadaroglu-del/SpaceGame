using Godot;
using System.Runtime.CompilerServices;
using Uzay.Game;
using Uzay.Sim;
using Uzay.Sim.Ships;
using Uzay.Sim.Data;

namespace SpaceNext;

public static partial class Hooks
{
    // Static closed shells only. Live layers remain independent and never enter a capture.
    // The game keeps its own material and commands as soon as any criterion fails.
    readonly record struct Skin(ShipDesign Model, string Style, bool Raider, bool Far, bool Lod, bool Small, int Quality, Color BodyTint);
    // Only non-native pirate hulls have the rigid side plate + nose. The
    // original generator depends on the blueprint, never on time or ship id.
    // Keep every animated race attachment on its original render path.
    static readonly Action<ShipView>? buildRigid =
        typeof(ShipView).GetMethod("EnsureRaceForm",
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
            ?.CreateDelegate<Action<ShipView>>();
    static bool IsRigid(ShipDesign d, string style) =>
        buildRigid != null && d.Blueprint.Race == null && style == "korsan";

    static CanvasItem[]? RigidParts(ShipView view)
    {
        CanvasItem? first = null, second = null;
        foreach (var child in view.GetChildren()) {
            if (child is not CanvasItem part || !part.ShowBehindParent ||
                child.GetType().Name != "FormPiece" || child.GetType().DeclaringType != typeof(ShipView) ||
                child.IsQueuedForDeletion()) continue;
            if (first == null) first = part;
            else if (second == null) second = part;
            else return null;
        }
        return first != null && second != null ? new[] {first, second} : null;
    }
    sealed class Bake
    {
        public required SubViewport Screen;
        public required Vector2 Origin;
        public required float Scale;
        public required int Pixels;
        public ShipView? Model;
        public ulong Created, Last; public int StartDraw;
        public bool Ready, HasRigidParts;
    }
    sealed class Slot
    {
        public Bake? Selected;
        public Sprite2D? Surface;
        public CanvasItem[]? Originals;
    }
    static readonly ConditionalWeakTable<ShipView,Slot> slots = new();
    static readonly Dictionary<Skin,Bake> stamps = new();
    static readonly List<Skin> retire = new();
    static Node? poolRoot;
    static ShaderMaterial? ink;
    static Simulation? scene;
    static bool allowBakes, capturing, hullsEnabled;
    static int pixelCount, created, hits, active;
    static ulong stampFrame;
    // At most 4.2M active texels, and no more than two new captures per frame.
    const int MaxTexels = 4194304, MaxEntries = 36;
    public static void InitHullPool(Node owner)
    {
        SetupCabins();
        allowBakes = render;
        hullsEnabled = render && !Args().Contains("--no-hull-cache");
        if (!allowBakes) return;
        poolRoot = owner;
        ink = new ShaderMaterial { Shader = new Shader { Code = """
            shader_type canvas_item;
            varying vec4 tint;
            void vertex(){ tint = COLOR; }
            void fragment(){
                vec4 c=texture(TEXTURE,UV);
                if (c.a<0.008) discard;
                COLOR=vec4(c.rgb/max(c.a,0.008), c.a)*tint;
            }
            """ } };
        owner.TreeExiting += CloseHullPool;
    }
    static void CloseHullPool()
    {
        lighting.Clear();
        surfaceShader=null;
        CloseCabins();
        if (poolRoot!=null) poolRoot.TreeExiting -= CloseHullPool;
        if(trace) GD.Print($"[HullCache] entries={stamps.Count} submitted={hits} pixels={pixelCount}");
        scene=null;
        poolRoot=null;
        ink=null;
        pixelCount=hits=0;
        stamps.Clear();
        retire.Clear();
        slots.Clear();
    }
    public static void ResetHullPool()
    {
        TickCabins(true);
        foreach(var item in stamps.Values) {
            item.Ready=false;
            if(GodotObject.IsInstanceValid(item.Screen)) item.Screen.QueueFree();
        }
        stamps.Clear();
        pixelCount=0;
    }
    public static void CacheTick(Simulation? sim)
    {
        // Lighting also follows workshop battles when the hull cache is off.
        if(!ReferenceEquals(scene,sim)){
            if(allowBakes && poolRoot!=null) ResetHullPool();
            scene=sim;
        }
        if(!allowBakes || poolRoot==null) return;
        stampFrame=Engine.GetProcessFrames();
        TickCabins(false);
        if(trace && stampFrame%60==0)
            GD.Print($"[HullCache] active={active} entries={stamps.Count} pixels={pixelCount}");
        active=created=0;
        retire.Clear();
        foreach(var item in stamps) {
            var e=item.Value;
            if(e.Model!=null && stampFrame>e.Created){
                // A disabled, once-rendered viewport keeps its texture on the graphics device.
                if(Engine.GetFramesDrawn() > e.StartDraw) {
                    e.Screen.RenderTargetUpdateMode=SubViewport.UpdateMode.Disabled;
                    e.Model.QueueFree();
                    e.Model=null;
                    e.Ready=true;
                }
            }
            if(stampFrame-e.Last>180 || (!e.Ready && stampFrame-e.Created>8))
                retire.Add(item.Key);
        }
        foreach(var id in retire){
            var e=stamps[id];
            pixelCount-=e.Pixels;
            e.Ready=false;
            e.Screen.QueueFree();
            stamps.Remove(id);
        }
    }
    static Bake? PrepareHull(ShipView view,Skin id)
    {
        if(created>=2 || poolRoot==null || stamps.Count>=MaxEntries)return null;
        var d=id.Model;
        var span=new Vector2(DisplayWidth(d.Hull), d.Hull.Height)*Units.PixelsPerUnit;
        bool rigid = IsRigid(d, id.Style);
        // The prow projects 35% of the hull length, the wing ~half its
        // width. Include rotation and outline. Never clip when space runs out.
        var pad = rigid ? new Vector2(32, Math.Max(32, span.Y * .5f + span.X * .08f + 6)) : new Vector2(32,32);
        var extra = rigid ? new Vector2(Math.Max(0, span.X * .35f + span.Y * .06f + 6 - 32), 0) : Vector2.Zero;
        float scale=id.Far ? 1f : 1.5f;
        var size=(Vector2I)((span+pad*2+extra)*scale).Ceil();
        int pixels=size.X*size.Y;
        if(size.X>1024 || size.Y>1024 || pixels+pixelCount>MaxTexels)return null;
        var origin=Units.ToPixels(d.CellToLocal(default))-pad;
        var screen=new SubViewport {
            Size=size, World3D=new World3D(), Disable3D=true, TransparentBg=true,
            UseHdr2D=view.GetViewport().UseHdr2D,GuiDisableInput=true,
            RenderTargetUpdateMode=SubViewport.UpdateMode.Once
        };
        var model=new ShipView { Position=-origin*scale, Scale=Vector2.One*scale };
        var e=new Bake {Screen=screen, Origin=origin, Scale=scale, Model=model,
            StartDraw=Engine.GetFramesDrawn(), Created=stampFrame, Last=stampFrame, Pixels=pixels};
        poolRoot.AddChild(screen);
        screen.AddChild(model);
        model.Bind(view.Ship!);
        capturing=true;
        try {
            tiers.GetOrCreateValue(model).Compact=id.Small;
            model.SetZoom(id.Lod ? .30f : id.Far ? .60f : 1f);
        } finally { capturing=false; }
        foreach(var node in model.GetChildren()) if(node is CanvasItem c) c.Visible=false;
        if (rigid) {
            // Recreate only the two fixed pieces after hiding every live
            // child. SelfModulate applies to the original body, not the wing.
            buildRigid!(model);
            if (RigidParts(model) != null) {
                model.SelfModulate = id.BodyTint;
                e.HasRigidParts = true;
            } else {
                foreach (var node in model.GetChildren()) if (node is CanvasItem c) c.Visible=false;
            }
        }
        stamps.Add(id,e);
        pixelCount+=pixels;
        created++;
        return e;
    }

    static Bake? HullFor(ShipView v,float zoom,float roof,bool lod)
    {
        if(!hullsEnabled || Level==0 || !crowd || roof<.999f || zoom>1.05f || ShipView.ShowDebug || NeedFull(v) ||
            v.Paint.HasValue || v.Emblem>=0 || v.WarpStretch>.001f || v.WarpAlpha<.999f)return null;
        var s=v.Ship!;
        var design=s.Design;
        if(s.Disabled || s.Leader || s.Elite || s.Destroyed ||
            s.HullMax < 1 || s.HullHp <= .876f * s.HullMax || s.CellVersion!=0 || (design.Blueprint.Look ?? s.Style)=="kul" ||
            design.Blueprint.Race=="kul") return null;
        // Never reuse a pristine snapshot over a local scar or missing plate.
        if(s.Cells!=null && ArmorState.Stamp(s)!=0)return null;
        bool pristine=s.HullHp>=s.HullMax;
        for(int i=0;i<design.Parts.Count;i++) {
            float hp=s.PartHp[i], max=design.Parts[i].Def.Hp;
            if (hp>=max) continue;
            if (ArmorState.Stage(hp,max)>0 || hp<=0) return null;
            pristine=false;
        }
        var style=s.Style??"";
        var key=new Skin(design,style,RaiderHull(s),zoom<.71f,lod,CompactView(v),Gfx.Q,
            IsRigid(design,style) ? v.SelfModulate : Colors.White);
        if(!stamps.TryGetValue(key,out var e)) {
            if (!pristine) return null;
            e=PrepareHull(v,key);
        }
        if(e==null)return null;
        e.Last=stampFrame;
        return e.Ready ? e : null;
    }
    public static void SelectHull(ShipView v,float zoom,float roof,bool lod,bool gate,CanvasItem? live)
    {
        if(!allowBakes || capturing || poolRoot==null)return;
        var next=gate ? null : HullFor(v,zoom,roof,lod);
        if(!slots.TryGetValue(v,out var slot)) {
            if(next==null)return;
            slot=slots.GetOrCreateValue(v);
        }
        if(next!=null){hits++;active++;}
        if(ReferenceEquals(next,slot.Selected))return;
        // Restore immediately on damage, target, zoom, quality, or cache
        // invalidation. Rebinding may have queued the old node for deletion.
        if (slot.Originals != null) {
            foreach (var part in slot.Originals)
                if (GodotObject.IsInstanceValid(part) && !part.IsQueuedForDeletion())
                    part.Visible=true;
            slot.Originals=null;
        }
        if (next is { HasRigidParts:true }) {
            var parts=RigidParts(v);
            if (parts == null) next=null;
            else {
                slot.Originals=parts;
                foreach (var part in parts) part.Visible=false;
            }
        }
        slot.Selected=next;
        live?.QueueRedraw();
        if(next==null) {
            if(slot.Surface is {} old){ old.Visible=false;old.Texture=null; }
        } else {
            if(slot.Surface==null){
                slot.Surface=new Sprite2D { Name="CachedExterior", Centered=false, ShowBehindParent=true,
                    Material=ink, TextureFilter=CanvasItem.TextureFilterEnum.Linear };
                v.AddChild(slot.Surface);
            }
            var sprite=slot.Surface;
            sprite.Texture=next.Screen.GetTexture();
            sprite.Position=next.Origin;
            sprite.Scale=Vector2.One/next.Scale;
            sprite.SelfModulate=next.HasRigidParts ? Colors.White : v.SelfModulate;
            sprite.Visible=true;
        }
        v.QueueRedraw();
    }
    // Main computes gate lighting immediately after SetZoom. Restore the
    // original material on the entry frame as well.
    public static void GateEntry(ShipView v,float strength,CanvasItem? live)
    {
        if (strength>0 && UseHull(v))
            SelectHull(v,1f,1f,false,true,live);
    }
    public static bool UseHull(ShipView v) => slots.TryGetValue(v,out var state) && state.Selected is { Ready:true };

    // Only fully healthy, non-focal NPCs with an opaque outer deck. Keep
    // engine, shield and reactor feedback as single quads on the live layer.
    // The original clock/heat integrators execute on both paths.
    public static bool SimpleLights(ShipView v,CanvasItem layer,float seconds,float heat)
    {
        if (CompactView(v)) return true;
        if (Level<2 || !UseHull(v) || NeedFull(v)) return false;
        var s=v.Ship!;
        var d=s.Design;
        // A glancing hit may reuse the undamaged body, but it may not
        // take the reduced live-light path. Preserve every damage indicator.
        if(s.HullHp < s.HullMax) return false;
        for(int i=0;i<d.Parts.Count;i++)
            if(s.PartHp[i] < d.Parts[i].Def.Hp) return false;
        var tex=GridTexture("pulse");
        for(int i=0;i<d.Parts.Count;i++){
            var part=d.Parts[i];
            var kind=part.Def.Category;
            if(kind is not (PartCategory.Engine or PartCategory.Shield or PartCategory.Reactor)) continue;
            var rect=FleetPart(d,part);
            float r=MathF.Min(rect.Size.X,rect.Size.Y)*.40f;
            float phase=seconds+i*.73f;
            Color color;
            if(kind==PartCategory.Engine) {
                if(heat<=.02f)continue;
                color=new Color(1,.48f,.18f,heat*.42f);
            } else if(kind==PartCategory.Reactor) {
                color=new Color(.75f,1,.45f,.45f+.15f*MathF.Sin(phase*2.6f));
            } else {
                float ratio=s.ShieldMax>0?Math.Clamp(s.Shield/s.ShieldMax,0,1):0;
                color=new Color(.5f,.9f,1,.06f+ratio*(.13f+.06f*MathF.Sin(phase*1.8f)));
            }
            layer.DrawTextureRect(tex,new Rect2(rect.GetCenter()-Vector2.One*r,Vector2.One*(r*2)),false,color);
        }
        return true;
    }
}
