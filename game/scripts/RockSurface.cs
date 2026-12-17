using Godot;
using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Uzay.Sim.World;

namespace Uzay.Game;

/// <summary>Composite the authored stone, ore and boundary pieces only when the cell set changes.</summary>
internal static class RockSurface
{
    private const int Pitch = 48;
    private const int Side = Pitch * AsteroidGrid.Size;
    private static readonly Rect2I CellArea = new(0, 0, Pitch, Pitch);
    private static readonly Dictionary<(string, int, Color), Image> Layers = new();
    private static readonly string[] Faces = ["pr_crag_a", "pr_crag_b", "pr_crag_c", "pr_crag_d"];
    private static readonly Vector2I[] Steps = [Vector2I.Up, Vector2I.Right, Vector2I.Down, Vector2I.Left];
    private static readonly ConditionalWeakTable<StarSystem, Dictionary<Asteroid, Slab>> Systems = new();
    private sealed class Slab
    {
        internal int Count;
        internal int Level;
        internal ImageTexture? Surface;
    }

    internal static string Lode(string good) => good switch
    {
        "copper_ore" => "pr_lode_copper", "ice" => "pr_lode_ice", "crystal" => "pr_lode_crystal",
        "void_shard" => "pr_lode_void", _ => "pr_lode_iron"
    };
    internal static Color Light(string good) => good switch
    {
        "copper_ore" => new Color("ff9242"), "ice" => new Color("64dcff"),
        "crystal" => new Color("ca8bff"), "void_shard" => new Color("3fffb0"),
        "gas" => new Color("91efcf"), _ => new Color("c1d7ef")
    };

    // Cache just the quarter-turns and finite material tints actually used.
    private static Image Layer(string name, int turn = 0, Color? tint = null)
    {
        Color dye = tint ?? Colors.White;
        var key = (name, turn, dye);
        if (Layers.TryGetValue(key, out var image)) return image;
        image = GridArt.Get(name).GetImage();
        image.ClearMipmaps();
        image.Convert(Image.Format.Rgba8);
        image.Resize(Pitch, Pitch, Image.Interpolation.Lanczos);
        for (int i = 0; i < turn; i++) image.Rotate90(ClockDirection.Clockwise);
        if (dye != Colors.White)
        {
            var data = image.GetData();
            for (int i = 0; i < data.Length; i += 4)
            {
                data[i] = (byte)Math.Min(255, data[i] * dye.R);
                data[i+1] = (byte)Math.Min(255, data[i+1] * dye.G);
                data[i+2] = (byte)Math.Min(255, data[i+2] * dye.B);
                data[i+3] = (byte)(data[i+3] * dye.A);
            }
            image.SetData(Pitch, Pitch, false, Image.Format.Rgba8, data);
        }
        return Layers[key] = image;
    }

    internal static Texture2D Get(StarSystem sys, Asteroid rock, float onScreen)
    {
        var cache = Systems.GetOrCreateValue(sys);
        if (!cache.TryGetValue(rock, out var slab)) cache[rock] = slab = new Slab();
        var cells = AsteroidGrid.Remaining(rock);
        int level = onScreen < 70 ? 2 : onScreen < 150 ? 1 : 0;
        if (slab.Surface != null && slab.Count == cells.Length && slab.Level == level) return slab.Surface;

        // Read adjacency before placing bevels. Never put a rim between two surviving neighbours.
        Span<byte> map = stackalloc byte[(AsteroidGrid.Size + 2) * (AsteroidGrid.Size + 2)];
        map.Clear();
        const int row = AsteroidGrid.Size + 2, half = AsteroidGrid.Size / 2;
        foreach (var c in cells) map[(c.Y + half + 1) * row + c.X + half + 1] = c.Deposit ? (byte)2 : (byte)1;
        var light = Light(rock.Good);
        using var surface = Image.CreateEmpty(Side, Side, false, Image.Format.Rgba8);
        using var mask = Image.CreateEmpty(Side, Side, false, Image.Format.Rgba8);
        foreach (var cell in cells)
        {
            var at = new Vector2I(cell.X + half, cell.Y + half) * Pitch;
            int index = (cell.Y + half + 1) * row + cell.X + half + 1;
            int face = (int)(SkyMotion.Phase(rock.Id, (uint)index) * 4);
            Color stone = cell.Light switch
            {
                > 1 => new Color(1.32f,1.28f,1.22f),
                < .7f => new Color(.53f,.58f,.72f),
                _ => new Color(.95f,.95f,1f)
            };
            surface.BlitRect(Layer(Faces[face], 0, stone), CellArea, at);
            if (cell.Deposit) surface.BlendRect(Layer("pr_crag_core"), CellArea, at);
            for (int d = 0; d < Steps.Length; d++)
            {
                var n = Steps[d];
                var neighbor = map[index + n.X + n.Y * row];
                if (neighbor == 0)
                {
                    surface.BlendRect(Layer(d is 0 or 3 ? "pr_crag_rim" : "pr_crag_drop", d), CellArea, at);
                    surface.BlendRect(Layer("pr_crag_ledge", d,
                        d is 0 or 3 ? new Color(1f,1f,1f,.88f) : new Color(.42f,.44f,.58f,.94f)), CellArea, at);
                    if (d is 0 or 3)
                        surface.BlendRect(Layer("pr_crag_lip", d, new Color(Colors.White, .65f)), CellArea, at);
                    var previous = Steps[(d + 3) % 4];
                    if (map[index + previous.X + previous.Y * row] == 0)
                        mask.BlendRect(Layer("pr_cliff_cut", d), CellArea, at);
                }
                else if (cell.Deposit && neighbor == 2)
                    surface.BlendRect(Layer("pr_lode_thread", d, light), CellArea, at);
            }
            if (cell.Deposit)
            {
                surface.BlendRect(Layer(Lode(rock.Good), face, new Color(Colors.White, cell.Light < .8f ? .76f : 1)), CellArea, at);
                surface.BlendRect(Layer("pr_lode_filament", face, light), CellArea, at);
            }
        }
        var rgba = surface.GetData();
        var holes = mask.GetData();
        for (int i = 3; i < rgba.Length; i += 4)
            if (holes[i] != 0) rgba[i] = (byte)(rgba[i] * (255 - holes[i]) / 255);
        surface.SetData(Side, Side, false, Image.Format.Rgba8, rgba);
        surface.FixAlphaEdges();
        if (level > 0) surface.Resize(Side >> level, Side >> level, Image.Interpolation.Lanczos);
        surface.GenerateMipmaps();
        slab.Count = cells.Length;
        slab.Level = level;
        if (slab.Surface == null) slab.Surface = ImageTexture.CreateFromImage(surface);
        else slab.Surface.SetImage(surface);
        return slab.Surface;
    }
}
