using Godot;
using System.Runtime.CompilerServices;
using Uzay.Sim;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>Uçuşta ve editörün test savaşında aynı kırık gövde resimleri kullanılır.</summary>
internal static class Wreckage
{
    private const float Unit = Units.PixelsPerUnit;

    private static Color Metal(string? style, float opacity) => style switch
    {
        "mavi" => new(.78f, .93f, 1.12f, opacity),
        "korsan" => new(1.08f, .81f, .73f, opacity),
        "orun" => new(.76f, 1.05f, .87f, opacity),
        "kul" => new(.91f, .73f, .71f, opacity),
        "orgu" => new(.97f, .84f, 1.09f, opacity),
        _ => new(1f, .97f, .9f, opacity)
    };

    // Genişlik ve yükseklik her zaman aynı oranda ölçeklenir.
    private static void Sprite(CanvasItem layer, string name, Vector2 center, float angle,
                               float width, Color tint, float heat = 0)
    {
        var texture = GridArt.Get(name);
        var size = texture.GetSize() * (width / texture.GetWidth());
        layer.DrawSetTransform(center, angle, Vector2.One);
        layer.DrawTextureRect(texture, new Rect2(-size * .5f, size), false, tint);
        if (heat > .01f)
        {
            // Kırılma noktası her resimde ayrı bir yerde.
            var tear = name switch
            {
                "wreck" => new Vector2(-.16f, -.08f),
                "wreck_drive" => new Vector2(.105f, -.22f),
                _ => Vector2.Zero
            };
            var extent = new Vector2(.52f, .52f) * width;
            layer.DrawTextureRect(GridArt.Get("wreck_heat"), new Rect2(tear * size - extent * .5f, extent),
                                  false, new Color(Colors.White, heat * tint.A));
        }
        layer.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    internal static float SalvageHull(CanvasItem layer, Wreck wreck)
    {
        uint seed = unchecked((uint)(wreck.Id * 7919 + 13));
        float radius = (wreck.Radius > 0 ? wreck.Radius : 3.2f + seed % 3) * Unit;
        float age = (wreck.FromPlayer ? Salvage.PlayerWreckLife : Salvage.LootLife) - wreck.Life;
        // Eski kayıtlarda yön ve boyut tutulmuyor. Varsa geminin son yönünü koru.
        float angle = wreck.Radius > 0 ? wreck.Angle : seed % 7;
        Hull(layer, Units.ToPixels(wreck.Position), radius, angle, seed, age,
             Mathf.Clamp(wreck.Life / 4f, 0f, 1f), wreck.Style, radius > 6 * Unit, player: wreck.FromPlayer);
        return radius;
    }

    internal static void Hull(CanvasItem layer, Vector2 center, float radius, float angle,
                              uint seed, float age, float opacity, string? style, bool splitKeel,
                              float spread = 1f, float heatScale = 1f, bool player = false)
    {
        if (opacity <= .001f || radius <= 0) return;
        age = Mathf.Max(age, 0);
        float drift = (1 - Mathf.Exp(-age * .16f)) * spread;
        float sign = (seed & 1) == 0 ? 1f : -1f;
        float heat = Mathf.Clamp(1 - age / 17f, 0f, 1f) * heatScale * (.85f + .15f * Mathf.Cos(age * 8));
        var tint = player ? new Color(1.16f, 1f, .75f, opacity) : Metal(style, opacity);
        Vector2 Offset(float x, float y) => center + new Vector2(x, y * sign).Rotated(angle) * radius;

        // İki ağır uç birbirinden yavaşça ayrılır. Bağlantı parçaları daha hızlı savrulur.
        float gap = .45f + .24f * drift;
        if (splitKeel)
            Sprite(layer, "wreck_keel", Offset(.02f, -.24f * drift), angle + sign * drift * .83f,
                   radius * .8f, tint, heat);
        Sprite(layer, "wreck_drive", Offset(-gap, .12f * drift), angle - sign * drift * .43f,
               radius, tint, heat);
        Sprite(layer, "wreck", Offset(gap, .21f * drift), angle + sign * drift * .24f,
               radius * 1.14f, tint, heat);

        if (spread < .2f) return;
        int count = splitKeel ? 6 : 4;
        for (int i = 0; i < count; i++)
        {
            float direction = (seed % 37) * .17f + i * 2.4f;
            float distance = .48f + (.37f + .14f * (i % 3)) * drift;
            var pos = center + Vector2.FromAngle(direction + angle) * (distance * radius);
            Sprite(layer, i == 0 ? "wreck_keel" : "wreck_shard", pos,
                   direction + age * (.13f + .041f * i) * ((i & 1) == 0 ? 1 : -1),
                   radius * (i == 0 ? .34f : .12f + .045f * (i % 3)), tint);
        }
    }

    // Görünüm kopma anında sabitlenir. Çevrim başına hücre sayısı kadar çizim yapılmaz.
    private static readonly ConditionalWeakTable<HullPiece, Fragment> Fragments = new();
    private sealed class Fragment
    {
        internal readonly Vector2 Offset;
        internal readonly float Width, Turn;
        internal readonly string Art;

        internal Fragment(HullPiece piece)
        {
            var hull = piece.Design.Hull;
            int w = hull.Width, left = w, top = hull.Height, right = 0, bottom = 0;
            foreach (int cell in piece.Cells)
            {
                left = Mathf.Min(left, cell % w);
                right = Mathf.Max(right, cell % w + 1);
                top = Mathf.Min(top, cell / w);
                bottom = Mathf.Max(bottom, cell / w + 1);
            }
            Offset = new Vector2((left + right) * .5f - piece.Pivot.X,
                                 (top + bottom) * .5f - piece.Pivot.Y) * Unit;
            int dx = right - left, dy = bottom - top;
            int span = Mathf.Max(dx, dy);
            Width = Unit * (span + .18f);
            Turn = dy > dx ? Mathf.Pi / 2 : 0;
            Art = piece.Cells.Length < 3 ? "wreck_shard" : "wreck_keel";
            if (span > 2 * Mathf.Min(dx, dy)) return;
            foreach (int index in piece.Parts)
            {
                var part = piece.Design.Parts[index];
                if (part.Def.Category is not (PartCategory.Engine or PartCategory.Bridge)) continue;
                Art = part.Def.Category == PartCategory.Engine ? "wreck_drive" : "wreck";
                Turn = Mathf.DegToRad(part.Rot);
                break;
            }
        }
    }

    internal static void Debris(CanvasItem layer, Simulation? sim)
    {
        if (sim == null) return;
        float alpha = (float)sim.Clock.Alpha;
        foreach (var piece in sim.Chunks)
        {
            if (piece.Cells.Length == 0 || piece.Design.Hull.Width <= 0) continue;
            var fragment = Fragments.GetValue(piece, static p => new Fragment(p));
            var pos = Units.ToPixels(System.Numerics.Vector2.Lerp(piece.PrevPosition, piece.Position, alpha));
            float angle = Mathf.LerpAngle(piece.PrevAngle, piece.Angle, alpha);
            float heat = Mathf.Clamp(1 - (piece.MaxLife - piece.Life) / 8f, 0, 1);
            var tint = Metal(piece.Style, Mathf.Clamp(piece.Life / 6f, 0, 1));
            Sprite(layer, fragment.Art, pos + fragment.Offset.Rotated(angle), angle + fragment.Turn,
                   fragment.Width, tint, heat);
        }
    }
}
