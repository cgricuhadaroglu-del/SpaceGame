using Godot;
using Uzay.Game;
using System.Runtime.CompilerServices;

namespace SpaceNext;

public static partial class Hooks
{
    // Cache only the additive galaxy/nebula/star shader, never ambient streaks,
    // the separate foreground or world geometry. Keep the live layer as fallback.
    sealed class SkyFrame
    {
        public SubViewport? Screen;
        public Vector2 Position, Extent;
        public Vector2I Pixels;
        public float Zoom, Time, PreviousTime;
        public int Seed, Index, Quality, Stable, Hits, Updates;
        public string? Mood;
        public Color Tint;
        public bool Shake, HDR;
        public int Submitted;
        public ShaderMaterial? Material;
    }
    static readonly ConditionalWeakTable<Background,SkyFrame> skies = new();

    // Called immediately after the regular CompositeSky uniform updates.
    public static void SkyLayer(Background owner, CanvasItem live, ShaderMaterial shader,
                                int index, Vector2 extent, float clock)
    {
        if (!render || !automatic || Level < 2 || Args().Contains("--no-sky-cache"))
        {
            if (skies.TryGetValue(owner, out var old)) {
                if (old.Screen != null) old.Screen.QueueFree();
                skies.Remove(owner);
            }
            live.Visible = true;
            return;
        }
        var state = skies.GetOrCreateValue(owner);
        var root = owner.GetViewport();
        var pixels = (Vector2I)root.GetTexture().GetSize();
        if (extent.X < 2 || extent.Y < 2 ||
            pixels.X < 2 || pixels.Y < 2 || (long)pixels.X*pixels.Y > 4194304)
        {
            live.Visible = true;
            return;
        }
        // In fast-forward or during a hitch the sky can change each frame.
        // Avoid the extra copy whenever reuse is unlikely to pay for itself.
        float step = clock - state.PreviousTime;
        state.PreviousTime = clock;
        bool steady = step >= 0 && step <= 1f/12f && state.Extent == extent && state.Pixels == pixels &&
                      state.Zoom == owner.CameraZoom && state.Seed == owner.SystemSeed &&
                      state.Index == index && state.Mood == owner.Mood && state.Tint == owner.StarTint &&
                      state.Shake == Settings.ScreenShake && state.Quality == Gfx.Q &&
                      state.HDR == root.UseHdr2D && ReferenceEquals(state.Material, shader) &&
                      (owner.CameraPosition-state.Position).LengthSquared() <= 1.44f &&
                      clock >= state.Time;
        if (!steady)
        {
            if (state.Screen != null && (state.Extent != extent || state.Pixels != pixels ||
                state.HDR != root.UseHdr2D || !ReferenceEquals(state.Material, shader)))
            {
                state.Screen.QueueFree();
                state.Screen = null;
            }
            state.Stable = 0;
            state.Position = owner.CameraPosition;
            state.Extent = extent;
            state.Pixels = pixels;
            state.Zoom = owner.CameraZoom;
            state.Seed = owner.SystemSeed;
            state.Index = index;
            state.Mood = owner.Mood;
            state.Tint = owner.StarTint;
            state.HDR = root.UseHdr2D;
            state.Shake = Settings.ScreenShake;
            state.Quality = Gfx.Q;
            state.Material = shader;
            state.Time = clock;
            live.Visible = true;
            return;
        }
        if (++state.Stable < 4) { live.Visible = true; return; }

        bool first = state.Screen == null;
        if (first)
        {
            var vp = new SubViewport {
                Name = "SkyBuffer", Size = pixels, World3D = new World3D(), Disable3D = true, TransparentBg = true,
                GuiDisableInput = true, UseHdr2D = state.HDR,
                RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled
            };
            owner.AddChild(vp);
            var quad = new ColorRect {
                Material = shader, Size = extent, Scale = (Vector2)pixels / extent,
                MouseFilter = Control.MouseFilterEnum.Ignore
            };
            vp.AddChild(quad);
            state.Screen = vp;
        }

        // Max camera deviation is 0.27 logical pixels in the nearest star
        // layer. Refresh slow drift/twinkle every 1/6 sim second, including 4x.
        var screen = state.Screen!;
        bool refresh = first || state.Stable == 4 || clock-state.Time >= 1f/6f;
        if (refresh)
        {
            screen.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
            state.Time = clock;
            state.Submitted = Engine.GetFramesDrawn();
            state.Updates++;
        }
        else state.Hits++;
        if (trace && (first || (state.Hits+state.Updates)%60 == 0))
            GD.Print($"[SkyCache] hits={state.Hits} refresh={state.Updates} pixels={pixels}");
        if (first) { live.Visible = true; return; }
        // Child viewports render before their parent. A skipped rendering
        // frame should not expose an unfinished texture. The scene property
        // may still report Once after the rendering server has drawn it.
        if (!refresh) {
            if (Engine.GetFramesDrawn() <= state.Submitted) { live.Visible = true; return; }
            if (screen.RenderTargetUpdateMode != SubViewport.UpdateMode.Disabled)
                screen.RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled;
        }
        live.Visible = false;
        owner.DrawTextureRect(screen.GetTexture(), new Rect2(Vector2.Zero, extent), false);
    }
}
