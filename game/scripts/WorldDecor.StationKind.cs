using Godot;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>
/// v0.57 istasyon TÜR imzası. Eskiden sekiz tür aynı dış yapıyı paylaşıyordu (altı kol + halka + panel), yalnız
/// ortadaki çekirdek değişiyordu; uzaktan hepsi aynı tekerlekti. Artık tür dış silüeti de belirler:
/// ticaret: tam tekerlek + kollar arasında konteyner sahaları. maden: halkasız, kıskaçla tutulan kaya, cevher bandı.
/// dökümhane: paneller yerine kızgın radyatörler, pota, cüruf kıvılcımı. çiftlik: halka yerine sera kubbeleri.
/// karakol: sekizgen sur + köşe kuleleri. rafineri: küre tank kümeleri, borular, yanan baca.
/// fabrika: tersane kızağı, yarım gemi iskeleti, gezer vinç. uzaylı: organik (ırk katmanı çizer).
/// Irk dili (WorldDecor.StationRace.cs) bunların üstüne gelir; kurallar (yanaşma, çarpışma) değişmez.
/// </summary>
public partial class WorldDecor
{
    private struct KindPlan
    {
        public int Arms, Wings, Radiators;
        public bool Ring1, Ring2;
        public float RadLen;
    }

    private static KindPlan PlanFor(string kind, int L)
    {
        int i = L - 1;
        return kind switch
        {
            "mining" => new KindPlan { Arms = new[] { 2, 3, 3, 4 }[i], Wings = 0, Radiators = L >= 3 ? 2 : 0, RadLen = 1f },
            "forge" => new KindPlan { Arms = new[] { 2, 3, 4, 4 }[i], Wings = 0, Radiators = new[] { 2, 4, 6, 6 }[i], RadLen = 1.7f, Ring2 = L >= 4 },
            "farm" => new KindPlan { Arms = new[] { 3, 4, 4, 4 }[i], Wings = 0, Radiators = 0, RadLen = 1f, Ring2 = L >= 4 },
            "frontier" => new KindPlan { Arms = new[] { 2, 4, 4, 4 }[i], Wings = 0, Radiators = L >= 3 ? 2 : 0, RadLen = 0.8f },
            "refinery" => new KindPlan { Arms = new[] { 2, 3, 3, 4 }[i], Wings = 0, Radiators = L >= 2 ? 2 : 0, RadLen = 1f },
            "factory" => new KindPlan { Arms = new[] { 3, 4, 4, 4 }[i], Wings = L >= 3 ? 2 : 0, Radiators = L >= 3 ? 2 : 0, RadLen = 1f, Ring2 = L >= 4 },
            _ => new KindPlan { Arms = new[] { 3, 4, 6, 6 }[i], Wings = L >= 3 ? 4 : L >= 2 ? 2 : 0, Radiators = L >= 3 ? 2 : 0, RadLen = 1f, Ring1 = true, Ring2 = true },
        };
    }

    /// <summary>Kollar arasındaki boşluğun yönü (s. aralık).</summary>
    private static Vector2 Slot(float baseRot, int arms, int s) => Vector2.FromAngle(baseRot + (s + 0.5f) * Mathf.Tau / arms);

    private void KGon(Vector2 p, float rad, int n, float rot, Color col)
    {
        var pts = new Vector2[n];
        for (int k = 0; k < n; k++) pts[k] = p + Vector2.FromAngle(rot + k * Mathf.Tau / n) * rad;
        DrawColoredPolygon(pts, col);
    }

