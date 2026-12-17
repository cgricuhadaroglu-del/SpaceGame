using Godot;
using Uzay.Game;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using System.Runtime.CompilerServices;
using Snapshot199 = (Uzay.Sim.Data.HullDef hull,System.Collections.Generic.List<Uzay.Sim.Data.PartPlacement> parts);

namespace SpaceNext;

public static partial class Hooks
{
    [UnsafeAccessor(UnsafeAccessorKind.Method,Name="Snapshot")]
    static extern Snapshot199 Take199(EditorScreen e);
    [UnsafeAccessor(UnsafeAccessorKind.Method,Name="Restore")]
    static extern void Restore199(EditorScreen e,Snapshot199 snapshot);
    [UnsafeAccessor(UnsafeAccessorKind.Method,Name="Remember")]
    static extern void Remember199(EditorScreen e);
    [UnsafeAccessor(UnsafeAccessorKind.Method,Name="CancelGhost")]
    static extern void Cancel199(EditorScreen e);
    [UnsafeAccessor(UnsafeAccessorKind.Method,Name="get_Template")]
    static extern HullDef Template199(EditorScreen e);
    [UnsafeAccessor(UnsafeAccessorKind.Method,Name="Def")]
    static extern PartDef? Def199(EditorScreen e,string id);
    [UnsafeAccessor(UnsafeAccessorKind.Method,Name="get_Carry")]
    static extern IReadOnlyList<CarryItem> Carry199(EditorScreen e);
    [UnsafeAccessor(UnsafeAccessorKind.Method,Name="get_CarryIsMove")]
    static extern bool Moving199(EditorScreen e);
    [UnsafeAccessor(UnsafeAccessorKind.Field,Name="_status")]
    static extern ref Label Status199(EditorScreen e);
    [UnsafeAccessor(UnsafeAccessorKind.Field,Name="_gridBtn")]
    static extern ref CheckButton GridButton199(EditorScreen e);
    [UnsafeAccessor(UnsafeAccessorKind.Field,Name="_drawBtn")]
    static extern ref CheckButton DrawButton199(EditorScreen e);
    [UnsafeAccessor(UnsafeAccessorKind.Field,Name="_camera")]
    static extern ref Camera2D Camera199(EditorScreen e);
    [UnsafeAccessor(UnsafeAccessorKind.Field,Name="_hull")]
    static extern ref HullDef Hull199(EditorScreen e);

