using System;
using Godot;

namespace Uzay.Game;

/// <summary>
/// Yarım boy çizgi roman portresi (karar 430; kullanıcı 13.12 20:29Z: dış sanatçı yok, portreler oyunun kendi çizimi).
/// Tek ışık sol üstten: aydınlık yüz + sağda gölge yüzü, sol kenarda ince kenar ışığı. Biçim dili oyunun geri kalanıyla aynı:
/// düz boya, koyu mürekkep çizgi, sınırlı palet. İfade kaş, göz kapağı ve ağızla verilir; saç ve aksesuar kişiyi ayırır.
/// </summary>
public static class PortraitArt
{
    public enum Mood { Calm, Happy, Laugh, Smug, Worried, Tired, Alarmed, Angry, Cold }
    public enum Hair { Crop, Swoop, Long, Bun, Receding, Cap, Mohawk, Bald }

    public struct Look
    {
        public Color Bg, Skin, HairCol, Coat, Trim, Eye;
        public Hair Style; public Mood Mood;
        public float Jaw;            // 0.62 ince .. 0.92 köşeli
        public bool Beard, Moustache, Scar, Patch, Visor, Earpiece, Collar, Scarf, Old;
        public int Rank;             // omuzda şerit sayısı
        public float GreyLock;       // 0..1: alında büyüyen gri saç tutamı (Nehir, Perde 3 sonrası)
        public bool Tear;            // yanakta gözyaşı izi (yas, kırılma)
    }

    private static readonly Color Ink = new(0.11f, 0.09f, 0.09f);

    public static Mood MoodOf(string expr) => expr switch
    {
        "grin" or "approving" or "polite" or "bright" or "smile" => Mood.Happy,
        "grief" => Mood.Worried,
        "broken" => Mood.Tired,
        "laugh" => Mood.Laugh,
        "smug" => Mood.Smug,
        "worried" => Mood.Worried,
        "tired" or "dim" => Mood.Tired,
        "alarmed" => Mood.Alarmed,
        "furious" => Mood.Angry,
        "cold" or "stern" => Mood.Cold,
        _ => Mood.Calm,
    };

