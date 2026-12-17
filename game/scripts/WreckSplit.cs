using System;
using System.Collections.Generic;
using System.Numerics;

namespace Uzay.Game;

// A render-only fracture. Each tile has one owner throughout the lifetime of
// the wreck. Neither the simulation chunk nor any salvage record is modified.
internal sealed class WreckSplit
{
    internal readonly record struct Joint(bool Second, byte Edges);
    internal readonly record struct Motion(Vector2 Offset, float Angle);
    internal readonly record struct Pair(Motion First, Motion Second);
    internal readonly Joint[] Joints;
    internal readonly float Delay;
    private readonly Vector2 separation;
    private readonly float share;
    private readonly float twist;

    private WreckSplit(Joint[] joints, Vector2 axis, float fraction, int seed)
    {
        Joints = joints;
        separation = axis;
        share = fraction;
        Delay = .98f + .083f * (seed % 6) + .091f * MathF.Sqrt(joints.Length);
        twist = ((seed & 1) == 0 ? 1f : -1f) * 1.75f / MathF.Sqrt(joints.Length);
    }

    // Grow two connected fronts from opposite ends of the longest axis.
    // Edges on triangular or missing cells never support a crossing.
    internal static WreckSplit? Create(int[] cells, int width, byte[] edges, int seed)
    {
        int count = cells.Length;
        if (count < 4) return null;
        var indices = new Dictionary<int, int>(count);
        int left = 0, right = 0, top = 0, bottom = 0;
        for (int i = 0; i < count; i++)
        {
            int k = cells[i];
            indices.Add(k, i);
            if (k % width < cells[left] % width) left = i;
            if (k % width > cells[right] % width) right = i;
            if (k / width < cells[top] / width) top = i;
            if (k / width > cells[bottom] / width) bottom = i;
        }
        if (cells[right] % width - cells[left] % width < cells[bottom] / width - cells[top] / width)
            (left, right) = (top, bottom);
        var queue = new int[count];
        var owners = new byte[count];
        var joints = new Joint[count];
        int tail = 2;
        queue[0] = left;
        queue[1] = right;
        owners[left] = 1;
        owners[right] = 2;
        Vector2 a = default, b = default;
        int n = 0, crossings = 0;
        for (int head = 0; head < tail; head++)
        {
            int i = queue[head], k = cells[i];
            bool second = owners[i] == 2;
            var point = new Vector2(k % width, k / width);
            if (second) { n++; b += point; } else a += point;
            byte torn = 0;
            for (int side = 0; side < 4; side++)
            {
                if ((edges[k] & (1 << side)) == 0 ||
                    (side == 1 && k % width == width - 1) || (side == 3 && k % width == 0)) continue;
                int next = k + (side switch { 0 => -width, 1 => 1, 2 => width, _ => -1 });
                if (!indices.TryGetValue(next, out int j) || (edges[next] & (1 << (side ^ 2))) == 0) continue;
                if (owners[j] == 0)
                {
                    owners[j] = owners[i];
                    queue[tail++] = j;
                }
                else if (owners[j] != owners[i])
                {
                    torn |= (byte)(1 << side);
                    crossings++;
                }
            }
            joints[i] = new Joint(second, torn);
        }
        if (tail != count || crossings == 0 || n == count || n == 0) return null;
        var axis = b / n - a / (count - n);
        return axis.LengthSquared() < .001f ? null : new(joints, axis, (float)n / count, seed);
    }

    // The two translations and angular changes are relative to the original
    // transform. At release both are exactly zero. Each half keeps the
    // tangential velocity of its centre plus an opposed pressure impulse.
    internal Pair At(float age, float angle, float spin)
    {
        float dt = age - Delay;
        if (dt <= 0) return default;
        float launch = angle - spin * dt;
        Vector2 arm = Vector2.Transform(separation, Matrix3x2.CreateRotation(launch));
        float travel = (1 - MathF.Exp(-.08f * dt)) / .08f;
        var velocity = new Vector2(-arm.Y, arm.X) * spin + Vector2.Normalize(arm) * 1.96f;
        Vector2 free = arm + velocity * travel;
        Motion Offset(float weight)
        {
            float delta = weight * twist * dt;
            var lever = Vector2.Transform(separation, Matrix3x2.CreateRotation(angle + delta));
            return new Motion((free - lever) * weight, delta);
        }
        return new(Offset(-share), Offset(1 - share));
    }
}
