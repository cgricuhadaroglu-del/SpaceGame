using System.Collections.Generic;
using Godot;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>
/// Gerçekçi maden asteroitleri (kullanıcı 14.12). Her asteroit bir Sprite2D (havuz) + moon_surface.gdshader:
/// AsteroidArt dokusu (16 biçim × maden türü; kimlikten seçilir, aynı tarla içinde ayna/ölçek/yön ile çeşitlenir),
/// yıldız yönünden ışık, kendi ekseninde yavaş dönüş, cevher damarı/kristal parıltısı (maden rengi, nabız atar).
/// Kazıldıkça küçülme eskisi gibi Amount/StartAmount'tan gelir.
/// </summary>
public partial class WorldDecor
{
    private readonly List<Sprite2D> _rockPool = new();
    private int _rockUsed, _rockBudget;
    private Vector2 _rockStar;

    private void AsteroidsBegin()
    {
        _rockUsed = 0;
        _rockBudget = 6;
        _rockStar = Units.ToPixels(_sim!.CurrentSystem.StarPosition);
    }

    private void AsteroidsEnd()
    {
        for (int i = _rockUsed; i < _rockPool.Count; i++) _rockPool[i].Visible = false;
    }

    private bool DrawRealAsteroid(Asteroid a, float r, Vector2 center, Color ore)
    {
        int size = r > 24f ? 128 : 64;
        var tex = AsteroidArt.Get(a.Id, a.Good, ore, size, ref _rockBudget);
        if (tex is null) return false;
        if (_rockUsed >= _rockPool.Count)
        {
            _moonShader ??= GD.Load<Shader>("res://shaders/moon_surface.gdshader");
            var s = new Sprite2D { Material = new ShaderMaterial { Shader = _moonShader }, TextureFilter = TextureFilterEnum.LinearWithMipmaps };
            AddChild(s);
            _rockPool.Add(s);
        }
        var sp = _rockPool[_rockUsed++];
        uint h = unchecked((uint)a.Id * 2246822519u + 374761393u);
        float spin = (0.02f + (h >> 8) % 100 / 100f * 0.08f) * ((h & 1) == 0 ? 1f : -1f);
        float t = Time.GetTicksMsec() / 1000f;
        float rot = (h >> 16) % 628 / 100f + t * spin;
        bool flip = (h & 2) != 0;
        sp.Visible = true;
        sp.Texture = tex.Albedo;
        sp.Position = center;
        sp.Rotation = rot;
        float sc = r * 2f / 0.86f / tex.Albedo.GetWidth();   // doku boyutu üretim yoluna göre değişebilir (Blender kayası 128/256)
        sp.Scale = new Vector2(flip ? -sc : sc, sc);
        var light = (_rockStar - center).Normalized().Rotated(-rot);
        if (flip) light.X = -light.X;
        var mat = (ShaderMaterial)sp.Material;
        mat.SetShaderParameter("normal_tex", tex.Normal);
        mat.SetShaderParameter("light_dir", light);
        mat.SetShaderParameter("light_col", _moonLight);
        mat.SetShaderParameter("eclipse", 0f);
        mat.SetShaderParameter("lambert_mix", a.Good == "ice" ? 0.8f : 0.6f);
        mat.SetShaderParameter("spec", a.Good is "ice" or "crystal" ? 0.25f : 0.05f);
        mat.SetShaderParameter("sphere_term", 0f);
        mat.SetShaderParameter("ambient", 0.06f);
        mat.SetShaderParameter("haze", 0f);
        mat.SetShaderParameter("emit_col", ore.Lightened(0.2f));
        mat.SetShaderParameter("emit_amt", tex.Glow * (0.45f + 0.2f * Mathf.Sin(t * 1.7f + a.Id)));
        return true;
    }
}
