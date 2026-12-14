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

    public int ZoomIndex { get; private set; } = 1;
    /// <summary>Gemi boyutu ölçeği (görev 119): büyük gemide &gt; 1 (uzaklaşır), minik gemide &lt; 1.</summary>
    public float SizeScale { get; set; } = 1f;
    private float TargetZoom => ZoomLevels[ZoomIndex] / Mathf.Max(0.1f, SizeScale);

    private Vector2 _lookOffset;
    private float _trauma;

    /// <summary>Sarsıntı ekle (0..1).</summary>
    public void Shake(float amount) => _trauma = Mathf.Min(1f, _trauma + amount);

    /// <summary>Film kaydı (bulut): kamerayı verilen noktaya ve yakınlığa doğrudan koyar.</summary>
    public void Set(Vector2 pos, float zoom)
    {
        Zoom = new Vector2(zoom, zoom);
        Position = pos;
        Offset = Vector2.Zero;
    }

    public void StepZoom(int dir) => ZoomIndex = Mathf.Clamp(ZoomIndex + dir, 0, ZoomLevels.Length - 1);

    /// <summary>Fotoğraf modu: verilen noktada dur, yalnız yakınlık yumuşak değişir (ileri bakış ve sarsıntı yok).</summary>
    public void Hold(Vector2 pos, double delta)
    {
        float tz = 1f - Mathf.Exp(-ZoomSharpness * (float)delta);
        float z = Mathf.Lerp(Zoom.X, TargetZoom, tz);
        Zoom = new Vector2(z, z);
        Position = pos;
        Offset = Vector2.Zero;
    }

    /// <param name="target">Takip edilen nokta (piksel, dünya).</param>
    public void Follow(Vector2 target, double delta)
    {
        float t = 1f - Mathf.Exp(-FollowSharpness * (float)delta);
        float tz = 1f - Mathf.Exp(-ZoomSharpness * (float)delta);

        float z = Mathf.Lerp(Zoom.X, TargetZoom, tz);
        Zoom = new Vector2(z, z);

        // İleri bakış ekran pikselinde hesaplanır, dünya pikseline çevrilir.
        var vpSize = GetViewportRect().Size;
        var mouseFromCenter = GetViewport().GetMousePosition() - vpSize / 2f;
        var wanted = (mouseFromCenter * LookAhead).LimitLength(MaxLookAhead) / z;
        _lookOffset = _lookOffset.Lerp(wanted, t);

        Position = target + _lookOffset; // izleme anlık; yumuşaklığı ileri bakış verir
        // sarsıntı (karar 240, 428): hafif, hızla söner; ayarlardan kapatılabilir
        _trauma = Mathf.Max(0, _trauma - (float)delta * 1.6f);
        float k = _trauma * _trauma * 14f;
        Offset = Settings.ScreenShake && k > 0.01f
            ? new Vector2((float)GD.RandRange(-1, 1), (float)GD.RandRange(-1, 1)) * k
            : Vector2.Zero;
    }
}
