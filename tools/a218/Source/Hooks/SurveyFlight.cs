using Godot;
using Uzay.Game;
using Uzay.Sim;
using Uzay.Sim.Flight;
using Uzay.Sim.Ships;
using Uzay.Sim.World;
using SimPoint = System.Numerics.Vector2;

namespace SpaceNext;

public static partial class Hooks
{
    // Both tours are opt-in test flights in a fresh autopilot game. They use the
    // same bodies, ships, traffic, clocks and rendering paths as ordinary flight.
    static void SurveyStart(Main main, Simulation sim)
    {
        PilotStage(main) = 99;
        HoldSupplyView(main) = false;
        sim.PiratesEnabled = sim.TrafficEnabled = sim.EventsEnabled = false;
        sim.Mech.PatrolTimer = -1;
        if (Args().Contains("--clean"))
            foreach (var panel in main.GetChildren().OfType<QuestTracker>()) panel.Visible = false;
    }

    static void SurveyCamera(Main main, Simulation sim, Action<float> sample)
    {
        var system = sim.CurrentSystem;
        var timer = new Godot.Timer { WaitTime = 1d/60, Autostart = true };
        float epoch = WorldSeconds(sim);
        void Frame()
        {
            if (sim != Session.Sim || sim.CurrentSystem != system)
            {
                SupplyCamera(main) = null;
                timer.QueueFree();
                return;
            }
            sample(WorldSeconds(sim)-epoch);
        }
        Frame();
        timer.Timeout += Frame;
        main.AddChild(timer);
    }

    static void OrbitTour(Main main)
    {
        if (Session.Sim is not { PlayerShip: not null } sim) return;
        var args = Args();
        string type = args.FirstOrDefault(x=>x.StartsWith("--planet-kind=",StringComparison.Ordinal))?[14..] ?? "ocean";
        bool eclipse = args.Contains("--eclipse");
        bool reverse = args.Contains("--orbit-reverse");
        bool logging = args.Contains("--perf-log");
        var g = sim.Galaxy;
        StarSystem? target = null;
        int index = -1;
        float best = float.MinValue;
        double time = WorldSeconds(sim);
        foreach (var sys in g.Systems)
        for (int i=0; i<sys.Planets.Count; i++)
        {
            var p = sys.Planets[i];
            if (!eclipse && p.Type!=type) continue;
            var pos = Surveys.PlanetPos(sys,p);
            float range = p.Size*2.5f;
            bool obstructed = sys.Asteroids.Any(a=>SimPoint.Distance(pos,a.Position)<range+a.Radius) ||
                sys.Stations.Any(a=>SimPoint.Distance(pos,a.Position)<range+a.Def.Radius*2) ||
                sys.Gates.Any(a=>SimPoint.Distance(pos,a.Position)<range+21) ||
                sys.Weather.Any(a=>SimPoint.Distance(pos,a.Center)<range+a.Radius) ||
                sys.Nebula is {} cloud && SimPoint.Distance(pos,cloud.Center)<range+cloud.Radius;
            bool ring = Celestials.PlanetLook(g.Seed,sys.Id,i,p.Type).Ring;
            float plane = .4f+i*.7f;
            float flat = ring?.32f:.58f+.08f*(i%3);
            var moons = Moons.For(g.Seed,sys,i);
            float sun = p.Angle+Mathf.Pi;
            float light = OrbitLight.Sun(plane,flat,sun).Z;
            float score = 4 - 4*Math.Abs(.50f-light) - (obstructed ? 16:0);
            if (args.Contains("--transit")) score += moons.Any(m=>OrbitLight.Project(m,time+4,p.Size,plane,flat,sun).InTransit) ? 50 : 0;
            if (p.Type=="gas") score += (ring ? 4:0) + 2*Math.Abs(MathF.Cos(plane));
            else if (ring) score -= 1;
            if (eclipse)
            {
                float merit = 0;
                foreach (var m in moons)
                {
                    var hit = OrbitLight.Project(m,time+4,p.Size,plane,flat,sun);
                    float weight = hit.ShadowOpacity*hit.ShadowRadius/p.Size;
                    if (hit.InTransit) weight *= 1.22f;
                    merit = Math.Max(merit,weight);
                }
                if (merit < .03f) continue;
                score += merit*100 - (ring?2:0);
            }
            else
            {
                foreach (var m in moons)
                {
                    var a = OrbitLight.Project(m,time+4,p.Size,plane,flat,sun);
                    if(Math.Abs(a.Offset.Y)<p.Size*1.34f && Math.Abs(a.Offset.X)<p.Size*2.15f &&
                       a.Offset.Length()>p.Size*1.08f) score += 2*a.Light;
                }
            }
            if(score>best) { best=score; target=sys; index=i; }
        }
        if (target==null) { GD.PushWarning("No planet for this survey."); return; }
        SurveyStart(main,sim);
        if (args.Contains("--orbit-fast")) sim.Clock.Speed=4;
        var planet = target.Planets[index];
        var focus = Surveys.PlanetPos(target,planet);
        sim.DebugEnterSystem(target.Id, target.Gates.FirstOrDefault()?.Position ?? SimPoint.Zero);
        var satellites = Moons.For(g.Seed,target,index);
        bool rings = Celestials.PlanetLook(g.Seed,target.Id,index,planet.Type).Ring;
        float angle = .4f + index*.7f, inclination = rings?.32f:.58f+.08f*(index%3);
        var center = WorldPoint(focus);
        int last = -1;
        GD.Print($"[Orbit] system={target.Name} body={planet.Type} index={index} rings={rings} moons={satellites.Count} score={best:F2} phase={OrbitLight.Sun(angle,inclination,planet.Angle+MathF.PI).Z:F2}");
        SurveyCamera(main,sim,t=>
        {
            float u = Mathf.SmoothStep(-1,9,args.Contains("--orbit-fast") ? t*.25f : t);
            if (reverse) u=1-u;
            float span = eclipse ? Mathf.Lerp(3.24f,2.62f,u) : rings ? Mathf.Lerp(4.62f,3.28f,u) : Mathf.Lerp(4.48f,2.40f,u);
            float size = planet.Size*DecorUnit;
            var view=main.GetViewportRect().Size;
            SupplyCamera(main)=center+new Vector2(.63f-.78f*u,.22f-.29f*u)*size;
            SupplyZoom(main)=Mathf.Min(view.Y,view.X*9f/16)/(span*size);
            if(logging && last!=(int)(t*2))
            {
                last=(int)(t*2);
                var frames = satellites.Select(m=>OrbitLight.Project(m,WorldSeconds(sim),planet.Size,angle,inclination,planet.Angle+MathF.PI)).ToList();
                GD.Print($"[Orbit] t={t:F2} shadow={frames.Select(f=>f.ShadowOpacity).DefaultIfEmpty().Max():F3} moonLight={frames.Select(f=>f.Light).DefaultIfEmpty(1).Min():F2} transit={frames.Any(f=>f.InTransit)}");
            }
        });
    }

