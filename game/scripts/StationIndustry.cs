using Godot;

namespace Uzay.Game;

/// <summary>Bolts moving assemblies to sockets on the eight 256-unit station plans.</summary>
internal static class StationIndustry
{
    private readonly struct Mounts(CanvasItem layer, Vector2 center, float unit, Color metal)
    {
        // All plans are square. Rotate about the spindle, not the texture corner.
        internal void Part(string id, float x, float y, float span, float angle = 0, Color? ink = null)
        {
            var origin = center + new Vector2(x - 128, y - 128) * unit;
            layer.DrawSetTransform(origin, angle, Vector2.One * (unit * span));
            layer.DrawTextureRect(GridArt.Get(id), new Rect2(-.5f, -.5f, 1, 1), false, ink ?? metal);
        }

        internal void Rotor(string id, float x, float y, float span, float angle)
        {
            Part("pr_orbit_bearing", x, y, span);
            Part(id, x, y, span * .88f, angle);
        }

        internal void Race(float x, float y, float span, float angle)
        {
            Part("pr_orbit_bearing", x, y, span);
            Part("pr_orbit_race", x, y, span, angle);
        }
    }

    // Slow, positive-displacement travel. The winch spends the final fraction
    // of each stroke resting against a limit stop before reversing.
    private static float Stroke(float phase) =>
        Mathf.SmoothStep(.1f, .9f, .5f - .5f * Mathf.Cos(phase));

    private static float IndexTable(float turns)
    {
        float step = Mathf.Floor(turns);
        return (step + Mathf.SmoothStep(.22f, .92f, turns - step)) * Mathf.Pi * .5f;
    }

    internal static void Draw(CanvasItem layer, Vector2 center, float pitch, string kind,
                              float time, Color accent, int level, bool reduced)
    {
        float pixels = pitch * layer.GetGlobalTransformWithCanvas().X.Length();
        if (pixels < 4f) return;
        bool detail = pixels >= 10f;
        var m = new Mounts(layer, center, pitch / 16f, Colors.White.Lerp(accent, .25f));
        float shaft = time * (.42f + .03f * Mathf.Clamp(level, 1, 4));

        switch (kind)
        {
            case "frontier":
                // Red patrol station. Keep the bridge upright; each of the
                // four directional receivers scans its own approach sector.
                m.Race(128, 128, 69, shaft);
                m.Part("pr_orbit_glass", 128, 128, 34);
                if (detail)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        float angle = i * Mathf.Pi * .5f;
                        var p = new Vector2(-63, -63).Rotated(angle);
                        m.Rotor("pr_orbit_scanner", 128 + p.X, 128 + p.Y, 31,
                            angle - Mathf.Pi * .75f + .98f * Mathf.Sin(.89f * time + i));
                    }
                }
                break;

            case "trade":
                // The four pallet racks turn one bay, stop, and turn again.
                m.Race(128, 128, 75, -shaft * .4f);
                m.Part("pr_orbit_carousel", 128, 128, 43, IndexTable(time * .39f));
                if (detail)
                {
                    m.Part("pr_orbit_vent", 108, 41, 15);
                    m.Part("pr_orbit_vent", 148, 215, 15, Mathf.Pi);
                }
                break;

            case "mining":
                m.Rotor("pr_orbit_cutter", 128, 81, 55, shaft * 2.1f);
                if (detail)
                {
                    // Paired carbide cutters counter-rotate on the two drill columns.
                    for (int i = 0; i < 2; i++)
                    {
                        float x = i == 0 ? 32 : 224;
                        float spin = (i == 0 ? 1 : -1) * (1.97f * time + .32f * Mathf.Sin(2f * time));
                        m.Rotor("pr_orbit_cutter", x, 100, 26, spin);
                        m.Part("pr_orbit_press", x, 135 + 32 * Stroke(1.78f * time + i * Mathf.Pi), 41);
                        m.Rotor("pr_orbit_cutter", x, 187, 29, -spin);
                    }
                    m.Part("pr_orbit_press", 128, 140 + 45 * Stroke(1.78f * time), 60);
                }
                break;

