using Godot;

namespace Uzay.Game;

/// <summary>Architectural shells pinned to the sockets of the eight 256-unit port plans.
/// Draw between the station plan and its moving machinery, leaving the service locks clear.</summary>
internal static class CivicPort
{
    private const float North = 0f, East = Mathf.Pi * .5f, South = Mathf.Pi, West = -East;

    // Each plan has a collar and a clockwise circuit of four illuminated shoulders.
    // The origin of a shoulder is its centre, with the outward end facing north.
    private readonly record struct Socket(float X, float Y, float Span, float Angle = North);
    private readonly record struct Plan(Socket Hub, Socket A, Socket B, Socket C, Socket D);

    private static Plan Layout(string kind) => kind switch
    {
        "trade" => new(new(128, 128, 134),
            new(64, 54, 72), new(192, 54, 72), new(192, 202, 72, South), new(64, 202, 72, South)),
        "mining" => new(new(128, 81, 91),
            new(65, 64, 64), new(191, 64, 64), new(186, 105, 48, South), new(70, 105, 48, South)),
        "forge" => new(new(128, 128, 94),
            new(46, 133, 68, South), new(210, 133, 68, South), new(166, 185, 56, East), new(90, 185, 56, West)),
        "refinery" => new(new(128, 128, 96),
            new(48, 51, 76), new(208, 51, 76), new(208, 205, 76, South), new(48, 205, 76, South)),
        "factory" => new(new(128, 128, 88),
            new(44, 73, 62, West), new(185, 52, 66), new(185, 204, 66, South), new(44, 183, 62, West)),
        "farm" => new(new(128, 128, 88),
            new(36, 55, 66, West), new(220, 55, 66, East), new(220, 201, 66, East), new(36, 201, 66, West)),
        "alien" => new(new(128, 128, 116),
            new(64, 61, 78), new(192, 61, 78), new(192, 195, 78, South), new(64, 195, 78, South)),
        _ => new(new(128, 128, 122),
            new(55, 65, 78), new(201, 65, 78), new(201, 191, 78, South), new(55, 191, 78, South))
    };

    private static float Intensity(string style, float time, int index)
    {
        float wave = time * 1.8f - index * Mathf.Pi * .5f;
        return style switch
        {
            "mavi" => .55f + .41f * Mathf.Sin(wave),
            "korsan" => .54f + .25f * Mathf.Sin(wave * 2.9f) + .21f * Mathf.Sin(wave * 6.8f),
            "orun" => .24f + .76f * Mathf.Pow(.5f + .5f * Mathf.Cos(time * 2.2f), 3f),
            "kul" => .58f + .32f * Mathf.Cos(wave * .62f),
            "orgu" => (1 << index & (int)(time * 2f)) == 0 ? .12f : .95f,
            _ => .17f + .82f * Mathf.SmoothStep(.3f, .93f, Mathf.Cos(wave))
        };
    }

    internal static void Draw(CanvasItem layer, Vector2 center, float radius, string style,
                              float seconds, bool reduced, string kind = "frontier")
    {
        float pixels = radius * 2f * layer.GetGlobalTransformWithCanvas().X.Length();
        if (pixels < 18f) return;
        var (arm, collar, lamp) = style switch
        {
            "mavi" or "yolcu" => ("pr_civic_mavi", "pr_civic_mavi_core", new Color("7bdfff")),
            "korsan" => ("pr_civic_korsan", "pr_civic_korsan_core", new Color("ff6e32")),
            "orun" or "filiz" => ("pr_civic_orun", "pr_civic_orun_core", new Color("ffc2fd")),
            "kul" or "kor" or "gri" => ("pr_civic_kul", "pr_civic_kul_core", new Color("ff8c28")),
            "orgu" => ("pr_civic_orgu", "pr_civic_orgu_core", new Color("ff342c")),
            _ => ("pr_civic_kehribar", "pr_civic_kehribar_core", new Color("ffe265"))
        };
        var plan = Layout(kind);
        var shell = GridArt.Get(arm);
        var signal = pixels >= 64f ? GridArt.Get("pr_civic_signal") : null;
        float unit = radius / 128f;
        for (int i = -1; i < 4; i++)
        {
            var socket = i switch { 0 => plan.A, 1 => plan.B, 2 => plan.C, 3 => plan.D, _ => plan.Hub };
            float span = socket.Span;
            if (style == "korsan" && i >= 0) span *= i switch { 0 => 1.09f, 1 => .82f, 3 => .9f, _ => 1f };
            var position = center + new Vector2(socket.X - 128, socket.Y - 128) * unit;
            layer.DrawSetTransform(position, socket.Angle, Vector2.One * (span * unit));
            layer.DrawTextureRect(i < 0 ? GridArt.Get(collar) : shell, new Rect2(-.5f, -.5f, 1, 1), false);
            if (i < 0 || signal == null) continue;
            // All six authored shoulders have the same recessed socket at (32, 43.5) of 64.
            lamp.A = reduced ? .61f : Intensity(style, seconds, i);
            layer.DrawTextureRect(signal, new Rect2(-.125f, 3.5f / 64, .25f, .25f), false, lamp);
        }
        layer.DrawSetTransform(Vector2.Zero, 0, Vector2.One);
    }
}
