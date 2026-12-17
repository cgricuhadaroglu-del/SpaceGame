using Godot;
using System.Reflection;
using Uzay.Game;
using Uzay.Sim;
using Uzay.Sim.AI;
using Uzay.Sim.Flight;
using Uzay.Sim.World;

namespace SpaceNext;

public static partial class Hooks
{
    // Called once from Warm, after Main has created the flight HUD. No additional
    // scene or input processor, and no buttons until the first wingman arrives.
    static void AttachWingOrders(Main main)
    {
        if (GodotObject.IsInstanceValid(main) && main.IsInsideTree() &&
            main.GetNodeOrNull<CanvasLayer>("Hud") is {} hud)
            _ = new WingOrders(main,hud);
    }

    sealed class WingOrders
    {
        readonly Main owner;
        readonly CanvasLayer hud;
        readonly SceneTree tree;
        readonly HFlowContainer actions;
        readonly PanelContainer targetPanel;
        readonly List<Func<bool>> blocking = new();
        readonly Button[] buttons = new Button[5];
        static readonly Key[] keys = [Key.Y,Key.U,Key.I,Key.O,Key.P];
        static readonly string[] symbols = ["fleet","ship","scan","fire","shield"];
        HBoxContainer? strip;
        ulong next;
        readonly bool trace;

        public WingOrders(Main main,CanvasLayer layer)
        {
            owner=main;
            hud=layer;
            tree=owner.GetTree();
            trace=Args().Contains("--perf-log");
            const BindingFlags fields=BindingFlags.Instance|BindingFlags.NonPublic;
            object? Find(string name)=>typeof(Main).GetField(name,fields)?.GetValue(owner);
            if(Find("_actionBar") is not HFlowContainer bar ||
               Find("_targetPanel") is not PanelContainer current)
                throw new InvalidOperationException("Flight controls missing");
            actions=bar;
            targetPanel=current;
            // Bind each open-state getter once. Some panels are CanvasLayers
            // with a hidden child, so layer visibility alone is not enough.
            foreach(string name in new[]{"_title","_map","_menu","_trade","_fleet","_log",
                    "_story","_codex","_captain","_research","_empire","_eventCard","_battleCard","_jump"})
            {
                var panel=Find(name);
                var property=panel?.GetType().GetProperty(name=="_jump"?"Running":"IsOpen");
                if(property?.PropertyType==typeof(bool) && property.GetMethod is {} getter)
                    blocking.Add(getter.CreateDelegate<Func<bool>>(panel));
            }
            if(Find("_crewPanel") is CrewPanel roster)blocking.Add(()=>roster.Visible);
            if(Find("_help") is Control help)blocking.Add(()=>help.Visible);
            if(Find("_cheats") is Control debug)blocking.Add(()=>debug.Visible);
            tree.ProcessFrame+=Tick;
            owner.TreeExiting+=Detach;
        }

        void Detach()
        {
            tree.ProcessFrame-=Tick;
            owner.TreeExiting-=Detach;
        }

        bool Flight()
        {
            if(!hud.Visible || !actions.IsVisibleInTree() || !owner.IsInsideTree() ||
                Session.Sim?.PlayerShip is not {Destroyed:false,Disabled:false} ||
                owner.GetViewport().GuiGetFocusOwner() is LineEdit or TextEdit)return false;
            foreach(var test in blocking)if(test())return false;
            return true;
        }

        void Build()
        {
            strip=new HBoxContainer {Name="WingOrders",MouseFilter=Control.MouseFilterEnum.Ignore,Visible=false};
            strip.AddThemeConstantOverride("separation",3);
            hud.AddChild(strip);
            for(int i=0;i<buttons.Length;i++)
            {
                int id=i;
                var chord=new InputEventKey{Keycode=keys[i],CtrlPressed=true,ShiftPressed=true};
                var b=new Button{ Icon=GridTexture("pr_ui_"+symbols[i]), ExpandIcon=true,
                    FocusMode=Control.FocusModeEnum.None,ClipText=true,Shortcut=new Shortcut{Events=[chord]},
                    TextureFilter=CanvasItem.TextureFilterEnum.LinearWithMipmaps };
                b.AddThemeConstantOverride("icon_max_width",18);
                b.AddThemeConstantOverride("h_separation",4);
                b.AddThemeFontSizeOverride("font_size",14);
                b.AddThemeFontOverride("font",UiTheme.Strong);
                b.AddThemeStyleboxOverride("normal",Bar199(false,i==3?gold:blue));
                b.AddThemeStyleboxOverride("hover",Bar199(true,mint));
                b.AddThemeStyleboxOverride("pressed",Bar199(true,gold));
                b.Pressed+=()=>Act(id);
                strip.AddChild(b);
                buttons[i]=b;
            }
        }

        static Ship? Hostile(Simulation sim)
        {
            var player=sim.PlayerShip;
            return player!=null && (player.Control.TargetId??player.CurrentTargetId) is int id &&
                sim.FindShip(id) is {Destroyed:false,Disabled:false} foe && foe.Faction!=player.Faction
                ? foe : null;
        }

        static bool Armed(Ship s,int group) => s.Ai==AiKind.Wingman && !s.Destroyed && !s.Disabled &&
            s.Order!=FleetOrder.Scout && s.MaxWeaponRange>0 && (group==0 || s.Group==group);

