using Godot;
using Uzay.Sim;
using Uzay.Game;
using Uzay.Sim.AI;
using Uzay.Sim.Ships;
using V = System.Numerics.Vector2;

namespace SpaceNext;
public static partial class Hooks
{
    // A dedicated, opt-in autopilot world. No cheats, simulated hits or frozen ships.
    static void FleetTrial(Main main, int count)
    {
        if (count is not (10 or 25 or 50 or 100) ||
            Session.Sim is not { PlayerShip: {} player, BasicDesign: {} light, PirateDesign: {} pirate } sim)
            throw new ArgumentException("Expected an autopilot fleet of 10, 25, 50 or 100 ships");
        SurveyStart(main,sim);
        foreach (var old in sim.Ships.ToArray())
            if (old!=player) sim.Remove(old);
        var origin=player.Position+new V(0,-400);
        var rows=count switch {10=>3,25=>5,50=>7,_=>10};
        var size=Math.Max(10,2.15f*Math.Max(light.Radius,pirate.Radius));
        ShipDesign? escort=null, frigate=null, sniper=null;
        if (Args().Contains("--mixed-wings") && Session.Data is {} data)
        {
            ShipDesign Build(string id) =>
                ShipBuilder.Build(data.Blueprints.Single(b=>b.Id==id),data.Catalog,data.Build).Design
                ?? throw new InvalidDataException(id);
            escort=Build("mavi_frigate");
            frigate=Build("korsan_frigate");
            sniper=Build("pirate_sniper");
            size=Math.Max(size,2.1f*Math.Max(escort.Radius,frigate.Radius));
        }
        for(int i=0;i<count;i++)
        {
            bool enemy=(i&1)==1;
            int index=i/2;
            int rank=index/rows;
            int row=(index+rows/2)%rows;
            float x=15+rank*size+Math.Abs(row-(rows-1)*.5f)*.94f;
            float y=(row-(rows-1)*.5f)*size+(enemy?.22f*size:0);
            var point=origin+new V(enemy?x:-x,y);
            if(i==0){ player.Teleport(point,0);player.Velocity=V.Zero;continue; }
            var specialist = index==1 ? (enemy?frigate:escort) :
                             enemy && rank>0 && row%3==0 ? sniper : null;
            var ship=sim.Spawn(specialist ?? (enemy?pirate:light),point,enemy?MathF.PI:0,enemy?1:0,AiKind.Pirate);
            ship.Style=enemy?"korsan":"mavi";
        }
        // Optional tactical readout. All counts come from the current AI tick.
        // The timing benchmark leaves this layer off.
        Label[]? totals=null;
        Label[]? objectives=null;
        CanvasLayer? info=null;
        if (Args().Contains("--maneuvers"))
        {
            info=new CanvasLayer {Layer=12};
            main.AddChild(info);
            totals=new Label[2];
            objectives=new Label[2];
            for(int side=0;side<2;side++)
            {
                var ink=side==0 ? blue : new Color("ff9372");
                var tile=new PanelContainer {MouseFilter=Control.MouseFilterEnum.Ignore};
                info.AddChild(tile);
                tile.AddThemeStyleboxOverride("panel",Bar199(false,ink));
                tile.Position=new Vector2(18,side==0?20:181);
                var stack=new VBoxContainer();
                tile.AddChild(stack);
                Caption(stack,L(side==0?"TACTIC_FRIEND":"TACTIC_HOSTILE"),15,ink);
                totals[side]=Caption(stack,"",14);
                totals[side].CustomMinimumSize=new Vector2(221,83);
                objectives[side]=Caption(stack,"",14,mint);
                objectives[side].CustomMinimumSize=new Vector2(221,21);
            }
        }
        int peak=0, samples=0;
        bool pass=Args().Contains("--fleet-pass");
        GD.Print($"[FleetStart] initial={sim.Ships.Count} window={DisplayServer.WindowGetSize()} ships={light.Blueprint.Id}/{pirate.Blueprint.Id} interval={size}");
        bool tactical=Args().Contains("--tactics-only");
        var timing=tactical ? Array.Empty<ulong>() : new ulong[96];
        ulong last=0;
        long startBytes=0;
        int nodes=0, collections=0;
        SurveyCamera(main,sim,t=>
        {
            var view=main.GetViewportRect().Size;
            float z=pass?Mathf.SmoothStep(0,8,t):0;
            SupplyCamera(main)=WorldPoint(origin+new V(-4*z,Mathf.Sin(t*.8f)*z*4));
            SupplyZoom(main)=Mathf.Min(view.Y,view.X*9f/16)/((rows*size+14)*DecorUnit)*Mathf.Lerp(1,1.72f,z);
            peak=Math.Max(peak,sim.Projectiles.Count);
            if ((samples%6)==0 && totals!=null && objectives!=null)
                for(int side=0;side<totals.Length;side++)
                {
                    var status=FleetTactics.Status(sim,side);
                    totals[side].Text=$"{L("LEFT_FLANK")} {status.Left}    {L("RIGHT_FLANK")} {status.Right}\n"+
                        $"{L("CENTER_FORCE")} {status.Line}    {L("REGROUP_FORCE")} {status.Regroup}\n"+
                        $"{L("TACTIC_PINCER")} {status.Pincer}    {L("TACTIC_PRESSURE")} {status.Pressure}\n"+
                        $"{L("TACTIC_COVER")} {status.Cover}    {L("TACTIC_RANGE")} {status.Standoff}";
                    string reason=status.Objective switch
                    {
                        FleetObjective.Breach=>"TACTIC_BREACH",
                        FleetObjective.Exposed=>"TACTIC_EXPOSED",
                        FleetObjective.Wounded=>"TACTIC_WOUNDED",
                        FleetObjective.Line=>"TACTIC_LINE",
                        _=>"TACTIC_SEARCH"
                    };
                    objectives[side].Text=status.FocusId is int id ? $"#{id}   {L(reason)}" : L(reason);
                }
            if(samples==60 && Args().Contains("--perf-log"))
                for(int side=0;side<=1;side++)
                    GD.Print($"[Maneuver] side={side} {FleetTactics.Status(sim,side)}");
            if(tactical){samples++;return;}
            if(++samples==36)
            {
                startBytes=GC.GetTotalAllocatedBytes(false);
                collections=GC.CollectionCount(0);
                nodes=main.GetTree().GetNodeCount();
                last=Time.GetTicksUsec();
            }
            if(samples<=36||samples>36+timing.Length)return;
            var now=Time.GetTicksUsec();
            timing[samples-37]=now-last;
            last=now;
            if(samples!=36+timing.Length)return;
            long allocated=GC.GetTotalAllocatedBytes(false)-startBytes;
            var sizePx=DisplayServer.WindowGetSize();
            int countAfter=sim.Ships.Count,activeNodes=main.GetTree().GetNodeCount();
            GD.Print($"[FleetResult] count={count} width={sizePx.X} height={sizePx.Y} remaining={countAfter} projectiles={peak} nodes0={nodes} nodes1={activeNodes} bytes={allocated} gen0={GC.CollectionCount(0)-collections} rss={System.Environment.WorkingSet} frame_us={string.Join(',',timing)}");
        });
    }
}
