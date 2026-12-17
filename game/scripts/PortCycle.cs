using System;

namespace Uzay.Game;

/// <summary>One clock for the vessel, paired doors, moorings, crane and service pilot.
/// The cycle is sampled, never advanced by drawing. It has no access to the market or a save.</summary>
internal readonly record struct PortCycle(int Index, float Time, float Phase, float Distance,
    float Turn, float Door, float Clamp, float Transfer, float Visibility, float Throttle)
{
    internal const float Arrival = .29f, Departure = .695f;
    internal bool Docked => Phase >= Arrival && Phase <= Departure;
    // Approaching ships brake before capture, then back away before turning.
    // Keep the two sets of jets mutually exclusive, even at slow replay rates.
    internal float CounterThrust => Smooth(Phase,.17f,.195f) - Smooth(Phase,.231f,.278f)
                                  + Smooth(Phase,Departure,.726f) - Smooth(Phase,.751f,.774f);

    // An assembly carriage indexes 0,1,2,3,2,1. Every jig cools from its own
    // last visit. Seeking or pausing needs no list of residual hot spots.
    internal static float DieHeat(float turns, int die)
    {
        float Since(float at)
        {
            float elapsed=turns-at;
            return elapsed-6*MathF.Floor(elapsed/6);
        }
        float age=MathF.Min(Since(die),Since(6-die));
        return Smooth(age,.01f,.15f)-Smooth(age,.29f,1.47f);
    }

    // A stable dispatch time separates different stations without touching the simulation RNG.
    internal static double LocalTime(string id, double clock)
    {
        if (id == "station_outpost") return clock;
        uint seed=23;
        foreach (var ch in id) seed=unchecked(seed*37+ch);
        return clock + (seed % 1260) / 60d;
    }
    internal static float Period(int index) => 22 + 2 * index;
    internal static float Offset(int index) => index switch { 1 => .209f, 2 => .786f, _ => 0 };
    internal static float Width(int index) => index switch { 1 => .485f, 2 => .390f, _ => .425f };
    internal static int Bow(int index) => index == 2 ? 80 : 64;
    // Measured from the middle of each 160x96 hull towards its aft cargo sled.
    internal static int Socket(int index) => index switch { 1 => 8, 2 => 39, _ => 14 };

    static float Smooth(float x, float a, float b)
    {
        var t = Math.Clamp((x-a)/(b-a), 0f, 1f);
        return t*t*(3-2*t);
    }

    internal static PortCycle Sample(int index, double seconds)
    {
        double beat = seconds / Period(index) + Offset(index);
        float p = (float)(beat - Math.Floor(beat));
        float approach = 1 - Smooth(p, 0, Arrival);
        float reverse = Smooth(p, Departure, .83f);
        float turn = Smooth(p, .81f, .895f);
        float leave = Smooth(p, .87f, 1);
        // Reverse well beyond the lock before yawing. Transit outside the local
        // approach ends with the lights out, so a new manifest never pops in.
        float range = approach + .44f*reverse + .56f*leave;
        float visible = Smooth(p, .01f, .063f) - Smooth(p, .956f, .998f);
        float power = Smooth(p, .043f, .094f) - Smooth(p, .125f, .17f)
                    + .54f*(Smooth(p,.774f,.79f)-Smooth(p,.799f,.83f))
                    + Smooth(p, .875f, .939f);
        return new(index, (float)seconds, p, range, turn,
            Smooth(p,.153f,.264f) - Smooth(p,.722f,.813f),
            Smooth(p,Arrival,.331f) - Smooth(p,.654f,Departure),
            Math.Clamp((p-.338f)/.31f,0,1), visible, power);
    }
}
