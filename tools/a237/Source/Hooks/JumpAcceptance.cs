using Godot;
using Uzay.Sim;
using GatePoint = System.Numerics.Vector2;

namespace SpaceNext;

public static partial class Hooks
{
    public static bool JumpTrial() => Args().Contains("--autopilot") && Args().Contains("--jump-demo");

    // Reproduce the old out-of-range demo only in the explicit failure test.
    public static GatePoint TrialGateOffset() => Args().Contains("--outside-gate") ? new GatePoint(34, 10) : GatePoint.Zero;

    public static bool SwitchSystem(Func<bool> move, Simulation sim)
    {
        int before = sim.CurrentSystem.Id;
        bool moved = move();
        if (JumpTrial()) GD.Print($"[Jump] from={before} to={sim.CurrentSystem.Id} moved={moved}");
        return moved;
    }

    public static string JumpFailure()
    {
        if (JumpTrial()) GD.Print("[Jump] rejected without arrival or autosave");
        return L("JUMP_FAILED");
    }
}
