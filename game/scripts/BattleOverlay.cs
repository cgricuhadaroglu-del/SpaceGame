using Godot;
using Uzay.Sim;
using Uzay.Sim.AI;
using Uzay.Sim.World;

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
    private int _zoom; private float _tierF = 1f;
    /// <summary>Nova zinciri (görev 295): kısa ömürlü kırık şimşek çizgileri.</summary>
    private readonly System.Collections.Generic.List<(Vector2 A, Vector2 B, float Life)> _arcs = new();
    public Rect2 Cull { get; set; } = new(-1e6f, -1e6f, 2e6f, 2e6f);

    public override void _Ready() => ZIndex = 20;

    public void Sync(Simulation sim, float alpha, int zoomIndex, float tierF = -1f)
    {
        _sim = sim; _alpha = alpha; _zoom = zoomIndex; _tierF = tierF < 0 ? zoomIndex : tierF;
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
        foreach (var (f, t) in sim.Mech.NovaArcs) if (_arcs.Count < 40) _arcs.Add((Units.ToPixels(f), Units.ToPixels(t), 0.35f));
        sim.Mech.NovaArcs.Clear();
        float dtA = (float)GetProcessDeltaTime();
        for (int i = _arcs.Count - 1; i >= 0; i--)
        {
            var (a, b, life) = _arcs[i];
            life -= dtA;
            if (life <= 0) { _arcs.RemoveAt(i); continue; }
            _arcs[i] = (a, b, life);
            float k = life / 0.35f;
            var prev = a;
            var nrm = (b - a).Orthogonal().Normalized();
            uint h = (uint)(a.X * 13 + b.Y * 7);
            for (int q = 1; q <= 6; q++)
            {
                h = h * 1103515245u + 12345u;
                var next = q == 6 ? b : a.Lerp(b, q / 6f) + nrm * (((h >> 16) % 21) - 10f);
                DrawLine(prev, next, new Color(0.6f, 0.85f, 1f, 0.35f * k), 6f);
                DrawLine(prev, next, new Color(0.9f, 0.97f, 1f, 0.95f * k), 2f);
                prev = next;
            }
            DrawCircle(b, 6f * k + 2f, new Color(0.8f, 0.95f, 1f, 0.8f * k));
        }
        if (_arcs.Count > 0) QueueRedraw();
        bool show = sim.Battle is not null || _zoom >= 2 || sim.Beams.Count > 0;
        if (!show) return;
        float scale = 1f + 0.5f * Mathf.SmoothStep(1.2f, 2f, _tierF) + 0.7f * Mathf.SmoothStep(2.2f, 3f, _tierF);   // zumla sürekli büyür (sıçrama yok)
        var player = sim.PlayerShip;
        int? focus = sim.Mech.FocusFire && player is not null ? (player.Control.TargetId ?? player.CurrentTargetId) : null;
        // komuta menzili (görev 490): savaşta amiral gemisi çevresinde soluk kesikli halka
        if (player is not null && sim.Battle is not null && Fleet.Count(sim) > 0)
        {
            var pp = Units.ToPixels(player.InterpolatedPosition(_alpha));
            float cr = Round21.CommandRadius(player) * Units.PixelsPerUnit;
            for (int q = 0; q < 48; q += 2)
                DrawArc(pp, cr, q * Mathf.Tau / 48, (q + 1) * Mathf.Tau / 48, 4, new Color(0.5f, 0.9f, 1f, 0.22f), 1.5f * scale, true);
        }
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
            // 14.12 okunabilirlik (madde 13): sağlam gemide çubuk yok (büyük savaşta kalabalık), hasar alınca belirir.
            // Çubuk gemiden sönük (değer hiyerarşisi), %25 çentikli; renk körü kipinde düşman turuncu.
            if (Settings.AccessMode == 1 && s.Faction != 0 && !s.Surrendered) col = new Color(1f, 0.6f, 0.1f);
            bool hurt = hp < 0.999f || s.ShieldMax > 0 && s.Shield < s.ShieldMax * 0.999f;
            if (hurt || s.Id == focus || s.Id == player?.CurrentTargetId)
            {
                DrawRect(new Rect2(at - new Vector2(1, 1), new Vector2(w + 2, h + 2)), new Color(0, 0, 0, 0.55f));
                DrawRect(new Rect2(at, new Vector2(w, h)), new Color(col.Darkened(0.7f), 0.5f));
                DrawRect(new Rect2(at, new Vector2(w * hp, h)), new Color(col, hp < 0.3f ? 0.75f + 0.25f * Mathf.Sin(Time.GetTicksMsec() * 0.012f) : 0.75f));
                for (int q = 1; q < 4; q++) DrawLine(at + new Vector2(w * q / 4f, 0), at + new Vector2(w * q / 4f, h), new Color(0, 0, 0, 0.5f), 1f);
                if (s.ShieldMax > 0 && s.Shield > 0)
                    DrawRect(new Rect2(at + new Vector2(0, -h * 0.8f), new Vector2(w * s.Shield / s.ShieldMax, h * 0.6f)), new Color(0.45f, 0.9f, 1f, 0.75f));
            }
            // akın lideri (görev 132) altın halka; kaçan korsan soluk
            if (s.Nemesis && sim.Mech.Nemesis is { } nm)
            {
                DrawArc(pos, r + 9f * scale, 0, Mathf.Tau, 40, new Color(0.85f, 0.25f, 1f, 0.9f), 2.5f * scale, true);
                DrawString(ThemeDB.FallbackFont, at + new Vector2(0, -8f * scale), $"☠ {nm.Name} ({nm.Level + 1})", HorizontalAlignment.Left, -1, (int)(12 * scale), new Color(0.95f, 0.6f, 1f));
            }
            // seçkin korsan (görev 281): turuncu çift halka + etiket; plazma yanığı: titreşen kor
            if (s.Elite)
            {
                DrawArc(pos, r + 8f * scale, 0, Mathf.Tau, 36, new Color(1f, 0.55f, 0.15f, 0.9f), 2.5f * scale, true);
                DrawArc(pos, r + 12f * scale, 0, Mathf.Tau, 36, new Color(1f, 0.55f, 0.15f, 0.45f), 1.5f * scale, true);
                if (s.EliteTrait == 4) DrawArc(pos, r + 17f * scale, 0, Mathf.Tau, 40, new Color(1f, 0.2f, 0.35f, 0.85f), 3f * scale, true); // savaş ağası
                if (!s.Nemesis) DrawString(ThemeDB.FallbackFont, at + new Vector2(0, -8f * scale), TranslationServer.Translate("ELITE_TAG") + (s.EliteTrait > 0 ? " · " + TranslationServer.Translate("ELITE_TRAIT_" + s.EliteTrait) : ""), HorizontalAlignment.Left, -1, (int)(12 * scale), new Color(1f, 0.7f, 0.3f));
            }
            if (s.BurnTimer > 0)
            {
                float ft = (float)Time.GetTicksMsec() / 1000f;
                for (int q = 0; q < 4; q++)
                    DrawCircle(pos + Vector2.FromAngle(q * 1.7f + ft * 2f) * r * 0.5f, (3f + 2f * Mathf.Sin(ft * 12f + q)) * scale, new Color(1f, 0.5f + 0.1f * q, 0.15f, 0.7f));
            }
            if (s.Leader && !s.Destroyed) DrawArc(pos, r + 6f * scale, 0, Mathf.Tau, 32, new Color(1f, 0.8f, 0.25f, 0.8f), 2f * scale, true);
            if (s.Group > 0 && s.Ai == AiKind.Wingman) DrawString(ThemeDB.FallbackFont, at + new Vector2(w + 4, h + 2), s.Group.ToString(), HorizontalAlignment.Left, -1, (int)(11 * scale), new Color(0.6f, 1f, 0.65f));
            if (focus is int fid && s.Ai == AiKind.Wingman && s.Control.TargetId == fid && sim.FindShip(fid) is { } tgt)
                DrawLine(pos, Units.ToPixels(tgt.InterpolatedPosition(_alpha)), new Color(1f, 0.45f, 0.35f, 0.25f), 1.5f * scale);
        }
    }
}
