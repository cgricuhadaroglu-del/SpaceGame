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

    private static string? Load(CrewAgent courier, bool poyraz) => (courier.Task, courier.Carry) switch
    {
        (2, 1) => poyraz ? "pr_carry_ammo" : "carry_ammo",
        (2, 2) => poyraz ? "pr_carry_cell" : "carry_cell",
        (2, 3) => "carry_missile",
        (6, 4) => "carry_crate",
        _ => null
    };

    // Distance travelled drives the feet. A pickup wait cannot advance the stride.
    private static float Stride(CrewAgent a) => a.Path == null || a.Wait > 0f
        ? 0f : Mathf.Sin(a.Walk * (Mathf.Tau / 1.75f));

    // The pose and the last-pass item share the exact same mount, even at path turns.
    // Only reach out on the last metre of a delivery, not when passing a nearby wall.
    private static Vector2 Grip(CrewAgent a, float stride)
    {
        float lift = Mathf.SmoothStep(0, .15f, a.Wait);
        float offer = a.Path != null && a.PathAt + 1 >= a.Path.Count
            ? 1f - Mathf.SmoothStep(0, 1f, (a.Dest - a.Pos).Length()) : 0;
        float extend = Mathf.Max(lift, offer);
        return new Vector2(8.5f + 3.25f * extend, .65f * stride * (1f - extend));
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

    private static void Suit(CanvasItem layer, Mount mount, Color trim, CrewAgent? agent,
                             float stride, float left, float right, float time, float effects,
                             float offset = 0)
    {
        mount.Set(layer);
        var boot = GridArt.Get("pr_crew_boot");
        layer.DrawTextureRect(boot, new Rect2(-6f + stride * 6f, -5, 8, 4), false);
        layer.DrawTextureRect(boot, new Rect2(-6f - stride * 6f, 1, 8, 4), false);
        var arm = GridArt.Get("pr_crew_arm");
        layer.DrawTextureRect(arm, new Rect2(left - 9, offset - 8.5f, 10, 4), false);
        layer.DrawTextureRect(arm, new Rect2(right - 9, offset + 4.5f, 10, 4), false);
        layer.DrawTextureRect(GridArt.Get("pr_suit_harness"), Body, false);
        layer.DrawTextureRect(GridArt.Get("pr_suit_band"), Body, false, trim);
        string kit = agent?.Role switch
        {
            CrewRole.Engineer => "pr_suit_technician",
            CrewRole.Gunner => "pr_suit_sentry",
            _ => "pr_suit_carrier"
        };
        layer.DrawTextureRect(GridArt.Get(kit), new Rect2(-9.5f, -6, 6, 12), false);

        // A glance has a return stroke and a short hold. Walking, welding and
        // station duty each drive a different pivot without changing pathfinding.
        float phase = time * 1.1f + (agent?.Member ?? 0) * 2.4f;
        float turn = agent?.Task switch
        {
            0 => .43f * Mathf.SmoothStep(.25f, .88f, Mathf.Sin(phase))
               - .31f * Mathf.SmoothStep(.38f, .91f, -Mathf.Sin(phase)),
            3 when agent.Path == null && agent.Wait > 0 => .13f * Mathf.Sin(agent.Wait * 10f),
            4 when agent.Path == null => .18f * Mathf.Sin(phase * 1.8f),
            _ => -.08f * stride
        };
        mount.Set(layer, 1.6f + .35f * stride * stride, .45f * stride, turn);
        layer.DrawTextureRect(GridArt.Get("pr_suit_shell"), Helmet, false);
        if (agent != null && effects > 0)
        {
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

    internal static void DrawCrew(CanvasItem layer, CrewAgent agent, Vector2 center, float size,
                                  bool poyraz = false, float time = 0, float effects = 1, bool fightingFire = false,
                                  float fireHeading = 0, float? restHeading = null)
    {
        var trim = Trim(agent);
        float stride = Stride(agent);
        float heading = fightingFire ? fireHeading : restHeading ?? Axis(Mathf.Atan2(agent.Facing.Y, agent.Facing.X));
        var mount = new Mount(center, heading, size / 16f);
        if (Load(agent, poyraz) != null)
        {
            var grip = Grip(agent, stride);
            Suit(layer, mount, trim, agent, stride, grip.X, grip.X, time, effects, grip.Y);
        }
        else if (agent.Task == 3 && agent.Path == null && agent.Wait > 0)
        {
            // The work clock also freezes the nozzle and repair tools when paused.
            float aim = Mathf.Sin(agent.Wait * 10f) * 1.3f;
            float reach = 6.5f + .8f * Mathf.Sin(agent.Wait * 6f);
            Suit(layer, mount, trim, agent, 0, reach, reach + 2, time, effects, aim);
            if (fightingFire)
            {
                float tip = reach + 7;
                float spread = 10 + 3 * Mathf.Sin(agent.Wait * 13f);
                layer.DrawTextureRect(GridArt.Get("pr_fire_nozzle"), new Rect2(tip-9,aim-4.5f,9,9),false);
                layer.DrawTextureRect(GridArt.Get("pr_fire_spray"), new Rect2(tip,aim-spread*.5f,spread,spread),
                                      false, new Color(Colors.White,.6f + .35f*effects));
            }
            else
                layer.DrawTextureRect(GridArt.Get("pr_crew_driver"), new Rect2(reach, aim - 2.5f, 10, 5), false);
            Gloves(layer, trim, reach + 1, reach + 3, 3.6f, aim);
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
        else if (agent.Task == 4 && agent.Path == null && (agent.Pos - agent.Dest).LengthSquared() < .01f)
        {
            float press = Mathf.Sin(time * 4f + agent.Member * 1.7f) * 1.5f;
            Suit(layer, mount, trim, agent, 0, 8 + press, 8 - press, time, effects);
            layer.DrawTextureRect(GridArt.Get("pr_crew_console"), new Rect2(8, -5, 6, 10), false);
            Gloves(layer, trim, 8 + press, 8 - press, 4.6f);
        }
        else
        {
            float left = 4 - stride * 3.8f, right = 4 + stride * 3.8f;
            Suit(layer, mount, trim, agent, stride, left, right, time, effects);
            Gloves(layer, trim, left, right, 6);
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
                                  bool poyraz = false)
    {
        var sprite = Load(courier, poyraz);
        if (sprite == null) return;
        var heading = Mathf.Atan2(courier.Facing.Y, courier.Facing.X);
        layer.DrawSetTransform(center, Axis(heading), Vector2.One * (suitHeight / 16));
        var grip = Grip(courier, Stride(courier));
        var sling = new Rect2(grip.X - 2.5f, grip.Y - 8, 6, 16);
        layer.DrawTextureRect(GridArt.Get("pr_hand_sling"), sling, false);
        layer.DrawTextureRect(GridArt.Get(sprite), new Rect2(grip.X - 2, grip.Y - 8, 16, 16), false);
        Gloves(layer, Trim(courier), grip.X, grip.X, 5.5f, grip.Y);
        layer.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }
}
