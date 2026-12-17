using Godot;
using Uzay.Game;
using Uzay.Sim.World;
using Stage = Uzay.Sim.World.LastWatch.Stage;
using WatchPoint = System.Numerics.Vector2;

namespace SpaceNext;

public static partial class Hooks
{
    static string WatchIcon(Stage stage) => stage switch
    {
        Stage.Lifeboat => "pr_watch_lifeboat",
        Stage.Recorder => "pr_watch_recorder",
        Stage.Tow or Stage.ReturnTow or Stage.Rescued => "pr_watch_tug",
        Stage.Records or Stage.ReturnRecords or Stage.Published => "pr_watch_archive",
        _ => "pr_watch_relay"
    };

    sealed partial class Logbook
    {
        internal void OpenWatch() { page=4; Refresh(); }

        // Explicit integration flight only. Exercise the actual translated controls,
        // including stale routes, optional cancellation and the disabled speed gate.
        internal void ControlTrial(Main main, bool tow)
        {
            var pilot = sim.PlayerShip!;
            Button Find(string key) => root.GetChildren().OfType<Button>()
                .Single(b => b.Text.StartsWith(L(key),StringComparison.Ordinal));
            void Press(string key)
            {
                var b = Find(key);
                if (b.Disabled) throw new InvalidOperationException("Disabled " + key);
                b.EmitSignal(BaseButton.SignalName.Pressed);
            }
            void Move(float velocity)
            {
                pilot.Teleport(LastWatch.Target(sim)!.Value,0);
                pilot.Velocity=WatchPoint.UnitX * velocity;
                Refresh();
            }
            Navigator(main)=LastWatch.Target(sim);
            Press("LW_FOLLOW");
            if (Navigator(main)!=LastWatch.Target(sim)) throw new InvalidOperationException("Stale marker");
            Press("LW_SKIP");
            if (!LastWatch.Returning(LastWatch.Phase(sim))) throw new InvalidOperationException("Cancel failed");
            Press("LW_FOLLOW");
            string take=tow?"LW_POD":"LW_BOX";
            Move(sim.Economy.DockSpeed+1);
            if (!Find(take).Disabled) throw new InvalidOperationException("Fast boarding");
            Move(0);
            Press(take);
            Move(0);
            var before=sim.Credits;
            Press("LW_HAND");
            if (Navigator(main)!=null || sim.Credits-before!=(tow?480:360))
                throw new InvalidOperationException("Unexpected settlement");
            GD.Print($"[WatchControls] tow={tow} reward={sim.Credits-before} cleared=True");
        }

        void RouteStrip(Stage phase, bool saved)
        {
            bool settled = phase is Stage.Rescued or Stage.Published;
            bool branch = phase != Stage.Relay;
            bool tow = LastWatch.Rescue(phase);
            bool returning = LastWatch.Returning(phase);
            bool optional = LastWatch.Detour(phase);
            var strip = new HBoxContainer();
            strip.AddThemeConstantOverride("separation",8);
            root.AddChild(strip);
            void Step(string key,string icon,bool done,bool current,string fallback="LW_PENDING")
            {
                var body = new PanelContainer { SizeFlagsHorizontal=Control.SizeFlags.ExpandFill };
                Color color = done ? mint : current ? gold : new Color("829bb1");
                body.AddThemeStyleboxOverride("panel",Bar199(current,color));
                strip.AddChild(body);
                var line = new HBoxContainer();
                body.AddChild(line);
                line.AddChild(new TextureRect
                {
                    Texture=GridTexture(icon), CustomMinimumSize=new Vector2(40,40),
                    ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,
                    StretchMode=TextureRect.StretchModeEnum.KeepAspectCentered,
                    SizeFlagsVertical=Control.SizeFlags.ShrinkCenter,
                    Modulate=new Color(Colors.White,done||current ? 1f : .58f)
                });
                var labels=new VBoxContainer { SizeFlagsHorizontal=Control.SizeFlags.ExpandFill };
                line.AddChild(labels);
                Caption(labels,L(key),16,color);
                Caption(labels,L(done?"LW_COMPLETE":current?"LW_TRANSIT":fallback),14);
            }
            Step("LW_STEP1","pr_watch_relay",branch,!branch);
            Step(!branch?"LW_CHOICE2":tow?"LW_STEP2":"LW_STEP3",
                !branch?"nav_signal":WatchIcon(tow?Stage.Tow:Stage.Records),
                optional||returning||settled,phase is Stage.Tow or Stage.Records);
            Step(!branch?"LW_OPTIONAL":tow?"LW_STEP4":"LW_STEP5",
                !branch?"nav_signal":WatchIcon(tow?Stage.Lifeboat:Stage.Recorder),
                saved,optional,settled?"LW_SKIPPED":branch?"LW_OPTIONAL":"LW_PENDING");
            Step("LW_STEP6","station_trade",settled,returning);
        }

