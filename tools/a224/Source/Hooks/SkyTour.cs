using Godot;
using Uzay.Game;
using WorldVector = System.Numerics.Vector2;

namespace SpaceNext;

public static partial class Hooks
{
    // Warm dispatches this only for --autopilot --sky-tour. The tour uses the
    // generated world's real positions and radii, including the gameplay fog.
    static void SkyTour(Main main)
    {
        if (Session.Sim is not { PlayerShip: not null } sim) return;
        var args = Args();
        bool cloud = args.Contains("--sky-nebula");
        string kind = args.Contains("--sky-ion") ? "ion" : "dust";
        var spectrum = sim.Galaxy.Def.StarTypes.FirstOrDefault(t => args.Contains("--sky-" + t.Id));
        var target = cloud || spectrum != null
            ? sim.Galaxy.Systems
                .Where(s => cloud ? s.Nebula?.Kind == kind : s.StarType == spectrum!.Id)
                .OrderBy(s => s.Danger)
                .ThenBy(s => s.Mega != null)
                .FirstOrDefault()
            : sim.CurrentSystem;
        if (target == null)
        {
            GD.PushWarning($"[SkyTour] Requested target unavailable in seed {sim.Galaxy.Seed}");
            return;
        }

        var origin = cloud ? target.Nebula!.Center : target.StarPosition;
        if (target != sim.CurrentSystem)
        {
            var entry = target.Gates.MaxBy(g => WorldVector.DistanceSquared(origin, g.Position));
            sim.DebugEnterSystem(target.Id, entry?.Position * .88f ?? WorldVector.Zero);
        }
        if (args.Contains("--clean"))
            foreach (var panel in main.GetChildren().OfType<QuestTracker>()) panel.Visible = false;
        HoldSupplyView(main) = true;
        var star = sim.Galaxy.Def.StarTypes.FirstOrDefault(t => t.Id == target.StarType);
        float radius = (cloud ? target.Nebula!.Radius : star?.Size ?? 26f) * DecorUnit;
        var center = WorldPoint(origin);
        // Open between the star and a neighbouring body, then track across
        // the field. Keep the subject in frame even on narrow viewports.
        Vector2 approach = cloud ? WorldPoint(target.StarPosition) - center
            : target.Planets.FirstOrDefault() is {} p ? Vector2.FromAngle(p.Angle) * p.Orbit * DecorUnit
            : Vector2.Right * radius * 3;
        var travel = approach * .55f;
        float startHeight = Mathf.Max(radius * (cloud ? 3.65f : 6.25f), Mathf.Abs(travel.Y) * 2.5f);
        float endHeight = radius * (cloud ? 1.87f : 2.67f);
        bool reverse = args.Contains("--sky-reverse");
        bool log = args.Contains("--perf-log");
        float epoch = WorldSeconds(sim);
        var timer = new Godot.Timer { WaitTime = 1d/60, Autostart = true };
        int last = -1;
        void Frame()
        {
            if (sim != Session.Sim || sim.CurrentSystem != target)
            {
                SupplyCamera(main) = null;
                HoldSupplyView(main) = false;
                timer.QueueFree();
                return;
            }
            float t = WorldSeconds(sim) - epoch;
            float u = Mathf.SmoothStep(-1f, 11.7f, t);
            if (reverse) u = 1 - u;
            float height = startHeight * Mathf.Pow(endHeight / startHeight, u);
            var view = main.GetViewportRect().Size;
            // Interpolate on screen so the final close-up decelerates smoothly.
            var offset = travel / startHeight;
            offset.X = Mathf.Clamp(offset.X, -.27f, .27f) * view.X / Mathf.Max(view.Y, 1);
            offset.Y = Mathf.Clamp(offset.Y, -.19f, .19f);
            SupplyCamera(main) = center + height * offset.Lerp(cloud ? -.25f * offset : Vector2.Zero, u);
            SupplyZoom(main) = view.Y / height;
            if (log && last != (int)t)
            {
                last = (int)t;
                GD.Print($"[SkyTour] t={t:F2} camera={SupplyCamera(main)} zoom={SupplyZoom(main):F3}");
            }
        }
        GD.Print($"[SkyTour] system={target.Id} name={target.Name} star={target.StarType} nebula={target.Nebula?.Kind} center={center} radius={radius:F1}");
        Frame();
        timer.Timeout += Frame;
        main.AddChild(timer);
    }
}