    private void KTank(Vector2 p, float rad, StationLook lk, Vector2 lightDir, Color? band = null)
    {
        if (lk.Checker || lk.Ember)
        {
            // v0.59: sayıcılarda tank küp (kare), külde bazalt sütunu (altıgen, kor kuşaklı); küre yalnız öteki ırklarda
            int n = lk.Checker ? 4 : 6; float rot = lk.Checker ? Mathf.Pi / 4 : 0.3f; float q = lk.Checker ? 1.25f : 1.08f;
            KGon(p + lightDir * 2.5f, rad * q, n, rot, new Color(0, 0, 0, 0.35f));
            KGon(p, rad * q + 1.8f, n, rot, lk.Ink);
            KGon(p, rad * q, n, rot, lk.Checker ? lk.Hull : lk.Hull.Darkened(0.15f));
            KGon(p - lightDir * rad * 0.12f, rad * q * 0.66f, n, rot, lk.Checker ? new Color(0.1f, 0.1f, 0.12f) : lk.Hull.Lightened(0.12f));
            var bc = lk.Checker ? new Color(1f, 0.2f, 0.15f) : new Color(1f, 0.42f, 0.14f);
            if (lk.Checker) DrawRect(new Rect2(p - Vector2.One * rad * 0.22f, Vector2.One * rad * 0.44f), Gfx.Hot(bc, 1.6f));
            else { var e0 = p + Vector2.FromAngle(rot + 0.5f) * rad * 0.8f; var e1 = p + Vector2.FromAngle(rot + 3.4f) * rad * 0.7f; DrawPolyline(new[] { e0, p + lightDir.Orthogonal() * rad * 0.15f, e1 }, Gfx.Hot(bc, 1.5f), Mathf.Max(1.4f, rad * 0.14f), true); }
            return;
        }
        DrawCircle(p + lightDir * 2.5f, rad, new Color(0, 0, 0, 0.35f));
        DrawCircle(p, rad + 1.6f, lk.Ink);
        DrawCircle(p, rad, lk.Hull.Darkened(0.18f));
        DrawCircle(p - lightDir * rad * 0.22f, rad * 0.74f, lk.Hull.Lightened(0.12f));
        DrawCircle(p - lightDir * rad * 0.42f, rad * 0.3f, lk.Hull.Lightened(0.38f));
        DrawArc(p, rad * 0.98f, 0, Mathf.Tau, 24, new Color(0, 0, 0, 0.25f), 1.2f, true);
        var o = lightDir.Orthogonal();
        DrawLine(p - o * rad * 0.94f, p + o * rad * 0.94f, new Color(band ?? lk.Accent, 0.85f), Mathf.Max(1.4f, rad * 0.16f));
    }

    private void KRock(Vector2 p, float rad, uint seed, Vector2 lightDir)
    {
        var pts = new Vector2[11]; var sh = new Vector2[11];
        for (int k = 0; k < 11; k++)
        {
            float a = k * Mathf.Tau / 11f;
            float rr = rad * (0.74f + 0.3f * Mathf.PosMod((seed % 97) * 0.13f + k * 0.618f, 1f));
            pts[k] = p + Vector2.FromAngle(a) * rr; sh[k] = pts[k] + lightDir * 3f;
        }
        DrawColoredPolygon(sh, new Color(0, 0, 0, 0.4f));
        DrawColoredPolygon(pts, new Color(0.34f, 0.29f, 0.25f));
        var lit = new Vector2[11];
        for (int k = 0; k < 11; k++) lit[k] = p - lightDir * rad * 0.16f + (pts[k] - p) * 0.7f;
        DrawColoredPolygon(lit, new Color(0.47f, 0.4f, 0.33f));
        for (int k = 0; k < 3; k++)
        {
            var q = p + Vector2.FromAngle(seed % 7 + k * 2.2f) * rad * 0.4f;
            DrawCircle(q, rad * 0.13f, new Color(0.22f, 0.18f, 0.16f));
            DrawArc(q, rad * 0.13f, lightDir.Angle() - 1.2f, lightDir.Angle() + 1.2f, 6, new Color(0.6f, 0.52f, 0.42f, 0.7f), 1.2f, true);
        }
        var loop = new Vector2[12]; pts.CopyTo(loop, 0); loop[11] = pts[0];
        DrawPolyline(loop, new Color(0.07f, 0.06f, 0.06f), 2f, true);
    }

