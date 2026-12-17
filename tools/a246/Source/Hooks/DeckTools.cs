using Godot;
using Uzay.Game;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using System.Runtime.CompilerServices;
using CellPoint=System.Numerics.Vector2;

namespace SpaceNext;

public static partial class Hooks
{
    [UnsafeAccessor(UnsafeAccessorKind.Method,Name="get_MouseCell")]
    static extern CellPoint Cell200(EditorScreen e);
    [UnsafeAccessor(UnsafeAccessorKind.Method,Name="Rebuild")]
    static extern void Rebuild200(EditorScreen e);
    [UnsafeAccessor(UnsafeAccessorKind.Field,Name="_overlay")]
    static extern ref EditorOverlay Overlay200(EditorScreen e);
    [UnsafeAccessor(UnsafeAccessorKind.Field,Name="_mirrorMode")]
    static extern ref int Sym200(EditorScreen e);
    [UnsafeAccessor(UnsafeAccessorKind.Field,Name="_crewBtn")]
    static extern ref CheckButton Supply200(EditorScreen e);
    [UnsafeAccessor(UnsafeAccessorKind.Field,Name="_rmb")]
    static extern ref bool Right200(EditorScreen e);
    [UnsafeAccessor(UnsafeAccessorKind.Field,Name="_lmb")]
    static extern ref bool Left200(EditorScreen e);
    public static Blueprint SaveDeck200(Blueprint bp,EditorScreen editor)=>bp with{Deck=Hull199(editor).DraftDeck};
    public static void LoadDeck200(EditorScreen editor,Blueprint bp)
    {
        var h=Hull199(editor);
        Hull199(editor)=h with{DraftDeck=bp.Deck?.Shift(h,0,0)};
    }
    public static HullDef Slide200(HullDef next,EditorScreen editor,int x,int y)=>
        next with{DraftDeck=Hull199(editor).DraftDeck?.Shift(next,x,y)};

    static readonly ConditionalWeakTable<EditorScreen,DeckTools> deckTools=new();
    static void DeckSetup200(EditorScreen e,HFlowContainer row)
    {
        var tools=new DeckTools(e,row);
        deckTools.Add(e,tools);
        if(studioActive && pendingDesign is {} selection)
        {
            pendingDesign=null;
            Callable.From(()=>tools.OpenPlan(selection.id,selection.exterior)).CallDeferred();
        }
        if(Args().Contains("--autopilot")&&Args().Contains("--deck200"))
        {
            StillCapture(e,Args());
            Callable.From(()=>tools.Trial()).CallDeferred();
        }
    }
    public static bool DeckActive200(EditorScreen editor)=>deckTools.TryGetValue(editor,out var tools)&&tools.Active;
    static void DeckOff200(EditorScreen editor)
    {
        if(deckTools.TryGetValue(editor,out var tools)&&tools.Active)tools.Mode(0);
    }
    public static bool DeckInput200(EditorScreen e,InputEvent ev)=>
        deckTools.TryGetValue(e,out var tools)&&(tools.Active?tools.InputEvent(ev):tools.GroupKey(ev));
    public static void DrawDeck200(EditorOverlay overlay)
    {
        if(deckTools.TryGetValue(overlay.Editor,out var tools))tools.Draw(overlay);
    }

