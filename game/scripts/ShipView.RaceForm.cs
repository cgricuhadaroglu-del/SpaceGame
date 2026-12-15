using System.Collections.Generic;
using Godot;
using Uzay.Sim.Ships;

namespace Uzay.Game;

/// <summary>
/// 14.12 sanat eleştirisi 6: "uzaylı gemilerin geometrisi daha değişik olabilir". Parça ızgarası (oynanış) aynı kalır; ırkın
/// biyolojisi/felsefesi gövdenin DIŞINA eklenen biçimlerle okunur. Hepsi ayrı küçük düğümler: bir kez çizilir, yalnız
/// dönüşümleri canlandırılır (yeniden çizim yok, 200+ gemide ucuz).
///  Orun: asimetrik, kıçtan sarkan dalgalanan dokunaçlar + tek yanlı hilal yüzgeç (canlı, organik).
///  Kül: gövde çevresinde yüzen kömür-kristal kıymıklar (kor damarlı), burunda taç diken; yavaş yörünge.
///  Sayıcılar (örgü): gövdeden boşlukla ayrık dama küpler; belli aralıklarla kesik adımlarla açılıp kapanır, kırmızı tarama.
///  Korsan: tek yana kaynaklı hurda plaka kanadı, yana kaymış koç mahmuzu, perçinler (asimetrik).
/// Editörde kare kare kurulan gemiye de uygular (stil gemiden gelir).
/// </summary>
public partial class ShipView
{
    private sealed partial class FormPiece : Node2D
    {
        public System.Action<CanvasItem>? Paint;
        public Vector2 Base; public float BaseRot, Sway, SwaySpeed, Phase, Bob, Orbit, Step;
        public override void _Draw() => Paint?.Invoke(this);
    }

    private readonly List<FormPiece> _form = new();
    private ShipDesign? _formFor;
    private string _formStyle = "";