    private void KDome(Vector2 p, float rad, StationLook lk, Vector2 lightDir, float t, int i, bool close)
    {
        var glass = lk.Ember ? new Color(0.5f, 0.3f, 0.2f) : lk.Checker ? new Color(0.75f, 0.8f, 0.78f) : new Color(0.2f, 0.52f, 0.26f);
        if (lk.Checker || lk.Ember)
        {
            // v0.59: sayıcılarda sera kare tava (ızgara ekim), külde altıgen kor yatağı (ısıyla yetiştirme)
            int n = lk.Checker ? 4 : 6; float rot = lk.Checker ? Mathf.Pi / 4 : 0f;
            var bed = lk.Checker ? new Color(0.2f, 0.5f, 0.28f) : new Color(0.55f, 0.24f, 0.12f);
            KGon(p + lightDir * 2.5f, rad * 1.3f, n, rot, new Color(0, 0, 0, 0.35f));
            KGon(p, rad * 1.34f, n, rot, lk.Ink); KGon(p, rad * 1.24f, n, rot, lk.Hull.Darkened(lk.Checker ? 0f : 0.2f));
            KGon(p, rad * 1.02f, n, rot, lk.Ink); KGon(p, rad * 0.94f, n, rot, bed);
            if (lk.Checker)
                for (int k = -1; k <= 1; k++)
                {
                    float x = k * rad * 0.42f, hh = rad * 0.62f;
                    DrawLine(p + new Vector2(x, -hh), p + new Vector2(x, hh), new Color(bed.Lightened(0.4f), 0.7f), Mathf.Max(1f, rad * 0.07f));
                    DrawLine(p + new Vector2(-hh, x), p + new Vector2(hh, x), new Color(lk.Ink, 0.5f), 1f);
                }
            else
            {
                float pulse = 0.6f + 0.4f * Mathf.Sin(t * 0.8f + i);
                for (int k = 0; k < 3; k++) { var dd = Vector2.FromAngle(k * Mathf.Tau / 3 + i); DrawLine(p, p + dd * rad * 0.8f, Gfx.Hot(new Color(1f, 0.5f, 0.15f, 0.8f), 1.2f + pulse), Mathf.Max(1.2f, rad * 0.09f)); }
                DrawCircle(p, rad * 0.22f, Gfx.Hot(new Color(1f, 0.7f, 0.3f), 1.4f + pulse));
                if (close) Glow.Disc(this, p, rad * 1.6f, new Color(1f, 0.45f, 0.12f, 0.12f * pulse), Glow.Soft);
            }
            return;
        }
        DrawCircle(p + lightDir * 2.5f, rad * 1.1f, new Color(0, 0, 0, 0.35f));
        DrawCircle(p, rad * 1.14f, lk.Ink);
        DrawCircle(p, rad * 1.06f, lk.Hull.Darkened(0.1f));
        DrawCircle(p, rad * 0.9f, glass.Darkened(0.25f));
        DrawCircle(p - lightDir * rad * 0.14f, rad * 0.72f, glass);
        // ekim sıraları + cam çıtaları
        for (int k = -2; k <= 2; k++)
        {
            float x = k * rad * 0.3f; float hh = Mathf.Sqrt(Mathf.Max(0, 0.81f * rad * rad - x * x));
            DrawLine(p + new Vector2(x, -hh), p + new Vector2(x, hh), new Color(glass.Lightened(0.3f), 0.55f), Mathf.Max(1f, rad * 0.07f));
        }
        DrawArc(p, rad * 0.9f, 0, Mathf.Tau, 24, new Color(0, 0, 0, 0.35f), 1.2f, true);
        DrawLine(p - lightDir.Orthogonal() * rad * 0.9f, p + lightDir.Orthogonal() * rad * 0.9f, new Color(lk.Ink, 0.6f), 1.2f);
        DrawArc(p, rad * 0.66f, lightDir.Angle() + Mathf.Pi - 0.9f, lightDir.Angle() + Mathf.Pi + 0.5f, 8, new Color(1, 1, 1, 0.45f), Mathf.Max(1.2f, rad * 0.09f), true);
        if (close) Glow.Disc(this, p, rad * 1.5f, new Color(0.5f, 1f, 0.55f, 0.1f + 0.04f * Mathf.Sin(t * 0.6f + i)), Glow.Soft);
    }

