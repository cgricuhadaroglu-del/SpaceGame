using Godot;
using Uzay.Sim;
using Uzay.Sim.Data;
using Uzay.Sim.Flight;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>Draws authored layers at simulation anchors. No cargo is written by the renderer.</summary>
internal static class MiningArt
{
    private const float U = Units.PixelsPerUnit;

    private static float Time(Simulation sim) => (float)(sim.Clock.SimSeconds + sim.Clock.Alpha * SimClock.StepSeconds);
    private static float Age(Simulation sim, Extraction e) => (float)((sim.Clock.Tick - e.Tick + sim.Clock.Alpha) * SimClock.StepSeconds);
    internal static Vector2 Contact(Asteroid rock) => Units.ToPixels(AsteroidGrid.Contact(rock, AsteroidGrid.Remaining(rock)));

    private static void Place(CanvasItem canvas, string id, Vector2 at, float width, float angle, Color tint)
    {
        if (width < .05f || tint.A <= .001f) return;
        canvas.DrawSetTransform(at, angle, Vector2.One);
        canvas.DrawTextureRect(GridArt.Get(id), new Rect2(-width / 2, -width / 2, width, width), false, tint);
    }

    private static void Reset(CanvasItem node) => node.DrawSetTransform(Vector2.Zero, 0, Vector2.One);

    internal static void Rock(CanvasItem canvas, Simulation sim, Asteroid rock, Vector2 center, bool reduced)
    {
        var cells = AsteroidGrid.Remaining(rock);
        if (cells.IsEmpty) return;
        float span = rock.Radius * U, size = 2 * span;
        float zoom = canvas.GetCanvasTransform().X.Length();
        var texture = RockSurface.Get(sim.CurrentSystem, rock, size * zoom);
        canvas.DrawTextureRect(texture, new Rect2(center - Vector2.One * span, Vector2.One * size), false);
        float pitch = size / AsteroidGrid.Size;
        float progress = AsteroidGrid.Progress(rock);
        if (progress > .08f)
            Place(canvas, "pr_crag_split", Contact(rock), pitch, (rock.Id % 4) * Mathf.Pi / 2, new Color(Colors.White, progress));
        if (!reduced && pitch * zoom >= 7)
        {
            float time = Time(sim);
            foreach (var c in cells)
            {
                if (!c.Deposit) continue;
                // Only a few faces catch the light at once.
                float a = Mathf.Sin(time * 1.46f + rock.Id * .71f + c.X * 2.2f - c.Y * 3.3f);
                if (a < .87f) continue;
                var at = center + new Vector2(c.X, c.Y) * pitch;
                Place(canvas, "pr_lode_glint", at, pitch * 1.25f, 0, new Color(Colors.White, (a - .87f) * 6.8f));
            }
        }
        Reset(canvas);
    }

    internal static void Gas(CanvasItem canvas, Simulation sim, Asteroid rock, Color tint)
    {
        var center = Units.ToPixels(rock.Position);
        float diameter = rock.Radius * U * 2.6f * (.5f + .5f * Mathf.Sqrt(rock.Amount / Mathf.Max(rock.StartAmount, .01f)));
        float angle = rock.Id + Time(sim) * .055f;
        Place(canvas, "pr_gas_veil", center, diameter, angle, new Color(tint, .64f));
        Place(canvas, "pr_gas_shoal", center, diameter, -angle, tint.Lightened(.29f));
        Place(canvas, "pr_gas_motes", center, diameter, angle, Colors.White);
        Reset(canvas);
    }

    // The inlet is the live cargo compartment nearest the material source.
    private static Vector2 Inlet(Ship ship, float alpha, Vector2 from, out int refinery)
    {
        var center = Units.ToPixels(ship.InterpolatedPosition(alpha));
        float angle = ship.InterpolatedAngle(alpha);
        float best = float.MaxValue;
        var selected = center;
        refinery = -1;
        for (int i = 0; i < ship.Design.Parts.Count; i++)
        {
            var part = ship.Design.Parts[i].Def;
            if (!ship.IsPartAlive(i)) continue;
            if (part.HasTag("refinery")) refinery = i;
            if (part.Category != PartCategory.Cargo) continue;
            var bay = center + Units.ToPixels(ship.Design.PartCenterLocal(i)).Rotated(angle);
            float d = from.DistanceSquaredTo(bay);
            if (d >= best) continue;
            selected = bay;
            best = d;
        }
        return selected;
    }

