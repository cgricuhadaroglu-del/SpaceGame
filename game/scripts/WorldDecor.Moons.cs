using System;
using System.Collections.Generic;
using Godot;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>
/// Aylar (kullanıcı 14.12): gezegenin ekvator düzleminde (halka ile aynı eğiklikte) eliptik yörünge, Kepler'e göre yavaş tur,
/// gelgit kilidi (hep aynı yüz gezegene bakar), yıldız yönüne göre gerçek gece/gündüz (moon_surface.gdshader),
/// yörüngenin arka yarısında gezegenin arkasından geçer, gezegenin gölgesine girince kararır (tutulma),
/// önden geçerken gezegen yüzüne gölgesini düşürür. Sayı/boyut/tür Uzay.Sim.World.Moons'tan (tohumdan, kayıtsız).
/// Her ay bir Sprite2D (havuz); arka yarıdakiler ShowBehindParent ile gezegen çiziminin altında kalır.
/// </summary>
public partial class WorldDecor
{
    private readonly List<Sprite2D> _moonPool = new();
    private int _moonUsed, _moonSys = -1, _moonSeed;
    private List<Moon>[] _moonLists = Array.Empty<List<Moon>>();
    private bool[] _moonRing = Array.Empty<bool>();
    private Color _moonLight = Colors.White;
    private Vector2 _moonStar;
    private Shader? _moonShader;
    private int _moonBudget;

    private void MoonsBegin(StarSystem sys, Vector2 starPx, Color starCol)
    {
        _moonUsed = 0;
        _moonBudget = 3;
        _moonStar = starPx;
        _moonLight = new Color(1f, 0.98f, 0.95f).Lerp(starCol.Lightened(0.3f), 0.3f);
        int seed = _sim!.Galaxy.Seed;
        if (_moonSys == sys.Id && _moonSeed == seed && _moonLists.Length == sys.Planets.Count) return;
        _moonSys = sys.Id; _moonSeed = seed;
        _moonLists = new List<Moon>[sys.Planets.Count];
        _moonRing = new bool[sys.Planets.Count];
        for (int i = 0; i < sys.Planets.Count; i++)
        {
            _moonLists[i] = Moons.For(seed, sys, i);
            _moonRing[i] = Celestials.PlanetLook(seed, sys.Id, i, sys.Planets[i].Type).Ring;
        }
    }

    private void MoonsEnd()
    {
        for (int i = _moonUsed; i < _moonPool.Count; i++) _moonPool[i].Visible = false;
    }

    private float MoonFlat(int index, float ringTilt) => _moonRing[index] ? ringTilt : 0.58f + 0.08f * (index % 3);

    /// <summary>Yörüngenin bir yarısı (arka ya da ön): yörünge izi ve o yarıdaki aylar.</summary>
    private void DrawMoons(int index, Vector2 pos, float r, Vector2 toStar, float ringRot, float ringTilt, bool back)
    {
        if (index < 0 || index >= _moonLists.Length) return;
        var list = _moonLists[index];
        if (list.Count == 0) return;
        float flat = MoonFlat(index, ringTilt);
        double time = Time.GetTicksMsec() / 1000.0;
        foreach (var m in list)
        {
            float A = m.Orbit * U, rot = ringRot + m.Tilt;
            // yörünge izi: arka yarı daha soluk
            DrawSetTransform(pos, rot, new Vector2(1f, flat));
            DrawArc(Vector2.Zero, A, back ? Mathf.Pi : 0f, back ? Mathf.Tau : Mathf.Pi, 64, new Color(1f, 1f, 1f, back ? 0.035f : 0.06f), 1.5f, true);
            DrawSetTransform(Vector2.Zero, 0, Vector2.One);

            float a = Moons.Angle(m, time);
            bool isBack = Mathf.Sin(a) < 0f;
            if (isBack != back) continue;
            var mp = pos + new Vector2(Mathf.Cos(a) * A, Mathf.Sin(a) * A * flat).Rotated(rot);
            float mr = m.Radius * U;
            // ön yarıda hafif büyür, arkada küçülür (derinlik)
            mr *= 1f + 0.06f * Mathf.Sin(a) * (1f - flat);
            int size = mr > 36f ? 256 : mr > 16f ? 128 : 64;
            var tex = MoonArt.Get(m, size, ref _moonBudget);
            if (tex is null) continue;

            var lightDir = (_moonStar - mp).Normalized();
            // tutulma: gezegenin yıldıza ters yanındaki gölge şeridinde
            var v = mp - pos; var sd = -toStar;
            float along = v.Dot(sd), ecl = 0f;
            if (along > 0f) ecl = 0.93f * (1f - Mathf.SmoothStep(r * 0.78f, r * 1.06f, (v - sd * along).Length()));
            // gölge geçişi: öndeki ay gezegen diskinin üstündeyse yüzeye gölge düşer
            if (!back)
            {
                var sp = mp - lightDir * mr * 1.7f;
                float dd = sp.DistanceTo(pos);
                if (dd < r - mr * 0.4f)
                    Glow.Disc(this, sp, mr * 1.15f, new Color(0f, 0f, 0.02f, 0.6f * (1f - Mathf.SmoothStep(r * 0.7f, r, dd))), Glow.Hot);
            }
            Place(m, tex, mp, mr, (pos - mp).Angle(), lightDir, ecl, back, size, (float)time);
        }
    }

