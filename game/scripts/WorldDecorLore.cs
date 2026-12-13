using Godot;
using System.Linq;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>
/// Kadim yerlerin çizimi (görev 58-60): kapı yazıtları, kalıntılar, megayapılar. Hepsi koddan çizilir
/// (dış sanatçı / vektör çizimi gelince aynı yerlere doku konabilir).
/// </summary>
public partial class WorldDecor
{
    private static readonly Color LoreAmber = new(1f, 0.74f, 0.32f);
    private static readonly Color LoreCyan = new(0.45f, 0.95f, 1f);
    private static readonly Color LoreStone = new(0.42f, 0.38f, 0.36f);

    /// <summary>
    /// Tehlike bölgesi (görev 61, karar 314): türe göre renk + hareketli doku. Radyasyon: sarı-yeşil, içe doğru akan
    /// kesik halkalar ve çapraz tarama; fırtına: mor, itiş yönünde akan çizgiler ve dönen sarmallar.
    /// </summary>
    private void DrawHazard(Hazard h)
    {
        var c = Units.ToPixels(h.Center);
        float r = h.Radius * U;
        float t = (float)Time.GetTicksMsec() / 1000f;
        bool rad = h.Kind == "radiation";
        var col = rad ? new Color(0.78f, 0.95f, 0.25f) : new Color(0.7f, 0.45f, 1f);
        for (int k = 4; k >= 1; k--) DrawCircle(c, r * (0.55f + k * 0.11f), new Color(col, 0.035f));
        if (rad)
        {
            for (int i = 0; i < 4; i++)
            {
                float k = 1f - (t * 0.25f + i / 4f) % 1f;
                DrawArc(c, r * k, t * 0.3f + i, t * 0.3f + i + Mathf.Tau * 0.7f, 48, new Color(col, 0.35f * k), 2.5f, true);
            }
            var rng = new RandomNumberGenerator { Seed = (ulong)(int)(t * 8) };
            for (int i = 0; i < 6; i++) // çıtırtı
            {
                var p = c + Vector2.FromAngle(rng.Randf() * Mathf.Tau) * r * Mathf.Sqrt(rng.Randf());
                DrawLine(p, p + Vector2.FromAngle(rng.Randf() * Mathf.Tau) * 1.2f * U, new Color(col, 0.8f), 2f);
            }
        }
        else
        {
            var dir = new Vector2((float)System.Math.Cos(_sim!.Clock.Tick * Uzay.Sim.SimClock.StepSeconds * Hazards.StormTurn),
                                  (float)System.Math.Sin(_sim.Clock.Tick * Uzay.Sim.SimClock.StepSeconds * Hazards.StormTurn));
            var side = dir.Orthogonal();
            for (int i = 0; i < 14; i++)
            {
                float lane = (i / 13f - 0.5f) * 1.8f;
                float along = ((t * 0.35f + i * 0.37f) % 1f - 0.5f) * 2f;
                var p = c + side * lane * r + dir * along * r;
                if ((p - c).Length() > r) continue;
                DrawLine(p, p + dir * 5f * U, new Color(col, 0.55f), 2f, true);
            }
            for (int i = 0; i < 3; i++)
                DrawArc(c, r * (0.35f + 0.2f * i), -t * (0.6f + 0.2f * i), -t * (0.6f + 0.2f * i) + 2.2f, 24, new Color(col, 0.3f), 2f, true);
        }
        DrawArc(c, r, 0, Mathf.Tau, 96, new Color(col, 0.45f), 2f, true);
        WorldLabel(c + new Vector2(0, -r - 12), Tr(rad ? "HAZARD_RADIATION" : "HAZARD_STORM"), new Color(col.Lightened(0.3f), 0.9f), 20);
    }

