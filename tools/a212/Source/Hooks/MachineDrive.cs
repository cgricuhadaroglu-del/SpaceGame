namespace SpaceNext;

// Simulation time only. Integrate the response of the governor analytically so
// the impeller travels the same distance at different render frame rates.
internal sealed class MachineDrive
{
    double last = double.NaN;
    double turns, load;
    public float Turns => (float)turns;
    public float Load => (float)load;

    public void Sample(double now, float power, float drive, float heat)
    {
        power = Math.Clamp(power, 0, 1);
        double demand = Math.Max(Math.Clamp(drive,0,1), Math.Clamp(heat,0,1));
        if (double.IsNaN(last) || now < last)
        {
            turns = 0;
            load = power > 0 ? demand : 0;
            last = now;
            return;
        }
        double dt = now - last;
        if (dt == 0) return;
        last = now;
        if (power == 0) { load = 0; return; }
        double tau = demand > load ? .38 : 1.35;
        double change = (demand - load) * (1 - Math.Exp(-dt / tau));
        double integral = demand * dt - tau * change;
        load += change;
        turns = (turns + power * (.17 * dt + .38 * integral)) % 1;
    }
}
