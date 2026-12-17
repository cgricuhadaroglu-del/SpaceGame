using Godot;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Uzay.Sim;
using Uzay.Sim.Combat;
using Uzay.Sim.Data;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>Enkaz atlaslarındaki her 64 × 64 alan bir gövde hücresidir.</summary>
internal static class Wreckage
{
    private const float Unit = Units.PixelsPerUnit;
    private const float TexelSpan = 64f;

    private static Color Metal(string? style, float opacity) => style switch
    {
        "mavi" => new(.85f, .96f, 1.09f, opacity),
        "korsan" => new(1.08f, .87f, .81f, opacity),
        "orun" => new(.82f, 1.06f, .89f, opacity),
        "kul" => new(.93f, .78f, .76f, opacity),
        "orgu" => new(.98f, .87f, 1.09f, opacity),
        _ => new(1f, 1f, 1f, opacity)
    };

    internal static float SalvageHull(CanvasItem layer, Wreck wreck)
    {
        uint seed = unchecked((uint)(wreck.Id * 7919 + 13));
        float radius = (wreck.Radius > 0 ? wreck.Radius : 3.2f + seed % 3) * Unit;
        float age = (wreck.FromPlayer ? Salvage.PlayerWreckLife : Salvage.LootLife) - wreck.Life;
        float angle = wreck.Radius > 0 ? wreck.Angle : seed % 7;
        Hull(layer, Units.ToPixels(wreck.Position), radius, angle, seed, age,
             Mathf.Clamp(wreck.Life / 4f, 0f, 1f), wreck.Style, radius > 6 * Unit, player: wreck.FromPlayer);
        return radius;
    }

    // Kalıcı enkaz kayıtlarında hücre listesi bulunmuyor. Üç ayrı karo grubu aynı
    // ızgarada başlar. Her grubun genişliği, yüksekliği ve ısı konumu hücre cinsinden.
    internal static void Hull(CanvasItem layer, Vector2 center, float radius, float angle,
                              uint seed, float age, float opacity, string? style, bool splitKeel,
                              float spread = 1f, float heatScale = 1f, bool player = false)
    {
        if (opacity <= .001f || radius <= 0) return;
        age = Mathf.Max(age, 0);
        float drift = (1 - Mathf.Exp(-age * .16f)) * spread;
        float sign = (seed & 1) == 0 ? 1f : -1f;
        float heat = Mathf.Clamp(1 - age / 17f, 0f, 1f) * heatScale * (.85f + .15f * Mathf.Cos(age * 8));
        var tint = player ? new Color(1.1f, 1f, .82f, opacity) : Metal(style, opacity);
        float pitch = radius * 1.88f / (splitKeel ? 11 : 9);

        void Group(string atlas, float x, float y, float turn, int hotX = -1, int hotY = -1)
        {
            var texture = GridArt.Get(atlas);
            var size = texture.GetSize() / TexelSpan;
            var pos = center + new Vector2(x, y * sign).Rotated(angle) * pitch;
            layer.DrawSetTransform(pos, angle + turn * sign, Vector2.One * pitch);
            layer.DrawTextureRect(texture, new Rect2(-size / 2, size), false, tint);
            if (hotX >= 0 && heat > .01f)
                layer.DrawTextureRect(GridArt.Get("wreck_heat"),
                    new Rect2(new Vector2(hotX, hotY) - size / 2, Vector2.One), false,
                    new Color(Colors.White, heat * opacity));
        }

        float gap = (splitKeel ? 1 : 0) + 1.5f * drift;
        if (splitKeel) Group("wreck_keel", -.5f, -1.6f * drift, .53f * drift, 1, 1);
        Group("wreck_drive", -2.5f - gap, .72f * drift, -.24f * drift, 3, 1);
        Group("wreck", 2f + gap, 1.1f * drift, .18f * drift, 0, 3);
        if (spread > .2f)
        {
            Group("wreck_shard", -1f - gap, -2.5f - 2f * drift, -.4f * age);
            Group("wreck_shard", gap, 2.5f + 1.2f * drift, .23f * age);
        }
        layer.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }

