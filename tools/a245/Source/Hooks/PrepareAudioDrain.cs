using Godot;
using Uzay.Game;

namespace SpaceNext;
public static partial class Hooks
{
    // --quit-after is consumed by Godot. The recorder requests N frames plus a
    // final mixer pass, after all N frames of game sound have been written.
    static void PrepareAudioDrain(Main owner, ulong frames)
    {
        var tree = owner.GetTree();
        tree.ProcessFrame += Tick;
        owner.TreeExiting += Detach;

        void Detach()
        {
            tree.ProcessFrame -= Tick;
            owner.TreeExiting -= Detach;
        }

        void Tick()
        {
            if (Engine.GetProcessFrames() < frames) return;
            Detach();
            Callable.From(() =>
            {
                if (!GodotObject.IsInstanceValid(owner) || !owner.IsInsideTree()) return;
                foreach (var audio in owner.GetChildren().OfType<AudioDirector>())
                    // A final physics tick can emit a hit after the mixer is drained.
                    StopAll(audio);
                // Without MovieWriter the headless mix runs on a separate clock.
                // Wait only for its next buffer, bounded even if the driver stalls.
                if (DisplayServer.GetName() == "headless" && string.IsNullOrEmpty(Engine.GetWriteMoviePath()))
                {
                    var deadline = Time.GetTicksMsec() + 250;
                    double previous = AudioServer.GetTimeSinceLastMix();
                    while (Time.GetTicksMsec() < deadline)
                    {
                        OS.DelayMsec(2);
                        double elapsed = AudioServer.GetTimeSinceLastMix();
                        if (elapsed < previous) break;
                        previous = elapsed;
                    }
                }
                GD.Print($"[Capture] {frames} frames complete, draining playback");
                tree.Quit();
            }).CallDeferred();
        }
    }
}
