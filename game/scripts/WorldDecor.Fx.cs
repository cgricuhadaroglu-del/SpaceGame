using System.Collections.Generic;
using Godot;

namespace Uzay.Game;

/// <summary>
/// 14.12 görsel tur (madde 11): shader dörtgenleri havuzu. Gezegen atmosferi (yıldıza bakan saçılma hilali), kapı girdabı ve
/// oyun içi bulutsu bölgesi tek tek ShaderMaterial'lı dörtgenle çizilir. Kare başında sayaç sıfırlanır, kullanılmayanlar gizlenir.
/// Kalite Düşük'te hiçbiri çizilmez, eski çizim yolları devrede kalır.
/// </summary>
public partial class WorldDecor
{
    private sealed partial class FxQuad : Node2D
    {
        public override void _Draw() => DrawRect(new Rect2(-1, -1, 2, 2), Colors.White);
    }

    private readonly Dictionary<string, List<FxQuad>> _quads = new();
    private readonly Dictionary<string, int> _quadUsed = new();
    private static readonly Dictionary<string, Shader> _quadShaders = new();

    public static bool ShaderFx => Gfx.Q >= 1;

    /// <summary>Kare başı: önceki karede kullanılmayanları gizler, sayaçları sıfırlar (kaybolan dörtgen en çok bir kare gecikir).</summary>
    private void QuadsBegin() { QuadsEnd(); foreach (var k in _quadUsed.Keys) _quadUsedTmp.Add(k); foreach (var k in _quadUsedTmp) _quadUsed[k] = 0; _quadUsedTmp.Clear(); }
    private readonly List<string> _quadUsedTmp = new();

    private void QuadsEnd()
    {
        foreach (var (k, list) in _quads)
        {
            int used = _quadUsed.GetValueOrDefault(k);
            for (int i = used; i < list.Count; i++) list[i].Visible = false;
        }
    }

    /// <summary>Merkez ve yarı boyuyla (dünya pikseli) bir shader dörtgeni döndürür; parametreler çağıranca atanır.</summary>
    private ShaderMaterial Quad(string shader, Vector2 center, float half, float rotation = 0f, int z = 0)
    {
        if (!_quads.TryGetValue(shader, out var list)) _quads[shader] = list = new List<FxQuad>();
        int used = _quadUsed.GetValueOrDefault(shader);
        if (used >= list.Count)
        {
            if (!_quadShaders.TryGetValue(shader, out var sh)) _quadShaders[shader] = sh = GD.Load<Shader>($"res://shaders/{shader}.gdshader");
            var q = new FxQuad { Material = new ShaderMaterial { Shader = sh } };
            AddChild(q);
            list.Add(q);
        }
        var node = list[used];
        _quadUsed[shader] = used + 1;
        node.Visible = true;
        node.Position = center;
        node.Rotation = rotation;
        node.Scale = new Vector2(half, half);
        node.ZIndex = z;
        return (ShaderMaterial)node.Material;
    }

    /// <summary>Atmosferli gezegen türleri ve renkleri; kayalık/ölü dünyada yok.</summary>
    private static Color? AtmosphereTint(string type, Color pc) => type switch
    {
        "terran" or "ocean" => new Color(0.45f, 0.72f, 1f),
        "gas" => pc.Lerp(new Color(1f, 0.92f, 0.8f), 0.5f),
        "ice" => new Color(0.7f, 0.9f, 1f),
        "lava" => new Color(1f, 0.45f, 0.2f),
        "toxic" => new Color(0.7f, 1f, 0.4f),
        "desert" => new Color(1f, 0.8f, 0.55f),
        "barren" or "rock" or "dead" => null,
        _ => pc.Lightened(0.3f),
    };

    private void Atmosphere(Vector2 pos, float r, Vector2 toStar, string type, Color pc)
    {
        if (!ShaderFx || AtmosphereTint(type, pc) is not { } tint) return;
        const float k = 1.35f;
        var m = Quad("atmosphere", pos, r * k);
        m.SetShaderParameter("light_dir", toStar);
        m.SetShaderParameter("tint", tint);
        m.SetShaderParameter("quad_k", k);
        m.SetShaderParameter("thickness", type == "gas" ? 0.16f : type is "ocean" or "terran" ? 0.075f : 0.1f);
        m.SetShaderParameter("strength", type switch { "gas" => 0.45f, "desert" => 0.35f, "lava" => 0.5f, "ocean" => 0.4f, "ice" => 0.5f, _ => 1.1f });
    }

