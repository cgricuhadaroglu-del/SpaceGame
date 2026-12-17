using Godot;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>İstasyon ve ziyaretçileri, simülasyonda kullanılan kare iskele yerleşimine uyar.</summary>
public partial class WorldDecor
{
    /// <summary>Kameranın gördüğü dünya dikdörtgeni (Main her kare yazar); ekran dışı ayrıntı atlanır.</summary>
    public Rect2 View { get; set; } = new(-1e6f, -1e6f, 2e6f, 2e6f);

    /// <summary>Görsel kontrol için ırk dilini ezer (--station-style=mavi|korsan|orun|kul|orgu|kehribar).</summary>
    public static string? DemoStationStyle { get; set; }
    /// <summary>Görsel kontrol için istasyon türünü ezer (--station-kind=trade|mining|forge|farm|frontier|refinery|factory|alien).</summary>
    public static string? DemoStationKind { get; set; }
    /// <summary>Görsel tarama (--station-grid=seviye): tek karede 6 ırk (satır) × 8 tür (sütun) kontak levhası. 0 = kapalı.</summary>
    public static int DemoStationGrid { get; set; }
    public static readonly string[] GridStyles = { "kehribar", "mavi", "korsan", "orun", "kul", "orgu" };
    public static readonly string[] GridKinds = { "trade", "mining", "forge", "farm", "frontier", "refinery", "factory", "alien" };
    public const float GridStep = 4.3f; // yanaşma yarıçapı cinsinden hücre aralığı

    private void DrawStationGrid(Station st, Vector2 c, float r, float t)
    {
        int lv = st.Level; st.Level = DemoStationGrid;
        for (int row = 0; row < GridStyles.Length; row++)
            for (int col = 0; col < GridKinds.Length; col++)
            {
                DemoStationStyle = GridStyles[row]; DemoStationKind = GridKinds[col];
                DrawStationRich(st, c + new Vector2(col, row) * r * GridStep, r, t);
            }
        DemoStationStyle = null; DemoStationKind = null; st.Level = lv;
    }

    private struct StationLook
    {
        public string Style;
        public Color Hull, Accent, Window, Ink;
        public bool Round, Jagged, Organic, Checker, Ember;
    }

    private StationLook LookFor(Station st)
    {
        string style = _sim!.Galaxy.Faction(_sim.CurrentSystem.Owner).ArtStyle ?? "";
        if (StationArtKind(st) == "alien") style = "orun";
        if (DemoStationStyle is not null) style = DemoStationStyle; // bulutta görsel kontrol: --station-style=kul
        var accent = Col(_sim.Galaxy.Faction(_sim.CurrentSystem.Owner).Color, new Color(0.85f, 0.6f, 0.3f));
        var l = new StationLook
        {
            Style = style, Ink = new Color(0.07f, 0.06f, 0.07f), Accent = accent,
            Hull = new Color(0.46f, 0.43f, 0.4f), Window = new Color(1f, 0.82f, 0.5f),
        };
        switch (style)
        {
            case "mavi": l.Round = true; l.Hull = new Color(0.44f, 0.48f, 0.55f); l.Window = new Color(0.6f, 0.85f, 1f); break;
            case "korsan": l.Jagged = true; l.Hull = new Color(0.45f, 0.4f, 0.38f); l.Window = new Color(1f, 0.55f, 0.35f); l.Accent = new Color(0.8f, 0.22f, 0.18f); break;
            case "orun": l.Organic = true; l.Round = true; l.Hull = new Color(0.36f, 0.5f, 0.48f); l.Window = new Color(0.45f, 1f, 0.85f); l.Accent = new Color(0.35f, 0.95f, 0.8f); break;
            case "kul": l.Ember = true; l.Hull = new Color(0.3f, 0.28f, 0.3f); l.Window = new Color(1f, 0.45f, 0.2f); l.Accent = new Color(1f, 0.4f, 0.15f); break;
            case "orgu": l.Checker = true; l.Hull = new Color(0.7f, 0.7f, 0.72f); l.Window = new Color(1f, 0.25f, 0.2f); l.Accent = new Color(1f, 0.2f, 0.15f); break;
        }
        return l;
    }

    /// <summary>Blender seviye sprite'ı (station_&lt;tür&gt;_l1..l3; seviye 4 = l3). Yeni sanat kapalıysa ya da dosya yoksa null.</summary>
    private static ShipArt.Entry? StationLevelArt(Station st) =>
        Settings.NewArt ? ShipArt.World("stations", $"station_{StationArtKind(st)}_l{Mathf.Clamp(st.Level, 1, 3)}") : null;

