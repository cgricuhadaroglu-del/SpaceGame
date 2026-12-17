using System;

namespace Uzay.Game;

internal enum CargoMount { Bay, Claw, Vessel }

/// <summary>The inbound freighter performs the loading manoeuvre in reverse.
/// There is exactly one parcel. Its mount changes only at rest and with the jaws closed.</summary>
internal readonly record struct HoistCycle(float Reach, float Grip, float Lift, CargoMount Mount)
{
    internal const float Home = -52f;

    // The optical rail checks the tray during the elevated, loaded stroke.
    internal float Scan => Mount == CargoMount.Claw && Lift == 1 && Grip == 1
        ? Math.Clamp(MathF.Min(Reach,1-Reach)*8,0,1) : 0;

    internal float Carriage(float target) => Home + (target - Home) * Reach;

    internal static HoistCycle Sample(int index, float transfer)
    {
        float t = index == 1 ? 1 - transfer : transfer;
        static float Ease(float x, float from, float to)
        {
            float f = Math.Clamp((x - from) / (to - from), 0f, 1f);
            return f * f * (3 - 2 * f);
        }

        var mount = t < .12f ? CargoMount.Bay : t < .625f ? CargoMount.Claw : CargoMount.Vessel;
        float grip = Ease(t, .03f, .11f) - Ease(t, .63f, .70f);
        float lift = Ease(t, .125f, .18f) - Ease(t, .56f, .62f);
        float reach = Ease(t, .18f, .56f) - Ease(t, .70f, .97f);
        return new HoistCycle(reach, grip, lift, mount);
    }
}
