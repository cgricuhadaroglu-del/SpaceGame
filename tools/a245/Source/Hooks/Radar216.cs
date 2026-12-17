using Godot;
using Uzay.Game;
using Uzay.Sim;
using Uzay.Sim.AI;
using Uzay.Sim.World;
using WorldVec = System.Numerics.Vector2;

namespace SpaceNext;

public static partial class Hooks
{
    // The original Hud10Layer.Extent also drives MinimapToWorld. Keep the same
    // centre, north-up orientation and 170-unit hit region at every UI scale.
    public static void Radar216(Control layer, Simulation sim, float range, WorldVec? nav)
    {
        if (sim.PlayerShip is not {} player) return;
        var viewport = layer.GetViewportRect();
        var transform = layer.GetViewport().GetCanvasTransform();
        var atlas = GridArt.Get("pr_radar_marks");

        // Off-screen danger bearings are still available with the minimap off.
        int arrows = 0;
        foreach (var ship in sim.Ships)
        {
            if (ship.Destroyed || ship.Disabled || ship.Faction == 0 || ship.Ai is AiKind.Trader or AiKind.Drone ||
                WorldVec.DistanceSquared(player.Position,ship.Position) > 420f * 420f) continue;
            var p = transform * Units.ToPixels(ship.Position);
            if (viewport.Grow(-10).HasPoint(p)) continue;
            var dir = (p-viewport.GetCenter()).Normalized();
            var tip = RadarEdge(viewport,dir,34);
            RadarMark(layer,atlas,Echo.Danger,tip,17 + 4*ship.Design.Hull.SizeClass,new Color("ff665e"),dir.Angle());
            if (++arrows >= 16) break;
        }
        if (!Settings.Minimap || !(range > 0f)) return;

        const float radius = 85f;
        var sys = sim.CurrentSystem;
        var origin = viewport.Size - new Vector2(radius+16,radius+96);
        float scale = radius / range;
        Vector2 Map(WorldVec w) => origin + new Vector2(w.X-sys.StarPosition.X,w.Y-sys.StarPosition.Y)*scale;
        bool Inside(Vector2 point) => point.DistanceSquaredTo(origin) <= radius*radius;
        void Stamp(Echo symbol, Vector2 point, float span, Color? tint = null)
        {
            if (Inside(point)) RadarMark(layer,atlas,symbol,point,span,tint ?? Colors.White);
        }

        layer.DrawTextureRect(GridArt.Get("pr_radar_scope"),Square196(origin,184),false);
        // Range rings belong to the system, not the ship. Motion is on the game clock.
        if (!gentle && Settings.VfxScale >= .45f)
        {
            var seconds = sim.Clock.SimSeconds + sim.Clock.Alpha * SimClock.StepSeconds;
            float phase = (float)(seconds % 6 * (Math.Tau / 6));
            layer.DrawSetTransform(origin,phase);
            layer.DrawTextureRect(GridArt.Get("pr_radar_sweep"),Square196(Vector2.Zero,2*radius),false);
            layer.DrawSetTransform(Vector2.Zero);
        }

        foreach (var body in Celestials.Here(sim))
        {
            if (body.Kind=="belt")
            {
                var span = body.Radius*scale*2;
                if (span <= 2*radius)
                    layer.DrawTextureRect(GridArt.Get("nav_orbit"),Square196(origin,span),false,new Color("ffdb97cc"));
                continue;
            }
            var point = Map(Celestials.PosOf(sim,body));
            if (body.Kind=="blackhole") Stamp(Echo.Singularity,point,13);
            else Stamp(Echo.Body,point,8,RadarColor(body.Kind));
        }
        foreach (var sight in Sights.Open(sim,sys))
            Stamp(Echo.Sight,Map(sight.Pos),10,RadarColor(sight.Kind));
        foreach (var item in Derelicts.Here(sim))
            if (!item.Done) Stamp(Echo.Derelict,Map(new(item.X,item.Y)),7,new Color("b5c4e8"));
        foreach (var item in Uniques.Here(sim))
            Stamp(Echo.Sight,Map(new(item.X,item.Y)),11,new Color("ff75e0"));
        if (sim.Mech.Merchant is {} mc && mc.System==sys.Id && mc.Sold<2)
            Stamp(Echo.Merchant,Map(new(mc.X,mc.Y)),10);

        foreach (var gate in sys.Gates)
            Stamp(Echo.Gate,Map(gate.Position),13,AncientGates.IsAncient(gate)?new Color("48fff7"):new Color("a3caff"));
        foreach (var station in sim.Stations)
            Stamp(Echo.Port,Map(station.Position),12);
        Stamp(Echo.Star,origin,12);
        foreach (var camp in Camps.Active(sim,sys))
        {
            var location = camp.Pos;
            foreach (var unit in sim.Ships)
            {
                if (unit.Camp!=camp.Index+1 || unit.Destroyed) continue;
                location=unit.Position;
                break;
            }
            Stamp(Echo.Camp,Map(location),15);
        }

        int hostiles = 0;
        var allied = FleetTactics.Status(sim,0);
        var opposing = FleetTactics.Status(sim,1);
        Vector2? focus = null, danger = null;
        foreach (var ship in sim.Ships)
        {
            if (ship.Destroyed || ship.Ai==AiKind.Drone || ship.Id==player.Id) continue;
            var point = Map(ship.Position);
            if (!Inside(point)) continue;
            bool friendly = ship.Faction==0;
            bool neutral = !friendly && ship.Ai==AiKind.Trader;
            if (!friendly && !neutral && !ship.Disabled) hostiles++;
            // Tag contacts already on the scope only. An allied unit under
            // concentrated fire carries a danger mark even in a dense group.
            if (!ship.Disabled && !neutral)
            {
                if (!friendly && allied.FocusId==ship.Id && Sensors.Sees(sim,player,ship)) focus=point;
                if (friendly && opposing.FocusId==ship.Id &&
                    opposing.Pincer+opposing.Pressure >= 2) danger=point;
            }
            var kind = friendly?Echo.Friendly:neutral?Echo.Cargo:Echo.Hostile;
            var color = friendly?new Color("66ffe3"):neutral?new Color("becada"):new Color("ff564b");
            float span = 5f + ship.Design.Hull.SizeClass;
            RadarMark(layer,atlas,kind,point,span,ship.Disabled?new Color(color,.6f):color);
        }

        // The viewport can leave the system. Truncate all four edges to the
        // clickable disc instead of drawing through its bezel into the HUD.
        var inverse = transform.AffineInverse();
        var a = Map(Units.ToWorld(inverse * viewport.Position));
        var b = Map(Units.ToWorld(inverse * viewport.End));
        var frame = new Rect2(a,b-a).Abs();
        RadarFrame(layer,frame,origin,radius);
        if (focus is {} mark) Stamp(Echo.Lock,mark,18,new Color("84e5ff"));
        if (danger is {} breach) Stamp(Echo.Danger,breach,16,new Color("ff9464"));
        var me = Map(player.Position);
        if (Inside(me))
            RadarMark(layer,atlas,Echo.Pilot,me,16,Colors.White,player.InterpolatedAngle((float)sim.Clock.Alpha));
        if (nav is {} waypoint) Stamp(Echo.Lock,Map(waypoint),19,new Color("ffc254"));

        // Readouts sit in the unused corners. On hover show pilot-to-cursor
        // distance in world units without taking over the click handlers.
        var mouse = layer.GetLocalMousePosition();
        var hover = Inside(mouse);
        var cyan = new Color("83eddf");
        var gauge = origin + new Vector2(-92,-78);
        var ink = new Color("061426ee");
        GridRuns.Fill(layer,new Rect2(gauge.X-2,gauge.Y-12,42,16),ink);
        RadarMark(layer,atlas,hover?Echo.Lock:Echo.Gate,gauge+new Vector2(5,-4),12,cyan);
        var readout = hover ? mouse.DistanceTo(me)/scale : range;
        layer.DrawString(ThemeDB.FallbackFont,gauge+new Vector2(13,0),readout.ToString("0"),
                         HorizontalAlignment.Left,34,12,cyan);
        if (hostiles!=0)
        {
            var counter = origin + new Vector2(58,-78);
            var alert = new Color("ff8870");
            GridRuns.Fill(layer,new Rect2(counter.X-2,counter.Y-12,36,16),ink);
            RadarMark(layer,atlas,Echo.Hostile,counter+new Vector2(5,-4),11,alert);
            layer.DrawString(ThemeDB.FallbackFont,counter+new Vector2(13,0),hostiles.ToString(),
                             HorizontalAlignment.Left,23,12,alert);
        }
        if (hover) Stamp(Echo.Lock,mouse,19,cyan);
    }

