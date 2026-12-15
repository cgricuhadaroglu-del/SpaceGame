using Godot;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>
/// v0.59 istasyon tür imzası, ORUN (organik) dili. v0.58'de organik istasyonlarda tür imzası hiç çizilmiyordu;
/// sekiz tür de aynı dokunaçlı gövdeydi. Burada her tür Orun'un kendi malzemesiyle (sap, kese, zar, diken) kurulur:
/// ticaret: sap ucunda renkli kese salkımları. maden: kayayı saran dokunaçlar, sindirim ışığı.
/// dökümhane: içi kor termal soğanlar. çiftlik: damarlı nilüfer yaprakları. karakol: diken çemberi + gözcü saplar.
/// rafineri: yarı saydam sıvı keseleri, damlayan uçlar. fabrika: kaburgalar arasında büyüyen gemi kozası.
/// </summary>
public partial class WorldDecor
{
    private void OStalk(Vector2 a, Vector2 b, float w, StationLook lk, float t, int i, float bend = 0.16f)
    {
        var d = (b - a).Normalized();
        var side = d.Orthogonal() * (b - a).Length() * bend * (i % 2 == 0 ? 1 : -1);
        Vector2 prev = a;
        for (int k = 1; k <= 8; k++)
        {
            float s = k / 8f;
            var p = a.Lerp(b, s) + side * Mathf.Sin(s * Mathf.Pi) * (1f + 0.12f * Mathf.Sin(t * 0.7f + i));
            float ww = w * (1.4f - 0.6f * s);
            DrawLine(prev, p, lk.Ink, ww * 1.7f); DrawLine(prev, p, lk.Hull, ww);
            prev = p;
        }
    }

    private void OSac(Vector2 p, float rad, Color col, StationLook lk, Vector2 lightDir, float glow)
    {
        DrawCircle(p, rad * 1.14f, lk.Ink);
        DrawCircle(p, rad, col.Darkened(0.25f));
        DrawCircle(p - lightDir * rad * 0.2f, rad * 0.72f, col);
        DrawCircle(p - lightDir * rad * 0.42f, rad * 0.26f, new Color(1, 1, 1, 0.32f));
        if (glow > 0) Glow.Disc(this, p, rad * 2.2f, new Color(col, glow), Glow.Soft);
    }

    private static readonly Color[] OrunGoods =
    {
        new(0.95f, 0.72f, 0.3f), new(0.7f, 0.5f, 0.95f), new(0.95f, 0.45f, 0.6f), new(0.4f, 0.85f, 0.95f), new(0.75f, 0.9f, 0.4f),
    };

