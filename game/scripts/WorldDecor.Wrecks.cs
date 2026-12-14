using System.Collections.Generic;
using Godot;

namespace Uzay.Game;

/// <summary>
/// 14.12 sanat eleştirisi 4: enkaz gemiler "aşırı kötü". Enkaz artık geminin kendi gövde çiziminden kesilmiş parçalar:
/// pürüzlü kırık hatlarla 2-3 parçaya bölünür, parçalar yavaşça ayrılıp döner; kırık kenarda açıkta iç yapı (koyu boşluk +
/// kaburga), kızgın metal kenar (sıcaklık zamanla söner), sarkan kablolar, ara ara kıvılcım, sönük duman, kurum lekeleri,
/// çevrede yüzen küçük kırıntılar. Irk dili gövde çiziminden gelir. Toplanabilir enkazda hafif nabızlı vurgu.
/// Kargosuz ölen gemiler için kısa ömürlü süs enkazı (hulk) Main'den eklenir (yalnız görsel, simde yok).
/// </summary>
public partial class WorldDecor
{
    private sealed class Hulk
    {
        public string Hull = ""; public string Style = "";
        public Vector2 Pos; public float Angle, Radius; public uint Seed; public double Born;
    }
    private readonly List<Hulk> _hulks = new();
    private const float HulkLife = 75f;
    private double _hulkClock;

    /// <summary>Kargosuz yok olan gemi için süs enkazı (en çok kaliteye göre 8/16/28).</summary>
    public void AddHulk(string hull, string style, Vector2 pos, float angle, float radiusUnits, uint seed, float age0 = 0f)
    {
        int max = Gfx.Q switch { 0 => 8, 1 => 16, _ => 28 };
        if (_hulks.Count >= max) _hulks.RemoveAt(0);
        _hulks.Add(new Hulk { Hull = hull, Style = style, Pos = pos, Angle = angle, Radius = radiusUnits, Seed = seed, Born = _hulkClock - age0 });
    }

    public void ClearHulks() => _hulks.Clear();

    private static readonly string[] WreckHulls = { "hull_scout", "hull_hauler", "hull_corvette", "hull_frigate", "hull_freighter", "hull_interceptor" };

    private void DrawHulks(float t)
    {
        _hulkClock += GetProcessDeltaTime(); // oyun karesiyle ilerler (yavaş karede enkaz erken soğumasın)
        double now = _hulkClock;
        _hulks.RemoveAll(h => now - h.Born > HulkLife);
        foreach (var h in _hulks)
        {
            float age = (float)(now - h.Born);
            float fade = Mathf.Clamp((HulkLife - age) / 12f, 0, 1);
            DrawHulkArt(h.Hull, h.Style, h.Pos, h.Radius * U, h.Angle, h.Seed, age, fade, false, 3);
        }
    }