        void Act(int id)
        {
            if(!Flight() || Session.Sim is not {} sim || strip?.Visible!=true)return;
            var state=sim.Mech;
            if(!sim.Ships.Any(s=>s.Ai==AiKind.Wingman && !s.Destroyed && !s.Disabled))return;
            int affected=0;
            switch(id)
            {
                case 0:
                    // Skip empty groups and include 0 (all ships).
                    int slot=state.ActiveGroup;
                    do {slot=(slot+1)%(Groups.Max+1);} while(slot!=0 && Groups.Count(sim,slot)==0);
                    Groups.Select(sim,slot);
                    break;
                case 1:
                    state.Formation=(state.Formation+1)%FormationBonus.Count;
                    break;
                case 2:
                    state.FocusFire=!state.FocusFire;
                    break;
                case 3:
                    if(Hostile(sim) is not {} foe || !sim.Ships.Any(s=>Armed(s,state.ActiveGroup)))return;
                    affected=Groups.Attack(sim,foe);
                    break;
                case 4:
                    if(state.RallyCd>0 || !Fleet.Members(sim).Any(s=>!s.Disabled &&
                        s.Order is not (FleetOrder.Scout or FleetOrder.Trade)))return;
                    affected=Rally.Call(sim);
                    break;
            }
            if(trace)GD.Print($"[Wing] action={id} group={state.ActiveGroup} formation={state.Formation} focus={state.FocusFire} affected={affected} rally={state.RallyCd:F2}");
            next=0;
            Tick();
        }

        void Tick()
        {
            if(!Flight())
            {
                if(strip is {Visible:true})strip.Hide();
                return;
            }
            var now=Time.GetTicksMsec();
            if(now<next)return;
            next=now+125;
            var sim=Session.Sim!;
            var state=sim.Mech;
            int total=0,scope=0,fighters=0,recall=0,group=state.ActiveGroup;

            var foe=Hostile(sim);
            int attacking=0;
            foreach(var ship in sim.Ships)
            {
                if(ship.Ai!=AiKind.Wingman || ship.Destroyed || ship.Disabled)continue;
                total++;
                if(ship.Order is not (FleetOrder.Trade or FleetOrder.Scout))recall++;
                if(group!=0 && ship.Group!=group)continue;
                scope++;
                if(!Armed(ship,group))continue;
                fighters++;
                if(ship.Order==FleetOrder.Attack && ship.OrderTarget==foe?.Id)attacking++;
            }
            if(total==0){strip?.Hide();return;}
            var vp=owner.GetViewportRect().Size;
            float width=Math.Min(620,ConsoleLayout.Space((int)vp.X)-8);
            float y=Mathf.Max(54,targetPanel.Visible?targetPanel.GetGlobalRect().End.Y+5:0);
            if(width<278 || y+38>vp.Y*.38f){strip?.Hide();return;}
            if(strip==null)Build();
            float left=ConsoleLayout.Start((int)vp.X,(int)width);
            strip!.Position=new Vector2(left,Mathf.Round(y));
            strip.Size=new Vector2(width,32);
            bool compact=width<538;
            string Tr(string k)=>owner.Tr(k);
            void Set(int i,string text,string tooltip,bool active,bool available)
            {
                var b=buttons[i];
                int size=(int)((width-12)*(i switch{0=>.18f,1=>.24f,2=>.24f,_=>.17f}));
                b.CustomMinimumSize=new Vector2(size,32);
                // Width is logical HUD width and may shrink under UI scaling.
                string visible=compact && i>0 && i!=4?"":text;
                if(UiTheme.Strong.GetStringSize(visible,fontSize:14).X>size-40)
                    visible=i switch {
                        0=>group==0?scope.ToString():$"{group} · {scope}",
                        2=>Tr(state.FocusFire?"HUD_FOCUS_ON":"HUD_FOCUS_OFF"),
                        _=>""
                    };
                b.Text=visible;
                b.IconAlignment=b.Text.Length==0?HorizontalAlignment.Center:HorizontalAlignment.Left;
                b.TooltipText=text+"   Ctrl+Shift+"+keys[i]+"\n"+tooltip;
                // Keep the shortcut reserved even if it is temporarily unavailable,
                // so the corresponding unmodified flight action cannot leak through.
                b.Modulate=available?Colors.White:new Color(.56f,.65f,.71f);
                b.AddThemeColorOverride("font_color",active?mint:Colors.White);
                b.AddThemeColorOverride("icon_normal_color",active?mint:i==3?gold:blue);
            }
            string scopeLabel=group==0?Tr("ACT_FLEET"):string.Format(Tr("FLEET_GROUP"),group);
            Set(0,scopeLabel+" · "+scope,Tr("FLEET_GROUP_HELP"),group!=0,true);
            var form=Tr(Main.FormationKeys[state.Formation]);
            Set(1,form,string.Format(Tr("FLEET_FORMATION"),form)+"\n"+Tr("FLEET_FORMATION_TIP"),true,true);
            var focus=Tr(state.FocusFire?"FLEET_FOCUS_ON":"FLEET_FOCUS_OFF").Replace(" ({0})","");
            Set(2,focus,Tr("FLEET_FOCUS_TIP"),state.FocusFire,true);
            Set(3,Tr("FLEET_ORDER_ATTACK"),Tr("HUD_TARGET")+"  "+(foe?.Id.ToString()??"—")+"  ·  "+fighters,
                attacking>0,fighters>0&&foe!=null);
            Set(4,state.RallyCd>0?$"{Mathf.CeilToInt(state.RallyCd)} s":Tr("ACT_RALLY"),
                Tr("TIP_RALLY"),state.RallyTimer>0,recall>0&&state.RallyCd<=0);
            strip.Show();
        }
    }
}
