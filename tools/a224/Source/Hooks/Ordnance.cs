using Godot;
using Uzay.Game;
using Uzay.Sim.Data;

namespace SpaceNext;

public static partial class Hooks
{
    // Use the unrotated catalogue footprint, then apply the live barrel angle.
    // All travel is measured in widths of the narrow edge of the mounting.
    static void Ordnance(CanvasItem layer, PartDef part, RoundKind kind, Vector2 mount,
                         Vector2 axis, Vector2 normal, float angle, float power, float ready,
                         float age, float kick, float flash, float pulse, float hp)
    {
        const float u = Units.PixelsPerUnit;
        float lane = u * Math.Min(part.Width, part.Height);
        float half = part.Width * u * .5f;
        bool tracking = part.Category == PartCategory.Turret;
        bool shortBody = part.Width == part.Height;
        var metal = new Color(.58f, .38f, .27f).Lerp(Colors.White, Mathf.Clamp(hp, 0, 1));
        var powered = metal * (.62f + .38f * power);
        powered.A = 1;

        // Neither the exchange of a round nor the muzzle kick is inferred
        // from cooldown alone. New weapons can start with a staggered timer.
        void Leaves(string art, Vector2 pivot, float spread, float width, Color tint)
        {
            var offset = normal * (spread * lane);
            Mount197(layer, art, Square196(pivot - offset, width * lane), angle, tint);
            Mount197(layer, art, Square196(pivot + offset, width * lane), angle + Mathf.Pi,
                     new Color(tint.R * .8f, tint.G * .84f, tint.B * .9f, tint.A));
        }

        if (kind is RoundKind.Rocket or RoundKind.Torpedo)
        {
            // The hatch stays clear for the launch, seals during the feed
            // stroke, then reopens once a live round is ready.
            var bay = mount + axis * (half - .5f * lane);
            float vent = 1 - Mathf.SmoothStep(.08f, .28f, age);
            float open = Math.Max(vent, power * Mathf.SmoothStep(.66f, .97f, ready));
            float load = Mathf.SmoothStep(.28f, .8f, ready);
            if (power > 0 && load > 0)
            {
                var cradle = bay - axis * (.29f * (1 - load) * lane);
                float size = kind == RoundKind.Torpedo ? .98f : .86f;
                Mount197(layer, "pr_ord_sled", Square196(cradle, size * lane), angle,
                         new Color(metal, load));
            }
            Leaves("pr_ord_hatch", bay, .168f + .147f * open, .82f, metal);
            return;
        }

        if (kind == RoundKind.Tracer)
        {
            // A feeding drum indexes one half-turn per shot. Opposing pairs
            // of cups meet at the same point on consecutive cycles.
            float index = power > 0 && age < 2f ? Mathf.SmoothStep(.04f, .97f, ready) : 1;
            var drive = mount - axis * (shortBody ? .115f * lane : half - .51f * lane);
            Mount197(layer, "pr_ord_drum", Square196(drive, (tracking ? .47f : .68f) * lane),
                     angle + Mathf.Pi * index, metal);
            return;
        }

        if (kind is RoundKind.Shell or RoundKind.Scatter)
        {
            // The ram slides back with the barrel; unlock and return are
            // deliberately delayed until after the piston bottoms out.
            float release = Mathf.SmoothStep(.045f, .12f, age) * (1 - Mathf.SmoothStep(.15f, .30f, age));
            float seat = shortBody ? .02f : half / lane - .904f;
            float travel = shortBody ? .06f : .206f;
            var carriage = mount + axis * ((seat - travel * kick) * lane);
            Leaves("pr_ord_ram", carriage, (tracking ? .204f : .3f) + .047f * release,
                   tracking ? .49f : .68f, metal);
            return;
        }

        if (kind == RoundKind.Rail)
        {
            // Opposed induction banks draw together as the shot charges.
            float gap = .303f - .096f * ready * power + .044f * kick;
            var terminal = mount + axis * (half - .54f * lane);
            Leaves("pr_ord_rail", terminal, gap, .79f, powered);
            if (!shortBody)
                Leaves("pr_ord_rail", terminal - axis * (.84f * lane),
                       gap + .045f * power * (1 - ready), .74f, powered);
            return;
        }

        // Plasma and ion guns align their rotor with the barrel before release.
        // The separate collimator on long lenses leaves the core visible.
        if (shortBody || kind is RoundKind.Ion or RoundKind.Plasma or RoundKind.Nova or RoundKind.Flame)
        {
            var pivot = mount - axis * (shortBody ? .12f * lane : half - .58f * lane);
            float turn = power * (Mathf.Pi * .5f * ready + .085f * pulse);
            var tint = kind switch {
                RoundKind.Ion => new Color(1, .63f, 1),
                RoundKind.Plasma => new Color(.37f, 1, .6f),
                RoundKind.Flame or RoundKind.Nova => new Color(1, .68f, .33f),
                _ => new Color(.55f, .93f, 1)
            };
            Mount197(layer, "pr_ord_rotor", Square196(pivot, (shortBody ? .43f : .72f) * lane),
                     angle + turn, powered * tint);
            if (shortBody) return;
        }

        float focus = power * (.63f * ready + .17f * pulse);
        float aperture = .098f + .166f * focus + .111f * flash;
        var collar = mount + axis * (half - (.51f + .145f * (1 - focus)) * lane);
        Leaves("pr_ord_lens", collar, aperture, .74f, powered);
    }
}
