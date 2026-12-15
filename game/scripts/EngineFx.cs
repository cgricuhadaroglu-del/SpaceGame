using Godot;
using Uzay.Sim.Data;

namespace Uzay.Game;

/// <summary>
/// Motor teknolojisine göre alev BİÇİMİ (v0.61, kullanıcı 15.12: "farklı teknolojilerdeki motorların VFX'i farklı olmalı").
/// Renk/boy/en <see cref="EmitView.FlameStyle"/> imzasından gelir; burada biçim değişir. Hepsi kodla çizilir (doku dosyası yok),
/// toplamalı katmanda. Yerel uzay: lüle ağzı <c>head</c>, egzoz -X yönüne (back) akar, <c>h</c> motorun eni.
///   kimyasal  : klasik alev + titrek dil ve kurum topakları
///   iyon      : titremeyen ince paralel ışın demeti, üstünde hızla kayan parlak noktalar
///   darbe     : aralıklı patlama halkaları (lüle çakar, halka arkaya büyüyerek uzaklaşır)
///   nükleer   : dar beyaz-sıcak çekirdek, soluk mor kılıf, ısı dalgaları
///   plazma    : yılan gibi salınan boğumlu plazma zinciri
///   füzyon    : geniş camgöbeği alev (eski biçim) + halka boğumları
///   meşale    : çok uzun, iğne gibi beyaz mızrak ve sert şok elmasları
///   karşımadde: ince çekirdek çevresinde ikiz sarmal kıvılcım
///   çekim     : alev yok; arkada genişleyen çekim halkaları ve merceklenme parıltısı
/// </summary>
public static class EngineFx
{
    public enum Kind { Chemical, Ion, Pulse, Nuclear, Plasma, Fusion, Torch, Antimatter, Grav, Soft }

    public static Kind Of(PartDef def)
    {
        bool T(string t) => System.Array.IndexOf(def.Tags, t) >= 0;
        if (T("grav")) return Kind.Grav;
        if (T("antimatter")) return Kind.Antimatter;
        if (T("torch")) return Kind.Torch;
        if (T("fusion")) return Kind.Fusion;
        if (T("nuclear")) return Kind.Nuclear;
        if (T("plasma")) return Kind.Plasma;
        if (T("pulse")) return Kind.Pulse;
        if (T("ion")) return Kind.Ion;
        if (T("silent") || T("crystal") || T("kul") || T("skip") || T("mavi") || T("vector")) return Kind.Soft; // ırk motorları kendi imzasında kalır
        return Kind.Chemical;
    }