        void WatchPage()
        {
            var phase = LastWatch.Phase(sim);
            var home = LastWatch.Origin(sim);
            bool near = LastWatch.InRange(sim);
            bool canAccept = phase==Stage.Silent ? LastWatch.HasPort(sim) :
                home!=null && sim.PlayerShip is { Destroyed:false, Disabled:false };
            var target = LastWatch.Target(sim);
            string range = target is {} point && sim.PlayerShip is {} player ?
                $"{WatchPoint.Distance(player.Position,point):0} m" : "";
            bool optional = LastWatch.Detour(phase);
            bool saved = LastWatch.RecoveredExtra(sim);
            bool ready = near && (!optional || LastWatch.Stable(sim));
            if (optional && near && sim.PlayerShip is {} boat)
                range = $"{boat.Velocity.Length():0.0} / {sim.Economy.DockSpeed:0.0} m/s";
            void Change(Func<bool> action)
            {
                if (action() && target.HasValue && panel.GetParent() is Main main && Navigator(main) == target)
                    Navigator(main) = LastWatch.Target(sim);
                Refresh();
            }
            var signature = $"watch/{ready}/{saved}/{phase}/{home?.Id}/{near}/{canAccept}/{sim.CurrentSystem.Id}";
            if (signature == stamp)
            {
                if (scanStatus != null) scanStatus.Text=range;
                return;
            }
            stamp=signature;
            scanStatus=null;
            Clear();
            var card = new HBoxContainer();
            card.AddThemeConstantOverride("separation",20);
            root.AddChild(card);
            card.AddChild(new TextureRect { Texture=GridTexture(WatchIcon(phase)),
                ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,CustomMinimumSize=new Vector2(126,126),
                SizeFlagsVertical=Control.SizeFlags.ShrinkCenter });
            var head=new VBoxContainer { SizeFlagsHorizontal=Control.SizeFlags.ExpandFill };
            card.AddChild(head);
            Caption(head,L("LW_TITLE"),26,gold);
            var source=Caption(head,L("LW_FROM"+LastWatch.Source(sim)),17);
            source.ClipText=false;
            source.AutowrapMode=TextServer.AutowrapMode.WordSmart;
            if(home!=null)Caption(head,home.Name+"   /   "+WorldDecor.StationName(home.Stations[0]),17,blue);
            if (phase is not (Stage.Silent or Stage.Offer)) RouteStrip(phase,saved);
            string Fee(bool tow) => tow ? $"{LastWatch.Reward(Stage.Tow) + (saved ? LastWatch.ExtraPay : 0)} ¢   ·   {L("E_M")} +6" : $"{LastWatch.Reward(Stage.Records) + (saved ? LastWatch.ExtraPay : 0)} ¢   ·   {L("E_R")} +18";
            if (phase is Stage.Rescued or Stage.Published)
            {
                Paragraph("✓   "+L("LW_CLOSED")+"     "+Fee(phase==Stage.Rescued),mint,20);
                Paragraph(L(phase==Stage.Rescued?"LW_SAFE":"LW_PUBLIC"),null,19);
                if (saved) Paragraph(L(phase==Stage.Rescued?"LW_DONE_TOW":"LW_DONE_LOG"),mint);
                return;
            }
            if (phase is Stage.Silent or Stage.Offer)
            {
                Paragraph(L("LW_STORY"));
                if (!canAccept) Paragraph(L("LW_WAIT"),gold);
                Chip(root,L("LW_ACCEPT"),()=>{LastWatch.Accept(sim);Refresh();}).Disabled=!canAccept;
                return;
            }
            if (home==null) { Paragraph(L("LW_WAIT"),gold); return; }
            var step=new HBoxContainer();
            root.AddChild(step);
            string number=optional?"02B":phase==Stage.Relay?"01":LastWatch.Returning(phase)?"03":"02";
            Caption(step,number+"   /   "+L(LastWatch.Instruction(phase)),20,mint)
                .SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
            scanStatus=Caption(step,range,19,near?mint:gold);
            scanStatus.CustomMinimumSize=new Vector2(optional?184:100,28);
            if (!near)
            {
                Paragraph(L(LastWatch.Returning(phase)?"LW_FINAL":"LW_RANGE"),blue);
                Chip(root,L("LW_MARK")+"    ·    "+home.Name,()=>{
                    if (LastWatch.Target(sim) is {} spot && panel.GetParent() is Main main) Navigator(main)=spot;
                    else Route.Set(sim,home.Id);
                    panel.Close();
                });
            }
            if (phase==Stage.Relay)
            {
                Paragraph(L(near?"LW_CHOICE":"LW_STORY"),null,18);
                if (!near) return;
                var row=new HBoxContainer();
                row.AddThemeConstantOverride("separation",14);
                root.AddChild(row);
                foreach (bool tow in new[]{true,false})
                {
                    var path=new VBoxContainer { SizeFlagsHorizontal=Control.SizeFlags.ExpandFill };
                    row.AddChild(path);
                    var ink=tow?mint:gold;
                    Accent(Chip(path,L(tow?"LW_CALL":"LW_SEND"),()=>{
                        Change(()=>LastWatch.Choose(sim,tow));
                    }),true,ink);
                    Caption(path,Fee(tow),17,ink);
                }
                return;
            }
            bool rescue=LastWatch.Rescue(phase);
            bool port=LastWatch.Returning(phase);
            if (optional)
            {
                Paragraph(L("LW_HOLD")+"   ·   +"+LastWatch.ExtraPay+" ¢",ready?mint:gold);
                Chip(root,L(LastWatch.Instruction(phase)),()=>Change(()=>LastWatch.RetrieveExtra(sim))).Disabled=!ready;
                Chip(root,L("LW_SKIP"),()=>Change(()=>LastWatch.ToggleDetour(sim)));
                return;
            }
            if (!port) Paragraph(L(rescue?"LW_AID":"LW_PROOF"));
            else if (saved) Paragraph(L(rescue?"LW_TAKEN":"LW_SAVED"),mint);
            else if (target!=null)
            {
                Paragraph(L(rescue?"LW_ALERT":"LW_CACHE"));
                Chip(root,L("LW_FOLLOW")+"   ·   +"+LastWatch.ExtraPay+" ¢",()=>Change(()=>LastWatch.ToggleDetour(sim)));
            }
            Paragraph(Fee(rescue),mint);
            Chip(root,L(port?"LW_HAND":LastWatch.Instruction(phase)),()=>
                Change(()=>port ? LastWatch.Deliver(sim) : LastWatch.Recover(sim))).Disabled=!near;
        }
    }

