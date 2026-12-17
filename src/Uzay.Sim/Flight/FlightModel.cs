using System.Numerics;

namespace Uzay.Sim.Flight;

/// <summary>Tek gemi için bir sabit adımlık uçuş fiziği. Durumsuz; tüm veri <see cref="Ship"/> üzerinde.</summary>
public static class FlightModel
{
    public static void Step(Ship ship, FlightSettings settings, float dt)
    {
        var perf = ship.Performance;
        var c = ship.Control;

        // --- Doğrusal hareket ---
        float thrust = Math.Clamp(c.Thrust, -1f, 1f);
        float strafe = Math.Clamp(c.Strafe, -1f, 1f);
        float tb = ship.ThrustBonus * (ship.IonTimer > 0 ? 0.35f : 1f); // iyon (görev 139)
        var th = ship.Thrusters; // yönlü itki (tur 34): motorların baktığı yöne göre paylar
        if (ship.SpoolTime > 0.01f && thrust >= 0)
        {
            // motor toparlanması (v0.61): ileri itki gaz düzeyini izler; kesmek toparlamaktan iki kat hızlıdır
            float want = thrust, cur = ship.Throttle;
            float step = dt / ship.SpoolTime * (want < cur ? 2f : 1f);
            cur += Math.Clamp(want - cur, -step, step);
            ship.Throttle = cur;
            thrust = cur;
        }
        else ship.Throttle = MathF.Max(0f, thrust);
        float turning = c.TargetAngle is float goal
            ? Math.Clamp(MathF.Abs(Angles.Delta(ship.Angle,goal)),0,1) : 0;
        tb *= World.CrewDispatch.Drive(ship,MathF.Max(turning,MathF.Abs(thrust)+MathF.Abs(strafe)),dt);
        float fwdAccel = (thrust >= 0 ? thrust * perf.ForwardAccel * th.Forward : thrust * (perf.ManeuverAccel + perf.ForwardAccel * th.Back)) * tb;
        var local = new Vector2(fwdAccel, strafe * (perf.ManeuverAccel + perf.ForwardAccel * th.Side * 0.5f) * tb);
        var accel = Rotate(local, ship.Angle);

        var v = ship.Velocity + accel * dt;
        v /= 1f + settings.LinearDamping * dt; // kapalı (implicit) sönüm: her dt'de kararlı
        float speed = v.Length();
        float maxSpeed = settings.MaxSpeed * ship.SpeedFactor;
        if (speed > maxSpeed) v *= maxSpeed / speed;
        ship.Velocity = v;
        ship.Position += v * dt;

        // --- Dönüş: hedef açıya aşmadan yaklaş ---
        float alpha = perf.AngularAccel * tb;
        float maxRate = perf.MaxTurnRate;
        float desiredRate = 0f;
        if (c.TargetAngle is float target)
        {
            float err = Angles.Delta(ship.Angle, target);
            if (MathF.Abs(err) > settings.HeadingTolerance)
            {
                // Kalan açıda durabileceğimiz en yüksek hız (ayrık adım için düzeltilmiş
                // v²/2α + v·dt/2 ≤ |hata|), ayrıca bu adımda hedefi geçmeyecek hız.
                float e = MathF.Abs(err);
                float h = alpha * dt * 0.5f;
                float stopRate = -h + MathF.Sqrt(h * h + 2f * alpha * e);
                desiredRate = MathF.Sign(err) * MathF.Min(MathF.Min(maxRate, stopRate), e / dt);
            }
        }
        float w = ship.AngularVelocity;
        float maxChange = alpha * dt;
        w += Math.Clamp(desiredRate - w, -maxChange, maxChange);

        // Hedefe bu adımda varıyorsak ve yeterince yavaşsak tam oturt (ayrık adım titremesini önler).
        if (c.TargetAngle is float t2)
        {
            float err = Angles.Delta(ship.Angle, t2);
            bool reaches = MathF.Abs(err) <= MathF.Abs(w * dt) + settings.HeadingTolerance;
            if (reaches && MathF.Abs(w) <= 2.5f * maxChange + 1e-4f)
            {
                ship.Angle = Angles.Normalize(t2);
                ship.AngularVelocity = 0;
                return;
            }
        }

        ship.AngularVelocity = w;
        ship.Angle = Angles.Normalize(ship.Angle + w * dt);
    }

    public static Vector2 Rotate(Vector2 v, float angle)
    {
        float cs = MathF.Cos(angle), sn = MathF.Sin(angle);
        return new Vector2(v.X * cs - v.Y * sn, v.X * sn + v.Y * cs);
    }
}

public static class Angles
{
    /// <summary>(-π, π] aralığına getirir.</summary>
    public static float Normalize(float a)
    {
        a %= MathF.Tau;
        if (a <= -MathF.PI) a += MathF.Tau;
        else if (a > MathF.PI) a -= MathF.Tau;
        return a;
    }

    /// <summary>from'dan to'ya en kısa işaretli fark.</summary>
    public static float Delta(float from, float to) => Normalize(to - from);
}
