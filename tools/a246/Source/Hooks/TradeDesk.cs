using Godot;
using Uzay.Game;
using Uzay.Sim;
using Uzay.Sim.World;

namespace SpaceNext;

public static partial class Hooks
{
    // The station overlay is paused. Build only when the tab is visible,
    // and re-read the actual market and cargo after every transaction.
    static void TradeDesk(TradePanel panel,TabContainer tabs)
    {
        var page=new ScrollContainer {Name="TradeRoutes", HorizontalScrollMode=ScrollContainer.ScrollMode.Auto};
        tabs.AddChild(page);
        tabs.SetTabTitle(page.GetIndex(),L("TD_TAB"));
        var body=new VBoxContainer{SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
        body.AddThemeConstantOverride("separation",7);
        page.AddChild(body);
        string? choice=null;
        int selection=1;
        string notice="";
        bool demo=false,caseTrial=false;
        var soft=new Color("b3cbdd");
        var bright=new Color("edf6ff");
        var warning=new Color("ff987c");
        var dark=new Color("0b1c2d");
        var accent=new Color("152f43");
        string T(string key)=>TranslationServer.Translate(key).ToString();
        string Money(float n)=>float.IsFinite(n)?$"{n:0.0} ¢":"—";
        string Good(string id)=>T("GOOD_"+id.ToUpperInvariant());

        HBoxContainer Row(Control parent,Color bg,int padding=7)
        {
            var p=new PanelContainer();
            var style=new StyleBoxFlat {BgColor=bg, ContentMarginTop=padding,ContentMarginBottom=padding,
                ContentMarginLeft=12,ContentMarginRight=12};
            p.AddThemeStyleboxOverride("panel",style);
            parent.AddChild(p);
            var box=new HBoxContainer();
            box.AddThemeConstantOverride("separation",10);
            p.AddChild(box);
            return box;
        }
        Label Text(Control host,string value,Color color,int size=15,int width=0)
        {
            var label=Caption(host,value,size,color);
            label.TooltipText=value;
            label.MouseFilter=Control.MouseFilterEnum.Pass;
            label.VerticalAlignment=VerticalAlignment.Center;
            label.CustomMinimumSize=new(width,0);
            if(width==0)label.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
            return label;
        }
        void Icon(Control row,string id,int px)
        {
            row.AddChild(new TextureRect{Texture=GridTexture(id),CustomMinimumSize=new(px,px),
                SizeFlagsVertical=Control.SizeFlags.ShrinkCenter,ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,
                StretchMode=TextureRect.StretchModeEnum.KeepAspectCentered,
                TextureFilter=CanvasItem.TextureFilterEnum.LinearWithMipmaps});
        }
        Button Press(Control host,string title,Action action,Color ink,int width)
        {
            var b=Chip(host,title,action,width);
            b.CustomMinimumSize=new(width,32);
            b.SizeFlagsHorizontal=Control.SizeFlags.ShrinkBegin;
            b.SizeFlagsVertical=Control.SizeFlags.ShrinkCenter;
            b.AddThemeFontSizeOverride("font_size",15);
            WorkshopButton(b,ink,7);
            b.AddThemeColorOverride("font_color",ink);
            return b;
        }
        void Render()
        {
            if(!GodotObject.IsInstanceValid(page) || !page.IsVisibleInTree() ||
                !panel.IsOpen || panel.Station is not {} station || Session.Sim is not {PlayerShip:{} player} sim)return;
            foreach(var node in body.GetChildren()) {body.RemoveChild(node);node.QueueFree();}
            var system=sim.CurrentSystem;
            // Explicit, isolated QA trade fixture. It does not open unknown
            // routes, alter prices, dock ships, select routes or issue trades.
            if(!demo && Args().Contains("--autopilot") && Args().Contains("--services-demo=6") &&
               Args().Contains("--trade-trial") && Args().Contains("--prices-demo"))
            {
                demo=true;
                if(panel.GetParent() is Main owner)PilotStage(owner)=99;
                foreach(var gate in system.Gates)
                {
                    var adjacent=sim.Galaxy[gate.ToSystem];
                    if(!adjacent.Known)continue;
                    foreach(var depot in adjacent.Stations)
                        PriceBook.Record(sim,depot,adjacent.Id);
                }
            }
            string? local=system.RareZone?"orun":Reputation.RepublicOf(sim,system);
            var faction=sim.Galaxy.Faction(system.Owner);
            string style=system.RareZone?"orun":faction.ArtStyle;
            string emblem=style is "mavi" or "kehribar" or "korsan" or "orun" or "kul" or "orgu"
                ?"pr_crest_"+style:"pr_ui_port";
            var heading=Row(body,dark);
            Icon(heading,emblem,42);
            var region=new VBoxContainer{SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
            heading.AddChild(region);
            Text(region,WorldDecor.StationName(station)+"   /   "+system.Name,bright,18);
            float rep=local==null?0:Reputation.Get(sim,local);
            var badge=T(system.RareZone?"SPECIES_ORUN":faction.NameKey);
            if(local!=null)badge+=$"   ·   {T(Reputation.TierKey(rep))}    {rep:+0.0;-0.0;0}";
            Text(region,badge,CultureInk(style));
            bool refused=Law.Refused(sim);
            if(local!=null)Text(heading,T("HUD_WANTED")+$"   {Law.WantedOf(sim,local):0.#}",soft,15,132);
            Text(heading,L(refused?"TD_REFUSE":"TD_OK"),refused?warning:mint,16,150);

            var ammo=Row(body,dark);
            Icon(ammo,"pr_round_case",38);
            var stats=Text(ammo,L("AM_LOAD")+$"   {player.Ammo}/{player.AmmoMax}     "+
                L("AM_CASE")+$"   {player.CargoOf(Uzay.Sim.World.Ordnance.Case):0}     "+L("AM_FREE")+$"   {player.CargoFree:0.#}",bright,16);
            stats.TooltipText=L("AM_HINT")+" "+L("AM_EMPTY");
            var buyCase=Press(ammo,L("AM_BUY")+$"    {Uzay.Sim.World.Ordnance.Price:0} ¢",()=>
            {
                var result=Uzay.Sim.World.Ordnance.Buy(sim,station);
                if(result==TradeResult.Ok) panel.Refresh();
                Callable.From(Render).CallDeferred();
            },gold,204);
            buyCase.Disabled=refused || sim.Credits<Uzay.Sim.World.Ordnance.Price || !Uzay.Sim.World.Ordnance.Fits(player) || sim.DockedStation(player)!=station;
            buyCase.TooltipText=stats.TooltipText;
            if(demo && !caseTrial && Args().Contains("--case-buy"))
            {
                caseTrial=true;
                float before=sim.Credits;
                if(!buyCase.Disabled)buyCase.EmitSignal(BaseButton.SignalName.Pressed);
                GD.Print($"[CaseBuy] docked={sim.DockedStation(player)==station} slots={RoomCargo.For(player).Slots.Count} free={player.CargoFree} cost={before-sim.Credits} cases={player.CargoOf(Uzay.Sim.World.Ordnance.Case)}");
            }
            Text(Row(body,dark,4),L("AM_HINT")+" "+L("AM_EMPTY"),soft,14);
            var goods=station.Market.Select(m=>m.Good).Distinct().ToList();
            if(goods.Count==0){Text(Row(body,dark),L("TD_NONE"),soft);return;}
            if(choice==null || !goods.Contains(choice))
                choice=goods.OrderByDescending(g=>PriceBook.Destinations(sim,station,g).Count()).First();
            string current=choice;
            int quantity=selection;
            var picker=Row(body,accent);
            var goodPicker=new OptionButton{FitToLongestItem=false,ClipText=true,CustomMinimumSize=new(145,34),
                SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
            picker.AddChild(goodPicker);
            WorkshopButton(goodPicker,blue);
            foreach(var id in goods)goodPicker.AddItem(Good(id));
            goodPicker.Select(goods.IndexOf(current));
            void Again(){notice="";Callable.From(Render).CallDeferred();}
            goodPicker.ItemSelected+=i=>{choice=goods[(int)i];Again();};
            Text(picker,L("TD_N"),soft,15,72);
            foreach(int amount in new[]{1,5,10,25})
            {
                var b=Press(picker,amount.ToString(),()=>{selection=amount;Again();},mint,42);
                b.ToggleMode=true;
                b.SetPressedNoSignal(quantity==amount);
            }
            Text(picker,$"{T("TRADE_STOCK")}   {station.Entry(current)!.Stock:0.#}",bright,15,154);
            Text(picker,$"{T("TRADE_IN_HOLD")}   {player.CargoOf(current):0.#}",bright,15,125);

            float buy=Economy.QuoteBuy(sim,station,current,quantity);
            float sell=Economy.QuoteSell(sim,station,current,quantity);
            bool illegal=sim.Good(current).Contraband;
            var actions=Row(body,dark);
            void ActionButton(bool acquire,float total)
            {
                string? reason=refused?"WANTED":!float.IsFinite(total)?"NOTENOUGHSTOCK":
                    acquire && total>sim.Credits?"NOTENOUGHCREDITS":acquire && player.CargoFree<quantity?"NOTENOUGHSPACE":
                    !acquire && player.CargoOf(current)<quantity-.001f?"NOTENOUGHCARGO":null;
                var card=new VBoxContainer{SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
                actions.AddChild(card);
                var value=new HBoxContainer();
                card.AddChild(value);
                Text(value,L(acquire?"TD_BID":"TD_ASK"),soft,14);
                Text(value,Money(total),acquire?gold:mint,18);
                var tip=reason==null?Good(current)+"  × "+quantity:T("TRADE_ERR_"+reason);
                if(reason==null && local!=null)
                    tip+=$"   ·   {T("SERVICE_REPUTATION")} {Reputation.TradeDelta(sim,local,total):+0.00;-0.00;0}";
                Text(card,tip,reason==null?bright:warning,13);
                void Trade()
                {
                    if(!panel.IsOpen || panel.Station!=station || Session.Sim!=sim || sim.PlayerShip!=player ||
                        !page.IsVisibleInTree() || current!=choice || quantity!=selection)return;
                    float latest=acquire?Economy.QuoteBuy(sim,station,current,quantity):Economy.QuoteSell(sim,station,current,quantity);
                    if(latest!=total){Again();return;}
                    var outcome=acquire?Economy.Buy(sim,player,station,current,quantity):Economy.Sell(sim,player,station,current,quantity);
                    if(outcome==TradeResult.Ok)
                    {
                        notice=L(acquire?"TD_BOUGHT":"TD_SOLD")+"   "+Good(current)+"  × "+quantity;
                    }
                    else notice=T("TRADE_ERR_"+outcome.ToString().ToUpperInvariant());
                    panel.Refresh();
                    Callable.From(Render).CallDeferred();
                }
                var button=Press(actions,T(acquire?"TRADE_BUY":"TRADE_SELL")+" ×"+quantity,Trade,acquire?gold:mint,102);
                button.Disabled=reason!=null;
                button.TooltipText=tip;
            }
            ActionButton(true,buy);
            ActionButton(false,sell);

            // Show only the docked facility. Remote market rows below keep
            // using recorded quotes, never this live production projection.
            if (LocalProduction.Preview(sim,station,current) is {} outlook)
            {
                var flow=Row(body,accent,5);
                Icon(flow,"pr_ui_clock",24);
                Text(flow,L("TD_MINUTE")+"  ·  "+Good(current),blue,15).TooltipText=L("TD_SIM");
                var now=station.Entry(current)!;
                Text(flow,$"{T("TRADE_STOCK")}   {now.Stock:0.#} → {outlook.Stock:0.#}",
                    outlook.Stock<now.Stock?gold:mint,15,220).TooltipText=L("TD_SIM");
                Text(flow,T("TRADE_BUY")+"   "+Money(outlook.Buy),gold,15,135).TooltipText=L("TD_SIM");
                Text(flow,T("TRADE_SELL")+"   "+Money(outlook.Sell),mint,15,135).TooltipText=L("TD_SIM");
                foreach (var recipe in station.Def.Recipes)
                {
                    var row=Row(body,dark,4);
                    var run=Economy.Production(station,recipe,recipe.Seconds);
                    float seconds=recipe.Seconds/StationGrowth.RateFactor(station);
                    Text(row,$"{L("TD_FLOW")}   {seconds:0.#} {L("TD_CYCLE")}",soft,14,155);
                    void Goods(Dictionary<string,float> terms)
                    {
                        bool first=true;
                        foreach (var (id,count) in terms)
                        {
                            if (station.Entry(id) is not {} stock) continue;
                            if (!first) Text(row,"+",soft,15,12);
                            first=false;
                            Color shade=run.Good==id?warning:current==id?mint:bright;
                            var item=Press(row,$"{count:0.##} × {Good(id)}",()=>
                            {
                                if(!page.IsVisibleInTree() || panel.Station!=station || sim!=Session.Sim)return;
                                choice=id;
                                Again();
                            },shade,138);
                            item.TooltipText=$"{Good(id)}   ·   {T("TRADE_STOCK")} {stock.Stock:0.##}   ·   {L("TD_PICK")}";
                        }
                    }
                    Goods(recipe.In);
                    Text(row,"→",blue,18,22);
                    Goods(recipe.Out);
                    var status=run.Reason switch
                    {
                        Economy.Limit.None => L("TD_READY"),
                        Economy.Limit.Invalid => L("TD_OFF"),
                        _ when run.Cycles>0 => L("TD_LIMIT"),
                        Economy.Limit.Input => L("TD_INPUT"),
                        _ => L("TD_FULL")
                    };
                    if (run.Good!=null && run.Reason!=Economy.Limit.Invalid)
                        status+="  ·  "+Good(run.Good);
                    var state=Text(row,status,run.Reason==Economy.Limit.None?mint:warning,14);
                    state.HorizontalAlignment=HorizontalAlignment.Right;
                }
                if (Args().Contains("--perf-log"))
                    GD.Print($"[LocalProduction] station={station.Id} lines={station.Def.Recipes.Count} good={current} stock={now.Stock} projected={outlook.Stock} bid={outlook.Sell}");
            }

            var head=Row(body,accent,4);
            Icon(head,"pr_ui_map",24);
            Text(head,L("TD_CHOICES")+"   /   "+Good(current),bright,16);
            if(illegal)Text(head,L("TD_FLAG")+"   ·   "+L("TD_RISK"),warning,14,230);
            if(notice.Length>0)Text(head,notice,mint,14,272);

            // Never consult a remote market for a live price or inventory.
            // Sort quoted bids only after separating feasible routes.
            var quotes=PriceBook.Destinations(sim,station,current)
                .Select(q=>(quote:q,sys:sim.Galaxy[q.System],route:Route.Plan(sim,q.System),
                    revenue:PriceBook.EstimatedSale(sim,q,quantity)))
                .OrderByDescending(x=>x.route!=null).ThenByDescending(x=>float.IsFinite(x.revenue))
                .ThenByDescending(x=>x.revenue).ThenByDescending(x=>x.quote.Seen).ToArray();
            if(quotes.Length==0)Text(Row(body,dark),L("TD_EMPTY"),soft);
            else
            {
                var labels=Row(body,dark,4);
                Text(labels,L("TD_MARKET"),soft,13);
                Text(labels,L("TD_LAST"),soft,13,90);
                Text(labels,L("TD_AGE"),soft,13,98);
                Text(labels,L("TD_LEGS"),soft,13,72);
                Text(labels,L("TD_EST"),soft,13,172).TooltipText=L("TD_DESC");
                Text(labels,"",soft,13,133);
                int line=0;
                foreach(var (quote,sys,path,revenue) in quotes)
                {
                    var row=Row(body,line++%2==0?accent:dark,4);
                    var stationName=sys.Name;
                    if(sys.Stations.FirstOrDefault(x=>x.Id==quote.StationId) is {} port)
                        stationName+="   ·   "+WorldDecor.StationName(port);
                    Text(row,stationName,bright,15);
                    Text(row,Money(quote.Sell),bright,15,90);
                    float age=Math.Max(0,PriceBook.AgeMinutes(sim,quote));
                    Text(row,$"{age:0.#} {L("TD_MIN")}",age>=PriceBook.StaleMinutes?gold:soft,15,98);
                    Text(row,path?.Count.ToString()??"—",soft,15,72);
                    float margin=revenue-buy;
                    var missing=age>=PriceBook.StaleMinutes?L("TD_STALE"):!float.IsFinite(revenue)?L("TD_DEPTH"):"—";
                    Text(row,float.IsFinite(margin)?$"{margin:+0.0;-0.0;0} ¢":missing,
                         !float.IsFinite(margin)?soft:margin>0?mint:margin<0?warning:bright,16,172).TooltipText=L("TD_DESC");
                    bool active=sim.RouteTarget==sys.Id;
                    string label=active?"CLEAR":path==null?"TD_LOST":path.Count==0?"TD_HERE":"TD_ROUTE";
                    var nav=Press(row,L(label),()=>
                    {
                        if(!panel.IsOpen||panel.Station!=station||Session.Sim!=sim||!page.IsVisibleInTree())return;
                        if(sim.RouteTarget==sys.Id)Route.Clear(sim);
                        else if(!Route.Set(sim,sys.Id))return;
                        if(Args().Contains("--perf-log"))GD.Print($"[MarketRoute] target={sim.RouteTarget} jumps={Route.HopsLeft(sim)}");
                        Again();
                    },active?gold:blue,133);
                    nav.Disabled=!active && path is not {Count:>0};
                    nav.TooltipText=path is {Count:>0}?system.Name+"  →  "+string.Join("  →  ",path.Select(i=>sim.Galaxy[i].Name)):L(label);
                }
                var note=Text(Row(body,dark),L("TD_DESC"),soft,13);
                note.AutowrapMode=TextServer.AutowrapMode.WordSmart;
            }
            if(Args().Contains("--perf-log"))GD.Print($"[TradeDesk] good={current} qty={quantity} buy={buy} sell={sell} quotes={quotes.Length} routes={quotes.Count(x=>x.route is {Count:>0})} refused={refused}");
        }
        page.VisibilityChanged+=()=>{if(page.IsVisibleInTree()){notice="";Callable.From(Render).CallDeferred();}};
    }
}
