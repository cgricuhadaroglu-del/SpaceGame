using System.Collections.Generic;
using Godot;

namespace Uzay.Game;

/// <summary>
/// Parça/gövde kimliğinden sprite bulur (karar 303: dosya adı = kayıt kimliği, docs/naming.md).
/// Sprite yoksa null döner ve ShipView yer tutucu kutu çizer; yeni çizim eklemek kod gerektirmez.
/// </summary>
public static class ShipArt
{
    /// <summary>Araçtaki saydam pay (@2x 8 px) dünya pikselinde.</summary>
    public const float PadPx = 4f;

    public sealed record Entry(CanvasTexture Lit, Texture2D? Emit, Texture2D? Damaged);

    private static readonly Dictionary<string, Entry?> Cache = new();

    public static Entry? Hull(string id, string style = "") => Styled("hulls", id, style);
    public static Entry? Part(string id, string style = "") => Styled("parts", id, style);

    /// <summary>Şekil dili varyantı (karar 418): assets/sprites/variants/&lt;stil&gt;/..., yoksa varsayılan çizim.</summary>
    private static Entry? Styled(string kind, string id, string style) =>
        (string.IsNullOrEmpty(style) ? null : Get($"variants/{style}/{kind}", id)) ?? Get(kind, id);
    /// <summary>Dünya çizimleri: istasyon, gezegen, kapı (art/source/{stations,planets,gates}).</summary>
    public static Entry? World(string kind, string id) => Get(kind, id);

    private static readonly Dictionary<string, Texture2D?> Icons = new();

    /// <summary>Arayüz ikonu (art/source/icons, normal map yok). Örn. "goods_crystal", "ui_credits".</summary>
    public static Texture2D? Icon(string id)
    {
        if (Icons.TryGetValue(id, out var t)) return t;
        t = Load($"res://assets/sprites/icons/{id}@1x.png");
        Icons[id] = t;
        return t;
    }

    public static void Clear() { Cache.Clear(); Icons.Clear(); Tiles.Clear(); }

    private static readonly Dictionary<string, CanvasTexture?> Tiles = new();

    /// <summary>Kaplama dokusu boyu: 8 hücre (tools/artgen/platesheet.py, 64 px/hücre).</summary>
    public const float TileCells = 8f;

    /// <summary>
    /// Döşenebilir kaplama dokusu (v0.52): "plate", "ceramic", "organic", "deck". Açık nötr gri; çizen ırk rengini çarpar.
    /// Normal haritalı, kenarları sarar. Dosya yoksa null (çizen düz renge döner).
    /// </summary>
    public static CanvasTexture? Tile(string kind)
    {
        if (Tiles.TryGetValue(kind, out var t)) return t;
        var d = Load($"res://assets/sprites_bl/tiles/{kind}@2x.png");
        t = d is null ? null : new CanvasTexture
        {
            DiffuseTexture = d,
            NormalTexture = Load($"res://assets/sprites_bl/tiles/{kind}_n@2x.png"),
            TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
            TextureRepeat = CanvasItem.TextureRepeatEnum.Enabled,
        };
        Tiles[kind] = t;
        return t;
    }

    /// <summary>Irk görünümünün kaplama türü: seramik (Mavi, Yolcu, Sayıcılar), kabuk (Orun, Kül, Filiz), diğerleri çelik levha.</summary>
    public static string TileKind(string look) => look switch
    {
        "mavi" or "yolcu" or "orgu" => "ceramic",
        "orun" or "kul" or "filiz" => "organic",
        _ => "plate",
    };

    /// <summary>Doku ortalaması ~0,8 olduğu için ırk rengi biraz açılarak çarpılır (düz renkle aynı değer).</summary>
    public static Color TileTint(Color c, float a = 1f) => new(c.R * 1.3f, c.G * 1.3f, c.B * 1.3f, a);

    private static Entry? Get(string kind, string id)
    {
        string key = kind + "/" + id;
        if (Cache.TryGetValue(key, out var e)) return e;

        // Blender sanat seti (14.12): assets/sprites_bl altında aynı ad varsa ve ayar açıksa onu kullan; yoksa eski çizim (yedek).
        string basePath = $"res://assets/sprites/{kind}/{id}";
        if (Settings.NewArt && ResourceLoader.Exists($"res://assets/sprites_bl/{kind}/{id}@2x.png"))
            basePath = $"res://assets/sprites_bl/{kind}/{id}";
        // Parçalar (v0.48): yüksek çözünürlüklü çizim seti (64 px/hücre, tools/artgen/polish.py ile hacimli); her zaman önce o.
        if (kind.EndsWith("parts") && ResourceLoader.Exists($"res://assets/sprites_hd/{kind}/{id}@2x.png"))
            basePath = $"res://assets/sprites_hd/{kind}/{id}";
        var diffuse = Load($"{basePath}@2x.png");
        if (diffuse is null)
        {
            Cache[key] = null;
            return null;
        }
        var lit = new CanvasTexture
        {
            DiffuseTexture = diffuse,
            NormalTexture = Load($"{basePath}_n@2x.png"),
            TextureFilter = CanvasItem.TextureFilterEnum.Linear,
        };
        e = new Entry(lit, Load($"{basePath}_emit@2x.png"), Load($"{basePath}_dmg@2x.png"));
        Cache[key] = e;
        return e;
    }

    /// <summary>Mod sprite dosyaları (kimlik → mutlak yol), GameData.LoadMods doldurur.</summary>
    public static Dictionary<string, string> ModSprites { get; set; } = new();

    private static Texture2D? Load(string path)
    {
        if (ResourceLoader.Exists(path)) return GD.Load<Texture2D>(path);
        // mod sprite: res://assets/sprites/{parts|hulls}/<id>@2x.png yoksa user://mods/*/sprites/<id>.png
        if (ModSprites.Count > 0 && path.EndsWith("@2x.png") && !path.EndsWith("_n@2x.png") && !path.EndsWith("_emit@2x.png") && !path.EndsWith("_dmg@2x.png"))
        {
            string id = path.GetFile().TrimSuffix("@2x.png");
            if (ModSprites.TryGetValue(id, out var file))
            {
                var img = Image.LoadFromFile(file);
                if (img is not null && !img.IsEmpty()) return ImageTexture.CreateFromImage(img);
            }
        }
        return null;
    }
}