    // Only dispatched by Warm on explicit automated flights.
    static void WatchTrial(Main main)
    {
        if (Session.Sim is not { PlayerShip:{} ship } sim ||
            main.GetChildren().OfType<CaptainPanel>().FirstOrDefault() is not {} panel) return;
        HoldSupplyView(main)=true;
        Events.Fire(sim,"distress");
        if (!LastWatch.Accept(sim) || LastWatch.Target(sim) is not {} relay)
            throw new InvalidOperationException("No local watch relay");
        var args = Args();
        bool site=args.Contains("--watch-site");
        bool extra=args.Contains("--watch-extra");
        bool finish=args.Contains("--watch-finish");
        bool home=args.Contains("--watch-return");
        ship.Teleport(relay,0);
        ship.Velocity=WatchPoint.Zero;
        if (args.Contains("--watch-leg") || extra || finish || home)
        {
            if (!LastWatch.Choose(sim,args.Contains("--watch-tow"))) throw new InvalidOperationException("No branch");
            ship.Teleport(LastWatch.Target(sim)!.Value,0);
            if (finish || extra || home)
            {
                if (!LastWatch.Recover(sim)) throw new InvalidOperationException("No payload");
                if (extra)
                {
                    if (!LastWatch.ToggleDetour(sim)) throw new InvalidOperationException("No secondary contact");
                    ship.Teleport(LastWatch.Target(sim)!.Value,0);
                    if ((home || finish) && !LastWatch.RetrieveExtra(sim)) throw new InvalidOperationException("No recovery");
                }
                if (finish)
                {
                    ship.Teleport(LastWatch.Target(sim)!.Value,0);
                    if (!LastWatch.Deliver(sim)) throw new InvalidOperationException("Failed to settle");
                }
            }
        }
        if (site && LastWatch.Target(sim) is {} point)
            ship.Teleport(point + WatchPoint.UnitX * 18,0);
        if (!site)
        {
            if (!panel.IsOpen) panel.Toggle(sim);
            var log = books201.GetValue(panel,_=>throw new InvalidOperationException("Missing journal"));
            log.OpenWatch();
            if (args.Contains("--watch-controls") && home && !extra && !finish)
                log.ControlTrial(main,args.Contains("--watch-tow"));
        }
        GD.Print($"[WatchTrial] phase={LastWatch.Phase(sim)} source={LastWatch.Source(sim)} near={LastWatch.InRange(sim)} extra={LastWatch.RecoveredExtra(sim)} pay={LastWatch.Payment(sim)}");
    }
}