    private void DrawKindOrganicBack(string kind, Station st, Vector2 c, float r, int L, StationLook lk, Vector2 lightDir, float t, float baseRot, int arms, float hubR, bool close)
    {
        uint seed = (uint)st.Id.GetHashCode();
        switch (kind)
        {
            case "trade":
            {
                int n = 2 + L;
                for (int s = 0; s < n; s++)
                {
                    var d = Vector2.FromAngle(baseRot + 0.35f + s * Mathf.Tau / n); var o = d.Orthogonal();
                    var p = c + d * r * 1.3f;
                    OStalk(c + d * hubR * 0.7f, p - d * r * 0.1f, r * 0.045f, lk, t, s);
                    for (int k = 0; k < 7; k++)
                    {
                        var q = k == 0 ? p : p + Vector2.FromAngle(d.Angle() + k * Mathf.Tau / 6f) * r * 0.125f;
                        uint h = (uint)(s * 31 + k * 7) + seed % 11;
                        float pulse = 0.5f + 0.5f * Mathf.Sin(t * 0.8f + k + s);
                        OSac(q, r * (0.07f + 0.012f * (h % 3)), OrunGoods[h % OrunGoods.Length], lk, lightDir, close ? 0.08f + 0.08f * pulse : 0);
                    }
                }
                break;
            }
            case "mining":
            {
                int rocks = L >= 3 ? 2 : 1;
                for (int k = 0; k < rocks; k++)
                {
                    var d = Vector2.FromAngle(baseRot + 0.6f + k * 2.4f);
                    float rr = r * (0.36f - 0.07f * k);
                    var p = c + d * (r * 1.05f + rr * 0.5f);
                    KRock(p, rr, seed + (uint)k * 31, lightDir);
                    Glow.Disc(this, p - d * rr * 0.7f, rr * 1.1f, new Color(lk.Accent, 0.22f + 0.1f * Mathf.Sin(t * 1.3f + k)), Glow.Soft); // sindirim ışığı
                    for (int q = -1; q <= 1; q++)                                                        // kayayı saran dokunaçlar
                    {
                        var root = c + d * hubR * 0.75f + d.Orthogonal() * q * r * 0.1f;
                        float a0 = d.Angle() + Mathf.Pi + q * 0.9f;
                        var grip = p + Vector2.FromAngle(a0) * rr * 1.04f;
                        OStalk(root, grip, r * 0.04f, lk, t, q + 3 + k, 0.1f);
                        float sweep = (q == 0 ? 0.5f : 1.9f) * (q < 0 ? -1 : 1);
                        float from = Mathf.Min(a0, a0 + sweep), to = Mathf.Max(a0, a0 + sweep);
                        DrawArc(p, rr * 1.04f, from, to, 14, lk.Ink, r * 0.07f, true);
                        DrawArc(p, rr * 1.04f, from, to, 14, lk.Hull, r * 0.04f, true);
                        for (int sIdx = 1; sIdx < 5; sIdx++)
                            DrawCircle(p + Vector2.FromAngle(a0 + sweep * sIdx / 5f) * rr * 1.04f, r * 0.012f, Gfx.Hot(new Color(lk.Accent, 0.9f), 1.5f));
                    }
                }
                break;
            }
            case "forge":
            {
                int n = 2 + L / 2;
                for (int s = 0; s < n; s++)
                {
                    var d = Vector2.FromAngle(baseRot + 0.9f + s * Mathf.Tau / n); var o = d.Orthogonal();
                    var p = c + d * r * 1.2f;
                    OStalk(c + d * hubR * 0.7f, p - d * r * 0.15f, r * 0.06f, lk, t, s, 0.1f);
                    float pulse = 0.7f + 0.3f * Mathf.Sin(t * 1.2f + s * 2f);
                    float br = r * 0.21f;
                    DrawCircle(p + lightDir * 2.5f, br, new Color(0, 0, 0, 0.35f));
                    DrawCircle(p, br * 1.1f, lk.Ink); DrawCircle(p, br, lk.Hull.Darkened(0.3f));
                    DrawCircle(p, br * 0.72f, Gfx.Hot(new Color(1f, 0.42f, 0.1f), 1.2f + 0.6f * pulse));
                    DrawCircle(p - lightDir * br * 0.1f, br * 0.4f, Gfx.Hot(new Color(1f, 0.85f, 0.45f), 1.6f + pulse));
                    for (int q = 0; q < 5; q++)                                                           // kabuk dilimleri: korun üstünü örten kaburgalar
                    {
                        float a = d.Angle() + q * Mathf.Tau / 5f;
                        DrawArc(p, br * 0.86f, a - 0.36f, a + 0.36f, 6, lk.Ink, br * 0.34f, true);
                        DrawArc(p, br * 0.86f, a - 0.32f, a + 0.32f, 6, lk.Hull.Lightened(0.05f), br * 0.24f, true);
                    }
                    Glow.Disc(this, p, br * 2.6f, new Color(1f, 0.45f, 0.1f, 0.2f * pulse), Glow.Hot);
                }
                break;
            }
            case "farm":
            {
                int n = 4 + L;
                var leaf = new Color(0.3f, 0.62f, 0.36f);
                for (int k = 0; k < n; k++)
                {
                    float a = baseRot + (k + 0.5f) * Mathf.Tau / n; var d = Vector2.FromAngle(a);
                    float pr = r * (0.2f + 0.03f * (k % 2));
                    var p = c + d * r * (1.08f + 0.14f * (k % 2));
                    OStalk(c + d * hubR * 0.7f, p - d * pr * 0.8f, r * 0.03f, lk, t, k, 0.08f);
                    // nilüfer yaprağı: çentikli daire + damarlar
                    var pts = new Vector2[22];
                    float notch = a + Mathf.Pi;
                    pts[0] = p;
                    for (int q = 0; q <= 20; q++) pts[q + 1] = p + Vector2.FromAngle(notch + 0.3f + q * (Mathf.Tau - 0.6f) / 20f) * pr;
                    var sh = new Vector2[22]; for (int q = 0; q < 22; q++) sh[q] = pts[q] + lightDir * 2.5f;
                    DrawColoredPolygon(sh, new Color(0, 0, 0, 0.35f));
                    DrawColoredPolygon(pts, leaf.Darkened(0.12f));
                    var loop = new Vector2[23]; pts.CopyTo(loop, 0); loop[22] = pts[0];
                    DrawPolyline(loop, lk.Ink, Mathf.Max(1.5f, r * 0.014f), true);
                    for (int q = 2; q <= 20; q += 3) DrawLine(p, p + (pts[q] - p) * 0.9f, new Color(leaf.Lightened(0.35f), 0.7f), 1.2f);
                    DrawCircle(p - d * pr * 0.25f, pr * 0.16f, lk.Ink);
                    DrawCircle(p - d * pr * 0.25f, pr * 0.11f, k % 3 == 0 ? new Color(1f, 0.75f, 0.85f) : new Color(1f, 0.95f, 0.6f)); // çiçek
                    if (close) Glow.Disc(this, p, pr * 1.5f, new Color(0.5f, 1f, 0.6f, 0.08f + 0.04f * Mathf.Sin(t * 0.6f + k)), Glow.Soft);
                }
                break;
            }
            case "frontier":
            {
                // diken çemberi: kalın kabuk halkası, dışa bakan uzun kısa dikenler
                float rad = r * 0.98f;
                DrawArc(c, rad, 0, Mathf.Tau, 72, lk.Ink, r * 0.1f, true);
                DrawArc(c, rad, 0, Mathf.Tau, 72, lk.Hull.Darkened(0.15f), r * 0.07f, true);
                int n = 12 + 4 * L;
                for (int k = 0; k < n; k++)
                {
                    float a = baseRot + k * Mathf.Tau / n; var d = Vector2.FromAngle(a); var o = d.Orthogonal();
                    float len = r * (k % 2 == 0 ? 0.34f : 0.2f); float wd = r * (k % 2 == 0 ? 0.06f : 0.045f);
                    var b0 = c + d * rad; var tip = b0 + d * len;
                    var tri = new[] { b0 - o * wd, tip, b0 + o * wd };
                    DrawColoredPolygon(tri, k % 2 == 0 ? new Color(0.82f, 0.86f, 0.8f) : lk.Hull.Lightened(0.15f));
                    DrawColoredPolygon(new[] { b0, tip, b0 + o * wd }, new Color(0, 0, 0, 0.22f));
                    DrawPolyline(new[] { tri[0], tri[1], tri[2] }, lk.Ink, Mathf.Max(1.4f, r * 0.012f), true);
                }
                break;
            }
            case "refinery":
            {
                int groups = 2 + (L + 1) / 2;
                var liquids = new[] { new Color(0.95f, 0.7f, 0.25f), new Color(0.4f, 0.7f, 0.95f), new Color(0.75f, 0.5f, 0.95f) };
                for (int g = 0; g < groups; g++)
                {
                    var d = Vector2.FromAngle(baseRot + 0.2f + g * Mathf.Tau / groups); var o = d.Orthogonal();
                    var gc = c + d * r * 1.16f;
                    OStalk(c + d * hubR * 0.7f, gc - d * r * 0.2f, r * 0.05f, lk, t, g, 0.12f);
                    for (int q = 0; q < 3; q++)
                    {
                        var p = gc + (q == 0 ? d * r * 0.16f : o * (q == 1 ? 1 : -1) * r * 0.2f - d * r * 0.06f);
                        float br = r * (q == 0 ? 0.2f : 0.15f); var col = liquids[(g + q) % 3];
                        float lvl = 0.25f + 0.5f * Mathf.PosMod((seed % 13) * 0.07f + g * 0.31f + q * 0.23f + 0.02f * Mathf.Sin(t * 0.4f + q), 1f);
                        DrawCircle(p + lightDir * 2.5f, br, new Color(0, 0, 0, 0.35f));
                        DrawCircle(p, br * 1.1f, lk.Ink); DrawCircle(p, br, lk.Hull.Darkened(0.35f));
                        DrawCircle(p, br * 0.92f * Mathf.Sqrt(lvl + 0.2f), new Color(col, 0.85f));           // sıvı: dolulukla büyüyen iç göl
                        DrawArc(p, br * 0.96f, 0, Mathf.Tau, 20, new Color(1, 1, 1, 0.18f), br * 0.1f, true); // zar parlaması
                        DrawArc(p, br * 0.7f, lightDir.Angle() + Mathf.Pi - 0.8f, lightDir.Angle() + Mathf.Pi + 0.4f, 6, new Color(1, 1, 1, 0.4f), Mathf.Max(1.2f, br * 0.1f), true);
                        if (close) Glow.Disc(this, p, br * 1.8f, new Color(col, 0.12f), Glow.Soft);
                    }
                }
                break;
            }
            case "factory":
            {
                // koza: omurga boyunca kaburga çiftleri, içinde büyüyen gemi
                var d = Vector2.FromAngle(baseRot + 0.5f); var o = d.Orthogonal();
                float len = r * (0.95f + 0.12f * L), wid = r * 0.3f;
                var tail = c + d * r * 0.66f; var nose = tail + d * len; var mid = tail.Lerp(nose, 0.5f);
                float prog = Mathf.PosMod(t * 0.012f + (seed % 10) * 0.1f, 1f);
                var body = new Vector2[16];
                for (int k = 0; k < 8; k++)
                {
                    float u = k / 7f; float hw = wid * 0.62f * Mathf.Sin(Mathf.Pi * Mathf.Pow(u, 0.8f));
                    var q = tail.Lerp(nose, 0.06f + 0.88f * u);
                    body[k] = q + o * hw; body[15 - k] = q - o * hw;
                }
                DrawColoredPolygon(body, new Color(lk.Hull.Lerp(lk.Accent, 0.22f), 0.55f + 0.35f * prog));
                var bl = new Vector2[17]; body.CopyTo(bl, 0); bl[16] = body[0];
                DrawPolyline(bl, lk.Ink, r * 0.022f, true);
                DrawLine(tail, nose, Gfx.Hot(new Color(lk.Accent, 0.6f), 1.3f), r * 0.014f);
                Glow.Disc(this, mid, wid * 1.6f, new Color(lk.Accent, 0.12f + 0.08f * Mathf.Sin(t * 0.9f)), Glow.Soft);
                for (int k = 0; k < 6; k++)                                                               // kaburgalar
                {
                    float u = (k + 0.5f) / 6f; var q = tail.Lerp(nose, u);
                    for (int sgn = -1; sgn <= 1; sgn += 2)
                    {
                        var e0 = q + o * sgn * wid * 1.15f - d * r * 0.03f; var e1 = q + o * sgn * wid * 0.82f + d * r * 0.05f; var e2 = q + o * sgn * wid * 0.45f + d * r * 0.02f;
                        DrawPolyline(new[] { e0, e1, e2 }, lk.Ink, r * 0.05f, true);
                        DrawPolyline(new[] { e0, e1, e2 }, new Color(0.82f, 0.86f, 0.8f), r * 0.026f, true);
                    }
                }
                for (int sgn = -1; sgn <= 1; sgn += 2)                                                    // kaburgaları taşıyan iki dal
                    OStalk(c + d * hubR * 0.6f + o * sgn * r * 0.1f, nose + o * sgn * wid * 1.15f - d * len * 0.08f, r * 0.045f, lk, t, sgn + 1, 0.05f);
                break;
            }
        }
    }

