using Godot;

namespace Uzay.Game;

/// <summary>Yalnızca iskele servisi. Dron ve ziyaretçi aynı yerel dönüşümü kullanır.</summary>
internal static class BerthDrone
{
    internal static void Draw(CanvasItem layer, Vector2 origin, float heading, float unit,
        PortCycle cycle, float targetX, Color accent, bool reduced)
    {
        Vector2 scale = Vector2.One * unit;
        Vector2 Mount(Vector2 local) => origin + (local * unit).Rotated(heading);
        var dock = DroneCycle.Pad;
        var pose = DroneCycle.Sample(cycle.Index, targetX, cycle.Docked ? cycle.Transfer : 0);
        var center = Mount(new Vector2(pose.Position.X, pose.Position.Y));
        float yaw = heading + pose.Yaw;
        layer.DrawSetTransform(Mount(new Vector2(dock.X, dock.Y)), heading, scale);
        layer.DrawTextureRect(GridArt.Get("pr_bot_rest"), new Rect2(-22,-17,44,34), false,
            Colors.White.Lerp(accent, .25f));

        // The heat stays on the motor after the torch moves. Beam and beads
        // share one mount function for all three ship profiles and port ranks.
        if (cycle.Clamp == 1)
        {
            layer.DrawSetTransform(origin,heading,scale);
            for (int i=0; i<DroneCycle.BeadCount; i++)
            {
                float heat = DroneCycle.BeadHeat(i,cycle.Transfer);
                if (heat<=0) continue;
                var bead = DroneCycle.WeldPoint(cycle.Index,targetX,DroneCycle.BeadPhase(i));
                float width = (targetX-32)/PortCycle.Bow(cycle.Index)*12;
                var rect = new Rect2(bead.X-width*.5f,bead.Y-width*.5f,width,width);
                layer.DrawTextureRect(GridArt.Get("pr_quay_seam"),rect,false,
                    new Color(Colors.White, (reduced ? .42f : .94f)*heat));
            }
        }

        // The two jets meet their socket centres, even while turning back to the station.
        var sprite = GridArt.Get("pr_bot_body");
        if (pose.Thrust > 0)
        {
            layer.DrawSetTransform(center, yaw, scale);
            var jet = GridArt.Get("traffic_jet");
            float length = 6 + pose.Thrust * (10 + (reduced ? 0 : Mathf.Sin(cycle.Time * 13)));
            var size = jet.GetSize() * (length / jet.GetWidth());
            var tint = new Color(Colors.White, pose.Thrust);
            var box = new Rect2(new Vector2(-15-length, -11 - size.Y*.5f), size);
            layer.DrawTextureRect(jet, box, false, tint);
            box.Position += new Vector2(0,22);
            layer.DrawTextureRect(jet, box, false, tint);
        }
        var body = new Rect2(-18,-16,36,32);
        layer.DrawSetTransform(center + new Vector2(2,3)*unit, yaw, scale);
        layer.DrawTextureRect(sprite, body, false, new Color(0,0,0,.53f));
        layer.DrawSetTransform(center, yaw, scale);
        layer.DrawTextureRect(sprite, body, false);

        var eye = center+Vector2.FromAngle(yaw)*(unit*2.5f);
        layer.DrawSetTransform(eye,yaw-pose.Bend*.58f,scale);
        layer.DrawTextureRect(GridArt.Get("pr_quay_lens"),new Rect2(-8,-8,16,16),false);
        // The torch and the elbow pivot at (4,4) in their own plans. Both arms
        // rotate symmetrically, so their tip remains on the forward axis.
        var joint = new Rect2(-4,-4,18,8);
        var pivot = center + Vector2.FromAngle(yaw)*(unit*DroneCycle.Shoulder);
        var elbow = pivot + Vector2.FromAngle(yaw-pose.Bend)*(unit*DroneCycle.Link);
        layer.DrawSetTransform(pivot, yaw-pose.Bend, scale);
        layer.DrawTextureRect(GridArt.Get("pr_bot_link"), joint, false);
        layer.DrawSetTransform(elbow, yaw+pose.Bend, scale);
        layer.DrawTextureRect(GridArt.Get("pr_bot_torch"), joint, false);

        if (pose.Weld > 0)
        {
            var tip = center + Vector2.FromAngle(yaw)*(unit*pose.Reach);
            float age = cycle.Time * 3.2f;
            float flash = reduced ? .34f : .86f + .12f*Mathf.Sin(age*5);
            layer.DrawSetTransform(tip, heading, scale);
            layer.DrawTextureRect(GridArt.Get("pr_bot_arc"), new Rect2(-20,-20,40,40), false,
                new Color(Colors.White, flash * pose.Weld));
            if (!reduced)
            {
                var spark = GridArt.Get("pr_bot_chip");
                for (int i=0; i<7; i++)
                {
                    float life = Mathf.PosMod(age + i*.382f,1);
                    float direction = heading + (i%2 == 0 ? 0 : Mathf.Pi) + .36f*(i-3);
                    var pos = tip + Vector2.FromAngle(direction) * (unit * (6 + life*(18+i)));
                    layer.DrawSetTransform(pos, direction, scale * (1 - life*.62f));
                    layer.DrawTextureRect(spark, new Rect2(-6,-2,8,4), false,
                        new Color(Colors.White, pose.Weld * (1-life)));
                }
            }
        }
        layer.DrawSetTransform(Vector2.Zero,0,Vector2.One);
    }
}
