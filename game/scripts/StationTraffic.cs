using Godot;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>Small port vessels use the same grid and docking cells as station visitors.</summary>
internal static class StationTraffic
{
    // WorldDecor uses nearest filtering. Cache smaller hulls to keep moving details stable.
    private static readonly ImageTexture?[,] Hulls = new ImageTexture?[3, 5];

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

    private static readonly string[] Ships = { "traffic_courier", "traffic_freighter", "traffic_tug" };

    internal static Color Accent(string kind) => kind switch
    {
        "frontier" => new("ff7859"), "mining" => new("ffb835"), "trade" => new("ffda7f"),
        "factory" => new("5adfe8"), "forge" => new("ff743b"), "refinery" => new("9faaff"),
        "farm" => new("99e97d"), "alien" => new("6dffbe"), _ => Colors.White
    };

    internal static Vector2 Lock(StructureGrid grid, float radius, int rank, int slot)
    {
        var pos = PortLayout.Center(grid, radius, rank, slot);
        return new(pos.X, pos.Y);
    }

    internal static float Heading(StructureGrid grid, int slot) => PortLayout.Side(grid,slot) * Mathf.Pi * .5f;

    // Cargo and drone mounts are measured in vessel units. The paired hangar
    // stretches with station growth while visiting hulls keep their original size.
    internal static float Parked(int index,float radius,float unit) =>
        32f*unit + PortCycle.Width(index)*radius * PortCycle.Bow(index)/160f;

    internal static float LaneDistance(PortCycle cycle,float radius,float unit) =>
        Parked(cycle.Index,radius,unit) + radius * 1.22f * cycle.Distance;

    internal static void DrawApproaches(CanvasItem layer, Vector2 center, float radius, double clock,
        StructureGrid grid, int rank, int count)
    {
        float pitch = grid.Span(radius, rank)/grid.Size;
        float unit = pitch/64f;
        float pixels = pitch * layer.GetGlobalTransformWithCanvas().X.Length();
        var accent = Accent(grid.Kind);
        bool reduced = !Settings.ScreenShake || !Settings.Bloom || Settings.VfxQuality == 0;
        StationIndustry.Draw(layer,center,pitch,grid.Kind,(float)clock,accent,rank,reduced);
        int slots = PortLayout.Count(grid);
        var scale = Vector2.One * unit;
        for (int i=0; i<slots; i++)
        {
            var berth = center + Lock(grid,radius,rank,i);
            float heading = Heading(grid,i);
            if (i == YardCycle.Slot && pixels >= 5)
            {
                Drydock.Draw(layer, berth, heading, unit, clock, accent, reduced, pixels);
                continue;
            }
            var dir = Vector2.FromAngle(heading);
            // An unused bay remains closed. Lower detail suppresses peripheral
            // activity but the courier still completes the same physical cycle.
            bool active = i < count && i < Ships.Length;
            var cycle = active ? PortCycle.Sample(i,clock) : default;
            if (pixels>=5)
            {
                layer.DrawSetTransform(berth,heading,scale);
                BerthHangar.Deck(layer,cycle,accent,pixels >= 10 ? grid.Kind : null);
                if (active && pixels>=10)
                    BerthHangar.Drives(layer,berth,heading,unit,cycle,reduced);
                if (!active) BerthHangar.Foreground(layer,cycle,accent);
                layer.DrawSetTransform(Vector2.Zero,0,Vector2.One);
            }
            if (!active) continue;
            float span = radius * PortCycle.Width(i);
            float targetX = Parked(i,radius,unit)/unit;
            float cargoOffset = PortCycle.Socket(i)*span/160f;
            if (pixels >= 7)
                DrawBerth(layer,berth+dir*32f*unit,dir,span,cycle.Time,cycle.Phase);
            if (cycle.Visibility > 0)
            {
                var pos = berth + dir * LaneDistance(cycle,radius,unit);
                float yaw = heading + Mathf.Pi*(1-cycle.Turn);
                Draw(layer,pos,yaw,span,Ships[i],cycle,reduced);
                if (pixels>=10)
                {
                    layer.DrawSetTransform(pos-Vector2.FromAngle(yaw)*cargoOffset,yaw+Mathf.Pi,scale);
                    BerthCargo.Manifest(layer,cycle,grid.Kind,accent);
                    layer.DrawSetTransform(Vector2.Zero,0,Vector2.One);
                }
            }
            if (pixels<5) continue;
            layer.DrawSetTransform(berth,heading,scale);
            BerthHangar.Foreground(layer,cycle,accent);
            if (pixels >= 10)
                BerthCargo.Draw(layer,cycle,targetX+cargoOffset/unit,grid.Kind,accent);
            layer.DrawSetTransform(Vector2.Zero,0,Vector2.One);
            if (pixels >= 10)
                BerthDrone.Draw(layer,berth,heading,unit,cycle,targetX,accent,reduced);
        }
        layer.DrawSetTransform(Vector2.Zero,0,Vector2.One);
    }

