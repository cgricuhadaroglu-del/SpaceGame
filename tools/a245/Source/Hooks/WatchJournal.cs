using Godot;
using Uzay.Game;
using Uzay.Sim.World;
using Stage = Uzay.Sim.World.LastWatch.Stage;
using WatchPoint = System.Numerics.Vector2;

namespace SpaceNext;

public static partial class Hooks
{
    sealed partial class Logbook
    {
        internal void OpenWatch() { page=4; Refresh(); }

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
            var signature = $"watch/{phase}/{home?.Id}/{near}/{canAccept}/{sim.CurrentSystem.Id}";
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
            card.AddChild(new TextureRect { Texture=GridTexture("pr_watch_relay"),
                ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,CustomMinimumSize=new Vector2(126,126),
                SizeFlagsVertical=Control.SizeFlags.ShrinkCenter });
            var head=new VBoxContainer { SizeFlagsHorizontal=Control.SizeFlags.ExpandFill };
            card.AddChild(head);
            Caption(head,L("LW_TITLE"),26,gold);
            var source=Caption(head,L("LW_FROM"+LastWatch.Source(sim)),17);
            source.ClipText=false;
            source.AutowrapMode=TextServer.AutowrapMode.WordSmart;
            if(home!=null)Caption(head,home.Name+"   /   "+WorldDecor.StationName(home.Stations[0]),17,blue);
            string Fee(bool tow) => tow ? $"{LastWatch.Reward(Stage.Tow)} ¢   ·   {L("E_M")} +6" : $"{LastWatch.Reward(Stage.Records)} ¢   ·   {L("E_R")} +18";
            if (phase is Stage.Rescued or Stage.Published)
            {
                Paragraph("✓   "+L("LW_CLOSED")+"     "+Fee(phase==Stage.Rescued),mint,20);
                Paragraph(L(phase==Stage.Rescued?"LW_SAFE":"LW_PUBLIC"),null,19);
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
            string number=phase==Stage.Relay?"01":LastWatch.Returning(phase)?"03":"02";
            Caption(step,number+"   /   "+L(LastWatch.Instruction(phase)),20,mint)
                .SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
            scanStatus=Caption(step,range,19,near?mint:gold);
            scanStatus.CustomMinimumSize=new Vector2(100,28);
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
                        LastWatch.Choose(sim,tow);
                        Refresh();
                    }),true,ink);
                    Caption(path,Fee(tow),17,ink);
                }
                return;
            }
            bool rescue=phase is Stage.Tow or Stage.ReturnTow;
            bool port=LastWatch.Returning(phase);
            Paragraph(L(rescue?"LW_AID":"LW_PROOF"));
            Paragraph(Fee(rescue),mint);
            Chip(root,L(port?"LW_HAND":LastWatch.Instruction(phase)),()=>{
                if(port) LastWatch.Deliver(sim);
                else LastWatch.Recover(sim);
                Refresh();
            }).Disabled=!near;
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
        bool site=Args().Contains("--watch-site");
        ship.Teleport(site ? relay+WatchPoint.UnitX*18 : relay,0);
        ship.Velocity=WatchPoint.Zero;
        if (!site)
        {
            if (Args().Contains("--watch-finish"))
            {
                LastWatch.Choose(sim,Args().Contains("--watch-tow"));
                ship.Teleport(LastWatch.Target(sim)!.Value,0);
                LastWatch.Recover(sim);
                ship.Teleport(LastWatch.Target(sim)!.Value,0);
                LastWatch.Deliver(sim);
            }
            if (!panel.IsOpen) panel.Toggle(sim);
            books201.GetValue(panel,_=>throw new InvalidOperationException("Missing journal")).OpenWatch();
        }
        GD.Print($"[WatchTrial] phase={LastWatch.Phase(sim)} source={LastWatch.Source(sim)} near={LastWatch.InRange(sim)}");
    }
}
