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
    static string PortType(Station st) => st.Def.Id=="station_outpost" ? "frontier" : WorldDecor.StationArtKind(st);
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
        readonly Label title,detail,distance;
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
            var bg=new TextureRect{AnchorRight=1,AnchorBottom=1,Texture=GridTexture("sky"),ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,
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
            };
            Caption(left,L("ZOOM"),15,blue);
            var side=new PanelContainer{CustomMinimumSize=new(322,0)};
            side.AddThemeStyleboxOverride("panel",Surface("0a1728f5","27516a",2));
            row.AddChild(side);
            var box=new VBoxContainer();
            box.AddThemeConstantOverride("separation",12);
            side.AddChild(box);
            Chip(box,TranslationServer.Translate("MAP_CLOSE"),map.Close,154);
            var hint=Caption(box,L("LOCAL_GUIDE"),15);
            hint.AutowrapMode=TextServer.AutowrapMode.WordSmart;
            var scroll=new ScrollContainer{HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled,SizeFlagsVertical=Control.SizeFlags.ExpandFill};
            box.AddChild(scroll);
            list=new VBoxContainer{SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
            scroll.AddChild(list);
            detail=Caption(box,"",19,gold);
            distance=Caption(box,"",16);
            plot=Chip(box,L("PLOT"),Plot);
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
            distance.Text=i>=0 && sim.PlayerShip is {} p?L("DISTANCE")+"   "+System.Numerics.Vector2.Distance(p.Position,marks[i].pos).ToString("0"):"";
            sky.QueueRedraw();
        }
        void Add(Cell p,string art,string text,Gate? gate=null)
        {
            int i=marks.Count;
            var b=Chip(list,text,()=>Pick(i));
            b.CustomMinimumSize=new(0,54);
            b.Alignment=HorizontalAlignment.Left;
            b.Icon=gate==null?GridTexture(art):GridArt.Get(art);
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
            float reach=Mathf.Max(1,System.Numerics.Vector2.Distance(player,star));
            foreach(var a in marks)reach=Mathf.Max(reach,System.Numerics.Vector2.Distance(a.pos,star));
            foreach(var p in sys.Planets)reach=Mathf.Max(reach,p.Orbit);
            foreach(var z in sys.Weather)reach=Mathf.Max(reach,System.Numerics.Vector2.Distance(z.Center,star)+z.Radius);
            float scale=Mathf.Max(.01f,(Mathf.Min(size.X,size.Y)*.5f-56)/reach);
            scale*=zoom;
            var center=size*.5f+pan;
            Vector2 P(Cell point)=>center+new Vector2(point.X-star.X,point.Y-star.Y)*scale;
            var font=ThemeDB.FallbackFont;
            var occupied=new List<Rect2>{Square196(center,80)};
            var viewport=new Rect2(Vector2.Zero,size);
            void Text(Vector2 point,string str,Color color,bool above=false,bool leader=false)
            {
                if(!viewport.HasPoint(point))return;
                float width=Mathf.Min(260,font.GetStringSize(str,HorizontalAlignment.Left,-1,16).X+10);
                float dx=width/2+33;
                foreach(var offset in new Vector2[]{new(0,above?-37:37),new(0,above?37:-37),new(dx,0),new(-dx,0),new(dx,-37),new(-dx,-37)})
                {
                    var box=new Rect2(point+offset-new Vector2(width/2,13),new Vector2(width,26));
                    if(!viewport.Encloses(box)||occupied.Any(other=>box.Intersects(other)))continue;
                    occupied.Add(box);
                    if(leader||offset.X!=0)
                    {
                        var edge=box.GetCenter()-new Vector2(Mathf.Sign(offset.X)*width*.5f,Mathf.Sign(offset.Y)*13);
                        sky.DrawLine(point+offset.Normalized()*17,edge,color,1.4f,true);
                    }
                    var at=box.Position+Vector2.Down*19;
                    sky.DrawStringOutline(font,at,str,HorizontalAlignment.Center,width,16,5,new Color("050d1c"));
                    sky.DrawString(font,at,str,HorizontalAlignment.Center,width,16,color);
                    return;
                }
            }
            foreach(var z in sys.Weather)
            {
                bool solar=z.Kind=="solar";
                var color=solar?gold:blue;
                var at=P(z.Center);
                float radius=z.Radius*scale;
                sky.DrawTextureRect(GridTexture(solar?"solar":"mist"),Square196(at,radius*2),false,color);
                sky.DrawTextureRect(GridTexture("range"),Square196(at,radius*2),false,color);
                Text(at+Vector2.Down*radius,L(solar?"SOLAR":"FOG"),color);
            }
            if(orbits)
            {
                var ink=new Color("5981ab44");
                sky.DrawLine(new(0,center.Y),new(size.X,center.Y),ink);
                sky.DrawLine(new(center.X,0),new(center.X,size.Y),ink);
                foreach(var p in sys.Planets)
                    sky.DrawArc(center,p.Orbit*scale,0,Mathf.Tau,160,ink,1.4f,true);
                sky.DrawTextureRect(GridTexture("range"),Square196(center,reach*scale*2),false,new Color("87b6d69d"));
            }
            foreach(var p in sys.Planets)
            {
                var pos=center+Vector2.FromAngle(p.Angle)*p.Orbit*scale;
                occupied.Add(Square196(pos,Mathf.Clamp(p.Size*1.4f,18,44)));
                string art=p.Type switch {"gas"=>"giant","lava"=>"lava","ice"=>"frozen",_=>"planet"};
                sky.DrawTextureRect(GridTexture(art),Square196(pos,Mathf.Clamp(p.Size*1.4f,18,44)),false);
            }
            sky.DrawTextureRect(GridTexture("star"),Square196(center,97),false);
            var here=P(player);
            if(picked>=0)
            {
                var endpoint = P(marks[picked].pos);
                if (marks[picked].gate != null) endpoint = endpoint.MoveToward(here, 22);
                if (endpoint != here) sky.DrawDashedLine(here,endpoint,gold,2,8);
            }
            plotted.Clear();
            for(int i=0;i<marks.Count;i++)
            {
                var a=marks[i];var pos=P(a.pos);
                plotted.Add(pos);
                if(i==picked)sky.DrawTextureRect(GridTexture("range"),Square196(pos,74),false,gold);
                if(a.gate is { } gate)
                    StarGates.Chart(sky,pos,sim,gate,i==picked,gatePhase);
                else
                    sky.DrawTextureRect(GridTexture(a.art),Square196(pos,46),false);
                occupied.Add(Square196(pos,46));
            }
            float angle=sim.PlayerShip?.Angle??0;
            Mount197(sky,"pointer",Square196(here,24),angle,mint);
            bool docked=plotted.Any(v=>v.DistanceTo(here)<36);
            occupied.Add(Square196(here,25));
            if(picked>=0)Text(plotted[picked],marks[picked].label,gold);
            Text(here,L("SHIP"),mint,true,docked);
            for(int i=0;i<marks.Count;i++)
                if(i!=picked)Text(plotted[i],marks[i].label,marks[i].art=="gate"?blue:mint);
        }
    }
}
