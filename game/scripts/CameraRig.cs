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

    private Vector2 _lookOffset;

    public void StepZoom(int dir) => ZoomIndex = Mathf.Clamp(ZoomIndex + dir, 0, ZoomLevels.Length - 1);

    /// <param name="target">Takip edilen nokta (piksel, dünya).</param>
    public void Follow(Vector2 target, double delta)
    {
        float t = 1f - Mathf.Exp(-FollowSharpness * (float)delta);
        float tz = 1f - Mathf.Exp(-ZoomSharpness * (float)delta);

        float z = Mathf.Lerp(Zoom.X, ZoomLevels[ZoomIndex], tz);
        Zoom = new Vector2(z, z);

        // İleri bakış ekran pikselinde hesaplanır, dünya pikseline çevrilir.
        var vpSize = GetViewportRect().Size;
        var mouseFromCenter = GetViewport().GetMousePosition() - vpSize / 2f;
        var wanted = (mouseFromCenter * LookAhead).LimitLength(MaxLookAhead) / z;
        _lookOffset = _lookOffset.Lerp(wanted, t);

        Position = target + _lookOffset; // izleme anlık; yumuşaklığı ileri bakış verir
    }
}
