using Godot;
using Uzay.Sim;
using Uzay.Sim.AI;

namespace Uzay.Game;

/// <summary>
/// Büyük savaş okunabilirliği (görev 116; kullanıcı: savaş büyük ölçekte eğlenceli olmalı). Savaş sürerken ya da uzak
/// yakınlıkta: her savaş gemisinin üstünde taraf renkli can çubuğu (kendi filon yeşil, devriye mavi, düşman kırmızı,
/// teslim olan sarı) ve odak ateşi açıkken filodan hedefe ince çizgiler. Uzak yakınlıkta çubuklar büyür.
/// </summary>
public partial class BattleOverlay : Node2D
{
    private Simulation? _sim;
    private float _alpha;
    private int _zoom;
    public Rect2 Cull { get; set; } = new(-1e6f, -1e6f, 2e6f, 2e6f);

    public override void _Ready() => ZIndex = 20;

    public void Sync(Simulation sim, float alpha, int zoomIndex)
    {
        _sim = sim; _alpha = alpha; _zoom = zoomIndex;
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_sim is not { } sim) return;
        // 8. tur ışınları: nokta savunma (1) kısa sarı çizgi, onarım (2) yeşil ışın
        foreach (var (from, to, kind) in sim.Beams)
        {
            var a = Units.ToPixels(from); var b = Units.ToPixels(to);
            if (!Cull.HasPoint(a) && !Cull.HasPoint(b)) continue;
            float bt = (float)Time.GetTicksMsec() / 1000f;
            if (kind == 2)
            {
                // onarım ışını (görev 191): yumuşak yeşil ışın, hedefe akan nabızlar, hedefte artı işareti
                DrawLine(a, b, new Color(0.4f, 1f, 0.55f, 0.22f), 6f);
                DrawLine(a, b, new Color(0.7f, 1f, 0.75f, 0.8f), 1.5f);
                for (int k = 0; k < 3; k++)
                {
                    float u = (bt * 1.4f + k / 3f) % 1f;
                    DrawCircle(a.Lerp(b, u), 3f, new Color(0.75f, 1f, 0.8f, 0.9f * (1 - u * 0.5f)));
                }
                float pr = 5f + 2f * Mathf.Sin(bt * 6f);
                DrawLine(b + new Vector2(-pr, 0), b + new Vector2(pr, 0), new Color(0.6f, 1f, 0.65f), 2f);
                DrawLine(b + new Vector2(0, -pr), b + new Vector2(0, pr), new Color(0.6f, 1f, 0.65f), 2f);
            }
            else
            {
                // nokta savunma: kesik izli mermi çizgisi + hedefte küçük parlama
                DrawDashedLine(a, b, new Color(1f, 0.9f, 0.4f, 0.9f), 1.4f, 5f);
                DrawCircle(b, 3f + 2f * Mathf.Abs(Mathf.Sin(bt * 30f)), new Color(1f, 0.85f, 0.4f, 0.75f));
            }
        }
        bool show = sim.Battle is not null || _zoom >= 2 || sim.Beams.Count > 0;
        if (!show) return;
        float scale = _zoom >= 3 ? 2.2f : _zoom >= 2 ? 1.5f : 1f;
        var player = sim.PlayerShip;
        int? focus = sim.Mech.FocusFire && player is not null ? (player.Control.TargetId ?? player.CurrentTargetId) : null;
        foreach (var s in sim.Ships)
        {
            if (s.Destroyed || s.Ai is AiKind.Trader or AiKind.Nest or AiKind.Tower || s == player) continue;
            var pos = Units.ToPixels(s.InterpolatedPosition(_alpha));
            if (!Cull.HasPoint(pos)) continue;
            float r = s.Design.Radius * Units.PixelsPerUnit;
            var col = s.Surrendered ? new Color(1f, 0.85f, 0.3f)
                : s.Ai == AiKind.Patrol ? new Color(0.4f, 0.7f, 1f)
                : s.Faction == 0 ? new Color(0.45f, 0.95f, 0.5f)
                : new Color(1f, 0.35f, 0.3f);
            float w = Mathf.Clamp(r * 1.1f, 24f, 72f) * scale, h = (r > 60f ? 5f : 4f) * scale; // dev gemide çubuk sınırlı (gemi ölçeği)
            var at = pos + new Vector2(-w / 2, -r - 10f * scale);
            float hp = Mathf.Clamp(s.HullHp / Mathf.Max(1, s.HullMax), 0, 1);
            DrawRect(new Rect2(at - new Vector2(1, 1), new Vector2(w + 2, h + 2)), new Color(0, 0, 0, 0.6f));
            DrawRect(new Rect2(at, new Vector2(w * hp, h)), col);
            if (s.ShieldMax > 0 && s.Shield > 0)
                DrawRect(new Rect2(at + new Vector2(0, -h * 0.8f), new Vector2(w * s.Shield / s.ShieldMax, h * 0.6f)), new Color(0.45f, 0.9f, 1f, 0.9f));
            // akın lideri (görev 132) altın halka; kaçan korsan soluk
            if (s.Nemesis && sim.Mech.Nemesis is { } nm)
            {
                DrawArc(pos, r + 9f * scale, 0, Mathf.Tau, 40, new Color(0.85f, 0.25f, 1f, 0.9f), 2.5f * scale, true);
                DrawString(ThemeDB.FallbackFont, at + new Vector2(0, -8f * scale), $"☠ {nm.Name} ({nm.Level + 1})", HorizontalAlignment.Left, -1, (int)(12 * scale), new Color(0.95f, 0.6f, 1f));
            }
            if (s.Leader && !s.Destroyed) DrawArc(pos, r + 6f * scale, 0, Mathf.Tau, 32, new Color(1f, 0.8f, 0.25f, 0.8f), 2f * scale, true);
            if (s.Group > 0 && s.Ai == AiKind.Wingman) DrawString(ThemeDB.FallbackFont, at + new Vector2(w + 4, h + 2), s.Group.ToString(), HorizontalAlignment.Left, -1, (int)(11 * scale), new Color(0.6f, 1f, 0.65f));
            if (focus is int fid && s.Ai == AiKind.Wingman && s.Control.TargetId == fid && sim.FindShip(fid) is { } tgt)
                DrawLine(pos, Units.ToPixels(tgt.InterpolatedPosition(_alpha)), new Color(1f, 0.45f, 0.35f, 0.25f), 1.5f * scale);
        }
    }
}