    /// <summary>Yıldızın çevresindeki megayapılar (Kırık Halka, Güneş Kafesi): gezegenlerin üstüne, kapıların altına.</summary>
    private void DrawMegaBack(StarSystem sys)
    {
        if (sys.Mega is null || sys.Mega == "silent_gate") return;
        var c = Units.ToPixels(sys.MegaPosition);
        float t = (float)Time.GetTicksMsec() / 1000f;
        var ink = new Color(0.08f, 0.07f, 0.08f);
        if (sys.Mega == "broken_ring")
        {
            float r = 120f * U;
            var rng = new RandomNumberGenerator { Seed = (ulong)(sys.Id * 131 + 7) };
            float a = t * 0.004f;
            for (int i = 0; i < 9; i++)
            {
                float len = Mathf.Tau / 9 * rng.RandfRange(0.45f, 0.8f);
                DrawArc(c, r, a, a + len, 24, ink, 7f * U, true);
                DrawArc(c, r, a, a + len, 24, LoreStone, 5.4f * U, true);
                DrawArc(c, r + 1.6f * U, a, a + len, 24, LoreStone.Lightened(0.25f), 1.2f * U, true);
                // kopuk uçta kıvrık demir
                var tip = c + Vector2.FromAngle(a + len) * r;
                DrawLine(tip, tip + Vector2.FromAngle(a + len + 1.2f) * 4f * U, ink, 3f);
                a += Mathf.Tau / 9;
            }
            WorldLabel(c + new Vector2(0, -r - 10 * U), Tr("MEGA_BROKEN_RING"), LoreStone.Lightened(0.5f), 24);
        }
        else if (sys.Mega == "sun_cage")
        {
            float r = 58f * U;
            float spin = t * 0.03f;
            var col = new Color(LoreAmber, 0.55f);
            for (int k = 0; k < 3; k++)
                DrawArc(c, r * (0.8f + k * 0.15f), 0, Mathf.Tau, 96, new Color(LoreAmber, 0.25f + 0.1f * k), 2.2f, true);
            for (int i = 0; i < 16; i++)
            {
                float a0 = spin + Mathf.Tau * i / 16f;
                var p0 = c + Vector2.FromAngle(a0) * r * 0.8f;
                var p1 = c + Vector2.FromAngle(a0 + Mathf.Tau / 32f) * r * 1.1f;
                DrawLine(p0, p1, col, 2f);
                DrawCircle(p1, 0.7f * U, LoreAmber);
            }
            WorldLabel(c + new Vector2(0, -r * 1.1f - 10 * U), Tr("MEGA_SUN_CAGE"), LoreAmber, 24);
        }
    }

    /// <summary>Kapı halkasındaki yazıt, kalıntılar ve Sessiz Kapı.</summary>
    private void DrawLoreSites(StarSystem sys)
    {
        float t = (float)Time.GetTicksMsec() / 1000f;
        if (sys.InscribedGate is { } gid && sys.Gates.FirstOrDefault(g => g.Id == gid) is { } gate)
        {
            bool read = _sim!.Lore.Contains("gate:" + gid);
            var c = Units.ToPixels(gate.Position);
            float r = _sim.Galaxy.Def.GateRadius * U * 1.62f;
            var col = new Color(LoreAmber, read ? 0.35f : 0.6f + 0.35f * Mathf.Sin(t * 2.2f));
            Glyphs(c, r, 22, gid.GetHashCode(), col, t * 0.05f);
        }
        if (sys.Ruin is { } ruin) DrawRuin(Units.ToPixels(ruin), sys.Id, !_sim!.Lore.Contains("ruin:" + sys.Id), t);
        if (sys.Mega == "silent_gate") DrawSilentGate(Units.ToPixels(sys.MegaPosition), Lore.IsAwake(_sim!), t);
        if (sys.Mega == "silent_gate" && _sim!.StoryStage >= Story.StageTrace && Story.TracePosition(_sim) is { } tp)
            DrawAshTrace(Units.ToPixels(tp), _sim.StoryStage == Story.StageTrace, t);
        if (_sim!.LoreProgress > 0 && Lore.Near(_sim) is { } site)
        {
            var c = Units.ToPixels(site.Position);
            DrawArc(c, 6f * U, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * _sim.LoreProgress, 48, LoreCyan, 3f, true);
        }
    }

    /// <summary>Halka çevresinde kısa çizgilerden kadim işaretler.</summary>
    private void Glyphs(Vector2 c, float r, int count, int seed, Color col, float rot)
    {
        var rng = new RandomNumberGenerator { Seed = (ulong)(uint)seed };
        for (int i = 0; i < count; i++)
        {
            float a = rot + Mathf.Tau * i / count;
            var dir = Vector2.FromAngle(a);
            var tan = dir.Orthogonal();
            var p = c + dir * r;
            float h = 1.3f * U, w = 0.6f * U;
            int kind = rng.RandiRange(0, 3);
            DrawLine(p - dir * h * 0.5f, p + dir * h * 0.5f, col, 2f);
            if (kind == 0) DrawLine(p + dir * h * 0.5f, p + dir * h * 0.5f + tan * w, col, 2f);
            else if (kind == 1) DrawLine(p - tan * w * 0.5f, p + tan * w * 0.5f, col, 2f);
            else if (kind == 2) DrawArc(p, w * 0.6f, a, a + Mathf.Pi, 6, col, 2f);
            else DrawCircle(p + tan * w * 0.6f, 1.6f, col);
        }
    }