    /// <summary>Tür imzası, arka katman (kolların ve çekirdeğin altında).</summary>
    private void DrawKindBack(string kind, Station st, Vector2 c, float r, int L, StationLook lk, Vector2 lightDir, float t, float baseRot, int arms, float hubR, bool close)
    {
        if (kind == "alien") return;
        if (lk.Organic) { DrawKindOrganicBack(kind, st, c, r, L, lk, lightDir, t, baseRot, arms, hubR, close); return; }
        uint seed = (uint)st.Id.GetHashCode();
        switch (kind)
        {
            case "trade":
            {
                // konteyner sahaları: kollar arasında, renkli sandık ızgaraları (çok mal = kalabalık istasyon)
                Color[] cols = lk.Checker ? new[] { new Color(0.9f, 0.9f, 0.92f), new Color(0.14f, 0.14f, 0.16f) }
                    : new[] { lk.Accent.Lerp(lk.Hull, 0.25f), new Color(0.3f, 0.5f, 0.62f), new Color(0.62f, 0.56f, 0.4f), new Color(0.5f, 0.3f, 0.26f) };
                for (int s = 0; s < arms; s += (L >= 3 ? 1 : 2))
                {
                    var d = Slot(baseRot, arms, s); var o = d.Orthogonal();
                    var yard = c + d * r * 1.3f;
                    DrawLine(c + d * hubR, yard - d * r * 0.16f, lk.Ink, r * 0.03f);
                    DrawLine(c + d * hubR, yard - d * r * 0.16f, lk.Hull.Darkened(0.2f), r * 0.015f);
                    StationBox(yard, o, r * 0.42f, r * 0.3f, lk.Hull.Darkened(0.42f), lk, lightDir, 0.12f);
                    for (int a = 0; a < 5; a++)
                        for (int b = 0; b < 3; b++)
                        {
                            uint h = (uint)(s * 131 + a * 17 + b * 7) + seed % 13;
                            if (h % 6 == 0) continue; // boş yer
                            var q = yard + o * (a - 2) * r * 0.074f + d * (b - 1) * r * 0.082f;
                            var bx = new[] { q - o * r * 0.03f - d * r * 0.034f, q + o * r * 0.03f - d * r * 0.034f, q + o * r * 0.03f + d * r * 0.034f, q - o * r * 0.03f + d * r * 0.034f };
                            DrawColoredPolygon(bx, cols[h % cols.Length].Darkened(0.12f));
                            DrawLine(bx[0], bx[1], cols[h % cols.Length].Lightened(0.25f), 1.2f);
                            DrawPolyline(new[] { bx[0], bx[1], bx[2], bx[3], bx[0] }, lk.Ink, 1f, true);
                        }
                }
                break;
            }
            case "mining":
            {
                // kıskaçla tutulan kayalar: istasyon kayayı yiyor
                int rocks = L >= 3 ? 2 : 1;
                for (int k = 0; k < rocks; k++)
                {
                    var d = Slot(baseRot, arms, k * 2); var o = d.Orthogonal();
                    float rr = r * (0.36f - 0.07f * k);
                    var p = c + d * (r * 1.02f + rr * 0.5f);
                    DrawLine(c + d * hubR * 0.7f, p - d * rr * 0.6f, lk.Ink, r * 0.085f);                  // cevher bandı taşıyıcısı
                    DrawLine(c + d * hubR * 0.7f, p - d * rr * 0.6f, lk.Hull.Darkened(0.3f), r * 0.06f);
                    KRock(p, rr, seed + (uint)k * 31, lightDir);
                    for (int sgn = -1; sgn <= 1; sgn += 2)                                                 // kıskaç kolları
                    {
                        var e0 = c + d * r * 0.66f + o * sgn * r * 0.12f;
                        var e1 = p + o * sgn * rr * 1.08f - d * rr * 0.2f;
                        var e2 = p + o * sgn * rr * 0.72f + d * rr * 0.7f;
                        DrawPolyline(new[] { e0, e1, e2 }, lk.Ink, r * 0.055f, true);
                        DrawPolyline(new[] { e0, e1, e2 }, lk.Hull.Lightened(0.05f), r * 0.03f, true);
                        DrawCircle(e1, r * 0.035f, lk.Ink); DrawCircle(e1, r * 0.022f, lk.Accent);
                    }
                }
                break;
            }
            case "forge":
            {
                // potalar: kollar arasında, bomun ucunda ışıyan eriyik havuzu
                for (int s = 0; s < Mathf.Min(arms, 1 + L / 2); s++)
                {
                    var d = Slot(baseRot, arms, s * 2 + 1); var p = c + d * r * 1.12f;
                    DrawLine(c + d * hubR * 0.7f, p, lk.Ink, r * 0.07f);
                    DrawLine(c + d * hubR * 0.7f, p, lk.Hull.Darkened(0.35f), r * 0.045f);
                    float pulse = 0.75f + 0.25f * Mathf.Sin(t * 1.1f + s * 2f);
                    DrawLine(c + d * hubR * 0.9f, p, Gfx.Hot(new Color(1f, 0.5f, 0.12f, 0.8f), 1.2f + pulse), r * 0.014f); // eriyik oluğu
                    DrawCircle(p + lightDir * 2.5f, r * 0.2f, new Color(0, 0, 0, 0.35f));
                    DrawCircle(p, r * 0.2f, lk.Ink); DrawCircle(p, r * 0.185f, lk.Hull.Darkened(0.4f));
                    DrawCircle(p, r * 0.13f, Gfx.Hot(new Color(1f, 0.42f, 0.08f), 1.3f + 0.6f * pulse));
                    DrawCircle(p - lightDir * r * 0.02f, r * 0.07f, Gfx.Hot(new Color(1f, 0.82f, 0.4f), 1.6f + pulse));
                    Glow.Disc(this, p, r * 0.5f, new Color(1f, 0.45f, 0.1f, 0.22f * pulse), Glow.Hot);
                }
                break;
            }
            case "farm":
            {
                // sera kubbeleri: halka yerine, ince taşıyıcı çember üstünde
                float rad = r * 0.98f;
                DrawArc(c, rad, 0, Mathf.Tau, 72, lk.Ink, r * 0.045f, true);
                DrawArc(c, rad, 0, Mathf.Tau, 72, lk.Hull.Darkened(0.25f), r * 0.022f, true);
                int n = arms * 2;
                for (int k = 0; k < n; k++)
                {
                    var d = Vector2.FromAngle(baseRot + (k + 0.5f) * Mathf.Tau / n + (k % 2 == 0 ? 0.1f : -0.1f));
                    KDome(c + d * rad, r * (L >= 2 ? 0.19f : 0.15f), lk, lightDir, t, k, close);
                }
                if (L >= 3)
                    for (int s = 0; s < arms; s++)
                    {
                        var d = Slot(baseRot, arms, s);
                        DrawLine(c + d * rad, c + d * r * 1.42f, lk.Ink, r * 0.03f);
                        KDome(c + d * r * 1.42f, r * 0.13f, lk, lightDir, t, s + 20, close);
                    }
                break;
            }
            case "frontier":
            {
                // sekizgen sur: kalın zırh duvarı, köşelerde burç
                float rad = r * 1.0f;
                var wall = lk.Hull.Darkened(0.22f);
                for (int k = 0; k < 8; k++)
                {
                    float a0 = baseRot + k * Mathf.Tau / 8f, a1 = a0 + Mathf.Tau / 8f;
                    var p0 = c + Vector2.FromAngle(a0) * rad; var p1 = c + Vector2.FromAngle(a1) * rad;
                    if (L == 1 && k % 2 == 1) continue; // 1. seviye: sur yarım
                    StationBox((p0 + p1) / 2, p1 - p0, (p1 - p0).Length() * 0.86f, r * 0.12f, wall, lk, lightDir, 0.2f);
                }
                break;
            }
            case "refinery":
            {
                // küre tank kümeleri + boru hatları
                int groups = Mathf.Min(arms, 1 + (L + 1) / 2);
                for (int g = 0; g < groups; g++)
                {
                    var d = Slot(baseRot, arms, g); var o = d.Orthogonal();
                    var gc = c + d * r * 1.08f;
                    for (int sgn = -1; sgn <= 1; sgn += 2)
                    {
                        DrawLine(c + d * hubR * 0.7f + o * sgn * r * 0.05f, gc + o * sgn * r * 0.05f, lk.Ink, r * 0.04f);
                        DrawLine(c + d * hubR * 0.7f + o * sgn * r * 0.05f, gc + o * sgn * r * 0.05f, sgn < 0 ? lk.Accent.Darkened(0.2f) : lk.Hull.Lightened(0.1f), r * 0.022f);
                    }
                    var bands = new[] { lk.Accent, new Color(0.35f, 0.6f, 0.75f), new Color(0.75f, 0.7f, 0.5f) };
                    KTank(gc + o * r * 0.2f, r * 0.17f, lk, lightDir, bands[g % 3]);
                    KTank(gc - o * r * 0.2f, r * 0.17f, lk, lightDir, bands[(g + 1) % 3]);
                    KTank(gc + d * r * 0.26f, r * 0.2f, lk, lightDir, bands[(g + 2) % 3]);
                    if (L >= 3) { KTank(gc + d * r * 0.5f + o * r * 0.2f, r * 0.12f, lk, lightDir, bands[g % 3]); KTank(gc + d * r * 0.5f - o * r * 0.2f, r * 0.12f, lk, lightDir, bands[(g + 1) % 3]); }
                }
                break;
            }
            case "factory":
            {
                // tersane kızağı: iki uzun kiriş, arada gemi iskeleti (kaplaması ilerler), kirişler arası köprüler
                var d = Slot(baseRot, arms, 0); var o = d.Orthogonal();
                float len = r * (0.95f + 0.12f * L), wid = r * 0.3f;
                var mid = c + d * (r * 0.62f + len / 2);
                for (int sgn = -1; sgn <= 1; sgn += 2)
                    StationBox(mid + o * sgn * wid, d, len, r * 0.085f, lk.Hull.Darkened(0.12f), lk, lightDir, 0.2f);
                int ribs = 7;
                float prog = Mathf.PosMod(t * 0.012f + (seed % 10) * 0.1f, 1f);
                var nose = mid + d * len * 0.44f; var tail = mid - d * len * 0.42f;
                var hullPts = new[] { tail - o * wid * 0.5f, mid - o * wid * 0.62f + d * len * 0.05f, nose, mid + o * wid * 0.62f + d * len * 0.05f, tail + o * wid * 0.5f };
                // kaplanmış kısım kuyruktan buruna doğru büyür
                float px = Mathf.Lerp(0.25f, 0.85f, prog);
                var cutA = hullPts[0].Lerp(hullPts[1], Mathf.Min(1, px * 2)); var cutB = hullPts[4].Lerp(hullPts[3], Mathf.Min(1, px * 2));
                DrawColoredPolygon(new[] { hullPts[0], cutA, cutB, hullPts[4] }, lk.Hull.Lerp(lk.Accent, 0.18f).Darkened(0.1f));
                DrawPolyline(new[] { hullPts[0], hullPts[1], hullPts[2], hullPts[3], hullPts[4], hullPts[0] }, lk.Ink, r * 0.03f, true);
                DrawPolyline(new[] { hullPts[0], hullPts[1], hullPts[2], hullPts[3], hullPts[4], hullPts[0] }, lk.Hull.Lightened(0.2f), r * 0.012f, true);
                DrawLine(tail, nose, lk.Hull.Lightened(0.1f), r * 0.014f); // omurga
                for (int k = 0; k < ribs; k++)
                {
                    float u = (k + 0.5f) / ribs; var q = tail.Lerp(nose, u);
                    float hw = wid * (u < 0.55f ? 0.5f + 0.2f * u : 0.62f * (1 - u) / 0.45f);
                    DrawLine(q - o * hw, q + o * hw, new Color(lk.Hull.Lightened(0.15f), 0.9f), 1.4f);
                    var bq = mid - d * len / 2 + d * len * u;
                    DrawLine(bq - o * wid, bq - o * wid * 0.78f, lk.Ink, 1.6f); DrawLine(bq + o * wid, bq + o * wid * 0.78f, lk.Ink, 1.6f);
                }
                break;
            }
        }
    }