    private void GateVortex(Vector2 c, float r, Color col, float power, float spin)
    {
        var m = Quad("gate_vortex", c, r * 0.92f);
        m.SetShaderParameter("tint", col);
        m.SetShaderParameter("power", power);
        m.SetShaderParameter("spin", spin);
    }

    private void NebulaZone(Vector2 c, float r, Color a, Color b, int seed)
    {
        var m = Quad("nebula_bg", c, r * 1.15f, 0f, -1);
        m.SetShaderParameter("local_disc", true);
        m.SetShaderParameter("world_center", c);
        m.SetShaderParameter("radius_px", r * 1.15f);
        m.SetShaderParameter("col_a", a);
        m.SetShaderParameter("col_b", b);
        m.SetShaderParameter("seed", (float)(seed % 97));
        m.SetShaderParameter("scale", 0.004f);
        m.SetShaderParameter("density", 0.75f);
        m.SetShaderParameter("brightness", 0.55f);
        m.SetShaderParameter("octaves", Gfx.Q >= 2 ? 5 : 4);
    }
    /// <summary>14.12 atlama: kapı yüklenirken halka alevlenir, ışık kolları içe çöker, enerji zerreleri merkeze akar;
    /// varışta halka dışa doğru dalga verir.</summary>
    private void DrawGateSurge(Vector2 c, float r, float ch, float pu, float t)
    {
        var hot = new Color(0.65f, 0.95f, 1f);
        if (ch > 0)
        {
            // halka alevi + içe çöken halkalar
            Glow.Shock(this, c, r * (1.5f - 0.2f * ch), Gfx.Hot(new Color(hot, 0.5f * ch), 1.5f + ch));
            for (int k = 0; k < 4; k++)
            {
                float u = 1f - Mathf.PosMod(t * (1.2f + 2f * ch) + k * 0.25f, 1f);
                DrawArc(c, r * (0.2f + 1.4f * u), 0, Mathf.Tau, 64, Gfx.Hot(new Color(hot, ch * (1 - u) * 0.8f), 2f), 2f + 3f * ch, true);
            }
            // enerji zerreleri: dışarıdan spiral çizerek merkeze
            int n = 18 + (int)(30 * ch * Gfx.Particles);
            for (int k = 0; k < n; k++)
            {
                float u = Mathf.PosMod(t * (0.6f + 1.8f * ch) + k * 0.137f, 1f);
                float rr = r * 2.2f * (1 - u);
                var p = c + Vector2.FromAngle(k * 2.39f + u * 3f) * rr;
                var p2 = c + Vector2.FromAngle(k * 2.39f + (u - 0.04f) * 3f) * (rr + r * 0.12f);
                DrawLine(p2, p, Gfx.Hot(new Color(hot, u * ch), 2.2f), 1.5f + u * 1.5f);
            }
            Glow.Disc(this, c, r * (0.35f + 0.6f * ch * ch), Gfx.Hot(new Color(1f, 1f, 1f, 0.7f * ch), 2.5f), Glow.Hot);
        }
        if (pu > 0)
        {
            // varış: dışa yayılan çift halka + sönen merkez
            float u = 1 - pu;
            DrawArc(c, r * (1f + 2.2f * u), 0, Mathf.Tau, 96, Gfx.Hot(new Color(hot, pu * 0.9f), 2.5f), 3f + 6f * pu, true);
            DrawArc(c, r * (1f + 1.3f * u), 0, Mathf.Tau, 96, Gfx.Hot(new Color(1f, 1f, 1f, pu * 0.6f), 2f), 2f, true);
            Glow.Disc(this, c, r * (0.8f + u), Gfx.Hot(new Color(hot, 0.5f * pu), 2f), Glow.Hot);
        }
    }
    private static readonly float _wxFast = System.Linq.Enumerable.FirstOrDefault(OS.GetCmdlineUserArgs(), a => a.StartsWith("--planet-fast=")) is { } pf
        ? float.Parse(pf["--planet-fast=".Length..], System.Globalization.CultureInfo.InvariantCulture) : 1f;
    private float _wxAxis; private int _wxSeed; private float _wxRingTilt, _wxRingRot;

