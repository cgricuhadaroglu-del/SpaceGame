using System.Collections.Generic;
using Godot;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>
/// v0.55 istasyon ırk imzası: her ırkın istasyonu uzaktan silüetinden tanınır.
/// kehribar: yük konteynerleri, vinç, makas kollar (ortak katmanlar) + uyarı fenerleri;
/// mavi: ince ışıklı yörünge yayları ve üstünde gezen düğümler, kapsül bölmeler;
/// korsan: düzensiz kollar, kaynaklı hurda levhaları, zincirli kaya, dışa bakan mahmuzlar, titrek ışık;
/// orun: yapraklar (ortak katman), nabız atan keseler, süzülen sporlar;
/// kül: dışa uzanan bazalt dikenler, kor çatlağı, dönen kor halkası, savrulan korlar;
/// sayıcılar (orgu): daire yerine kare küp çerçevesi, çevrede adım adım sayan kırmızı hücre, tarama çizgisi.
/// Çekirdek sprite (Kehribar paletiyle çizilmiş Blender seti) ırk rengine çalışma anında boyanır (RaceTinted), yeni dosya yok.
/// </summary>
public partial class WorldDecor
{
    private static readonly Dictionary<string, ShipArt.Entry> TintCache = new();

    /// <summary>Sıcak (turuncu/bej) pikselleri ırk tonuna çevirir; mavi panel, yeşil cam gibi öteki tonlara dokunmaz.</summary>
    private static ShipArt.Entry RaceTinted(ShipArt.Entry src, string id, string style)
    {
        // ton (0-1), doygunluk çarpanı, parlaklık çarpanı
        (float h, float s, float v)? map = style switch
        {
            "mavi" => (0.585f, 0.8f, 1.0f),
            "korsan" => (0.015f, 0.95f, 0.78f),
            "orun" => (0.46f, 0.85f, 0.95f),
            "kul" => (0.03f, 0.4f, 0.5f),
            "orgu" => (0.6f, 0.05f, 1.12f),
            _ => null,
        };
        if (map is null || id.Contains("alien")) return src;
        string key = id + "|" + style;
        if (TintCache.TryGetValue(key, out var hit)) return hit;
        var res = src;
        try
        {
            var img = src.Lit.DiffuseTexture.GetImage();
            if (img is not null && !img.IsEmpty())
            {
                if (img.IsCompressed()) img.Decompress();
                img.Convert(Image.Format.Rgba8);
                var (th, ts, tv) = map.Value;
                int w = img.GetWidth(), hgt = img.GetHeight();
                for (int y = 0; y < hgt; y++)
                    for (int x = 0; x < w; x++)
                    {
                        var px = img.GetPixel(x, y);
                        if (px.A < 0.02f) continue;
                        px.ToHsv(out float hh, out float ss, out float vv);
                        bool warm = ss > 0.1f && (hh < 0.17f || hh > 0.96f);
                        if (warm) px = Color.FromHsv(th, Mathf.Clamp(ss * ts, 0, 1), Mathf.Clamp(vv * tv, 0, 1), px.A);
                        else if (style == "kul") px = new Color(px.R * 0.6f, px.G * 0.55f, px.B * 0.58f, px.A);
                        img.SetPixel(x, y, px);
                    }
                var lit = new CanvasTexture
                {
                    DiffuseTexture = ImageTexture.CreateFromImage(img),
                    NormalTexture = src.Lit.NormalTexture,
                    TextureFilter = CanvasItem.TextureFilterEnum.Linear,
                };
                res = new ShipArt.Entry(lit, src.Emit, src.Damaged);
            }
        }
        catch (System.Exception) { res = src; }
        TintCache[key] = res;
        return res;
    }

