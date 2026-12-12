using System.Numerics;
using Uzay.Sim.Data;

namespace Uzay.Sim.Ships;

/// <param name="Center">Yapıştırma sonrası merkez.</param>
/// <param name="Snapped">Bir sokete/kenara yapıştı mı.</param>
/// <param name="Socket">Parlayacak temas noktası (karar 247), yoksa null.</param>
public readonly record struct SnapResult(Vector2 Center, bool Snapped, Vector2? Socket);

/// <summary>
/// Serbest yerleşimde mıknatıs (karar 20, 247). Parça serbestçe gezer; yakındaki bir parçanın
/// kenarına yaslanacak, kenar/merkez hizasına ya da gövde ızgara çizgisine gelecek konumlara yapışır.
/// Soketler = mevcut parçaların kenar temas noktaları + gövde ızgarası.
/// </summary>
public static class PlacementSnapper
{
    public static SnapResult Snap(HullDef hull, IReadOnlyList<PlacedPart> existing, PartDef def, int rot,
        Vector2 desired, BuildSettings? settings = null)
    {
        settings ??= BuildSettings.Default;
        var (w, h) = PlacedPart.Footprint(def, rot);

        Vector2 best = desired;
        float bestD = float.MaxValue;
        Vector2? socket = null;

        // aligned: kenar/merkez hizası tutan adaylar biraz öncelikli (düzgün sıralar kolay kurulsun)
        void Consider(Vector2 c, Vector2 contact, float maxDist, bool aligned)
        {
            float raw = Vector2.Distance(c, desired);
            float d = aligned ? raw - 0.15f : raw;
            if (raw <= maxDist && d < bestD)
            {
                bestD = d;
                best = c;
                socket = contact;
            }
        }

        // 1) Parça kenarları: sola/sağa/üste/alta yaslan, hizayı seç
        foreach (var o in existing)
        {
            var r = o.Rect;
            // sol ve sağ yüz
            foreach (float cx in new[] { r.X - w / 2f, r.Right + w / 2f })
            {
                float contactX = cx < r.X ? r.X : r.Right;
                foreach (var (cy, aligned) in AlignOptions(desired.Y, r.Y, r.Bottom, h, settings.SnapDistance))
                {
                    if (MathF.Abs(cy - r.Center.Y) >= (h + r.H) / 2f) continue; // temas yok
                    float top = MathF.Max(cy - h / 2f, r.Y), bot = MathF.Min(cy + h / 2f, r.Bottom);
                    Consider(new Vector2(cx, cy), new Vector2(contactX, (top + bot) / 2f), settings.SnapDistance, aligned);
                }
            }
            // üst ve alt yüz
            foreach (float cy in new[] { r.Y - h / 2f, r.Bottom + h / 2f })
            {
                float contactY = cy < r.Y ? r.Y : r.Bottom;
                foreach (var (cx, aligned) in AlignOptions(desired.X, r.X, r.Right, w, settings.SnapDistance))
                {
                    if (MathF.Abs(cx - r.Center.X) >= (w + r.W) / 2f) continue;
                    float left = MathF.Max(cx - w / 2f, r.X), right = MathF.Min(cx + w / 2f, r.Right);
                    Consider(new Vector2(cx, cy), new Vector2((left + right) / 2f, contactY), settings.SnapDistance, aligned);
                }
            }
        }

        if (socket is not null)
            return new SnapResult(best, true, socket);

        // 2) Gövde ızgarası: kenarlar tam hücre çizgisine (zayıf mıknatıs, eksen eksen)
        float gx = GridAlign(desired.X, w, settings.GridSnapDistance);
        float gy = GridAlign(desired.Y, h, settings.GridSnapDistance);
        var g = new Vector2(gx, gy);
        if (g != desired)
            return new SnapResult(g, true, null);

        return new SnapResult(desired, false, null);
    }

    /// <summary>Kaydırma ekseninde aday merkezler: serbest kal, kenarları hizala, merkezleri hizala.</summary>
    private static IEnumerable<(float c, bool aligned)> AlignOptions(float desired, float otherMin, float otherMax, float size, float snap)
    {
        yield return (desired, false); // kenar boyunca serbest kayma
        foreach (float c in new[] { otherMin + size / 2f, otherMax - size / 2f, (otherMin + otherMax) / 2f })
            if (MathF.Abs(c - desired) <= snap) yield return (c, true);
    }

    private static float GridAlign(float center, float size, float snap)
    {
        float edge = center - size / 2f;
        float rounded = MathF.Round(edge);
        return MathF.Abs(rounded - edge) <= snap ? rounded + size / 2f : center;
    }
}