    public static void RadarNav216(Control layer, Simulation sim, WorldVec? nav)
    {
        if (nav is not {} destination || sim.PlayerShip is not {} player) return;
        var viewport = layer.GetViewportRect();
        var point = layer.GetViewport().GetCanvasTransform() * Units.ToPixels(destination);
        if (viewport.Grow(-30).HasPoint(point)) return;
        var dir = (point - viewport.GetCenter()).Normalized();
        var tip = RadarEdge(viewport,dir,60);
        var tint = new Color("ffcf68");
        RadarMark(layer,GridArt.Get("pr_radar_marks"),Echo.Route,tip,32,tint,dir.Angle());
        var label = tip - dir*34 + new Vector2(-30,5);
        layer.DrawString(ThemeDB.FallbackFont,label,WorldVec.Distance(destination,player.Position).ToString("0"),
                         HorizontalAlignment.Center,60,14,tint);
    }

    static Vector2 RadarEdge(Rect2 viewport, Vector2 dir, float padding)
    {
        var bounds = viewport.Size*.5f - Vector2.One*padding;
        var travel = Mathf.Min(bounds.X/Mathf.Max(.001f,Mathf.Abs(dir.X)),bounds.Y/Mathf.Max(.001f,Mathf.Abs(dir.Y)));
        return viewport.GetCenter()+dir*travel;
    }

