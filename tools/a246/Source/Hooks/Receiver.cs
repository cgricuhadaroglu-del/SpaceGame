using Godot;
using Uzay.Game;
using Uzay.Sim.World;
namespace SpaceNext;

public static partial class Hooks
{
    // Only the explicit autopilot trial creates a campaign fixture. Use the
    // normal receiver transitions and the same buttons as a saved campaign.
    static void EchoTrial(Main main)
    {
        if(Session.Sim is not {PlayerShip:{} ship} sim ||
            main.GetChildren().OfType<CaptainPanel>().FirstOrDefault() is not {} panel)return;
        HoldSupplyView(main)=true;
        var story=sim.MainStory;
        story.On=true;
        story.Arcs.RemoveAll(a=>a.Id==MainStory.MainId);
        story.Era=4;
        var echo=story.Echo=new EchoState {Reply=1,Decisions=["archive","crew","archive","crew"]};
        if(!EchoLog.Accept(sim))throw new InvalidOperationException("Echo trial needs a home station");
        ship.Teleport(EchoLog.Point(sim),0);
        if(!Args().Contains("--echo-scan")||Args().Contains("--echo-home"))EchoLog.Step(sim,10);
        if(Args().Contains("--echo-home"))
        {
            EchoLog.SwitchBand(echo,0);
            EchoLog.SwitchBand(echo,2);
            EchoLog.LockSignal(echo);
            for(int i=0;i<2;i++)
            {
                ship.Teleport(EchoLog.Point(sim),0);
                EchoLog.Step(sim,10);
            }
            ship.Teleport(EchoLog.Point(sim),0);
        }
        if(!panel.IsOpen)panel.Toggle(sim);
        books201.GetValue(panel,_=>throw new InvalidOperationException("No captain logbook")).OpenReceiver();
        GD.Print($"[EchoTrial] {EchoLog.Key(echo)} docked={EchoLog.AtHome(sim)}");
    }
    sealed partial class Logbook
    {
        internal void OpenReceiver(){page=1;Refresh();}
        void Receiver(EchoState e)
        {
            var row=new HBoxContainer();
            row.AddThemeConstantOverride("separation",16);
            root.AddChild(row);
            var size=new Vector2(144,144);
            var dial=new TextureRect { Texture=GridTexture("echo_receiver"), CustomMinimumSize=size,
                SizeFlagsVertical=Control.SizeFlags.ShrinkCenter, ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize };
            row.AddChild(dial);
            var sweep=new TextureRect { ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,
                Texture=GridTexture("echo_sweep"), Size=size, PivotOffset=size/2, MouseFilter=Control.MouseFilterEnum.Ignore };
            dial.AddChild(sweep);
            sweep.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
            var tree=panel.GetTree();
            void ReadSignal()
            {
                if(!panel.IsOpen)return;
                float span=EchoLog.Seconds(e);
                sweep.Rotation=Mathf.Tau*(e.Tuning?e.Bands/16f:span>0?e.Elapsed/span:0);
                sweep.Modulate=e.Interference?new Color("ff745c"):e.Tuning?gold:mint;
            }
            ReadSignal();
            tree.ProcessFrame+=ReadSignal;
            dial.TreeExited+=()=>tree.ProcessFrame-=ReadSignal;
            var readings=new VBoxContainer { SizeFlagsHorizontal=Control.SizeFlags.ExpandFill,
                SizeFlagsVertical=Control.SizeFlags.ShrinkCenter };
            row.AddChild(readings);
            Caption(readings,L(e.Reply==1?"E_FAR":"E_NEAR"),18,blue);
            if(e.Tuning)
            {
                var hint=Caption(readings,L("E_CODEC"),16);
                hint.ClipText=false;
                hint.AutowrapMode=TextServer.AutowrapMode.WordSmart;
                hint.SizeFlagsHorizontal=Control.SizeFlags.ExpandFill;
            }
            var switches=new HBoxContainer();
            readings.AddChild(switches);
            for(int i=0;i<4;i++)
            {
                int band=i;
                bool high=(e.Bands&(1<<i))!=0;
                var track=new VBoxContainer{SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
                switches.AddChild(track);
                Caption(track,$"0{i+1}    "+L(e.Decisions[i]=="archive"?"E_ARCH":"E_HAND"),16,blue);
                if(e.Tuning)
                {
                    var button=Chip(track,L(high?"E_HIGH":"E_LOW"),()=>{EchoLog.SwitchBand(e,band);Refresh();});
                    Accent(button,true,high?gold:mint);
                }
                else Caption(track,e.Aligned?L(high?"E_HIGH":"E_LOW"):"—",17,high?gold:mint);
            }
            if(e.Tuning)
            {
                var lockRow=new HBoxContainer();
                readings.AddChild(lockRow);
                Accent(Chip(lockRow,L("E_SYNC"),()=>{EchoLog.LockSignal(e);Refresh();}),true,gold);
                if(e.Interference)
                {
                    int wrong=e.Bands^EchoLog.Code(e);
                    Caption(lockRow,L("E_STATIC")+"   "+(1+System.Numerics.BitOperations.TrailingZeroCount((uint)wrong)),16,gold).ClipText=false;
                }
            }
            else if(e.Aligned)Caption(readings,L("E_LINK"),16,mint);
        }
    }
}