    private readonly record struct Tile(Vector2 Position, Texture2D Texture, Rect2 Source, float Rotation, bool Hot);
    private static readonly ConditionalWeakTable<HullPiece, Tile[]> Fragments = new();

    // Kopan parçanın yalnızca gerçekten ayrılan karelerini sakla. Kesilen odanın
    // eksik yarısını doldurma, boşlukları ve başlangıçtaki dönme merkezini koru.
    private static Tile[] GetTiles(HullPiece piece)
    {
        var design = DesignCells.For(piece.Design);
        var cells = new HashSet<int>(piece.Cells);
        var parts = new HashSet<int>(piece.Parts);
        var result = new Tile[piece.Cells.Length];
        int heated = 0;
        for (int i = 0; i < result.Length; i++)
        {
            int cell = piece.Cells[i];
            int x = cell % design.W, y = cell / design.W;
            bool Cut(int n) => design.Hull[n] && !cells.Contains(n);
            bool torn = x > 0 && Cut(cell - 1) || x + 1 < design.W && Cut(cell + 1) ||
                        y > 0 && Cut(cell - design.W) || y + 1 < design.H && Cut(cell + design.W);
            PartCategory? category = null;
            int rotation = 0;
            if (design.CellParts[cell] is { } candidates)
                foreach (int index in candidates)
                {
                    if (!parts.Contains(index)) continue;
                    var part = piece.Design.Parts[index];
                    category = part.Def.Category;
                    rotation = part.Rot;
                    break;
                }
            // Kaynak koordinatları, ana enkazda görünen aynı odalardan alınır.
            var (name, col, row) = category switch
            {
                PartCategory.Engine => ("wreck_drive", 0, 1),
                PartCategory.Reactor => ("wreck_keel", 1, 1),
                PartCategory.Bridge => ("wreck", 3, 1),
                PartCategory.Armor when !torn => ("wreck", 2, 0),
                _ when torn => ("wreck", 0, 2),
                null => ("wreck_keel", 0, 0),
                _ => ("wreck", 2, 1)
            };
            bool hot = torn && heated < 3 && (heated == 0 || (cell + piece.Id) % 4 == 0);
            if (hot) heated++;
            var offset = (new Vector2(x + .5f, y + .5f) - new Vector2(piece.Pivot.X, piece.Pivot.Y)) * Unit;
            var source = new Rect2(col * TexelSpan, row * TexelSpan, TexelSpan, TexelSpan);
            result[i] = new Tile(offset, GridArt.Get(name), source, Mathf.DegToRad(rotation), hot);
        }
        return result;
    }

    internal static void Debris(CanvasItem layer, Simulation? sim)
    {
        if (sim == null || sim.Chunks.Count == 0) return;
        float alpha = (float)sim.Clock.Alpha;
        var box = new Rect2(-Unit / 2, -Unit / 2, Unit, Unit);
        foreach (var piece in sim.Chunks)
        {
            var tiles = Fragments.GetValue(piece, GetTiles);
            var pos = Units.ToPixels(System.Numerics.Vector2.Lerp(piece.PrevPosition, piece.Position, alpha));
            float angle = Mathf.LerpAngle(piece.PrevAngle, piece.Angle, alpha);
            float heat = Mathf.Clamp(1 - (piece.MaxLife - piece.Life) / 8f, 0, 1);
            var tint = Metal(piece.Style, Mathf.Clamp(piece.Life / 6f, 0, 1));
            var transform = new Transform2D(angle, pos);
            foreach (var tile in tiles)
            {
                layer.DrawSetTransform(transform * tile.Position, angle + tile.Rotation, Vector2.One);
                layer.DrawTextureRectRegion(tile.Texture, box, tile.Source, tint);
                if (heat > .01f && tile.Hot)
                    layer.DrawTextureRect(GridArt.Get("wreck_heat"), box, false, new Color(Colors.White, heat * tint.A));
            }
        }
        layer.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }
}