    static void RadarFrame(Control layer, Rect2 box, Vector2 origin, float radius)
    {
        var color = new Color("bcecf4b3");
        void Edge(float offset, float start, float stop, bool vertical)
        {
            float d = offset-(vertical?origin.X:origin.Y);
            float half = Mathf.Sqrt(Mathf.Max(0,radius*radius-d*d));
            float mid = vertical?origin.Y:origin.X;
            start = Mathf.Max(start,mid-half);
            stop = Mathf.Min(stop,mid+half);
            if (stop<=start) return;
            GridRuns.Strip(layer,vertical?new(offset,start):new(start,offset),
                                 vertical?new(offset,stop):new(stop,offset),color,1);
        }
        Edge(box.Position.Y,box.Position.X,box.End.X,false);
        Edge(box.End.Y,box.Position.X,box.End.X,false);
        Edge(box.Position.X,box.Position.Y,box.End.Y,true);
        Edge(box.End.X,box.Position.Y,box.End.Y,true);
    }

    enum Echo { Pilot, Danger, Route, Lock, Star, Gate, Port, Cargo, Friendly, Hostile, Camp, Merchant,
                Sight, Derelict, Body, Singularity }

    static void RadarMark(Control layer, Texture2D atlas, Echo symbol, Vector2 center, float size, Color tint, float angle=0)
    {
        var source = new Rect2(((int)symbol%4)*64,((int)symbol/4)*64,64,64);
        if (angle!=0) layer.DrawSetTransform(center,angle);
        layer.DrawTextureRectRegion(atlas,Square196(angle==0?center:Vector2.Zero,size),source,tint);
        if (angle!=0) layer.DrawSetTransform(Vector2.Zero);
    }

    static Color RadarColor(string kind) => kind switch
    {
        "camp" or "hunters" or "nest" => new Color("ff6b5c"),
        "station" => new Color("ffd97f"),
        "wreckfield" or "depot" or "derelict" => new Color("b3d9ff"),
        "skirmish" => new Color("ffaf59"),
        "blackhole" => new Color("cc99ff"),
        "pulsar" => new Color("8cf2ff"),
        "comet" => new Color("bff2ff"),
        "binary" => new Color("ffcc8c"),
        "landmark" => new Color("b8f2b3"),
        _ => new Color("d9d9d9")
    };
}
