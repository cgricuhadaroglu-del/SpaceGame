using Godot;
using Uzay.Game;
using System.Runtime.CompilerServices;

namespace SpaceNext;

public static partial class Hooks
{
    // The three lossless WebP textures in this release have large regions
    // where all RGB channels are exactly zero, including pixels with alpha.
    // Each bit covers 128 x 128 texels expanded by four in each direction.
    // The original shader uses linear filtering without mipmaps. Explicit
    // LOD zero keeps sampling well-defined even in non-uniform branches.
    const string SkyCoverage = """
uniform bool use_coverage = false;
const int middle_rows[16] = {0,0,24,192,4224,4,772,0,96,18444,16396,49152,768,13072,4112,0};
const int near_rows[16] = {0,56,124,2108,60,184,128,30784,30720,30720,31500,30,30,30,524,0};
""";
    const string SkySamples = """
    vec3 cluster = vec3(0.0);
    vec2 far_px = stars.xy * 2048.0;
    if (!use_coverage || (far_px.x >= 992.0 && far_px.x <= 1010.0 && far_px.y >= 453.0 && far_px.y <= 484.0)) {
        cluster = add_sample(textureLod(bg_stars_0, stars.xy, 0.0))*twinkle.x;
    }
    ivec2 m = clamp(ivec2(stars.zw * 16.0), ivec2(0), ivec2(15));
    if (!use_coverage || (middle_rows[m.y] & (1 << m.x)) != 0) {
        cluster += add_sample(textureLod(bg_stars_1, stars.zw, 0.0))*twinkle.y;
    }
    ivec2 n = clamp(ivec2(base.zw * 16.0), ivec2(0), ivec2(15));
    if (!use_coverage || (near_rows[n.y] & (1 << n.x)) != 0) {
        cluster += add_sample(textureLod(bg_stars_2, base.zw, 0.0))*twinkle.z;
    }
""";

    sealed class CoverageState { public bool Active; }
    static readonly ConditionalWeakTable<Shader,CoverageState> coverageStates = new();

    public static Shader? SkyProgram(Shader? source)
    {
        if (!render || source == null || Args().Contains("--no-sky-cache") ||
            Args().Contains("--no-star-mask")) return source;
        var code = source.Code;
        int start = code.IndexOf("    vec3 cluster = add_sample(", StringComparison.Ordinal);
        int end = code.IndexOf("    COLOR = vec4(result+cluster", StringComparison.Ordinal);
        const string fragment = "void fragment(){";
        if (start < 0 || end <= start || !code.Contains(fragment)) return source;
        static bool Exact(string file, string expected)
        {
            string path = "res://.godot/imported/bg_stars_" + file + ".ctex";
            return Godot.FileAccess.FileExists(path) &&
                   string.Equals(Godot.FileAccess.GetMd5(path),expected,StringComparison.OrdinalIgnoreCase);
        }
        if (!Exact("0.webp-5bac8fff19bb5db7d1021d0ac46c545d", "6b8a4f3b181df140a6ee5e806dc6bfe2") ||
            !Exact("1.webp-2833cfa38779dfb2beabc6ab44a33cbb", "2830d2cc6eea8d369395b9085584946f") ||
            !Exact("2.webp-e8d1102f06ef5a752faec4ef9df77325", "d66a1f1d524922b17ecb7ec9d2b26d73"))
            return source;
        string updated = (code[..start] + SkySamples + "\n" + code[end..])
            .Replace(fragment, SkyCoverage + "\n" + fragment, StringComparison.Ordinal);
        var program = new Shader { Code = updated };
        coverageStates.Add(program, new CoverageState());
        return program;
    }

    static void UpdateCoverage(ShaderMaterial mat)
    {
        if (mat.Shader is not {} program || !coverageStates.TryGetValue(program, out var state)) return;
        bool on = automatic && Level >= 1;
        if (on == state.Active) return;
        state.Active = on;
        mat.SetShaderParameter("use_coverage",on);
        if (trace) GD.Print($"[SkyCoverage] active={on}");
    }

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
        UpdateCoverage(shader);
        // Preserve the existing star temperature and vary the two gas layers by system.
        // Mix in integer space. Large galaxy seeds lose the system number in a float.
        uint palette=unchecked((uint)owner.SystemSeed*2654435769u);
        float hue=(palette>>8)/16777216f;
        shader.SetShaderParameter("col_a",Color.FromHsv(hue,.72f,.59f).Lerp(owner.StarTint,.12f));
        shader.SetShaderParameter("col_b",Color.FromHsv((hue+.16f)%1,.66f,.84f));
        shader.SetShaderParameter("band_gain",.56f+.65f*hue);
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
            if (state.Screen != null) state.Screen.QueueFree();
            skies.Remove(owner);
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