    // The paired signals stay anchored to the lock, even when the departing hull reverses.
    // Both their direction and their sweep use the vessel's clock, including frozen motion.
    private static void DrawBerth(CanvasItem layer, Vector2 berth, Vector2 outward, float span,
                                  float clock, float phase)
    {
        bool approaching = phase < PortCycle.Arrival;
        bool docked = phase >= PortCycle.Arrival && phase <= PortCycle.Departure;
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
                             PortCycle cycle, bool reduced)
    {
        int index=cycle.Index;
        float seconds=cycle.Time, throttle=cycle.Throttle, visible=cycle.Visibility;
        float pixels = span * layer.GetGlobalTransformWithCanvas().X.Length();
        var hull = Hull(index, name, pixels);
        layer.DrawSetTransform(center, heading, Vector2.One * (span / 160f));
        if (throttle > .01f)
        {
            // Both drive cells start at x=0, with centres at y=24 and y=72.
            var exhaust = GridArt.Get("traffic_jet");
            float length = 8f + throttle * (36f + (reduced ? 0f : 4f * Mathf.Sin(seconds * 9f + index)));
            var size = exhaust.GetSize() * (length / exhaust.GetWidth());
            var jet = new Rect2(new Vector2(-79f - length, -24f - size.Y * .5f), size);
            var tint = new Color(Colors.White, throttle*visible);
            layer.DrawTextureRect(exhaust, jet, false, tint);
            jet.Position += new Vector2(0f, 48f);
            layer.DrawTextureRect(exhaust, jet, false, tint);
        }
        layer.DrawTextureRect(hull, new Rect2(-80, -48, 160, 96), false, new Color(Colors.White,visible));
        if (pixels >= 42)
        {
            // Counter-thrusters sit on the two shoulders of each visitor.
            // The ship turns as one assembly. Its main and reverse jets never overlap.
            float mount = index switch { 1 => 37f, 2 => 7f, _ => 34f };
            float shoulder = index switch { 1 => 24f, 2 => 32f, _ => 19f };
            var reverse = GridArt.Get("pr_quay_brake");
            var plume = GridArt.Get("traffic_jet");
            float power = cycle.CounterThrust;
            float width = 5f + power*(18f+(reduced ? 0 : Mathf.Sin(seconds*11f)));
            float half = width*plume.GetHeight()/plume.GetWidth()*.5f;
            for (int side=-1; side<=1; side+=2)
            {
                float y = side*shoulder;
                if (power > 0)
                    layer.DrawTextureRect(plume, new Rect2(mount-1, y-half, -width, half*2), false,
                        new Color(Colors.White,visible*power));
                layer.DrawTextureRect(reverse,new Rect2(mount-24,y-7,24,14),false,new Color(Colors.White,visible));
            }
        }
        layer.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }
}
