using Godot;
using Uzay.Game;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using CellPoint=System.Numerics.Vector2;
namespace SpaceNext;

public static partial class Hooks
{
    sealed partial class DeckTools
    {
        HFlowContainer? reviewPanel;
        Action? showReview,closeReview;
        readonly Button[] lenses=new Button[3];
        Button axis=null!,complete=null!,advance=null!;
        Label summary=null!;
        int reviewMode,reflectionAxis=1,focusIndex;
        ShipDesign? reviewed;
        PartPlacement[] reflected=[];
        WorkshopBatch.Reflection? reflection;
        int[] unavailable=[];
        Bulkhead[] exits=[];
        RouteAtlas routes=null!;
        RouteAtlas.Filter mapFilter;
        Button cycle=null!;
        void CycleRoutes()
        {
            mapFilter=(RouteAtlas.Filter)(((int)mapFilter+1)%4);
            OpenReview(2);
        }
        static readonly Color coral=new("ff9273");

        void ReviewBar(HFlowContainer panel,Button tab,Action show,Action close)
        {
            reviewPanel=panel;
            showReview=show; closeReview=close;
            tab.TooltipText=L("REV_TIP");
            var container=new VBoxContainer{SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
            panel.AddChild(container);
            var tools=new HFlowContainer();
            container.AddChild(tools);
            Button Item(string caption,Color ink,Action action)
            {
                var b=Chip(tools,caption,action);
                b.CustomMinimumSize=new(0,29);
                b.SizeFlagsHorizontal=Control.SizeFlags.ShrinkBegin;
                b.AddThemeFontSizeOverride("font_size",14);
                b.ClipText=false;
                WorkshopButton(b,ink,6);
                return b;
            }
            string[] names=["REV_PAIR","REV_LINK","REV_LOAD"];
            for(int i=0;i<3;i++)
            {
                int n=i;
                lenses[i]=Item(L(names[i])+"  F"+(i+7),mint,()=>{if(n==2 && reviewMode==2 && reviewPanel.Visible)CycleRoutes();else OpenReview(n);});
                lenses[i].ToggleMode=true;
                lenses[i].TooltipText=L(names[i]+"_TIP");
            }
            axis=Item("",blue,()=>{reflectionAxis=reflectionAxis%3+1;OpenReview(0);});
            complete=Item(L("REV_ADD"),gold,CompletePairs);
            complete.TooltipText=L("REV_ADD_TIP");
            cycle=Item("",blue,CycleRoutes);
            cycle.TooltipText=L("FLOW_TIP");
            cycle.Visible=false;
            advance=Item(L("REV_NEXT")+"  N",gold,NextReview);
            summary=Caption(container,"",14,blue);
            summary.ClipText=true;
            summary.CustomMinimumSize=new(0,20);
            summary.MouseFilter=Control.MouseFilterEnum.Pass;
            // Retain the selected inspection when returning from the door or
            // inventory tools, but never place the old routing ribbon under it.
            panel.VisibilityChanged+=()=>
            {
                if(panel.Visible && !Active)Supply200(e).ButtonPressed=false;
                Overlay200(e).QueueRedraw();
            };
        }

        bool ReviewKey(InputEventKey key)
        {
            if(reviewPanel==null || key.AltPressed || key.ShiftPressed || key.CtrlPressed ||
               Left200(e) || Right200(e))return false;
            if(key.Keycode is Key.F7 or Key.F8 or Key.F9)
            {
                if(key.Keycode==Key.F9 && reviewMode==2 && reviewPanel.Visible){CycleRoutes();return true;}
                OpenReview(key.Keycode==Key.F7?0:key.Keycode==Key.F8?1:2);
                return true;
            }
            if(!reviewPanel.Visible)return false;
            if(key.Keycode==Key.N){NextReview();return true;}
            if(key.Keycode==Key.Escape){closeReview?.Invoke();Overlay200(e).QueueRedraw();return true;}
            return false;
        }

        void OpenReview(int lens)
        {
            if(reviewPanel==null || Active)return;
            showReview?.Invoke();
            reviewMode=lens; focusIndex=0; reviewed=null;
            Supply200(e).ButtonPressed=false;
            for(int i=0;i<lenses.Length;i++)lenses[i].SetPressedNoSignal(i==lens);
            axis.Visible=complete.Visible=lens==0;
            cycle.Visible=lens==2;
            cycle.Text=L("FLOW_"+(int)mapFilter)+"  ›";
            axis.Text=L("REV_AXIS"+reflectionAxis);
            advance.Visible=lens!=0;
            if(Args().Contains("--autopilot") && Args().Contains("--perf-log"))
                GD.Print($"[Workshop] review={lens} axis={reflectionAxis} parts={WorkshopParts(e).Count}");
            Overlay200(e).QueueRedraw();
        }

        void NextReview()
        {
            focusIndex++;
            Overlay200(e).QueueRedraw();
        }

        PartPlacement[] Targets()=>Selection200(e).Count==0?WorkshopParts(e).ToArray():Selection200(e).ToArray();
        WorkshopBatch.Reflection InspectPairs(PartPlacement[] targets)=>
            WorkshopBatch.Reflect(Hull,WorkshopParts(e),targets,reflectionAxis,id=>Def199(e,id),
                id=>WorkshopAvailable(e,id),Session.Data!.Build);

        void CompletePairs()
        {
            if(!CanBatch() || Left200(e) || Right200(e) || Design==null)return;
            // Recheck ownership, hull, held inventory and selection at click time.
            var check=InspectPairs(Targets());
            if(check.Edit==null){reviewed=null;Overlay200(e).QueueRedraw();return;}
            ApplyGroup(WorkshopBatch.KeepPartners(WorkshopParts(e),Selection200(e),check));
            Status199(e).Text=$"{L("REV_DONE")}  +{check.Added.Count}   ·   Ctrl+Z";
        }

        void ReviewText(string text,Color ink)
        {
            if(summary.Text!=text)
            {
                summary.Text=text;
                summary.TooltipText=text;
                if(Args().Contains("--autopilot") && Args().Contains("--perf-log"))
                    GD.Print($"[Workshop] detail={text}");
            }
            summary.Modulate=ink;
        }

        void DrawReview(EditorOverlay layer, ShipDesign design,Vector2 origin)
        {
            if(!CanBatch())
            {
                advance.Disabled=complete.Disabled=true;
                ReviewText(L("REV_WAIT"),gold);
                return;
            }
            Vector2 Point(CellPoint p)=>origin+new Vector2(p.X,p.Y)*U;
            void Box(Vector2 at,float w,float h,Color ink,float amount)
            {
                var size=new Vector2(w,h)*U-Vector2.One*(U*.10f);
                var rect=new Rect2(at-size*.5f,size);
                GridRuns.Fill(layer,rect,new Color(ink,amount));
                GridRuns.Border(layer,rect,ink,U*.046f);
            }
            void Room(int index,Color ink,float amount)
            {
                var part=design.Parts[index];
                Box(Point(part.CellCenter),part.W,part.H,ink,amount);
            }
            if(reviewMode==0)
            {
                var target=Selection200(e).Count>0?Selection200(e):WorkshopParts(e);
                if(reviewed!=design || reflection==null || !reflected.SequenceEqual(target))
                {
                    reflected=target.ToArray();
                    reflection=InspectPairs(reflected);
                    reviewed=design;
                }
                var view=reflection;
                if((reflectionAxis&1)!=0)GridRuns.Strip(layer,new(origin.X,0),new(-origin.X,0),blue,U*.076f);
                if((reflectionAxis&2)!=0)GridRuns.Strip(layer,new(0,origin.Y),new(0,-origin.Y),blue,U*.076f);
                void Mark(PartPlacement p,Color ink,bool ghost)
                {
                    if(Def199(e,p.Part) is not {} def)return;
                    var (w,h)=PlacedPart.Footprint(def,p.Rot);
                    var center=Point(new CellPoint(p.X,p.Y));
                    if(ghost)
                    {
                        var raw=new Vector2(def.Width,def.Height)*U;
                        Mount197(layer,EditorModule198(def),new Rect2(center-raw*.5f,raw),
                            Mathf.DegToRad(p.Rot),new Color(ink,.76f));
                    }
                    Box(center,w,h,ink,ghost?.16f:.07f);
                }
                foreach(var p in view.Matched)Mark(p,new Color(mint,.48f),false);
                foreach(var p in view.Added)Mark(p,blue,true);
                foreach(var p in view.Blocked)Mark(p,coral,false);
                complete.Disabled=view.Edit==null;
                ReviewText($"{L("REV_OK")} {view.Matched.Count}    ·    {L("REV_PLUS")} {view.Added.Count}    ·    "+
                    $"{L("REV_STOP")} {view.Blocked.Count}"+(view.Short?"    ·    "+L("REV_LOW"):""),
                    view.Short || view.Blocked.Count>0?coral:mint);
                return;
            }
            var doors=Doors.For(design);
            var feed=SupplyPlan(design);
            if(reviewed!=design)
            {
                focusIndex=0;
                if(reviewMode==1)
                {
                    unavailable=Enumerable.Range(0,design.Parts.Count)
                        .Where(i=>doors.Room[i] && !doors.Accessible(design.Parts[i].CellCenter)).ToArray();
                    exits=doors.Sites.Select(s=>Bulkhead.Between(s.Ax,s.Ay,s.Bx,s.By,true))
                        .Where(b=>!Doors.CanClose(doors,b)).ToArray();
                }
                else routes=new RouteAtlas(design,mapFilter,feed.Report.Routes,feed.CutOff);
                reviewed=design;
            }
            if(reviewMode==1)
            {
                int total=unavailable.Length+exits.Length;
                focusIndex%=Math.Max(total,1);
                advance.Disabled=total<2;
                foreach(int i in unavailable)Room(i,coral,.35f);
                foreach(var s in doors.Sites)
                    GridRuns.Fill(layer,Square196(Point(s.Mid),U*.22f),mint);
                foreach(var b in exits)
                {
                    var at=origin+new Vector2(b.X+(b.Down?.5f:1),b.Y+(b.Down?1:.5f))*U;
                    GridRuns.Fill(layer,Square196(at,U*.31f),gold);
                    GridRuns.Border(layer,Square196(at,U*.45f),gold,U*.045f);
                }
                if(total>0)
                {
                    Vector2 center;
                    if(focusIndex<unavailable.Length)center=Point(design.Parts[unavailable[focusIndex]].CellCenter);
                    else
                    {
                        var b=exits[focusIndex-unavailable.Length];
                        center=origin+new Vector2(b.X+(b.Down?.5f:1),b.Y+(b.Down?1:.5f))*U;
                    }
                    layer.DrawTextureRect(GridTexture("focus"),Square196(center,U*1.6f),false,Colors.White);
                }
                ReviewText($"{L("DOORS")} {doors.Sites.Length}   ·   {L("REV_CRIT")} {exits.Length}   ·   "+
                    $"{L("REV_OFF")} {unavailable.Length}"+(total>0?$"    {focusIndex+1}/{total}":""),
                    unavailable.Length>0?coral:exits.Length>0?gold:mint);
                return;
            }
            bool crew=mapFilter==RouteAtlas.Filter.Response;
            int count=routes.Blocked.Length+routes.Routes.Length;
            focusIndex%=Math.Max(count,1);
            advance.Disabled=count<2;
            var ink=mapFilter switch {
                RouteAtlas.Filter.Energy=>new Color("63d9fa"),
                RouteAtlas.Filter.Ordnance=>new Color("ffa056"),
                RouteAtlas.Filter.Response=>new Color("b29aff"), _=>mint
            };
            foreach(var ((x,y),lanes) in routes.Visits)
                Box(origin+new Vector2(x+.5f,y+.5f)*U,1,1,lanes>=2?gold:ink,
                    .09f+.29f*lanes/routes.Peak);
            foreach(int gun in routes.Blocked)Room(gun,coral,.35f);
            float longest=routes.Routes.Length>0?routes.Routes[0].Cost:0;
            foreach(var route in routes.Routes)
            {
                float ratio=longest>0?route.Cost/longest:0;
                Room(route.Gun,ink.Lerp(gold,ratio*.72f),.10f+ratio*.16f);
            }
            if(count==0){ReviewText(L("FLOW_EMPTY"),blue);return;}
            string rank=$"{focusIndex+1}/{count}   ·   ";
            if(focusIndex<routes.Blocked.Length)
            {
                int gun=routes.Blocked[focusIndex];
                var part=design.Parts[gun];
                int kind=CrewDispatch.LoadKind(part.Def);
                var reason=!doors.Accessible(part.CellCenter)?"REV_NOACCESS":
                    design.Parts.Any(p=>CrewDispatch.Source(p.Def,kind))?"REV_PATH":"REV_SOURCE";
                layer.DrawTextureRect(GridTexture("focus"),Square196(Point(part.CellCenter),U*1.65f),false,coral);
                ReviewText(rank+PartNames.Name(part.Def.Id)+"   ·   "+(crew?L("FLOW_WARN"):L("SUP"+kind)+"   ·   "+L(reason)),coral);
                return;
            }
            var path=routes.Routes[focusIndex-routes.Blocked.Length];
            Room(path.Source,blue,.33f);
            Room(path.Gun,ink,.32f);
            for(int i=1;i<path.Cells.Count;i++)
            {
                var a=Point(path.Cells[i-1]);
                var b=Point(path.Cells[i]);
                Route199(layer,a,b,ink,U*.095f);
                if(a.DistanceTo(b)>=U*.84f)
                    Mount197(layer,"pr_route_chevron",Square196(a.Lerp(b,.52f),U*.41f),(b-a).Angle(),ink);
            }
            var dest=design.Parts[path.Gun].Def;
            var title=crew?L("FLOW_3"):L("SUP"+CrewDispatch.LoadKind(dest));
            var stats=design.Stats;
            ReviewText(rank+title+"   ·   "+PartNames.Name(design.Parts[path.Source].Def.Id)+
                " → "+PartNames.Name(dest.Id)+$"   {path.Cost/Logistics.Speed:0.00} "+L("WSEC")+
                $"   ·   {L("FLOW_AVG")} {routes.MeanSeconds:0.00} {L("WSEC")}   ·   {L("REV_PEAK")} {routes.Peak}"+
                $"   ·   {L("FLOW_PWR")} {stats.PowerBalance:+0.#;-0.#;0}   ·   {L("FLOW_DPS")} {stats.Dps:0.#}",ink);
        }
    }
}
