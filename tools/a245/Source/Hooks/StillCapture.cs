using Godot;

namespace SpaceNext;

public static partial class Hooks
{
    // Explicit test flights only. No user-supplied file paths or timers in live play.
    static void StillCapture(Node owner, string[] args)
    {
        const string flag = "--still-at=";
        if (!HasDisplay() || !args.Contains("--autopilot") ||
            args.FirstOrDefault(a=>a.StartsWith(flag,StringComparison.Ordinal)) is not {} choice)
            return;
        var pending = new HashSet<ulong>();
        foreach (var token in choice[flag.Length..].Split(','))
        {
            if (!ulong.TryParse(token,out var frame) || frame is 0 or > 18000 || pending.Count >= 12)
                throw new ArgumentException("Invalid snapshot frame");
            pending.Add(frame);
        }
        var viewport = owner.GetViewport();
        RenderingServer.FramePostDraw += Save;
        owner.TreeExiting += Stop;

        void Stop()
        {
            RenderingServer.FramePostDraw -= Save;
            owner.TreeExiting -= Stop;
        }
        void Save()
        {
            ulong frame = Engine.GetProcessFrames();
            if (!pending.Remove(frame)) return;
            using var png = viewport.GetTexture().GetImage();
            if (viewport.UseHdr2D)
            {
                png.Convert(Image.Format.Rgba8);
                png.LinearToSrgb();
            }
            string output = $"user://frame-{frame}.png";
            var result = png.SavePng(output);
            if (result != Error.Ok) GD.PushError($"Snapshot {frame} failed ({result})");
            else GD.Print($"[Still] frame={frame} path={ProjectSettings.GlobalizePath(output)}");
            if (pending.Count == 0) Stop();
        }
    }
}
