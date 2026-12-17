using Godot;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>Botlar, omuzlar ve tutamaklar ortak 16 birimlik yerel ölçekte hareket eder.</summary>
internal static class CourierArt
{
    private static readonly Rect2 Body = new(-8, -8, 16, 16);
    private static readonly Rect2 Helmet = new(-6, -6, 12, 12);

    private static float Axis(float heading) => Mathf.Round(heading / (Mathf.Pi * .5f)) * (Mathf.Pi * .5f);

    private static Color Trim(CrewAgent agent) => agent.Role switch
    {
        CrewRole.Hauler => new Color("ffbc52"),
        CrewRole.Engineer => new Color("49d6ff"),
        CrewRole.Gunner => new Color("ff6651"),
        _ => Colors.White
    };

    internal static string Package(int kind) => kind switch
    {
        1 => "pr_lift_rounds", 2 => "pr_lift_battery",
        3 => "pr_lift_rocket", 4 => "carry_crate",
        _ => throw new System.ArgumentOutOfRangeException(nameof(kind))
    };

    private static bool Loaded(CrewAgent a) =>
        a.Task == 2 && a.Carry is >= 1 and <= 3 || a.Task == 6 && a.Carry == 4;

    // Both passes turn with the current path segment, including diagonal exits.
    private static float TravelHeading(CrewAgent a) => Mathf.Atan2(a.Facing.Y, a.Facing.X);

    internal static Vector2 PickupMount(CrewAgent a, float size) =>
        Vector2.FromAngle(TravelHeading(a)) * (17.75f * size / 16f);

    // Distance travelled drives the feet. A pickup wait cannot advance the stride.
    private static float Stride(CrewAgent a) => a.Path == null || a.PathAt >= a.Path.Count || a.Wait > 0f
        ? 0f : Mathf.Sin(a.Walk * (Mathf.Tau / 1.75f));

    private static float Arrival(CrewAgent a) => a.Path != null && a.PathAt + 1 >= a.Path.Count
        ? 1f - Mathf.SmoothStep(0, 1f, (a.Dest - a.Pos).Length()) : 0;

    // The pose and the last-pass item share the exact same mount, even at path turns.
    // Only reach out on the last metre of a delivery, not when passing a nearby wall.
    private static Vector2 Grip(CrewAgent a, float stride)
    {
        float lift = Mathf.SmoothStep(0, .15f, a.Wait);
        float extend = Mathf.Max(lift, Arrival(a));
        float weight = a.Carry switch { 3 => 1f, 1 => .78f, 2 => .52f, _ => .67f };
        float bounce = stride * stride * (1f - extend) * (1.3f - .65f * weight);
        return new Vector2(8.5f + 3.25f * extend + .58f * bounce,
                           (.48f + weight * .44f) * stride * (1f - extend));
    }

    // Rigid local mounts rotate without stretching individual grid cells.
    private readonly record struct Mount(Vector2 Center, float Heading, float Scale)
    {
        internal void Set(CanvasItem layer, float x = 0, float y = 0, float turn = 0)
        {
            var origin = Center;
            if (x != 0 || y != 0)
                origin += new Vector2(x * Scale, y * Scale).Rotated(Heading);
            layer.DrawSetTransform(origin, Heading + turn, Vector2.One * Scale);
        }
    }

    // The hand is pinned to a grip or switch. Solve the bend back towards
    // the elbow. The upper sleeve slides under the shoulder, never scales.
    private static void Sleeve(CanvasItem layer, Mount mount, Texture2D upper, Texture2D lower,
                               Vector2 shoulder, Vector2 wrist, float side)
    {
        const float reach = 5f;
        float dy = Mathf.Clamp(wrist.Y - shoulder.Y - side * 1.17f, -4.3f, 4.3f);
        var hand = new Vector2(Mathf.Sqrt(reach * reach - dy * dy), dy);
        var elbow = wrist - hand;
        var segment = elbow - shoulder;
        // Folded and fully extended configurations share a stable heading.
        float angle = Mathf.Atan2(segment.Y, Mathf.Max(.7f, segment.X));
        var joint = shoulder.Lerp(elbow, .50f);
        mount.Set(layer, joint.X, joint.Y, angle);
        layer.DrawTextureRect(upper, new Rect2(-5,-2,10,4),false);
        mount.Set(layer, elbow.X, elbow.Y, hand.Angle());
        layer.DrawTextureRect(lower, new Rect2(-1.5f,-4,8,8),false);
    }