    internal static void Impact(CanvasItem layer, Simulation sim, Ship ship, Asteroid rock, Vector2 from, Vector2 to,
                                float alpha, bool reduced)
    {
        float t = Time(sim);
        var light = RockSurface.Light(rock.Good);
        var normal = to.DirectionTo(from);
        float phase = reduced ? .5f : .5f + .5f * Mathf.Sin(t * 12.4f + rock.Id);
        if (rock.Good != "gas")
        {
            float fracture = AsteroidGrid.Progress(rock);
            if (!reduced && fracture > .1f && rock.Amount > 0)
            {
                float pitch = 2 * rock.Radius * U / AsteroidGrid.Size;
                Place(layer, "pr_bore_rupture", to, pitch * (.51f + .48f * fracture),
                    (rock.Id % 4) * Mathf.Pi / 2, new Color(Colors.White, fracture * (.64f + .30f * phase)));
            }
            int count = reduced ? 3 : 11;
            for (int n = 0; n < count; n++)
            {
                float u = Mathf.PosMod(t * (1.22f + n % 4 * .23f) + n * .381f, 1);
                float spread = Mathf.Sin(n * 1.87f + rock.Id) * 1.28f;
                var dir = normal.Rotated(spread);
                var at = to + dir * (3 + u * (17 + (n % 5) * 4));
                if (n % 3 == 0)
                    Place(layer, "pr_bore_dust", at, 13 + 18 * u, spread + u, new Color(light, .59f * (1-u)));
                else if (n % 3 == 1)
                    Place(layer, "pr_bore_slag", at, 6 - u * 3, n + u * 5, new Color(Colors.White, 1-u));
                else
                    Place(layer, "pr_bore_spark", at, 10 - u * 6, dir.Angle(), new Color(Colors.White, 1-u));
            }
        }
        var heat = rock.Good == "gas" ? light : new Color("ff993b");
        // Keep the last fracture visible when the player zooms into a single cell.
        float focus = Mathf.Clamp(3.0f / Mathf.Max(.1f, layer.GetCanvasTransform().X.Length()), .52f, 1f);
        Place(layer, "pr_bore_aura", to, (62 + 9 * phase) * focus, 0, new Color(heat, reduced ? .30f : .69f));
        Place(layer, "pr_bore_cut", to, (16 + phase * 3) * focus, normal.Angle(), new Color(Colors.White, reduced ? .52f : .91f));
        var bay = Inlet(ship, alpha, to, out int refinery);
        Place(layer, "pr_bore_socket", bay, 19, bay.AngleToPoint(to), Colors.White);
        if (refinery >= 0)
        {
            var home = Units.ToPixels(ship.InterpolatedPosition(alpha));
            var port = home + Units.ToPixels(ship.Design.PartCenterLocal(refinery)).Rotated(ship.InterpolatedAngle(alpha));
            Place(layer, "pr_bore_aura", port, 29 + phase * 6, 0, new Color(heat, .74f));
        }
        Reset(layer);
    }

    internal static bool Mineral(string id) => id is "iron_ore" or "ice" or "copper_ore" or "void_shard" or "crystal" or "gas";

    private static void Jewel(CanvasItem layer, string good, Vector2 pos, float size, float angle, float alpha)
    {
        var tint = RockSurface.Light(good);
        Place(layer, "pr_bore_aura", pos, size * 2.3f, 0, new Color(tint, .56f * alpha));
        if (good != "gas")
            Place(layer, RockSurface.Lode(good), pos, size, angle, new Color(Colors.White, alpha));
        else Place(layer, "pr_gas_motes", pos, size, angle, new Color(tint, alpha));
    }

    internal static Vector2 Fragment(CanvasItem layer, Simulation sim, Wreck w, string id, bool reduced)
    {
        var at = Units.ToPixels(w.Position);
        float t = Time(sim);
        var records = sim.Extraction.Recent;
        for (int i = records.Count - 1; i >= 0; i--)
        {
            var e = records[i];
            if (e.ObjectId != w.Id || e.Kind != ExtractionKind.Release) continue;
            float u = Mathf.Clamp(Age(sim, e) / .48f, 0, 1);
            at = Units.ToPixels(e.From).Lerp(at, u * (2-u));
            break;
        }
        float opacity = Mathf.Clamp(w.Life / 5, .27f, 1);
        Jewel(layer, id, at, 26, w.Id + t * .8f, opacity);
        float pulse = reduced ? .48f : .48f + .45f * Mathf.Sin(t * 3 + w.Id);
        Place(layer, "pr_lode_glint", at, 22, t * .22f, new Color(Colors.White, pulse * opacity));
        Reset(layer);
        return at;
    }

