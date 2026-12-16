using Godot;
using Uzay.Game;
using Uzay.Sim;
using Uzay.Sim.World;
using System.Runtime.CompilerServices;
using NVec = System.Numerics.Vector2;
using Groups = System.Collections.Generic.List<(Godot.Vector2, int, System.Collections.Generic.List<string>)>;

namespace SpaceNext;

public static partial class Hooks
{
    // Only the drawing layer is filtered. Gate clocks, docking, collection and
    // all other simulation updates continue regardless of the camera.
    sealed class DecorFrame
    {
        public Rect2 Bounds;
        public bool CanCull;
        public Groups? Groups;
        public int SystemId;
        public readonly List<(NVec Position, string Good)> Active = new();
    }

    static readonly ConditionalWeakTable<WorldDecor, DecorFrame> decorFrames = new();
    const float DecorUnit = 16f;  // Checked against WorldDecor.U in the patcher.
    static Vector2[]? gridPoints;

    public static void DecorBegin(WorldDecor world)
    {
        var state = decorFrames.GetOrCreateValue(world);
        state.CanCull = false;
        // Main builds View before its last camera update. Include the current
        // canvas as well, so a jump, zoom or resize cannot clip the new frame.
        var vp = world.GetViewportRect();
        var xf = world.GetGlobalTransformWithCanvas();
        var prev = world.View;
        if (vp.HasArea() && prev.HasArea() && prev.IsFinite() &&
            xf.IsFinite() && Math.Abs(xf.Determinant()) > 0.000001f)
        {
            var now = xf.AffineInverse() * vp;
            state.Bounds = prev.Merge(now.Grow(256f));
            state.CanCull = state.Bounds.HasArea() && state.Bounds.IsFinite();
        }

        // Same 49 horizontal/vertical pairs and hairline width, one native call.
        if (gridPoints == null)
        {
            gridPoints = new Vector2[49 * 4];
            float extent = 600f * DecorUnit;
            int i = 0;
            for (int k = -24; k <= 24; k++)
            {
                float d = k * 25f * DecorUnit;
                gridPoints[i++] = new(d, -extent);
                gridPoints[i++] = new(d, extent);
                gridPoints[i++] = new(-extent, d);
                gridPoints[i++] = new(extent, d);
            }
        }
        world.DrawMultiline(gridPoints, new Color(1, 1, 1, .022f), -1f, false);
    }

    static bool OutsideDecor(WorldDecor world, Vector2 p, float rx, float ry)
    {
        if (!decorFrames.TryGetValue(world, out var state) || !state.CanCull ||
            rx < 0 || ry < 0 || !float.IsFinite(rx) || !float.IsFinite(ry) || !p.IsFinite())
            return false;
        var rect = state.Bounds;
        return p.X + rx < rect.Position.X || p.X - rx > rect.End.X ||
               p.Y + ry < rect.Position.Y || p.Y - ry > rect.End.Y;
    }

    // Overestimate the envelope of translated labels at the 4x scale limit.
    static bool OutsideNamed(WorldDecor world, NVec pos, float reach, int extra = 0)
        => OutsideDecor(world, new Vector2(pos.X, pos.Y) * DecorUnit,
                        reach + 2048f + extra * 96f, reach + 512f);

    public static bool OutsideGate(WorldDecor world, Gate g, Simulation? sim)
    {
        if (sim == null || g.Id == world.ChargeGate || g.Id == world.PulseGate ||
            g.Id == world.HighlightGate || sim.ClosedGates.ContainsKey(g.Id))
            return false;
        return OutsideNamed(world, g.Position, 4f * sim.Galaxy.Def.GateRadius * DecorUnit,
                            sim.Galaxy[g.ToSystem].Name?.Length ?? 0);
    }

    public static bool OutsideStation(WorldDecor world, Station st)
        => WorldDecor.DemoStationGrid == 0 && world.HighlightStation != st.Id &&
           OutsideNamed(world, st.Position, 3.5f * st.Def.Radius * DecorUnit + 128f,
                        (st.Def.NameArg?.Length ?? 0) + Math.Max(0, st.Level));

    public static bool OutsideBeacon(WorldDecor world, RescueBeacon b)
        => OutsideNamed(world, b.Position, 12f * DecorUnit);

    public static bool OutsideNebula(WorldDecor world, Nebula n)
        => OutsideNamed(world, n.Center, 2.4f * n.Radius * DecorUnit);

    public static bool OutsideHazard(WorldDecor world, Hazard h)
        => OutsideNamed(world, h.Center, (h.Radius + 8f) * DecorUnit);

    public static bool OutsideCloud(WorldDecor world, Asteroid a)
    {
        if (a.Amount > a.StartAmount) return false;
        float extent = 3.5f * a.Radius * DecorUnit + 32f;
        return OutsideDecor(world, new Vector2(a.Position.X, a.Position.Y) * DecorUnit, extent, extent);
    }

    public static bool OutsideWreck(WorldDecor world, Wreck w)
    {
        float extent = 4f * Math.Max(6f, w.Radius) * DecorUnit + 96f;
        return OutsideDecor(world, new Vector2(w.Position.X, w.Position.Y) * DecorUnit, extent, extent);
    }

    public static bool OutsideLabel(WorldDecor world, Vector2 anchor, string text, int size)
        => text != null && OutsideDecor(world, anchor, 128f + 4f * size * text.Length, 128f + 8f * size);

    // Preserve RC3's exact clustering order. Reuse only the membership and
    // sums; colors, localization, label placement and fades remain dynamic.
    public static Groups? CachedGroups(WorldDecor world, Simulation sim)
    {
        var state = decorFrames.GetOrCreateValue(world);
        if (state.Groups == null || state.SystemId != sim.CurrentSystem.Id) return null;
        var rocks = sim.Asteroids;
        int j = 0;
        for (int i = 0; i < rocks.Count; i++)
        {
            var a = rocks[i];
            if (a.Amount <= 0) continue;
            if (j >= state.Active.Count) return null;
            var old = state.Active[j++];
            if (old.Position != a.Position || old.Good != a.Good) return null;
        }
        return j == state.Active.Count ? state.Groups : null;
    }

    public static void SaveGroups(WorldDecor world, Simulation sim, Groups groups)
    {
        var state = decorFrames.GetOrCreateValue(world);
        state.Active.Clear();
        var rocks = sim.Asteroids;
        for (int i = 0; i < rocks.Count; i++)
        {
            var a = rocks[i];
            if (a.Amount > 0) state.Active.Add((a.Position, a.Good));
        }
        state.SystemId = sim.CurrentSystem.Id;
        state.Groups = groups;
    }
}
