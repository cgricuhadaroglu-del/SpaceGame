using Godot;
using Uzay.Sim;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>Mining optics follow the live module and the last removable cell of its target.</summary>
internal static class BoreEmitter
{
    internal static void Draw(CanvasItem layer, Simulation? sim, float alpha, bool reduced)
    {
        if (sim is null) return;
        var camera = layer.GetCanvasTransform();
        float zoom = Mathf.Max(camera.X.Length(), .1f);
        var view = layer.GetViewportRect().Grow(38 * zoom);
        double time = sim.Clock.SimSeconds + sim.Clock.Alpha * SimClock.StepSeconds;
        foreach (var ship in sim.Ships)
        {
            if (ship.MiningTargetId is not int id || ship.Destroyed || ship.Disabled ||
                !ship.PowerOk || ship.CargoFree <= 0 || ship.CrewFactor <= 0) continue;
            Asteroid? rock = null;
            foreach (var candidate in sim.Asteroids)
                if (candidate.Id == id) { rock = candidate; break; }
            if (rock is null || rock.Amount <= 0) continue;

            var to = MiningArt.Contact(rock);
            var position = Units.ToPixels(ship.InterpolatedPosition(alpha));
            float bearing = ship.InterpolatedAngle(alpha);
            // A crossing beam can be visible while both its endpoints are off screen.
            var bounds = new Rect2(camera * position, Vector2.Zero).Expand(camera * to);
            if (!view.Intersects(bounds.Grow(ship.Design.Radius * Units.PixelsPerUnit * zoom))) continue;

            var parts = ship.Design.Parts;
            Vector2 source = default;
            float longest = 0;
            for (int i = 0; i < parts.Count; i++)
            {
                var part = parts[i];
                if (part.Def.Category != PartCategory.MiningLaser || !ship.IsPartAlive(i) ||
                    part.Def.MineRate <= 0) continue;
                var pivot = position + Units.ToPixels(ship.Design.PartCenterLocal(i)).Rotated(bearing);
                // The optical aperture is inset three quarters of a pixel from
                // the end of the 2x1 mining head, including on rotated mounts.
                float reach = (part.Def.Width * .5f - .046875f) * Units.PixelsPerUnit;
                var from = pivot + Vector2.FromAngle(bearing + Mathf.DegToRad(part.Rot)) * reach;
                Cast(layer, from, to, zoom, time + i * .173 + ship.Id * .031, reduced);
                // Mining.Step picks the longest-range head as its origin. All
                // cutters share one deposit and a single stream of recovered ore.
                if (part.Def.Range > longest) { source = from; longest = part.Def.Range; }
            }
            if (longest > 0) MiningArt.Impact(layer, sim, ship, rock, source, to, alpha, reduced);
        }
        MiningArt.Events(layer, sim, alpha, reduced);
    }

    private static void Cast(CanvasItem layer, Vector2 from, Vector2 to, float zoom, double time, bool reduced)
    {
        var delta = to - from;
        float length = delta.Length();
        if (length < .1f) return;
        float width = Mathf.Clamp(17f / Mathf.Sqrt(zoom), 10, 32);
        float pulse = reduced ? 0 : Mathf.Sin((float)(time % 1) * Mathf.Tau * 2);
        layer.DrawSetTransform(from, delta.Angle(), Vector2.One);

        // Repeat full cells and crop the last row at the rock. Both dimensions
        // have the same scale, even as range changes by a fraction of a pixel.
        var strip = GridArt.Get("pr_ray_column");
        float scale = width / strip.GetHeight();
        float step = strip.GetWidth() * scale;
        var light = new Color(1, 1, 1, reduced ? .64f : .94f + pulse * .05f);
        for (float x = 0; x < length; x += step)
        {
            float run = Mathf.Min(length - x, step);
            layer.DrawTextureRectRegion(strip, new Rect2(x, -width * .5f, run, width),
                new Rect2(0, 0, run / scale, strip.GetHeight()), light);
        }

        if (length > width && zoom >= .38f && !reduced)
        {
            // Packets travel down the channel at a constant world speed. Fade
            // as the collector approaches the surface, never past the contact.
            float gap = 43;
            float leading = (float)((time * 82) % gap);
            var packet = GridArt.Get("pr_ray_packet");
            float reach = Mathf.Min(width * .73f, length * .24f);
            for (float x = leading; x < length; x += gap)
            {
                float distance = Mathf.Min(x, length - x);
                if (distance < reach) continue;
                float opacity = Mathf.SmoothStep(reach, reach * 1.65f, distance);
                layer.DrawTextureRect(packet, new Rect2(x - reach, -reach, reach * 2, reach * 2),
                    false, new Color(1, 1, 1, opacity));
            }
        }

        float halo = width * (1.06f + pulse * .06f);
        layer.DrawTextureRect(GridArt.Get("pr_ray_halo"), new Rect2(-halo, -halo, halo * 2, halo * 2),
            false, new Color(1, 1, 1, reduced ? .23f : .74f));
        float lens = Mathf.Min(width * .41f, 7);
        layer.DrawTextureRect(GridArt.Get("pr_ray_lens"), new Rect2(-lens, -lens, lens * 2, lens * 2),
            false, light);
        layer.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }
}