    /// <summary>
    /// Kırık gövde çizimi. len yarıçap (px), age saniye (ayrılma, sönme), alpha genel görünürlük, pieces 1 = bütün ama yaralı (terk edilmiş gemi).
    /// </summary>
    private void DrawHulkArt(string hull, string style, Vector2 c, float rad, float angle, uint seed, float age, float alpha, bool glowRing, int pieces, float spreadMul = 1f, float heatMul = 1f)
    {
        if (!View.Grow(rad * 3f).HasPoint(c) || alpha <= 0.01f) return;
        var art = ShipArt.Hull(hull, style) ?? ShipArt.Hull(hull);
        if (art is null) return;
        float t = (float)Time.GetTicksMsec() / 1000f;
        var rng = new RandomNumberGenerator { Seed = seed * 2654435761u + 17 };
        var tex = art.Lit;
        var ts = tex.GetSize();
        float k = rad * 2.1f / Mathf.Max(ts.X, ts.Y);
        var half = ts * 0.5f * k;                           // yerel yarı boyut (px), +X burun
        float heat = Mathf.Clamp(1f - age / 45f, 0f, 1f) * heatMul;    // kızgın kenar ~45 sn'de söner
        float spread = Mathf.Min(1f, age / 25f) * spreadMul;  // parçalar ilk 25 sn ayrılır

        // kesim hatları: boyuna eksene dik (biraz eğik), pürüzlü
        var cuts = new List<float>();
        for (int i = 1; i < pieces; i++) cuts.Add(Mathf.Lerp(-0.55f, 0.55f, (i + rng.RandfRange(-0.25f, 0.25f)) / pieces) * 1f);
        cuts.Sort();
        float[] edges = new float[cuts.Count + 2];
        edges[0] = -1f; edges[^1] = 1f;
        for (int i = 0; i < cuts.Count; i++) edges[i + 1] = cuts[i];
        var cutJag = new List<Vector2[]>();
        for (int i = 0; i < cuts.Count; i++)
        {
            // kesik çizgisi: y -1..1 boyunca x = cut + eğim*y + pürüz
            float tilt = rng.RandfRange(-0.35f, 0.35f);
            // düzensiz yırtık: farklı aralık ve genlikte kırıklar (testere dişi değil)
            var line = new Vector2[13];
            float drift = 0f;
            for (int j = 0; j < 13; j++)
            {
                float y = -1f + j / 6f + (j > 0 && j < 12 ? rng.RandfRange(-0.05f, 0.05f) : 0f);
                drift = Mathf.Clamp(drift + rng.RandfRange(-0.07f, 0.07f), -0.12f, 0.12f);
                float spike = rng.Randf() < 0.25f ? rng.RandfRange(-0.13f, 0.13f) : rng.RandfRange(-0.03f, 0.03f);
                line[j] = new Vector2(cuts[i] + tilt * y * 0.3f + drift + spike, y);
            }
            cutJag.Add(line);
        }
        var rot = Transform2D.Identity.Rotated(angle);
        var ink = new Color(0.06f, 0.05f, 0.05f, alpha);
        var char_ = new Color(0.66f, 0.6f, 0.56f, alpha);    // isli, soluk gövde rengi

        for (int pi = 0; pi <= cuts.Count; pi++)
        {
            // parça çokgeni (normalize -1..1 uzay): sol kesik (ya da kıç) → sağ kesik (ya da burun)
            var poly = new List<Vector2>();
            // sol sınır y 1→-1 (kıç ya da önceki kesik ters), sağ sınır y -1→1 (sonraki kesik ya da burun)
            if (pi == 0) { poly.Add(new Vector2(-1, 1)); poly.Add(new Vector2(-1, -1)); }
            else { var a0 = cutJag[pi - 1]; for (int j = a0.Length - 1; j >= 0; j--) poly.Add(a0[j]); }
            if (pi == cuts.Count) { poly.Add(new Vector2(1, -1)); poly.Add(new Vector2(1, 1)); }
            else foreach (var v in cutJag[pi]) poly.Add(v);

            // parça hareketi: kesikten uzaklaşır, yavaşça döner
            float mid = (edges[pi] + edges[pi + 1]) * 0.5f;
            var drift = new Vector2(mid * 0.85f + rng.RandfRange(-0.1f, 0.1f), rng.RandfRange(-0.35f, 0.35f)) * rad * spread * (pieces > 1 ? 1f : 0f);
            float spin = rng.RandfRange(-0.06f, 0.06f) * (pieces > 1 ? 1f : 0.2f);
            float prot = spin * (age + t * 0.3f);
            var pc = c + rot.BasisXform(drift);
            var xf = new Transform2D(angle + prot, pc);

            var pts = new Vector2[poly.Count];
            var uvs = new Vector2[poly.Count];
            var cols = new Color[poly.Count];
            for (int j = 0; j < poly.Count; j++)
            {
                var lp = new Vector2(poly[j].X * half.X, poly[j].Y * half.Y);
                pts[j] = xf * lp;
                uvs[j] = new Vector2(poly[j].X * 0.5f + 0.5f, poly[j].Y * 0.5f + 0.5f);
                cols[j] = char_;
            }
            if (Geometry2D.TriangulatePolygon(pts).Length == 0) continue;
            DrawPolygon(pts, cols, uvs, tex);

            // kurum lekeleri
            for (int s = 0; s < 3; s++)
            {
                var sp = xf * new Vector2(rng.RandfRange(edges[pi], edges[pi + 1]) * half.X, rng.RandfRange(-0.5f, 0.5f) * half.Y);
                Glow.Disc(this, sp, rad * rng.RandfRange(0.15f, 0.3f), new Color(0.02f, 0.015f, 0.01f, 0.45f * alpha));
            }

            // kırık kenarlar: açık iç yapı + kaburga + kızgın kenar + kablolar
            void Edge(Vector2[] line, bool rightSide)
            {
                var wp = new Vector2[line.Length];
                for (int j = 0; j < line.Length; j++) wp[j] = xf * new Vector2(line[j].X * half.X, line[j].Y * half.Y * 0.92f);
                var inward = (xf.BasisXform(new Vector2(rightSide ? -1 : 1, 0))).Normalized();
                // iç boşluk bandı
                var inner = new Vector2[wp.Length];
                for (int j = 0; j < wp.Length; j++) inner[j] = wp[j] + inward * rad * 0.09f;
                for (int j = 0; j + 1 < wp.Length; j++)
                    DrawColoredPolygon(new[] { wp[j], wp[j + 1], inner[j + 1], inner[j] }, new Color(0.05f, 0.04f, 0.045f, 0.92f * alpha));
                // kaburgalar ve güverte çizgileri
                for (int j = 1; j < wp.Length - 1; j += 2)
                    DrawLine(wp[j], inner[j] + inward * rad * 0.05f, new Color(0.55f, 0.5f, 0.46f, 0.8f * alpha), Mathf.Max(1f, rad * 0.025f));
                DrawPolyline(inner, new Color(0.32f, 0.3f, 0.28f, 0.7f * alpha), Mathf.Max(1f, rad * 0.018f));
                // kızgın kenar (titrek) + soğuyunca koyu
                float fl = 0.75f + 0.25f * Mathf.Sin(t * 9f + seed);
                if (heat > 0.02f)
                {
                    DrawPolyline(wp, Gfx.Hot(new Color(1f, 0.45f + 0.35f * heat, 0.12f, alpha * heat * fl), 1.2f + 0.8f * heat), Mathf.Max(1.5f, rad * 0.035f));
                    for (int j = 0; j < wp.Length; j += 3) Glow.Disc(this, wp[j], rad * 0.16f, new Color(1f, 0.45f, 0.15f, 0.3f * heat * alpha * fl), Glow.Hot);
                }
                else DrawPolyline(wp, ink, Mathf.Max(1.2f, rad * 0.02f));
                // sarkan kablolar: kesikten dışarı, hafif salınım
                int nc = 2 + (int)(seed % 2);
                for (int cb = 0; cb < nc; cb++)
                {
                    var a0 = wp[2 + (cb * 4) % (wp.Length - 4)];
                    var outward = -inward;
                    float L = rad * (0.18f + 0.1f * cb);
                    float sw = Mathf.Sin(t * 0.9f + cb * 1.7f + seed) * 0.35f;
                    var p1 = a0 + outward.Rotated(sw) * L * 0.55f + inward.Orthogonal() * L * 0.25f;
                    var p2 = a0 + outward.Rotated(sw * 1.6f) * L;
                    var curve = new Vector2[7];
                    for (int q = 0; q < 7; q++) { float u = q / 6f; curve[q] = a0.Lerp(p1, u).Lerp(p1.Lerp(p2, u), u); }
                    var cc = cb % 2 == 0 ? new Color(0.75f, 0.25f, 0.18f, alpha) : new Color(0.25f, 0.45f, 0.75f, alpha);
                    DrawPolyline(curve, ink, Mathf.Max(1.5f, rad * 0.028f));
                    DrawPolyline(curve, cc, Mathf.Max(1f, rad * 0.014f));
                    // kopuk kablo ucunda kıvılcım
                    if (Mathf.PosMod(t * 1.3f + cb * 0.41f + seed * 0.01f, 1f) < 0.12f && alpha > 0.3f)
                    {
                        Glow.Disc(this, p2, rad * 0.06f, Gfx.Hot(new Color(0.7f, 0.85f, 1f, 0.7f), 1.6f), Glow.Hot);
                        for (int sp2 = 0; sp2 < 4; sp2++)
                            DrawLine(p2, p2 + Vector2.FromAngle(t * 13 + sp2 * 1.6f) * rad * 0.1f, Gfx.Hot(new Color(1f, 0.9f, 0.6f, alpha), 2.5f), 1.2f);
                    }
                }
                // sönük duman: kesikten yükselip dağılan
                if (Gfx.Q >= 1)
                    for (int s2 = 0; s2 < 3; s2++)
                    {
                        float u = Mathf.PosMod(t * 0.18f + s2 * 0.33f + seed * 0.07f, 1f);
                        var sp = wp[wp.Length / 2] - inward * rad * (0.1f + 0.7f * u) + Vector2.FromAngle(seed + s2) * rad * 0.2f * u;
                        Glow.Disc(this, sp, rad * (0.15f + 0.35f * u), new Color(0.22f, 0.21f, 0.22f, 0.28f * (1 - u) * alpha * (0.4f + 0.6f * heat)));
                    }
            }
            if (pi > 0) Edge(cutJag[pi - 1], false);
            if (pi < cuts.Count) Edge(cutJag[pi], true);
        }

        // Blender enkaz parçaları (14.12): yeni sanat açıkken kopmuş levha/kiriş/motor artıkları gövde parçalarının çevresinde, tohumdan seçilir (yoksa atlanır)
        if (Settings.NewArt && pieces > 1 && spreadMul >= 0.5f)
        {
            var wr = new RandomNumberGenerator { Seed = seed * 747796405u + 2891336453u };
            int nw = Mathf.Clamp(1 + (int)(rad / (4f * U)), 1, 4);
            float spreadW = 0.6f + 0.4f * Mathf.Min(1f, age / 25f) * spreadMul;
            for (int wi = 0; wi < nw; wi++)
            {
                int id = 1 + (int)(wr.Randi() % 12);
                float da = wr.Randf() * Mathf.Tau, dd = wr.RandfRange(0.85f, 1.4f), a0 = wr.Randf() * Mathf.Tau, sp = wr.RandfRange(-0.05f, 0.05f);
                var wa = ShipArt.World("wrecks", $"wreck_{id:00}");
                if (wa is null) continue;
                var ws = wa.Lit.GetSize() * k * 1.2f;
                if (ws.X > rad * 1.6f) ws *= rad * 1.6f / ws.X;   // küçük gemide parça gemiden büyük olmasın
                var wc = c + rot.BasisXform(Vector2.FromAngle(da) * dd * rad * spreadW);
                DrawSetTransform(wc, angle + a0 + sp * (age + t * 0.3f), Vector2.One);
                var wrect = new Rect2(-ws / 2, ws);
                DrawTextureRect(wa.Lit, wrect, false, new Color(1f, 0.97f, 0.94f, alpha));
                if (wa.Emit is not null && heat > 0.02f)
                    DrawTextureRect(wa.Emit, wrect, false, Gfx.Hot(new Color(1f, 0.75f, 0.5f, alpha * heat * (0.75f + 0.25f * Mathf.Sin(t * 7f + wi))), 1.1f + 0.6f * heat));
                DrawSetTransform(Vector2.Zero, 0, Vector2.One);
            }
        }

        // yüzen kırıntılar: aynı dokudan küçük üçgen parçalar, yavaş yörünge
        int shards = Gfx.Q switch { 0 => 3, 1 => 6, _ => 10 };
        for (int s = 0; s < shards; s++)
        {
            float ang = rng.Randf() * Mathf.Tau + t * rng.RandfRange(-0.05f, 0.05f);
            float dist = rad * rng.RandfRange(0.9f, 1.8f) * (0.6f + 0.4f * spread);
            var sp = c + Vector2.FromAngle(ang) * dist;
            float sz = rad * rng.RandfRange(0.06f, 0.16f);
            float r0 = rng.Randf() * Mathf.Tau + t * rng.RandfRange(-0.8f, 0.8f);
            var uvc = new Vector2(rng.RandfRange(0.2f, 0.8f), rng.RandfRange(0.3f, 0.7f));
            var tri = new[] { sp + Vector2.FromAngle(r0) * sz, sp + Vector2.FromAngle(r0 + 2.3f) * sz * 0.8f, sp + Vector2.FromAngle(r0 + 4.1f) * sz * 0.6f };
            var tuv = new[] { uvc, uvc + new Vector2(0.05f, 0.02f), uvc + new Vector2(0.01f, 0.06f) };
            DrawPolygon(tri, new[] { char_, char_, char_ }, tuv, tex);
            DrawPolyline(new[] { tri[0], tri[1], tri[2], tri[0] }, new Color(ink, 0.7f * alpha), 1f);
            if (heat > 0.3f && s % 3 == 0) DrawCircle(tri[0], 1.3f, Gfx.Hot(new Color(1f, 0.5f, 0.15f, heat * alpha), 2f));
        }

        if (glowRing)
        {
            // toplanabilir: hafif nabızlı halka (eskisinden sakin), ganimet simgesi çağıranda
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 2.4f + seed);
            DrawArc(c, rad * 1.5f + pulse * 3f, 0, Mathf.Tau, 48, new Color(0.6f, 0.9f, 1f, (0.1f + 0.16f * pulse) * alpha), 1.5f, true);
        }
    }
}
