using Godot;
using Uzay.Game;
using Uzay.Sim.World;

namespace SpaceNext;

public static partial class Hooks
{
    static StructureGrid DisplayPlan(Station station) => WorldDecor.DemoStationKind is { } type
        ? PortLayout.Grid(type) : station.Grid;

    static void PortTraffic(WorldDecor world, Vector2 center, float radius, double clock, Station station) =>
        StationTraffic.DrawApproaches(world, center, radius, PortCycle.LocalTime(station.Id,clock), DisplayPlan(station),
            station.Level, Gfx.Q >= 2 ? 3 : Gfx.Q + 1);

    // Existing linked runtimes expect this signature and a null result to skip
    // the old orbital drawing pass.
    public static Texture2D? Service(string path, WorldDecor world, Station station, Vector2 c,
                                     float r, float t, string style)
    {
        PortTraffic(world,c,r,t,station);
        return null;
    }

    // Explicit autopilot recording only. The same clock and cell pair drive
    // the camera and the visitor. No writes to any market or ship manifest.
    static void PortTour(Main main)
    {
        if (Session.Sim is not {} sim || sim.Stations.FirstOrDefault() is not {} st) return;
        var args = Args();
        var grid = DisplayPlan(st);
        var center = WorldPoint(st.Position);
        float r = st.Def.Radius * DecorUnit;
        float pitch = grid.Span(r,st.Level)/grid.Size;
        bool yard = args.Contains("--shipyard") && PortLayout.Count(grid) > YardCycle.Slot;
        int index = yard ? YardCycle.Slot : args.Contains("--tug") ? 2 : args.Contains("--freighter") ? 1 : 0;
        if (PortLayout.Count(grid) <= index) return;
        var berth = StationTraffic.Lock(grid,r,st.Level,index);
        var dir = Vector2.FromAngle(StationTraffic.Heading(grid,index));
        bool vertical = Mathf.Abs(dir.Y) > .5f;
        bool close = args.Contains("--berth-close");
        bool wide = args.Contains("--port-wide");
        bool works = args.Contains("--plant-tour");
        bool repair = args.Contains("--service-watch");
        bool survey = args.Contains("--port-survey");
        bool log = args.Contains("--perf-log");
        if (args.Contains("--port-half")) sim.Clock.Speed = .5;
        // Keep the opt-in demo pilot outside the approach corridor, not over the visitor.
        if (sim.PlayerShip is {} spectator)
        {
            spectator.Teleport(st.Position + new System.Numerics.Vector2(-4,3)*st.Def.Radius,0);
            spectator.Velocity=System.Numerics.Vector2.Zero;
            HoldSupplyView(main)=true;
        }
        var origin = WorldSeconds(sim);
        var timer = new Godot.Timer {WaitTime=1d/60,Autostart=true};
        int last = -1;
        void Frame()
        {
            if (sim != Session.Sim) { timer.QueueFree(); return; }
            float clock = WorldSeconds(sim);
            float t = clock - origin;
            var cycle = PortCycle.Sample(index,PortCycle.LocalTime(st.Id,clock));
            float pitchUnit = pitch/64;
            float ship = StationTraffic.LaneDistance(cycle,r,pitchUnit);
            float half = grid.Span(r,st.Level)*.5f;
            var point = berth + dir * (ship*.5f - 9*pitchUnit);
            float shot = Mathf.Max(vertical?5.05f:3.65f, (ship/pitch + 3.6f) * (vertical ? 1.08f:.64f));
            float weight = close || repair ? 1 : Mathf.SmoothStep(1,6.5f,t) - Mathf.SmoothStep(14,20.5f,t);
            float width = half*2.85f;
            if (repair)
            {
                point = berth + dir*(ship+29*pitchUnit) + dir.Rotated(-Mathf.Pi/2)*39*pitchUnit;
                shot = 2.75f;
            }
            if (works)
            {
                float step = Mathf.SmoothStep(.5f,12,t);
                // Focal points are in the authored 16-cell station coordinate system.
                var target = grid.Kind switch
                {
                    "forge" => new Vector2(-5,-2.8f), "mining" => new Vector2(0,-2.95f),
                    "factory" => new Vector2(-1,-3.25f), "farm" => new Vector2(-4,-4),
                    "refinery" => new Vector2(5,0), _ => Vector2.Zero
                };
                point = target * pitch;
                shot = Mathf.Lerp(15,grid.Kind=="factory" ? 8.2f : 6.4f,step);
                weight = .6f+.4f*step;
            }
            if(wide) { weight=0; width=half*3.05f; }
            if(survey)
            {
                point=berth+dir*ship*.20f;
                weight=.12f+.58f*Mathf.SmoothStep(1,11,t);
                shot=7.5f;
            }
            if (yard)
            {
                var state = YardCycle.Sample(PortCycle.LocalTime(st.Id,clock));
                point = berth + dir * (63 + .66f * Mathf.Max(0,state.Ship)) * pitchUnit;
                shot = 5.6f;
                weight = 1;
                if (log && (int)(t*2) != last)
                    GD.Print($"[Yard] t={t:F2} refit={state.Refit} clamp={state.Lock:F2} weld={state.Weld:F2} thrust={state.Thrust:F2} scrap={state.Strip().Grip > 0} inspection={state.Inspection > 0} released={state.Cleared}");
            }
            SupplyCamera(main)=center+point*weight;
            SupplyZoom(main)=main.GetViewportRect().Size.Y/Mathf.Lerp(width,shot*pitch,weight);
            int stamp = (int)(t*2);
            if(log && stamp!=last)
            {
                last=stamp;
                var cargo = HoistCycle.Sample(index,cycle.Transfer);
                var drone = DroneCycle.Sample(index,StationTraffic.Parked(index,r,pitchUnit)/pitchUnit,cycle.Transfer);
                GD.Print($"[Port] t={t:F2} phase={cycle.Phase:F3} door={cycle.Door:F2} latch={cycle.Clamp:F2} ship={cycle.Docked} transfer={cycle.Transfer:F2} cargo={cargo.Mount} weld={drone.Weld:F2}");
            }
        }
        Frame();
        timer.Timeout+=Frame;
        main.AddChild(timer);
        GD.Print($"PORT {grid.Kind} berth={index} level={st.Level} slots={PortLayout.Count(grid)}");
    }
}
