using Godot;
using System.Collections.Generic;
using System.Linq;

namespace Uzay.Game;

// One immutable selection of source texels per authored transparent sky sheet.
// Each cell samples the original texture, without any atlas copies or UV clamping.
internal static class SkySheets
{
    private static readonly Dictionary<string,ArrayMesh> Sheets = new();
    private static readonly bool Disabled = OS.GetCmdlineUserArgs().Contains("--full-star-sheets");

    internal static void Register(string key, Image image)
    {
        if (Disabled || key is not ("pr_star_near" or "pr_drift" or "pr_star_far" or "pr_star_mid") ||
            image.GetFormat() != Image.Format.Rgba8 || image.GetWidth() != image.GetHeight()) return;
        int side = image.GetWidth();
        var cells = SkyCoverage.Read(image.GetData(),side);
        if (cells == null) return;

        var vertices = new Vector2[cells.Length * 4];
        var uv = new Vector2[vertices.Length];
        var indices = new int[cells.Length * 6];
        for (int i = 0; i < cells.Length; i++)
        {
            int v = i * 4, k = i * 6;
            var c = cells[i];
            for (int j = 0; j < 4; j++)
            {
                var pixel = new Vector2(c.X + (j & 1) * SkyCoverage.Edge, c.Y + (j >> 1) * SkyCoverage.Edge);
                uv[v+j] = pixel / side;
                vertices[v+j] = uv[v+j] - Vector2.One * .5f;
            }
            indices[k] = v;
            indices[k+1] = v+1;
            indices[k+2] = v+2;
            indices[k+3] = v+2;
            indices[k+4] = v+1;
            indices[k+5] = v+3;
        }
        var mesh = new ArrayMesh();
        using var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = vertices;
        arrays[(int)Mesh.ArrayType.TexUV] = uv;
        arrays[(int)Mesh.ArrayType.Index] = indices;
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);
        Sheets.Add(key,mesh);
        if (OS.GetCmdlineUserArgs().Contains("--perf-log"))
            GD.Print($"[SkySheet] {key} cells={cells.Length} total={side*side/(SkyCoverage.Edge*SkyCoverage.Edge)}");
    }

    internal static ArrayMesh? For(string sprite, float pixels, int sourceSize) =>
        pixels >= sourceSize * .5f && Sheets.TryGetValue(sprite,out var sheet) ? sheet : null;
}
