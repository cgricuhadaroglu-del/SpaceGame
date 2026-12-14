using System.Collections.Generic;
using Godot;

namespace Uzay.Game;

/// <summary>
/// Blender'da üretilen gezegen dokuları (14.12, tools/blender/planetlib.py): tür başına 3 varyant,
/// equirect albedo + teğet normal (B = su/parlak buz maskesi) + isteğe bağlı gece ışığı/lav ışıması.
/// res://assets/sprites_bl/planets/planet_&lt;tür&gt;_&lt;v&gt;.jpg yoksa ya da Settings.NewArt kapalıysa null döner
/// (planet_weather gölgelendiricisi kendi prosedürel yüzeyini çizer). Dokular ilk kullanımda yüklenir, mip üretilir.
/// </summary>
public static class PlanetTex
{
    public sealed record Set(Texture2D Albedo, Texture2D Normal, Texture2D? Emit);
    public const int Variants = 3;
    private static readonly Dictionary<string, Set?> Cache = new();

    public static Set? Get(string type, int seed, ref int budget)
    {
        if (!Settings.NewArt) return null;
        string key = $"planet_{type}_{Mathf.PosMod(seed, Variants)}";
        if (Cache.TryGetValue(key, out var s)) return s;
        string basePath = "res://assets/sprites_bl/planets/" + key;
        if (!ResourceLoader.Exists(basePath + ".jpg")) { Cache[key] = null; return null; }
        if (budget <= 0) return null;          // karede en çok bir doku seti (takılma olmasın); o arada prosedürel yüzey
        budget -= 3;
        var a = Mip(basePath + ".jpg"); var n = Mip(basePath + "_n.png");
        s = a is null || n is null ? null : new Set(a, n, Mip(basePath + "_emit.jpg"));
        Cache[key] = s;
        return s;
    }

    private static Texture2D? Mip(string path)
    {
        if (!ResourceLoader.Exists(path)) return null;
        var t = GD.Load<Texture2D>(path);
        var img = t?.GetImage();
        if (img is null) return t;
        if (img.IsCompressed()) img.Decompress();
        img.GenerateMipmaps();
        return ImageTexture.CreateFromImage(img);
    }
}
