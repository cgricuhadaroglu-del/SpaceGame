using Godot;

namespace Uzay.Game;

/// <summary>
/// Katmanlı kamera: fare tekerleğiyle 4 yakınlık katmanı arasında yumuşak geçiş,
/// gemiyi izleme ve fareye doğru hafif ileri bakış.
/// </summary>
public partial class CameraRig : Camera2D
{
    public static readonly float[] ZoomLevels = { 1.6f, 1.0f, 0.6f, 0.3f };
    public static readonly string[] ZoomKeys = { "ZOOM_NEAR", "ZOOM_MID", "ZOOM_FAR", "ZOOM_TACTICAL" };

    [Export] public float LookAhead = 0.18f;      // fareye doğru kayma oranı
    [Export] public float MaxLookAhead = 260f;    // piksel (ekran)
    [Export] public float FollowSharpness = 10f;  // büyük = sıkı takip
    [Export] public float ZoomSharpness = 8f;

    /// <summary>
    /// 14.12 yumuşak zum: yakınlık artık sürekli. Tekerlek hedefi çarpanla iter, gerçek zum hedefe log uzayında kritik sönümlü yayla
    /// (ivmelenip yavaşlayarak) gider. ZoomIndex yalnız kademeye bağlı kurallar için hedefe en yakın kademedir (histerezisli).
    /// </summary>
    public int ZoomIndex { get; private set; } = 1;
    /// <summary>Gemi boyutu ölçeği (görev 119): büyük gemide &gt; 1 (uzaklaşır), minik gemide &lt; 1.</summary>
    public float SizeScale { get; set; } = 1f;
    public const float MaxZoom = 1.9f, MinZoom = 0.24f, WheelStep = 1.16f;
    /// <summary>14.12 gezegen yakın planı: gezegenin yanındayken yakınlaşma sınırı büyür (Main her kare atar); uzaklaşınca hedef yumuşakça geri iner.</summary>
    public float CloseLimit { get; set; } = MaxZoom;
    private float _goal = 1f;                       // hedef yakınlık (SizeScale öncesi)
    private float _lz, _lv; private bool _init;     // log zum ve hızı
    private Vector2 _anchor; private float _anchorHold; private Vector2 _anchorMouse;
    private float TargetZoom => _goal / Mathf.Max(0.1f, SizeScale);

    /// <summary>Sürekli kademe (0 yakın .. 3 taktik), gerçek zumdan: geçişleri çapraz soldurmak için.</summary>
    public float TierF
    {
        get
        {
            float z = Zoom.X * Mathf.Max(0.1f, SizeScale);
            for (int i = 0; i < ZoomLevels.Length - 1; i++)
                if (z >= ZoomLevels[i + 1])
                    return i + Mathf.Clamp(Mathf.Log(ZoomLevels[i] / z) / Mathf.Log(ZoomLevels[i] / ZoomLevels[i + 1]), 0f, 1f);
            return ZoomLevels.Length - 1;
        }
    }
    /// <summary>Kademe eşiğinde yumuşak açılma: tier, at-0.5'te 0, at'te 1.</summary>
    public static float FadeIn(float tier, float at) => Mathf.SmoothStep(at - 0.55f, at - 0.05f, tier);

    private void Retier()
    {
        int best = ZoomIndex; float bd = Mathf.Abs(Mathf.Log(_goal / ZoomLevels[ZoomIndex])) - 0.06f;
        for (int i = 0; i < ZoomLevels.Length; i++)
        {
            float d = Mathf.Abs(Mathf.Log(_goal / ZoomLevels[i]));
            if (d < bd) { bd = d; best = i; }
        }
        ZoomIndex = best;
    }

    /// <summary>Tekerlek/tuş: steps kadar çentik (eksi = yaklaş). mouse verilirse imlecin altındaki nokta yerinde kalır.</summary>
    public void Nudge(float steps, Vector2? mouse = null)
    {
        _goal = Mathf.Clamp(_goal * Mathf.Pow(WheelStep, -steps), MinZoom, Mathf.Max(MaxZoom, CloseLimit));
        Retier();
        if (mouse is { } m) { _anchorMouse = m - GetViewportRect().Size / 2f; _anchorHold = 0.6f; }
    }