    private static Color TaskLamp(CrewAgent agent) => agent.Carry switch
    {
        1 => new Color(1f,.65f,.20f),
        2 => new Color(.65f,1f,.18f),
        3 => new Color(1f,.29f,.21f),
        4 => new Color(.95f,.72f,.51f),
        _ => agent.Task == 3 ? new Color(.54f,.92f,1f) : new Color(.37f,1f,.9f)
    };

    private static void Suit(CanvasItem layer, Mount mount, Color trim, CrewAgent agent,
                             float stride, float left, float right, float time, float effects,
                             float spread, float offset = 0, float wrist = 0, float braceWork = 0, float glance = 0)
    {
        // Both feet are driven by distance travelled. Weight shifts at the
        // planted foot. No foot cycling takes place during a pickup wait.
        float phase = time * 1.1f + agent.Member * 2.4f;
        bool moving = agent.Path != null && agent.PathAt < agent.Path.Count && agent.Wait <= 0;
        float breath = !moving && agent.Task == 0 ? Mathf.Sin(phase * 1.64f) : 0;
        float brace = agent.Carry != 0 ? Mathf.SmoothStep(0, .15f, agent.Wait) :
                      agent.Task is 1 or 5 ? Arrival(agent) : 0;
        brace = Mathf.Max(brace, braceWork);
        float lean = .32f * stride * stride + .48f * brace + .22f * breath;
        float swing = stride * (agent.Carry == 0 ? 1f : .73f) + glance * 1.25f;
        float plant = moving ? Mathf.Cos(agent.Walk * (Mathf.Tau / 1.75f)) : 0f;
        var boot = GridArt.Get("pr_suit_sole");
        bool hauling = Loaded(agent);
        float step = (hauling ? 6.35f : 7.75f) * stride + braceWork * 1.8f;
        mount.Set(layer, -2.5f + step, -3.38f - .7f * brace, -.12f + .21f * plant);
        layer.DrawTextureRect(boot, new Rect2(-4,-4,8,8),false);
        mount.Set(layer, -2.5f - step, 3.38f + .7f * brace, .12f + .21f * plant);
        layer.DrawTextureRect(boot, new Rect2(-4,-4,8,8),false);

        // Heavy crates and rockets use a lifting frame. Its signal is
        // tied to cargo kind and the simulation clock, not a UI timer.
        if (hauling && agent.Carry is 3 or 4)
        {
            mount.Set(layer, -8.4f - .64f * brace, -.58f * stride, -.12f * swing);
            var frame = new Rect2(-5, -7.5f, 10, 15);
            layer.DrawTextureRect(GridArt.Get("pr_lift_yoke"), frame, false);
            float signal = .62f + effects * (.23f + .15f * Mathf.Sin(phase * 6));
            layer.DrawTextureRect(GridArt.Get("pr_lift_beacon"), frame, false, new Color(TaskLamp(agent),signal));
        }

        var shoulderL = new Vector2(lean - swing - .67f, -6f - .23f * breath + .35f * stride);
        var shoulderR = new Vector2(lean + swing - .67f, 6f + .23f * breath + .35f * stride);
        var upper = GridArt.Get("pr_crew_arm");
        var lower = GridArt.Get("pr_suit_forearm");
        Sleeve(layer, mount, upper, lower, shoulderL, new(left,offset-spread), -1);
        Sleeve(layer, mount, upper, lower, shoulderR, new(right,offset+spread), 1);
        mount.Set(layer, lean, .35f * stride, -.07f * swing);
        layer.DrawTextureRect(GridArt.Get("pr_suit_harness"), Body, false);
        layer.DrawTextureRect(GridArt.Get("pr_suit_band"), Body, false, trim);
        string kit = agent.Role switch
        {
            CrewRole.Engineer => "pr_suit_technician",
            CrewRole.Gunner => "pr_suit_sentry",
            _ => "pr_suit_carrier"
        };
        layer.DrawTextureRect(GridArt.Get(kit), new Rect2(-9.5f, -6, 6, 12), false);

        mount.Set(layer);
        var cap = GridArt.Get("pr_suit_pivot");
        var capSize = Vector2.One * 5.1f;
        var enamel = trim.Lerp(Colors.White, .15f);
        layer.DrawTextureRect(cap, new Rect2(shoulderL - capSize * .5f,capSize),false,enamel);
        layer.DrawTextureRect(cap, new Rect2(shoulderR - capSize * .5f,capSize),false,enamel);
        // A glance has a return stroke and a short hold. The helmet follows
        // the wrist gradually while the display comes up and lowers again.
        float turn = agent.Task switch
        {
            0 => Mathf.Lerp(.43f * Mathf.SmoothStep(.25f, .88f, Mathf.Sin(phase))
                          - .31f * Mathf.SmoothStep(.38f, .91f, -Mathf.Sin(phase)), .58f, wrist),
            3 when agent.Path == null && agent.Wait > 0 => .13f * Mathf.Sin(agent.Wait * 10f),
            4 when agent.Path == null => .18f * Mathf.Sin(phase * 1.8f),
            _ => -.08f * stride
        };
        mount.Set(layer, 1.6f + lean, .45f * stride + .43f * wrist + .62f * glance, turn + .36f * glance);
        layer.DrawTextureRect(GridArt.Get("pr_suit_shell"), Helmet, false);
        layer.DrawTextureRect(GridArt.Get("pr_suit_visor"), Helmet, false);
        if (effects > 0)
        {
            if (agent.Carry != 0 || agent.Task == 3 && agent.Wait > 0f || wrist > 0)
            {
                float pulse = .80f + .18f * Mathf.Sin(phase * 5f);
                layer.DrawTextureRect(GridArt.Get("pr_suit_lamp"), Helmet, false,
                    new Color(TaskLamp(agent), effects * pulse));
            }
            float gleam = Mathf.SmoothStep(.45f, .97f, Mathf.Sin(phase + turn));
            if (gleam > 0)
                layer.DrawTextureRect(GridArt.Get("pr_suit_glint"), Helmet, false,
                                      new Color(Colors.White, effects * gleam));
        }
        mount.Set(layer);
    }

