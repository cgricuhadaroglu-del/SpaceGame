using System;

namespace Uzay.Game;

// A visual fitting-out berth. There is no fabricated cargo or change of ownership.
internal readonly record struct YardCycle(float Phase, bool Refit, float Ship, float Visibility,
    float Lock, float Door, float Thrust, float Rail, float Weld, float Power)
{
    internal const int Slot = 3;
    internal const int Period = 20;

    private static float Ease(float p, float from, float to)
    {
        float t = Math.Clamp((p - from) / (to - from), 0, 1);
        return t * t * (3 - 2 * t);
    }

    internal static YardCycle Sample(double time)
    {
        double loop = Math.Floor(time / Period);
        bool refit = loop % 2 != 0;
        float p = (float)(time / Period - loop);
        float launch = Ease(p, .76f, 1);
        float position = (refit ? 380 : -116) * (1 - Ease(p, .01f, .14f)) + launch * 380;
        float alpha = Ease(p, .006f, .069f) - Ease(p, .946f, .999f);
        float clamp = Ease(p, .14f, .169f) - Ease(p, .708f, .747f);
        float door = Ease(p, .003f, .074f) - Ease(p, .763f, .862f);
        float brake = refit ? Ease(p, .048f, .067f) - Ease(p, .08f, .136f) : 0;
        float power = Ease(p, .668f, .7f);
        float rail = Ease(p, .46f, .636f) - Ease(p, .654f, .703f);
        float weld = Ease(p, .466f, .487f) - Ease(p, .61f, .635f);
        return new(p, refit, position, alpha, clamp, door, brake + Ease(p, .762f, .83f), rail, weld, power);
    }

    // A yard tug enters alongside the keel. Its side panel is pinned to the
    // forks until lock-in, and then travels exclusively with the new vessel.
    internal readonly record struct Lift(float X, float Y, float Towing, float Visible, float Scorch);
    internal Lift Panel(int side)
    {
        float p = Phase - (side > 0 ? .087f : 0);
        if (Refit && side < 0) return new(0, 0, 0, 0, 0);
        float outwards = 1 - Ease(p, .176f, .266f);
        float close = 1 - Ease(p, .257f, .34f);
        float lift = Ease(p, .347f, .369f);
        float leave = Ease(p, .369f, .462f);
        float visibility = Ease(p, .17f, .203f) - Ease(p, .412f, .46f);
        return new(194 * (outwards + leave), 57 * (close + lift),
            p < .344f ? 1f : 0f, visibility, Refit ? 1 - Ease(p, .28f, .34f) : 0);
    }

    internal float Afterheat(int bead)
    {
        float t = Phase - (.488f + .03f * bead);
        return Ease(t, 0, .009f) - Ease(t, .014f, .085f);
    }
}
