using Godot;
using Uzay.Game;
using Uzay.Sim;
using Uzay.Sim.World;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Cell = System.Numerics.Vector2;
namespace SpaceNext;

public static partial class Hooks
{
    static Dictionary<string,string[]>? translations;
    static string L(string key)
    {
        translations ??= File.ReadLines(Path.Combine(gridRoot,"labels.csv"))
            .Select(line=>line.Split(',')).ToDictionary(cols=>cols[0]);
        return translations["GRID_"+key][TranslationServer.GetLocale().StartsWith("tr")?2:1];
    }

    static readonly Color mint = new("62efcf"), gold = new("ffbc66"), blue = new("7dcfff");
    static readonly Color[] uniforms = [gold,blue,new("ff907f")];
    static Label Caption(Node host, string text, int size=16, Color? ink=null)
    {
        var label=new Label{Text=text,Modulate=ink??new Color("d5e4f4"),ClipText=true};
        label.AddThemeFontSizeOverride("font_size",size);
        host.AddChild(label);
        return label;
    }
    static Button Chip(Node host, string text, Action click, int width=0)
    {
        var b=new Button{Text=text,CustomMinimumSize=new Vector2(width,36),
            FocusMode=Control.FocusModeEnum.None,SizeFlagsHorizontal=Control.SizeFlags.ExpandFill,ClipText=true};
        b.AddThemeFontSizeOverride("font_size",16);
        b.AddThemeStyleboxOverride("hover",Bar199(true,blue));
        b.AddThemeStyleboxOverride("pressed",Bar199(true,mint));
        b.AddThemeStyleboxOverride("normal",Bar199(false,blue));
        b.Pressed+=click;
        host.AddChild(b);
        return b;
    }
    static StyleBoxFlat Bar199(bool active,Color ink) => new() {
        BgColor=active?new Color("21415a"):new Color("11253b"),
        BorderWidthLeft=4,BorderColor=active?ink:new Color(ink,.42f),
        ContentMarginLeft=10, ContentMarginRight=7, ContentMarginTop=4, ContentMarginBottom=4
    };
    static void Accent(Button b,bool on,Color ink)
    {
        b.AddThemeColorOverride("font_color",on?ink:new Color("abc0d4"));
        b.AddThemeStyleboxOverride("normal",Bar199(on,ink));
    }
    static void Route199(CanvasItem canvas,Vector2 a,Vector2 b,Color color,float width=2.2f)
    {
        float n=a.DistanceTo(b);
        if(n<1) return;
        GridRuns.Strip(canvas,a,b,new Color("05111e"),width+2);
        GridRuns.Strip(canvas,a,b,color,width);
        if(n>=14) Mount197(canvas,"arrow",Square196((a+b)*.5f,Mathf.Min(15,n*.76f)),(b-a).Angle(),color);
    }

    // Persistent controls keep clicks and focus intact while the simulation advances.
    static readonly System.Runtime.CompilerServices.ConditionalWeakTable<VBoxContainer,WatchDeck> watches=new();
    public static void Watch199(VBoxContainer rows,Label summary,Simulation sim)
    {
        if(sim.PlayerShip is not { } ship) return;
        if(!watches.TryGetValue(rows,out var deck) || deck.Ship!=ship || deck.Sim!=sim)
        {
            deck?.Dispose();
            watches.Remove(rows);
            deck=new WatchDeck(rows,summary,sim,ship);
            watches.Add(rows,deck);
        }
        deck.Tick();
    }