    private void DrawKindOrganicFront(string kind, Station st, Vector2 c, float r, int L, StationLook lk, Vector2 lightDir, float t, float baseRot, int arms, float hubR, bool close)
    {
        uint seed = (uint)st.Id.GetHashCode();
        switch (kind)
        {
            case "forge":
            {
                if (!close) break;
                int n = 2 + L / 2;
                for (int s = 0; s < n; s++)
                {
                    var p = c + Vector2.FromAngle(baseRot + 0.9f + s * Mathf.Tau / n) * r * 1.2f;
                    for (int q = 0; q < 5; q++)
                    {
                        float u = Mathf.PosMod(t * 0.3f + q * 0.21f + s * 0.4f, 1f);
                        var sp = p + Vector2.FromAngle(q * 1.9f + s) * r * (0.08f + 0.3f * u);
                        DrawCircle(sp, Mathf.Max(1f, r * 0.012f * (1 - u)), Gfx.Hot(new Color(1f, 0.7f, 0.25f, 1 - u), 2f));
                    }
                }
                break;
            }
            case "frontier":
            {
                // gözcü saplar: ucunda ağır ağır tarayan göz
                int eyes = 2 + L;
                for (int k = 0; k < eyes; k++)
                {
                    float a = baseRot + 0.4f + k * Mathf.Tau / eyes; var d = Vector2.FromAngle(a);
                    var p = c + d * r * 1.42f;
                    OStalk(c + d * r * 0.98f, p, r * 0.03f, lk, t, k, 0.2f);
                    float er = r * 0.075f;
                    DrawCircle(p, er * 1.2f, lk.Ink); DrawCircle(p, er, new Color(0.9f, 0.95f, 0.9f));
                    var look = Vector2.FromAngle(a + 0.9f * Mathf.Sin(t * 0.3f + k * 1.7f));
                    DrawCircle(p + look * er * 0.35f, er * 0.55f, lk.Accent.Darkened(0.2f));
                    DrawCircle(p + look * er * 0.45f, er * 0.26f, lk.Ink);
                    bool on = (int)(t * 1.2f) % eyes == k;
                    if (on) Glow.Disc(this, p, er * 3f, new Color(1f, 0.4f, 0.3f, 0.35f), Glow.Hot);
                }
                break;
            }
            case "refinery":
            {
                if (!close) break;
                int groups = 2 + (L + 1) / 2;
                for (int g = 0; g < groups; g++)                                                          // damlalar: keseden dışarı süzülür
                {
                    var d = Vector2.FromAngle(baseRot + 0.2f + g * Mathf.Tau / groups);
                    var from = c + d * r * 1.52f;
                    for (int q = 0; q < 3; q++)
                    {
                        float u = Mathf.PosMod(t * 0.2f + q / 3f + g * 0.17f, 1f);
                        DrawCircle(from + d * r * 0.3f * u, Mathf.Max(1.2f, r * 0.022f * (1 - u * 0.6f)), new Color(0.95f, 0.7f, 0.25f, 1 - u));
                    }
                }
                break;
            }
            case "factory":
            {
                // dokuyan ışık: kozanın üstünde gidip gelen parlak nokta
                var d = Vector2.FromAngle(baseRot + 0.5f); var o = d.Orthogonal();
                float len = r * (0.95f + 0.12f * L), wid = r * 0.3f;
                var tail = c + d * r * 0.66f;
                float u = 0.5f + 0.42f * Mathf.Sin(t * 0.18f + seed % 5);
                var q = tail + d * len * u + o * wid * 0.5f * Mathf.Sin(t * 1.1f);
                DrawCircle(q, Mathf.Max(1.5f, r * 0.016f), Gfx.Hot(new Color(0.7f, 1f, 0.9f), 3f));
                Glow.Disc(this, q, r * 0.16f, new Color(0.5f, 1f, 0.85f, 0.5f), Glow.Hot);
                break;
            }
            case "mining":
            {
                if (!close) break;
                int rocks = L >= 3 ? 2 : 1;
                for (int k = 0; k < rocks; k++)                                                           // sap boyunca çekirdeğe akan cevher ışıltıları
                {
                    var d = Vector2.FromAngle(baseRot + 0.6f + k * 2.4f);
                    var from = c + d * r * 1.0f; var to = c + d * hubR * 0.8f;
                    for (int q = 0; q < 5; q++)
                    {
                        float u = Mathf.PosMod(t * 0.14f + q / 5f, 1f);
                        DrawCircle(from.Lerp(to, u), r * 0.016f, Gfx.Hot(new Color(lk.Accent, 0.9f), 1.8f));
                    }
                }
                break;
            }
        }
    }
}
