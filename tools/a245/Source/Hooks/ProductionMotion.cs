using Godot;
using Uzay.Game;
using Uzay.Sim;
using Uzay.Sim.Flight;
using Uzay.Sim.World;

namespace SpaceNext;

public static partial class Hooks
{
    static void WorksMotion(Ship ship, CanvasItem layer, int i, float time, float cover, bool powered)
    {
        var part = ship.Design.Parts[i];
        var center = ModuleBox196(ship.Design, part).GetCenter();
        float phase = time + .73f * i + .41f * ship.Id;
        var cycle = powered ? ProductionCycle.Sample(scene ?? Session.Sim,ship,i) : default;
        float t = cycle.Progress;
        float wear = 1 - Mathf.Clamp(ship.PartHp[i] / Math.Max(1f, part.Def.Hp), 0f, 1f);
        var finish = Colors.White.Lerp(new Color(.59f, .34f, .25f), wear);
        float deck = 1f - cover;
        float turn = powered ? Mathf.Sin(phase * 1.6f) : 0;
        float run = cycle.Visible;
        float engaged = cycle.Ramp(.13f,.35f) - cycle.Ramp(.65f,.87f);
        float shaft = cycle.Ramp(.04f,.95f) * Mathf.Tau * 1.5f;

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

        // Local machine axes rotate with the placed part. Each impeller is
        // an authored assembly with its bearing exactly on the local pivot.
        void Spindle(float x, float y, float rotation)
        {
            if (deck <= 0) return;
            var scale = Vector2.One * (Units.PixelsPerUnit / 64f);
            var position = center + (new Vector2(x-64,y-64)*scale).Rotated(Mathf.DegToRad(part.Rot));
            layer.DrawSetTransform(position,Mathf.DegToRad(part.Rot)+rotation,scale);
            Part("pr_line_spindle",64,64,deck);
            layer.DrawSetTransform(center,Mathf.DegToRad(part.Rot),scale);
        }
        if (part.Def.Id == "fabricator")
        {
            // Feed, stop under the dies for two strokes, then eject.
            float feed = (cycle.PalletY - 64)/42;
            float stroke = cycle.Stroke;
            // A slat has a six-unit pitch. The first and last fade under
            // the end rollers, keeping the entire stroke inside the room.
            void Feed(float y, float offset)
            {
                if (deck <= 0) return;
                for (int index=0;index<5;index++)
                {
                    float d = index*6 + offset%6;
                    float mask = Mathf.Min(1,Mathf.Min(d,30-d)/6);
                    Part("pr_line_tread",64,y+d-15,mask*deck);
                }
            }
            Feed(22,cycle.Infeed);
            Feed(106,cycle.Outfeed);
            Spindle(20,96,cycle.Infeed*.12f);
            Spindle(108,32,-cycle.Outfeed*.12f);
            var product = cycle.Product switch
            {
                "electronics" => "pr_line_board",
                "machinery" => "pr_line_spindle",
                _ => "pr_line_kit"
            };
            Part("pr_works_billet",64,cycle.PalletY,deck*run*(1-cycle.Pressed));
            Part(product,64,cycle.PalletY,deck*run*cycle.Pressed);
            float grip = Mathf.Lerp(42 + 2 * turn, 45 + 4 * stroke, engaged);
            Part("pr_works_grip", grip, 58, deck);
            Part("pr_works_grip", 128 - grip, 70, deck, true);
            Part("pr_works_heat", 64, 64, deck * Soften(stroke));

            float x = 64 + (powered ? 24 * Mathf.Sin(phase * 1.18f) * (1 - engaged) : 0);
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
                    float wave = powered ? Mathf.Sin(phase * 1.65f - n * .82f) : 0;
                    Part("pr_works_heat", 64 + wave * 13, slot + 1, powered ? cover * Soften(.44f + .56f * run) : 0);
                    Part("pr_works_louver", 64, slot - 8 + (5 + 3 * wave) * (1 - run), cover);
                }
            Spindle(32,99,shaft);
            Spindle(96,99,-shaft);
            Part("pr_works_heat", 64 + turn * 5, 55, powered ? deck * Soften(.35f + .65f * run) : 0);
            Part("pr_works_heat", 64, 58 + t * 50, deck * Soften(run));
            Part("pr_works_gate", 64, 84 + 5 * turn * (1 - run) + 18 * engaged, deck);
        }
        layer.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }
}