    /// <summary>Kol boyunca dizili yük konteynerleri (yakın zum); biri ağır ağır kol üstünde taşınır.</summary>
    private void DrawArmCargo(Vector2 a, Vector2 b, float w, StationLook lk, int seed, float t)
    {
        var d = (b - a).Normalized(); var o = d.Orthogonal();
        float len = (b - a).Length();
        int n = Mathf.Max(2, (int)(len / (w * 1.5f)));
        Color[] cols = lk.Checker
            ? new[] { new Color(0.9f, 0.9f, 0.92f), new Color(0.12f, 0.12f, 0.14f) }
            : new[] { lk.Accent.Lerp(lk.Hull, 0.25f), lk.Hull.Lightened(0.2f), new Color(0.25f, 0.5f, 0.52f), lk.Hull.Darkened(0.25f) };
        for (int side = -1; side <= 1; side += 2)
            for (int k = 0; k < n; k++)
            {
                int h = (seed * 13 + k * 7 + side * 3) & 0xff;
                if (h % 3 == 0) continue; // boş yuva
                var p = a.Lerp(b, (k + 0.5f) / n) + o * side * w * 1.75f;
                var q = new[] { p - d * w * 0.6f - o * w * 0.45f, p + d * w * 0.6f - o * w * 0.45f, p + d * w * 0.6f + o * w * 0.45f, p - d * w * 0.6f + o * w * 0.45f, p - d * w * 0.6f - o * w * 0.45f };
                DrawColoredPolygon(q[..4], cols[h % cols.Length]);
                DrawLine(p - o * w * 0.45f, p + o * w * 0.45f, new Color(0, 0, 0, 0.3f), 1f);
                DrawPolyline(q, lk.Ink, 1.2f, true);
            }
        // taşıyıcı araba: kol üstünde gidip gelen konteyner
        float u = 0.5f + 0.5f * Mathf.Sin(t * 0.25f + seed);
        var cp = a.Lerp(b, u);
        DrawRect(new Rect2(cp - new Vector2(w * 0.5f, w * 0.5f), new Vector2(w, w)), lk.Ink);
        DrawRect(new Rect2(cp - new Vector2(w * 0.36f, w * 0.36f), new Vector2(w * 0.72f, w * 0.72f)), cols[0].Lightened(0.15f));
        DrawCircle(cp, w * 0.12f, Gfx.Hot(new Color(1f, 0.8f, 0.3f), 2f));
    }