    [UnsafeAccessor(UnsafeAccessorKind.Field,Name="_toast")]
    static extern ref PanelContainer Toast199(EditorScreen editor);
    [UnsafeAccessor(UnsafeAccessorKind.Field,Name="_guide")]
    static extern ref PanelContainer Intro199(EditorScreen editor);
    public static void Workspace199(EditorScreen editor,Button undo)
    {
        var bar=(PanelContainer)undo.GetParent().GetParent();
        var toast=Toast199(editor);
        void Layout(){toast.OffsetTop=bar.OffsetTop+bar.Size.Y+8;}
        bar.Resized+=Layout;
        DeckSetup200(editor,(HFlowContainer)undo.GetParent());
        Layout();
        if(studioActive)
        {
            Intro199(editor)?.Hide();
            StudioButton199(FlyButton199(editor));
            var home=Chip(undo.GetParent(),L("BACK"),()=>BackStudio199(editor),140);
            home.SizeFlagsHorizontal=Control.SizeFlags.ShrinkBegin;
            Accent(home,true,gold);
            Status199(editor).Text=L("STUDIO_INFO");
            if(Args().Contains("--autopilot") && Args().Contains("--studio199"))
                Callable.From(()=>StudioTrial199(editor)).CallDeferred();
        }
        WorkshopLayout(editor,undo,bar);
        if(Args().Contains("--autopilot") && Args().Contains("--plan-selftest"))
            Callable.From(()=>Trial199(editor)).CallDeferred();
    }
    static readonly ConditionalWeakTable<EditorScreen,Draft> drafts=new();
    public static void PlanTools199(EditorScreen editor,Button undo)
    {
        drafts.Add(editor,new Draft(editor,(HFlowContainer)undo.GetParent()));
    }
    public static void PlanCancel199(EditorScreen editor,InputEvent ev)
    {
        if(drafts.TryGetValue(editor,out var d) && d.Awaiting &&
           (ev is InputEventKey{Pressed:true,Keycode:Key.Escape} || ev is InputEventMouseButton{Pressed:true,ButtonIndex:MouseButton.Right})) d.Start();
    }
    public static void PlanPick199(EditorScreen editor)
    {
        DeckOff200(editor);
        if(drafts.TryGetValue(editor,out var d) && d.Awaiting && Carry199(editor).Count==1)d.Start();
    }
    public static bool Editable199(string[] shape,EditorScreen e) =>
        (drafts.TryGetValue(e,out var d) && d.Enabled) || CustomHull.Connected(shape);
    public static bool Launch199(EditorScreen e)
    {
        var hull=Hull199(e);
        if(hull==null || !hull.Custom || CustomHull.Check(Template199(e),hull.Layout) is not {} error)return true;
        var template=Template199(e);
        Status199(e).Text=error switch
        {
            "SHAPE_ERR_SMALL"=>string.Format(TranslationServer.Translate(error),CustomHull.MinCells(template)),
            "SHAPE_ERR_BIG"=>string.Format(TranslationServer.Translate(error),CustomHull.MaxCells(template)),
            "SHAPE_ERR_SPAN"=>string.Format(TranslationServer.Translate(error),CustomHull.MaxWidth(template),CustomHull.MaxHeight(template)),
            "SHAPE_ERR_SPLIT"=>L("JOIN"),
            _=>TranslationServer.Translate(error)
        };
        return false;
    }
    sealed class Draft
    {
        readonly EditorScreen e;
        readonly Button mode,seed,rollback;
        Snapshot199? before;
        internal bool Enabled=>mode.ButtonPressed;
        internal bool Awaiting;
        internal Draft(EditorScreen owner,HFlowContainer row)
        {
            e=owner;
            Button Tool(string key,Action action,int w)
            {
                var b=Chip(row,L(key),action,w);
                b.SizeFlagsHorizontal=Control.SizeFlags.ShrinkBegin;
                b.TooltipText=L(key+"_TIP");
                return b;
            }
            mode=Tool("PLAN",Toggle,126);
            mode.ToggleMode=true;
            seed=Tool("SEED",Start,166);
            Tool("PACK",Fit,174);
            rollback=Tool("REVERT",RollBack,156);
            rollback.Disabled=true;
        }
        void Toggle()
        {
            if(!Enabled){Wait(false);return;}
            Capture();
        }
        void Capture()
        {
            if(before==null)
            {
                if(Moving199(e))Cancel199(e);
                before=Take199(e);
                rollback.Disabled=false;
            }
            mode.SetPressedNoSignal(true);
            GridButton199(e).ButtonPressed=true;
        }
        void Wait(bool value)
        {
            Awaiting=value;
            Accent(seed,value,gold);
            seed.Text=value?"×   Esc":L("SEED");
            if(value)Status199(e).Text=L("SEED_PICK");
            else Status199(e).Text="";
        }
        internal void Start()
        {
            if(Carry199(e).Count!=1 || Moving199(e)){Wait(!Awaiting);return;}
            var item=Carry199(e)[0];
            var plan=ModulePlan.Seed(Template199(e),item.Def,item.Rot);
            if(plan!=null)Replace(plan);
        }
        void Fit()
        {
            Cancel199(e);
            var old=Take199(e);
            var plan=ModulePlan.Fit(Template199(e),old.parts,id=>Def199(e,id));
            if(plan==null){Status199(e).Text=L("PACK_FAIL");return;}
            int dx=(int)MathF.Round(plan.Parts[0].X-old.parts[0].X);
            int dy=(int)MathF.Round(plan.Parts[0].Y-old.parts[0].Y);
            Replace(plan with{Hull=plan.Hull with{DraftDeck=old.hull.DraftDeck?.Shift(plan.Hull,dx,dy)}});
        }
        void Replace(ModulePlan.Layout plan)
        {
            DeckOff200(e);
            Wait(false);
            Cancel199(e);
            Capture();
            Remember199(e);
            DrawButton199(e).ButtonPressed=false;
            Restore199(e,(plan.Hull,plan.Parts));
            Camera199(e).Position=Vector2.Zero;
            Status199(e).Text=L(CustomHull.Connected(plan.Hull.Layout)?"BUILT":"JOIN");
        }
        void RollBack()
        {
            if(before is not {} state)return;
            Wait(false);
            Cancel199(e);
            Remember199(e);
            Restore199(e,state);
            Camera199(e).Position=Vector2.Zero;
            before=null;
            mode.SetPressedNoSignal(false);
            rollback.Disabled=true;
        }
    }
    public static List<PartPlacement> Mirror199(PartPlacement pl,HullDef hull,int mode,EditorOverlay layer)
    {
        var copies=DesignTools.Mirrors(pl,hull,mode);
        if(copies.Count==0)return copies;
        var def=Def199(layer.Editor,pl.Part);
        if(def==null)return copies;
        var raw=new Vector2(def.Width,def.Height)*Units.PixelsPerUnit;
        foreach(var m in copies)
        {
            var center=new Vector2(m.X-hull.Width*.5f,m.Y-hull.Height*.5f)*Units.PixelsPerUnit;
            var area=new Rect2(center-raw*.5f,raw);
            Mount197(layer,HasFleetArt(hull.DraftDeck?.Finish)?FleetPart(def):ModuleArt197(def,null),area,Mathf.DegToRad(m.Rot),new Color(.52f,.87f,1,.77f));
            Plume199(layer,area,def,m.Rot);
        }
        return copies;
    }