    private static void Gloves(CanvasItem layer, Color trim, float left, float right, float spread, float offset = 0)
    {
        var glove = GridArt.Get("pr_hand_cuffs");
        var tint = trim.Lerp(Colors.White, .42f);
        layer.DrawTextureRect(glove, new Rect2(left - 2.25f, offset - spread - 2.25f, 4.5f, 4.5f), false, tint);
        layer.DrawTextureRect(glove, new Rect2(right - 2.25f, offset + spread - 2.25f, 4.5f, 4.5f), false, tint);
    }

    // The wrist screen and the glove share this position throughout the lift.
    internal static Vector2 WristGrip(CrewAgent agent, float time, float wrist) =>
        new(Mathf.Lerp(4 + .48f * Mathf.Sin(time * 2 + agent.Member), 7, wrist),
            6 - .75f * wrist);

    internal static void DrawCrew(CanvasItem layer, CrewAgent agent, Vector2 center, float size,
                                  bool poyraz = false, float time = 0, float effects = 1, bool fightingFire = false,
                                  float fireHeading = 0, float? restHeading = null, float wrist = 0,
                                  bool working = true, float power = 0, float kick = 0, bool interlock = false)
    {
        var trim = Trim(agent);
        float stride = Stride(agent);
        float heading = fightingFire ? fireHeading :
            Loaded(agent) || agent.Task is 1 or 5 ? TravelHeading(agent) : restHeading ?? Axis(TravelHeading(agent));
        var mount = new Mount(center, heading, size / 16f);
        if (Loaded(agent))
        {
            var grip = Grip(agent, stride);
            Suit(layer, mount, trim, agent, stride, grip.X, grip.X, time, effects, 5.5f, grip.Y);
        }
        else if (working && agent.Task == 3 && agent.Path == null && agent.Wait > 0)
        {
            // The work clock also freezes the nozzle and repair tools when paused.
            float feed = .5f - .5f * Mathf.Cos(agent.Wait * (Mathf.Tau * 2 / Roster.WorkTime));
            float squeeze = Mathf.SmoothStep(.18f, .72f, feed);
            float aim = Mathf.Sin(agent.Wait * 10f) * (fightingFire ? 2.25f : 1.08f);
            float reach = 5.25f + 2.5f * feed;
            float spread = 4.32f - .87f * squeeze;
            Suit(layer, mount, trim, agent, 0, reach + 1, reach + 3, time, effects,
                 spread, aim, braceWork:feed, glance:aim * .23f);
            // The entire crosshead travels on the stroke. Gloves and spindle
            // share the same mount, including the sweep of a fire hose.
            layer.DrawTextureRect(GridArt.Get("pr_hand_press"),new Rect2(reach-3,aim-6,12,12),false);
            if (fightingFire)
            {
                float tip = reach + 7;
                float jet = 10 + 3 * Mathf.Sin(agent.Wait * 13f);
                layer.DrawTextureRect(GridArt.Get("pr_fire_nozzle"), new Rect2(tip-9,aim-4.5f,9,9),false);
                layer.DrawTextureRect(GridArt.Get("pr_fire_spray"), new Rect2(tip,aim-jet*.5f,jet,jet),
                                      false, new Color(Colors.White,.6f + .35f*effects));
            }
            else
                layer.DrawTextureRect(GridArt.Get("pr_crew_driver"), new Rect2(reach, aim - 2.5f, 10, 5), false);
            mount.Set(layer,reach+4.75f,aim,-agent.Wait*(fightingFire ? 3.7f : 11.7f));
            layer.DrawTextureRect(GridArt.Get("pr_hand_rotor"),new Rect2(-2.75f,-2.75f,5.5f,5.5f),false,
                fightingFire ? new Color(.42f,.96f,1) : new Color(1,.77f,.34f));
            mount.Set(layer);
            Gloves(layer, trim, reach + 1, reach + 3, spread, aim);
            if (!fightingFire && effects > 0)
            {
                float progress = (agent.Wait * 4f) % 1;
                float scatter = 4 + 9 * progress;
                layer.DrawTextureRect(GridArt.Get("pr_fire_motes"),
                    new Rect2(reach+10-scatter*.42f,aim-scatter*.5f,scatter,scatter),
                    false,new Color(Colors.White,effects*Mathf.Sin(progress*Mathf.Pi)));
                float arc = effects * (.57f + .38f * Mathf.Sin(agent.Wait * 23f));
                layer.DrawTextureRect(GridArt.Get("pr_crew_arc"), new Rect2(reach + 6, aim - 4, 8, 8),
                                      false, new Color(Colors.White, arc));
            }
        }
        else if (working && agent.Task == 4 && agent.Path == null && (agent.Pos - agent.Dest).LengthSquared() < .01f)
        {
            // A held lever reads the actual breech return. The other hand
            // trims an independent slider and parks on loss of station power.
            float phase = time * 2.4f + agent.Part * .73f;
            float trimPass = Mathf.Sin(phase) * power;
            float left = 8.5f + 2.25f * trimPass;
            float right = 7.5f + power * (interlock ? -.9f : 2.75f - 4.25f * kick);
            Suit(layer, mount, trim, agent, 0, left, right, time, effects, 6,
                 braceWork:.34f + kick * .66f, glance:-.46f * trimPass + .36f * kick);
            layer.DrawTextureRect(GridArt.Get("pr_hand_yoke"),new Rect2(2,-9,18,18),false);
            var screen = interlock ? new Color(1,.36f,.18f) : Colors.White;
            layer.DrawTextureRect(GridArt.Get("pr_crew_console"),new Rect2(8,-5,6,10),false,
                screen * new Color(.23f+.77f*power,.23f+.77f*power,.23f+.77f*power));
            var lever = GridArt.Get("pr_hand_lever");
            layer.DrawTextureRect(lever,new Rect2(left-3.5f,-9.5f,7,7),false);
            layer.DrawTextureRect(lever,new Rect2(right-3.5f,2.5f,7,7),false,screen);
            Gloves(layer, trim, left, right, 6);
        }
        else
        {
            // Reach for the storage rail only at the end of a pickup route.
            // The item itself appears only once the simulation transfers it.
            float grab = agent.Task is 1 or 5 ? Arrival(agent) : 0;
            float relaxed = 1f - grab;
            float swing = stride * 3.8f;
            float left = (4 - swing) * relaxed + 11.75f * grab;
            float right = (4 + swing) * relaxed + 11.75f * grab;
            float spread = 6 - .5f * grab;
            if (agent.Task == 0 && agent.Path == null)
            {
                var palm = WristGrip(agent,time,wrist);
                right = palm.X;
                spread = palm.Y;
                left -= .48f * Mathf.Sin(time * 2 + agent.Member);
            }
            Suit(layer, mount, trim, agent, stride, left, right, time, effects, spread, wrist:wrist);
            Gloves(layer, trim, left, right, spread);
        }
        layer.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    // Static seating and editor silhouettes carry no assigned role.
    internal static void DrawSuit(CanvasItem layer, Vector2 center, float size, float angle, Color trim,
                                  int step = 0, bool poyraz = false)
    {
        layer.DrawSetTransform(center, Axis(angle), Vector2.One * (size / 16));
        float stride = step == 1 ? 1 : step == 3 ? -1 : 0;
        var boot = GridArt.Get("pr_crew_boot");
        layer.DrawTextureRect(boot, new Rect2(-6f + stride * 5f, -5, 8, 4), false);
        layer.DrawTextureRect(boot, new Rect2(-6f - stride * 5f, 1, 8, 4), false);
        layer.DrawTextureRect(GridArt.Get(poyraz ? "pr_suit" : "suit"), Body, false);
        layer.DrawTextureRect(GridArt.Get(poyraz ? "pr_suit_trim" : "suit_trim"), Body, false, trim);
        var glove = GridArt.Get("pr_crew_grip");
        layer.DrawTextureRect(glove, new Rect2(2 - stride * 3.8f, -8, 4, 4), false, trim);
        layer.DrawTextureRect(glove, new Rect2(2 + stride * 3.8f, 4, 4, 4), false, trim);
        layer.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    internal static void DrawLoad(CanvasItem layer, CrewAgent courier, Vector2 center, float suitHeight,
                                  bool poyraz = false, float time = 0, float effects = 1)
    {
        if (!Loaded(courier)) return;
        var mount = new Mount(center, TravelHeading(courier), suitHeight / 16);
        mount.Set(layer);
        var grip = Grip(courier, Stride(courier));
        // A pair of load-bearing hinges close around the rail as the worker
        // lifts it. Keep them behind the payload and anchored to both gloves.
        float release = Mathf.Max(Mathf.SmoothStep(0,.15f,courier.Wait),Arrival(courier));
        var brace = GridArt.Get("pr_hand_brace");
        for (int side = -1; side <= 1; side += 2)
        {
            mount.Set(layer,grip.X,grip.Y + side * 5.5f,side * (.21f - .45f * release));
            layer.DrawTextureRect(brace,new Rect2(-8,-5,10,10),false,TaskLamp(courier).Lerp(Colors.White,.32f));
        }
        mount.Set(layer);
        var sling = new Rect2(grip.X - 2.5f, grip.Y - 8, 6, 16);
        layer.DrawTextureRect(GridArt.Get("pr_hand_sling"), sling, false);
        var package = new Rect2(grip.X - 2, grip.Y - 8, 16, 16);
        layer.DrawTextureRect(GridArt.Get(Package(courier.Carry)), package, false);
        if (courier.Carry == 2 && effects > 0)
        {
            float pulse = .46f + .28f * Mathf.Sin(time * 7 + courier.Member);
            layer.DrawTextureRect(GridArt.Get("pr_lift_charge"), package, false, new Color(Colors.White, effects * pulse));
        }
        // Each metal claw pivots at its own glove as the package is set down.
        // During transit the two jaws clamp the package edge, never the payload.
        var claw = GridArt.Get("pr_lift_talon");
        for (int side = -1; side <= 1; side += 2)
        {
            mount.Set(layer, grip.X, grip.Y + side * 5.5f, side * (.06f + .36f * release));
            layer.DrawTextureRect(claw, new Rect2(-2, side < 0 ? -3.5f : -1.5f, 10, side < 0 ? 5 : -5), false);
        }
        mount.Set(layer);
        Gloves(layer, Trim(courier), grip.X, grip.X, 5.5f, grip.Y);
        layer.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }
}
