using Godot;
using Uzay.Game;
using Uzay.Sim;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;

namespace SpaceNext;

public static partial class Hooks
{
    static readonly string[] CulturePlans = ["mavi_cruiser","kehribar_cruiser","korsan_cruiser",
                                              "orun_cruiser","kul_cruiser","orgu_cruiser"];
    sealed class Foundry(string id, string edge)
    {
        public readonly string Name=id, Helm=$"pr_fleet_{id}_helm", Core=$"pr_fleet_{id}_core",
                               Plate=$"pr_fleet_{id}_plate", Inlay=$"pr_keel_{id}", Lamp=$"pr_fleet_{id}_lamp";
        public readonly Color Edge=new(edge);
    }
    static readonly Foundry azureYard=new("mavi","bbdfff"), amberYard=new("kehribar","ffc080"),
        pirateYard=new("korsan","d78064"), orunYard=new("orun","68efca"),
        ashYard=new("kul","b17599"), tallyYard=new("orgu","fafaf7");

    // A captured hull keeps its fittings. Named one-offs and player finishes
    // take precedence over fleet colours assigned by the current owner.
    static Foundry? FleetYard(ShipDesign d,Ship? ship)
    {
        if(HasFleetArt(Series(d)))return null;
        var look=d.Blueprint.Look ?? d.Blueprint.Race;
        if(look==null)look=RaiderModel(d)?"korsan":ship?.Style;
        return look switch {
            "mavi"=>azureYard, "kehribar"=>amberYard, "korsan"=>pirateYard,
            "orun"=>orunYard, "kul"=>ashYard, "orgu"=>tallyYard, _=>null
        };
    }

    // Service lids are staggered by rib and reflected across the keel. No
    // screen-space tests or surviving-neighbour counts can move them.
    static bool KeelInlay(ShipDesign d, PlacedPart p)
    {
        if(p.Def.Shape!=null || p.W!=1 || p.H!=1)return false;
        int rib=(int)p.CX+2*Math.Min((int)p.CY,d.Hull.Height-1-(int)p.CY);
        return p.Def.Id=="corridor" ? rib%3==0 : p.Def.Category==PartCategory.Armor && rib%3!=1;
    }

    // All mounts live inside their functional part. Use the original corner
    // masks for curved or bevelled armour. Paint, latches and wounds go last.
    static void FleetShell(CanvasItem layer,ShipDesign d,Vector2 origin,float u,float cover,Ship? ship=null)
    {
        if(cover<=0 || FleetYard(d,ship) is not {} yard)return;
        for(int i=0;i<d.Parts.Count;i++)
        {
            var p=d.Parts[i];
            var def=p.Def;
            bool lane=def.Id=="corridor";
            string? key=def.Category switch {
                PartCategory.Bridge when def.Width==2*def.Height=>yard.Helm,
                PartCategory.Reactor when def.Width==def.Height=>yard.Core,
                PartCategory.Armor when def.Shape!=null=>FleetCorner(p.ShapeChar),
                PartCategory.Armor when def.Width==1 && def.Height==1=>yard.Plate,
                _ when lane && def.Width==1 && def.Height==1=>yard.Plate,
                _=>null
            };
            if(key==null || ship!=null && (!ship.IsPartAlive(i)||ArmorState.Broken(ship.Cells,i)))continue;
            var size=new Vector2(def.Width,def.Height)*u;
            var box=new Rect2(origin+new Vector2(p.CX,p.CY)*u-size*.5f,size);
            float angle=Mathf.DegToRad(p.Rot);
            float wear=ship==null?0:1-Math.Clamp(ship.PartHp[i]/Math.Max(1,def.Hp),0,1);
            var metal=def.Shape!=null?yard.Edge:Colors.White;
            var tint=metal.Lerp(new Color("85523b"),wear);
            float alpha=cover;
            if(key==yard.Plate)
            {
                // Substitute the inlay for a solid face, keeping the existing
                // draw count. Reduced opacity on lanes reveals the steel below.
                bool inlaid=KeelInlay(d,p);
                if(inlaid)key=yard.Inlay;
                else if(lane && yard==amberYard)continue;
                if(lane)alpha*=inlaid?.74f:.32f;
                else if(!inlaid && yard==amberYard)alpha*=.32f;
                if(p.CY>d.Hull.Height*.5f)angle+=Mathf.Pi;
            }
            Mount197(layer,key,box,angle,new Color(tint,alpha));
            if(ship==null && key==yard.Core)
                Mount197(layer,yard.Lamp,box,angle,new Color(Colors.White,alpha*.88f));
        }
    }

    // Only the solid hardware is cached. Ticks come from simulation time,
    // so slowing or pausing the game also changes the rhythm of the lamps.
    static void FleetLamps(ShipView view,CanvasItem layer,Ship ship)
    {
        if(ship.Destroyed || ship.Disabled || !ship.PowerOk || view.GetParent() is EditorScreen)return;
        float cover=InteriorRoof(view);
        var d=ship.Design;
        if(cover<.75f || FleetYard(d,ship) is not {} yard)return;
        float t=MachineTime;
        int bank=0;
        foreach(int i in FlightGeometry.For(d).Cores)
        {
            var p=d.Parts[i];
            float phase=t*3f+bank++*Mathf.Pi;
            if(!ship.IsPartAlive(i)||ArmorState.Broken(ship.Cells,i))continue;
            float pulse=yard.Name switch {
                "mavi"=>.73f+.23f*MathF.Sin(phase),
                "kehribar"=>.57f+.42f*MathF.Tanh(3*MathF.Sin(phase)),
                "korsan"=>.57f+.28f*MathF.Sin(phase*2)+.15f*MathF.Cos(t*19),
                "orun"=>.43f+.55f*MathF.Pow(.5f+.5f*MathF.Sin(t*2+i),2),
                "kul"=>.66f+.2f*MathF.Sin(phase)+.13f*MathF.Sin(t*8),
                _=>.65f+.35f*MathF.Sin(phase)
            };
            float angle=Mathf.DegToRad(p.Rot);
            if(!gentle && yard==tallyYard)angle+=MathF.Floor(t*2)*Mathf.Pi*.5f;
            float level=(gentle?.72f:pulse)*cover*Math.Clamp(ship.PowerRatio,0,1);
            Mount197(layer,yard.Lamp,ModuleBox196(d,p),angle,new Color(Colors.White,level));
        }
    }
}
