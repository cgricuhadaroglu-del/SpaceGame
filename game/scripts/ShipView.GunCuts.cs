using System.Collections.Generic;
using Godot;
using Uzay.Sim.Data;
using Uzay.Sim.Ships;

namespace Uzay.Game;

/// <summary>
/// Geri tepen namlunun kesim yeri (v0.64, kullanıcı 15.12: "kesim yeri her ırkın çizimine göre elle ayarlanmadı").
/// v0.62 çizimi tek bir oranda boydan boya ikiye bölüyordu: ırk çizimine göre gövdeyi yırtıyor, kademe çerçevesi ve
/// noktaları da namluyla birlikte kayıyordu. Artık her silah ailesi × ırk için elle ölçülmüş bir DİKDÖRTGEN var:
/// yalnız namlu bandı kayar, çevresi (gövde, çerçeve, dürbün) yerinde kalır ve namlu kesim çizgisinde yuvasına GİRER
/// (kesimin gerisine taşan kısım çizilmez), gövdenin üstüne binmez.
/// Oranlar dolgulu dokunun tamamına göredir (64 px/kare + 16 px dolgu). Yeni silah çiziminde buraya satır ekle;
/// tabloda olmayan silah eski orana (FireProfile.Split) ve tam yüksekliğe düşer.
/// Ölçüm yöntemi: tools/artgen/guncuts.py levhası (kesim dikdörtgeni + tam geri tepmiş hâl yan yana).
/// </summary>
public partial class ShipView
{
    /// <summary>Kayan bölge: X0 kesim (yuva ağzı), X1 namlu ucu, Y0-Y1 namlu bandı; doku oranı.</summary>
    internal readonly record struct GunCut(float X0, float X1, float Y0, float Y1);

    // sıra: kehribar (varsayılan), mavi, korsan, orun, kul, orgu
    private static readonly string[] CutRaces = { "", "mavi", "korsan", "orun", "kul", "orgu" };

    private static readonly Dictionary<string, GunCut[]> CutTable = new()
    {
        // top: kehribar namlu + ağız freni; mavi raylar; korsan üst namlu çubuğu; orun yalnız iğne ucu; kül kristal gövde + levha; örgü omurga
        ["cannon"] = new GunCut[] { new(0.43f, 0.89f, 0.20f, 0.80f), new(0.42f, 0.89f, 0.25f, 0.75f), new(0.585f, 0.89f, 0.25f, 0.46f), new(0.70f, 0.89f, 0.30f, 0.62f), new(0.40f, 0.89f, 0.20f, 0.80f), new(0.41f, 0.89f, 0.20f, 0.80f) },
        // uçaksavar: üçlü kısa namlu her ırkta aynı yerde
        ["flak"] = Same(new(0.645f, 0.86f, 0.27f, 0.73f)),
        // gatling: tambur sabit, namlu demeti kayar
        ["gatling"] = Same(new(0.36f, 0.90f, 0.29f, 0.68f)),
        // saçma: boyun + huni
        ["scatter"] = new GunCut[] { new(0.425f, 0.89f, 0.18f, 0.82f), new(0.405f, 0.89f, 0.18f, 0.82f), new(0.385f, 0.89f, 0.18f, 0.82f), new(0.385f, 0.89f, 0.18f, 0.82f), new(0.395f, 0.89f, 0.18f, 0.82f), new(0.385f, 0.89f, 0.18f, 0.82f) },
        // 1×1 örgü darbe topu
        ["pulse1"] = new GunCut[] { new(0.41f, 0.84f, 0.20f, 0.70f), new(0.405f, 0.84f, 0.20f, 0.70f), new(0.395f, 0.84f, 0.20f, 0.70f), new(0.665f, 0.84f, 0.25f, 0.65f), new(0.415f, 0.84f, 0.20f, 0.70f), new(0.41f, 0.84f, 0.20f, 0.70f) },
        // keskin nişancı: uzun ince namlu; üstteki dürbün (y < 0,40) sabit
        ["sniper"] = new GunCut[] { new(0.287f, 0.93f, 0.41f, 0.66f), new(0.25f, 0.93f, 0.41f, 0.66f), new(0.275f, 0.93f, 0.41f, 0.66f), new(0.26f, 0.93f, 0.41f, 0.66f), new(0.263f, 0.93f, 0.41f, 0.66f), new(0.24f, 0.93f, 0.41f, 0.66f) },
        // plazma: ince namlu + uçtaki küre (geri tepme 0,08 kare; bant çerçeveyi aşar, fark edilmez); örgüde yalnız öndeki iki kutu
        ["plasma"] = new GunCut[] { new(0.40f, 1.00f, 0.33f, 0.65f), new(0.367f, 1.00f, 0.30f, 0.68f), new(0.37f, 1.00f, 0.29f, 0.67f), new(0.40f, 1.00f, 0.36f, 0.62f), new(0.33f, 1.00f, 0.25f, 0.68f), new(0.60f, 1.00f, 0.33f, 0.66f) },
        ["thermal"] = Same(new(0.34f, 1.00f, 0.25f, 0.70f)),
        // kor topu: çizim her ırkta aynı; köşe ayraçları bandın dışında
        ["kor"] = Same(new(0.45f, 1.00f, 0.25f, 0.74f)),
        // kuşatma topu (4×2): her ırkta ayrı kompozisyon
        ["siege"] = new GunCut[] { new(0.485f, 0.905f, 0.31f, 0.71f), new(0.337f, 0.90f, 0.17f, 0.80f), new(0.43f, 0.905f, 0.22f, 0.68f), new(0.425f, 0.94f, 0.32f, 0.71f), new(0.34f, 0.845f, 0.385f, 0.61f), new(0.54f, 0.905f, 0.30f, 0.70f) },
    };

