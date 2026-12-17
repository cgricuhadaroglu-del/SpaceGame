using Godot;
using Uzay.Game;
using Uzay.Sim;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;
using System.Runtime.CompilerServices;

namespace SpaceNext;

public static partial class Hooks
{
    static int ships;
    static int? target;
    static int visibleThisFrame;
    static bool crowd;
    static ulong frame;

    public static void Scene(Simulation? sim)
    {
        ships = sim?.Ships.Count ?? 0;
        target = sim?.PlayerShip?.CurrentTargetId;
        // SetZoom runs for each visible view after Sync and culling. Using last
        // frame's census avoids giving different budgets based on traversal order.
        crowd = sim != null && visibleThisFrame >= (crowd ? 16 : 22);
        visibleThisFrame = 0;
        frame = Engine.GetProcessFrames();
    }

    public static int Budget(int max) => Math.Min(max, ships >= 50 ? 9 : ships >= 25 ? 14 : 24);

    sealed class DetailState
    {
        public int Phase;
        public bool Compact;
        public float Zoom, LongSide;
        public ShipDesign? Model;
        public bool Small, FineLod, CheckLive;
        public Bake? Selected, Source;
    }

    static readonly ConditionalWeakTable<ShipView, DetailState> tiers = new();

    static bool NeedFull(ShipView view) =>
        view.Ship is not { } s || view.IsPlayer || view.IsWingman ||
        s.Id == target || view.Jolt > .01f ||
        s.Cells is { } cells && cells.Alive < cells.D.Count;

    public static void Detail(CanvasItem layer, ShipView view, float zoom)
    {
        if (NeedFull(view)) { layer.QueueRedraw(); return; }
        var state = tiers.GetOrCreateValue(view);
        if (zoom < .43f) state.Phase = 3;
        else if (zoom > .83f) state.Phase = 1;
        else if (zoom > .5f && zoom < .74f) state.Phase = 2;
        int n = Math.Max(1, state.Phase);
        if (ships >= 25 && zoom <= 1.05f) n = Math.Max(n, 2);
        if ((frame + (ulong)view.Ship!.Id) % (ulong)n == 0) layer.QueueRedraw();
    }

    static bool CanCompact(ShipView view, float zoom, DetailState state)
    {
        // Hysteresis on both camera zoom and projected size. Decorations never
        // replace a real hull, race silhouette, status marker or engine plume.
        bool already=state.Compact;
        if (Level == 0 || !crowd || zoom <= 0 || zoom > (already ? .46f : .40f) ||
            ShipView.ShowDebug || NeedFull(view)) return false;
        var s = view.Ship!;
        var design = s.Design;
        if (!state.Small || s.Leader || s.Elite ||
            s.Disabled || s.Destroyed || s.HullHp < s.HullMax ||
            state.LongSide * zoom > (already ? 56 : 48))
            return false;
        for (int i = 0; i < design.Parts.Count; ++i)
            if (s.PartHp[i] < design.Parts[i].Def.Hp) return false;
        return true;
    }

    public static void FleetZoom(ShipView view, float zoom, CanvasItem? lamps, CanvasItem? live, CanvasItem? emit)
    {
        if (capturing) return;
        ++visibleThisFrame;
        var state = tiers.GetOrCreateValue(view);
        state.Zoom=zoom;
        // A draw suppressed just beyond the screen must be reconsidered
        // even if the cockpit has no new gun, crew or damage events.
        if (state.CheckLive) { state.CheckLive=false; live?.QueueRedraw(); }
        // Live designs are immutable. A refit or rebind replaces the design.
        // Avoid rescanning every row twice per visible ship per frame.
        if (view.Ship is { } ship && !ReferenceEquals(state.Model,ship.Design))
        {
            state.Model=ship.Design;
            var hull=ship.Design.Hull;
            state.Small=!hull.Custom && DisplaySize(hull)<2;
            state.LongSide=Math.Max(DisplayWidth(hull),hull.Height)*Cell;
        }
        bool compact = CanCompact(view, zoom, state);
        if (state.Compact == compact) return;
        // Spread optional downgrades over four frames. Target, damage and zoom
        // changes that require the detailed artwork are always restored at once.
        if (compact && ((frame + (ulong)view.Ship!.Id) & 3u) != 0) return;
        state.Compact = compact;
        view.QueueRedraw();
        lamps?.QueueRedraw();
        live?.QueueRedraw();
        emit?.QueueRedraw();
    }

    public static bool CompactView(ShipView view) =>
        tiers.TryGetValue(view, out var state) && state.Compact;

    const float Cell = Units.PixelsPerUnit;
    static Rect2 FleetPart(ShipDesign d, PlacedPart p)
    {
        var r = p.Rect;
        return new Rect2(Units.ToPixels(d.CellToLocal(new(r.X, r.Y))), new Vector2(r.W, r.H) * Cell);
    }