    private void EnsureRaceForm()
    {
        if (Ship is null) return;
        var d = Ship.Design;
        string st = d.Blueprint.Race ?? Ship.Style ?? ""; // ırk gemisi kimin elinde olursa olsun kendi ırkının canlı parçalarını taşır
        if (ReferenceEquals(d, _formFor) && st == _formStyle) return;
        foreach (var f in _form) f.QueueFree();
        _form.Clear();
        _formFor = d; _formStyle = st;
        if (st is not ("orun" or "kul" or "orgu" or "korsan")) return;
        // v0.57: ırkın kendi gövde biçimi olan gemide siluet zaten ırk dilinde. Kül'ün süzülen bıçakları ve korsanın eklenti kanadı
        // dikdörtgen gövde için yapılmıştı, ok ucu / yamalı gövdenin yanında havada kalıyor: bu gemilerde çizilmez (Kül'de kor çatlağı var).
        // v0.66: Sayıcı gemisinin süzülen küpleri de öyle: küp kümesi gövdenin yanında başıboş beyaz kare gibi duruyordu.
        if (d.Blueprint.Race is "kul" or "korsan" or "orgu") return;
        var hr = HullRect(d);
        float L = hr.Size.X, W = hr.Size.Y;
        var rng = new RandomNumberGenerator { Seed = (ulong)(d.Blueprint.Id.GetHashCode() & 0x7fffffff) + 11 };
        var ink = new Color(0.06f, 0.05f, 0.06f);

        FormPiece Add(Vector2 basePos, float rot, System.Action<CanvasItem> paint, bool behind)
        {
            var p = new FormPiece { Paint = paint, Base = basePos, BaseRot = rot, Position = basePos, Rotation = rot, ShowBehindParent = behind, Phase = rng.Randf() * Mathf.Tau };
            AddChild(p); _form.Add(p); return p;
        }

        switch (st)
        {
            case "orun":
            {
                var body = new Color(0.22f, 0.4f, 0.38f); var vein = new Color(0.35f, 1f, 0.8f);
                // kıç dokunaçları: asimetrik uzunluk, her biri kendi kökünden salınır
                int n = 2 + (int)(W / 60f);
                for (int i = 0; i < n; i++)
                {
                    float y = Mathf.Lerp(hr.Position.Y + W * 0.2f, hr.End.Y - W * 0.2f, n == 1 ? 0.5f : i / (float)(n - 1));
                    float len = L * rng.RandfRange(0.35f, 0.65f), wid = W * rng.RandfRange(0.11f, 0.17f);
                    float bend = rng.RandfRange(-0.5f, 0.5f);
                    var p = Add(new Vector2(hr.Position.X + W * 0.1f, y), Mathf.Pi + bend * 0.3f, ci => Tendril(ci, len, wid, bend, body, vein, ink), true);
                    p.Sway = 0.18f; p.SwaySpeed = rng.RandfRange(0.9f, 1.5f);
                }
                // tek yanlı hilal yüzgeç (sol)
                float fl = L * 0.55f, fw = W * 0.45f;
                var fin = Add(new Vector2(hr.Position.X + L * 0.55f, hr.Position.Y + W * 0.08f), 0f, ci => Crescent(ci, fl, fw, body.Darkened(0.1f), vein, ink), true);
                fin.Sway = 0.05f; fin.SwaySpeed = 0.6f;
                break;
            }
            case "kul":
            {
                var coal = new Color(0.14f, 0.12f, 0.13f); var ember = new Color(1f, 0.42f, 0.14f);
                int n = 5 + (int)(L / 90f);
                for (int i = 0; i < n; i++)
                {
                    bool top = i % 2 == 0;
                    float x = Mathf.Lerp(hr.Position.X + L * 0.1f, hr.End.X - L * 0.15f, (i + 0.5f) / n);
                    float y = top ? hr.Position.Y - W * rng.RandfRange(0.18f, 0.4f) : hr.End.Y + W * rng.RandfRange(0.18f, 0.4f);
                    float len = W * rng.RandfRange(0.5f, 0.95f), wid = len * rng.RandfRange(0.24f, 0.36f);
                    var p = Add(new Vector2(x, y), rng.RandfRange(-0.6f, 0.6f) + (top ? -0.3f : 0.3f), ci => Shard(ci, len, wid, coal, ember, ink), false);
                    p.Bob = W * 0.05f; p.Sway = 0.15f; p.SwaySpeed = rng.RandfRange(0.3f, 0.6f);
                }
                // burunda taç diken (sabit, asimetrik)
                Add(new Vector2(hr.End.X - W * 0.05f, hr.Position.Y + W * 0.35f), -0.25f, ci => Shard(ci, W * 0.8f, W * 0.18f, coal, ember, ink), true);
                break;
            }
            case "orgu":
            {
                float s = Mathf.Clamp(W * 0.17f, 6f, 26f), gap = s * 0.9f;
                int n = Mathf.Max(2, (int)(L / (s * 2.6f)));
                for (int side = -1; side <= 1; side += 2)
                    for (int i = 0; i < n; i++)
                    {
                        if ((i + (side > 0 ? 1 : 0)) % 3 == 2) continue;     // ritimli boşluk
                        float x = hr.Position.X + L * (i + 0.5f) / n;
                        float y = side < 0 ? hr.Position.Y - gap - s * 0.5f : hr.End.Y + gap + s * 0.5f;
                        int k = i;
                        var p = Add(new Vector2(x, y), 0f, ci => Cube(ci, s, k % 2 == 0, ink), false);
                        p.Step = side * s * 0.6f;                              // kesik adımla dışa açılır
                    }
                // kıçta dik açılı halka: dört ayrık blok
                var c = new Vector2(hr.Position.X - s * 1.4f, hr.Position.Y + W * 0.5f);
                for (int k = 0; k < 4; k++)
                {
                    var o = new Vector2(k % 2 == 0 ? 0 : (k == 1 ? s * 1.1f : -s * 1.1f), k % 2 == 1 ? 0 : (k == 0 ? -s * 1.1f : s * 1.1f));
                    int kk = k;
                    Add(c + o, 0f, ci => Cube(ci, s * 0.8f, kk % 2 == 1, ink), false).Orbit = 0.4f;
                }
                break;
            }
            case "korsan":
            {
                var rust = new Color(0.42f, 0.28f, 0.2f); var plate = new Color(0.36f, 0.34f, 0.33f);
                bool left = rng.Randf() < 0.5f;
                float y = left ? hr.Position.Y : hr.End.Y;
                Add(new Vector2(hr.Position.X + L * 0.35f, y), 0f, ci => ScrapWing(ci, L * 0.5f, W * 0.5f * (left ? -1 : 1), plate, rust, ink), true);
                Add(new Vector2(hr.End.X - W * 0.05f, hr.Position.Y + W * (left ? 0.7f : 0.3f)), left ? 0.2f : -0.2f, ci => Ram(ci, W * 0.55f, W * 0.22f, plate, ink), true);
                break;
            }
        }
    }