    /// <summary>Türe özel çizim yaptıysa true (çağıran eski ortak alevi atlar).</summary>
    public static bool Draw(CanvasItem ci, Kind kind, Vector2 head, float h, float len, float thrust, Color col, float time, float seed, bool detail)
    {
        var back = Vector2.Left;
        var up = Vector2.Up;
        switch (kind)
        {
            case Kind.Ion:
            {
                // ışın demeti: en başına 16 px'e bir ışın, titreme yok
                int n = Mathf.Clamp(Mathf.RoundToInt(h / 14f), 2, 6);
                float L = len * 1.25f;
                Glow.Streak(ci, head + Vector2.Right * 2f, Vector2.Right, L * 1.1f, h * 0.9f, new Color(col, 0.07f + 0.08f * thrust));
                for (int k = 0; k < n; k++)
                {
                    float y = (k + 0.5f) / n - 0.5f;
                    var o = head + up * y * h * 0.78f;
                    Glow.Streak(ci, o, Vector2.Right, L, h * 0.2f / Mathf.Sqrt(n) + 2.5f, new Color(col, 0.75f));
                    Glow.Streak(ci, o, Vector2.Right, L * 0.7f, 2.2f, new Color(0.92f, 0.98f, 1f, 0.9f), Glow.Hot);
                    if (!detail) continue;
                    for (int q = 0; q < 2; q++)
                    {
                        float u = ((time * 3.4f + k * 0.37f + q * 0.5f + seed) % 1f + 1f) % 1f;
                        Glow.Disc(ci, o + back * L * 0.9f * u, 3.2f * (1f - u) + 1f, new Color(1f, 1f, 1f, 0.9f * (1f - u)), Glow.Hot);
                    }
                }
                Glow.Disc(ci, head, h * 0.3f, new Color(col.Lightened(0.3f), 0.3f));
                return true;
            }
            case Kind.Pulse:
            {
                // saniyede ~9 patlama; her halka arkaya giderken büyür ve söner
                const float rate = 9f;
                float ph = ((time * rate + seed) % 1f + 1f) % 1f;
                float flash = 1f - ph;
                Glow.Disc(ci, head + back * h * 0.1f, h * (0.35f + 0.35f * flash), new Color(1f, 0.95f, 0.8f, 0.85f * flash * flash), Glow.Hot);
                Glow.Streak(ci, head, Vector2.Right, len * 0.45f, h * 0.5f, new Color(col, 0.5f * flash + 0.15f));
                int rings = 5;
                for (int k = 0; k < rings; k++)
                {
                    float u = (ph + k) / rings;                       // 0 lülede, 1 kuyruk ucunda
                    var c = head + back * len * 1.15f * u;
                    float r = h * (0.22f + 0.5f * u) * (0.7f + 0.3f * thrust);
                    float a = (1f - u) * (1f - u);
                    Glow.Disc(ci, c, r * 1.25f, new Color(col, 0.55f * a));
                    Glow.Shock(ci, c, r * 1.5f, new Color(col.Lightened(0.35f), 0.8f * a));
                    if (k == 0) Glow.Disc(ci, c, r * 0.6f, new Color(1f, 1f, 0.9f, 0.9f * a), Glow.Hot);
                }
                return true;
            }
            case Kind.Nuclear:
            {
                float L = len * 1.15f;
                var sheath = new Color(0.72f, 0.6f, 1f);
                Glow.Streak(ci, head + Vector2.Right * h * 0.1f, Vector2.Right, L * 1.25f, h * 0.8f, new Color(sheath, 0.12f + 0.1f * thrust));
                Glow.Streak(ci, head, Vector2.Right, L, h * 0.42f, new Color(col, 0.6f));
                Glow.Streak(ci, head, Vector2.Right, L * 0.85f, h * 0.18f, new Color(1f, 1f, 1f, 0.95f), Glow.Hot);
                Glow.Disc(ci, head, h * 0.36f, new Color(1f, 0.95f, 0.9f, 0.5f + 0.3f * thrust), Glow.Hot);
                if (detail)
                    for (int k = 0; k < 4; k++)
                    {
                        // ısı dalgaları: yavaş ilerleyen soluk halkalar
                        float u = ((time * 0.9f + k / 4f + seed) % 1f + 1f) % 1f;
                        Glow.Shock(ci, head + back * L * (0.1f + 0.8f * u), h * (0.3f + 0.25f * u), new Color(sheath.Lightened(0.2f), 0.35f * (1f - u)));
                    }
                return true;
            }
            case Kind.Plasma:
            {
                int n = 7;
                Glow.Streak(ci, head, Vector2.Right, len * 1.05f, h * 0.85f, new Color(col, 0.14f + 0.08f * thrust));
                for (int k = 0; k < n; k++)
                {
                    float u = (k + ((time * 2.6f + seed) % 1f + 1f) % 1f) / n;
                    float wob = Mathf.Sin(u * 9f - time * 7f + seed) * h * 0.2f * u;
                    float r = h * (0.36f - 0.22f * u);
                    var c = head + back * len * u + up * wob;
                    Glow.Disc(ci, c, r * 1.5f, new Color(col, 0.55f * (1f - u)));
                    Glow.Disc(ci, c, r * 0.7f, new Color(col.Lightened(0.55f), 0.85f * (1f - u)), Glow.Hot);
                }
                Glow.Disc(ci, head, h * 0.32f, new Color(1f, 0.95f, 1f, 0.5f + 0.3f * thrust), Glow.Hot);
                return true;
            }
            case Kind.Torch:
            {
                float L = len * 1.9f;
                Glow.Streak(ci, head + Vector2.Right * h * 0.2f, Vector2.Right, L * 1.1f, h * 1.1f, new Color(col, 0.09f + 0.07f * thrust));
                Glow.Streak(ci, head, Vector2.Right, L, h * 0.34f, new Color(col, 0.8f));
                Glow.Streak(ci, head, Vector2.Right, L * 0.92f, h * 0.13f, new Color(1f, 1f, 1f, 1f), Glow.Hot);
                Glow.Disc(ci, head, h * 0.42f, new Color(1f, 1f, 1f, 0.55f + 0.35f * thrust), Glow.Hot);
                int d = detail ? 6 : 3;
                for (int k = 0; k < d; k++)
                {
                    // sabit duran şok elmasları (kaymaz, yalnız titreşir): meşalenin imzası
                    float u = (k + 0.6f) / (d + 0.6f);
                    float pulse = 0.8f + 0.2f * Mathf.Sin(time * 31f + k * 1.7f + seed);
                    Glow.Disc(ci, head + back * L * 0.72f * u, h * 0.26f * (1f - 0.55f * u) * pulse, new Color(1f, 1f, 1f, 0.9f * (1f - u * 0.7f)), Glow.Hot);
                }
                return true;
            }
            case Kind.Antimatter:
            {
                float L = len * 1.1f;
                Glow.Streak(ci, head, Vector2.Right, L * 1.2f, h * 0.9f, new Color(col, 0.1f + 0.08f * thrust));
                Glow.Streak(ci, head, Vector2.Right, L, h * 0.16f, new Color(1f, 1f, 1f, 0.95f), Glow.Hot);
                Glow.Disc(ci, head, h * 0.34f, new Color(col.Lightened(0.4f), 0.5f + 0.3f * thrust), Glow.Hot);
                int n = detail ? 12 : 6;
                for (int s = 0; s < 2; s++)
                    for (int k = 0; k < n; k++)
                    {
                        float u = (k + ((time * 1.8f + seed) % 1f + 1f) % 1f) / n;
                        float a = u * 11f - time * 9f + s * Mathf.Pi;
                        float amp = h * 0.36f * (1f - 0.5f * u);
                        float depth = 0.6f + 0.4f * Mathf.Cos(a);          // sarmalın ön/arka yüzü: parlaklık değişir
                        var c = head + back * L * u + up * Mathf.Sin(a) * amp;
                        Glow.Disc(ci, c, h * 0.11f * depth + 1.5f, new Color(s == 0 ? col.Lightened(0.3f) : new Color(0.7f, 0.9f, 1f), 0.9f * (1f - u) * depth), Glow.Hot);
                    }
                return true;
            }
            case Kind.Grav:
            {
                // alev yok: yoğun koyu çekirdek parıltısı ve arkaya genişleyerek açılan halkalar
                Glow.Disc(ci, head + back * h * 0.15f, h * (0.55f + 0.1f * Mathf.Sin(time * 5f + seed)), new Color(col, 0.35f + 0.25f * thrust));
                Glow.Disc(ci, head + back * h * 0.1f, h * 0.22f, new Color(1f, 1f, 1f, 0.55f + 0.3f * thrust), Glow.Hot);
                int n = 4;
                for (int k = 0; k < n; k++)
                {
                    float u = ((time * 0.75f + k / (float)n + seed) % 1f + 1f) % 1f;
                    float r = h * (0.35f + 1.25f * u) * (0.7f + 0.3f * thrust);
                    var c = head + back * h * (0.2f + 1.5f * u);
                    float a = (1f - u) * (0.35f + 0.45f * thrust);
                    ci.DrawArc(c, r, Mathf.Pi * 0.5f, Mathf.Pi * 1.5f, 20, new Color(col.Lightened(0.25f), a), 2.2f * (1f - u) + 0.8f, true);
                    Glow.Shock(ci, c, r * 1.05f, new Color(col, a * 0.35f));
                }
                return true;
            }
            case Kind.Fusion:
            {
                Glow.Streak(ci, head + Vector2.Right * h * 0.2f, Vector2.Right, len * 1.5f, h * 1.05f, new Color(col, 0.12f * thrust + 0.05f));
                Glow.Streak(ci, head + Vector2.Right * h * 0.1f, Vector2.Right, len, h * 0.7f, new Color(col.Darkened(0.1f), 0.7f));
                Glow.Streak(ci, head, Vector2.Right, len * 0.6f, h * 0.4f, new Color(col.Lightened(0.3f), 0.8f), Glow.Hot);
                Glow.Disc(ci, head, h * 0.4f, new Color(1f, 1f, 1f, 0.4f + 0.3f * thrust), Glow.Hot);
                for (int k = 0; k < 3; k++)
                {
                    // manyetik lüle boğumları: yerinde duran, alevi sıkan halkalar
                    float u = 0.1f + 0.13f * k;
                    Glow.Shock(ci, head + back * len * u, h * (0.44f - 0.08f * k), new Color(col.Lightened(0.5f), 0.4f - 0.1f * k));
                }
                return true;
            }
            case Kind.Chemical:
            {
                // ortak alevin üstüne: titrek dil ve kurum topakları (çağıran ortak alevi de çizer)
                if (!detail) return false;
                for (int k = 0; k < 4; k++)
                {
                    float u = ((time * 1.6f + k / 4f + seed) % 1f + 1f) % 1f;
                    float wob = Mathf.Sin(time * 9f + k * 2.3f + seed) * h * 0.18f * u;
                    var c = head + back * len * (0.35f + 0.75f * u) + up * wob;
                    Glow.Disc(ci, c, h * (0.16f + 0.2f * u), new Color(col.Darkened(0.25f + 0.35f * u), 0.5f * (1f - u)));
                }
                return false;
            }
        }
        return false;
    }
}