    /// <summary>Kısa zum vuruşu (atlama girişi): yay hedefe geri getirir.</summary>
    public void Punch(float factor) => _lz += Mathf.Log(factor);

    private float StepZoomSpring(float dt)
    {
        float goal = Mathf.Log(TargetZoom);
        if (!_init) { _lz = goal; _lv = 0; _init = true; }
        const float W = 9f;
        dt = Mathf.Min(dt, 0.05f);
        _lv += (W * W * (goal - _lz) - 2f * W * _lv) * dt;
        _lz += _lv * dt;
        return Mathf.Exp(_lz);
    }

    private Vector2 _lookOffset;
    private float _trauma;

    /// <summary>Sarsıntı ekle (0..1).</summary>
    public void Shake(float amount) => _trauma = Mathf.Min(1f, _trauma + amount);

    /// <summary>Film kaydı (bulut): kamerayı verilen noktaya ve yakınlığa doğrudan koyar.</summary>
    public void Set(Vector2 pos, float zoom)
    {
        Zoom = new Vector2(zoom, zoom); _lz = Mathf.Log(zoom); _lv = 0; _init = true;
        Position = pos;
        Offset = Vector2.Zero;
    }

    /// <summary>Kademe atla (demolar, kısayol): hedef o kademenin yakınlığına oturur, geçiş yine yumuşak.</summary>
    /// <summary>Demo: hedef yakınlığı doğrudan ata (sınırlar içinde).</summary>
    public void Goal(float z) { _goal = Mathf.Clamp(z, MinZoom, Mathf.Max(MaxZoom, CloseLimit)); Retier(); }

    public void StepZoom(int dir) { ZoomIndex = Mathf.Clamp(ZoomIndex + dir, 0, ZoomLevels.Length - 1); _goal = ZoomLevels[ZoomIndex]; }

    /// <summary>Fotoğraf modu: verilen noktada dur, yalnız yakınlık yumuşak değişir (ileri bakış ve sarsıntı yok).</summary>
    public void Hold(Vector2 pos, double delta)
    {
        float z = StepZoomSpring((float)delta);
        Zoom = new Vector2(z, z);
        Position = pos;
        Offset = Vector2.Zero;
    }

    /// <param name="target">Takip edilen nokta (piksel, dünya).</param>
    public void Follow(Vector2 target, double delta)
    {
        float t = 1f - Mathf.Exp(-FollowSharpness * (float)delta);
        float zOld = Zoom.X;
        float lim = Mathf.Max(MaxZoom, CloseLimit);
        if (_goal > lim) _goal = Mathf.Max(lim, _goal * Mathf.Exp(-1.6f * (float)delta));
        float z = StepZoomSpring((float)delta);
        Zoom = new Vector2(z, z);
        // imleç altına zum: zum değişirken imlecin altındaki dünya noktası yerinde kalır; tekerlek durunca kamera gemiye yavaşça döner
        if (_anchorHold > 0f)
        {
            _anchorHold -= (float)delta;
            _anchor += _anchorMouse * (1f - LookAhead) * (1f / zOld - 1f / z);
        }
        else _anchor *= Mathf.Exp(-1.8f * (float)delta);
        _anchor = _anchor.LimitLength(0.26f * Mathf.Min(GetViewportRect().Size.X, GetViewportRect().Size.Y) / z);

        // İleri bakış ekran pikselinde hesaplanır, dünya pikseline çevrilir.
        var vpSize = GetViewportRect().Size;
        var mouseFromCenter = GetViewport().GetMousePosition() - vpSize / 2f;
        var wanted = (mouseFromCenter * LookAhead).LimitLength(MaxLookAhead) / z;
        _lookOffset = _lookOffset.Lerp(wanted, t);

        Position = target + _lookOffset + _anchor; // izleme anlık; yumuşaklığı ileri bakış verir
        // sarsıntı (karar 240, 428): hafif, hızla söner; ayarlardan kapatılabilir
        _trauma = Mathf.Max(0, _trauma - (float)delta * 1.6f);
        float k = _trauma * _trauma * 14f;
        Offset = Settings.ScreenShake && k > 0.01f
            ? new Vector2((float)GD.RandRange(-1, 1), (float)GD.RandRange(-1, 1)) * k
            : Vector2.Zero;
    }
}