    private static Vector2[] Ellipse(Vector2 c, float rx, float ry, int n = 28, float a0 = 0, float a1 = Mathf.Tau)
    {
        var p = new Vector2[n];
        for (int i = 0; i < n; i++) { float a = a0 + (a1 - a0) * i / (n - 1); p[i] = c + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry); }
        return p;
    }

    private static void Outline(CanvasItem ci, Vector2[] pts, float w = 2f)
    {
        var q = new Vector2[pts.Length + 1]; pts.CopyTo(q, 0); q[^1] = pts[0];
        ci.DrawPolyline(q, Ink, w, true);
    }

    /// <summary>Kafa: üstte elips, altta çeneye doğru daralır.</summary>
    private static Vector2[] Head(Vector2 c, float rx, float ry, float jaw)
    {
        const int n = 36; var p = new Vector2[n];
        for (int i = 0; i < n; i++)
        {
            float a = Mathf.Tau * i / n; float s = Mathf.Sin(a), co = Mathf.Cos(a);
            float k = s > 0 ? Mathf.Lerp(1f, jaw, s * s) : 1f;
            float chin = s > 0 ? 1f + 0.12f * Mathf.Pow(s, 6) : 1f;
            p[i] = c + new Vector2(co * rx * k, s * ry * chin);
        }
        return p;
    }

    public static void Bust(CanvasItem ci, Vector2 size, Look L)
    {
        float w = size.X, h = size.Y;
        var c = new Vector2(w * 0.5f, h * 0.43f);
        float rx = w * 0.205f, ry = h * 0.235f;
        var skinD = L.Skin.Darkened(0.2f); var skinL = L.Skin.Lightened(0.18f);
        var hairD = L.HairCol.Darkened(0.3f); var hairL = L.HairCol.Lightened(0.25f);

        // --- zemin: koyu ton + baş arkasında ışık + köşe karartması
        ci.DrawRect(new Rect2(Vector2.Zero, size), L.Bg.Darkened(0.35f));
        Glow.Disc(ci, new Vector2(w * 0.42f, h * 0.36f), w * 0.75f, new Color(L.Bg.Lightened(0.35f), 0.85f));
        ci.DrawRect(new Rect2(0, h * 0.82f, w, h * 0.18f), new Color(0, 0, 0, 0.18f));

        // --- uzun saçın arkası
        if (L.Style == Hair.Long)
        {
            var back = new[] { c + new Vector2(-rx * 1.18f, -ry * 0.3f), c + new Vector2(-rx * 1.3f, ry * 1.45f), c + new Vector2(rx * 1.3f, ry * 1.45f), c + new Vector2(rx * 1.18f, -ry * 0.3f), c + new Vector2(0, -ry * 1.2f) };
            ci.DrawColoredPolygon(back, hairD); Outline(ci, back);
        }

        // --- omuzlar ve ceket
        float sy = h * 0.74f;
        var body = new[]
        {
            new Vector2(w * 0.04f, h), new Vector2(w * 0.1f, sy + h * 0.07f), new Vector2(w * 0.3f, sy), new Vector2(w * 0.7f, sy),
            new Vector2(w * 0.9f, sy + h * 0.07f), new Vector2(w * 0.96f, h),
        };
        ci.DrawColoredPolygon(body, L.Coat);
        ci.DrawColoredPolygon(new[] { new Vector2(w * 0.56f, sy), body[3], body[4], body[5], new Vector2(w * 0.62f, h) }, new Color(0, 0, 0, 0.22f)); // gölge yanı
        ci.DrawLine(body[1] + new Vector2(2, 2), body[2] + new Vector2(0, 2), new Color(1, 1, 1, 0.22f), 2f, true);                                       // omuzda ışık
        Outline(ci, body);
        // boyun
        var neck = new[] { c + new Vector2(-rx * 0.42f, ry * 0.7f), c + new Vector2(rx * 0.42f, ry * 0.7f), new Vector2(w * 0.5f + rx * 0.5f, sy + h * 0.03f), new Vector2(w * 0.5f - rx * 0.5f, sy + h * 0.03f) };
        ci.DrawColoredPolygon(neck, skinD);
        ci.DrawColoredPolygon(new[] { neck[0], neck[1], neck[1] + new Vector2(0, h * 0.05f), neck[0] + new Vector2(0, h * 0.02f) }, new Color(0, 0, 0, 0.2f)); // çene gölgesi
        // yaka
        if (L.Scarf)
        {
            var sc = new[] { new Vector2(w * 0.3f, sy + h * 0.01f), new Vector2(w * 0.5f, sy - h * 0.03f), new Vector2(w * 0.7f, sy + h * 0.01f), new Vector2(w * 0.62f, sy + h * 0.1f), new Vector2(w * 0.38f, sy + h * 0.1f) };
            ci.DrawColoredPolygon(sc, L.Trim); Outline(ci, sc);
            ci.DrawLine(sc[4] + new Vector2(4, -4), sc[3] + new Vector2(-4, -4), L.Trim.Darkened(0.3f), 2f, true);
        }
        else
        {
            var cl = new[] { new Vector2(w * 0.33f, sy - h * 0.005f), new Vector2(w * 0.5f, sy + h * 0.12f), new Vector2(w * 0.4f, sy + h * 0.16f) };
            var cr = new[] { new Vector2(w * 0.67f, sy - h * 0.005f), new Vector2(w * 0.5f, sy + h * 0.12f), new Vector2(w * 0.6f, sy + h * 0.16f) };
            var cc = L.Collar ? L.Trim : L.Coat.Lightened(0.18f);
            ci.DrawColoredPolygon(cl, cc); ci.DrawColoredPolygon(cr, cc.Darkened(0.2f)); Outline(ci, cl, 1.6f); Outline(ci, cr, 1.6f);
        }
        for (int i = 0; i < L.Rank; i++)
        {
            var rp = new Vector2(w * 0.14f + i * w * 0.045f, sy + h * 0.115f);
            ci.DrawRect(new Rect2(rp, new Vector2(w * 0.03f, h * 0.06f)), new Color(1f, 0.84f, 0.42f));
            ci.DrawRect(new Rect2(rp, new Vector2(w * 0.03f, h * 0.06f)), Ink, false, 1f);
        }

        // --- kulaklar
        foreach (int sgn in new[] { -1, 1 })
        {
            var e = Ellipse(c + new Vector2(sgn * rx * 1.0f, ry * 0.05f), rx * 0.16f, ry * 0.2f, 12);
            ci.DrawColoredPolygon(e, sgn < 0 ? L.Skin : skinD); Outline(ci, e, 1.5f);
        }

        // --- kafa + gölge yüzü + kenar ışığı
        var head = Head(c, rx, ry, L.Jaw);
        ci.DrawColoredPolygon(head, L.Skin);
        var shade = new System.Collections.Generic.List<Vector2>();
        foreach (var p in head) if (p.X > c.X + rx * 0.28f) shade.Add(p);
        if (shade.Count > 2)
        {
            shade.Sort((a, b) => a.Y.CompareTo(b.Y));
            shade.Add(c + new Vector2(rx * 0.3f, ry * 0.95f)); shade.Add(c + new Vector2(rx * 0.52f, ry * 0.2f)); shade.Add(c + new Vector2(rx * 0.3f, -ry * 0.8f));
            ci.DrawColoredPolygon(shade.ToArray(), new Color(skinD.Darkened(0.12f), 0.55f));
        }
        Glow.Disc(ci, c + new Vector2(-rx * 0.42f, ry * 0.32f), rx * 0.34f, new Color(0.95f, 0.45f, 0.4f, 0.16f));   // yanak
        Glow.Disc(ci, c + new Vector2(-rx * 0.3f, -ry * 0.55f), rx * 0.6f, new Color(skinL, 0.4f));                 // alın ışığı
        Outline(ci, head, 2.2f);
        ci.DrawArc(c, rx * 0.93f, Mathf.Pi * 0.85f, Mathf.Pi * 1.3f, 10, new Color(1, 1, 1, 0.3f), 2f, true);

        // --- yaşlılık çizgileri, yara
        if (L.Old)
        {
            ci.DrawLine(c + new Vector2(-rx * 0.5f, -ry * 0.52f), c + new Vector2(rx * 0.4f, -ry * 0.52f), new Color(Ink, 0.3f), 1.2f, true);
            ci.DrawLine(c + new Vector2(-rx * 0.4f, -ry * 0.66f), c + new Vector2(rx * 0.3f, -ry * 0.66f), new Color(Ink, 0.22f), 1.2f, true);
            ci.DrawLine(c + new Vector2(-rx * 0.5f, ry * 0.3f), c + new Vector2(-rx * 0.38f, ry * 0.55f), new Color(Ink, 0.3f), 1.2f, true);
            ci.DrawLine(c + new Vector2(rx * 0.5f, ry * 0.3f), c + new Vector2(rx * 0.38f, ry * 0.55f), new Color(Ink, 0.3f), 1.2f, true);
        }

        // --- gözler
        float ey = c.Y - ry * 0.08f, ex = rx * 0.42f;
        float open = L.Mood switch { Mood.Alarmed => 1.35f, Mood.Tired => 0.55f, Mood.Angry or Mood.Cold or Mood.Smug => 0.7f, Mood.Laugh => 0.4f, _ => 1f };
        float erx = rx * 0.2f, ery = ry * 0.085f * open;
        foreach (int sgn in new[] { -1, 1 })
        {
            if (L.Patch && sgn > 0)
            {
                var pt = Ellipse(new Vector2(c.X + ex, ey), erx * 1.25f, ry * 0.14f, 14);
                ci.DrawColoredPolygon(pt, Ink);
                ci.DrawLine(new Vector2(c.X - rx * 0.9f, ey - ry * 0.55f), new Vector2(c.X + rx * 0.98f, ey + ry * 0.1f), Ink, 2.2f, true);
                continue;
            }
            var ec = new Vector2(c.X + sgn * ex, ey);
            if (L.Mood == Mood.Laugh) { ci.DrawArc(ec + new Vector2(0, ery * 2f), erx, Mathf.Pi * 1.15f, Mathf.Pi * 1.85f, 8, Ink, 2.2f, true); continue; }
            ci.DrawColoredPolygon(Ellipse(ec, erx, ery, 14), new Color(0.97f, 0.96f, 0.93f));
            float ir = Mathf.Min(ery * 1.05f, erx * 0.62f);
            ci.DrawCircle(ec + new Vector2(sgn * erx * 0.06f, 0), ir, L.Eye);
            ci.DrawCircle(ec + new Vector2(sgn * erx * 0.06f, 0), ir * 0.5f, Ink);
            ci.DrawCircle(ec + new Vector2(-ir * 0.35f, -ir * 0.35f), Mathf.Max(1f, ir * 0.28f), Colors.White);
            ci.DrawArc(ec, erx, Mathf.Pi * 1.08f, Mathf.Pi * 1.92f, 10, Ink, 2.4f, true);                              // üst kapak
            ci.DrawArc(ec + new Vector2(0, -ery * 0.4f), erx * 1.05f, Mathf.Pi * 0.2f, Mathf.Pi * 0.8f, 8, new Color(Ink, 0.35f), 1.2f, true);
            if (L.Mood == Mood.Tired || L.Old) ci.DrawArc(ec + new Vector2(0, ery * 0.6f), erx * 1.1f, Mathf.Pi * 0.2f, Mathf.Pi * 0.8f, 8, new Color(Ink, 0.4f), 1.2f, true); // göz altı
        }
        // kaşlar
        float tilt = L.Mood switch { Mood.Angry => 0.42f, Mood.Cold => 0.22f, Mood.Smug => 0.1f, Mood.Worried or Mood.Tired => -0.32f, Mood.Alarmed => -0.2f, _ => 0f };
        float lift = L.Mood switch { Mood.Alarmed => 1.5f, Mood.Happy or Mood.Laugh => 1.15f, Mood.Angry => 0.75f, _ => 1f };
        foreach (int sgn in new[] { -1, 1 })
        {
            var bc = new Vector2(c.X + sgn * ex, ey - ry * 0.2f * lift);
            var d = new Vector2(erx * 1.15f, sgn * tilt * erx * 1.15f);
            if (L.Mood == Mood.Smug && sgn > 0) bc.Y -= ry * 0.06f;
            ci.DrawLine(bc - d, bc + d, hairD.Lerp(Ink, 0.4f), Mathf.Max(2.5f, rx * 0.09f), true);
        }
        // burun
        ci.DrawLine(c + new Vector2(rx * 0.04f, -ry * 0.02f), c + new Vector2(rx * 0.12f, ry * 0.28f), new Color(Ink, 0.45f), 1.6f, true);
        ci.DrawLine(c + new Vector2(rx * 0.12f, ry * 0.28f), c + new Vector2(-rx * 0.06f, ry * 0.31f), new Color(Ink, 0.55f), 1.6f, true);
        ci.DrawLine(c + new Vector2(-rx * 0.03f, 0), c + new Vector2(-rx * 0.01f, ry * 0.22f), new Color(1, 1, 1, 0.3f), 1.5f, true);

        // --- ağız
        var m = c + new Vector2(0, ry * 0.56f);
        switch (L.Mood)
        {
            case Mood.Happy:
                ci.DrawArc(m - new Vector2(0, ry * 0.12f), rx * 0.36f, 0.35f, Mathf.Pi - 0.35f, 12, Ink, 2.2f, true); break;
            case Mood.Laugh:
            {
                var mo = Ellipse(m, rx * 0.34f, ry * 0.15f, 14, 0, Mathf.Pi);
                ci.DrawColoredPolygon(mo, new Color(0.35f, 0.1f, 0.1f));
                ci.DrawRect(new Rect2(m.X - rx * 0.26f, m.Y, rx * 0.52f, ry * 0.045f), new Color(0.97f, 0.96f, 0.93f));
                Outline(ci, mo, 1.8f); break;
            }
            case Mood.Smug:
                ci.DrawPolyline(new[] { m + new Vector2(-rx * 0.26f, ry * 0.02f), m + new Vector2(rx * 0.05f, ry * 0.03f), m + new Vector2(rx * 0.3f, -ry * 0.08f) }, Ink, 2.2f, true); break;
            case Mood.Worried or Mood.Tired:
                ci.DrawArc(m + new Vector2(0, ry * 0.16f), rx * 0.3f, Mathf.Pi + 0.5f, Mathf.Tau - 0.5f, 10, Ink, 2.2f, true);
                if (L.Tear)
                {
                    var t0 = c + new Vector2(-rx * 0.42f, ry * 0.02f);
                    ci.DrawPolyline(new[] { t0, t0 + new Vector2(-rx * 0.04f, ry * 0.3f), t0 + new Vector2(0, ry * 0.52f) }, new Color(0.75f, 0.9f, 1f, 0.85f), 2f, true);
                    ci.DrawCircle(t0 + new Vector2(0, ry * 0.55f), 2.4f, new Color(0.85f, 0.95f, 1f, 0.9f));
                }
                break;
            case Mood.Alarmed:
            {
                var mo = Ellipse(m, rx * 0.15f, ry * 0.1f, 12);
                ci.DrawColoredPolygon(mo, new Color(0.3f, 0.1f, 0.1f)); Outline(ci, mo, 1.8f); break;
            }
            case Mood.Angry:
                ci.DrawArc(m + new Vector2(0, ry * 0.2f), rx * 0.34f, Mathf.Pi + 0.4f, Mathf.Tau - 0.4f, 10, Ink, 2.6f, true);
                ci.DrawRect(new Rect2(m.X - rx * 0.2f, m.Y - ry * 0.035f, rx * 0.4f, ry * 0.04f), new Color(0.97f, 0.96f, 0.93f, 0.9f)); break;
            default:
                ci.DrawLine(m - new Vector2(rx * 0.24f, 0), m + new Vector2(rx * 0.24f, 0), Ink, 2.2f, true);
                ci.DrawLine(m + new Vector2(-rx * 0.1f, ry * 0.09f), m + new Vector2(rx * 0.1f, ry * 0.09f), new Color(Ink, 0.3f), 1.4f, true); break;
        }

        // --- sakal, bıyık, yara
        if (L.Beard)
        {
            var b = new System.Collections.Generic.List<Vector2>();
            foreach (var p in head) if (p.Y > c.Y + ry * 0.42f) b.Add(p);
            b.Sort((a, q) => a.X.CompareTo(q.X));
            b.Add(c + new Vector2(rx * 0.3f, ry * 0.42f)); b.Add(m + new Vector2(rx * 0.34f, ry * 0.16f)); b.Add(m + new Vector2(-rx * 0.34f, ry * 0.16f)); b.Add(c + new Vector2(-rx * 0.3f, ry * 0.42f));
            ci.DrawColoredPolygon(b.ToArray(), new Color(L.HairCol, 0.92f));
        }
        if (L.Moustache || L.Beard)
        {
            ci.DrawLine(m + new Vector2(-rx * 0.34f, -ry * 0.06f), m + new Vector2(0, -ry * 0.14f), L.HairCol, Mathf.Max(3f, rx * 0.12f), true);
            ci.DrawLine(m + new Vector2(rx * 0.34f, -ry * 0.06f), m + new Vector2(0, -ry * 0.14f), hairD.Lerp(L.HairCol, 0.5f), Mathf.Max(3f, rx * 0.12f), true);
        }
        if (L.Scar) ci.DrawPolyline(new[] { c + new Vector2(-rx * 0.62f, -ry * 0.45f), c + new Vector2(-rx * 0.5f, 0), c + new Vector2(-rx * 0.58f, ry * 0.4f) }, new Color(0.75f, 0.35f, 0.32f), 2f, true);

        // --- saç
        switch (L.Style)
        {
            case Hair.Crop:
            {
                var hp = Ellipse(c + new Vector2(0, -ry * 0.25f), rx * 1.06f, ry * 0.85f, 18, Mathf.Pi, Mathf.Tau);
                ci.DrawColoredPolygon(hp, L.HairCol); Outline(ci, hp);
                ci.DrawArc(c + new Vector2(-rx * 0.2f, -ry * 0.35f), rx * 0.6f, Mathf.Pi * 1.1f, Mathf.Pi * 1.6f, 8, new Color(hairL, 0.7f), 2.5f, true);
                break;
            }
            case Hair.Swoop:
            {
                var hp = new[] { c + new Vector2(-rx * 1.08f, -ry * 0.05f), c + new Vector2(-rx * 1.05f, -ry * 0.8f), c + new Vector2(-rx * 0.3f, -ry * 1.28f), c + new Vector2(rx * 0.7f, -ry * 1.15f), c + new Vector2(rx * 1.1f, -ry * 0.55f), c + new Vector2(rx * 1.05f, -ry * 0.02f), c + new Vector2(rx * 0.8f, -ry * 0.5f), c + new Vector2(rx * 0.1f, -ry * 0.72f), c + new Vector2(-rx * 0.7f, -ry * 0.42f) };
                ci.DrawColoredPolygon(hp, L.HairCol); Outline(ci, hp);
                ci.DrawPolyline(new[] { c + new Vector2(-rx * 0.6f, -ry * 0.75f), c + new Vector2(0, -ry * 1.02f), c + new Vector2(rx * 0.55f, -ry * 0.9f) }, new Color(hairL, 0.7f), 2.5f, true);
                if (L.GreyLock > 0.02f)
                {
                    // gri tutam: alnın sağından başlar, büyüdükçe perçemin içine doğru genişler
                    float g = Mathf.Clamp(L.GreyLock, 0f, 1f);
                    var grey = new Color(0.74f, 0.75f, 0.79f);
                    var a0 = c + new Vector2(rx * 0.72f, -ry * 0.55f); var a1 = c + new Vector2(rx * 0.62f, -ry * 1.1f);
                    var lp = new[] { a0, a1, a1 + new Vector2(-rx * (0.14f + 0.5f * g), ry * 0.04f), a0 + new Vector2(-rx * (0.1f + 0.42f * g), -ry * 0.12f) };
                    ci.DrawColoredPolygon(lp, grey);
                    ci.DrawPolyline(new[] { lp[1], lp[0] }, new Color(1f, 1f, 1f, 0.6f), 1.5f, true);
                    ci.DrawPolyline(new[] { lp[2], lp[3] }, new Color(0.45f, 0.46f, 0.5f), 1.5f, true);
                }
                break;
            }
            case Hair.Long:
            {
                var hp = new[] { c + new Vector2(-rx * 1.15f, ry * 0.5f), c + new Vector2(-rx * 1.12f, -ry * 0.7f), c + new Vector2(-rx * 0.2f, -ry * 1.25f), c + new Vector2(rx * 0.75f, -ry * 1.1f), c + new Vector2(rx * 1.15f, -ry * 0.5f), c + new Vector2(rx * 1.15f, ry * 0.5f), c + new Vector2(rx * 0.92f, -ry * 0.35f), c + new Vector2(rx * 0.2f, -ry * 0.78f), c + new Vector2(-rx * 0.55f, -ry * 0.55f), c + new Vector2(-rx * 0.92f, -ry * 0.1f) };
                ci.DrawColoredPolygon(hp, L.HairCol); Outline(ci, hp);
                ci.DrawPolyline(new[] { c + new Vector2(-rx * 0.8f, -ry * 0.6f), c + new Vector2(-rx * 0.1f, -ry * 1.02f), c + new Vector2(rx * 0.6f, -ry * 0.85f) }, new Color(hairL, 0.7f), 2.5f, true);
                break;
            }
            case Hair.Bun:
            {
                var bun = Ellipse(c + new Vector2(rx * 0.15f, -ry * 1.3f), rx * 0.42f, ry * 0.3f, 14);
                ci.DrawColoredPolygon(bun, L.HairCol); Outline(ci, bun);
                var hp = Ellipse(c + new Vector2(0, -ry * 0.3f), rx * 1.05f, ry * 0.8f, 18, Mathf.Pi, Mathf.Tau);
                ci.DrawColoredPolygon(hp, L.HairCol); Outline(ci, hp);
                ci.DrawArc(c + new Vector2(-rx * 0.2f, -ry * 0.4f), rx * 0.6f, Mathf.Pi * 1.1f, Mathf.Pi * 1.6f, 8, new Color(hairL, 0.7f), 2.5f, true);
                break;
            }
            case Hair.Receding:
            {
                foreach (int sgn in new[] { -1, 1 })
                {
                    var hp = new[] { c + new Vector2(sgn * rx * 1.08f, ry * 0.1f), c + new Vector2(sgn * rx * 1.1f, -ry * 0.6f), c + new Vector2(sgn * rx * 0.55f, -ry * 1.02f), c + new Vector2(sgn * rx * 0.72f, -ry * 0.45f) };
                    ci.DrawColoredPolygon(hp, sgn < 0 ? L.HairCol : hairD.Lerp(L.HairCol, 0.5f)); Outline(ci, hp, 1.6f);
                }
                break;
            }
            case Hair.Cap:
            {
                var cap = Ellipse(c + new Vector2(0, -ry * 0.42f), rx * 1.12f, ry * 0.82f, 18, Mathf.Pi, Mathf.Tau);
                ci.DrawColoredPolygon(cap, L.Trim); Outline(ci, cap);
                var brim = new[] { c + new Vector2(-rx * 1.2f, -ry * 0.42f), c + new Vector2(rx * 1.2f, -ry * 0.42f), c + new Vector2(rx * 1.3f, -ry * 0.3f), c + new Vector2(-rx * 1.3f, -ry * 0.3f) };
                ci.DrawColoredPolygon(brim, L.Trim.Darkened(0.3f)); Outline(ci, brim, 1.8f);
                ci.DrawCircle(c + new Vector2(0, -ry * 0.75f), rx * 0.12f, new Color(1f, 0.84f, 0.42f));
                ci.DrawArc(c + new Vector2(-rx * 0.3f, -ry * 0.6f), rx * 0.5f, Mathf.Pi * 1.1f, Mathf.Pi * 1.5f, 8, new Color(1, 1, 1, 0.3f), 2.5f, true);
                break;
            }
            case Hair.Mohawk:
            {
                var hp = new[] { c + new Vector2(-rx * 0.25f, -ry * 0.85f), c + new Vector2(-rx * 0.1f, -ry * 1.55f), c + new Vector2(rx * 0.25f, -ry * 1.45f), c + new Vector2(rx * 0.3f, -ry * 0.85f) };
                ci.DrawColoredPolygon(hp, L.HairCol); Outline(ci, hp);
                break;
            }
        }

        // --- aksesuar
        if (L.Visor)
        {
            var v = new[] { new Vector2(c.X - rx * 1.02f, ey - ry * 0.16f), new Vector2(c.X + rx * 1.02f, ey - ry * 0.16f), new Vector2(c.X + rx * 0.95f, ey + ry * 0.14f), new Vector2(c.X - rx * 0.95f, ey + ry * 0.14f) };
            ci.DrawColoredPolygon(v, new Color(0.3f, 0.75f, 0.95f, 0.42f)); Outline(ci, v, 1.6f);
            ci.DrawLine(v[0] + new Vector2(4, 3), v[1] + new Vector2(-rx, 3), new Color(1, 1, 1, 0.5f), 1.5f, true);
        }
        if (L.Earpiece)
        {
            ci.DrawCircle(c + new Vector2(-rx * 1.05f, ry * 0.05f), rx * 0.15f, new Color(0.3f, 0.3f, 0.34f));
            ci.DrawArc(c + new Vector2(-rx * 1.05f, ry * 0.05f), rx * 0.15f, 0, Mathf.Tau, 12, Ink, 1.5f, true);
            ci.DrawLine(c + new Vector2(-rx * 1.0f, ry * 0.15f), c + new Vector2(-rx * 0.5f, ry * 0.52f), new Color(0.3f, 0.3f, 0.34f), 2.5f, true);
            ci.DrawCircle(c + new Vector2(-rx * 0.5f, ry * 0.52f), 2.5f, new Color(0.4f, 1f, 0.5f));
        }
        ci.DrawRect(new Rect2(Vector2.Zero, size), Ink, false, 2);
    }

    // ------------------------------------------------------------------ uzaylı konuşanlar
    private static void Backdrop(CanvasItem ci, Vector2 size, Color bg, Vector2 lightAt, float k = 0.8f)
    {
        ci.DrawRect(new Rect2(Vector2.Zero, size), bg.Darkened(0.45f));
        Glow.Disc(ci, lightAt, size.X * 0.8f, new Color(bg.Lightened(0.3f), k));
    }

    private static void Poly(CanvasItem ci, Color col, params Vector2[] pts) { ci.DrawColoredPolygon(pts, col); }
    private static void PolyInk(CanvasItem ci, Color col, float w, params Vector2[] pts) { ci.DrawColoredPolygon(pts, col); Outline(ci, pts, w); }

    /// <summary>Eş ölçülü küp: üst yüz açık, sol orta, sağ koyu (ışık sol üstten).</summary>
    private static void Cube(CanvasItem ci, Vector2 c, float sz, bool white)
    {
        var top = white ? new Color(0.97f, 0.97f, 0.94f) : new Color(0.26f, 0.27f, 0.3f);
        var left = white ? new Color(0.8f, 0.8f, 0.78f) : new Color(0.14f, 0.15f, 0.17f);
        var right = white ? new Color(0.6f, 0.6f, 0.6f) : new Color(0.06f, 0.06f, 0.08f);
        float hx = sz * 0.866f, hy = sz * 0.5f;
        var t0 = c + new Vector2(0, -sz); var t1 = c + new Vector2(hx, -hy); var t2 = c; var t3 = c + new Vector2(-hx, -hy);
        var b1 = c + new Vector2(hx, hy); var b2 = c + new Vector2(0, sz); var b3 = c + new Vector2(-hx, hy);
        Poly(ci, top, t0, t1, t2, t3); Poly(ci, left, t3, t2, b2, b3); Poly(ci, right, t2, t1, b1, b2);
        Outline(ci, new[] { t0, t1, b1, b2, b3, t3 }, 1.8f);
        ci.DrawLine(t3, t2, Ink, 1.2f, true); ci.DrawLine(t2, t1, Ink, 1.2f, true); ci.DrawLine(t2, b2, Ink, 1.2f, true);
    }

    /// <summary>Uzaylı portresi; tanımadığı konuşanda false döner. İfade anahtarları hikâye verisiyle aynıdır.</summary>
    public static bool Alien(CanvasItem ci, Vector2 size, string who, string expr, float t)
    {
        float w = size.X, h = size.Y; var c = new Vector2(w * 0.5f, h * 0.46f); float r = w * 0.24f;
        switch (who)
        {
            case "tally": case "one":
            {
                // Sayıcılar: siyah beyaz küpler, kırmızı tarama; "one" tek büyük küp
                Backdrop(ci, size, new Color(0.2f, 0.2f, 0.22f), new Vector2(w * 0.4f, h * 0.3f), 0.6f);
                for (int gy = 0; gy < 7; gy++) for (int gx = 0; gx < 6; gx++)
                    if ((gx + gy) % 2 == 0) ci.DrawRect(new Rect2(gx * w / 6f, gy * h / 7f, w / 6f, h / 7f), new Color(1, 1, 1, 0.025f));
                if (who == "one")
                {
                    Cube(ci, c + new Vector2(0, r * 0.2f), r * 1.35f, true);
                    Glow.Disc(ci, c + new Vector2(0, r * 0.2f), r * 0.5f, expr == "warm" ? new Color(1f, 0.75f, 0.35f, 0.9f) : new Color(1f, 0.2f, 0.15f, 0.7f), Glow.Hot);
                }
                else
                {
                    float s = r * 0.62f, hx = s * 0.866f;
                    float bob = Mathf.Sin(t * 1.4f) * 2f;
                    (float X, float Y, bool W)[] cubes = { (-2, 1.5f, false), (0, 1.5f, true), (2, 1.5f, false), (-1, 0, true), (1, 0, false), (0, -1.5f, true) };
                    foreach (var q in cubes) Cube(ci, c + new Vector2(q.X * hx, q.Y * s + r * 0.75f + (q.Y < 0 ? bob : 0)), s, q.W);
                    var eye = c + new Vector2(0, -s * 1.5f + r * 0.75f - s * 0.5f + bob);
                    Glow.Disc(ci, eye, s * 0.7f, new Color(1f, 0.2f, 0.15f, expr is "alarm" or "count" ? 1f : 0.75f), Glow.Hot);
                    ci.DrawCircle(eye, 2.5f, new Color(1f, 0.85f, 0.8f));
                }
                float scan = Mathf.PosMod(t * 0.45f, 1.3f) - 0.15f;
                ci.DrawRect(new Rect2(0, h * scan, w, 2f), new Color(1f, 0.18f, 0.15f, 0.85f));
                ci.DrawRect(new Rect2(0, h * scan - 14f, w, 14f), new Color(1f, 0.18f, 0.15f, 0.07f));
                break;
            }
            case "dort_can":
            {
                // Orun: yontulmuş turkuaz kristal baş, içinde ışık, taçta dört çan
                Backdrop(ci, size, new Color(0.08f, 0.32f, 0.34f), new Vector2(w * 0.4f, h * 0.3f));
                var mantle = new[] { new Vector2(w * 0.06f, h), new Vector2(w * 0.2f, h * 0.76f), new Vector2(w * 0.5f, h * 0.68f), new Vector2(w * 0.8f, h * 0.76f), new Vector2(w * 0.94f, h) };
                PolyInk(ci, new Color(0.36f, 0.24f, 0.56f), 2f, mantle);
                Poly(ci, new Color(0, 0, 0, 0.25f), new Vector2(w * 0.5f, h * 0.68f), mantle[3], mantle[4], new Vector2(w * 0.56f, h));
                for (int i = 0; i < 4; i++) ci.DrawLine(new Vector2(w * (0.26f + i * 0.16f), h * 0.8f), new Vector2(w * (0.22f + i * 0.19f), h), new Color(0.6f, 0.45f, 0.85f, 0.5f), 1.5f, true);
                var top = c + new Vector2(0, -r * 1.55f); var bot = c + new Vector2(0, r * 1.15f); var lf = c + new Vector2(-r * 0.82f, -r * 0.1f); var rt = c + new Vector2(r * 0.82f, -r * 0.1f);
                var mid = c + new Vector2(-r * 0.12f, -r * 0.2f);
                Poly(ci, new Color(0.62f, 0.95f, 0.9f), top, mid, lf); Poly(ci, new Color(0.4f, 0.8f, 0.78f), lf, mid, bot);
                Poly(ci, new Color(0.3f, 0.66f, 0.68f), top, rt, mid); Poly(ci, new Color(0.18f, 0.48f, 0.52f), mid, rt, bot);
                Outline(ci, new[] { top, rt, bot, lf }, 2.2f);
                ci.DrawLine(top, mid, new Color(Ink, 0.5f), 1.2f, true); ci.DrawLine(mid, bot, new Color(Ink, 0.5f), 1.2f, true); ci.DrawLine(lf, mid, new Color(Ink, 0.35f), 1.2f, true); ci.DrawLine(mid, rt, new Color(Ink, 0.35f), 1.2f, true);
                var core = expr is "bright" ? new Color(1f, 1f, 0.8f, 1f) : expr is "dim" ? new Color(0.3f, 0.6f, 0.6f, 0.5f) : new Color(0.85f, 1f, 1f, 0.85f);
                Glow.Disc(ci, mid, r * (0.55f + 0.06f * Mathf.Sin(t * 2f)), core, Glow.Hot);
                for (int i = 0; i < 4; i++)
                {
                    var hang = top + new Vector2((i - 1.5f) * r * 0.42f, r * 0.18f + Mathf.Abs(i - 1.5f) * r * 0.22f);
                    float sway = Mathf.Sin(t * 1.6f + i) * 2.5f;
                    var bell = hang + new Vector2(sway, r * 0.34f);
                    ci.DrawLine(hang, bell, new Color(0.85f, 1f, 0.95f, 0.6f), 1.2f, true);
                    PolyInk(ci, new Color(0.95f, 0.85f, 0.45f), 1.4f, bell + new Vector2(-4, 6), bell + new Vector2(-2.5f, -3), bell + new Vector2(2.5f, -3), bell + new Vector2(4, 6));
                }
                break;
            }
            case "choir":
            {
                // Tuz Korosu: krem tuz kristali kümesi, içten sıcak ışık
                Backdrop(ci, size, new Color(0.4f, 0.22f, 0.06f), c, 0.9f);
                float glow = 0.6f + 0.4f * Mathf.Sin(t * 2.3f);
                Glow.Disc(ci, c, r * 1.9f, new Color(1f, 0.8f, 0.4f, 0.4f * glow), Glow.Hot);
                var baseP = c + new Vector2(0, r * 1.1f);
                for (int i = 0; i < 7; i++)
                {
                    float a = -Mathf.Pi / 2 + (i - 3) * 0.36f; float len = r * (1.3f + (i % 3) * 0.45f - Mathf.Abs(i - 3) * 0.12f);
                    var dir = Vector2.FromAngle(a); var side = dir.Orthogonal() * r * 0.2f;
                    var root = baseP + new Vector2((i - 3) * r * 0.2f, 0); var tip = root + dir * len; var sh = root + dir * len * 0.82f;
                    Poly(ci, new Color(0.98f, 0.96f, 0.88f), root - side, sh - side, tip, root + dir * len * 0.5f);
                    Poly(ci, new Color(0.78f, 0.72f, 0.6f), root + side, sh + side, tip, root + dir * len * 0.5f);
                    Outline(ci, new[] { root - side, sh - side, tip, sh + side, root + side }, 1.6f);
                }
                Glow.Disc(ci, baseP + new Vector2(0, -r * 0.5f), r * 0.55f, new Color(1f, 0.95f, 0.7f, glow), Glow.Hot);
                for (int i = 0; i < 9; i++) { float u = Mathf.PosMod(t * 0.12f + i * 0.11f, 1f); ci.DrawCircle(new Vector2(w * (0.15f + 0.08f * i), h * (0.9f - u * 0.8f)), 1.3f, new Color(1f, 0.95f, 0.8f, 0.6f * Mathf.Sin(u * Mathf.Pi))); }
                break;
            }
            case "debt":
            {
                // Borç Bekçisi: kahve başlık, yüz yerine dokuz göz, arkada defter çizgileri
                Backdrop(ci, size, new Color(0.34f, 0.24f, 0.13f), new Vector2(w * 0.4f, h * 0.3f), 0.6f);
                for (int y = 0; y < 11; y++) ci.DrawLine(new Vector2(6, 8 + y * h / 11f), new Vector2(w - 6, 8 + y * h / 11f), new Color(0.75f, 0.62f, 0.42f, 0.2f), 1);
                ci.DrawLine(new Vector2(w * 0.16f, 0), new Vector2(w * 0.16f, h), new Color(0.8f, 0.35f, 0.3f, 0.25f), 1);
                var hood = new[] { new Vector2(w * 0.04f, h), new Vector2(w * 0.2f, h * 0.55f), new Vector2(w * 0.36f, h * 0.2f), new Vector2(w * 0.5f, h * 0.1f), new Vector2(w * 0.64f, h * 0.2f), new Vector2(w * 0.8f, h * 0.55f), new Vector2(w * 0.96f, h) };
                PolyInk(ci, new Color(0.46f, 0.31f, 0.2f), 2.2f, hood);
                Poly(ci, new Color(0, 0, 0, 0.28f), hood[3], hood[4], hood[5], hood[6], new Vector2(w * 0.55f, h));
                ci.DrawLine(hood[2] + new Vector2(3, 3), hood[1] + new Vector2(4, 0), new Color(1, 1, 1, 0.18f), 2f, true);
                var face = Ellipse(c + new Vector2(0, r * 0.1f), r * 0.95f, r * 1.2f, 22);
                ci.DrawColoredPolygon(face, new Color(0.07f, 0.05f, 0.05f)); Outline(ci, face, 2f);
                (float X, float Y, float S)[] eyes = { (0, -0.55f, 1.2f), (-0.5f, -0.3f, 1f), (0.5f, -0.3f, 1f), (-0.25f, 0.05f, 0.85f), (0.25f, 0.05f, 0.85f), (-0.55f, 0.4f, 0.7f), (0, 0.42f, 1f), (0.55f, 0.4f, 0.7f), (0, 0.85f, 0.6f) };
                for (int i = 0; i < eyes.Length; i++)
                {
                    var e = c + new Vector2(eyes[i].X * r, eyes[i].Y * r + r * 0.1f); float er = 4.2f * eyes[i].S * w / 104f;
                    bool blink = ((int)(t * 1.7f) + i * 3) % 11 == 0;
                    Glow.Disc(ci, e, er * 2.6f, new Color(1f, 0.85f, 0.5f, 0.3f));
                    if (blink) { ci.DrawLine(e - new Vector2(er, 0), e + new Vector2(er, 0), new Color(0.95f, 0.9f, 0.7f), 1.5f, true); continue; }
                    ci.DrawCircle(e, er, new Color(0.96f, 0.9f, 0.7f));
                    ci.DrawCircle(e + new Vector2(Mathf.Sin(t * 0.7f) * er * 0.25f, 0), er * 0.45f, Ink);
                }
                break;
            }
            case "slow":
            {
                // Yavaş Olan: bir gezegenin kabuğu; ufuk, ağır çatlaklar, ince atmosfer
                Backdrop(ci, size, new Color(0.06f, 0.08f, 0.14f), new Vector2(w * 0.5f, h * 0.9f), 0.5f);
                for (int i = 0; i < 14; i++) ci.DrawCircle(new Vector2(w * Mathf.PosMod(i * 0.377f, 1f), h * 0.5f * Mathf.PosMod(i * 0.613f, 1f)), 1f + (i % 3) * 0.4f, new Color(1, 1, 1, 0.5f));
                var pc = new Vector2(w / 2, h * 1.45f); float pr = h * 0.98f;
                var seg = new System.Collections.Generic.List<Vector2> { new(0, h), };
                for (int i = 0; i <= 24; i++) { float a = Mathf.Pi * (1.2f + 0.6f * i / 24f); var q = pc + Vector2.FromAngle(a) * pr; seg.Add(new Vector2(Mathf.Clamp(q.X, 0, w), Mathf.Min(q.Y, h))); }
                seg.Add(new Vector2(w, h));
                ci.DrawColoredPolygon(seg.ToArray(), new Color(0.44f, 0.44f, 0.48f));
                Glow.Disc(ci, new Vector2(w * 0.3f, h * 0.62f), w * 0.4f, new Color(0.75f, 0.76f, 0.82f, 0.35f));
                for (int i = 0; i < 6; i++)
                {
                    float a = -Mathf.Pi / 2 + (i - 2.5f) * 0.11f;
                    var p0 = pc + Vector2.FromAngle(a) * pr * 0.995f; var p1 = pc + Vector2.FromAngle(a + 0.02f * (i % 2 == 0 ? 1 : -1)) * pr * (0.9f - 0.02f * (i % 3));
                    ci.DrawLine(p0, new Vector2(p1.X, Mathf.Min(p1.Y, h)), new Color(0.2f, 0.2f, 0.24f), 2f, true);
                    Glow.Disc(ci, p0.Lerp(p1, 0.5f), 7f, new Color(1f, 0.6f, 0.3f, 0.2f + 0.15f * Mathf.Sin(t * 0.3f + i)), Glow.Hot);
                }
                ci.DrawArc(pc, pr, Mathf.Pi * 1.3f, Mathf.Pi * 1.7f, 28, new Color(0.7f, 0.82f, 1f, 0.55f), 2.5f, true);
                ci.DrawArc(pc, pr + 5f, Mathf.Pi * 1.3f, Mathf.Pi * 1.7f, 28, new Color(0.7f, 0.82f, 1f, 0.18f), 6f, true);
                break;
            }
            case "carrier":
            {
                // Taşıyıcı: mor-gri başlık, içi boş; boşlukta tek yıldız
                Backdrop(ci, size, new Color(0.16f, 0.13f, 0.22f), new Vector2(w * 0.4f, h * 0.3f), 0.6f);
                var hood = new[] { new Vector2(w * 0.02f, h), new Vector2(w * 0.16f, h * 0.6f), new Vector2(w * 0.26f, h * 0.26f), new Vector2(w * 0.5f, h * 0.06f), new Vector2(w * 0.74f, h * 0.26f), new Vector2(w * 0.84f, h * 0.6f), new Vector2(w * 0.98f, h) };
                PolyInk(ci, new Color(0.34f, 0.3f, 0.42f), 2.2f, hood);
                Poly(ci, new Color(0, 0, 0, 0.3f), hood[3], hood[4], hood[5], hood[6], new Vector2(w * 0.56f, h));
                ci.DrawLine(hood[2] + new Vector2(3, 2), hood[1] + new Vector2(4, 0), new Color(1, 1, 1, 0.2f), 2f, true);
                for (int i = 0; i < 3; i++) ci.DrawLine(new Vector2(w * (0.3f + i * 0.2f), h * 0.86f), new Vector2(w * (0.26f + i * 0.24f), h), new Color(Ink, 0.4f), 1.5f, true);
                var voidP = Ellipse(c + new Vector2(0, r * 0.05f), r * 0.98f, r * 1.25f, 22);
                ci.DrawColoredPolygon(voidP, new Color(0.02f, 0.02f, 0.035f)); Outline(ci, voidP, 2f);
                float tw = 0.5f + 0.5f * Mathf.Sin(t * 1.1f);
                var star = c + new Vector2(0, -r * 0.05f);
                Glow.Disc(ci, star, r * (0.5f + 0.12f * tw), new Color(0.8f, 0.86f, 1f, 0.5f + 0.3f * tw), Glow.Hot);
                Glow.Streak(ci, star + Vector2.Right * r * 0.5f, Vector2.Right, r, 1.6f, new Color(0.9f, 0.94f, 1f, 0.7f), Glow.Hot);
                Glow.Streak(ci, star + Vector2.Down * r * 0.5f, Vector2.Down, r, 1.6f, new Color(0.9f, 0.94f, 1f, 0.7f), Glow.Hot);
                ci.DrawCircle(star, 2.2f, Colors.White);
                break;
            }
            default: return false;
        }
        ci.DrawRect(new Rect2(Vector2.Zero, size), Ink, false, 2);
        return true;
    }
}
