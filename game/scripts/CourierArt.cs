using Godot;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>Tayfa, hareketli botlar ve gerçekten elde taşınan yükler aynı 16×16 ölçeği kullanır.</summary>
internal static class CourierArt
{
    private static readonly Rect2 Body = new(-8, -8, 16, 16);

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

    // During pickup the path is already assigned. Feet only move once the wait is over.
    private static float Stride(CrewAgent a) => a.Path == null || a.Wait > 0f
        ? 0f : Mathf.Sin(a.Walk * (Mathf.Tau / 1.75f));

    // The same attachment point drives the sleeves, hand grips and item in both draw passes.
    private static float LoadX(CrewAgent a)
    {
        float lift = Mathf.Clamp(a.Wait / .15f, 0f, 1f);
        float offer = Mathf.Max(0f, 1f - (a.Dest - a.Pos).Length());
        return 5.5f + 2.5f * Mathf.Max(lift, offer);
    }

    private static void Suit(CanvasItem layer, Color trim, bool poyraz, float stride,
                             float left, float right)
    {
        var boot = GridArt.Get("pr_crew_boot");
        layer.DrawTextureRect(boot, new Rect2(-6f + stride * 5f, -5, 8, 4), false);
        layer.DrawTextureRect(boot, new Rect2(-6f - stride * 5f, 1, 8, 4), false);
        var arm = GridArt.Get("pr_crew_arm");
        layer.DrawTextureRect(arm, new Rect2(left - 9, -8.5f, 10, 4), false);
        layer.DrawTextureRect(arm, new Rect2(right - 9, 4.5f, 10, 4), false);
        layer.DrawTextureRect(GridArt.Get(poyraz ? "pr_suit" : "suit"), Body, false);
        layer.DrawTextureRect(GridArt.Get(poyraz ? "pr_suit_trim" : "suit_trim"), Body, false, trim);
    }

    private static void Gloves(CanvasItem layer, Color trim, float left, float right, float spread, float offset = 0)
    {
        var glove = GridArt.Get("pr_crew_grip");
        var tint = trim.Lerp(Colors.White, .35f);
        layer.DrawTextureRect(glove, new Rect2(left - 2, offset - spread - 2, 4, 4), false, tint);
        layer.DrawTextureRect(glove, new Rect2(right - 2, offset + spread - 2, 4, 4), false, tint);
    }

    internal static void DrawCrew(CanvasItem layer, CrewAgent agent, Vector2 center, float size,
                                  bool poyraz = false, float time = 0, float effects = 1, bool fightingFire = false,
                                  float fireHeading = 0)
    {
        var trim = Trim(agent);
        float stride = Stride(agent);
        float heading = fightingFire ? fireHeading : Axis(Mathf.Atan2(agent.Facing.Y, agent.Facing.X));
        layer.DrawSetTransform(center, heading, Vector2.One * (size / 16));
        if (Load(agent, poyraz) != null)
        {
            float wrist = LoadX(agent) + 2;
            Suit(layer, trim, poyraz, stride, wrist, wrist);
        }
        else if (agent.Task == 3 && agent.Path == null && agent.Wait > 0)
        {
            // Follow the actual remaining work interval so that pausing freezes the tool.
            float aim = Mathf.Sin(agent.Wait * 10f) * 1.3f;
            float reach = 6.5f + .8f * Mathf.Sin(agent.Wait * 6f);
            Suit(layer, trim, poyraz, 0, reach, reach + 2);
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
            Suit(layer, trim, poyraz, 0, 8 + press, 8 - press);
            layer.DrawTextureRect(GridArt.Get("pr_crew_console"), new Rect2(8, -5, 6, 10), false);
            Gloves(layer, trim, 8 + press, 8 - press, 4.6f);
        }
        else
            WalkingSuit(layer, trim, stride, poyraz);
        layer.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    private static void WalkingSuit(CanvasItem layer, Color trim, float stride, bool poyraz)
    {
        float left = 4 - stride * 3.8f, right = 4 + stride * 3.8f;
        Suit(layer, trim, poyraz, stride, left, right);
        Gloves(layer, trim, left, right, 6);
    }

    internal static void DrawSuit(CanvasItem layer, Vector2 center, float size, float angle, Color trim,
                                  int step = 0, bool poyraz = false)
    {
        layer.DrawSetTransform(center, Axis(angle), Vector2.One * (size / 16));
        WalkingSuit(layer, trim, step == 1 ? 1 : step == 3 ? -1 : 0, poyraz);
        layer.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    internal static void DrawLoad(CanvasItem layer, CrewAgent courier, Vector2 center, float suitHeight,
                                  bool poyraz = false)
    {
        var sprite = Load(courier, poyraz);
        if (sprite == null) return;
        var heading = Mathf.Atan2(courier.Facing.Y, courier.Facing.X);
        layer.DrawSetTransform(center, Axis(heading), Vector2.One * (suitHeight / 16));
        float x = LoadX(courier), sway = .65f * Stride(courier);
        layer.DrawTextureRect(GridArt.Get(sprite), new Rect2(x, sway - 8, 16, 16), false);
        Gloves(layer, Trim(courier), x + 2, x + 2, 5.5f, sway);
        layer.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }
}
