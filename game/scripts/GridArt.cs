using Godot;
using System;
using System.Collections.Generic;
using System.IO;

namespace Uzay.Game;

/// <summary>Single source for authored A245 sprites in the editor and the packaged game.</summary>
internal static class GridArt
{
    private static readonly Dictionary<string, ImageTexture> Textures = new(StringComparer.Ordinal);
    private static readonly string Grid = Path.Combine(Path.GetDirectoryName(OS.GetExecutablePath())!, "Grid");
    private static readonly string Source = Path.GetFullPath(Path.Combine(
        ProjectSettings.GlobalizePath("res://"), "..", "tools", "a245", "grid"));

    internal static ImageTexture Get(string name)
    {
        if (Textures.TryGetValue(name, out var texture)) return texture;
        string file = name + ".svg";
        // Development may share its Godot executable with a packaged test run.
        var path = Path.Combine(Source, file);
        if (!File.Exists(path)) path = Path.Combine(Source, "interior", file);
        if (!File.Exists(path)) path = Path.Combine(Grid, file);
        if (!File.Exists(path)) throw new FileNotFoundException($"Missing A245 sprite '{name}'", path);
        using var image = new Image();
        if (image.LoadSvgFromString(File.ReadAllText(path)) != Error.Ok || image.IsEmpty())
            throw new InvalidDataException($"Invalid A245 sprite '{path}'");
        image.FixAlphaEdges();
        SkySheets.Register(name, image);
        image.GenerateMipmaps();
        return Textures[name] = ImageTexture.CreateFromImage(image);
    }
}