    /// <summary>14.12 eleştiri 3: gezegen hava katmanı (planet_weather.gdshader). Yakın zumda daha çok ayrıntı (oktav), uzakta sade.</summary>
    private void PlanetClouds(Vector2 pos, float r, Vector2 toStar, Color pc, string type, int index, float t)
    {
        if (!View.Grow(r * 1.2f).HasPoint(pos)) return;
        int kind = type switch { "ice" => 1, "gas" => 2, "lava" => 4, "desert" => 5, "rock" => 6, _ => 3 };
        float screenR = r * (GetViewport()?.GetCamera2D()?.Zoom.X ?? 1f);
        if (screenR < 6f) return;
        const float k = 1.06f;
        var m = Quad("planet_weather", pos, r * k);
        m.SetShaderParameter("quad_k", k);
        m.SetShaderParameter("light_dir", toStar);
        m.SetShaderParameter("kind", kind);
        m.SetShaderParameter("seed", (float)(_wxSeed % 97) * 0.37f);
        // dönüş: küçük gezegen daha hızlı görünür; tek/çift dizinde yön değişir
        m.SetShaderParameter("spin", (kind == 2 ? 0.035f : 0.018f) * (index % 2 == 0 ? 1f : -1f));
        m.SetShaderParameter("axis_rot", _wxAxis);
        m.SetShaderParameter("cloud_col", kind switch { 2 => pc.Lightened(0.12f), 5 => new Color(0.95f, 0.88f, 0.75f), 1 => new Color(0.9f, 0.96f, 1f), _ => new Color(1f, 1f, 1f) });
        m.SetShaderParameter("aurora_col", kind == 2 ? new Color(0.45f, 0.7f, 1f) : new Color(0.3f, 1f, 0.6f));
        m.SetShaderParameter("cover", kind switch { 1 => 0.34f, 2 => 0.55f, 4 => 0.6f, 5 => 0.3f, _ => 0.46f });
        m.SetShaderParameter("octaves", screenR < 60f ? 3 : screenR < 180f ? 5 : Gfx.Q >= 2 ? 7 : 5);
        m.SetShaderParameter("storms", kind is 3 or 2 ? 1f : kind == 5 ? 0.6f : 0.3f);
        m.SetShaderParameter("lightning", kind is 3 or 2 or 4 ? 1f : 0f);
        if (kind == 6) m.SetShaderParameter("storms", 0f);
        m.SetShaderParameter("aurora", kind is 1 or 3 ? 1f : 0f);
        m.SetShaderParameter("hdr", Gfx.Bloom ? 1.6f : 1f);
        m.SetShaderParameter("base_col", pc);
        m.SetShaderParameter("time_mul", _wxFast);
        m.SetShaderParameter("cities", kind == 3 && _wxSeed % 5 < 3 ? 1f : 0f);
        m.SetShaderParameter("flora", kind == 3 && _wxSeed % 7 == 0 ? 1f : 0f);
        m.SetShaderParameter("ring_tilt", _wxRingTilt);
        m.SetShaderParameter("ring_rot", _wxRingRot);
        m.SetShaderParameter("detail", Gfx.Q >= 2 && screenR > 70f ? (screenR > 230f ? 2f : 1f) : 0f);
        // Blender dokusu (14.12): varsa yüzey dokudan; yoksa gölgelendiricinin prosedürel yüzeyi (eski yol)
        var bt = PlanetTex.Get(type, _wxSeed, ref _moonBudget);
        m.SetShaderParameter("use_tex", bt is null ? 0f : 1f);
        if (bt is not null)
        {
            m.SetShaderParameter("surf_tex", bt.Albedo);
            m.SetShaderParameter("surf_nrm", bt.Normal);
            m.SetShaderParameter("has_emit", bt.Emit is null ? 0f : 1f);
            if (bt.Emit is not null) m.SetShaderParameter("surf_emit", bt.Emit);
            m.SetShaderParameter("tex_lod", Mathf.Clamp(Mathf.Log(bt.Albedo.GetWidth() / Mathf.Tau / screenR) / Mathf.Log(2f), 0f, 6f));
        }
    }
}