    public static void Blueprint199(EditorOverlay layer)
    {
        var editor=layer.Editor;
        if(!drafts.TryGetValue(editor,out var d) || !d.Enabled)return;
        var hull=Hull199(editor);
        if(hull==null)return;
        float u=Units.PixelsPerUnit;
        var half=new Vector2(hull.Width,hull.Height)*.5f;
        var tint=new Color("2989ff48");
        for(int y=0;y<hull.Height;y++)
        for(int x=0;x<hull.Width;x++)
        {
            char ch=hull.Layout[y][x];
            if(ch=='.')continue;
            var r=new Rect2((new Vector2(x,y)-half)*u,new Vector2(u,u));
            if(ch=='#') GridRuns.Fill(layer,r,tint);
            else layer.DrawTextureRect(Panel197(ch),r,false,new Color("64cfff7f"));
        }
        var area=half*u;
        var line=new Color("499cff54");
        for(int x=-14;x<=hull.Width+14;x++)GridRuns.Strip(layer,new(x*u-area.X,-area.Y-14*u),new(x*u-area.X,area.Y+14*u),line,.36f);
        for(int y=-14;y<=hull.Height+14;y++)GridRuns.Strip(layer,new(-area.X-14*u,y*u-area.Y),new(area.X+14*u,y*u-area.Y),line,.36f);
    }

    [UnsafeAccessor(UnsafeAccessorKind.Method,Name="PickPart")]
    static extern void Pick199(EditorScreen e,PartDef p);
    [UnsafeAccessor(UnsafeAccessorKind.Method,Name="UpdateCarry")]
    static extern void Update199(EditorScreen e);
    [UnsafeAccessor(UnsafeAccessorKind.Method,Name="TryPlace")]
    static extern bool Place199(EditorScreen e,bool quiet);
    [UnsafeAccessor(UnsafeAccessorKind.Method,Name="SetMirror")]
    static extern void Axis199(EditorScreen e,int mode);
    [UnsafeAccessor(UnsafeAccessorKind.Method,Name="Undo")]
    static extern void Undo199(EditorScreen e);
    [UnsafeAccessor(UnsafeAccessorKind.Method,Name="Redo")]
    static extern void Redo199(EditorScreen e);
    [UnsafeAccessor(UnsafeAccessorKind.Field,Name="_demoMouse")]
    static extern ref System.Numerics.Vector2? Mouse199(EditorScreen e);
    [UnsafeAccessor(UnsafeAccessorKind.Field,Name="_stroke")]
    static extern ref bool Stroke199(EditorScreen e);
    [UnsafeAccessor(UnsafeAccessorKind.Field,Name="_demo")]
    static extern ref bool Demo199(EditorScreen e);
    [UnsafeAccessor(UnsafeAccessorKind.Field,Name="_build")]
    static extern ref BuildResult Build199(EditorScreen e);
    [UnsafeAccessor(UnsafeAccessorKind.Method,Name="Save")]
    static extern void Save199(EditorScreen e);
    [UnsafeAccessor(UnsafeAccessorKind.Method,Name="Export")]
    static extern Task Export199(EditorScreen e);
    static void Trial199(EditorScreen e)
    {
        if(!drafts.TryGetValue(e,out var d))throw new InvalidDataException("Missing blueprint controls");
        Demo199(e)=false;
        Axis199(e,0);
        d.Start();
        Pick199(e,Def199(e,"reactor_small")!);
        void Check(bool pass,string stage)
        {
            var st=Take199(e);
            GD.Print($"PLAN {stage} ok={pass} parts={st.parts.Count} cells={st.hull.Cells} valid={Build199(e).IsValid}");
            if(!pass)throw new InvalidDataException(stage);
        }
        void Place(string part,float x,float y)
        {
            Pick199(e,Def199(e,part)!);
            Mouse199(e)=new(x,y);
            Update199(e);
            Stroke199(e)=false;
            Check(Place199(e,false),part);
            Cancel199(e);
        }
        Check(d.Enabled && Take199(e).parts.Count==1,"seed");
        Place("bridge",4,.5f);
        Check(!Launch199(e) && !Build199(e).IsValid,"block island");
        Status199(e).Text="";
        Save199(e);
        Check(Status199(e).Text==L("JOIN"),"block save");
        Status199(e).Text="";
        Check(Export199(e).IsCompletedSuccessfully && Status199(e).Text==L("JOIN"),"block export");
        Place("corridor",2.5f,.5f);
        Axis199(e,1);
        Place("engine_small",-.5f,.5f);
        Check(Take199(e).parts.Count==5 && Launch199(e) && Build199(e).IsValid,"join and mirror");
        Undo199(e);
        Check(Take199(e).parts.Count==3,"undo pair");
        Redo199(e);
        Check(Take199(e).parts.Count==5,"redo pair");
        Place("armor_plate",2.5f,-.5f);
        Place("armor_plate",1.5f,.5f);
        Check(Build199(e).IsValid,"complete plan");
        Pick199(e,Def199(e,"engine_small")!);
        Mouse199(e)=new(.5f,.5f);
        Update199(e);
    }
}