    private void DrawRaceBack(Station st, Vector2 c, float r, int L, StationLook lk, Vector2 lightDir, float t, float baseRot, bool close)
    {
        uint seed = (uint)st.Id.GetHashCode();
        if (lk.Ember)
        {
            // bazalt dikenler: dışa uzanan koyu üçgenler, ortasında ışıyan çatlak
            int n = 6 + 2 * L;
            for (int k = 0; k < n; k++)
            {
                float a = baseRot + (k + 0.5f) * Mathf.Tau / n + 0.05f * Mathf.Sin(k * 3.1f); // kolların arasına düşer
                var d = Vector2.FromAngle(a); var o = d.Orthogonal();
                float len = r * (0.75f + 0.14f * L) * (k % 2 == 0 ? 1f : 0.62f);
                var b0 = c + d * r * 0.55f; var tip = b0 + d * len;
                float wd = r * (k % 2 == 0 ? 0.15f : 0.1f);
                var tri = new[] { b0 - o * wd, tip, b0 + o * wd };
                float lit = Mathf.Clamp(-o.Dot(lightDir), -1, 1);
                DrawColoredPolygon(tri, lk.Hull.Darkened(0.25f));
                DrawColoredPolygon(new[] { b0, tip, b0 + o * wd * Mathf.Sign(lit == 0 ? 1 : lit) }, lk.Hull.Lightened(0.12f));
                DrawPolyline(new[] { tri[0], tri[1], tri[2], tri[0] }, lk.Ink, Mathf.Max(1.5f, r * 0.012f), true);
                float glow = 1.3f + 0.6f * Mathf.Sin(t * 1.3f + k * 1.9f);
                var m0 = b0 + d * len * 0.1f; var m1 = b0 + d * len * 0.45f + o * wd * 0.25f; var m2 = b0 + d * len * 0.8f;
                DrawPolyline(new[] { m0, m1, m2 }, Gfx.Hot(new Color(1f, 0.42f, 0.12f, 0.9f), glow), Mathf.Max(1.5f, r * 0.014f), true);
                if (k % 2 == 0) Glow.Disc(this, tip, r * 0.09f, new Color(1f, 0.4f, 0.12f, 0.35f + 0.2f * Mathf.Sin(t * 2 + k)), Glow.Hot);
            }
            // dönen kor halkası: kesikli kızgın yaylar
            float rr = r * (1.0f + 0.05f * L);
            DrawArc(c, rr, 0, Mathf.Tau, 72, lk.Ink, r * 0.07f, true);
            DrawArc(c, rr, 0, Mathf.Tau, 72, lk.Hull.Darkened(0.1f), r * 0.045f, true);
            int segs = 8 + 2 * L;
            for (int k = 0; k < segs; k++)
            {
                float a0 = t * 0.05f + k * Mathf.Tau / segs;
                float heat = 0.5f + 0.5f * Mathf.Sin(t * 0.9f + k * 2.3f);
                DrawArc(c, rr, a0, a0 + Mathf.Tau / segs * 0.55f, 8, Gfx.Hot(new Color(1f, 0.38f + 0.2f * heat, 0.1f, 0.55f + 0.45f * heat), 1.2f + heat), r * 0.02f, true);
            }
        }
        else if (lk.Checker)
        {
            // kare küp çerçevesi: daire yerine kare; köşelerde büyük küp, seviye 3+ ikinci çerçeve
            for (int ring = 0; ring < (L >= 3 ? 2 : 1); ring++)
            {
                float half = r * (1.02f + 0.42f * ring);
                int per = 6 + 2 * L + 4 * ring;
                float rot = baseRot + ring * Mathf.Pi / 4 + t * 0.01f * (ring == 0 ? 1 : -1);
                var ax = Vector2.FromAngle(rot); var ay = ax.Orthogonal();
                float cell = 2 * half / per;
                int total = per * 4;
                int cursor = (int)(t * (4f + ring * 3f)) % total; // sayaç: çevrede adım adım ilerleyen kırmızı hücre
                for (int i = 0; i < total; i++)
                {
                    int sd = i / per; float u = (i % per + 0.5f) / per * 2 - 1;
                    var local = sd switch { 0 => new Vector2(u, -1), 1 => new Vector2(1, u), 2 => new Vector2(-u, 1), _ => new Vector2(-1, -u) };
                    var p = c + (ax * local.X + ay * local.Y) * half;
                    bool corner = i % per == 0;
                    float hs = cell * (corner ? 0.62f : 0.4f);
                    var q = new[] { p + (-ax - ay) * hs, p + (ax - ay) * hs, p + (ax + ay) * hs, p + (-ax + ay) * hs, p + (-ax - ay) * hs };
                    int since = (cursor - i + total) % total;
                    Color col = since == 0 ? Gfx.Hot(new Color(1f, 0.2f, 0.15f), 2.2f)
                        : since < 5 ? new Color(1f, 0.2f, 0.15f).Lerp(i % 2 == 0 ? lk.Hull : new Color(0.1f, 0.1f, 0.12f), since / 5f)
                        : i % 2 == 0 ? lk.Hull.Lightened(0.12f) : new Color(0.1f, 0.1f, 0.12f);
                    DrawColoredPolygon(new[] { q[0] + lightDir * 2.5f, q[1] + lightDir * 2.5f, q[2] + lightDir * 2.5f, q[3] + lightDir * 2.5f }, new Color(0, 0, 0, 0.35f));
                    DrawColoredPolygon(q[..4], col);
                    DrawPolyline(q, lk.Ink, 1.3f, true);
                    if (corner) DrawRect(new Rect2(p - Vector2.One * hs * 0.3f, Vector2.One * hs * 0.6f), Gfx.Hot(new Color(1f, 0.2f, 0.15f, 0.6f + 0.4f * Mathf.Sin(t * 3 + sd)), 1.8f));
                }
                // çerçeveyi çekirdeğe bağlayan ince kirişler
                if (ring == 0)
                    for (int k = 0; k < 4; k++)
                    {
                        var d = Vector2.FromAngle(rot + Mathf.Pi / 4 + k * Mathf.Pi / 2);
                        DrawLine(c + d * r * 0.5f, c + d * half * 1.36f, lk.Ink, r * 0.03f);
                        DrawLine(c + d * r * 0.5f, c + d * half * 1.36f, lk.Hull, r * 0.014f);
                    }
            }
        }
        else if (lk.Jagged)
        {
            // hurda levhaları: gelişigüzel açıyla kaynaklı yamalar + dışa bakan mahmuzlar
            int n = 5 + 2 * L;
            for (int k = 0; k < n; k++)
            {
                uint h = seed + (uint)k * 2654435761u;
                float a = baseRot + k * Mathf.Tau / n + ((h >> 4) % 100) / 100f * 0.5f;
                float rad = r * (0.8f + ((h >> 9) % 100) / 100f * 0.45f);
                var d = Vector2.FromAngle(a);
                var p = c + d * rad;
                DrawLine(c + d * r * 0.5f, p, lk.Ink, r * 0.035f);
                DrawLine(c + d * r * 0.5f, p, lk.Hull.Darkened(0.3f), r * 0.016f);
                var col = (h >> 13) % 3 == 0 ? new Color(0.5f, 0.3f, 0.22f) : (h >> 13) % 3 == 1 ? lk.Hull.Darkened(0.2f) : lk.Hull.Lightened(0.05f);
                StationBox(p, Vector2.FromAngle(a + 1.2f + ((h >> 17) % 100) / 60f), r * (0.3f + ((h >> 21) % 100) / 400f), r * 0.16f, col, lk, lightDir, 0.3f);
                if (k % 2 == 0)
                {
                    var o = d.Orthogonal();
                    var b0 = p + d * r * 0.06f; var tip = p + d * r * 0.34f;
                    var tri = new[] { b0 - o * r * 0.05f, tip, b0 + o * r * 0.05f };
                    DrawColoredPolygon(tri, lk.Hull.Darkened(0.35f));
                    DrawPolyline(new[] { tri[0], tri[1], tri[2], tri[0] }, lk.Ink, 1.5f, true);
                }
            }
            // zincirle bağlı kaya (çekilen ganimet): hafifçe salınır
            for (int k = 0; k < 1 + L / 2; k++)
            {
                float a = baseRot + 1.1f + k * 2.6f + 0.06f * Mathf.Sin(t * 0.3f + k);
                var d = Vector2.FromAngle(a);
                var anchor = c + d * r * 0.7f; var rock = c + d * r * (1.75f + 0.1f * k);
                int links = 9;
                for (int i = 0; i < links; i++) DrawLine(anchor.Lerp(rock, i / (float)links), anchor.Lerp(rock, (i + 0.55f) / links), lk.Ink.Lightened(0.25f), Mathf.Max(1.5f, r * 0.014f));
                var pts = new Vector2[9];
                for (int i = 0; i < 9; i++) pts[i] = rock + Vector2.FromAngle(i * Mathf.Tau / 9 + k) * r * (0.11f + 0.035f * Mathf.Sin(i * 2.3f + k * 5));
                DrawColoredPolygon(pts, new Color(0.3f, 0.27f, 0.26f));
                var lp = new Vector2[10]; pts.CopyTo(lp, 0); lp[9] = pts[0];
                DrawPolyline(lp, lk.Ink, 1.6f, true);
                DrawLine(pts[1], pts[5], new Color(0, 0, 0, 0.3f), 1.2f);
            }
        }
        else if (lk.Organic)
        {
            // nabız atan keseler: yaprak aralarında yarı saydam, içinden ışık geçen torbalar
            int n = 3 + L;
            for (int k = 0; k < n; k++)
            {
                float a = baseRot + 0.5f + k * Mathf.Tau / n;
                float pulse = 0.5f + 0.5f * Mathf.Sin(t * 0.9f + k * 1.7f);
                var p = c + Vector2.FromAngle(a) * r * (0.92f + 0.03f * pulse);
                float pr = r * (0.13f + 0.02f * pulse);
                DrawLine(c + Vector2.FromAngle(a) * r * 0.5f, p, lk.Ink, r * 0.05f);
                DrawLine(c + Vector2.FromAngle(a) * r * 0.5f, p, lk.Hull, r * 0.028f);
                DrawCircle(p, pr * 1.12f, lk.Ink);
                DrawCircle(p, pr, lk.Hull.Lerp(lk.Accent, 0.25f + 0.25f * pulse));
                DrawCircle(p - lightDir * pr * 0.35f, pr * 0.4f, new Color(1, 1, 1, 0.22f));
                Glow.Disc(this, p, pr * 2.4f, new Color(lk.Accent, 0.12f + 0.16f * pulse), Glow.Soft);
            }
        }
        else if (lk.Round)
        {
            // mavi: ince çift yörünge halkası, kapsül bölmeler
            float rr = r * (1.28f + 0.06f * L);
            DrawArc(c, rr, 0, Mathf.Tau, 96, lk.Ink, r * 0.03f, true);
            DrawArc(c, rr, 0, Mathf.Tau, 96, lk.Hull.Lightened(0.25f), r * 0.014f, true);
            int pods = 3 + L;
            for (int k = 0; k < pods; k++)
            {
                float a = baseRot - t * 0.02f + k * Mathf.Tau / pods;
                var n = Vector2.FromAngle(a);
                StationBox(c + n * rr, n.Orthogonal(), r * 0.3f, r * 0.12f, k % 2 == 0 ? lk.Hull.Lightened(0.15f) : lk.Accent.Lerp(lk.Hull, 0.4f), lk, lightDir);
                DrawLine(c + n * r * 0.55f, c + n * (rr - r * 0.06f), new Color(lk.Ink, 0.85f), Mathf.Max(1.5f, r * 0.016f));
            }
        }
        else
        {
            // kehribar: kolların arasında payandalı depo tankları (seviye 2+)
            for (int k = 0; k < L - 1; k++)
            {
                float a = baseRot + 0.9f + k * 2.2f;
                var d = Vector2.FromAngle(a);
                var p = c + d * r * 1.28f;
                DrawLine(c + d * r * 0.55f, p, lk.Ink, r * 0.04f);
                DrawLine(c + d * r * 0.55f, p, lk.Hull.Darkened(0.15f), r * 0.02f);
                for (int s = -1; s <= 1; s += 2)
                {
                    var q = p + d.Orthogonal() * s * r * 0.1f;
                    DrawCircle(q, r * 0.105f, lk.Ink);
                    DrawCircle(q, r * 0.09f, lk.Hull.Lightened(0.18f));
                    DrawCircle(q - lightDir * r * 0.03f, r * 0.045f, lk.Hull.Lightened(0.38f));
                    DrawArc(q, r * 0.065f, 0, Mathf.Tau, 16, new Color(lk.Accent, 0.8f), Mathf.Max(1.2f, r * 0.012f), true);
                }
            }
        }
    }