    private static void Break(CanvasItem canvas, Extraction e, float age, bool reduced)
    {
        float u = age / (e.Exhausted ? 1.33f : .86f);
        if (u > 1) return;
        var point = Units.ToPixels(e.From);
        var normal = Units.ToPixels(e.To).DirectionTo(point);
        float angle = normal.Angle();
        int count = reduced ? 4 : e.Exhausted ? 18 : 9;
        var color = RockSurface.Light(e.Good);
        for (int i = 0; i < count; i++)
        {
            float seed = SkyMotion.Phase(e.ObjectId + (int)e.Tick, (uint)i);
            float heading = angle + (i + .31f) / count * (e.Exhausted ? Mathf.Tau : 3.4f) - 1.7f;
            var drift = Vector2.FromAngle(heading) * (18 + 42 * seed) * (e.Exhausted ? 1.35f : .8f);
            var at = point + drift * (u * (1.5f - .5f * u));
            float spin = heading + u * (i % 2 == 0 ? -4 : 3) * (seed + .4f);
            float fade = 1 - u * u;
            if (i % 4 == 0)
                Place(canvas, "pr_bore_dust", at, 19 + 37*u, spin * .36f, new Color(color, fade * .78f));
            else
                Place(canvas, i % 3 == 0 ? "pr_bore_chip" : "pr_bore_slag", at, (7 + 9*seed) * fade, spin,
                      new Color(i % 3 == 0 ? color : Colors.White, fade));
        }
    }

    internal static void Events(CanvasItem layer, Simulation sim, float alpha, bool reduced)
    {
        var trail = sim.Extraction.Recent;
        var view = layer.GetViewportRect().Grow(100);
        var camera = layer.GetCanvasTransform();
        for (int i = 0; i < trail.Count; i++)
        {
            var e = trail[i];
            float age = Age(sim, e);
            if (age > 1.34f || !Mineral(e.Good)) continue;
            var from = Units.ToPixels(e.From);
            if (e.Kind == ExtractionKind.Fracture)
            {
                if (view.HasPoint(camera * from)) Break(layer, e, age, reduced);
                continue;
            }
            if (e.Kind == ExtractionKind.Release) continue;
            if (sim.FindShip(e.ShipId) is not { Destroyed:false } ship) continue;
            bool bonus = e.Kind == ExtractionKind.Collection;
            float u = age / (bonus ? .60f : .81f);
            if (u > 1.25f) continue;
            var bay = Inlet(ship, alpha, from, out _);
            if (!view.Intersects(new Rect2(camera * from, Vector2.Zero).Expand(camera * bay).Grow(4))) continue;
            var tint = RockSurface.Light(e.Good);
            if (bonus)
                Place(layer, "pr_bore_socket", bay, 22, bay.AngleToPoint(from), new Color(Colors.White, Mathf.Min(1, (1.25f-u) * 5)));
            if (u < 1)
            {
                float k = u * (.56f + .44f*u);
                var dir = from.DirectionTo(bay);
                float bend = bonus ? 21 : 28 + .043f * from.DistanceTo(bay);
                var at = from.Lerp(bay, k) + dir.Orthogonal() * (Mathf.Sin(k * Mathf.Pi) * bend);
                var tangent = (bay-from) + dir.Orthogonal() * (Mathf.Cos(k * Mathf.Pi) * Mathf.Pi * bend);
                float size = bonus ? 23 - 9*k : 10 - 3*k;
                Place(layer, "pr_bore_wake", at - tangent.Normalized() * (size * 1.21f), size * 2.85f,
                      tangent.Angle(), new Color(tint, reduced ? .34f : .85f));
                Jewel(layer, e.Good, at, size, (e.Tick % 17) * 1.45f + u * 5.4f, 1);
            }
            if (u > .82f)
            {
                float flare = 1 - Mathf.Abs(1 - u) * 4;
                Place(layer, "pr_bore_aura", bay, bonus ? 61 : 35, 0, new Color(tint, flare * (reduced ? .28f : .87f)));
                Place(layer, "pr_lode_glint", bay, bonus ? 30 : 17, 0, new Color(Colors.White, flare));
            }
        }
        Reset(layer);
    }
}