    static string SignaturePort(string style) => style switch
    {
        "orun"=>"alien", "mavi"=>"trade", "kehribar"=>"mining",
        "kul"=>"forge", "korsan"=>"frontier", _=>"factory"
    };

    static void CultureTour(Main main)
    {
        if (Session.Sim is not { PlayerShip: not null } sim || Session.Data is not {} data) return;
        var args=Args();
        string style = args.FirstOrDefault(x=>x.StartsWith("--culture=",StringComparison.Ordinal))?[10..] ?? "mavi";
        if(!WorldDecor.GridStyles.Contains(style)) throw new ArgumentException("Unknown --culture");
        bool reverse = args.Contains("--port-first"), logging = args.Contains("--perf-log");
        var bp = data.Blueprints.Single(b=>b.Id==style+"_cruiser");
        var built = ShipBuilder.Build(bp,data.Catalog,data.Build);
        if (!built.IsValid || built.Design is not {} design) throw new InvalidDataException(bp.Id);
        var station = sim.Stations.First();
        SurveyStart(main,sim);
        // Style and station type use the existing inspection overrides. They never
        // change a faction, a docking radius or a player's campaign inventory.
        WorldDecor.DemoStationStyle = style;
        WorldDecor.DemoStationKind = SignaturePort(style);
        sim.DebugEnterSystem(sim.CurrentSystem.Id,station.Position);
        var ship=sim.ReplacePlayerShip(design);
        ship.Style=style;
        pilotCover=!args.Contains("--show-deck");
        sim.CrewTotal = Crew.Needed(ship);
        var center = station.Position;
        float portWidth = DisplayPlan(station).Span(station.Def.Radius,station.Level);
        var at = center + new SimPoint(-portWidth*.55f-design.Radius-6, -10.5f);
        if (args.Contains("--hull-close")) at.X -= 20;
        ship.Teleport(at,.20f);
        ship.Velocity = new SimPoint(.26f,1.62f);
        int last=-1;
        GD.Print($"[Culture] style={style} plan={bp.Id} station={DisplayPlan(station).Kind} width={portWidth:F1} hull={design.Hull.Width}x{design.Hull.Height}");
        SurveyCamera(main,sim,t=>
        {
            float u = Mathf.SmoothStep(-.5f,6.7f,t);
            if (reverse) u=1-u;
            var aim = SimPoint.Lerp(ship.Position,center,.42f+.15f*u);
            float h = Mathf.Lerp(48,46,u);
            if (args.Contains("--hull-close")) { aim=ship.Position; h=Mathf.Lerp(31,23,u); }
            if (args.Contains("--surface-close"))
            {
                aim=ship.Position;
                float span=Mathf.Max(design.Hull.Height,design.Hull.Width*9f/16);
                h=span*Mathf.Lerp(1.55f,1.10f,Mathf.SmoothStep(0,5,t));
            }
            if (args.Contains("--civic-close")) { aim=center; h=Mathf.Lerp(49,31,u); }
            ship.Control.TargetAngle=.20f-.046f*t;
            var view=main.GetViewportRect().Size;
            SupplyCamera(main)=WorldPoint(aim);
            SupplyZoom(main)=Mathf.Min(view.Y,view.X*9f/16)/(h*DecorUnit);
            if(logging && last!=(int)t)
            {
                last=(int)t;
                GD.Print($"[Culture] t={t:F2} angle={ship.Angle:F3} at={ship.Position} zoom={SupplyZoom(main):F2}");
            }
        });
    }
}