            case "forge":
                m.Race(128, 128, 45, shaft * .68f);
                m.Part("pr_orbit_kiln", 128, 128, 26, Mathf.Pi * .5f);
                for (int i = 0; i < 2; i++)
                {
                    float x = i == 0 ? 48 : 208;
                    float phase = 1.56f * time + i * Mathf.Pi;
                    float press = Stroke(phase);
                    m.Part("pr_orbit_kiln", x, 81, 63);
                    // Colour follows the press head. In reduced mode the
                    // diffuse heat stays steady while mechanical parts move.
                    float intensity = reduced ? .37f : .2f + .74f * Stroke(phase - .36f);
                    m.Part("pr_orbit_slag", x, 81, 63, 0, new Color(1, 1, 1, intensity));
                    m.Part("pr_orbit_press", x, 68 + 25 * press, 61);
                }
                break;

            case "refinery":
                m.Race(128, 128, 47, -shaft);
                m.Part("pr_orbit_turbine", 128, 128, 25, shaft * 2.6f);
                for (int i = 0; i < 2; i++)
                {
                    float x = i == 0 ? 48 : 208;
                    float spin = (i == 0 ? 1 : -1) * shaft;
                    m.Rotor("pr_orbit_turbine", x, 128, 38, spin * 3.4f);
                    if (!detail) continue;
                    m.Rotor("pr_orbit_turbine", x, 46, 20, -spin * 2);
                    m.Rotor("pr_orbit_turbine", x, 210, 20, spin * 2);
                    m.Part("pr_orbit_vent", x, 80, 17);
                    m.Part("pr_orbit_vent", x, 176, 17);
                }
                break;

            case "factory":
                // Both horizontal assembly lines are in the original plan.
                // Each carriage dwells successively above the four die centres.
                m.Race(48, 128, 48, shaft);
                m.Part("pr_orbit_carousel", 48, 128, 28, IndexTable(time * .62f));
                m.Part("pr_orbit_vent", 112, 128, 26);
                m.Part("pr_orbit_vent", 144, 128, 26);
                float turns = time*.71f;
                if (detail)
                {
                    // Each assembly line runs in the opposite direction. Heat
                    // trails stay on the workpiece instead of following the head.
                    for (int die=0; die<4; die++)
                    {
                        float heat = PortCycle.DieHeat(turns,die);
                        var incandescent = new Color(Colors.White,heat*(reduced ? .43f : 1f));
                        m.Part("pr_quay_jig",80+32*die,64,32);
                        m.Part("pr_quay_jig",176-32*die,192,32,Mathf.Pi);
                        if (heat<=0) continue;
                        m.Part("pr_quay_anneal",80+32*die,64,32,0,incandescent);
                        m.Part("pr_quay_anneal",176-32*die,192,32,Mathf.Pi,incandescent);
                    }
                }
                float step = Mathf.PosMod(IndexTable(turns) / (Mathf.Pi * .5f), 6f);
                float distance = 32f * (3f - Mathf.Abs(step - 3f));
                m.Part("pr_orbit_inspector", 80 + distance, 64, 42);
                m.Part("pr_orbit_inspector", 176 - distance, 192, 42, Mathf.Pi);
                break;

            case "farm":
                m.Rotor("pr_orbit_turbine", 128, 128, 37, shaft * 1.35f);
                for (int i = 0; i < 4; i++)
                {
                    float x = (i & 1) == 0 ? 64 : 192;
                    float y = i < 2 ? 64 : 192;
                    float travel = Stroke(.99f * time + i * Mathf.Pi * .5f);
                    m.Part("pr_orbit_irrigator", x, y - 16 + 28 * travel, 62);
                }
                break;

            case "alien":
                // The inset crystal refracts through two counter-turning layers.
                m.Part("pr_orbit_crystal", 128, 128, 66, shaft * .43f);
                m.Part("pr_orbit_crystal", 128, 128, 39, -shaft * .72f);
                if (detail)
                {
                    for (int i = 0; i < 4; i++)
                    {
                        float angle = i * Mathf.Pi * .5f;
                        var p = new Vector2(0, -75 + 7 * Mathf.Sin(time * 1.1f + angle)).Rotated(angle);
                        m.Part("pr_orbit_crystal", 128 + p.X, 128 + p.Y, 17, angle - shaft);
                    }
                }
                break;
        }
        layer.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }
}
