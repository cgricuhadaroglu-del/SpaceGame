using Godot;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>Small port vessels use the same grid and docking cells as station visitors.</summary>
internal static class StationTraffic
{
    // WorldDecor uses nearest filtering. Cache smaller hulls to keep moving details stable.
    private static readonly ImageTexture?[,] Hulls = new ImageTexture?[3, 5];
    private const float Arrive = .36f, Depart = .55f;

    private static ImageTexture Hull(int index, string name, float width)
    {
        int level = width switch { >= 226 => 0, >= 113 => 1, >= 57 => 2, >= 28 => 3, _ => 4 };
        if (Hulls[index, level] is { } cached) return cached;
        var source = GridArt.Get(name);
        if (level == 0) return Hulls[index, level] = source;
        using var image = source.GetImage();
        image.Resize(image.GetWidth() >> level, image.GetHeight() >> level, Image.Interpolation.Trilinear);
        return Hulls[index, level] = ImageTexture.CreateFromImage(image);
    }

    internal static void DrawApproaches(CanvasItem layer, Vector2 center, float radius, float clock,
                                         float phase, Station station, int count)
    {
        System.Span<Vector2> occupied = stackalloc Vector2[3];
        for (int i = 0; i < count; i++)
        {
            if (!TryBerth(station, radius, phase + i * Mathf.Tau / 3, occupied[..i], out var berth)) break;
            occupied[i] = berth;
            // Bow distances from the origin of the 160 × 96 hull textures.
            var (name, width, bow) = i switch
            {
                1 => ("traffic_freighter", .485f, 64f),
                2 => ("traffic_tug",       .390f, 80f),
                _ => ("traffic_courier",   .425f, 64f)
            };
            float span = width * radius;
            var lane = Lane(station, radius, berth, span * bow / 160f, clock, i, out var normal, out var p);
            DrawBerth(layer, center + berth, normal, span, clock, p);
            Draw(layer, center + lane.Pos, lane.Heading, span, name, i, clock, lane.Throttle);
        }
    }

    // Select from a fixed direction, independent of time. Adjacent lock cells form one berth.
    internal static bool TryBerth(Station station, float radius, float angle, System.ReadOnlySpan<Vector2> occupied,
                                  out Vector2 berth)
    {
        var grid = station.Grid;
        float pitch = grid.Span(radius, station.Level) / grid.Size;
        for (int j = 0; j < 8; j++)
        {
            var probe = Vector2.FromAngle(angle + j * Mathf.Tau / 8) * (radius * 2.46f);
            var dock = grid.NearestDock(new System.Numerics.Vector2(probe.X, probe.Y), radius, station.Level);
            berth = new Vector2(dock.X, dock.Y);
            bool free = true;
            foreach (var other in occupied)
                if (berth.DistanceSquaredTo(other) < 4f * pitch * pitch) { free = false; break; }
            if (free) return true;
        }
        berth = default;
        return false;
    }

    internal static (Vector2 Pos, float Heading, float Throttle) Lane(Station station, float radius,
        Vector2 berth, float bow, float clock, int index) =>
        Lane(station, radius, berth, bow, clock, index, out _, out _);

    private static (Vector2 Pos, float Heading, float Throttle) Lane(Station station, float radius,
        Vector2 berth, float bow, float clock, int index, out Vector2 outward, out float p)
    {
        var grid = station.Grid;
        float pitch = grid.Span(radius, station.Level) / grid.Size;
        var (x, y) = grid.CellAt(new System.Numerics.Vector2(berth.X, berth.Y), radius, station.Level);
        bool horizontal = grid[x - 1, y] == "lock" || grid[x + 1, y] == "lock";
        outward = horizontal ? Vector2.Down * Mathf.Sign(berth.Y) : Vector2.Right * Mathf.Sign(berth.X);
        var parked = berth + outward * (.5f * pitch + bow);
        p = Mathf.PosMod(clock / (15f + index * 2) + .31f * index, 1f);
        float inbound = 1f - Mathf.SmoothStep(0f, Arrive, p);
        float outbound = Mathf.SmoothStep(Depart, .93f, p);
        // Reverse clear of the lock before rotating. Both engines stay dark at rest.
        float turn = Mathf.SmoothStep(.64f, .76f, p);
        float heading = outward.Angle() + Mathf.Pi * (1f - turn + Mathf.SmoothStep(.93f, 1f, p));
        float travel = (radius * 2.46f - parked.Dot(outward)) * (inbound + outbound);
        return (parked + outward * travel, heading, inbound + outbound * turn);
    }

    // The paired signals stay anchored to the lock, even when the departing hull reverses.
    // Both their direction and their sweep use the vessel's clock, including frozen motion.
    private static void DrawBerth(CanvasItem layer, Vector2 berth, Vector2 outward, float span,
                                  float clock, float phase)
    {
        bool approaching = phase < Arrive;
        bool docked = phase >= Arrive && phase <= Depart;
        var light = docked ? new Color(.35f, 1f, .57f) :
            approaching ? new Color(.31f, .86f, 1f) : new Color(1f, .65f, .2f);
        float heading = outward.Angle();
        var scale = Vector2.One * (span / 160f);
        var strip = new Rect2(0, -68, 160, 136);
        layer.DrawSetTransform(berth, heading, scale);
        layer.DrawTextureRect(GridArt.Get("berth_strip"), strip, false);
        layer.DrawTextureRect(GridArt.Get("berth_lights"), strip, false, light);
        if (!docked)
        {
            var marker = GridArt.Get("berth_chevron");
            // Reverse the projection about its centre for arrivals, so even a still frame
            // shows the travel direction. Both strips are painted on each paired sprite.
            if (approaching)
                layer.DrawSetTransform(berth + outward * span, heading + Mathf.Pi, scale);
            float sweep = Mathf.PosMod(clock * 4f, 4f);
            for (int j = 0; j < 4; j++)
            {
                float pulse = Mathf.Max(0f, 1f - Mathf.Abs(Mathf.PosMod(sweep - j + 2f, 4f) - 2f));
                layer.DrawTextureRect(marker, new Rect2(25 + j * 30, -68, 20, 136), false,
                                      new Color(light, .38f + .62f * pulse));
            }
        }
        layer.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
    }

    private static void Draw(CanvasItem layer, Vector2 center, float heading, float span, string name,
                             int index, float seconds, float throttle)
    {
        float pixels = span * layer.GetGlobalTransformWithCanvas().X.Length();
        var hull = Hull(index, name, pixels);
        layer.DrawSetTransform(center, heading, Vector2.One * (span / 160f));
        if (throttle > .01f)
        {
            // Both drive cells start at x=0, with centres at y=24 and y=72.
            var exhaust = GridArt.Get("traffic_jet");
            float length = 8f + throttle * (36f + 4f * Mathf.Sin(seconds * 9f + index));
            var size = exhaust.GetSize() * (length / exhaust.GetWidth());
            var jet = new Rect2(new Vector2(-79f - length, -24f - size.Y * .5f), size);
            var tint = new Color(Colors.White, throttle);
            layer.DrawTextureRect(exhaust, jet, false, tint);
            jet.Position += new Vector2(0f, 48f);
            layer.DrawTextureRect(exhaust, jet, false, tint);
        }
        layer.DrawTextureRect(hull, new Rect2(-80, -48, 160, 96), false);
        layer.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }
}
