using System.Runtime.CompilerServices;
using Godot;
using Uzay.Game;

namespace SpaceNext;

// One transient stream per additive underlay. No child nodes, extra viewport,
// gameplay clock or separate lifetime. The queue is fed by ShipFx.DrawKind.
public sealed class TrailBatch
{
    public const int Threshold = 80;
    internal const int Stride = 12;
    readonly float[] data = new float[ShipFx.Max * Stride];
    readonly QuadMesh quad;
    readonly MultiMesh stream;
    readonly CanvasItem layer;
    Rect2 bounds;
    bool cull, announced;
    int used;

    internal TrailBatch(CanvasItem layer)
    {
        this.layer = layer;
        quad = new QuadMesh { Size = Vector2.One };
        stream = new MultiMesh {
            TransformFormat = MultiMesh.TransformFormatEnum.Transform2D,
            UseColors = true,
            Mesh = quad,
            InstanceCount = ShipFx.Max,
            VisibleInstanceCount = 0
        };
        layer.TreeExiting += Release;
    }

    void Release()
    {
        layer.TreeExiting -= Release;
        Hooks.DropTrails(layer);
        stream.Dispose();
        quad.Dispose();
    }

    internal void Begin()
    {
        used = 0;
        var view = layer.GetViewportRect();
        var transform = layer.GetGlobalTransformWithCanvas();
        cull = view.HasArea() && transform.IsFinite() && MathF.Abs(transform.Determinant()) > .000001f;
        if (cull) {
            bounds = transform.AffineInverse() * view.Grow(4);
            cull = bounds.HasArea() && bounds.IsFinite();
        }
    }

    // Godot 4 Transform2D rows: xx, yx, unused, ox, xy, yy, unused, oy, r, g, b, a.
    // All instances use a centered unit quad. The four constant zeros are never
    // overwritten. Size, center and tint are computed in the original loop.
    public static void Pack(float[] output, int offset, Vector2 center, float radius, Color tint)
    {
        output[offset] = output[offset + 5] = radius * 2f;
        output[offset + 3] = center.X;
        output[offset + 7] = center.Y;
        output[offset + 8] = tint.R;
        output[offset + 9] = tint.G;
        output[offset + 10] = tint.B;
        output[offset + 11] = tint.A;
    }

    internal void Append(Vector2 center, float radius, Color tint)
    {
        if (cull && (center.X + radius < bounds.Position.X || center.Y + radius < bounds.Position.Y ||
                     center.X - radius > bounds.End.X || center.Y - radius > bounds.End.Y)) return;
        Pack(data, used * Stride, center, radius, tint);
        ++used;
    }

    internal void Flush()
    {
        // QueueRedraw already cleared the previous command list, including
        // the previous stream draw. A fully culled batch leaves it empty.
        if (used == 0) return;
        stream.Buffer = data;
        stream.VisibleInstanceCount = used;
        layer.DrawMultimesh(stream, GridArt.Get("pulse"));
        if (!announced) {
            announced = true;
            if (Hooks.Args().Contains("--perf-log"))
                GD.Print($"[TrailBatch] visible={used} capacity={ShipFx.Max}");
        }
    }
}

public static partial class Hooks
{
    static readonly ConditionalWeakTable<CanvasItem, TrailBatch> trails = new();
    static bool? batchTrails;
    internal static void DropTrails(CanvasItem layer) => trails.Remove(layer);

    public static TrailBatch? BeginTrails(ShipFx owner, CanvasItem layer, int kind)
    {
        // Small queues (or other layers) stay on the original path. No
        // buffer creation or per-instance native uploads for sparse scenes.
        if (kind != 0 || owner.Count < TrailBatch.Threshold || owner.Count > ShipFx.Max) return null;
        batchTrails ??= HasDisplay() && !Args().Contains("--no-trail-batch");
        if (batchTrails != true) return null;
        var batch = trails.GetValue(layer, static l => new TrailBatch(l));
        batch.Begin();
        return batch;
    }

    public static void QueueTrail(CanvasItem layer, Vector2 center, float radius, Color tint,
                                  Texture2D? texture, TrailBatch? batch)
    {
        if (batch == null || texture != null)
            FitGrid(layer, texture ?? GridTexture("pulse"), Square196(center,radius*2), tint);
        else
            batch.Append(center, radius, tint);
    }

    public static void EndTrails(TrailBatch? batch) => batch?.Flush();
}