    private void Place(Moon m, MoonArt.Tex tex, Vector2 mp, float mr, float faceAngle, Vector2 lightDir, float ecl, bool back, int size, float time)
    {
        if (_moonUsed >= _moonPool.Count)
        {
            _moonShader ??= GD.Load<Shader>("res://shaders/moon_surface.gdshader");
            var s = new Sprite2D { Material = new ShaderMaterial { Shader = _moonShader }, TextureFilter = TextureFilterEnum.LinearWithMipmaps };
            AddChild(s);
            _moonPool.Add(s);
        }
        var sp = _moonPool[_moonUsed++];
        sp.Visible = true;
        sp.ShowBehindParent = back;
        sp.Texture = tex.Albedo;
        sp.Position = mp;
        sp.Rotation = faceAngle;                    // gelgit kilidi: dokunun +X yüzü hep gezegene bakar
        sp.Scale = Vector2.One * (mr * 2f / size);
        var mat = (ShaderMaterial)sp.Material;
        mat.SetShaderParameter("normal_tex", tex.Normal);
        mat.SetShaderParameter("light_dir", lightDir.Rotated(-faceAngle));
        mat.SetShaderParameter("light_col", _moonLight);
        mat.SetShaderParameter("eclipse", ecl);
        bool ice = m.Kind == "ice";
        mat.SetShaderParameter("lambert_mix", ice ? 0.75f : m.Kind == "volcanic" ? 0.45f : 0.15f);
        mat.SetShaderParameter("spec", ice ? 0.22f : 0f);
        mat.SetShaderParameter("emit_amt", tex.Hot ? 0.85f + 0.25f * Mathf.Sin(time * 1.3f + m.Seed % 7) : 0f);
        // büyük buzlu aylardan bazılarının ince turuncu pusu olur (Titan)
        bool hazy = ice && m.Radius > 1.4f && m.Seed % 3 == 0;
        mat.SetShaderParameter("haze", hazy ? 0.9f : m.Kind == "volcanic" ? 0.25f : 0f);
        mat.SetShaderParameter("haze_col", hazy ? new Color(0.95f, 0.68f, 0.38f) : new Color(1f, 0.85f, 0.5f));
    }

    private static ImageTexture? _planetNight;
    private Texture2D? _nightEmit;
    private bool _realSurface;
    private float _nightEmitAngle;

    /// <summary>
    /// Gezegenin gece yüzü (14.12 gerçekçilik): küre normaline göre ışık; gölge sınırı yumuşak (atmosfer), aydınlık yüzde kenara
    /// doğru hafif kararma. Eski düz gölge lekesinin yerine. Doku bir kez üretilir (+X yıldıza), yıldız yönüne döndürülür.
    /// </summary>
    private void PlanetNight(Vector2 pos, float r, Vector2 toStar, Color pc)
    {
        if (_planetNight is null)
        {
            const int S = 256;
            var px = new byte[S * S * 4];
            var L = new Vector3(1f, 0f, 0.28f).Normalized();
            for (int j = 0; j < S; j++)
                for (int i = 0; i < S; i++)
                {
                    float x = (i + 0.5f) / S * 2f - 1f, y = (j + 0.5f) / S * 2f - 1f;
                    float rr = Mathf.Sqrt(x * x + y * y);
                    float mask = Mathf.Clamp((1f - rr) * S * 0.5f + 0.5f, 0f, 1f);
                    if (mask <= 0f) continue;
                    var n = new Vector3(x, y, Mathf.Sqrt(Mathf.Max(0f, 1f - rr * rr)));
                    float d = n.Dot(L);
                    float night = 1f - Mathf.SmoothStep(-0.1f, 0.3f, d);
                    float limb = Mathf.Pow(1f - n.Z, 2.5f) * 0.35f;
                    float a = Mathf.Clamp(night * 0.9f + limb * (1f - night), 0f, 0.93f) * mask;
                    int k = (j * S + i) * 4;
                    px[k] = 0; px[k + 1] = 1; px[k + 2] = 4; px[k + 3] = (byte)(a * 255);
                }
            _planetNight = ImageTexture.CreateFromImage(Image.CreateFromData(S, S, false, Image.Format.Rgba8, px));
        }
        DrawSetTransform(pos, toStar.Angle(), Vector2.One);
        DrawTextureRect(_planetNight, new Rect2(-r, -r, r * 2f, r * 2f), false);
        // lav ışıması gölgenin üstünde: gece yüzünde çatlaklar parlar
        if (_nightEmit is not null)
        {
            DrawSetTransform(pos, _nightEmitAngle, Vector2.One);
            DrawTextureRect(_nightEmit, new Rect2(-r, -r, r * 2f, r * 2f), false, new Color(1f, 1f, 1f, 0.75f + 0.15f * Mathf.Sin((float)Time.GetTicksMsec() / 900f)));
        }
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
        // gün doğumu çizgisinde ince atmosfer saçılması (gölgelendirici açıkken kenar saçılımı orada; bu yay kenardan taşıyordu)
        if (ShaderFx) return;
        DrawArc(pos, r * 1.01f, toStar.Angle() + 1.25f, toStar.Angle() + 1.9f, 12, new Color(pc.Lightened(0.5f), 0.12f), r * 0.03f, true);
        DrawArc(pos, r * 1.01f, toStar.Angle() - 1.9f, toStar.Angle() - 1.25f, 12, new Color(pc.Lightened(0.5f), 0.12f), r * 0.03f, true);
    }
}
