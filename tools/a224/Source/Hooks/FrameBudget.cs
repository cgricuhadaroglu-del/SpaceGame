namespace SpaceNext;

// Time input is real frame time, independent of simulation speed, pause and replay clocks.
public sealed class FrameBudget
{
    public int Level { get; private set; }
    int samples, late, severe;
    double windowMs, safeMs, retryMs = 2800;
    int warm = 6;

    public void Reset()
    {
        Level = samples = late = severe = 0;
        windowMs = safeMs = 0;
        retryMs = 2800;
        warm = 6;
    }

    public void Sample(double ms, int fps = 60)
    {
        // Ignore loading, minimization and breakpoints. One long frame must not change quality.
        if (ms <= 0 || ms > 950 || !double.IsFinite(ms)) {
            windowMs = safeMs = 0;
            samples = late = severe = 0;
            return;
        }
        if (warm > 0) { warm--; return; }
        double target = 1000.0 / Math.Clamp(fps, 30, 144);
        windowMs += ms;
        samples++;
        if (ms > target * 1.15) late++;
        if (ms > target * 1.50) severe++;
        if (samples < 6 || windowMs < 325 && samples < 36) return;
        // Use counts so an isolated hitch has little influence on the selected level.
        if (late * 3 >= samples) {
            Level = severe * 2 >= samples ? 2 : Math.Min(2, Level + 1);
            safeMs = 0;
        } else if (Level > 0 && late * 12 <= samples && windowMs / samples <= target * 1.055) {
            // Includes 60 Hz vsync. Back off recovery probes on marginal systems.
            safeMs += windowMs;
            if (safeMs >= retryMs) {
                Level--;
                safeMs = 0;
                retryMs = Level == 0 ? 4800 : 3200;
            }
        } else safeMs = 0;
        samples = late = severe = 0;
        windowMs = 0;
    }
}