    /// <summary>Çizim kimliği → (aile, kademe çerçevesi var mı). Çerçeveli çizimde bant çerçevenin içine kırpılır.</summary>
    private static readonly Dictionary<string, (string Fam, bool Framed)> CutFamily = new()
    {
        ["cannon"] = ("cannon", false), ["cannon_t2"] = ("cannon", true), ["cannon_t3"] = ("cannon", true), ["frost_lance"] = ("cannon", true),
        ["warlord_cannon"] = ("cannon", true), ["graviton_cannon"] = ("cannon", true),
        ["flak_cannon"] = ("flak", false), ["flak_t3"] = ("flak", true),
        ["gatling"] = ("gatling", false), ["gatling_t4"] = ("gatling", true),
        ["scatter_cannon"] = ("scatter", false), ["scatter_t3"] = ("scatter", true),
        ["orgu_pulse"] = ("pulse1", false),
        ["sniper_cannon"] = ("sniper", false), ["sniper_t4"] = ("sniper", true),
        ["plasma_t4"] = ("plasma", false), ["leviathan_maw"] = ("plasma", false), ["thermal_lance"] = ("thermal", false),
        ["kor_cannon"] = ("kor", false), ["siege_cannon"] = ("siege", false),
    };

    private static GunCut[] Same(GunCut c) => new[] { c, c, c, c, c, c };

    private static readonly Dictionary<(string, string), GunCut> _cutCache = new();

    internal static GunCut CutOf(PartDef d, string style, Vector2 texSize)
    {
        if (_cutCache.TryGetValue((d.Art, style), out var c)) return c;
        if (CutFamily.TryGetValue(d.Art, out var fam))
        {
            int r = System.Array.IndexOf(CutRaces, style); if (r < 0) r = 0;
            c = CutTable[fam.Fam][r];
            if (fam.Framed)
            {
                // çerçeve dolgunun ~7 px içinde: bant çerçeve çizgisine değmesin
                float pad = ShipArt.PadPx * texSize.Y / (d.Height * U + 2f * ShipArt.PadPx);
                float fx = (pad + 10f) / texSize.X, fy0 = (pad + 7.5f) / texSize.Y, fy1 = (pad + 13.5f) / texSize.Y;   // alt: kademe noktaları da sabit kalsın
                c = new GunCut(c.X0, Mathf.Min(c.X1, 1f - fx), Mathf.Max(c.Y0, fy0), Mathf.Min(c.Y1, 1f - fy1));
            }
        }
        else c = new GunCut(ProfileOf(d).Split, 1f, 0f, 1f);
        _cutCache[(d.Art, style)] = c;
        return c;
    }

    private static Rect2 FullRect(PlacedPart p)
    {
        var size = new Vector2(p.Def.Width * U, p.Def.Height * U);
        return new Rect2(-size / 2f, size).Grow(ShipArt.PadPx);
    }

    private static void Piece(CanvasItem target, Texture2D tex, Rect2 full, Vector2 ts, float x0, float x1, float y0, float y1, float dstShift, Color mod)
    {
        if (x1 - x0 <= 0.0005f || y1 - y0 <= 0.0005f) return;
        target.DrawTextureRectRegion(tex,
            new Rect2(full.Position.X + full.Size.X * x0 + dstShift, full.Position.Y + full.Size.Y * y0, full.Size.X * (x1 - x0), full.Size.Y * (y1 - y0)),
            new Rect2(ts.X * x0, ts.Y * y0, ts.X * (x1 - x0), ts.Y * (y1 - y0)), mod);
    }

    /// <summary>Sabit kısım: namlu dikdörtgeni dışındaki her şey (sol, sağ, üst ve alt şerit).</summary>
    internal void DrawGunBody(CanvasItem target, ShipDesign design, PlacedPart p, Texture2D tex, in GunCut c, Color mod)
    {
        var full = FullRect(p); var ts = tex.GetSize();
        target.DrawSetTransform(PartRect(design, p).GetCenter(), Mathf.DegToRad(p.Rot), Vector2.One);
        Piece(target, tex, full, ts, 0f, c.X0, 0f, 1f, 0f, mod);
        Piece(target, tex, full, ts, c.X1, 1f, 0f, 1f, 0f, mod);
        Piece(target, tex, full, ts, c.X0, c.X1, 0f, c.Y0, 0f, mod);
        Piece(target, tex, full, ts, c.X0, c.X1, c.Y1, 1f, 0f, mod);
        target.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
    }

    /// <summary>Kayan namlu: shift px geri; kesimin gerisine giren kısım yuvada kaybolur.</summary>
    internal void DrawGunBarrel(CanvasItem target, ShipDesign design, PlacedPart p, Texture2D tex, in GunCut c, float shift, Color mod)
    {
        var full = FullRect(p); var ts = tex.GetSize();
        float s = Mathf.Clamp(shift / full.Size.X, 0f, (c.X1 - c.X0) * 0.8f);
        target.DrawSetTransform(PartRect(design, p).GetCenter(), Mathf.DegToRad(p.Rot), Vector2.One);
        Piece(target, tex, full, ts, c.X0 + s, c.X1, c.Y0, c.Y1, -s * full.Size.X, mod);
        target.DrawSetTransform(Vector2.Zero, 0f, Vector2.One);
    }
}