    /// <summary>Biçim parçalarını canlandırır (yalnız görünürken, yalnız dönüşüm).</summary>
    private void AnimateRaceForm()
    {
        if (_form.Count == 0) return;
        float t = (float)Time.GetTicksMsec() / 1000f;
        foreach (var p in _form)
        {
            float rot = p.BaseRot;
            var pos = p.Base;
            if (p.Sway > 0) rot += Mathf.Sin(t * p.SwaySpeed + p.Phase) * p.Sway;
            if (p.Bob > 0) pos += new Vector2(Mathf.Sin(t * 0.7f + p.Phase) * p.Bob * 0.5f, Mathf.Sin(t * 0.9f + p.Phase * 1.3f) * p.Bob);
            if (p.Step != 0)
            {
                // Sayıcılar: 4 sn'lik döngüde iki kesik adım (açık / kapalı), ara yok
                float ph = Mathf.PosMod(t * 0.25f + p.Phase * 0.05f, 1f);
                pos += new Vector2(0, ph < 0.5f ? 0 : p.Step);
                // tarama: kırmızı çizgi küplerin üstünden geçerken parlar
                float scan = Mathf.PosMod(t * 0.5f, 1f);
                p.Modulate = Mathf.Abs(scan - Mathf.PosMod(p.Base.X * 0.002f, 1f)) < 0.06f ? new Color(1.6f, 0.6f, 0.55f) : Colors.White;
            }
            if (p.Orbit > 0) rot = t * p.Orbit;
            p.Position = pos; p.Rotation = rot;
        }
    }

    private static void Tendril(CanvasItem ci, float len, float wid, float bend, Color body, Color vein, Color ink)
    {
        const int N = 10;
        var top = new Vector2[N]; var bot = new Vector2[N]; var mid = new Vector2[N];
        for (int i = 0; i < N; i++)
        {
            float u = i / (float)(N - 1);
            var c = new Vector2(u * len, Mathf.Sin(u * Mathf.Pi * 0.9f) * bend * len * 0.35f);
            float w = wid * (1f - u * 0.85f);
            top[i] = c + new Vector2(0, -w); bot[i] = c + new Vector2(0, w); mid[i] = c;
        }
        var poly = new Vector2[N * 2];
        for (int i = 0; i < N; i++) { poly[i] = top[i]; poly[N * 2 - 1 - i] = bot[i]; }
        ci.DrawColoredPolygon(poly, body);
        var loop = new Vector2[N * 2 + 1]; poly.CopyTo(loop, 0); loop[^1] = poly[0];
        ci.DrawPolyline(loop, ink, 1.6f, true);
        ci.DrawPolyline(mid, new Color(vein, 0.8f), Mathf.Max(1f, wid * 0.22f), true);
        for (int i = 2; i < N; i += 2) ci.DrawCircle(mid[i], wid * 0.16f * (1f - i / (float)N), Gfx.Hot(vein, 1.6f));
    }

    private static void Crescent(CanvasItem ci, float len, float h, Color body, Color vein, Color ink)
    {
        const int N = 14;
        var pts = new Vector2[N * 2];
        for (int i = 0; i < N; i++)
        {
            float u = i / (float)(N - 1);
            float x = (u - 0.5f) * len;
            pts[i] = new Vector2(x, -Mathf.Sin(u * Mathf.Pi) * h);
            pts[N * 2 - 1 - i] = new Vector2(x * 0.92f, -Mathf.Sin(u * Mathf.Pi) * h * 0.45f);
        }
        ci.DrawColoredPolygon(pts, body);
        var loop = new Vector2[N * 2 + 1]; pts.CopyTo(loop, 0); loop[^1] = pts[0];
        ci.DrawPolyline(loop, ink, 1.6f, true);
        for (int i = 2; i < N - 2; i += 3) ci.DrawLine(pts[N * 2 - 1 - i], pts[i], new Color(vein, 0.55f), 1.2f, true);
    }