    /// <summary>Tür imzası, ön katman (hareketli: bant, kıvılcım, alev, vinç, kule namlusu).</summary>
    private void DrawKindFront(string kind, Station st, Vector2 c, float r, int L, StationLook lk, Vector2 lightDir, float t, float baseRot, int arms, float hubR, bool close)
    {
        if (kind == "alien") return;
        if (lk.Organic) { DrawKindOrganicFront(kind, st, c, r, L, lk, lightDir, t, baseRot, arms, hubR, close); return; }
        uint seed = (uint)st.Id.GetHashCode();
        switch (kind)
        {
            case "mining":
            {
                int rocks = L >= 3 ? 2 : 1;
                for (int k = 0; k < rocks; k++)
                {
                    var d = Slot(baseRot, arms, k * 2);
                    float rr = r * (0.36f - 0.07f * k);
                    var p = c + d * (r * 1.02f + rr * 0.5f);
                    var from = p - d * rr * 0.6f; var to = c + d * hubR * 0.75f;
                    if (close)
                        for (int q = 0; q < 6; q++)                                                       // banttaki cevher topakları
                        {
                            float u = Mathf.PosMod(t * 0.12f + q / 6f, 1f);
                            DrawCircle(from.Lerp(to, u), r * 0.017f, q % 3 == 0 ? lk.Accent : new Color(0.62f, 0.52f, 0.4f));
                        }
                    // kesme lazeri: kayada gezen sıcak nokta
                    var hit = p + Vector2.FromAngle(t * 0.5f + k * 2f) * rr * 0.35f;
                    float fl = 0.6f + 0.4f * Mathf.Sin(t * 9f + k);
                    DrawLine(from, hit, Gfx.Hot(new Color(1f, 0.55f, 0.85f, 0.55f * fl), 1.6f), Mathf.Max(1.2f, r * 0.01f));
                    DrawCircle(hit, r * 0.02f, Gfx.Hot(new Color(1f, 0.8f, 0.6f), 2f));
                    Glow.Disc(this, hit, r * 0.14f, new Color(1f, 0.6f, 0.4f, 0.4f * fl), Glow.Hot);
                }
                break;
            }
            case "forge":
            {
                // cüruf kıvılcımları + baca ışığı
                for (int s = 0; s < Mathf.Min(arms, 1 + L / 2); s++)
                {
                    var d = Slot(baseRot, arms, s * 2 + 1); var p = c + d * r * 1.12f;
                    if (!close) continue;
                    for (int q = 0; q < 5; q++)
                    {
                        float u = Mathf.PosMod(t * 0.35f + q * 0.21f + s * 0.4f, 1f);
                        var sp = p + Vector2.FromAngle(q * 1.9f + s) * r * (0.1f + 0.3f * u);
                        DrawCircle(sp, Mathf.Max(1f, r * 0.012f * (1 - u)), Gfx.Hot(new Color(1f, 0.7f, 0.25f, 1 - u), 2f));
                    }
                }
                if (close && Gfx.Director is { } gd) gd.Lights.Steady(c + Slot(baseRot, arms, 1) * r * 1.12f, new Color(1f, 0.5f, 0.15f), 0.4f, r * 0.9f);
                break;
            }
            case "frontier":
            {
                // köşe burçları: ağır ağır tarayan namlu, sıra ile yanan uyarı ışığı
                float rad = r * 1.0f;
                int towers = L >= 3 ? 8 : 4;
                for (int k = 0; k < towers; k++)
                {
                    float a = baseRot + k * Mathf.Tau / towers;
                    var p = c + Vector2.FromAngle(a) * rad;
                    float tr = r * (k % 2 == 0 ? 0.105f : 0.08f);
                    DrawCircle(p + lightDir * 2.5f, tr * 1.1f, new Color(0, 0, 0, 0.35f));
                    DrawCircle(p, tr * 1.15f, lk.Ink); DrawCircle(p, tr, lk.Hull.Darkened(0.05f));
                    var aim = Vector2.FromAngle(a + 0.7f * Mathf.Sin(t * 0.25f + k * 1.3f));
                    for (int sgn = -1; sgn <= 1; sgn += 2)
                    {
                        var off = aim.Orthogonal() * sgn * tr * 0.3f;
                        DrawLine(p + off, p + off + aim * tr * 1.9f, lk.Ink, tr * 0.34f);
                        DrawLine(p + off, p + off + aim * tr * 1.8f, lk.Hull.Darkened(0.35f), tr * 0.18f);
                    }
                    DrawCircle(p, tr * 0.62f, lk.Ink); DrawCircle(p, tr * 0.52f, lk.Hull.Lightened(0.12f));
                    DrawLine(p - aim * tr * 0.3f - aim.Orthogonal() * tr * 0.4f, p - aim * tr * 0.3f + aim.Orthogonal() * tr * 0.4f, lk.Accent, Mathf.Max(1.4f, tr * 0.2f));
                    bool on = (int)(t * 1.5f) % towers == k;
                    DrawCircle(p + aim * tr * 0.15f, Mathf.Max(1.2f, tr * 0.14f), on ? Gfx.Hot(new Color(1f, 0.3f, 0.2f), 2.5f) : new Color(0.35f, 0.1f, 0.08f));
                }
                // tarama yayı: surun dışında dönen ince radar süpürgesi
                float sw = t * 0.4f;
                DrawArc(c, rad * 1.28f, sw, sw + 0.9f, 16, new Color(lk.Window, 0.22f), r * 0.012f, true);
                DrawArc(c, rad * 1.28f, sw + 0.75f, sw + 0.9f, 6, Gfx.Hot(new Color(lk.Window, 0.7f), 1.4f), r * 0.02f, true);
                break;
            }
            case "refinery":
            {
                // yanan baca: kolların karşı tarafında uzun direk, ucunda titreyen alev
                var d = Slot(baseRot, arms, arms - 1); var o = d.Orthogonal();
                var b0 = c + d * hubR * 0.8f; var b1 = c + d * r * 1.45f;
                DrawLine(b0, b1, lk.Ink, r * 0.05f); DrawLine(b0, b1, lk.Hull.Darkened(0.15f), r * 0.03f);
                for (int k = 1; k < 5; k++) { var q = b0.Lerp(b1, k / 5f); DrawLine(q - o * r * 0.04f, q + o * r * 0.04f, lk.Ink, 1.6f); }
                float fl = 0.7f + 0.3f * Mathf.Sin(t * 11f) * Mathf.Sin(t * 4.3f);
                var tip = b1 + d * r * (0.16f + 0.06f * fl);
                DrawColoredPolygon(new[] { b1 - o * r * 0.045f, tip, b1 + o * r * 0.045f }, Gfx.Hot(new Color(1f, 0.5f, 0.12f), 1.8f));
                DrawColoredPolygon(new[] { b1 - o * r * 0.022f, b1 + d * r * 0.09f * fl, b1 + o * r * 0.022f }, Gfx.Hot(new Color(1f, 0.9f, 0.55f), 2.2f));
                Glow.Disc(this, b1 + d * r * 0.06f, r * 0.34f * fl, new Color(1f, 0.5f, 0.15f, 0.4f), Glow.Hot);
                if (close && Gfx.Director is { } gd) gd.Lights.Steady(b1, new Color(1f, 0.55f, 0.2f), 0.35f * fl, r * 0.8f);
                break;
            }
            case "factory":
            {
                // gezer vinç + kaynak kıvılcımı
                var d = Slot(baseRot, arms, 0); var o = d.Orthogonal();
                float len = r * (0.95f + 0.12f * L), wid = r * 0.3f;
                var mid = c + d * (r * 0.62f + len / 2);
                float u = 0.5f + 0.42f * Mathf.Sin(t * 0.18f + seed % 5);
                var q = mid - d * len / 2 + d * len * u;
                DrawLine(q - o * wid, q + o * wid, lk.Ink, r * 0.06f);
                DrawLine(q - o * wid, q + o * wid, lk.Accent.Lerp(lk.Hull, 0.3f), r * 0.036f);
                var trolley = q + o * wid * 0.6f * Mathf.Sin(t * 0.5f);
                DrawRect(new Rect2(trolley - Vector2.One * r * 0.035f, Vector2.One * r * 0.07f), lk.Ink);
                DrawRect(new Rect2(trolley - Vector2.One * r * 0.024f, Vector2.One * r * 0.048f), lk.Hull.Lightened(0.25f));
                if (Mathf.PosMod(t * 1.7f, 1f) < 0.55f)
                {
                    DrawCircle(trolley, Mathf.Max(1.5f, r * 0.014f), Gfx.Hot(new Color(0.8f, 0.9f, 1f), 3f));
                    Glow.Disc(this, trolley, r * 0.16f, new Color(0.7f, 0.85f, 1f, 0.5f), Glow.Hot);
                }
                for (int k = 0; k < 4; k++)                                    // kızak boyu sıra ışıkları
                {
                    var lp = mid - d * len / 2 + d * len * (k + 0.5f) / 4f;
                    bool on = (int)(t * 2f) % 4 == k;
                    for (int sgn = -1; sgn <= 1; sgn += 2) DrawCircle(lp + o * sgn * wid, Mathf.Max(1.2f, r * 0.014f), on ? Gfx.Hot(new Color(1f, 0.8f, 0.3f), 2f) : new Color(0.4f, 0.3f, 0.1f));
                }
                break;
            }
        }
    }
}