    sealed partial class DeckTools
    {
        readonly EditorScreen e;
        readonly Button[] modes=new Button[5];
        readonly Control[] buildTools;
        readonly Button testRoute;
        CellPoint? start,end;
        ShipDesign? inspected;
        List<CellPoint> path=new();
        int cutOff;
        string time="";
        readonly HBoxContainer doors,inks,marks,stores;
        readonly OptionButton layer=new(), category=new(),filter=new(),goods=new();
        readonly ColorPickerButton color=new(){Color=new Color("f45d4b"),EditAlpha=false,CustomMinimumSize=new(62,34)};
        readonly Button[] motifs=new Button[decals200.Length];
        readonly Button turn,flip;
        readonly Label hint;
        readonly List<GoodDef> catalog;
        int mode,motif=1,rot;
        bool flipped,drag,erase,remembered;
        (int x,int y)? last;
        internal bool Active=>mode!=0;
        HullDef Hull=>Hull199(e);
        ShipDesign? Design=>Build199(e).Design;
        DeckPlan Plan=>Hull.DraftDeck??DeckPlan.Empty;
        const float U=Units.PixelsPerUnit;
        internal DeckTools(EditorScreen editor,HFlowContainer row)
        {
            e=editor;
            buildTools=row.GetChildren().OfType<Control>().Skip(2)
                .Where(c=>c!=MirrorPicker200(e)).ToArray();
            catalog=Session.Data?.Economy.Goods.ToList()??new();
            HBoxContainer Strip()
            {
                var box=new HBoxContainer();
                box.AddThemeConstantOverride("separation",5);
                row.AddChild(box);
                return box;
            }
            Button Add(Node parent,string title,Action action,int width)
            {
                var b=Chip(parent,title,action,width);
                b.AddThemeFontSizeOverride("font_size",15);
                b.SizeFlagsHorizontal=Control.SizeFlags.ShrinkBegin;
                return b;
            }
            void Choice(HBoxContainer parent,OptionButton o,int width,params string[] texts)
            {
                o.CustomMinimumSize=new(width,34);o.FitToLongestItem=false;
                o.AddThemeFontSizeOverride("font_size",15);
                foreach(var text in texts)o.AddItem(text);
                parent.AddChild(o);
            }
            var tabs=Strip();
            row.MoveChild(tabs,0);
            var keys=new[]{"DOCKTOOLS","DOORS","DYE","STOCK","WSETS"};
            for(int i=0;i<keys.Length;i++)
            {
                int idx=i;
                modes[i]=Add(tabs,L(keys[i]),()=>Mode(idx),i==4?139:87);
            }
            doors=Strip();
            testRoute=Add(doors,L("WTEST"),()=>Refresh(),145);
            testRoute.ToggleMode=true;
            testRoute.TooltipText=L("WPICK");
            Add(doors,L("DAUTO"),()=>Single(Plan with{Doors=[]}),165);
            inks=Strip();
            Choice(inks,layer,138,L("BASE"),L("MARK")+" 1",L("MARK")+" 2",L("MARK")+" 3");
            layer.ItemSelected+=_=>Refresh();
            inks.AddChild(color);
            foreach(string hex in new[]{"e5eef1","172035","63829c","29dac7","448bff","955de2","f94969","ff8235","ffe260","7bcc48"}){
                var ink=new Color(hex);
                var sw=new Button{CustomMinimumSize=new(28,32),TooltipText="#"+hex,FocusMode=Control.FocusModeEnum.None};
                sw.AddThemeStyleboxOverride("normal",new StyleBoxFlat{BgColor=ink});
                sw.AddThemeStyleboxOverride("hover",new StyleBoxFlat{BgColor=ink.Lightened(.24f)});
                inks.AddChild(sw);
                sw.Pressed+=()=>color.Color=ink;
            }
            Add(inks,L("FULL"),()=>All(false),123);
            Add(inks,L("DRESET"),()=>All(true),134);
            marks=Strip();
            for(int i=0;i<motifs.Length;i++){
                int which=i;
                var b=Add(marks,"",()=>{motif=which;Refresh();},36);
                b.Icon=GridTexture(decals200[i]);b.ExpandIcon=true;
                b.IconAlignment=HorizontalAlignment.Center;
                b.AddThemeConstantOverride("icon_max_width",26);
                motifs[i]=b;
            }
            turn=Add(marks,L("TURN"),()=>Turn(),143);
            flip=Add(marks,L("FLIP")+"  F",()=>Flip(),122);
            stores=Strip();
            Choice(stores,category,193,L("DRACK"),L("DKIND"));
            Choice(stores,goods,230,L("ANY"));
            foreach(var item in catalog)goods.AddItem(Good200(item.Id));
            Choice(stores,filter,180,L("ANY"),L("SUP1"),L("SUP2"),L("SUP3"),L("SUP4"));
            category.ItemSelected+=_=>Refresh();
            ExtraTools(row);
            hint=Caption(row,"",15,blue);
            hint.CustomMinimumSize=new(688,26);
            DrawButton199(e).Toggled+=on=>{if(on&&Active)Mode(0);};
            Refresh();
        }
        void Turn(){rot=(rot+1)%4;Refresh();}
        void Flip(){flipped=!flipped;Refresh();}
        internal void Mode(int next)
        {
            mode=next;
            drag=false;remembered=false;last=null;
            Left200(e)=Right200(e)=false;
            if(Active)
            {
                Cancel199(e);
                DrawButton199(e).ButtonPressed=false;
                Supply200(e).ButtonPressed=false;
                if(drafts.TryGetValue(e,out var draft)&&draft.Awaiting)draft.Start();
            }
            Status199(e).Text="";
            Refresh();
        }
        void Refresh()
        {
            for(int i=0;i<modes.Length;i++)Accent(modes[i],i==mode,mint);
            foreach(var tool in buildTools)tool.Visible=!Active;
            ExtraRefresh();
            Accent(testRoute,testRoute.ButtonPressed,mint);
            doors.Visible=mode==1;
            inks.Visible=mode==2;
            marks.Visible=mode==2&&layer.Selected>0;
            stores.Visible=mode==3;
            goods.Visible=category.Selected==0;
            filter.Visible=!goods.Visible;
            turn.Text=L("TURN")+" "+rot*90+"° R";
            Accent(flip,flipped,gold);
            for(int i=0;i<motifs.Length;i++)Accent(motifs[i],i==motif,gold);
            hint.Visible=Active;
            hint.Modulate=blue;
            hint.Text=L(mode switch{1=>testRoute.ButtonPressed?"WPICK":"DHINT",2=>"DPAINT",4=>"WTIP",_=>goods.Visible?"DSLOT":"DSUPPLY"});
            hint.TooltipText=hint.Text;
            Overlay200(e)?.QueueRedraw();
        }
        void Single(DeckPlan next){remembered=false;Commit(next);remembered=false;}
        void Commit(DeckPlan next)
        {
            if(!remembered){Remember199(e);remembered=true;}
            var camera=Camera199(e);
            var pos=camera.Position;
            Hull199(e)=Hull with{DraftDeck=next.Compact()};
            Rebuild200(e);
            camera.Position=pos;
            Overlay200(e).QueueRedraw();
            Status199(e).Text="";
        }
        void All(bool clear)
        {
            int z=layer.Selected;
            var a=Plan.Paint.Where(p=>p.Layer!=z).ToList();
            if(!clear)for(int y=0;y<Hull.Height;y++)for(int x=0;x<Hull.Width;x++)
                if(Hull.IsCell(x,y))a.Add(Stamp(x,y,false,false));
            Single(Plan with{Paint=a.ToArray()});
        }
        Mark Stamp(int x,int y,bool mx,bool my)
        {
            int r=mx?-rot:rot;
            if(my)r=2-r;
            return new Mark(x,y,layer.Selected,RGB200(color.Color),layer.Selected==0?0:motif,(r+4)%4,flipped^mx^my);
        }
        IEnumerable<(int x,int y,bool mx,bool my)> Points(int x,int y)
        {
            int sym=Sym200(e),ox=Hull.Width-1-x,oy=Hull.Height-1-y;
            yield return(x,y,false,false);
            if((sym&1)!=0&&oy!=y)yield return(x,oy,false,true);
            if((sym&2)!=0&&ox!=x)yield return(ox,y,true,false);
            if(sym==3&&ox!=x&&oy!=y)yield return(ox,oy,true,true);
        }
        static Bulkhead Nearest(CellPoint p,bool open)
        {
            int x=(int)MathF.Floor(p.X),y=(int)MathF.Floor(p.Y);
            float dx=p.X-x-.5f,dy=p.Y-y-.5f;
            return Math.Abs(dx)>Math.Abs(dy)?new(x+(dx<0?-1:0),y,false,open):new(x,y+(dy<0?-1:0),true,open);
        }
        void Door(CellPoint pos,bool remove,bool reset)
        {
            if(Design is not {} d)return;
            var map=Doors.For(d);
            if(testRoute.ButtonPressed)
            {
                if(remove){start=end=null;inspected=null;return;}
                int x=(int)MathF.Floor(pos.X),y=(int)MathF.Floor(pos.Y);
                if(!map.Walkable(x,y)){Status199(e).Text=L("WBLOCK");return;}
                var point=new CellPoint(x+.5f,y+.5f);
                if(start==null||end!=null){start=point;end=null;}
                else end=point;
                inspected=null;
                return;
            }
            var edge=Nearest(pos,!remove);
            if(!Doors.CanPlace(map,edge)){Status199(e).Text=L("DWALL");return;}
            if(!reset&&remove&&Doors.Has(map,edge)&&!Doors.CanClose(map,edge)){Status199(e).Text=L("DFAIL");return;}
            var next=Plan;
            var closing = new List<Bulkhead>(4);
            foreach(var copy in Copies(edge)){
                if(!Doors.CanPlace(map,copy))continue;
                if(!reset&&(remove&&!Doors.Has(map,copy)||!remove&&Doors.Has(map,copy)))continue;
                next=next.Hatch(copy,reset);
                if (remove && !reset) closing.Add(copy);
            }
            if(next==Plan)return;
            // A mirrored pair may remove both exits even when either alone is safe.
            // Check the final topology before writing the undo entry.
            if (closing.Count > 1)
            {
                var preview = new ShipDesign(d.Blueprint with { Deck = next }, d.Hull, d.Parts, d.Stats);
                var proposed = Doors.For(preview);
                if (closing.Any(copy => Doors.Has(proposed, copy)))
                {
                    Status199(e).Text = L("DFAIL");
                    return;
                }
            }
            Single(next);
        }
        IEnumerable<Bulkhead> Copies(Bulkhead edge)
        {
            int sym=Sym200(e);
            var unique=new HashSet<Bulkhead>();
            for(int mask=0;mask<4;mask++)
            {
                if((sym&mask)!=mask)continue;
                var copy=edge with{
                    X=(mask&2)==0?edge.X:Hull.Width-1-edge.X2,
                    Y=(mask&1)==0?edge.Y:Hull.Height-1-edge.Y2};
                if(unique.Add(copy))yield return copy;
            }
        }
        float previewTime;
        void Passage(EditorOverlay overlay,ShipDesign d,Vector2 origin)
        {
            var map=Doors.For(d);
            if(inspected!=d)
            {
                inspected=d;
                previewTime=0;
                cutOff=d.Parts.Where((p,i)=>map.Room[i]&&!map.Accessible(p.CellCenter)).Count();
                path=start is {} a && end is {} b?Logistics.Path(d,a,b,true):new();
                time=end==null?"":path.Count==0?L("WBLOCK"):$"{Logistics.TravelSeconds(d,start!.Value,path):0.00} {L("WSEC")}";
            }
            var text=(cutOff==0?L("WACCESS"):L("WLOST")+"  "+cutOff)+"   "+time+"   ·   "+L(testRoute.ButtonPressed?"WPICK":"DHINT");
            if(hint.Text!=text){hint.Text=text;hint.TooltipText=text;hint.Modulate=cutOff>0?new Color("ff8794"):blue;}
            CutOff200(overlay,d,origin,U);
            Vector2? walker = null;
            float heading = 0;
            Vector2 At(CellPoint p)=>origin+new Vector2(p.X,p.Y)*U;
            if(start is {} first)
            {
                var prev=At(first);
                Boundary(overlay, prev, U * .32f, mint, "focus");
                foreach(var p in path){Route199(overlay,prev,At(p),mint,1);prev=At(p);}
                if(end is {} goal)Boundary(overlay, At(goal), U * .32f, path.Count > 0 ? gold : new Color("ff926c"), "focus");
                if(path.Count>0)
                {
                    previewTime += (float)overlay.GetProcessDeltaTime();
                    float distance = previewTime * Logistics.Speed;
                    overlay.QueueRedraw();
                    float length=Logistics.TravelSeconds(d,first,path)*Logistics.Speed;
                    distance%=Math.Max(.001f,length);
                    var lastPoint=first;
                    foreach(var p in path)
                    {
                        float segment=.5f*(1/Logistics.WalkFactor(d,lastPoint)+1/Logistics.WalkFactor(d,p));
                        if(distance<segment)
                        {
                            var pos=At(lastPoint).Lerp(At(p),distance/segment);
                            walker = pos;
                            heading = (At(p) - At(lastPoint)).Angle();
                            break;
                        }
                        distance-=segment;
                        lastPoint=p;
                    }
                }
            }
            Walls200(overlay,d,origin,U,true,walker,showPassages:!testRoute.ButtonPressed);
            if (walker is {} here)
                CourierArt.DrawSuit(overlay, here, U * .50f, heading, gold, poyraz:HasFleetArt(d));
            if(testRoute.ButtonPressed)return;
            foreach(var edge in Copies(Nearest(Cell200(e),true)))
            {
                if(!Doors.CanPlace(map,edge))continue;
                var c=origin+new Vector2(edge.X+(edge.Down?.5f:1),edge.Y+(edge.Down?1:.5f))*U;
                Door200(overlay,c,edge.Down,U*1.13f,Doors.Has(map,edge)?gold:mint);
            }
        }
        void Apply(int x,int y,bool room)
        {
            if(!Hull.IsCell(x,y))return;
            var d=Design;
            var next=Plan;
            var cells=new List<(int,int)>{(x,y)};
            if(room&&d!=null){
                int part=Doors.For(d).Owner[x,y];
                if(part>=0)cells=Logistics.CellsOf(d.Parts[part],Hull.Width,Hull.Height).ToList();
            }
            var seen=new HashSet<(int,int)>();
            foreach(var (a,b) in cells)
            foreach(var (cx,cy,mx,my) in Points(a,b)){
                if(!Hull.IsCell(cx,cy)||!seen.Add((cx,cy)))continue;
                if(mode==2)
                {
                    var mark=Stamp(cx,cy,mx,my);
                    if(erase?!next.Paint.Any(p=>p.X==cx&&p.Y==cy&&p.Layer==mark.Layer):next.Paint.Contains(mark))continue;
                    next=next.Brush(mark,erase);
                }
                else if(mode==3&&d!=null)
                {
                    int i=Doors.For(d).Owner[cx,cy];
                    if(i<0)continue;
                    var p=d.Parts[i];
                    if(category.Selected==0)
                    {
                        if(p.Def.Cargo<=0)continue;
                        string? id=erase||goods.Selected<=0?null:catalog[goods.Selected-1].Id;
                        next=next.Reserve(cx,cy,id);
                    }
                    else
                    {
                        int kind=erase?0:filter.Selected;
                        if(!RoomStores.IsSource(p.Def)||kind is >0 and <4 && RoomStores.Limit(p.Def,kind)==0)continue;
                        next=next.Filter((int)p.CX,(int)p.CY,kind);
                    }
                }
            }
            if(next!=Plan)Commit(next);
            else if(mode==3)Status199(e).Text=L(category.Selected==0?"DGOOD":"BADKIND");
        }
        void Stroke(CellPoint p,bool room)
        {
            int x=(int)MathF.Floor(p.X),y=(int)MathF.Floor(p.Y);
            if(last==(x,y))return;
            var prev=last;
            last=(x,y);
            if(prev is {} start&&!room)
            {
                int n=Math.Max(Math.Abs(x-start.x),Math.Abs(y-start.y));
                if(n<100)for(int k=1;k<n;k++)Apply((int)MathF.Round(start.x+(x-start.x)*k/(float)n),(int)MathF.Round(start.y+(y-start.y)*k/(float)n),false);
            }
            Apply(x,y,room);
        }
        internal bool InputEvent(InputEvent ev)
        {
            if(Intro199(e)?.Visible==true)return false;
            if(ev is InputEventKey {Pressed:true,Echo:false} key)
            {
                if(e.GetViewport().GuiGetFocusOwner() is LineEdit)return false;
                if(key.CtrlPressed)return key.Keycode is not (Key.Z or Key.Y);
                if(key.Keycode==Key.Escape){Mode(0);return true;}
                if(mode==2&&key.Keycode is Key.R or Key.E){Turn();return true;}
                if(mode==2&&key.Keycode==Key.Q){rot=(rot+3)%4;Refresh();return true;}
                if(mode==2&&key.Keycode==Key.F){Flip();return true;}
                if(key.Keycode is Key.Delete or Key.Backspace or Key.R or Key.F or Key.E or Key.Q or Key.U)return true;
                return false;
            }
            if(ev is InputEventMouseMotion motion)
            {
                if(drag&&!motion.ButtonMask.HasFlag(erase?MouseButtonMask.Right:MouseButtonMask.Left))drag=false;
                if(!drag)boxStart=null;
                if(drag&&boxStart==null)Stroke(Cell200(e),motion.ShiftPressed);
                Overlay200(e).QueueRedraw();
                return drag;
            }
            if(ev is not InputEventMouseButton {ButtonIndex:MouseButton.Left or MouseButton.Right} click)return false;
            drag=false;remembered=false;last=null;
            if(boxStart is {} anchor && !click.Pressed)
            {
                boxStart=null;
                var tip=Cell200(e);
                PaintCells(Box(anchor,tip),erase,anchor,tip);
                Overlay200(e).QueueRedraw();
                return true;
            }
            boxStart=null;
            if(!click.Pressed)return true;
            var pos=Cell200(e);
            erase=click.ButtonIndex==MouseButton.Right;
            if(mode==1){Door(pos,erase,click.ShiftPressed);return true;}
            if(mode==4)return true;
            if(mode==2 && !click.AltPressed && (click.CtrlPressed||boxBrush.ButtonPressed||lineBrush.ButtonPressed)){boxStart=pos;drag=true;return true;}
            if(mode==2&&click.AltPressed)
            {
                var pick=Plan.Paint.LastOrDefault(m=>m.X==Math.Floor(pos.X)&&m.Y==Math.Floor(pos.Y)&&m.Layer==layer.Selected);
                if(pick.X==Math.Floor(pos.X)&&pick.Y==Math.Floor(pos.Y)&&pick.Layer==layer.Selected&&Plan.Paint.Contains(pick)){
                    color.Color=FromRGB200(pick.Rgb);
                    motif=pick.Motif;rot=pick.Turn;flipped=pick.Flip;Refresh();
                }
                return true;
            }
            drag=true;Stroke(pos,click.ShiftPressed);
            return true;
        }
        internal void Draw(EditorOverlay overlay)
        {
            if(Hull is null)return;
            var origin=new Vector2(-Hull.Width*.5f,-Hull.Height*.5f)*U;
            var d=Design;
            bool outside=skin200.Visible&&skin200.ButtonPressed;
            if(d!=null && HasFleetArt(Plan.Finish) && !outside)FleetWalls(overlay,d,origin,U);
            Illuminate(overlay,outside&&mode==0?d:null,origin,U,1);
            if(d!=null&&outside)Exterior200(overlay,d,origin,U,1);
            if(d!=null&&outside&&mode==0)FleetShell(overlay,d,origin,U,1);
            if(d!=null&&outside&&mode==0)HullRelief(overlay,d,origin,U,1);
            Paint200(overlay,Hull,Plan,origin,U,exterior:outside||mode==2?1:0);
            if(d!=null&&outside&&mode==0)FinishPlates(overlay,d,origin,U,1);
            if(mode==1&&d!=null)
            {
                Passage(overlay,d,origin);
            }
            else if(mode==0&&d!=null)
            {
                if (!outside) Walls200(overlay,d,origin,U,false);
                if(reviewPanel?.Visible==true)DrawReview(overlay,d,origin);
                else CutOff200(overlay,d,origin,U);
            }
            else if(mode==3&&d!=null)StoreOverlay200(overlay,d,origin,U,category.Selected==0);
            if(mode is 2 or 3)
            {
                var cursor=Cell200(e);
                if(mode==2&&boxStart is {} anchor)
                {
                    foreach(var (a,b) in Box(anchor,cursor))
                    foreach(var (x,y,mx,my) in Points(a,b))
                    {
                        char ch=Hull.CellAt(x,y);
                        if(ch=='.')continue;
                        var r=new Rect2(origin+new Vector2(x,y)*U,new(U,U));
                        var tone=Blend(a,b,anchor,cursor);
                        overlay.DrawTextureRect(Mask200(Stamp(x,y,mx,my),ch),r,false,new Color(erase?Colors.Red:tone,.62f));
                    }
                    return;
                }
                foreach(var (x,y,mx,my) in Points((int)Math.Floor(cursor.X),(int)Math.Floor(cursor.Y)))
                {
                    char c=Hull.CellAt(x,y);
                    if(c=='.')continue;
                    var r=new Rect2(origin+new Vector2(x,y)*U,new(U,U));
                    if(mode==2&&!drag)overlay.DrawTextureRect(Mask200(Stamp(x,y,mx,my),c),r,false,new Color(color.Color,.52f));
                    GridRuns.Border(overlay,r,mint,U*.05f);
                }
            }
        }
        [UnsafeAccessor(UnsafeAccessorKind.Method,Name="LoadBlueprint")]
        static extern void Load(EditorScreen screen,Blueprint bp);
        [UnsafeAccessor(UnsafeAccessorKind.Method,Name="CurrentBlueprint")]
        static extern Blueprint Current(EditorScreen screen);
        static bool leftForTrial;
        void CenterPlan() => Camera199(e).Position = new Vector2(12,-1.6f*U);
        internal void OpenPlan(string id,bool outside)
        {
            Intro199(e)?.Hide();
            Load(e,fleet.Single(bp=>bp.Id==id));
            CenterPlan();
            Mode(0);
            skin200.ButtonPressed=outside;
            Overlay200(e).QueueRedraw();
            if(Args().Contains("--autopilot"))GD.Print($"HANGAR studio finish={Plan.Finish} valid={Build199(e).IsValid}");
        }
        internal void Trial()
        {
            Demo199(e)=false;
            var data=Session.Data??throw new InvalidDataException("Session.Data");
            Intro199(e)?.Hide();
            void Check(bool ok,string name)
            {
                GD.Print($"DECK {name} ok={ok} marks={Plan.Paint.Length} doors={Plan.Doors.Length} cargo={Plan.Bins.Length}");
                if(!ok)throw new InvalidDataException(name);
            }
            if(leftForTrial)
            {
                Check(Plan.Paint.Length>0&&Plan.Doors.Length>0&&Plan.Bins.Length>0,"returned");
                return;
            }
            foreach(var plan in fleet)
            {
                var build=ShipBuilder.Build(plan,data.Catalog);
                GD.Print("PLAN "+plan.Id+" "+string.Join(" ",build.Issues));
                Check(build.IsValid,plan.Id);
                if(Args().Contains("--design200="+plan.Id[5..])){
                    Load(e,plan);
                    if(HasFleetArt(Plan.Finish))CenterPlan();
                    bool outside=Args().Contains("--show-hull");
                    Mode(outside||Args().Contains("--show-deck")?0:1);
                    skin200.ButtonPressed=outside;
                    var flow=Args().FirstOrDefault(arg=>arg.StartsWith("--routes=",StringComparison.Ordinal));
                    if(flow!=null)
                    {
                        Mode(0);
                        mapFilter=flow[9..] switch {"energy"=>RouteAtlas.Filter.Energy,"ordnance"=>RouteAtlas.Filter.Ordnance,
                            "crew"=>RouteAtlas.Filter.Response,"all"=>RouteAtlas.Filter.Combined,
                            _=>throw new ArgumentException(flow)};
                        OpenReview(2);
                    }
                    if(!outside && Args().Contains("--feed-map"))Supply200(e).ButtonPressed=true;
                    Overlay200(e).QueueRedraw();
                    if(Args().Contains("--deck-fly"))Fly199(e);
                    return;
                }
            }
            Load(e,data.Blueprints.First(b=>b.Id=="heavy_hauler"));
            Axis199(e,0);
            void Click(float x,float y,bool right=false,bool shift=false)
            {
                Mouse199(e)=new(x,y);
                using var ev=new InputEventMouseButton{ButtonIndex=right?MouseButton.Right:MouseButton.Left,ShiftPressed=shift,Pressed=true};
                DeckInput200(e,ev);
                ev.Pressed=false;DeckInput200(e,ev);
            }
            var d=Design!;
            var map=Doors.For(d);
            Bulkhead? candidate=null;
            for(int y=0;y<Hull.Height;y++)for(int x=0;x<Hull.Width;x++)
            foreach(bool down in new[]{true,false}){
                var door=new Bulkhead(x,y,down,true);
                if(Doors.CanPlace(map,door)&&!Doors.Has(map,door))candidate=door;
            }
            var edge=candidate!.Value;
            Mode(1);
            Click(edge.X+(edge.Down?.5f:.98f),edge.Y+(edge.Down?.98f:.5f));
            Check(Doors.Has(Doors.For(Design!),edge)&&Plan.Doors.Length==1,"open");
            Click(edge.X+(edge.Down?.5f:.98f),edge.Y+(edge.Down?.98f:.5f),true);
            Check(!Doors.Has(Doors.For(Design!),edge),"remove");
            Undo199(e);Check(Doors.Has(Doors.For(Design!),edge),"undo door");
            Mode(2);
            layer.Select(0);color.Color=new Color("23466e");All(false);
            int baseCount=Plan.Paint.Length;
            layer.Select(1);Refresh();color.Color=new Color("ff9e38");motif=4;
            Axis199(e,1);
            Click(3.5f,1.5f);
            Check(Plan.Paint.Length>baseCount,"mirrored stamp");
            Undo199(e);Check(Plan.Paint.Length==baseCount,"undo decals");
            Redo199(e);Check(Plan.Paint.Length>baseCount,"redo decals");
            PaintCells(Box(new(1,2),new(4,3)),false);
            Check(Plan.Paint.Any(p=>p.Layer==1&&p.X==4&&p.Y==2),"box paint");
            Undo199(e);
            for(int x=1;x<Hull.Width;x++){
                int y=0;while(y<Hull.Height&&!Hull.IsCell(x,y))y++;
                if(y>=Hull.Height)continue;
                motif=x%4==0?4:7;
                color.Color=new Color(x%4==0?"ff9436":"26f1c9");
                Click(x+.5f,y+.5f);
            }
            Axis199(e,0);
            layer.Select(2);motif=6;color.Color=new Color("f7fbff");Click(3.5f,1.5f);
            Mode(3);goods.Select(1);
            var p=d.Parts.First(p=>p.Def.Cargo>0);
            Click(p.CX,p.CY,false,true);
            Check(Plan.Bins.Length>=2,"reserve room");
            category.Select(1);filter.Select(2);Refresh();
            p=d.Parts.First(p=>p.Def.Category==PartCategory.Reactor);
            Click(p.CX,p.CY);
            Check(Plan.Stores.Length==1,"supply filter");
            var bp=Current(e);
            var exported=BlueprintShare.Export(bp);
            var saved=BlueprintShare.Import(exported,data.Catalog,Array.Empty<string>()).Blueprint!;
            Load(e,saved);
            Check(Plan.Doors.Length==1&&Plan.Paint.Length>baseCount&&Plan.Bins.Length>=2&&Plan.Stores.Length==1,"reload");
            var args=Args();
            if(args.Contains("--show-doors")){
                Mode(1);
                testRoute.ButtonPressed=true;
                Click(1.5f,2.5f);Click(7.5f,4.5f);
                Check(start!=null&&end!=null&&Logistics.Path(Design!,start.Value,end.Value,true).Count>0,"passage");
            }
            else if(args.Contains("--show-stock")){category.Select(0);Mode(3);}
            else if(args.Contains("--show-feed")){category.Select(1);Mode(3);}
            else Mode(2);
            Mouse199(e)=new(-50,-50);
            Overlay200(e).QueueRedraw();
            if(args.Contains("--show-groups")){Selection200(e).AddRange(Take199(e).parts.Take(4));Mode(4);SaveGroup();UseGroup();Check(Carry199(e).Count==4,"group");Cancel199(e);Mode(4);}
            if(args.Contains("--deck-fly")){leftForTrial=true;Fly199(e);}
        }
    }
}
