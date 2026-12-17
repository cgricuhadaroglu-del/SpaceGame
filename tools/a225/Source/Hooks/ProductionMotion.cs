using Godot;
using Uzay.Game;
using Uzay.Sim;
using Uzay.Sim.Flight;
using Uzay.Sim.World;

namespace SpaceNext;

public static partial class Hooks
{
    // Only the room that received this order moves stock. Advance resets
    // WorkSeconds while any input is outstanding or the hold is unavailable.
    static float WorksProgress(Simulation? sim, Ship ship, int room)
    {
        if (sim == null || sim.PlayerShip != ship) return 0;
        var work = sim.Mech;
        if (work.WorkSeconds <= 0 || Manufacturing.Current(work) is not {} recipe ||
            recipe.Room != ship.Design.Parts[room].Def.Id) return 0;
        foreach (var load in work.WorkDelivered)
            if (load.Room == room && load.ShipId == ship.Id && load.Revision == work.WorkRevision)
                return Mathf.Clamp(work.WorkSeconds / Manufacturing.Duration(recipe), 0f, 1f);
        return 0;
    }

    static void WorksMotion(ShipView view, CanvasItem layer, int i, float time, float cover)
    {
        if (view.Ship is not {} ship) return;
        var part = ship.Design.Parts[i];
        var center = ModuleBox196(ship.Design, part).GetCenter();
        float phase = time + .73f * i + .41f * ship.Id;
        float t = WorksProgress(scene ?? Session.Sim, ship, i);
        float wear = 1 - Mathf.Clamp(ship.PartHp[i] / Math.Max(1f, part.Def.Hp), 0f, 1f);
        var finish = Colors.White.Lerp(new Color(.59f, .34f, .25f), wear);
        float deck = 1f - cover;
        float turn = Mathf.Sin(phase * 1.6f);
        float run = Ramp(0, .10f) - Ramp(.90f, 1f);
        float engaged = Ramp(.13f, .35f) - Ramp(.65f, .87f);
        float Ramp(float start, float end)
        {
            float k = Mathf.Clamp((t - start) / (end - start), 0f, 1f);
            return k * k * (3 - 2 * k);
        }

        // Both the roof and the room have 128 authoring units on a 2x2 mount.
        // Each overlay carries its own footprint at two texels per unit.
        layer.DrawSetTransform(center, Mathf.DegToRad(part.Rot), Vector2.One * (Units.PixelsPerUnit / 64f));
        void Part(string id, float x, float y, float alpha, bool flip = false)
        {
            if (alpha <= 0) return;
            var image = GridTexture(id);
            var size = image.GetSize() * .5f;
            var corner = new Vector2(x - 64, y - 64) - size * .5f;
            if (flip) size.X = -size.X;
            layer.DrawTextureRect(image, new Rect2(corner, size), false, new Color(finish, alpha));
        }

        if (part.Def.Id == "fabricator")
        {
            // Feed, stop under the dies for two strokes, then eject.
            float feed = Ramp(.01f, .32f) + Ramp(.68f, .99f) - 1;
            float stroke = Ramp(.34f, .42f) - Ramp(.43f, .51f)
                         + Ramp(.51f, .59f) - Ramp(.60f, .68f);
            float roller = turn * 4 + feed * run * 5;
            Part("pr_works_roller", 64, 20 + roller, deck);
            Part("pr_works_roller", 64, 108 + roller, deck);
            Part("pr_works_billet", 64, 64 + feed * 42, deck * run);
            float grip = Mathf.Lerp(42 + 2 * turn, 45 + 4 * stroke, engaged);
            Part("pr_works_grip", grip, 58, deck);
            Part("pr_works_grip", 128 - grip, 70, deck, true);
            Part("pr_works_heat", 64, 64, deck * Soften(stroke));

            float x = 64 + 24 * Mathf.Sin(phase * 1.18f) * (1 - engaged);
            float y = Mathf.Lerp(59 + 12 * turn, 42 + 13 * stroke, engaged);
            Part("pr_works_bridge", x, 64, cover);
            Part("pr_works_billet", 64, 64 + feed * 32, cover * run);
            Part("pr_works_die", x, y, cover);
            Part("pr_works_heat", x, y + 15, cover * Soften(stroke));
        }
        else
        {
            // Four staggered dampers vent residual heat in standby. Open all
            // four during the pour and lower the cooling gate with the stream.
            if (cover > 0)
                for (int n = 0; n < 4; n++)
                {
                    float slot = 40 + 15 * n;
                    float wave = Mathf.Sin(phase * 1.65f - n * .82f);
                    Part("pr_works_heat", 64 + wave * 13, slot + 1, cover * Soften(.44f + .56f * run));
                    Part("pr_works_louver", 64, slot - 8 + (5 + 3 * wave) * (1 - run), cover);
                }
            Part("pr_works_heat", 64 + turn * 5, 55, deck * Soften(.35f + .65f * run));
            Part("pr_works_heat", 64, 58 + t * 50, deck * Soften(run));
            Part("pr_works_gate", 64, 84 + 5 * turn * (1 - run) + 18 * engaged, deck);
        }
        layer.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }
}