    private void DrawRaceFront(Station st, Vector2 c, float r, int L, StationLook lk, Vector2 lightDir, float t, float baseRot, bool close)
    {
        if (lk.Ember)
        {
            // savrulan korlar: çekirdekten dışarı süzülüp sönen kıvılcımlar
            for (int k = 0; k < 10 + 4 * L; k++)
            {
                float u = Mathf.PosMod(t * 0.12f + k * 0.173f, 1f);
                float a = baseRot + k * 2.399f + u * 0.6f;
                var p = c + Vector2.FromAngle(a) * r * (0.45f + 1.3f * u);
                DrawCircle(p, Mathf.Max(1f, r * 0.012f * (1 - u)), Gfx.Hot(new Color(1f, 0.5f, 0.15f, (1 - u) * 0.9f), 2.2f));
            }
            Glow.Disc(this, c, r * 1.1f, new Color(1f, 0.35f, 0.1f, 0.1f + 0.04f * Mathf.Sin(t)), Glow.Soft);
        }
        else if (lk.Checker)
        {
            // tarama çizgisi: yapının üstünden geçen ince kırmızı ışın
            float u = Mathf.PosMod(t * 0.16f, 1f) * 2 - 1;
            var ax = Vector2.FromAngle(baseRot); var ay = ax.Orthogonal();
            float half = r * 1.02f;
            DrawLine(c + ax * u * half - ay * half, c + ax * u * half + ay * half, Gfx.Hot(new Color(1f, 0.2f, 0.15f, 0.55f), 1.8f), 1.6f);
        }
        else if (lk.Jagged)
        {
            // titrek uyarı ışıkları: düzensiz yanıp sönen kırmızı/sarı lambalar
            for (int k = 0; k < 4 + L; k++)
            {
                float a = baseRot + k * 1.37f;
                var p = c + Vector2.FromAngle(a) * r * (0.7f + 0.25f * (k % 3));
                bool on = Mathf.Sin(t * (5f + k) + k * 9f) * Mathf.Sin(t * 1.3f + k) > 0.15f;
                var col = k % 2 == 0 ? new Color(1f, 0.3f, 0.2f) : new Color(1f, 0.8f, 0.25f);
                DrawCircle(p, r * 0.02f, on ? Gfx.Hot(col, 2.6f) : col.Darkened(0.7f));
                if (on) Glow.Disc(this, p, r * 0.1f, new Color(col, 0.4f), Glow.Hot);
            }
        }
        else if (lk.Organic)
        {
            // süzülen sporlar
            for (int k = 0; k < 12 + 4 * L; k++)
            {
                float a = baseRot + k * 2.399f + t * 0.03f * (k % 2 == 0 ? 1 : -1);
                float rad = r * (0.8f + 0.75f * Mathf.PosMod(k * 0.618f, 1f) + 0.06f * Mathf.Sin(t * 0.5f + k));
                float tw = 0.5f + 0.5f * Mathf.Sin(t * 1.4f + k * 2.1f);
                DrawCircle(c + Vector2.FromAngle(a) * rad, Mathf.Max(1f, r * 0.012f), Gfx.Hot(new Color(lk.Accent, 0.25f + 0.6f * tw), 1.6f));
            }
        }
        else if (lk.Round)
        {
            // yörünge halkasında gezen ışık düğümleri + arkasında sönen iz
            float rr = r * (1.28f + 0.06f * L);
            for (int k = 0; k < 2 + L / 2; k++)
            {
                float a = t * 0.22f * (k % 2 == 0 ? 1 : -1) + k * 2.1f;
                for (int s = 0; s < 10; s++)
                {
                    float aa = a - s * 0.035f * (k % 2 == 0 ? 1 : -1);
                    DrawCircle(c + Vector2.FromAngle(aa) * rr, r * 0.022f * (1 - s / 12f), Gfx.Hot(new Color(lk.Window, (1 - s / 10f) * 0.9f), 2f));
                }
                Glow.Disc(this, c + Vector2.FromAngle(a) * rr, r * 0.14f, new Color(lk.Window, 0.4f), Glow.Hot);
            }
        }
        else
        {
            // kehribar: çekirdek çevresinde sırayla yanan sarı uyarı fenerleri
            for (int k = 0; k < 8; k++)
            {
                float a = baseRot + k * Mathf.Tau / 8f;
                bool on = (int)(t * 4f) % 8 == k;
                var p = c + Vector2.FromAngle(a) * r * 0.64f;
                DrawCircle(p, r * 0.016f, on ? Gfx.Hot(new Color(1f, 0.8f, 0.3f), 2.6f) : new Color(0.4f, 0.3f, 0.1f));
                if (on) Glow.Disc(this, p, r * 0.09f, new Color(1f, 0.8f, 0.3f, 0.4f), Glow.Hot);
            }
        }
    }
}
