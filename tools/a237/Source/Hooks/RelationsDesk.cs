using Godot;
using Uzay.Game;
using Uzay.Sim;
using Uzay.Sim.World;

namespace SpaceNext;

public static partial class Hooks
{
    // This panel is a projection. The transaction and the political preview
    // use the same one-hop relationships, limits and rare-zone rule.
    static void RelationsDesk(TradePanel panel, TabContainer tabs)
    {
        var scroll = new ScrollContainer { Name = "Standing",
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled };
        int index=tabs.GetTabCount();
        tabs.AddChild(scroll);
        tabs.SetTabTitle(index,L("AMBASSADORS"));
        var box = new VBoxContainer { SizeFlagsHorizontal=Control.SizeFlags.ExpandFill };
        box.AddThemeConstantOverride("separation",5);
        scroll.AddChild(box);
        int value=600;
        string? focus=null;
        var rose=new Color("ff957c");
        var muted=new Color("a9bfd2");
        static string FactionLabel(Simulation sim,string id) => id=="orun" ? "Orun" :
            TranslationServer.Translate(sim.Galaxy.Faction(id).NameKey);
        static string Style(Simulation sim,string id)=>id=="orun"?"orun":sim.Galaxy.Faction(id).ArtStyle;
        Label Text(Node parent,string s, int width,Color c,int pt=15)
        {
            var t=Caption(parent,s,pt,c);
            t.CustomMinimumSize=new Vector2(width,0);
            t.VerticalAlignment=VerticalAlignment.Center;
            if(width==0)t.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
            return t;
        }
        HBoxContainer Row()
        {
            var row=new HBoxContainer();
            row.AddThemeConstantOverride("separation",10);
            box.AddChild(row);
            return row;
        }
        bool pending=false;
        void QueueRefresh()
        {
            if (pending) return;
            pending=true;
            Callable.From(()=>
            {
                pending=false;
                if(GodotObject.IsInstanceValid(scroll) && scroll.IsVisibleInTree()) Refresh();
            }).CallDeferred();
        }
        void Refresh()
        {
            if (!panel.IsOpen || tabs.CurrentTab!=index || panel.Station is not {} station ||
                Session.Sim is not {PlayerShip:{} captain} sim) return;
            if (Args().Contains("--autopilot") && Args().Contains("--services-demo=7") &&
                panel.GetParent() is Main arena) PilotStage(arena)=99;
            foreach (var child in box.GetChildren()) { box.RemoveChild(child);child.QueueFree(); }
            bool refused=Law.Refused(sim);
            float Forecast(string id)=>refused?0:Reputation.TradeDelta(sim,id,value);
            var owner=Reputation.RepublicOf(sim,sim.CurrentSystem);
            var host=sim.CurrentSystem.RareZone?"orun":owner;
            var factions=Reputation.Republics(sim).Append("orun").Distinct().OrderByDescending(x=>x==host).ToArray();
            if (focus==null || !factions.Contains(focus)) focus=host??factions[0];
            var header=Row();
            Text(header,host==null?L("NEUTRAL_PORT"):FactionLabel(sim,host),0,mint,19);
            Text(header,L("TRADE_SAMPLE"),183,muted);
            foreach(int amount in new[]{200,600,1200})
            {
                var pick=Chip(header,amount+" ¢",()=>{ value=amount;QueueRefresh(); },91);
                pick.SizeFlagsHorizontal=Control.SizeFlags.ShrinkEnd;
                Accent(pick,value==amount,mint);
            }
            bool wide=tabs.Size.X>925;
            int titleW=wide?280:210;
            int numberW=wide?120:80;
            var titles=Row();
            Text(titles,L("POLITY"),titleW,muted,14);
            Text(titles,L("LOCAL_LINK"),numberW,muted,14);
            Text(titles,L("STANDING"),0,muted,14);
            Text(titles,L("TRADE_GAIN"),numberW,muted,14);
            Text(titles,L("PURSUE"),numberW,muted,14);
            foreach(string id in factions)
            {
                bool selected=focus==id;
                var row=Row();
                float current=Reputation.Get(sim,id), delta=Forecast(id);
                float wanted=Law.WantedOf(sim,id);
                float affinity=host==null||id=="orun"||host=="orun"?0:Law.Relation(sim,host,id);
                string name=FactionLabel(sim,id);
                var emblem=Chip(row,name,()=>{focus=id;QueueRefresh();},titleW);
                emblem.SizeFlagsHorizontal=Control.SizeFlags.ShrinkBegin;
                emblem.TooltipText=name;
                emblem.Alignment=HorizontalAlignment.Left;
                string style=Style(sim,id);
                if (WorldDecor.GridStyles.Contains(style))
                {
                    emblem.Icon=GridTexture("pr_crest_"+style);
                    emblem.ExpandIcon=true;
                    emblem.AddThemeConstantOverride("icon_max_width",29);
                }
                Accent(emblem,selected,CultureInk(style));
                Text(row,id==host?L("LOCAL_HOST"):affinity==0?"—":affinity.ToString("+0;-0;0"),
                     numberW,affinity<0?rose:affinity>0 || id==host?mint:muted);
                string tier=TranslationServer.Translate(Reputation.TierKey(current));
                var group=new HBoxContainer { SizeFlagsHorizontal=Control.SizeFlags.ExpandFill };
                row.AddChild(group);
                Text(group,$"{current:0.##}   {tier}",0,Colors.White);
                if (wide)
                {
                    var meter=new Control { CustomMinimumSize=new Vector2(152,25) };
                    group.AddChild(meter);
                    meter.Draw+=()=>
                    {
                        int filled=Mathf.RoundToInt(Math.Abs(current)/10);
                        for (int j=-10;j<10;j++)
                        {
                            bool on=current<0 ? j>=-filled && j<0 : j>=0 && j<filled;
                            var tone=on ? (current<0 ? rose:mint) : new Color("22374a");
                            GridRuns.Fill(meter,new Rect2(76+j*7,(meter.Size.Y-6)*.5f,6,6),tone);
                        }
                        GridRuns.Fill(meter,new Rect2(75,(meter.Size.Y-14)*.5f,1,14),muted);
                    };
                }
                Text(row,refused?"—":delta.ToString("+0.###;-0.###;0"),numberW,delta<0?rose:delta>0?mint:muted);
                Text(row,wanted>0?$"{wanted:0.#} / 100":"—",numberW,wanted>=Law.RefuseAt?rose:muted);
            }
            var line=Row();
            string key=focus;
            float standing=Reputation.Get(sim,key), forecast=standing+Forecast(key);
            float rebate=Math.Clamp(standing,0,100)*Reputation.PricePerPoint*100;
            var desc=key=="orun"?$"{L("ORUN_ACCESS")}  {Math.Max(0,Reputation.OrunPartTrust-standing):0.##}":
                $"{L("PRICE_EDGE")}  %{rebate:0.##}";
            Text(line,$"{FactionLabel(sim,key)}   ·   {standing:0.##} → {forecast:0.###}      {desc}",0,gold);
            float fine=Law.Fine(sim,key);
            if (key==owner && fine>0)
            {
                var settle=Chip(line,L("PAY_LOCAL")+"  "+fine+" ¢",()=>
                {
                    if (!panel.IsOpen || panel.Station!=station || sim!=Session.Sim || sim.PlayerShip!=captain ||
                        !scroll.IsVisibleInTree() || Law.Fine(sim,key)!=fine) { QueueRefresh();return; }
                    if (Law.PayFine(sim,captain,key)==TradeResult.Ok)
                        panel.Refresh();
                    QueueRefresh();
                },230);
                settle.Disabled=sim.Credits<fine;
            }
            string note=Law.Refused(sim)?L("PORT_REFUSED"):L("POLITICS_NOTE");
            var legend=Caption(box,note,14,Law.Refused(sim)?rose:muted);
            legend.ClipText=false;
            legend.CustomMinimumSize=new Vector2(0,36);
            legend.AutowrapMode=TextServer.AutowrapMode.WordSmart;
            if (Args().Contains("--perf-log"))
                GD.Print($"[Diplomacy] port={host} focus={focus} value={value} before={standing:F2} forecast={forecast:F3} refused={Law.Refused(sim)}");
        }
        tabs.TabChanged+=i=>{ if (i==index)QueueRefresh(); };
        scroll.VisibilityChanged+=()=>{if(scroll.IsVisibleInTree())QueueRefresh();else focus=null;};
    }
}
