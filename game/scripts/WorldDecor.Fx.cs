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
        m.SetShaderParameter("thickness", type == "gas" ? 0.16f : 0.1f);
        m.SetShaderParameter("strength", type == "gas" ? 0.9f : 1.2f);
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
}
