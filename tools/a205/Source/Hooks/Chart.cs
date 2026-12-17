using Godot;
using Uzay.Game;
using Uzay.Sim;
using Uzay.Sim.World;
using System.Runtime.CompilerServices;
using Cell=System.Numerics.Vector2;

namespace SpaceNext;
public static partial class Hooks
{
    [UnsafeAccessor(UnsafeAccessorKind.Field,Name="_nav")]
    static extern ref Cell? Navigator(Main main);
    static string PortType(Station st) => WorldDecor.DemoStationKind ?? st.Grid.Kind;
    static readonly ConditionalWeakTable<Control,SystemChart> charts=new();
    public static void Chart199(GalaxyMap map,Control canvas,Simulation sim)
    {
        var chart=charts.GetValue(canvas,c=>new SystemChart(map,c));
        chart.Open(sim);
    }

    sealed class SystemChart
    {
        readonly GalaxyMap map;
        readonly Button toggle,plot;
        readonly Control overlay,sky;
        readonly VBoxContainer list;
        readonly Label title,detail,distance,classification;
        readonly Control preview;
        readonly List<(Cell pos,string art,string label,Button b,Gate? gate)> marks=new();
        readonly List<Vector2> plotted=new();
        Simulation sim=null!;
        int picked;
        float gatePhase;
        bool orbits=true;
        float zoom=1;
        Vector2 pan;
        bool dragging;
        Vector2 anchor;
        int press=-1;

