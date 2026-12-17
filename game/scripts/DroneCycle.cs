using System;
using System.Numerics;

namespace Uzay.Game;

/// <summary>İskele birimleriyle servis uçuşu. Dronun belleği yoktur, konum kilit evresinden okunur.</summary>
internal readonly record struct DroneCycle(Vector2 Position, float Yaw, float Bend, float Thrust, float Weld)
{
    internal static readonly Vector2 Pad = new(-63, -47);
    internal const float Shoulder = 11, Link = 14;
    internal float Reach => Shoulder + 2 * Link * MathF.Cos(Bend);

    private static float Ramp(float a, float b, float t)
    {
        float u = Math.Clamp((t-a)/(b-a), 0, 1);
        return u*u*(3-2*u);
    }

    internal const int BeadCount=5;
    internal static float BeadPhase(int bead) => .39f+.055f*bead;
    internal static float BeadHeat(int bead, float transfer)
    {
        float age=transfer-BeadPhase(bead);
        return Ramp(0,.018f,age)-Ramp(.04f,.31f,age);
    }

    internal static Vector2 WeldPoint(int index, float centerX, float transfer)
    {
        float scale = (centerX - 32) / PortCycle.Bow(index);
        float pass = Ramp(.37f,.63f,transfer);
        return new Vector2(centerX + (58 + pass*10)*scale, -29*scale);
    }

    // All three visiting hulls mount their second 32×20 drive at (0,62) in a
    // 160×96 plan. While parked, a half-turn puts that drive on the −Y side.
    internal static DroneCycle Sample(int index, float centerX, float transfer)
    {
        const float folded = 1.47f, open = .32f;
        if (transfer <= 0 || transfer >= 1) return new(Pad, 0, folded, 0, 0);
        var seam = WeldPoint(index,centerX,transfer);
        float reach = Shoulder + 2 * Link * MathF.Cos(open);
        // Clear both the outer edge of the bay and the hull before turning
        // in. A second, slightly wider arc brings the vehicle back to its pad.
        bool returning = transfer > .5f;
        float t = MathF.Min(transfer, 1 - transfer);
        float transit = Ramp(.02f,.31f,t);
        float turn = Ramp(.20f,.32f,t);
        float dock = Ramp(.21f,.33f,t);
        float rise = Ramp(0,.115f,t);
        float cruise = returning ? -89 : -83;
        float height = Pad.Y + (cruise - Pad.Y)*rise;
        var position = new Vector2(Pad.X + (seam.X - Pad.X)*transit,
            height + (seam.Y - reach - height)*dock);
        float yaw = returning
            ? MathF.PI * (2 - Ramp(.005f,.09f,t) - .5f*turn)
            : -.71f*(rise - Ramp(.04f,.125f,t)) + MathF.PI*.5f*turn;
        float bend = folded + (open-folded)*Ramp(.26f,.36f,t);
        float thrust = Ramp(.002f,.05f,t) * (1-Ramp(.17f,.28f,t));
        return new(position, yaw, bend, thrust, Ramp(.37f,.395f,t));
    }
}