    sealed class WatchDeck
    {
        internal readonly Simulation Sim;
        internal readonly Ship Ship;
        readonly VBoxContainer list;
        readonly HBoxContainer split;
        readonly ScrollContainer scroll;
        readonly Control plan;
        readonly Label name,activity,stats,route,notice,fallen;
        readonly Button role,copy,dest,depot;
        readonly Button[] levels=new Button[3];
        readonly Button[] modes=new Button[4];
        readonly HBoxContainer tabs;
        readonly Label info;
        readonly Control[] crewTools;
        readonly VBoxContainer inventory=new();
        readonly ScrollContainer stockScroll=new(){CustomMinimumSize=new(310,0),HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled};
        readonly List<Button> entries=new();
        readonly List<int> sources=new();
        readonly RoomCargo hold;
        readonly HBoxContainer factoryBar=new();
        readonly Button queueMode,chainMode,automatic,cancelOrder;
        readonly Label orders;
        readonly Dictionary<Manufacturing.Shipment,List<Cell>> hauls=new();
        RoomCargo.Slot? from;
        int mode,focus=-1;
        readonly List<(int id,Button pick)> buttons=new();
        int selected;
        bool pickingDepot;
        CrewMember Member => Roster.Member(Sim,selected) ?? Sim.Mech.Roster[0];
        CrewOrders Order => Member.Orders ?? CrewOrders.Default(Member.Role);
        CrewAgent? Agent => Ship.Agents?.Find(a=>a.Member==selected);
        IReadOnlyList<PlacedPart> Parts => Ship.Design.Parts;
        internal WatchDeck(VBoxContainer rows,Label summary,Simulation sim,Ship ship)
        {
            list=rows;Sim=sim;Ship=ship;
            selected=sim.Mech.Roster.FirstOrDefault()?.Id??-1;
            hold=RoomCargo.For(ship);
            info=summary;
            scroll=(ScrollContainer)rows.GetParent();
            var box=(VBoxContainer)scroll.GetParent();
            ((PanelContainer)box.GetParent()).GetNode<PanelFit>("PanelFit").SetMax(1190,795);
            summary.Text=L("ROUTE_HINT");
            summary.Modulate=blue;
            tabs=new HBoxContainer();
            box.AddChild(tabs);
            box.MoveChild(tabs,summary.GetIndex());
            string[] titles=["DCREW","DRACK","DKIND","WORKS"];
            for(int j=0;j<titles.Length;j++){
                int index=j;
                modes[j]=Chip(tabs,L(titles[j]),()=>Show(index));
            }
            split=new HBoxContainer{SizeFlagsVertical=Control.SizeFlags.ExpandFill};
            split.AddThemeConstantOverride("separation",16);
            box.AddChild(split);
            scroll.Reparent(split,false);
            scroll.CustomMinimumSize=new Vector2(292,0);
            split.AddChild(stockScroll);
            inventory.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
            stockScroll.AddChild(inventory);
            for(int i=0;i<Parts.Count;i++)if(RoomStores.IsSource(Parts[i].Def))sources.Add(i);
            fallen=Caption(list,"",14,new Color("ff9c8c"));
            var right=new VBoxContainer{SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
            right.AddThemeConstantOverride("separation",7);
            split.AddChild(right);
            var top=new HBoxContainer();
            right.AddChild(top);
            name=Caption(top,"",21,mint);
            name.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
            name.SizeFlagsStretchRatio=2;
            role=Chip(top,"",()=>{Roster.CycleRole(Sim,selected);Changed();},120);
            role.TooltipText=L("PRIORITY");
            copy=Chip(top,L("BERTH"),()=>{
                int n=CrewDispatch.ApplyCabin(Sim,selected);
                notice!.Text=L("COPIED")+"  "+n;
                Update();
            },156);
            copy.TooltipText=L("SQUAD");
            stats=Caption(right,"",14);
            var actions=new HBoxContainer();
            right.AddChild(actions);
            for(int i=0;i<3;i++){
                int k=i;
                levels[i]=Chip(actions,"",()=>Level(k));
                levels[i].TooltipText=L("PRIORITY");
            }
            notice=Caption(right,L("PRIORITY"),14,blue);
            right.AddChild(factoryBar);
            queueMode=Chip(factoryBar,L("QMODE"),Update);
            queueMode.ToggleMode=true;
            chainMode=Chip(factoryBar,L("QCHAIN"),Update);
            chainMode.ToggleMode=true;
            chainMode.TooltipText=L("QCHAINHELP");
            chainMode.Toggled+=on=>{if(on)queueMode.ButtonPressed=true;};
            queueMode.Toggled+=on=>{if(!on)chainMode.ButtonPressed=false;};
            automatic=Chip(factoryBar,"",()=>{
                Sim.Mech.AutoFactoryPaused=!Sim.Mech.AutoFactoryPaused;
                Update();
            },255);
            automatic.TooltipText=L("QHELP");
            cancelOrder=Chip(factoryBar,L("QCANCEL"),()=>{
                Manufacturing.Cancel(Sim.Mech,0);
                notice.Text="";
                Update();
            });
            orders=Caption(right,"",16,mint);
            orders.MouseFilter=Control.MouseFilterEnum.Stop;
            plan=new Control{SizeFlagsVertical=Control.SizeFlags.ExpandFill,CustomMinimumSize=new Vector2(0,120),
                TextureFilter=CanvasItem.TextureFilterEnum.Nearest,ClipContents=true,MouseDefaultCursorShape=Control.CursorShape.Cross};
            right.AddChild(plan);
            plan.Draw+=Draw;
            plan.GuiInput+=Input;
            var tools=new HBoxContainer();
            right.AddChild(tools);
            dest=Chip(tools,L("DEST"),()=>{pickingDepot=false;Changed();});
            depot=Chip(tools,L("DEPOT"),()=>{pickingDepot=true;Changed();});
            depot.TooltipText=L("LOCK");
            Chip(tools,L("CLEAR"),()=>{pickingDepot=false;Set(Order with {Target=null,Depot=null});});
            route=Caption(right,"",16,mint);
            activity=Caption(right,"",16,gold);
            crewTools=[top,actions,stats,tools];
            Show(sim.Mech.Roster.Count==0?1:0);
            if(Args().Contains("--autopilot")&&Args().Contains("--stocks200"))
                Callable.From(StockTrial).CallDeferred();
            if(Args().Contains("--autopilot") && Args().Contains("--dispatch-selftest"))
                Callable.From(()=> {
                    var target=Parts.First(p=>CrewDispatch.Consumer(p.Def));
                    int supply=CrewDispatch.FindSource(Ship.Design,Parts.ToList().IndexOf(target),Ship);
                    void Click(PlacedPart room)
                    {
                        using var ev=new InputEventMouseButton{Position=P(room.CellCenter),ButtonIndex=MouseButton.Left,Pressed=true};
                        Input(ev);
                    }
                    Click(target);
                    depot.EmitSignal(BaseButton.SignalName.Pressed);
                    Click(Parts[supply]);
                    GD.Print($"DISPATCH target={Target} source={Order.ResolveDepot(Ship)} route={Target>=0 && Order.ResolveDepot(Ship)==supply}");
                }).CallDeferred();
        }
        public void Dispose()
        {
            tabs.QueueFree();
            scroll.Reparent(split.GetParent(),false);
            split.QueueFree();
            foreach(var n in list.GetChildren()) n.QueueFree();
        }
        void Show(int index)
        {
            mode=index;
            hauls.Clear();
            from=null;focus=-1;
            for(int j=0;j<modes.Length;j++)Accent(modes[j],mode==j,mint);
            foreach(var c in crewTools)c.Visible=mode==0;
            scroll.Visible=mode==0;
            stockScroll.Visible=mode!=0;
            factoryBar.Visible=orders.Visible=mode==3;
            info.Text=L(mode==0?"ROUTE_HINT":mode==1?"BINSEL":mode==3?"WORKHELP":"DCHECK");
            notice.Text=mode==0?L("PRIORITY"):"";
            plan.TooltipText="";
            foreach(var b in entries)b.QueueFree();
            entries.Clear();
            int count=mode==1?hold.Slots.Count:mode==2?sources.Count:mode==3?Manufacturing.Recipes.Count:0;
            for(int i=0;i<count;i++)
            {
                int num=i;
                var b=Chip(inventory,"",()=>{
                    if(mode==3)
                    {
                        var recipe=Manufacturing.Recipes[num];
                        string action;
                        if(chainMode.ButtonPressed)
                            action=Manufacturing.EnqueueChain(Sim.Mech,Ship,recipe)?"QADDED":"QFULL";
                        else if(queueMode.ButtonPressed || recipe.Output==Uzay.Sim.World.Ordnance.Case)
                            action=Manufacturing.Enqueue(Sim.Mech,recipe)?"QADDED":"QFULL";
                        else
                        {
                            var result=Manufacturing.Make(Sim,Ship,recipe);
                            action=result==Manufacturing.Status.Ready?"MADE":"MAKE"+result;
                        }
                        notice.Text=L(action)+"   ·   "+Good200(recipe.Output);
                        Manufacturing.Check(Ship,recipe,out focus);
                    }
                    else if(mode==1)SelectSlot(hold.Slots[num]);else focus=sources[num];
                    Update();
                });
                b.CustomMinimumSize=new(0,mode==3?96:64);
                b.Alignment=HorizontalAlignment.Left;
                entries.Add(b);
            }
            if(mode==2)
                focus=sources.FirstOrDefault(i=>Ship.IsPartAlive(i) && RoomStores.CellsPerSecond(Parts[i].Def)>0,
                    sources.FirstOrDefault(Ship.IsPartAlive,-1));
            Update();
        }
        static string BinName(RoomCargo.Slot slot)=>$"[{slot.X+1},{slot.Y+1}]  "+
            (slot.Good==null?L("EMPTY"):Good200(slot.Good))+$"   {slot.Count:0.##}/{slot.Capacity:0.##}";
        void SelectSlot(RoomCargo.Slot? slot)
        {
            if(slot==null || slot==from){from=null;notice.Text="";return;}
            if(!Ship.IsPartAlive(slot.Part)){notice.Text=L("DLOST");return;}
            if(!hold.Accessible(slot)){notice.Text=L("MAKENoPath");return;}
            if(from==null)
            {
                if(slot.Count<=0){notice.Text=L("DFULL");return;}
                from=slot;notice.Text=L("DTRANSFER");return;
            }
            float n=hold.Transfer(from,slot);
            notice.Text=n>0?L("MOVED")+$"   {n:0.##}   →   "+BinName(slot):L("BLOCKED");
            if(n>0)from=null;
        }
        string Ready(int index)
        {
            if(!Ship.IsPartAlive(index))return L("DLOST");
            var d=Ship.Design;
            var loads=Enumerable.Range(1,3).Where(k=>RoomStores.Allows(d,index,k))
                .Select(k=>L("SUP"+k)+$" {(int)RoomStores.Quantity(Ship,index,k)}/{RoomStores.Limit(Parts[index].Def,k)}");
            return string.Join("   ",loads.DefaultIfEmpty(L("SUP4")));
        }
        void Stocks()
        {
            if(mode==3){Production();return;}
            if(from!=null&&(from.Good==null||!Ship.IsPartAlive(from.Part)||ArmorState.Broken(Ship.Cells,from.Part)))from=null;
            for(int i=0;i<entries.Count;i++)
            {
                var b=entries[i];
                if(mode==1)
                {
                    var slot=hold.Slots[i];
                    b.Text=BinName(slot)+"\n"+(!Ship.IsPartAlive(slot.Part)?L("DLOST"):
                        !hold.Accessible(slot)?L("MAKENoPath"):
                        L("ASSIGN")+"  "+(slot.Reserved==null?L("ANY"):Good200(slot.Reserved)));
                    Accent(b,slot==from,mint);
                }
                else
                {
                    int source=sources[i];
                    float rate=RoomStores.CellsPerSecond(Parts[source].Def);
                    b.Text=Room(source)+"\n"+(rate>0 && Ship.IsPartAlive(source) ?
                        L("SUP2")+$" {(int)RoomStores.Quantity(Ship,source,2)}/{RoomStores.Limit(Parts[source].Def,2)}    {rate:0.##} "+L("AM_CORE") :
                        Ready(source));
                    Accent(b,focus==sources[i],blue);
                }
                b.TooltipText=b.Text;
            }
            if(mode==1)
            {
                if(hold.Slots.Count==0)notice.Text=L("DNOSLOTS");
                route.Text=L("DTOTAL")+$"   {Ship.CargoUsed:0.##}/{Ship.CargoCapacity:0.##}     ·     "+L("HOLD")+$"   {hold.Loose:0.##}";
                activity.Text=from==null?string.Join("    ",Ship.Cargo.Select(p=>Good200(p.Key)+$"   {p.Value:0.##}")):L("FROM")+"  "+BinName(from);
            }
            else
            {
                notice.Text=focus<0?L("DNOSOURCE"):Room(focus);
                int filter=focus<0?0:RoomStores.Filter(Ship.Design,focus);
                route.Text=focus<0?"":L("ONHAND")+"    "+Ready(focus);
                if (focus>=0 && RoomStores.CellsPerSecond(Ship.Design.Parts[focus].Def) is > 0 and var rate)
                    route.Text+=$"     {rate:0.##}  "+L("AM_CORE");
                activity.Text=focus<0?"":L("DTYPES")+"    "+(filter==0?L("ANY"):L("SUP"+filter));
            }
            activity.TooltipText=activity.Text;
            route.TooltipText=route.Text;
            plan.QueueRedraw();
        }
        void Production()
        {
            var m=Sim.Mech;
            automatic.Text=L(m.AutoFactoryPaused?"QRESUME":"QAUTO");
            Accent(automatic,m.AutoFactoryPaused,gold);
            cancelOrder.Disabled=m.WorkOrders.Count==0;
            orders.Text=L("QEMPTY");
            orders.Modulate=mint;
            orders.TooltipText=string.Join("\n",m.WorkOrders.Select((id,k)=>$"{k+1}. "+Good200(id)));
            var jobs=new HashSet<Manufacturing.Shipment>();
            var head=Manufacturing.Current(m);
            for(int i=0;i<entries.Count;i++)
            {
                var recipe=Manufacturing.Recipes[i];
                var state=Manufacturing.Check(Ship,recipe,out int workshop);
                var inputs=recipe.Inputs.Select(x=>(x.Good,x.Count,Stock:hold.Available(x.Good,workshop))).ToArray();
                string amounts=string.Join("   ",inputs.Select(x=>Good200(x.Good)+$" {x.Stock:0.#}/{x.Count}"));
                string locked=string.Join("   ",inputs.Where(x=>x.Stock<Ship.CargoOf(x.Good))
                    .Select(x=>Good200(x.Good)+$" {Ship.CargoOf(x.Good)-x.Stock:0.#}"));
                var b=entries[i];
                bool ready=state==Manufacturing.Status.Ready;
                string action=chainMode.ButtonPressed?L("QCOMPOSE"):ready&&(queueMode.ButtonPressed || recipe.Output==Uzay.Sim.World.Ordnance.Case)?L("QADD"):L("MAKE"+state);
                b.Text=PartNames.Name(recipe.Room)+"  →  "+Good200(recipe.Output)+"\n"+amounts+"\n"+action;
                b.TooltipText=b.Text+(chainMode.ButtonPressed&&!ready?"\n"+L("MAKE"+state):"")+
                    (locked==""?"":"\n"+L("QLOCK")+"   "+locked);
                Accent(b,ready||head==recipe,head==recipe?gold:mint);
                if(head!=recipe)continue;
                string progress=L("MAKE"+state);
                if(ready)
                {
                    int delivered=0;
                    foreach(var job in Manufacturing.Loads(m,Ship,recipe,workshop))
                    {
                        if(m.WorkDelivered.Contains(job)){delivered++;continue;}
                        jobs.Add(job);
                        if(!hauls.ContainsKey(job))
                            hauls[job]=Logistics.Path(Ship.Design,job.Point,Parts[workshop].CellCenter,true);
                    }
                    float seconds=Manufacturing.Duration(recipe);
                    progress=jobs.Count==0?$"{Math.Max(0,seconds-m.WorkSeconds)/Fabricator.Rate(m):0.0} "+L("QSEC"):
                        L("QHAUL")+$" {delivered}/{jobs.Count+delivered}";
                    if(jobs.Count>0&&Ship.Agents is {} team&&!team.Any(a=>
                        (Roster.Member(Sim,a.Member)?.Orders??CrewOrders.Default(a.Role)).Supply>0&&
                        Doors.For(Ship.Design).Connected(a.Pos,Parts[workshop].CellCenter)))
                    {
                        progress=L("QNOCREW");
                        orders.Modulate=gold;
                    }
                }
                else orders.Modulate=gold;
                orders.Text=$"{m.WorkOrders.Count}/{Manufacturing.MaxOrders}   ·   "+Good200(recipe.Output)+"   ·   "+progress+
                    string.Concat(m.WorkOrders.Skip(1).Take(3).Select(id=>"   →   "+Good200(id)));
            }
            foreach(var stale in hauls.Keys.Where(k=>!jobs.Contains(k)).ToArray())hauls.Remove(stale);
            var damaged=Enumerable.Range(0,Parts.Count).Where(i=>Ship.PartHp[i]<Parts[i].Def.Hp).OrderBy(i=>Health(i)).ToList();
            route.Text=L("DMG")+$"    ↓ {Ship.ImpactReceived:0}    ↑ {Ship.ImpactDealt:0}     ·     "+L("DAMAGED")+"   "+damaged.Count;
            activity.Text=focus>=0?Room(focus)+$"    {Health(focus):P0}":
                string.Join("    ",damaged.Take(3).Select(i=>Room(i)+$" {Health(i):P0}"));
            if(notice.Text=="")notice.Text=L("DTOTAL")+$"   {Ship.CargoUsed:0.##}/{Ship.CargoCapacity:0.##}";
            plan.QueueRedraw();
        }
        float Health(int i)=>Math.Clamp(Ship.PartHp[i]/Math.Max(1,Parts[i].Def.Hp),0,1);
        void StockTrial()
        {
            if(Args().Contains("--case-trial"))
            {
                Ship.AddCargo("alloy",1);
                Show(3);
                entries[^1].EmitSignal(BaseButton.SignalName.Pressed);
                Callable.From(()=>stockScroll.ScrollVertical=100000).CallDeferred();
                GD.Print($"[CaseOrder] head={Manufacturing.Current(Sim.Mech)?.Output} alloy={Ship.CargoOf("alloy")}");
                return;
            }
            Show(1);
            if(hold.Slots.Count>=2&&Ship.Design.Blueprint.Deck!=null&&Ship.CargoUsed==0)
            {
                var a=hold.Slots[0];var b=hold.Slots[1];
                Ship.AddCargo(a.Reserved??"iron_ore",2);
                float total=Ship.CargoUsed;
                entries[0].EmitSignal(BaseButton.SignalName.Pressed);
                entries[1].EmitSignal(BaseButton.SignalName.Pressed);
                GD.Print($"STOCK transfer={b.Count==2 && a.Count==0 && Ship.CargoUsed==total} slots={entries.Count}");
            }
            if(Args().Contains("--ready200"))Show(2);
            if(Args().Contains("--craft200")){
                Ship.AddCargo("iron_ore",3);Ship.AddCargo("copper_ore",2);Ship.AddCargo("crystal",1);
                Show(3);
                entries[0].EmitSignal(BaseButton.SignalName.Pressed);
                GD.Print($"CRAFT alloy={Ship.CargoOf("alloy")} result={notice.Text}");
            }
            GD.Print($"STOCK mode={mode} sources={sources.Count} total={Ship.CargoUsed}");
        }
        void Changed(){notice.Text=L("PRIORITY");Update();}
        void Set(CrewOrders order){Roster.SetOrders(Sim,selected,order);Changed();}
        void Level(int k)
        {
            var p=Order;
            Set(k switch{0=>p with{Supply=(p.Supply+1)%4},1=>p with{Repair=(p.Repair+1)%4},_=>p with{Operate=(p.Operate+1)%4}});
        }
        string Room(int i)=>i<0?L("AUTO_SHORT"):PartNames.Name(Parts[i].Def.Id)+$" [{(int)Parts[i].CX+1},{(int)Parts[i].CY+1}]";
        int Target => Order.Resolve(Ship);
        int Source(int target)
        {
            int preferred=Order.ResolveDepot(Ship);
            return target>=0 && CrewDispatch.Consumer(Parts[target].Def)
                ? CrewDispatch.FindSource(Ship.Design,target,Ship,preferred) : preferred;
        }
        int ShownTarget => Target>=0?Target:Agent is {Part:>=0} a?a.Part:-1;
        string Job(CrewAgent? a)=>L(a?.Task switch{
            null=>"RESERVE",1=>"PICKUP",2=>a.Carry switch{2=>"POWER",3=>"MISSILE",_=>"AMMO"},
            3=>"WORK",4=>a.Path==null?"STATION":"WALK",5=>"PICKUP",6=>"QHAUL",_=>"IDLE"});
        int routeSrc=-1,routeEnd=-1;
        List<Cell> deliveryPath=new();
        double next;
        internal void Tick()
        {
            var now=Time.GetTicksMsec();
            if(now<next)return;
            next=now+80;
            Update();
        }
        void Update()
        {
            var members=Sim.Mech.Roster;
            modes[0].Disabled=members.Count==0;
            if(mode!=0){Stocks();return;}
            if(members.Count==0){Show(1);return;}
            if(!members.Any(m=>m.Id==selected)) selected=members[0].Id;
            if(buttons.Count!=members.Count || buttons.Where((b,i)=>b.id!=members[i].Id).Any())
            {
                foreach(var item in buttons)item.pick.QueueFree();
                buttons.Clear();
                foreach(var m in members)
                {
                    int id=m.Id;
                    var b=Chip(list,"",()=>{selected=id;pickingDepot=false;Changed();});
                    b.CustomMinimumSize=new Vector2(0,62);
                    b.Alignment=HorizontalAlignment.Left;
                    buttons.Add((id,b));
                }
                list.MoveChild(fallen,-1);
                fallen.Text=Sim.Mech.CrewFallen.Count>0?TranslationServer.Translate("CREW_FALLEN")+" "+string.Join(", ",Sim.Mech.CrewFallen.TakeLast(5)):"";
                fallen.Visible=fallen.Text!="";
            }
            for(int i=0;i<buttons.Count;i++)
            {
                var b=buttons[i].pick;
                var m=members[i];
                var a=Ship.Agents?.Find(x=>x.Member==m.Id);
                b.Text=$"{m.Name}   ·   {m.Level}\n{TranslationServer.Translate(Roster.RoleKeys[(int)m.Role])}   /   {Job(a)}";
                b.TooltipText=b.Text;
                Accent(b,m.Id==selected,uniforms[(int)m.Role]);
            }
            var lead=Member;
            name.Text=lead.Name+"   /   "+lead.Level;
            role.Text=TranslationServer.Translate(Roster.RoleKeys[(int)lead.Role]);
            Accent(role,true,uniforms[(int)lead.Role]);
            copy.Disabled=CrewDispatch.Cabin(Ship,selected)<0;
            stats.Text=string.Format(TranslationServer.Translate("CREW_STATS"),lead.Hauls,lead.Repairs,lead.Fires,lead.Shots,lead.JoinDay+1)+$"   ·   XP {lead.Xp:0}";
            string[] keys=["SUPPLY","REPAIR","OPERATE"];
            int[] values=[Order.Supply,Order.Repair,Order.Operate];
            for(int i=0;i<3;i++){
                levels[i].Text=L(keys[i])+"   "+values[i];
                Accent(levels[i],values[i]>0,values[i]==3?gold:values[i]==2?mint:blue);
            }
            Accent(dest,!pickingDepot,gold); Accent(depot,pickingDepot,mint);
            int target=ShownTarget;
            int src=Agent is {Task:5 or 6} porter?porter.Source:Source(target);
            bool consumer=target>=0 && CrewDispatch.Consumer(Parts[target].Def);
            route.Text=L("DEPOT")+"  "+(consumer && src<0?L("NONE"):Room(src))+"     →     "+L("DEST")+"  "+Room(target);
            route.TooltipText=route.Text;
            var agent=Agent;
            activity.Text=Job(agent)+(agent is {Part:>=0}?"  →  "+Room(agent.Part):"")
                +(consumer && Ship.CrewLog is {} log?$"     {L("CELL")}   {log.Buffer[target]/Logistics.BufferShots:P0}":"")
                +"     "+L("LOADS")+"  "+Ship.Deliveries;
            plan.QueueRedraw();
        }

        Vector2 Extent=>new(Ship.Design.Hull.Width,Ship.Design.Hull.Height);
        float Unit=>Mathf.Max(1,Mathf.Min((plan.Size.X-48)/Extent.X,(plan.Size.Y-42)/Extent.Y));
        Vector2 Origin=>(plan.Size-Extent*Unit)*.5f;
        Vector2 P(Cell c)=>Origin+new Vector2(c.X,c.Y)*Unit;
        bool Valid(int i)
        {
            if(!Ship.IsPartAlive(i))return false;
            var def=Parts[i].Def;
            if(pickingDepot)
                return Target>=0 && CrewDispatch.Consumer(Parts[Target].Def)
                    ? RoomStores.Allows(Ship.Design,i,CrewDispatch.LoadKind(Parts[Target].Def)) &&
                        Doors.For(Ship.Design).Connected(Parts[i].CellCenter,Parts[Target].CellCenter)
                    : RoomStores.IsSource(def)&&RoomStores.Filter(Ship.Design,i)!=4;
            return Order.Repair>0 || (Order.Supply>0 && CrewDispatch.Consumer(def)) || (Order.Operate>0 && def.IsGun);
        }
        void Input(InputEvent evt)
        {
            if(evt is not InputEventMouse m)return;
            var pos=(m.Position-Origin)/Unit;
            int hit=-1;
            for(int i=0;i<Parts.Count;i++)if(Parts[i].Hit(new Cell(pos.X,pos.Y)) && !ArmorState.Broken(Ship.Cells,i)){hit=i;break;}
            plan.TooltipText=hit<0?"":Room(hit);
            if(mode!=0)
            {
                var slot=hit<0 ? null : hold.At(Mathf.FloorToInt(pos.X),Mathf.FloorToInt(pos.Y));
                if(mode==1 && slot!=null)plan.TooltipText=BinName(slot);
                if(mode==2 && sources.Contains(hit))plan.TooltipText+="\n"+Ready(hit);
                if(evt is InputEventMouseButton {Pressed:true} click)
                {
                    if(mode==1 && click.ButtonIndex==MouseButton.Right)SelectSlot(null);
                    if(click.ButtonIndex==MouseButton.Left){
                        if(mode==1)SelectSlot(slot);
                        else if(mode==3||sources.Contains(hit))focus=hit;
                    }
                    Stocks();
                }
                return;
            }
            if(evt is not InputEventMouseButton {Pressed:true,ButtonIndex:MouseButton.Left})return;
            if(hit<0 || !Valid(hit)){notice.Text=L("NO_TARGET");return;}
            if(pickingDepot){Set(Order.From(Parts[hit]));return;}
            var updated=Order.Assign(Parts[hit]);
            int src=updated.ResolveDepot(Ship);
            if(src>=0 && CrewDispatch.Consumer(Parts[hit].Def) &&
               !CrewDispatch.Source(Parts[src].Def,CrewDispatch.LoadKind(Parts[hit].Def))) updated=updated with{Depot=null};
            Set(updated);
        }
        void Draw()
        {
            float u=Unit;
            var size=plan.Size;
            var origin=Origin;
            GridRuns.Fill(plan,new Rect2(Vector2.Zero,size),new Color("081524"));
            for(float x=origin.X%u;x<size.X;x+=u)GridRuns.Strip(plan,new(x,0),new(x,size.Y),new Color("122739"));
            for(float y=origin.Y%u;y<size.Y;y+=u)GridRuns.Strip(plan,new(0,y),new(size.X,y),new Color("122739"));
            var hull=Ship.Design.Hull;
            for(int y=0;y<hull.Height;y++)
            for(int x=0;x<hull.Width;x++){
                char c=hull.Layout[y][x];
                if(c!='.' && Ship.Cells?.IsAlive(x,y)!=false)plan.DrawTextureRect(c=='#'?GridTexture("deck"):Panel197(c),new Rect2(origin+new Vector2(x,y)*u,new(u,u)),false);
            }
            int target=mode==0?ShownTarget:-1,src=mode==0?Source(target):-1,home=mode==0?CrewDispatch.Cabin(Ship,selected):-1;
            for(int i=0;i<Parts.Count;i++){
                if(ArmorState.Broken(Ship.Cells,i))continue;
                var p=Parts[i];
                var center=P(p.CellCenter);
                var raw=new Vector2(p.Def.Width,p.Def.Height)*u;
                var tint=mode==3?new Color("f44937").Lerp(Colors.White,Health(i)):mode!=0?(mode==1?p.Def.Cargo>0:sources.Contains(i))?Colors.White:new Color("62758a"):
                    Valid(i)||i==src||i==target?Colors.White:new Color("7c899d");
                bool pilot=HasFleetArt(Ship.Design);
                Mount197(plan,pilot?FleetPart(p.Def):ModuleArt197(p.Def,null),new Rect2(center-raw*.5f,raw),Mathf.DegToRad(p.Rot),tint);
                if(pilot)FleetWeapon(plan,p,center,u,tint);
                var bounds=new Rect2(center-new Vector2(p.W,p.H)*u*.5f,new Vector2(p.W,p.H)*u);
                if(i==target||i==src||i==home)GridRuns.Border(plan,bounds.Grow(-1),i==target?gold:i==src?mint:blue,3);
                if(mode>=2&&focus==i)GridRuns.Border(plan,bounds.Grow(-1),blue,3);
                if(mode==3 && Health(i)<1)
                {
                    DeckSquares(plan,GridTexture("fracture"),bounds,Colors.White,unit:u);
                    Tag200(plan,center,$"{100*Health(i):0}%",u,gold);
                }
                if(mode==0&&CrewDispatch.Consumer(p.Def)&&Ship.CrewLog is {} log){
                    float f=log.Buffer[i]/Logistics.BufferShots;
                    var bar=new Rect2(bounds.Position.X+3,bounds.End.Y-8,Mathf.Max(0,bounds.Size.X-6),5);
                    GridRuns.Fill(plan,bar,new Color("081223"));
                    GridRuns.Fill(plan,new Rect2(bar.Position,new(bar.Size.X*f,5)),f<.3f?new Color("ff694d"):mint);
                }
            }
            if(HasFleetArt(Ship.Design))FleetWalls(plan,Ship.Design,origin,u,Ship);
            Walls200(plan,Ship.Design,origin,u,!HasFleetArt(Ship.Design),ship:Ship);
            CutOff200(plan,Ship.Design,origin,u,Ship);
            if(mode!=0)
            {
                if(mode==3)
                {
                    foreach(var haul in hauls)
                    {
                        if(!DeckLife.Aboard(Ship,haul.Key.Point))continue;
                        var start=P(haul.Key.Point);
                        foreach(var cell in haul.Value)
                        {
                            if(!DeckLife.Aboard(Ship,cell))break;
                            Route199(plan,start,P(cell),mint,2);
                            start=P(cell);
                        }
                    }
                    DrawWorkers(u,true);
                    return;
                }
                StoreOverlay200(plan,Ship.Design,origin,u,mode==1,Ship);
                if(from!=null)GridRuns.Border(plan,new Rect2(origin+new Vector2(from.X,from.Y)*u,new Vector2(u,u)),mint,4);
                return;
            }
            if(target>=0 && Order.Supply>0 && src>=0 && CrewDispatch.Consumer(Parts[target].Def) &&
                !ArmorState.Broken(Ship.Cells,target) && !ArmorState.Broken(Ship.Cells,src)){
                var prev=P(Parts[src].CellCenter);
                if(routeSrc!=src || routeEnd!=target){
                    deliveryPath=Logistics.Path(Ship.Design,Parts[src].CellCenter,Parts[target].CellCenter,true);
                    routeSrc=src;routeEnd=target;
                }
                foreach(var point in deliveryPath){
                    if(!DeckLife.Aboard(Ship,point))break;
                    Route199(plan,prev,P(point),mint,3);prev=P(point);
                }
            }
            if(Agent is {Path:{} path} active && DeckLife.Aboard(Ship,active.Pos)){
                var prev=P(active.Pos);
                for(int j=active.PathAt;j<path.Count;j++)
                {
                    if(!DeckLife.Aboard(Ship,path[j]))break;
                    Route199(plan,prev,P(path[j]),gold);
                    prev=P(path[j]);
                }
            }
            DrawWorkers(u,false);
        }

        void DrawWorkers(float u,bool production)
        {
            if (Ship.Agents is {} crew)
            {
                float r=production ? Mathf.Clamp(u*.68f,12,32) : Mathf.Clamp(u*.47f,11,30);
                Span<DeckLife.Pose> poses=crew.Count<=32 ? stackalloc DeckLife.Pose[crew.Count] : new DeckLife.Pose[crew.Count];
                float clock=MachineTime;
                for(int i=0;i<crew.Count;i++)
                {
                    var a=crew[i];
                    var pose=poses[i]=DeckLife.Sample(Ship,i,clock);
                    if(pose.Hidden || production && a.Task is not (5 or 6))continue;
                    var point = P(pose.Position);
                    if (!production && a.Member == selected) Boundary(plan, point, r * .72f, Colors.White, "focus");
                    CourierArt.DrawCrew(plan, a, point, r, time:clock,restHeading:pose.Facing);
                }
                for(int i=0;i<crew.Count;i++)
                    if(!poses[i].Hidden && crew[i].Carry!=0 && (!production || crew[i].Task==6))
                        CourierArt.DrawLoad(plan,crew[i],P(poses[i].Position),r,time:clock,effects:Soften(1f));
            }
        }
    }
}