        internal SystemChart(GalaxyMap galaxy,Control canvas)
        {
            map=galaxy;
            var top=canvas.GetChildren().OfType<HBoxContainer>().First();
            toggle=Chip(top,L("ORBIT"),()=>{overlay!.Show();sky!.QueueRedraw();},170);
            top.MoveChild(toggle,1);
            Accent(toggle,true,mint);
            overlay=new Control{AnchorRight=1,AnchorBottom=1,Visible=false,MouseFilter=Control.MouseFilterEnum.Stop};
            canvas.AddChild(overlay);
            var baseColor=new ColorRect{AnchorRight=1,AnchorBottom=1,Color=new Color("050c18"),MouseFilter=Control.MouseFilterEnum.Ignore};
            overlay.AddChild(baseColor);
            var bg=new TextureRect{AnchorRight=1,AnchorBottom=1,Texture=GridArt.Get("sky"),ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode=TextureRect.StretchModeEnum.KeepAspectCovered,MouseFilter=Control.MouseFilterEnum.Ignore,Modulate=new Color("aabbd9")};
            overlay.AddChild(bg);
            var row=new HBoxContainer{AnchorRight=1,AnchorBottom=1,OffsetLeft=32,OffsetTop=28,OffsetRight=-32,OffsetBottom=-28};
            row.AddThemeConstantOverride("separation",22);
            overlay.AddChild(row);
            var left=new VBoxContainer{SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
            row.AddChild(left);
            var header=new HBoxContainer();
            left.AddChild(header);
            title=Caption(header,"",26);
            title.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
            title.SizeFlagsStretchRatio=3;
            var button=Chip(header,L("ORBITS"),()=>{orbits=!orbits;sky!.QueueRedraw();},120);
            button.ToggleMode=true;
            button.ButtonPressed=true;
            Chip(header,"‹   "+L("EXIT_CHART"),overlay.Hide,125);
            sky=new Control{SizeFlagsVertical=Control.SizeFlags.ExpandFill,ClipContents=true};
            left.AddChild(sky);
            sky.Draw+=Draw;
            sky.GuiInput+=Input;
            var motion = new Godot.Timer { WaitTime = 1.0 / 16.0, ProcessMode = Node.ProcessModeEnum.Always };
            sky.AddChild(motion);
            sky.VisibilityChanged += () =>
            {
                if (sky.IsVisibleInTree()) motion.Start();
                else motion.Stop();
            };
            motion.Timeout += () =>
            {
                if (picked < 0 || picked >= marks.Count || marks[picked].gate is not { } gate ||
                    GateClosure.Blocks(sim, gate)) return;
                gatePhase = (gatePhase + .055f) % Mathf.Tau;
                sky.QueueRedraw();
                preview?.QueueRedraw();
            };
            Caption(left,L("ZOOM"),15,blue);
            var side=new PanelContainer{CustomMinimumSize=new(353,0)};
            side.AddThemeStyleboxOverride("panel",Surface("0a1728f5","27516a",2));
            row.AddChild(side);
            var box=new VBoxContainer();
            box.AddThemeConstantOverride("separation",8);
            side.AddChild(box);
            Chip(box,TranslationServer.Translate("MAP_CLOSE"),map.Close,154);
            preview=new Control{CustomMinimumSize=new(0,135),TextureFilter=CanvasItem.TextureFilterEnum.LinearWithMipmaps};
            box.AddChild(preview);
            preview.Draw+=()=>
            {
                if(picked<0 || picked>=marks.Count)return;
                var mark=marks[picked];
                var c=preview.Size*.5f;
                var bounds=Square196(c,preview.Size.Y-5);
                GridRuns.Fill(preview,new(Vector2.Zero,preview.Size),new Color("081324"));
                if(mark.gate is {} gate)StarGates.Preview(preview,c,sim,gate,gatePhase,preview.Size.Y-5);
                else preview.DrawTextureRect(GridArt.Get(mark.art),bounds,false);
            };
            detail=Caption(box,"",20,gold);
            classification=Caption(box,"",16,mint);
            distance=Caption(box,"",16);
            var scroll=new ScrollContainer{HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled,SizeFlagsVertical=Control.SizeFlags.ExpandFill};
            box.AddChild(scroll);
            list=new VBoxContainer{SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
            scroll.AddChild(list);
            plot=Chip(box,L("PLOT"),Plot);
            plot.TooltipText=L("LOCAL_GUIDE");
            Accent(plot,true,mint);
        }
        void Plot()
        {
            if(picked<0 || map.GetParent() is not Main main)return;
            Navigator(main)=marks[picked].pos;
            map.Close();
        }
        void Pick(int i)
        {
            picked=i;
            for(int j=0;j<marks.Count;j++)Accent(marks[j].b,i==j,gold);
            plot.Disabled=i<0;
            detail.Text=i<0?"":marks[i].label;
            detail.TooltipText=detail.Text;
            classification.Text="";
            classification.Modulate=mint;
            if(i>=0 && marks[i].gate is {} gate)
            {
                bool blocked=GateClosure.Blocks(sim,gate),closed=GateClosure.IsClosed(sim,gate);
                classification.Text=L("CHART_GATE")+"   /   "+L(blocked?"CHART_LOCKED":closed?"CHART_PASS":"CHART_READY");
                classification.Modulate=blocked?new Color("ff8269"):closed?gold:mint;
            }
            else if(i>=0 && i<sim.CurrentSystem.Stations.Count)
                classification.Text=L("CHART_PORT")+"   /   "+L("CHART_LEVEL")+" "+sim.CurrentSystem.Stations[i].Level;
            preview.QueueRedraw();
            distance.Text=i>=0 && sim.PlayerShip is {} p?L("DISTANCE")+"   "+System.Numerics.Vector2.Distance(p.Position,marks[i].pos).ToString("0"):"";
            sky.QueueRedraw();
        }
        void Add(Cell p,string art,string text,Gate? gate=null)
        {
            int i=marks.Count;
            var b=Chip(list,text,()=>Pick(i));
            b.CustomMinimumSize=new(0,46);
            b.Alignment=HorizontalAlignment.Left;
            b.Icon=GridArt.Get(art);
            if (gate != null)
            {
                var color = StarGates.ChartColor(sim, gate).Lightened(.18f);
                foreach (var state in new[]{"icon_normal_color", "icon_hover_color", "icon_pressed_color", "icon_focus_color"})
                    b.AddThemeColorOverride(state, color);
            }
            b.AddThemeConstantOverride("icon_max_width",34);
            b.TooltipText=text;
            marks.Add((p,art,text,b,gate));
        }
        internal void Open(Simulation current)
        {
            sim=current;
            overlay.Hide();zoom=1;pan=Vector2.Zero;dragging=false;press=-1;
            var sys=sim.CurrentSystem;
            title.Text=sys.Name+"    /    "+L("ORBIT");
            marks.Clear();plotted.Clear();
            foreach(var n in list.GetChildren())n.QueueFree();
            Caption(list,L("PORT")+"   /   "+sys.Stations.Count,18,mint);
            foreach(var st in sys.Stations)Add(st.Position,"station_"+PortType(st),WorldDecor.StationName(st));
            Caption(list,L("GATES")+"   /   "+sys.Gates.Count,18,blue);
            foreach(var g in sys.Gates)
            {
                var s=sim.Galaxy[g.ToSystem];
                Add(g.Position,"gate",s.Known||s.Visited?s.Name:"?",g);
            }
            if(sim.MainStory.Echo is {Active:true,Pinned:true} echo && EchoLog.Destination(sim)==sys.Id)
            {
                Caption(list,L("E_TITLE"),18,gold);
                Add(EchoLog.Point(sim),"echo",L(EchoLog.Key(echo)));
            }
            Pick(marks.Count-1);
            if(Args().Contains("--autopilot") && Args().Contains("--chart-demo"))
            {
                overlay.Show();
                if(Args().Contains("--chart-port") && sys.Stations.Count>0)Pick(0);
                if(Args().Contains("--chart-locked"))
                {
                    int choice=marks.FindIndex(m=>m.gate is {} g && GateClosure.Blocks(sim,g));
                    if(choice>=0)Pick(choice);
                }
                if(Args().Contains("--nav-selftest"))Callable.From(()=>{
                    Plot();
                    GD.Print($"NAV marked={Navigator((Main)map.GetParent())==marks[picked].pos} chartClosed={!map.IsOpen}");
                }).CallDeferred();
            }
        }
        void Input(InputEvent evt)
        {
            if(evt is not InputEventMouse m)return;
            if(evt is InputEventMouseButton {Pressed:true} wheel && wheel.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
            {
                float z=Mathf.Clamp(zoom*(wheel.ButtonIndex==MouseButton.WheelUp?1.25f:.8f),1,6);
                var offset=m.Position-sky.Size*.5f;
                pan=z==1?Vector2.Zero:offset-(offset-pan)*(z/zoom);
                zoom=z;sky.QueueRedraw();return;
            }
            int i=-1;
            float best=26;
            for(int j=0;j<plotted.Count;j++){
                float dist=plotted[j].DistanceTo(m.Position);
                if(dist<best){best=dist;i=j;}
            }
            if(m is InputEventMouseMotion motion && motion.ButtonMask.HasFlag(MouseButtonMask.Left)){
                if(m.Position.DistanceTo(anchor)>4)dragging=true;
                if(dragging){pan+=motion.Relative;sky.QueueRedraw();}
            }
            sky.TooltipText=i<0?"":marks[i].label;
            sky.MouseDefaultCursorShape=i<0?Control.CursorShape.Arrow:Control.CursorShape.PointingHand;
            if(evt is not InputEventMouseButton {ButtonIndex:MouseButton.Left} click)return;
            if(click.DoubleClick){zoom=1;pan=Vector2.Zero;press=-1;sky.QueueRedraw();return;}
            if(click.Pressed){anchor=m.Position;dragging=false;press=i;}
            else if(i>=0 && i==press && !dragging)Pick(i);
        }
        void Draw()
        {
            var sys=sim.CurrentSystem;
            var star=sys.StarPosition;
            var player=sim.PlayerShip?.Position??star;
            var size=sky.Size;
            if(size.X<100||size.Y<100)return;
            ChartGrid(sky,size);
            // A single uniform scale preserves true distances. Fit the actual
            // bounds rather than wasting half the screen on an empty hemisphere.
            var low=System.Numerics.Vector2.Min(star,player);
            var high=System.Numerics.Vector2.Max(star,player);
            void Include(Cell pos,float radius=0)
            {
                low=System.Numerics.Vector2.Min(low,pos-new Cell(radius)); high=System.Numerics.Vector2.Max(high,pos+new Cell(radius));
            }
            foreach(var m in marks)Include(m.pos);
            foreach(var p in sys.Planets)Include(star,p.Orbit);
            foreach(var z in sys.Weather)Include(z.Center,z.Radius);
            var extent=System.Numerics.Vector2.Max(high-low,System.Numerics.Vector2.One);
            float scale=Mathf.Max(.01f,Mathf.Min((size.X-165)/extent.X,(size.Y-136)/extent.Y))*zoom;
            var mid=(low+high)*.5f;
            var center=size*.5f+pan+new Vector2(star.X-mid.X,star.Y-mid.Y)*scale;
            Vector2 P(Cell point)=>center+new Vector2(point.X-star.X,point.Y-star.Y)*scale;
            float gap=marks.Select(m=>P(m.pos).DistanceTo(center)).DefaultIfEmpty(130f).Min();
            float sun=Mathf.Clamp(gap*1.25f,45,123);
            var font=ThemeDB.FallbackFont;
            var occupied=new List<Rect2>{Square196(center,sun*.8f)};
            var viewport=new Rect2(Vector2.Zero,size);
            void Text(Vector2 point,string str,Color color,bool above=false,bool leader=false)
            {
                if(!viewport.HasPoint(point))return;
                float width=Mathf.Min(260,font.GetStringSize(str,HorizontalAlignment.Left,-1,16).X+10);
                float dx=width/2+33;
                foreach(var offset in new Vector2[]{new(0,above?-51:51),new(0,above?51:-51),new(dx,0),new(-dx,0),new(dx,-46),new(-dx,-46),new(dx,46),new(-dx,46),new(0,-84),new(0,84)})
                {
                    var box=new Rect2(point+offset-new Vector2(width/2,13),new Vector2(width,26));
                    if(!viewport.Encloses(box)||occupied.Any(other=>box.Intersects(other)))continue;
                    occupied.Add(box);
                    if(leader||offset.X!=0)
                    {
                        var edge=box.GetCenter()-new Vector2(Mathf.Sign(offset.X)*width*.5f,Mathf.Sign(offset.Y)*13);
                        GridRuns.Strip(sky,point+offset.Normalized()*17,edge,color,1.4f);
                    }
                    var at=box.Position+Vector2.Down*19;
                    sky.DrawStringOutline(font,at,str,HorizontalAlignment.Center,width,16,5,new Color("050d1c"));
                    sky.DrawString(font,at,str,HorizontalAlignment.Center,width,16,color);
                    return;
                }
            }
            var hazards=new List<(Vector2 point,string name,Color color)>();
            foreach(var z in sys.Weather)
            {
                bool solar=z.Kind=="solar";
                var color=solar?gold:blue;
                var at=P(z.Center);
                float radius=z.Radius*scale;
                sky.DrawTextureRect(GridTexture(solar?"solar":"mist"),Square196(at,radius*2),false,color);
                sky.DrawTextureRect(GridTexture("range"),Square196(at,radius*2),false,color);
                hazards.Add((at+Vector2.Down*radius,L(solar?"SOLAR":"FOG"),color));
            }
            if(orbits)
            {
                var ink=new Color("5981ab44");
                GridRuns.Strip(sky,new(0,center.Y),new(size.X,center.Y),ink);
                GridRuns.Strip(sky,new(center.X,0),new(center.X,size.Y),ink);
                foreach(var p in sys.Planets)
                    sky.DrawTextureRect(GridArt.Get("nav_orbit"),Square196(center,p.Orbit*scale*2),false,new Color("88bbe5b0"));
            }
            foreach(var p in sys.Planets)
            {
                var pos=center+Vector2.FromAngle(p.Angle)*p.Orbit*scale;
                occupied.Add(Square196(pos,Mathf.Clamp(p.Size*1.8f*Mathf.Sqrt(zoom),23,72)));
                string art=p.Type switch {"gas"=>"giant","lava"=>"lava","ice"=>"frozen",_=>"planet"};
                sky.DrawTextureRect(GridArt.Get(art),Square196(pos,Mathf.Clamp(p.Size*1.8f*Mathf.Sqrt(zoom),23,72)),false);
            }
            sky.DrawTextureRect(GridArt.Get("star"),Square196(center,sun),false);
            var here=P(player);
            if(picked>=0)
            {
                var endpoint = P(marks[picked].pos);
                if(endpoint.DistanceTo(here)>40)
                {
                    var dest=endpoint.MoveToward(here,27);
                    var source=here.MoveToward(endpoint,11);
                    var route=marks[picked].gate is {} g && GateClosure.Blocks(sim,g)?new Color("ff7460"):gold;
                    NavDashes(sky,source,dest,route,2.4f,8,true);
                }
            }
            plotted.Clear();
            for(int i=0;i<marks.Count;i++)
            {
                var a=marks[i];var pos=P(a.pos);
                plotted.Add(pos);
                if(i==picked)sky.DrawTextureRect(GridArt.Get("nav_focus"),Square196(pos,79),false);
                if(a.gate is { } gate)
                    StarGates.Chart(sky,pos,sim,gate,i==picked,gatePhase);
                else
                    sky.DrawTextureRect(GridArt.Get(a.art),Square196(pos,58),false);
                occupied.Add(Square196(pos,i==picked?69:53));
            }
            float angle=sim.PlayerShip?.Angle??0;
            // A callout can move away from a crowded star or dock. Its origin
            // and the plotted course always remain at the real player coordinates.
            var pin=here;
            bool docked=occupied.Any(r=>r.Grow(16).HasPoint(here));
            if(docked)
            {
                foreach(var offset in new Vector2[]{new(58,-56),new(-58,-56),new(58,56),new(-58,56),new(84,0),new(-84,0)})
                {
                    var target=here+offset;
                    if(!viewport.Grow(-16).HasPoint(target)||occupied.Any(r=>r.Grow(16).HasPoint(target)))continue;
                    pin=target;
                    GridRuns.Strip(sky,here,pin,mint,1.5f);
                    GridRuns.Fill(sky,Square196(here,6),mint);
                    break;
                }
            }
            Mount197(sky,"pointer",Square196(pin,28),angle,mint);
            occupied.Add(Square196(pin,28));
            if(picked>=0)Text(plotted[picked],marks[picked].label,gold);
            Text(pin,L("SHIP"),mint,true,docked);
            for(int i=0;i<marks.Count;i++)
                if(i!=picked)Text(plotted[i],marks[i].label,marks[i].art=="gate"?blue:mint);
            foreach(var z in hazards)Text(z.point,z.name,z.color);
        }
    }
}
