using SkiaSharp;

namespace Uzay.ArtTool;

/// <summary>
/// Renkli görüntüden otomatik normal map (karar 414). Yükseklik = kenarlardan içe doğru yumuşak
/// eğim (alfa bulanıklığı) + biraz parlaklık ayrıntısı. Godot'un beklediği OpenGL düzeni (Y+ yukarı).
/// </summary>
public static class NormalMap
{
    public static float BevelRadius = 5;      // @2x piksel
    public static float BevelWeight = 1.0f;
    public static float DetailWeight = 0.35f; // panel çizgileri gibi ayrıntılar
    public static float Strength = 6f;

    public static SKBitmap FromImage(SKBitmap src)
    {
        int w = src.Width, h = src.Height;
        var alpha = new float[w * h];
        var lum = new float[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                var c = src.GetPixel(x, y);
                float a = c.Alpha / 255f;
                alpha[y * w + x] = a;
                lum[y * w + x] = a * (0.2126f * c.Red + 0.7152f * c.Green + 0.0722f * c.Blue) / 255f;
            }

        var bevel = alpha;
        int r = (int)MathF.Max(1, BevelRadius);
        for (int i = 0; i < 3; i++) bevel = BoxBlur(bevel, w, h, r);

        var height = new float[w * h];
        for (int i = 0; i < height.Length; i++)
            height[i] = MathF.Min(1f, bevel[i] * 1.6f) * BevelWeight + lum[i] * DetailWeight;

        var dst = new SKBitmap(new SKImageInfo(w, h, SKColorType.Rgba8888, SKAlphaType.Unpremul));
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float hl = height[y * w + Math.Max(x - 1, 0)];
                float hr = height[y * w + Math.Min(x + 1, w - 1)];
                float hu = height[Math.Max(y - 1, 0) * w + x];
                float hd = height[Math.Min(y + 1, h - 1) * w + x];
                float nx = -(hr - hl) * Strength;
                float ny = (hd - hu) * Strength;   // görüntüde y aşağı, normal map'te Y+ yukarı
                float nz = 1f;
                float len = MathF.Sqrt(nx * nx + ny * ny + nz * nz);
                nx /= len; ny /= len; nz /= len;
                byte a = src.GetPixel(x, y).Alpha;
                dst.SetPixel(x, y, new SKColor(Enc(nx), Enc(ny), Enc(nz), a));
            }
        return dst;
    }

    private static byte Enc(float v) => (byte)Math.Clamp((int)MathF.Round((v * 0.5f + 0.5f) * 255f), 0, 255);

    private static float[] BoxBlur(float[] src, int w, int h, int r)
    {
        var tmp = new float[src.Length];
        var dst = new float[src.Length];
        float inv = 1f / (2 * r + 1);
        for (int y = 0; y < h; y++)
        {
            float acc = 0;
            for (int x = -r; x <= r; x++) acc += src[y * w + Math.Clamp(x, 0, w - 1)];
            for (int x = 0; x < w; x++)
            {
                tmp[y * w + x] = acc * inv;
                acc += src[y * w + Math.Min(x + r + 1, w - 1)] - src[y * w + Math.Max(x - r, 0)];
            }
        }
        for (int x = 0; x < w; x++)
        {
            float acc = 0;
            for (int y = -r; y <= r; y++) acc += tmp[Math.Clamp(y, 0, h - 1) * w + x];
            for (int y = 0; y < h; y++)
            {
                dst[y * w + x] = acc * inv;
                acc += tmp[Math.Min(y + r + 1, h - 1) * w + x] - tmp[Math.Max(y - r, 0) * w + x];
            }
        }
        return dst;
    }
}