    private static void Shard(CanvasItem ci, float len, float wid, Color coal, Color ember, Color ink)
    {
        var pts = new[] { new Vector2(len * 0.5f, 0), new Vector2(len * 0.05f, -wid * 0.5f), new Vector2(-len * 0.5f, -wid * 0.15f), new Vector2(-len * 0.3f, wid * 0.45f) };
        ci.DrawColoredPolygon(pts, coal);
        ci.DrawColoredPolygon(new[] { pts[0], pts[1], new Vector2(-len * 0.1f, 0) }, coal.Lightened(0.12f));
        ci.DrawPolyline(new[] { pts[0], pts[1], pts[2], pts[3], pts[0] }, ink, 1.4f, true);
        ci.DrawLine(new Vector2(-len * 0.35f, wid * 0.1f), new Vector2(len * 0.35f, -wid * 0.05f), Gfx.Hot(ember, 1.6f), Mathf.Max(1f, wid * 0.12f));
        ci.DrawCircle(new Vector2(len * 0.05f, 0), wid * 0.12f, Gfx.Hot(ember, 2f));
    }

    private static void Cube(CanvasItem ci, float s, bool white, Color ink)
    {
        var r = new Rect2(-s / 2, -s / 2, s, s);
        ci.DrawRect(r, white ? new Color(0.86f, 0.86f, 0.88f) : new Color(0.09f, 0.09f, 0.1f));
        ci.DrawRect(new Rect2(r.Position, new Vector2(s, s * 0.22f)), white ? new Color(1f, 1f, 1f, 0.5f) : new Color(0.3f, 0.3f, 0.32f));
        ci.DrawRect(r, ink, false, 1.4f);
        ci.DrawRect(new Rect2(-s * 0.12f, -s * 0.12f, s * 0.24f, s * 0.24f), Gfx.Hot(new Color(1f, 0.2f, 0.15f), 1.5f));
    }

    private static void ScrapWing(CanvasItem ci, float len, float h, Color plate, Color rust, Color ink)
    {
        var pts = new[] { new Vector2(-len * 0.5f, 0), new Vector2(-len * 0.35f, h * 0.7f), new Vector2(-len * 0.05f, h * 0.95f), new Vector2(len * 0.12f, h * 0.6f), new Vector2(len * 0.3f, h * 0.75f), new Vector2(len * 0.5f, 0) };
        ci.DrawColoredPolygon(pts, plate);
        ci.DrawColoredPolygon(new[] { pts[1], pts[2], new Vector2(-len * 0.1f, h * 0.4f) }, rust);
        ci.DrawLine(new Vector2(-len * 0.3f, h * 0.35f), new Vector2(len * 0.25f, h * 0.4f), new Color(0.95f, 0.75f, 0.15f), Mathf.Abs(h) * 0.08f);
        var loop = new Vector2[pts.Length + 1]; pts.CopyTo(loop, 0); loop[^1] = pts[0];
        ci.DrawPolyline(loop, ink, 1.8f, true);
        for (int i = 0; i < 6; i++) ci.DrawCircle(new Vector2(-len * 0.4f + len * 0.15f * i, h * 0.15f), 1.6f, ink);
    }

    private static void Ram(CanvasItem ci, float len, float wid, Color plate, Color ink)
    {
        var pts = new[] { new Vector2(0, -wid * 0.5f), new Vector2(len, -wid * 0.1f), new Vector2(len * 0.85f, wid * 0.15f), new Vector2(0, wid * 0.5f) };
        ci.DrawColoredPolygon(pts, plate.Lightened(0.1f));
        ci.DrawColoredPolygon(new[] { pts[1], pts[2], new Vector2(len * 0.5f, 0) }, new Color(0.7f, 0.25f, 0.2f));
        ci.DrawPolyline(new[] { pts[0], pts[1], pts[2], pts[3], pts[0] }, ink, 1.6f, true);
    }
}