    // The original colored roof plates, texture and silhouettes stay in place.
    // Substitute just the subpixel reactor grille and bridge highlights.
    public static bool FleetReactor(ShipView view, Vector2 c, float m, Color trim)
    {
        if (!CompactView(view)) return false;
        GridRuns.Fill(view,new Rect2(c - Vector2.One * (.28f * m), Vector2.One * (.56f * m)), trim);
        GridRuns.Fill(view,new Rect2(c - Vector2.One * (.23f * m), Vector2.One * (.46f * m)), new Color(.10f, .12f, .11f));
        GridRuns.Fill(view,new Rect2(c - Vector2.One * (.12f * m), Vector2.One * (.24f * m)), new Color(.60f, .76f, .44f));
        return true;
    }

    public static bool FleetBridge(ShipView view, Rect2 rect, Vector2 c, float m, Color trim)
    {
        if (!CompactView(view)) return false;
        var glass = new Rect2(c + new Vector2(.04f, -.31f) * m, new Vector2(.28f, .62f) * m);
        GridRuns.Fill(view,glass.Grow(1.5f), new Color(.07f, .07f, .09f));
        GridRuns.Fill(view,glass, new Color(.56f, .84f, .98f).Lerp(trim, .25f));
        return true;
    }

    public static bool FleetRoles(ShipView view, ShipDesign design)
    {
        if (!CompactView(view)) return false;
        // Preserve the yellow mining marker as four corners instead of a series
        // of tiny diagonal hazard strokes around every edge.
        for (int i = 0; i < design.Parts.Count; ++i)
        {
            var p = design.Parts[i];
            if (p.Def.Category != PartCategory.MiningLaser) continue;
            var r = FleetPart(design, p).Grow(1.5f);
            var edge = new Color(.95f, .76f, .23f);
            var size = new Vector2(4, 4);
            GridRuns.Fill(view,new(r.Position, size), edge);
            GridRuns.Fill(view,new(r.End - size, size), edge);
            GridRuns.Fill(view,new(r.Position.X, r.End.Y - 4, 4, 4), edge);
            GridRuns.Fill(view,new(r.End.X - 4, r.Position.Y, 4, 4), edge);
        }
        return true;
    }

    public static bool FleetLamps(ShipView view, CanvasItem layer)
    {
        if (!CompactView(view)) return false;
        // Red, green and white navigation lights share a single additive
        // rectangle batch. Window rows would occupy less than one pixel.
        var d = view.Ship!.Design;
        Vector2 origin = Units.ToPixels(d.CellToLocal(default));
        var size = new Vector2(DisplayWidth(d.Hull), d.Hull.Height) * Cell;
        var dot = Vector2.One * Math.Clamp(size.Y * .06f, 2f, 6f);
        var p = origin - dot * .5f;
        GridRuns.Fill(layer,new Rect2(p + new Vector2(size.X * .45f, 2), dot), new Color(1, .2f, .15f));
        GridRuns.Fill(layer,new Rect2(p + new Vector2(size.X * .45f, size.Y - 2), dot), new Color(.25f, 1, .4f));
        GridRuns.Fill(layer,new Rect2(p + new Vector2(2, size.Y * .5f), dot), new Color(1, 1, .95f));
        return true;
    }

    // Backwards traversal has already advanced the last element. This list
    // contains additive trails and sparks. Smoke is managed by SmokeFx.
    public static void Recycle<T>(List<T> pool, int index)
    {
        int last = pool.Count - 1;
        if (index != last) pool[index] = pool[last];
        pool.RemoveAt(last);
    }

    // At saturation, rotate overwrites across slots instead of shifting up to
    // 1,599 structs per emission. Expiry swaps mean this is not strict FIFO.
    public static void FleetSpawn<T>(List<T> pool, T value, int limit, ref int cursor)
    {
        if (limit <= 0) { pool.Clear(); cursor = 0; return; }
        if (pool.Count > limit)
        {
            pool.RemoveRange(0, pool.Count - limit);
            cursor = 0;
        }
        if (pool.Count < limit)
        {
            if (pool.Count == 0) cursor = 0;
            pool.Add(value);
            return;
        }
        if ((uint)cursor >= (uint)limit) cursor = 0;
        pool[cursor++] = value;
    }

    // Shared per-step drag coefficients; the two bases are constant, and
    // the exponent is dt * 60 for every particle in a ShipFx update.
    static float dragExponent = float.NaN, trailDrag, sparkDrag;
    public static float FleetDrag(float basis, float exponent)
    {
        if (exponent != dragExponent)
        {
            dragExponent = exponent;
            trailDrag = Mathf.Pow(.985f, exponent);
            sparkDrag = Mathf.Pow(.96f, exponent);
        }
        return basis == .985f ? trailDrag : basis == .96f ? sparkDrag : Mathf.Pow(basis, exponent);
    }

    public static byte[] BasePixels(Image image)
    {
        if (image.HasMipmaps()) image.ClearMipmaps();
        return image.GetData();
    }
}