    /// <summary>Seviye sprite'ını tam boyda, boyamadan çizer (normal haritası CanvasTexture içinde, emisyon üstte).</summary>
    private void DrawStationSprite(ShipArt.Entry art, Vector2 c, float r, float rotation)
    {
        float sz = r * 2.15f;
        DrawSetTransform(c, rotation, Vector2.One);
        var rect = new Rect2(-sz / 2, -sz / 2, sz, sz);
        DrawTextureRect(art.Lit, rect, false);
        if (art.Emit is not null) DrawTextureRect(art.Emit, rect, false, new Color(1.3f, 1.25f, 1.2f, 0.95f));
        DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    private void DrawStationRich(Station st, Vector2 c, float r, float t)
    {
        if (DemoStationGrid == 0 && !View.Grow(r * 3.6f).HasPoint(c)) return;
        int level = Mathf.Clamp(st.Level, 1, 4);
        uint seed = 23;
        foreach (char ch in st.Id) seed = unchecked(seed * 37 + ch);
        float width = st.Grid.Span(r, level);
        var area = new Rect2(c - Vector2.One * (width * .5f), Vector2.One * width);
        var kind = DemoStationKind ?? st.Grid.Kind;
        var style = DemoStationStyle ?? (kind == "alien" ? "orun" : _sim!.Galaxy.Faction(_sim.CurrentSystem.Owner).ArtStyle);
        var tint = HighlightStation == st.Id ? new Color(.83f, 1.15f, .95f) : style switch
        {
            "mavi" or "yolcu" => new Color("80caff"),
            "korsan" => new Color("ff8d73"),
            "orun" or "filiz" => new Color("97efaf"),
            "kul" or "kor" or "gri" => new Color("ffc482"),
            "orgu" => new Color("c0a4ff"),
            _ => Colors.White
        };
        var ink = Colors.White.Lerp(tint, .32f);
        var frame = (seed + (uint)_sim!.CurrentSystem.Id) % 4;
        if (frame > 0)
            DrawTextureRect(GridArt.Get(frame switch { 1 => "outrigger", 2 => "orbital", _ => "garden" }), area, false, ink);
        if (level >= 2) DrawTextureRect(GridArt.Get("dock"), area, false, ink);
        if (level >= 3) DrawTextureRect(GridArt.Get("dock"), area, false, ink, true);
        DrawTextureRect(GridArt.Get("station_" + kind), area, false, ink);
        if (level >= 4) DrawTextureRect(GridArt.Get("hub"), area, false, ink);

        CivicPort.Draw(this,c,width*.5f,style ?? "kehribar",SkySeconds,Settings.VfxScale < .45f,kind);
        if (DemoStationGrid == 0 && ZoomTier <= 1)
        {
            double clock = _sim.Clock.SimSeconds + _sim.Clock.Alpha * Uzay.Sim.SimClock.StepSeconds;
            StationTraffic.DrawApproaches(this, c, r, PortCycle.LocalTime(st.Id,clock), kind == st.Grid.Kind ? st.Grid : PortLayout.Grid(kind), level, Gfx.Q >= 2 ? 3 : Gfx.Q + 1);
        }
    }

    /// <summary>Yıldıza bakan kenar açık, öteki koyu dörtgen modül (ırka göre köşe pahı/yuvarlak/pürüz).</summary>
    private void StationBox(Vector2 center, Vector2 along, float len, float wid, Color col, StationLook lk, Vector2 lightDir, float bevel = 0.25f)
    {
        var ax = along.Normalized(); var ay = ax.Orthogonal();
        float hl = len / 2, hw = wid / 2;
        Vector2[] pts;
        if (lk.Round)
        {
            pts = new Vector2[16];
            for (int k = 0; k < 16; k++)
            {
                float a = k * Mathf.Tau / 16f;
                var v = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                // kapsül: uçlar yarım daire
                float x = Mathf.Sign(v.X) * Mathf.Max(0, hl - hw) + v.X * hw;
                pts[k] = center + ax * x + ay * v.Y * hw;
            }
        }
        else
        {
            float b = Mathf.Min(hw, hl) * bevel * (lk.Jagged ? 1.8f : 1f);
            pts = new[]
            {
                center + ax * (hl - b) + ay * hw, center + ax * hl + ay * (hw - b), center + ax * hl - ay * (hw - b), center + ax * (hl - b) - ay * hw,
                center - ax * (hl - b) - ay * hw, center - ax * hl - ay * (hw - b), center - ax * hl + ay * (hw - b), center - ax * (hl - b) + ay * hw,
            };
            if (lk.Jagged) pts[2] += ax * hw * 0.35f; // korsan: eğri yama
        }
        var shadow = new Vector2[pts.Length];
        for (int k = 0; k < pts.Length; k++) shadow[k] = pts[k] + lightDir * 3f;
        DrawColoredPolygon(shadow, new Color(0, 0, 0, 0.35f));
        DrawColoredPolygon(pts, col);
        // aydınlık/gölge kenarları
        for (int k = 0; k < pts.Length; k++)
        {
            var a = pts[k]; var b2 = pts[(k + 1) % pts.Length];
            var n = (b2 - a).Orthogonal().Normalized();
            if ((a + b2) / 2 - center is var mid && mid.Dot(n) < 0) n = -n;
            float lit = -n.Dot(lightDir);
            var ec = lit > 0 ? col.Lightened(0.22f * lit) : col.Darkened(0.45f * -lit);
            DrawLine(a.Lerp(center, 0.06f), b2.Lerp(center, 0.06f), ec, Mathf.Max(1.5f, wid * 0.12f));
        }
        if (!lk.Checker && len > wid * 1.4f) // ırk boya şeridi + panel çizgileri
        {
            DrawLine(center - ax * hl * 0.55f + ay * hw * 0.45f, center + ax * hl * 0.55f + ay * hw * 0.45f, new Color(lk.Accent, 0.75f), Mathf.Max(1.2f, wid * 0.1f));
            for (int k = -2; k <= 2; k++) { var q = center + ax * hl * 0.3f * k; DrawLine(q - ay * hw * 0.8f, q + ay * hw * 0.2f, new Color(0, 0, 0, 0.22f), 1f); }
        }
        var loop = new Vector2[pts.Length + 1]; pts.CopyTo(loop, 0); loop[^1] = pts[0];
        DrawPolyline(loop, lk.Ink, Mathf.Max(1.2f, wid * 0.06f), true);
        if (lk.Checker)
        {
            int n = Mathf.Max(2, (int)(len / wid * 2));
            for (int k = 0; k < n; k += 2)
            {
                var p0 = center - ax * hl + ax * len * (k + 0.15f) / n;
                var q = new[] { p0 + ay * hw * 0.7f, p0 + ax * len * 0.7f / n + ay * hw * 0.7f, p0 + ax * len * 0.7f / n, p0 };
                DrawColoredPolygon(q, new Color(0.08f, 0.08f, 0.09f));
            }
        }
    }

    private void DrawArm(Vector2 a, Vector2 b, float w, StationLook lk, Vector2 lightDir, float t, int i)
    {
        var d = (b - a).Normalized();
        if (lk.Organic)
        {
            // organik kol: kıvrık, kalınlığı uca doğru incelen damar
            var side = d.Orthogonal() * (b - a).Length() * 0.18f * (i % 2 == 0 ? 1 : -1);
            Vector2 prev = a;
            for (int k = 1; k <= 12; k++)
            {
                float s = k / 12f;
                var p = a.Lerp(b, s) + side * Mathf.Sin(s * Mathf.Pi) + side * 0.15f * Mathf.Sin(t * 0.8f + i + s * 4);
                float ww = w * (1.6f - 0.8f * s);
                DrawLine(prev, p, lk.Ink, ww * 1.6f); DrawLine(prev, p, lk.Hull, ww);
                DrawLine(prev, p, Gfx.Hot(new Color(lk.Accent, 0.7f), 1.3f), ww * 0.25f);
                prev = p;
            }
            return;
        }
        StationBox((a + b) / 2, d, (b - a).Length(), w * 2f, lk.Hull.Darkened(0.12f), lk, lightDir, 0.15f);
        // makas kafes (truss) ayrıntısı
        int n = Mathf.Max(3, (int)((b - a).Length() / (w * 2.2f)));
        var o = d.Orthogonal() * w * 0.7f;
        for (int k = 0; k < n; k++)
        {
            var p = a.Lerp(b, (k + 0.5f) / n);
            DrawLine(p - o, a.Lerp(b, (k + 1f) / n) + o, new Color(lk.Ink, 0.6f), 1.2f);
        }
        // kovalayan yaklaşma ışıkları (pist yönüne akar)
        for (int k = 0; k < n; k++)
        {
            float ph = Mathf.PosMod(t * 1.6f - k / (float)n + i * 0.13f, 1f);
            var p = a.Lerp(b, (k + 0.5f) / n);
            float on = ph < 0.18f ? 1f : 0.15f;
            DrawCircle(p + o * 1.15f, w * 0.18f, Gfx.Hot(new Color(lk.Accent.Lerp(Colors.White, 0.3f), on), 1f + 1.5f * on));
            DrawCircle(p - o * 1.15f, w * 0.18f, Gfx.Hot(new Color(lk.Accent.Lerp(Colors.White, 0.3f), on), 1f + 1.5f * on));
        }
        if (lk.Jagged)
            for (int k = 0; k < n; k += 2) { var p = a.Lerp(b, (k + 0.3f) / n); DrawLine(p - o, p + o, new Color(0.95f, 0.75f, 0.15f), w * 0.5f); }
    }

    private void DrawPad(Vector2 p, Vector2 dir, float s, StationLook lk, Vector2 lightDir, float t, int i, bool docked, Station st)
    {
        var ax = dir; var ay = dir.Orthogonal();
        if (lk.Organic)
        {
            // organik: açık çiçek/kapsül yuva
            for (int k = 0; k < 5; k++)
            {
                float a = dir.Angle() + (k - 2) * 0.5f;
                var tip = p + Vector2.FromAngle(a) * s * 1.1f;
                DrawLine(p, tip, lk.Ink, s * 0.35f); DrawLine(p, tip, lk.Hull.Lightened(0.1f), s * 0.22f);
                DrawCircle(tip, s * 0.12f, Gfx.Hot(lk.Accent, 1.4f + 0.5f * Mathf.Sin(t * 2 + k + i)));
            }
        }
        else
        {
            StationBox(p, ax, s * 2f, s * 2f, lk.Hull.Darkened(0.25f), lk, lightDir, 0.3f);
            // pist işaretleri: kenar şeridi + orta çizgi
            var q = s * 0.78f;
            var corners = new[] { p + (ax + ay) * q, p + (ax - ay) * q, p + (-ax - ay) * q, p + (-ax + ay) * q, p + (ax + ay) * q };
            DrawPolyline(corners, new Color(lk.Accent, 0.55f), 1.6f, true);
            DrawLine(p - ax * q * 0.8f, p + ax * q * 0.8f, new Color(1, 1, 1, 0.35f), 1.4f);
            // köşe pist ışıkları sırayla yanar
            for (int k = 0; k < 4; k++)
            {
                bool on = Mathf.PosMod(t * 2f + k * 0.25f + i * 0.1f, 1f) < 0.3f;
                DrawCircle(corners[k], s * 0.07f, on ? Gfx.Hot(new Color(0.5f, 1f, 0.6f), 2.2f) : new Color(0.15f, 0.3f, 0.2f));
            }
        }
        if (!docked) return;
        // rıhtımdaki gemi: ırkın küçük gövdesi, piste kenetli, burnu dışarı
        string[] hulls = { "hull_scout", "hull_hauler", "hull_interceptor", "hull_freighter", "hull_miner" };
        string id = hulls[(i + st.Id.Length) % hulls.Length];
        if (ShipArt.Hull(id, lk.Style == "orun" ? "orun" : lk.Style) is { } h)
        {
            var sz = h.Lit.GetSize();
            float k = s * 2.1f / Mathf.Max(sz.X, sz.Y);
            DrawSetTransform(p + dir * s * 0.15f, dir.Angle(), Vector2.One * k);
            DrawTextureRect(h.Lit, new Rect2(-sz / 2, sz), false);
            if (h.Emit is not null) DrawTextureRect(h.Emit, new Rect2(-sz / 2, sz), false, new Color(1, 1, 1, 0.6f));
            DrawSetTransform(Vector2.Zero, 0, Vector2.One);
            // kenet kelepçeleri
            DrawLine(p - ay * s * 0.95f, p - ay * s * 0.55f, lk.Ink, s * 0.16f);
            DrawLine(p + ay * s * 0.95f, p + ay * s * 0.55f, lk.Ink, s * 0.16f);
        }
    }

    private void DrawHabitatRing(Vector2 c, float rad, float w, float spin, int mods, StationLook lk, Vector2 lightDir, float t, bool close)
    {
        // taşıyıcı halka + dönen yaşam modülleri, her modülde pencere sırası
        DrawArc(c, rad, 0, Mathf.Tau, 96, lk.Ink, w * 0.55f, true);
        DrawArc(c, rad, 0, Mathf.Tau, 96, lk.Hull.Darkened(0.35f), w * 0.32f, true);
        for (int s = 0; s < 4; s++) // jant telleri
        {
            var d = Vector2.FromAngle(spin + s * Mathf.Pi / 2 + 0.3f);
            DrawLine(c + d * rad * 0.62f, c + d * rad, lk.Ink, w * 0.3f);
            DrawLine(c + d * rad * 0.62f, c + d * rad, lk.Hull.Darkened(0.1f), w * 0.15f);
        }
        float arc = Mathf.Tau / mods;
        for (int m = 0; m < mods; m++)
        {
            float a = spin + m * arc;
            var n = Vector2.FromAngle(a + arc * 0.5f);
            var p = c + n * rad;
            float lit = Mathf.Clamp(-n.Dot(lightDir), -1, 1);
            var col = (m % 4 == 3 ? lk.Accent.Lerp(lk.Hull, 0.45f) : lk.Hull).Lightened(0.08f * Mathf.Max(0, lit)).Darkened(0.15f * Mathf.Max(0, -lit));
            StationBox(p, n.Orthogonal(), rad * arc * 0.82f, w, col, lk, lightDir, 0.3f);
            if (!close) continue;
            // pencere sırası: bazıları sönük (gece vardiyası), nadiren titrer
            int win = 6;
            var tang = n.Orthogonal();
            for (int k = 0; k < win; k++)
            {
                uint hsh = (uint)(m * 31 + k * 7);
                if (hsh % 5 == 0) continue;
                var wp = p + tang * (k - (win - 1) / 2f) * rad * arc * 0.11f - n * w * 0.08f;
                float fl = hsh % 11 == 0 ? (Mathf.Sin(t * 7 + k) > 0.3f ? 1f : 0.4f) : 1f;
                DrawRect(new Rect2(wp - new Vector2(w * 0.1f, w * 0.13f), new Vector2(w * 0.2f, w * 0.26f)), Gfx.Hot(new Color(lk.Window, fl), 1.25f));
            }
        }
        Glow.Shock(this, c, rad * 1.04f, new Color(lk.Window, 0.05f));
    }

    private void DrawScaffold(Vector2 c, float rad, float w, float rot, StationLook lk, float t)
    {
        // inşaat iskelesi: yarım kafes halka + vinç kolu + kaynak kıvılcımı (seviye atlayınca tamamlanır)
        float a0 = rot + 0.4f, a1 = a0 + Mathf.Pi * 0.85f;
        DrawArc(c, rad, a0, a1, 40, new Color(lk.Hull, 0.55f), 1.5f, true);
        DrawArc(c, rad + w, a0, a1, 40, new Color(lk.Hull, 0.55f), 1.5f, true);
        for (int k = 0; k <= 14; k++)
        {
            float a = Mathf.Lerp(a0, a1, k / 14f), b = Mathf.Lerp(a0, a1, (k + 1) / 14f);
            DrawLine(c + Vector2.FromAngle(a) * rad, c + Vector2.FromAngle(a) * (rad + w), new Color(lk.Hull, 0.5f), 1.2f);
            if (k < 14) DrawLine(c + Vector2.FromAngle(a) * rad, c + Vector2.FromAngle(b) * (rad + w), new Color(lk.Hull, 0.35f), 1f);
        }
        // vinç
        var cp = c + Vector2.FromAngle(a1) * (rad + w * 0.5f);
        float swing = a1 + Mathf.Pi * 0.6f + 0.25f * Mathf.Sin(t * 0.4f);
        var tip = cp + Vector2.FromAngle(swing) * rad * 0.35f;
        DrawLine(cp, tip, lk.Ink, w * 0.5f); DrawLine(cp, tip, new Color(0.95f, 0.75f, 0.2f), w * 0.28f);
        if (Mathf.PosMod(t * 1.3f, 1f) < 0.5f)
        {
            var wp = c + Vector2.FromAngle(a1 - 0.05f) * (rad + w * 0.5f);
            Glow.Disc(this, wp, w * 1.6f, Gfx.Hot(new Color(0.7f, 0.9f, 1f, 0.8f), 2f), Glow.Hot);
            for (int k = 0; k < 4; k++)
            {
                var sp = wp + Vector2.FromAngle(t * 9 + k * 1.7f) * w * (0.6f + Mathf.PosMod(t * 3 + k * 0.3f, 1f));
                DrawCircle(sp, 1.2f, Gfx.Hot(new Color(1f, 0.85f, 0.5f), 2.5f));
            }
        }
    }

    private void DrawSolarWing(Vector2 root, Vector2 dir, float len, float wid, StationLook lk, Vector2 lightDir, float t)
    {
        var ay = dir.Orthogonal();
        DrawLine(root, root + dir * len, lk.Ink, wid * 0.12f);
        int cells = 5;
        for (int k = 0; k < cells; k++)
        {
            var p = root + dir * len * (0.18f + 0.82f * (k + 0.5f) / cells);
            var q = new[] { p - dir * len * 0.075f - ay * wid, p + dir * len * 0.075f - ay * wid, p + dir * len * 0.075f + ay * wid, p - dir * len * 0.075f + ay * wid };
            var cell = lk.Ember ? new Color(0.2f, 0.12f, 0.1f) : lk.Checker ? new Color(0.1f, 0.1f, 0.12f) : new Color(0.12f, 0.2f, 0.36f);
            DrawColoredPolygon(q, cell);
            // hücre ızgarası ve yıldız parıltısı (açıya göre gezinen yansıma)
            for (int g = 1; g < 3; g++) DrawLine(q[0].Lerp(q[3], g / 3f), q[1].Lerp(q[2], g / 3f), new Color(0.4f, 0.55f, 0.8f, 0.35f), 1f);
            float glint = Mathf.Max(0, Mathf.Sin(t * 0.3f + k * 0.7f + dir.Dot(lightDir) * 3f));
            DrawColoredPolygon(new[] { q[0].Lerp(q[1], 0.1f), q[0].Lerp(q[1], 0.45f), q[3].Lerp(q[2], 0.25f), q[3].Lerp(q[2], 0.0f) }, new Color(0.7f, 0.85f, 1f, 0.12f + 0.25f * glint * glint));
            DrawPolyline(new[] { q[0], q[1], q[2], q[3], q[0] }, lk.Ink, 1.4f, true);
        }
    }

    private void DrawRadiator(Vector2 root, Vector2 dir, float len, float wid, StationLook lk, float t, int i)
    {
        var ay = dir.Orthogonal();
        for (int k = 0; k < 4; k++)
        {
            var p = root + dir * len * (0.25f + 0.22f * k);
            var a = p - ay * wid * 1.8f; var b = p + ay * wid * 1.8f;
            DrawLine(a, b, lk.Ink, wid * 0.9f);
            float heat = 0.55f + 0.25f * Mathf.Sin(t * 0.9f + k + i);
            DrawLine(a, b, Gfx.Hot(new Color(1f, 0.45f + 0.15f * heat, 0.18f) * new Color(1, 1, 1, 1), 1f + heat), wid * 0.45f);
        }
        DrawLine(root, root + dir * len, lk.Ink, wid * 0.5f);
    }

    private void DrawOrganicFrond(Vector2 c, Vector2 dir, float r0, float len, StationLook lk, float t)
    {
        // orun/uzaylı: biyolüminesan yaprak (güneş paneli yerine)
        var ay = dir.Orthogonal();
        var pts = new Vector2[14];
        for (int k = 0; k < 7; k++)
        {
            float s = k / 6f;
            float wv = Mathf.Sin(s * Mathf.Pi) * len * 0.22f;
            var p = c + dir * (r0 + len * s) + ay * len * 0.05f * Mathf.Sin(t * 0.6f + s * 3);
            pts[k] = p + ay * wv; pts[13 - k] = p - ay * wv;
        }
        DrawColoredPolygon(pts, new Color(lk.Hull.Darkened(0.2f), 0.9f));
        var loop = new Vector2[15]; pts.CopyTo(loop, 0); loop[14] = pts[0];
        DrawPolyline(loop, lk.Ink, 2f, true);
        for (int k = 1; k < 6; k++)
            DrawLine(pts[k].Lerp(pts[13 - k], 0.5f), pts[k], Gfx.Hot(new Color(lk.Accent, 0.4f + 0.3f * Mathf.Sin(t * 1.5f + k)), 1.4f), 1.4f);
    }
}