    private void DrawRuin(Vector2 c, int sysId, bool unread, float t)
    {
        var ink = new Color(0.08f, 0.07f, 0.08f);
        var rng = new RandomNumberGenerator { Seed = (ulong)(sysId * 977 + 3) };
        // kırık açılı gövde: üç parça
        for (int k = 0; k < 3; k++)
        {
            var off = new Vector2(rng.RandfRange(-6, 6), rng.RandfRange(-4, 4)) * U;
            float rot = rng.RandfRange(-0.6f, 0.6f);
            var pts = new[] { new Vector2(-4, -1.5f), new Vector2(3, -2.2f), new Vector2(4.5f, 0.3f), new Vector2(1, 2.4f), new Vector2(-3.5f, 1.6f) }
                .Select(p => c + off + (p * U * (0.7f + 0.2f * k)).Rotated(rot)).ToArray();
            DrawColoredPolygon(pts, LoreStone.Darkened(0.25f + 0.1f * k));
            DrawPolyline(pts.Append(pts[0]).ToArray(), ink, 2.5f, true);
            // pencere izleri
            for (int i = 0; i < 3; i++)
                DrawCircle(c + off + (new Vector2(-2 + i * 1.6f, 0) * U * 0.8f).Rotated(rot), 0.35f * U,
                    unread ? new Color(LoreCyan, 0.45f + 0.3f * Mathf.Sin(t * 1.5f + i)) : new Color(0.2f, 0.2f, 0.22f));
        }
        if (unread) DrawArc(c, 10f * U, 0, Mathf.Tau, 48, new Color(LoreCyan, 0.18f), 2f, true);
        WorldLabel(c + new Vector2(0, -9 * U), Tr("WORLD_RUIN"), unread ? LoreCyan : LoreStone.Lightened(0.4f), 20);
    }

    private void DrawSilentGate(Vector2 c, bool awake, float t)
    {
        var ink = new Color(0.08f, 0.07f, 0.08f);
        float r = 24f * U;
        DrawCircle(c, r * 0.9f, awake ? new Color(LoreCyan, 0.12f + 0.06f * Mathf.Sin(t * 2)) : new Color(0, 0, 0, 0.45f));
        DrawArc(c, r, 0, Mathf.Tau, 128, ink, 7f * U, true);
        DrawArc(c, r, 0, Mathf.Tau, 128, new Color(0.24f, 0.22f, 0.24f), 5.2f * U, true);
        for (int i = 0; i < 12; i++)
        {
            float a = Mathf.Tau * i / 12f;
            DrawLine(c + Vector2.FromAngle(a) * (r - 2.6f * U), c + Vector2.FromAngle(a) * (r + 2.6f * U), ink, 4f);
        }
        Glyphs(c, r, 48, 7177, awake ? LoreCyan : new Color(LoreAmber, 0.45f), awake ? t * 0.1f : 0f);
        WorldLabel(c + new Vector2(0, -r - 6 * U), Tr("MEGA_SILENT_GATE"), awake ? LoreCyan : new Color(0.75f, 0.7f, 0.65f), 24);
    }

    /// <summary>Kül izi (görev 77): kapının yanında dağınık kül lekesi, pembe kor noktaları; okunmamışsa nabız.</summary>
    private void DrawAshTrace(Vector2 c, bool fresh, float t)
    {
        var rnd = new System.Random(77);
        float pulse = fresh ? 0.6f + 0.4f * Mathf.Sin(t * 2.5f) : 0.35f;
        for (int i = 0; i < 26; i++)
        {
            var o = new Vector2((float)rnd.NextDouble() - 0.5f, (float)rnd.NextDouble() - 0.5f) * U * 22f;
            DrawCircle(c + o, U * (0.8f + (float)rnd.NextDouble() * 1.6f), new Color(0.18f, 0.16f, 0.18f, 0.55f));
        }
        for (int i = 0; i < 9; i++)
        {
            var o = new Vector2((float)rnd.NextDouble() - 0.5f, (float)rnd.NextDouble() - 0.5f) * U * 16f;
            DrawCircle(c + o, U * 0.35f, new Color(1f, 0.42f, 0.66f, pulse));
            DrawCircle(c + o, U * 1.1f, new Color(1f, 0.42f, 0.66f, pulse * 0.18f));
        }
    }
}
